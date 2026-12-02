namespace Dashop.Api.Dtos;

public sealed record CurrentUserResponse(Guid UserId, string? Email, string[] Roles);
