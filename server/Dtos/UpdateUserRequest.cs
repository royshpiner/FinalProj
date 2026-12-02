using System.ComponentModel.DataAnnotations;

namespace Dashop.Api.Dtos;

public sealed class UpdateUserRequest
{
    [Required, StringLength(80)]
    public string Username { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; init; } = string.Empty;

    [Required, StringLength(254), EmailAddress]
    public string Email { get; init; } = string.Empty;
}
