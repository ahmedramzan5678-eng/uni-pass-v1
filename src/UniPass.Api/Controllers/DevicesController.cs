using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Controllers;

[ApiController, Route("api/admin/devices"), Authorize(Policy = CampusRoles.Administrator)]
public sealed class DevicesController(Devices devices) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Register(RegisterDeviceRequest input, CancellationToken ct)
    {
        var receipt = await devices.RegisterAsync(User, input, ct);
        return CreatedAtAction(nameof(Find), new { receipt.Id }, receipt);
    }

    [HttpGet("{id:guid}")]
    public Task<DeviceResponse> Find(Guid id, CancellationToken ct) => devices.FindAsync(User, id, ct);

    [HttpPost("{id:guid}/revoke")]
    public Task Revoke(Guid id, CancellationToken ct) => devices.RevokeAsync(User, id, ct);

    // Only machine credentials are accepted. This endpoint has no browser session authority.
    [HttpPost("/api/devices/{id:guid}/check-in"), AllowAnonymous, IgnoreAntiforgeryToken]
    [EnableRateLimiting("Sensitive")]
    public Task<DeviceReceipt> CheckIn(Guid id, CancellationToken ct)
    {
        if (Request.Cookies.Count != 0 || User.Identity?.IsAuthenticated == true) throw new ApiException(401);
        return devices.CheckInAsync(id, Request.Headers["X-Device-Credential"].ToString(), ct);
    }
}
