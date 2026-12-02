namespace Dashop.Api.Dtos;

public sealed record UserListItem(
    Guid Id,
    string Email,
    string Username,
    string FirstName,
    string LastName,
    string[] Roles,
    string[] Segments);