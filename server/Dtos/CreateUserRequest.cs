using System.ComponentModel.DataAnnotations;

namespace Dashop.Api.Dtos;

public sealed class CreateUserRequest : UpdateUserRequest
{
    [Required, StringLength(256)]
    public string Password { get; init; } = string.Empty;

    [Required, RegularExpression("View|Operator|Admin")]
    public string Role { get; init; } = "View";
}
