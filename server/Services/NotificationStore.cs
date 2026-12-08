using System.Text.Json;
using Dashop.Api.Dtos;
using StackExchange.Redis;

namespace Dashop.Api.Services;

public sealed class NotificationStore(IConnectionMultiplexer connection)
{
    private const string ListKey = "dashop:notifications";
    private const int MaxNotifications = 20;

    public async Task PrependAsync(NotificationEvent notification)
    {
        var json = JsonSerializer.Serialize(notification, JsonSerializerOptions.Web);
        var database = connection.GetDatabase();
        var transaction = database.CreateTransaction();

        var removeDuplicate = transaction.ListRemoveAsync(ListKey, json, count: 0);
        var prepend = transaction.ListLeftPushAsync(ListKey, json);
        var trim = transaction.ListTrimAsync(ListKey, 0, MaxNotifications - 1);

        if (!await transaction.ExecuteAsync())
        {
            throw new RedisException("The Redis notification write was aborted.");
        }

        await Task.WhenAll(removeDuplicate, prepend, trim);
    }
    public async Task<NotificationEvent[]> ReadRecentAsync()
    {
        var database = connection.GetDatabase();
        var values = await database.ListRangeAsync(ListKey, 0, MaxNotifications - 1);

        return values
            .Select(value => JsonSerializer.Deserialize<NotificationEvent>(
                value.ToString(), JsonSerializerOptions.Web)
                ?? throw new JsonException("A stored notification was empty."))
            .ToArray();
    }
}