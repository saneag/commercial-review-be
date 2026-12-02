using Intercon.Application.CustomExceptions;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.Report;
using Intercon.Application.ReportsManagement;
using Intercon.Domain.Pagination;
using Intercon.Presentation.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Intercon.Presentation.Controllers;

[Route("api/reports")]
[ApiController]
public class ReportController(IMediator mediator) : BaseController
{
    [Authorize]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ExceptionDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateReport([FromBody] CreateReportRequest request, CancellationToken cancellationToken)
    {
        await mediator.Send(
            new CreateReportCommand(
                HttpContext.User.GetUserId(),
                request.TargetType,
                request.TargetId,
                request.BusinessId,
                request.Reason,
                request.Details),
            cancellationToken);

        return Ok();
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<ReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReports([FromQuery] ReportParameters parameters, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetReportsQuery(parameters), cancellationToken));
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpGet("open-count")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOpenCount(CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetOpenReportsCountQuery(), cancellationToken));
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpPost("{id}/dismiss")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Dismiss([FromRoute] int id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DismissReportCommand(id, HttpContext.User.GetUserId()), cancellationToken);

        return Ok();
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpPost("{id}/resolve")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Resolve([FromRoute] int id, [FromBody] ResolveReportRequest request, CancellationToken cancellationToken)
    {
        await mediator.Send(
            new ResolveReportCommand(
                id,
                HttpContext.User.GetUserId(),
                HttpContext.User.GetUserRole(),
                request.Action,
                request.BanReason,
                request.DurationHours),
            cancellationToken);

        return Ok();
    }
}
