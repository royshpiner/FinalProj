namespace Dashop.Api.Data;

public sealed record UserActivity(
    Guid Id,
    DateTimeOffset CreatedAt,
    Guid ActorId,
    Guid UserId,
    string Severity,
    string Text);
