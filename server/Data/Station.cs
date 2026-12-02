namespace Dashop.Api.Data;

public sealed record Station(
    Guid Id,
    string MacAddress,
    string IpAddress,
    string SwitchName,
    string SwitchPort,
    string OperatingSystem,
    string BlockType);