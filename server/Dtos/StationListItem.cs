namespace Dashop.Api.Dtos;

public sealed record StationListItem(
    Guid Id,
    string MacAddress,
    string IpAddress,
    string SwitchName,
    string SwitchPort,
    string OperatingSystem,
    string BlockType,
    DateTimeOffset? ReleaseExpiresAt);
