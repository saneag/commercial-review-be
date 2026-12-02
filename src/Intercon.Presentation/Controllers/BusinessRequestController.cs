using Intercon.Application.BusinessesManagement.BusinessRequests;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.Business;
using Intercon.Domain.Pagination;
using Intercon.Presentation.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Intercon.Presentation.Controllers;

[Route("api/business-requests")]
[ApiController]
public class BusinessRequestController(IMediator mediator) : BaseController
{
    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<BusinessRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPending([FromQuery] PendingBusinessParameters parameters, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new GetPendingBusinessesQuery(parameters), cancellationToken));
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpPost("{businessId}/approve")]
    public async Task<IActionResult> Approve([FromRoute] int businessId, CancellationToken cancellationToken)
    {
        await mediator.Send(new ApproveBusinessCommand(businessId, HttpContext.User.GetUserId()), cancellationToken);

        return Ok();
    }

    [Authorize(Policy = AuthPolicies.AdminOrAbove)]
    [HttpPost("{businessId}/reject")]
    public async Task<IActionResult> Reject([FromRoute] int businessId, [FromBody] RejectBusinessRequest request, CancellationToken cancellationToken)
    {
        await mediator.Send(
            new RejectBusinessCommand(businessId, HttpContext.User.GetUserId(), request.Reason),
            cancellationToken);

        return Ok();
    }

    [Authorize]
    [HttpDelete("{businessId}")]
    public async Task<IActionResult> Cancel([FromRoute] int businessId, CancellationToken cancellationToken)
    {
        await mediator.Send(new CancelBusinessRequestCommand(businessId, HttpContext.User.GetUserId()), cancellationToken);

        return Ok();
    }
}
