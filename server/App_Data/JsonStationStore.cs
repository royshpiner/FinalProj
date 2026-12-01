using System.Text.Json;

namespace Dashop.Api.Data;

public sealed class JsonStationStore(IWebHostEnvironment environment)
{
    private const string ReleaseFileName = "station-releases.json";

    private readonly SemaphoreSlim _releaseLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly string _dataDirectory =
        Path.Combine(environment.ContentRootPath, "App_Data");

    public Task<Station[]> ReadAllAsync(CancellationToken cancellationToken)
    {
        return ReadArrayAsync<Station>("stations.seed.json", cancellationToken);
    }

    public async Task<StationRelease[]> ReadReleasesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await ReadArrayAsync<StationRelease>(ReleaseFileName, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return [];
        }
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

            await SaveReleasesAsync([.. history, .. added], cancellationToken);
            return added;
        }
        finally
        {
            _releaseLock.Release();
        }
    }

    private async Task SaveReleasesAsync(StationRelease[] history, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_dataDirectory, ReleaseFileName);
        var tempPath = $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, history, JsonOptions, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }

    private async Task<T[]> ReadArrayAsync<T>(string fileName, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_dataDirectory, fileName);
        await using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

        return await JsonSerializer.DeserializeAsync<T[]>(
            stream, JsonOptions, cancellationToken)
            ?? throw new InvalidDataException($"{fileName} must contain a JSON array.");
    }
}
