using Microsoft.AspNetCore.Mvc;
using UniPass.Api.Application;
using UniPass.Api.Contracts;

namespace UniPass.Api.Controllers;

[Microsoft.AspNetCore.Authorization.Authorize(Policy = UniPass.Api.Domain.CampusRoles.Administrator)]
[ApiController, Route("api/offerings")]
public sealed class OfferingsController(OfferingService offerings) : ControllerBase
{
    [HttpGet]
    public Task<List<OfferingResponse>> List([FromQuery] OfferingQuery query, CancellationToken ct) =>
        offerings.ListAsync(query, ct);
}
