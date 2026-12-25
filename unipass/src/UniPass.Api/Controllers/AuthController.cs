using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Middleware;

namespace UniPass.Api.Controllers;

[ApiController, Route("api/auth"), Authorize]
public sealed class AuthController(Accounts accounts, Sessions sessions) : ControllerBase
{
    [HttpGet("csrf"), AllowAnonymous]
    public CsrfResponse Token([FromServices] IAntiforgery antiforgery) =>
        new(antiforgery.GetAndStoreTokens(HttpContext).RequestToken!);

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("Sensitive")]
    public Task<AccountResponse> Login(LoginRequest request, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) throw new ApiException(409);
        return sessions.LoginAsync(request, ct);
    }

    [HttpGet("me")]
    public async Task<AccountResponse> Me() => await accounts.DescribeAsync(await accounts.CurrentAsync(User));

    [HttpGet("status")]
    public Task<StatusResponse> Status() => sessions.StatusAsync(User);

    public sealed record Activity(string Event, DateTime AtUtc);

    // Account ID is always derived from the current principal. No actor IDs, network
    // addresses, correlation IDs or device identifiers are sent to the browser.
    [HttpGet("activity")]
    public async Task<Activity[]> Recent([FromServices] UniPassDbContext db, CancellationToken ct)
    {
        var id = (await accounts.CurrentAsync(User)).Id.ToString();
        var rows = await db.AuditEvents.AsNoTracking()
            .Where(e => e.TargetId == id && e.TargetType == "Account" &&
                (e.Action == AuditAction.AccountCreated || e.Action == AuditAction.LoginSucceeded ||
                 e.Action == AuditAction.LoginFailed || e.Action == AuditAction.Logout ||
                 e.Action == AuditAction.PasswordChanged || e.Action == AuditAction.PasswordRecovered ||
                 e.Action == AuditAction.RecoveryIssued))
            .OrderByDescending(e => e.OccurredUtc).ThenByDescending(e => e.Id).Take(20)
            .Select(e => new {e.Action, e.OccurredUtc}).ToArrayAsync(ct);
        return rows.Select(e => new Activity(e.Action.ToString(),
            DateTime.SpecifyKind(e.OccurredUtc, DateTimeKind.Utc))).ToArray();
    }

    [HttpPost("logout")]
    public Task Logout() => sessions.LogoutAsync(User);

    [HttpPost("password")]
    public Task Change(ChangePasswordRequest request, CancellationToken ct) =>
        sessions.ChangeAsync(User, request, ct);

    [HttpPost("recover"), AllowAnonymous, EnableRateLimiting("Sensitive")]
    public Task Recover(RecoveryRequest request, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) throw new ApiException(409);
        return sessions.RecoverAsync(request, ct);
    }
}
