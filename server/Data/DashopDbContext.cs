using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Dashop.Api.Data;

public sealed class DashopDbContext(DbContextOptions<DashopDbContext> options)
    : DbContext(options)
{
    public DbSet<Station> Stations => Set<Station>();
    public DbSet<StationRelease> StationReleases => Set<StationRelease>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserActivity> UserActivity => Set<UserActivity>();

    internal async Task<T> WriteAsync<T>(
        Func<DatabaseState, Task<T>> change, CancellationToken cancellationToken)
    {
        await using var transaction = await Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        // This row serializes writes across all API replicas and the migration job.
        var states = await Set<DatabaseState>()
            .FromSqlRaw("SELECT id, legacy_imported FROM database_state WHERE id = 1 FOR UPDATE")
            .ToListAsync(cancellationToken);
        var result = await change(states.Single());
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var station = modelBuilder.Entity<Station>();

        station.ToTable("stations");
        station.HasKey(item => item.Id);

        station.Property(item => item.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        station.Property(item => item.MacAddress).HasColumnName("mac_address").HasMaxLength(32);
        station.Property(item => item.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
        station.Property(item => item.SwitchName).HasColumnName("switch_name").HasMaxLength(128);
        station.Property(item => item.SwitchPort).HasColumnName("switch_port").HasMaxLength(64);
        station.Property(item => item.OperatingSystem).HasColumnName("operating_system").HasMaxLength(128);
        station.Property(item => item.BlockType).HasColumnName("block_type").HasMaxLength(64);

        var release = modelBuilder.Entity<StationRelease>();
        release.ToTable("station_releases");

        release.Property<long>("Id")
            .HasColumnName("id")
            .ValueGeneratedOnAdd();
        release.HasKey("Id");

        release.Property(item => item.StationId).HasColumnName("station_id");
        release.Property(item => item.RequestId).HasColumnName("request_id");
        release.Property(item => item.ReleasedByUserId).HasColumnName("released_by_user_id");

        release.Property(item => item.ReleasedAt)
            .HasColumnName("released_at_utc_ticks")
            .HasConversion(
                value => value.UtcTicks,
                value => new DateTimeOffset(value, TimeSpan.Zero));

        release.Property(item => item.ExpiresAt)
            .HasColumnName("expires_at_utc_ticks")
            .HasConversion(
                value => value.UtcTicks,
                value => new DateTimeOffset(value, TimeSpan.Zero));

        release.HasOne<Station>()
            .WithMany()
            .HasForeignKey(item => item.StationId)
            .OnDelete(DeleteBehavior.Restrict);

        release.HasIndex(item => item.RequestId);
        release.HasIndex(item => new { item.StationId, item.ExpiresAt });

        var user = modelBuilder.Entity<AppUser>();
        user.ToTable("app_users");
        user.HasKey(item => item.Id);
        user.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        user.Property(item => item.Email).HasColumnName("email");
        user.Property(item => item.Username).HasColumnName("username");
        user.Property(item => item.FirstName).HasColumnName("first_name");
        user.Property(item => item.LastName).HasColumnName("last_name");
        user.Property(item => item.PasswordHash).HasColumnName("password_hash");

        var listComparer = new ValueComparer<string[]>(
            (left, right) => left != null && right != null && left.SequenceEqual(right),
            values => values.Aggregate(0, (hash, value) => HashCode.Combine(hash, value)),
            values => values.ToArray());

        user.Property(item => item.Roles).HasColumnName("roles")
            .HasConversion(
                values => JsonSerializer.Serialize(values, JsonFile.Options),
                value => JsonSerializer.Deserialize<string[]>(value, JsonFile.Options)!,
                listComparer);
        user.Property(item => item.Segments).HasColumnName("segments")
            .HasConversion(
                values => JsonSerializer.Serialize(values, JsonFile.Options),
                value => JsonSerializer.Deserialize<string[]>(value, JsonFile.Options)!,
                listComparer);

        var activity = modelBuilder.Entity<UserActivity>();
        activity.ToTable("user_activity");
        activity.HasKey(item => item.Id);
        activity.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        activity.Property(item => item.ActorId).HasColumnName("actor_id");
        activity.Property(item => item.UserId).HasColumnName("user_id");
        activity.Property(item => item.Severity).HasColumnName("severity");
        activity.Property(item => item.Text).HasColumnName("text");
        activity.Property(item => item.CreatedAt)
            .HasColumnName("created_at_utc_ticks")
            .HasConversion(
                value => value.UtcTicks,
                value => new DateTimeOffset(value, TimeSpan.Zero));

        var state = modelBuilder.Entity<DatabaseState>();
        state.ToTable("database_state");
        state.HasKey(item => item.Id);
        state.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        state.Property(item => item.LegacyImported).HasColumnName("legacy_imported");
        state.HasData(new DatabaseState { Id = 1 });
    }
}
