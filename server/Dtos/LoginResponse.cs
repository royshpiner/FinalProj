namespace Dashop.Api.Dtos;

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);