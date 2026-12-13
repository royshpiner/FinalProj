using Dashop.Api.Data;
using Dashop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/activity")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ActivityController(DashopDbContext database) : ControllerBase
{
    private const int MaxEntries = 25;

    [HttpGet]
    public async Task<ActionResult<ActivityItem[]>> GetRecent(CancellationToken cancellationToken)
    {
        var releases = await database.StationReleases.AsNoTracking().ToArrayAsync(cancellationToken);
        var activity = releases.GroupBy(ReleaseEventId).Select(ToReleaseActivity);

        if (User.IsInRole("Admin"))
        {
            var userActivity = await database.UserActivity.AsNoTracking().ToArrayAsync(cancellationToken);
            activity = activity.Concat(userActivity.Select(entry => new ActivityItem(
                $"user:{entry.Id:N}", entry.CreatedAt, "user", entry.Severity, entry.Text)));
        }

        return Ok(activity.OrderByDescending(entry => entry.CreatedAt)
            .ThenBy(entry => entry.Id, StringComparer.Ordinal)
            .Take(MaxEntries)
            .ToArray());
    }

    private static string ReleaseEventId(StationRelease release) =>
        release.RequestId is Guid requestId && requestId != Guid.Empty
            ? $"release:{requestId:N}"
            : $"release:{release.StationId:N}:{release.ReleasedAt.UtcTicks}:{release.ExpiresAt.UtcTicks}";

    private static ActivityItem ToReleaseActivity(IGrouping<string, StationRelease> batch)
    {
        var count = batch.Select(release => release.StationId).Distinct().Count();
        var text = count == 1 ? "1 station temporarily released." : $"{count} stations temporarily released.";
        return new ActivityItem(batch.Key, batch.Min(release => release.ReleasedAt), "station", "success", text);
    }
}
