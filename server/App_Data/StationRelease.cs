namespace Dashop.Api.Data;

public sealed record StationRelease(
    Guid StationId,
    DateTimeOffset ReleasedAt,
    DateTimeOffset ExpiresAt)
{
    public Guid? RequestId { get; init; }
    public Guid? ReleasedByUserId { get; init; }
}
