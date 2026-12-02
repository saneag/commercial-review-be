using Intercon.Application.DataTransferObjects;
using Intercon.Application.NotificationsManagement;
using Intercon.Domain.Pagination;
using Intercon.Presentation.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Intercon.Presentation.Controllers;

[Authorize]
[Route("api/notifications")]
[ApiController]
public class NotificationController(IMediator mediator) : BaseController
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<NotificationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications([FromQuery] NotificationParameters parameters, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(
            new GetNotificationsQuery(HttpContext.User.GetUserId(), parameters), cancellationToken));
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(
            new GetUnreadNotificationsCountQuery(HttpContext.User.GetUserId()), cancellationToken));
    }

    [HttpPost("{notificationId}/read")]
    public async Task<IActionResult> MarkRead([FromRoute] int notificationId, CancellationToken cancellationToken)
    {
        await mediator.Send(
            new MarkNotificationReadCommand(HttpContext.User.GetUserId(), notificationId), cancellationToken);

        return Ok();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await mediator.Send(new MarkAllNotificationsReadCommand(HttpContext.User.GetUserId()), cancellationToken);

        return Ok();
    }
}
