using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;

namespace UniPass.Tests;

// This application part exists only in SqlSandbox TestServer. Production has no password provisioning API.
[ApiController, Route("api/fixtures/accounts"), Authorize(Policy = CampusRoles.Administrator)]
public sealed class FixtureAccountsController(Accounts accounts) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(ProvisionRequest input, CancellationToken ct) =>
        StatusCode(201, await accounts.CreateAsync(input, ct));
}
