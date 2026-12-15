using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using UniPass.Api.Infrastructure;
using UniPass.Api.Middleware;

namespace UniPass.Api.Controllers;

[ApiController, Route("api/admin/demo"), Authorize(Policy = CampusRoles.Administrator)]
public sealed class DemoController(CardService cards, Enrollment enrollment, DemoPolicy demo) : ControllerBase
{
    [HttpPost("cards")]
    public Task<CardInfo> Issue(IssueCard input, CancellationToken ct) => cards.IssueAsync(input, ct);

    [HttpPut("cards/{id:long}")]
    public Task<CardInfo> Change(long id, ChangeCard input, CancellationToken ct) => cards.ChangeAsync(id, input, ct);

    [HttpGet("verifier")]
    public async Task<IActionResult> Check([FromServices] IFaceVerifier verifier, CancellationToken ct)
    {
        demo.RequireDemo();
        await verifier.CheckAsync(ct);
        return Ok(new { mode = DemoPolicy.Mode, status = "ready" });
    }

    [HttpPost("references/{student:long}"), RequestSizeLimit(CaptureInput.Limit), EnableRateLimiting("Sensitive")]
    public Task Enroll(long student, CancellationToken ct) => enrollment.EnrollAsync(User, student, Request, ct);

    [HttpDelete("references/{student:long}")]
    public Task Withdraw(long student, CancellationToken ct) => enrollment.WithdrawAsync(User, student, ct);

    [HttpPost("notices/retry")]
    public Task<int> Retry([FromServices] NoticeService notices, CancellationToken ct)
    {
        demo.RequireDemo();
        return notices.RetryAsync(ct);
    }
}

[ApiController, Route("api/station/{device:guid}"), EnableRateLimiting("Sensitive")]
public sealed class StationController(StationService station) : ControllerBase
{
    // These endpoints require a separate machine secret and refuse every browser cookie.
    private string Credential()
    {
        if (Request.Headers.ContainsKey("Cookie") || User.Identity?.IsAuthenticated == true) throw new ApiException(401);
        return Request.Headers["X-Device-Credential"].ToString();
    }

    [HttpPost("scan"), AllowAnonymous, IgnoreAntiforgeryToken]
    public Task<ScanReceipt> Scan(Guid device, ScanRequest input, CancellationToken ct) =>
        station.ScanAsync(device, Credential(), input, ct);

    [HttpPost("capture/{id:guid}"), AllowAnonymous, IgnoreAntiforgeryToken, RequestSizeLimit(CaptureInput.Limit)]
    public Task<CaptureReceipt> Capture(Guid device, Guid id, CancellationToken ct) =>
        station.CaptureAsync(device, Credential(), id, Request, ct);
}

[ApiController, Route("api/attendance")]
public sealed class AttendanceController(AttendanceService attendance) : ControllerBase
{
    [HttpGet("mine"), Authorize(Policy = CampusRoles.Student)]
    public Task<List<AttendanceView>> Mine(CancellationToken ct) => attendance.MineAsync(User, ct);

    [HttpGet("notices"), Authorize(Policy = CampusRoles.Student)]
    public Task<List<NoticeView>> Notices([FromServices] NoticeService notices, CancellationToken ct) =>
        notices.MineAsync(User, ct);

    [HttpGet("sessions/{session:long}"), Authorize(Policy = CampusRoles.Teacher)]
    public Task<List<AttendanceView>> Roster(long session, CancellationToken ct) =>
        attendance.RosterAsync(User, session, ct);

    [HttpPost("{id:guid}/corrections"), Authorize(Policy = CampusRoles.Teacher)]
    public Task Correct(Guid id, CorrectionRequest input, CancellationToken ct) =>
        attendance.CorrectAsync(User, id, input, ct);
}
