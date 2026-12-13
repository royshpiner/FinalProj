using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Data;

internal sealed class DatabaseInitializer(
    DashopDbContext database,
    IWebHostEnvironment environment,
    IConfiguration configuration,
    IPasswordHasher<AppUser> passwordHasher)
{
    private readonly string _dataPath = Path.Combine(environment.ContentRootPath, "App_Data");

    public async Task InitializeAsync(bool seedDemoUsers, CancellationToken cancellationToken)
    {
        await database.Database.MigrateAsync(cancellationToken);
        Console.WriteLine("Database migrations applied.");

        var imported = await database.WriteAsync(async state =>
        {
            var stations = await JsonFile.ReadAsync<Station[]>(
                Path.Combine(_dataPath, "stations.seed.json"), cancellationToken);
            var stationIds = await database.Stations.Select(station => station.Id)
                .ToHashSetAsync(cancellationToken);
            var missingStations = stations.Where(station => stationIds.Add(station.Id)).ToArray();
            database.Stations.AddRange(missingStations);

            if (state.LegacyImported)
            {
                return (Stations: missingStations.Length, Releases: 0, Users: 0, Activity: 0, DemoUsers: 0);
            }

            var releases = await JsonFile.ReadIfExistsAsync<StationRelease[]>(
                Path.Combine(_dataPath, "station-releases.json"), cancellationToken) ?? [];
            var directory = await ReadLegacyDirectoryAsync(cancellationToken);

            database.StationReleases.AddRange(releases);
            database.Users.AddRange(directory?.Users ?? []);
            database.UserActivity.AddRange(directory?.Activity ?? []);
            var demoUsers = seedDemoUsers && directory is null
                ? await AddMissingDemoUsersAsync(cancellationToken)
                : 0;

            state.LegacyImported = true;
            return (Stations: missingStations.Length, Releases: releases.Length,
                Users: directory?.Users.Length ?? 0, Activity: directory?.Activity.Length ?? 0,
                DemoUsers: demoUsers);
        }, cancellationToken);

        Console.WriteLine($"Imported {imported.Stations} station(s), {imported.Releases} release(s), "
            + $"{imported.Users} user(s), and {imported.Activity} user activity event(s). "
            + $"Created {imported.DemoUsers} demo account(s).");
    }

    public async Task SeedDemoUsersAsync(CancellationToken cancellationToken)
    {
        var added = await database.WriteAsync(_ => AddMissingDemoUsersAsync(cancellationToken), cancellationToken);
        Console.WriteLine($"Created {added} demo account(s).");
    }

    private async Task<int> AddMissingDemoUsersAsync(CancellationToken cancellationToken)
    {
        var users = await database.Users.AsNoTracking().ToListAsync(cancellationToken);
        var profiles = await JsonFile.ReadAsync<DemoProfile[]>(
            Path.Combine(_dataPath, "users.seed.json"), cancellationToken);
        var added = 0;

        foreach (var profile in profiles)
        {
            if (users.Any(user => user.Id == profile.Id ||
                string.Equals(user.Email, profile.Email, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(user.Username, profile.Username, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var setting = $"DemoUsers:Passwords:{profile.Email}";
            var password = configuration[setting];
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException($"Set '{setting}' before seeding demo users.");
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
            database.Users.Add(user);
            users.Add(user);
            added++;
        }

        return added;
    }

    private async Task<UserDirectory?> ReadLegacyDirectoryAsync(CancellationToken cancellationToken)
    {
        using var document = await JsonFile.ReadIfExistsAsync<JsonDocument>(
            Path.Combine(_dataPath, "users.json"), cancellationToken);
        if (document is null)
        {
            return null;
        }

        var root = document.RootElement;
        return root.ValueKind switch
        {
            JsonValueKind.Array => new UserDirectory(root.Deserialize<AppUser[]>(JsonFile.Options)!, []),
            JsonValueKind.Object => root.Deserialize<UserDirectory>(JsonFile.Options)!,
            _ => throw new InvalidDataException("users.json must contain a user directory or a legacy user array.")
        };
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
