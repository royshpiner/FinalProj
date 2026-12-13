using Dashop.Api.Data;
using Dashop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/stations")]
public sealed class StationsController(DashopDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<StationListItem[]>> GetAll(
        CancellationToken cancellationToken,
        [FromQuery] string status = "blocked")
    {
        if (status is not ("blocked" or "released"))
        {
            return BadRequest("Status must be blocked or released.");
        }

        var stations = await database.Stations
            .AsNoTracking()
            .OrderBy(station => station.MacAddress)
            .ToArrayAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var releases = await database.StationReleases.AsNoTracking()
            .Where(release => release.ReleasedAt <= now && now < release.ExpiresAt)
            .ToArrayAsync(cancellationToken);
        var activeExpiries = releases
            .GroupBy(release => release.StationId)
            .ToDictionary(group => group.Key, group => group.Max(release => release.ExpiresAt));

        var showReleased = status == "released";
        var results = new List<StationListItem>();

        foreach (var station in stations)
        {
            var isReleased = activeExpiries.TryGetValue(station.Id, out var expiresAt);
            if (isReleased != showReleased)
            {
                continue;
            }

            results.Add(new StationListItem(
                station.Id,
                station.MacAddress,
                station.IpAddress,
                station.SwitchName,
                station.SwitchPort,
                station.OperatingSystem,
                station.BlockType,
                isReleased ? expiresAt : null));
        }

        return Ok(results.ToArray());
    }
}
