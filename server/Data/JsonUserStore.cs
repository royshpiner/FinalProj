using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;

namespace Dashop.Api.Data;

public sealed class JsonUserStore(IWebHostEnvironment environment)
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly string _usersPath =
        Path.Combine(environment.ContentRootPath, "App_Data", "users.json");
    private readonly string _seedPath =
        Path.Combine(environment.ContentRootPath, "App_Data", "users.seed.json");
    public async Task<AppUser[]> ReadAllAsync(
        CancellationToken cancellationToken)
    {
        return (await ReadDirectoryAsync(cancellationToken)).Users;
    }

    public async Task<UserActivity[]> ReadActivityAsync(CancellationToken cancellationToken)
    {
        return (await ReadDirectoryAsync(cancellationToken)).Activity;
    }
    public async Task<AppUser?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var users = await ReadAllAsync(cancellationToken);
        var requestedEmail = email.Trim();

        return users.SingleOrDefault(user =>
            string.Equals(user.Email, requestedEmail, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
    {
        var users = await ReadAllAsync(cancellationToken);
        return users.Any(user => user.Id == id);
    }

    public enum CreationResult
    {
        Created,
        ActorNotAdmin,
        DuplicateIdentity
    }

    public async Task<CreationResult> CreateAsync(
        AppUser user, Guid actorId, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            var directory = await ReadDirectoryAsync(cancellationToken);
            var users = directory.Users;
            if (!IsAdmin(users, actorId))
            {
                return CreationResult.ActorNotAdmin;
            }

            if (HasDuplicateIdentity(users, user.Username, user.Email))
            {
                return CreationResult.DuplicateIdentity;
            }

            var entry = CreateActivity(actorId, user, "Added", "success");
            await SaveChangeAsync(directory, [.. users, user], entry, cancellationToken);
            return CreationResult.Created;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public enum RemovalResult
    {
        Removed,
        NotFound,
        ActorNotAdmin,
        SelfRemoval
    }

    public async Task<RemovalResult> RemoveAsync(
        Guid id,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            var directory = await ReadDirectoryAsync(cancellationToken);
            var users = directory.Users;
            if (!IsAdmin(users, actorId))
            {
                return RemovalResult.ActorNotAdmin;
            }

            if (id == actorId)
            {
                return RemovalResult.SelfRemoval;
            }

            var removed = users.SingleOrDefault(user => user.Id == id);
            if (removed is null)
            {
                return RemovalResult.NotFound;
            }

            var remaining = users.Where(user => user.Id != id).ToArray();
            var entry = CreateActivity(actorId, removed, "Removed", "warning");
            await SaveChangeAsync(directory, remaining, entry, cancellationToken);
            return RemovalResult.Removed;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public enum ProfileUpdateResult
    {
        Updated,
        NotFound,
        ActorNotAdmin,
        DuplicateIdentity
    }

    public async Task<ProfileUpdateResult> UpdateProfileAsync(
        Guid id,
        Guid actorId,
        string username,
        string firstName,
        string lastName,
        string email,
        CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            var directory = await ReadDirectoryAsync(cancellationToken);
            var users = directory.Users;
            if (!IsAdmin(users, actorId))
            {
                return ProfileUpdateResult.ActorNotAdmin;
            }

            var index = Array.FindIndex(users, user => user.Id == id);
            if (index < 0)
            {
                return ProfileUpdateResult.NotFound;
            }

            if (HasDuplicateIdentity(users, username, email, id))
            {
                return ProfileUpdateResult.DuplicateIdentity;
            }

            var existing = users[index];
            users[index] = new AppUser
            {
                Id = existing.Id,
                Username = username,
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                PasswordHash = existing.PasswordHash,
                Roles = existing.Roles,
                Segments = existing.Segments
            };

            var entry = CreateActivity(actorId, users[index], "Updated", "info");
            await SaveChangeAsync(directory, users, entry, cancellationToken);
            return ProfileUpdateResult.Updated;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task<UserDirectory> ReadDirectoryAsync(CancellationToken cancellationToken = default)
    {
        using var document = await JsonFile.ReadIfExistsAsync<JsonDocument>(_usersPath, cancellationToken);
        if (document is null)
        {
            return new UserDirectory([], []);
        }

        var root = document.RootElement;
        return root.ValueKind switch
        {
            JsonValueKind.Array => new UserDirectory(root.Deserialize<AppUser[]>(JsonFile.Options)!, []),
            JsonValueKind.Object => root.Deserialize<UserDirectory>(JsonFile.Options)!,
            _ => throw new InvalidDataException("users.json must contain a user directory or a legacy user array.")
        };
    }

    private Task SaveChangeAsync(
        UserDirectory directory, AppUser[] users, UserActivity entry, CancellationToken cancellationToken) =>
        JsonFile.WriteAsync(_usersPath, new UserDirectory(users, [.. directory.Activity, entry]), cancellationToken);

    private static UserActivity CreateActivity(Guid actorId, AppUser user, string action, string severity)
    {
        var subject = string.IsNullOrWhiteSpace(user.Username) ? "a user" : $"user {user.Username}";
        return new UserActivity(Guid.NewGuid(), DateTimeOffset.UtcNow, actorId, user.Id, severity, $"{action} {subject}.");
    }

    private static bool IsAdmin(AppUser[] users, Guid id) =>
        users.Any(user => user.Id == id && user.Roles.Contains("Admin", StringComparer.Ordinal));

    private static bool HasDuplicateIdentity(
        AppUser[] users, string username, string email, Guid? excludedId = null) =>
        users.Any(user => user.Id != excludedId &&
            (string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase)));

    public async Task<int> SeedDemoUsersAsync(
        IConfiguration configuration,
        IPasswordHasher<AppUser> passwordHasher)
    {
        var directory = await ReadDirectoryAsync();
        var users = directory.Users.ToList();
        var profiles = await JsonFile.ReadAsync<DemoProfile[]>(_seedPath);
        var originalCount = users.Count;

        foreach (var profile in profiles)
        {
            if (users.Any(user => user.Id == profile.Id ||
                string.Equals(user.Email, profile.Email, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var setting = $"DemoUsers:Passwords:{profile.Email}";
            var password = configuration[setting];

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException($"Set '{setting}' in .NET User Secrets.");
            }

            var user = new AppUser
            {
                Id = profile.Id,
                Email = profile.Email,
                Username = profile.Username,
                FirstName = profile.FirstName,
                LastName = profile.LastName,
                Roles = profile.Roles,
                Segments = profile.Segments,
                PasswordHash = string.Empty
            };

            user.PasswordHash = passwordHasher.HashPassword(user, password);
            users.Add(user);
        }

        var added = users.Count - originalCount;
        if (added > 0)
        {
            await JsonFile.WriteAsync(_usersPath, directory with { Users = users.ToArray() });
        }

        return added;
    }

    private sealed record UserDirectory(
        [property: JsonRequired] AppUser[] Users,
        [property: JsonRequired] UserActivity[] Activity);

    private sealed record DemoProfile(
    Guid Id,
    string Email,
    string Username,
    string FirstName,
    string LastName,
    string[] Roles,
    string[] Segments);
}
