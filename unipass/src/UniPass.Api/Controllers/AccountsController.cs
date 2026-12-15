using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;

namespace UniPass.Api.Controllers;

[ApiController, Route("api/admin/accounts"), Authorize(Policy = CampusRoles.Administrator)]
public sealed class AccountsController(Accounts accounts) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public Task<AccountResponse> Find(Guid id, CancellationToken ct) => accounts.FindAsync(id, ct);

    // Fail closed for old clients that still submit admin-chosen passwords.
    [HttpPost]
    public IActionResult Retired() => throw new Middleware.ApiException(400);

    [HttpPut("{id:guid}/role")]
    public Task Assign(Guid id, ChangeRoleRequest input, CancellationToken ct) =>
        accounts.UpdateAsync(User, id, input.Role, ct);

    [HttpPost("{id:guid}/deactivate")]
    public Task Deactivate(Guid id, CancellationToken ct) => accounts.UpdateAsync(User, id, null, ct);
}
