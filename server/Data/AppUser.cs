namespace Dashop.Api.Data;

public sealed class AppUser
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string PasswordHash { get; set; }

    public string Username { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;

    public string[] Roles { get; init; } = [];
    public string[] Segments { get; init; } = [];
}