using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Data;

public sealed class UserStore(DashopDbContext database)
{
    public Task<AppUser[]> ReadAllAsync(CancellationToken cancellationToken) =>
        database.Users.AsNoTracking().ToArrayAsync(cancellationToken);

    public async Task<AppUser?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var users = await ReadAllAsync(cancellationToken);
        return users.SingleOrDefault(user =>
            string.Equals(user.Email, email.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        database.Users.AnyAsync(user => user.Id == id, cancellationToken);

    public enum CreationResult
    {
        Created,
        ActorNotAdmin,
        DuplicateIdentity
    }

    public Task<CreationResult> CreateAsync(
        AppUser user, Guid actorId, CancellationToken cancellationToken) =>
        database.WriteAsync(async _ =>
        {
            var users = await database.Users.ToArrayAsync(cancellationToken);
            if (!IsAdmin(users, actorId))
            {
                return CreationResult.ActorNotAdmin;
            }

            if (HasDuplicateIdentity(users, user.Username, user.Email))
            {
                return CreationResult.DuplicateIdentity;
            }

            database.Users.Add(user);
            AddActivity(actorId, user, "Added", "success");
            return CreationResult.Created;
        }, cancellationToken);

    public enum RemovalResult
    {
        Removed,
        NotFound,
        ActorNotAdmin,
        SelfRemoval
    }

    public Task<RemovalResult> RemoveAsync(
        Guid id, Guid actorId, CancellationToken cancellationToken) =>
        database.WriteAsync(async _ =>
        {
            var users = await database.Users.ToArrayAsync(cancellationToken);
            if (!IsAdmin(users, actorId))
            {
                return RemovalResult.ActorNotAdmin;
            }

            if (id == actorId)
            {
                return RemovalResult.SelfRemoval;
            }

            var user = users.SingleOrDefault(user => user.Id == id);
            if (user is null)
            {
                return RemovalResult.NotFound;
            }

            database.Users.Remove(user);
            AddActivity(actorId, user, "Removed", "warning");
            return RemovalResult.Removed;
        }, cancellationToken);

    public enum ProfileUpdateResult
    {
        Updated,
        NotFound,
        ActorNotAdmin,
        DuplicateIdentity
    }

    public Task<ProfileUpdateResult> UpdateProfileAsync(
        Guid id,
        Guid actorId,
        string username,
        string firstName,
        string lastName,
        string email,
        CancellationToken cancellationToken) =>
        database.WriteAsync(async _ =>
        {
            var users = await database.Users.ToArrayAsync(cancellationToken);
            if (!IsAdmin(users, actorId))
            {
                return ProfileUpdateResult.ActorNotAdmin;
            }

            var user = users.SingleOrDefault(user => user.Id == id);
            if (user is null)
            {
                return ProfileUpdateResult.NotFound;
            }

            if (HasDuplicateIdentity(users, username, email, id))
            {
                return ProfileUpdateResult.DuplicateIdentity;
            }

            user.Username = username;
            user.FirstName = firstName;
            user.LastName = lastName;
            user.Email = email;
            AddActivity(actorId, user, "Updated", "info");
            return ProfileUpdateResult.Updated;
        }, cancellationToken);

    private void AddActivity(Guid actorId, AppUser user, string action, string severity)
    {
        var subject = string.IsNullOrWhiteSpace(user.Username) ? "a user" : $"user {user.Username}";
        database.UserActivity.Add(new UserActivity(
            Guid.NewGuid(), DateTimeOffset.UtcNow, actorId, user.Id, severity, $"{action} {subject}."));
    }

    private static bool IsAdmin(AppUser[] users, Guid id) =>
        users.Any(user => user.Id == id && user.Roles.Contains("Admin", StringComparer.Ordinal));

    private static bool HasDuplicateIdentity(
        AppUser[] users, string username, string email, Guid? excludedId = null) =>
        users.Any(user => user.Id != excludedId &&
            (string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase)));
}
