namespace Dashop.Api.Dtos;

public sealed record CreateStationReleaseRequest(
    Guid RequestId,
    Guid[]? StationIds,
    int DurationHours);
