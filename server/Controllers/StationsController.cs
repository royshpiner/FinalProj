using Dashop.Api.Data;
using Dashop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/stations")]
public sealed class StationsController(JsonStationStore stationStore) : ControllerBase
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

        var stations = await stationStore.ReadAllAsync(cancellationToken);
        var releases = await stationStore.ReadReleasesAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var activeExpiries = releases
            .Where(release => release.ReleasedAt <= now && now < release.ExpiresAt)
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
