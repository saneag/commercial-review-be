using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.User;
using Intercon.Application.UsersManagement.AdminDeleteUser;
using Intercon.Application.UsersManagement.BanUser;
using Intercon.Application.UsersManagement.ChangeUserRole;
using Intercon.Application.UsersManagement.GetAdminUsers;
using Intercon.Application.UsersManagement.LiftTimeout;
using Intercon.Application.UsersManagement.TimeoutUser;
using Intercon.Application.UsersManagement.UnbanUser;
using Intercon.Domain.Pagination;
using Intercon.Presentation.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Intercon.Presentation.Controllers;

[Route("api/admin/users")]
[ApiController]
public class UserAdminController(IMediator mediator) : BaseController
{
    [Authorize(Policy = AuthPolicies.SuperAdminOnly)]
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<AdminUserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers([FromQuery] AdminUserParameters parameters, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetAdminUsersQuery(parameters), cancellationToken));
    }

    [Authorize(Policy = AuthPolicies.SuperAdminOnly)]
    [HttpPut("{id}/role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeRole([FromRoute] int id, [FromBody] ChangeUserRoleRequest request, CancellationToken cancellationToken)
    {
        await mediator.Send(new ChangeUserRoleCommand(HttpContext.User.GetUserId(), id, request.Role), cancellationToken);

        return Ok();
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpPost("{id}/ban")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Ban([FromRoute] int id, [FromBody] BanUserRequest request, CancellationToken cancellationToken)
    {
        await mediator.Send(
            new BanUserCommand(HttpContext.User.GetUserId(), HttpContext.User.GetUserRole(), id, request.Reason),
            cancellationToken);

        return Ok();
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpPost("{id}/unban")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Unban([FromRoute] int id, CancellationToken cancellationToken)
    {
        await mediator.Send(new UnbanUserCommand(HttpContext.User.GetUserRole(), id), cancellationToken);

        return Ok();
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpPost("{id}/timeout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Timeout([FromRoute] int id, [FromBody] TimeoutUserRequest request, CancellationToken cancellationToken)
    {
        await mediator.Send(
            new TimeoutUserCommand(
                HttpContext.User.GetUserId(), HttpContext.User.GetUserRole(), id, request.DurationHours, request.Reason),
            cancellationToken);

        return Ok();
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpPost("{id}/timeout/lift")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> LiftTimeout([FromRoute] int id, CancellationToken cancellationToken)
    {
        await mediator.Send(
            new LiftTimeoutCommand(HttpContext.User.GetUserId(), HttpContext.User.GetUserRole(), id),
            cancellationToken);

        return Ok();
    }

    [Authorize(Policy = AuthPolicies.SuperAdminOnly)]
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await mediator.Send(new AdminDeleteUserCommand(HttpContext.User.GetUserId(), id), cancellationToken);

        return Ok();
    }
}
