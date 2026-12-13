using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Data;

public sealed class StationReleaseStore(DashopDbContext database)
{
    public Task<StationRelease[]?> CreateAsync(
        Guid requestId,
        Guid userId,
        IReadOnlySet<Guid> stationIds,
        int durationHours,
        CancellationToken cancellationToken) =>
        database.WriteAsync<StationRelease[]?>(async _ =>
        {
            var duration = TimeSpan.FromHours(durationHours);
            var previous = await database.StationReleases.AsNoTracking()
                .Where(release => release.RequestId == requestId)
                .OrderBy(release => EF.Property<long>(release, "Id"))
                .ToArrayAsync(cancellationToken);

            if (previous.Length > 0)
            {
                var sameRequest = stationIds.SetEquals(previous.Select(release => release.StationId))
                    && previous.All(release => release.ReleasedByUserId == userId
                        && release.ExpiresAt - release.ReleasedAt == duration);

                return sameRequest ? previous : null;
            }

            var now = DateTimeOffset.UtcNow;
            var expiry = now.Add(duration);
            var ids = stationIds.ToArray();
            var overlaps = await database.StationReleases.AnyAsync(
                release => ids.Contains(release.StationId)
                    && release.ReleasedAt < expiry && now < release.ExpiresAt,
                cancellationToken);

            if (overlaps)
            {
                return null;
            }

            var added = stationIds.Select(stationId => new StationRelease(stationId, now, expiry)
            {
                RequestId = requestId,
                ReleasedByUserId = userId
            }).ToArray();
            database.StationReleases.AddRange(added);
            return added;
        }, cancellationToken);
}
