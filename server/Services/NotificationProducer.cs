using System.Text.Json;
using Confluent.Kafka;
using Dashop.Api.Dtos;

namespace Dashop.Api.Services;

public sealed class NotificationProducer(IProducer<Null, string> producer)
{
    private const string Topic = "admin-notifications";

    public async Task PublishAsync(
        NotificationEvent notification,
        CancellationToken cancellationToken)
    {
        var message = new Message<Null, string>
        {
            Value = JsonSerializer.Serialize(notification, JsonSerializerOptions.Web)
        };

        await producer.ProduceAsync(Topic, message, cancellationToken);
    }
}