using System.ComponentModel.DataAnnotations;

namespace Dashop.Api.Dtos;

public sealed class CreateNotificationRequest
{
    [Required]
    public string Title { get; init; } = string.Empty;

    [Required]
    public string Body { get; init; } = string.Empty;

    [Required, RegularExpression("Info|Warning|Critical")]
    public string Severity { get; init; } = string.Empty;
}