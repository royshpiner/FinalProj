using System.Security.Claims;
using Dashop.Api.Data;
using Dashop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Operator")]
[Route("api/station-releases")]
public sealed class StationReleasesController(
    DashopDbContext database,
    StationReleaseStore releaseStore) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<StationRelease[]>> Create(
        CreateStationReleaseRequest request,
        CancellationToken cancellationToken)
    {
        if (request.RequestId == Guid.Empty
            || request.DurationHours is not (1 or 10)
            || request.StationIds is not { Length: > 0 })
        {
            return BadRequest("Provide a request ID, at least one station, and a duration of 1 or 10 hours.");
        }

        if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
        {
            return Unauthorized();
        }

        var ids = request.StationIds.ToHashSet();
        var knownIds = await database.Stations
            .Select(station => station.Id)
            .ToHashSetAsync(cancellationToken);

        if (!ids.IsSubsetOf(knownIds))
        {
            return BadRequest("Every station ID must exist.");
        }

        var saved = await releaseStore.CreateAsync(
            request.RequestId, userId, ids, request.DurationHours, cancellationToken);

        if (saved is null)
        {
            return Conflict("The request ID is already used or a station has an overlapping release.");
        }

        return Ok(saved);
    }
}
