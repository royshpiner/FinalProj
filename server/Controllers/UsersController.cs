using System.Security.Claims;
using Dashop.Api.Data;
using Dashop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/users")]
public sealed class UsersController(
    JsonUserStore userStore,
    IPasswordHasher<AppUser> passwordHasher) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<UserListItem>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Username = request.Username.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            Roles = [request.Role],
            PasswordHash = string.Empty
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        var result = await userStore.CreateAsync(user, actorId, cancellationToken);
        return result switch
        {
            JsonUserStore.CreationResult.Created => StatusCode(StatusCodes.Status201Created, ToListItem(user)),
            JsonUserStore.CreationResult.ActorNotAdmin => Forbid(),
            JsonUserStore.CreationResult.DuplicateIdentity => DuplicateIdentity(),
            _ => throw new InvalidOperationException("Unexpected user creation result.")
        };
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        var result = await userStore.UpdateProfileAsync(
            id,
            actorId,
            request.Username.Trim(),
            request.FirstName.Trim(),
            request.LastName.Trim(),
            request.Email.Trim(),
            cancellationToken);

        return result switch
        {
            JsonUserStore.ProfileUpdateResult.Updated => NoContent(),
            JsonUserStore.ProfileUpdateResult.NotFound => NotFound(),
            JsonUserStore.ProfileUpdateResult.ActorNotAdmin => Forbid(),
            JsonUserStore.ProfileUpdateResult.DuplicateIdentity => DuplicateIdentity(),
            _ => throw new InvalidOperationException("Unexpected profile update result.")
        };
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        var result = await userStore.RemoveAsync(id, actorId, cancellationToken);

        return result switch
        {
            JsonUserStore.RemovalResult.Removed => NoContent(),
            JsonUserStore.RemovalResult.NotFound => NotFound(),
            JsonUserStore.RemovalResult.ActorNotAdmin => Forbid(),
            JsonUserStore.RemovalResult.SelfRemoval => Conflict(new ProblemDetails
            {
                Title = "You cannot remove your own account."
            }),
            _ => throw new InvalidOperationException("Unexpected user removal result.")
        };
    }

    [HttpGet]
    public async Task<ActionResult<UserListItem[]>> GetAll(
        CancellationToken cancellationToken)
    {
        var users = await userStore.ReadAllAsync(
            cancellationToken);

        return Ok(users.Select(ToListItem).ToArray());
    }

    private ConflictObjectResult DuplicateIdentity() => Conflict(new ProblemDetails
    {
        Title = "The username or email address is already in use."
    });

    private static UserListItem ToListItem(AppUser user) => new(
        user.Id,
        user.Email,
        user.Username,
        user.FirstName,
        user.LastName,
        user.Roles,
        user.Segments);
}
