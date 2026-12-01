using System.Text.Json;
using Microsoft.AspNetCore.Identity;

namespace Dashop.Api.Data;

public sealed class JsonUserStore(IWebHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly string _dataDirectory =
        Path.Combine(environment.ContentRootPath, "App_Data");

    public async Task<AppUser?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var path = Path.Combine(_dataDirectory, "users.json");
        var users = await ReadArrayAsync<AppUser>(path, cancellationToken);
        var requestedEmail = email.Trim();

        return users.SingleOrDefault(user =>
            string.Equals(user.Email, requestedEmail, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<int> SeedDemoUsersAsync(
        IConfiguration configuration,
        IPasswordHasher<AppUser> passwordHasher)
    {
        var usersPath = Path.Combine(_dataDirectory, "users.json");
        var seedPath = Path.Combine(_dataDirectory, "users.seed.json");

        var users = File.Exists(usersPath)
            ? (await ReadArrayAsync<AppUser>(usersPath)).ToList()
            : new List<AppUser>();

        var profiles = await ReadArrayAsync<DemoProfile>(seedPath);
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
                Roles = profile.Roles,
                PasswordHash = string.Empty
            };

            user.PasswordHash = passwordHasher.HashPassword(user, password);
            users.Add(user);
        }

        var added = users.Count - originalCount;
        if (added == 0)
        {
            return 0;
        }

        var tempPath = $"{usersPath}.{Guid.NewGuid():N}.tmp";

        try
        {
            var json = JsonSerializer.Serialize(users, JsonOptions);
            await File.WriteAllTextAsync(tempPath, json);
            File.Move(tempPath, usersPath, overwrite: true);
        }
        finally
        {
            File.Delete(tempPath);
        }

        return added;
    }

    private static async Task<T[]> ReadArrayAsync<T>(
        string path,
        CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(path);

        return await JsonSerializer.DeserializeAsync<T[]>(
            stream, JsonOptions, cancellationToken)
            ?? throw new InvalidDataException(
                $"{Path.GetFileName(path)} must contain a JSON array.");
    }

    private sealed record DemoProfile(Guid Id, string Email, string[] Roles);
}