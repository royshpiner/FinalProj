using System.Security.Claims;
using Confluent.Kafka;
using Dashop.Api.Dtos;
using Dashop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/notifications")]
public sealed class NotificationsController(
    NotificationProducer producer,
    ILogger<NotificationsController> logger) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<NotificationEvent>(StatusCodes.Status202Accepted)]
    public async Task<ActionResult<NotificationEvent>> Create(
        CreateNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var sentBy = User.FindFirst(ClaimTypes.Email)?.Value;
        if (string.IsNullOrWhiteSpace(sentBy))
        {
            return Unauthorized();
        }

        var notification = new NotificationEvent(
            Guid.NewGuid(),
            request.Title,
            request.Body,
            request.Severity,
            DateTimeOffset.UtcNow,
            sentBy);

        try
        {
            await producer.PublishAsync(notification, cancellationToken);
        }
        catch (ProduceException<Null, string> exception)
        {
            logger.LogError(exception, "Failed to publish notification {NotificationId}.", notification.Id);
            return Problem(
                title: "Kafka could not confirm notification delivery.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        return Accepted(notification);
    }
}