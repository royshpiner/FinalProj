namespace Dashop.Api.Dtos;

public sealed record ActivityItem(
    string Id,
    DateTimeOffset CreatedAt,
    string Kind,
    string Severity,
    string Text);
