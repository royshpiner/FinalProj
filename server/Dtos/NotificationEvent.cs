namespace Dashop.Api.Dtos;

public sealed record NotificationEvent(
    Guid Id,
    string Title,
    string Body,
    string Severity,
    DateTimeOffset CreatedAt,
    string SentBy);