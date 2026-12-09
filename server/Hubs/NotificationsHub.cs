using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Dashop.Api.Hubs;

[Authorize]
public sealed class NotificationsHub : Hub
{
}