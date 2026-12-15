using Microsoft.AspNetCore.Antiforgery;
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
