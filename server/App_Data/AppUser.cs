namespace Dashop.Api.Data;

public sealed class AppUser
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string PasswordHash { get; init; }
    public string[] Roles { get; init; } = [];
}