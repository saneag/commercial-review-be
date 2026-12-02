using Intercon.Application.DataTransferObjects.Statistics;
using Intercon.Application.StatisticsManagement.GetStatistics;
using Intercon.Presentation.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Intercon.Presentation.Controllers;

[Route("api/statistics")]
[ApiController]
public class StatisticsController(IMediator mediator) : BaseController
{
    [Authorize(Policy = AuthPolicies.AtLeastBusinessman)]
    [HttpGet]
    [ProducesResponseType(typeof(StatisticsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatistics(CancellationToken cancellationToken)
    {
        var query = new GetStatisticsQuery(HttpContext.User.GetUserId(), HttpContext.User.GetUserRole());

        return Ok(await mediator.Send(query, cancellationToken));
    }
}
