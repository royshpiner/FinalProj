using System.Text.Json;
using Confluent.Kafka;
using Dashop.Api.Dtos;
using StackExchange.Redis;
using Dashop.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
namespace Dashop.Api.Services;

public sealed class NotificationConsumer(
    IConfiguration configuration,
    NotificationStore store,
    IHubContext<NotificationsHub> hubContext,
    ILogger<NotificationConsumer> logger) : BackgroundService
{
    private const string Topic = "admin-notifications";
    private const string GroupId = "dashop-notifications";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"]
                ?? throw new InvalidOperationException("Set Kafka:BootstrapServers."),
            GroupId = GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(config, stoppingToken);
            }
            catch (Exception exception) when (exception is KafkaException or RedisException)
            {
                logger.LogWarning(exception, "Notification consumer will retry from the saved Kafka offset.");
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(ConsumerConfig config, CancellationToken stoppingToken)
    {
        using var consumer = new ConsumerBuilder<Ignore, string>(config).Build();

        try
        {
            consumer.Subscribe(Topic);

            while (!stoppingToken.IsCancellationRequested)
            {
                var record = consumer.Consume(stoppingToken);
                var notification = ReadNotification(record);

                if (notification is not null)
                {
                    await store.PrependAsync(notification);
                    logger.LogInformation(
                        "Saved notification {NotificationId} from {KafkaPosition} to Redis.",
                        notification.Id,
                        record.TopicPartitionOffset);
                }

                consumer.Commit(record);
                if (notification is not null)
                {
                    await BroadcastAsync(notification, stoppingToken);
                }
                
            }
            
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task BroadcastAsync(NotificationEvent notification, CancellationToken stoppingToken)
    {
        try
        {
            await hubContext.Clients.All.SendAsync(
                "NotificationReceived",
                new
                {
                    notification.Id,
                    notification.Title,
                    notification.Body,
                    notification.Severity
                },
                stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning(
                exception,
                "Could not broadcast notification {NotificationId}.",
                notification.Id);
        }
    }

    private NotificationEvent? ReadNotification(ConsumeResult<Ignore, string> record)
    {
        try
        {
            var notification = JsonSerializer.Deserialize<NotificationEvent>(
                record.Message.Value ?? "null",
                JsonSerializerOptions.Web);

            if (notification is null
                || notification.Id == Guid.Empty
                || string.IsNullOrWhiteSpace(notification.Title)
                || string.IsNullOrWhiteSpace(notification.Body)
                || string.IsNullOrWhiteSpace(notification.SentBy)
                || notification.CreatedAt == default
                || notification.Severity is not ("Info" or "Warning" or "Critical"))
            {
                throw new JsonException("The record does not contain a valid notification.");
            }

            return notification;
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Skipping an invalid notification at {KafkaPosition}.", record.TopicPartitionOffset);
            return null;
        }
    }
}