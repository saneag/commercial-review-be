using Intercon.Application.DataTransferObjects.Geocoding;
using Intercon.Application.GeocodingManagement.SearchAddresses;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Intercon.Presentation.Controllers;

[Route("api/geocoding")]
[ApiController]
public class GeocodingController(IMediator mediator) : BaseController
{
    [Authorize]
    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<AddressSuggestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken cancellationToken)
    {
        return Ok(await mediator.Send(new SearchAddressesQuery(q), cancellationToken));
    }
}
