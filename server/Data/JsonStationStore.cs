namespace Dashop.Api.Data;

public sealed class JsonStationStore(IWebHostEnvironment environment)
{
    private readonly SemaphoreSlim _releaseLock = new(1, 1);
    private readonly string _stationPath =
        Path.Combine(environment.ContentRootPath, "App_Data", "stations.seed.json");
    private readonly string _releasePath =
        Path.Combine(environment.ContentRootPath, "App_Data", "station-releases.json");

    public Task<Station[]> ReadAllAsync(CancellationToken cancellationToken)
    {
        return JsonFile.ReadAsync<Station[]>(_stationPath, cancellationToken);
    }

    public async Task<StationRelease[]> ReadReleasesAsync(CancellationToken cancellationToken)
    {
        return await JsonFile.ReadIfExistsAsync<StationRelease[]>(_releasePath, cancellationToken) ?? [];
    }

    public async Task<StationRelease[]?> CreateReleasesAsync(
        Guid requestId,
        Guid userId,
        IReadOnlySet<Guid> stationIds,
        int durationHours,
        CancellationToken cancellationToken)
    {
        var duration = TimeSpan.FromHours(durationHours);
        await _releaseLock.WaitAsync(cancellationToken);

        try
        {
            var history = await ReadReleasesAsync(cancellationToken);
            var previous = history.Where(release => release.RequestId == requestId).ToArray();

            if (previous.Length > 0)
            {
                var sameRequest = stationIds.SetEquals(previous.Select(release => release.StationId))
                    && previous.All(release => release.ReleasedByUserId == userId
                        && release.ExpiresAt - release.ReleasedAt == duration);

                return sameRequest ? previous : null;
            }

            var now = DateTimeOffset.UtcNow;
            var expiry = now.Add(duration);

            if (history.Any(release => stationIds.Contains(release.StationId)
                && release.ReleasedAt < expiry && now < release.ExpiresAt))
            {
                return null;
            }

            var added = stationIds.Select(stationId => new StationRelease(stationId, now, expiry)
            {
                RequestId = requestId,
                ReleasedByUserId = userId
            }).ToArray();

            await JsonFile.WriteAsync<StationRelease[]>(_releasePath, [.. history, .. added], cancellationToken);
            return added;
        }
        finally
        {
            _releaseLock.Release();
        }
    }
}
