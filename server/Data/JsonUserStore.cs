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
        return await JsonArrayFile.ReadAsync<AppUser>(
            _usersPath, cancellationToken);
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
        var users = await JsonArrayFile.ReadIfExistsAsync<AppUser>(_usersPath, cancellationToken);
        return users.Any(user => user.Id == id);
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
            var users = await ReadAllAsync(cancellationToken);
            var actor = users.SingleOrDefault(user => user.Id == actorId);
            if (actor is null || !actor.Roles.Contains("Admin", StringComparer.Ordinal))
            {
                return RemovalResult.ActorNotAdmin;
            }

            if (id == actorId)
            {
                return RemovalResult.SelfRemoval;
            }

            var remaining = users.Where(user => user.Id != id).ToArray();
            if (remaining.Length == users.Length)
            {
                return RemovalResult.NotFound;
            }

            await JsonArrayFile.WriteAsync(_usersPath, remaining, cancellationToken);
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
        DuplicateIdentity
    }

    public async Task<ProfileUpdateResult> UpdateProfileAsync(
        Guid id,
        string username,
        string firstName,
        string lastName,
        string email,
        CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            var users = await ReadAllAsync(cancellationToken);
            var index = Array.FindIndex(users, user => user.Id == id);
            if (index < 0)
            {
                return ProfileUpdateResult.NotFound;
            }

            var duplicate = users.Any(user => user.Id != id &&
                (string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase)));

            if (duplicate)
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

            await JsonArrayFile.WriteAsync(_usersPath, users, cancellationToken);
            return ProfileUpdateResult.Updated;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<int> SeedDemoUsersAsync(
        IConfiguration configuration,
        IPasswordHasher<AppUser> passwordHasher)
    {
        var users = (await JsonArrayFile.ReadIfExistsAsync<AppUser>(_usersPath)).ToList();
        var profiles = await JsonArrayFile.ReadAsync<DemoProfile>(_seedPath);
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
            await JsonArrayFile.WriteAsync(_usersPath, users.ToArray());
        }

        return added;
    }

    private sealed record DemoProfile(
    Guid Id,
    string Email,
    string Username,
    string FirstName,
    string LastName,
    string[] Roles,
    string[] Segments);
}
