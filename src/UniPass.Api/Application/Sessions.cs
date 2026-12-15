using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class Sessions(Accounts accounts, UserManager<Account> users, SignInManager<Account> signIn,
    UniPassDbContext db, AuditLog audit, TimeProvider time)
{
    private static readonly Account Dummy = new();
    private static readonly string DummyHash = new PasswordHasher<Account>().HashPassword(
        Dummy, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

    public async Task<AccountResponse> LoginAsync(LoginRequest input, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(input.Email);
        var role = await accounts.EligibleRoleAsync(user, ct);
        if (user == null || role == null)
            users.PasswordHasher.VerifyHashedPassword(Dummy, DummyHash, input.Password);
        else if ((await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true)).Succeeded)
        {
            user.LastLoginUtc = time.GetUtcNow().UtcDateTime;
            audit.Record(AuditAction.LoginSucceeded, "Account", user.Id, user.Id);
            Accounts.Check(await users.UpdateAsync(user));
            await signIn.SignInAsync(user, isPersistent: false);
            return await accounts.DescribeAsync(user);
        }
        audit.Record(AuditAction.LoginFailed, "Account", user?.Id.ToString() ?? "Unknown");
        await db.SaveChangesAsync(ct);
        throw new ApiException(401);
    }

    public async Task<StatusResponse> StatusAsync(ClaimsPrincipal actor)
    {
        var user = await accounts.CurrentAsync(actor);
        return new(user.Active, DateTime.SpecifyKind(user.CreatedUtc, DateTimeKind.Utc),
            user.LastLoginUtc is DateTime last ? DateTime.SpecifyKind(last, DateTimeKind.Utc) : null);
    }

    public async Task LogoutAsync(ClaimsPrincipal actor)
    {
        var account = await accounts.CurrentAsync(actor);
        audit.Record(AuditAction.Logout, "Account", account.Id);
        Accounts.Check(await users.UpdateSecurityStampAsync(account));
        await signIn.SignOutAsync();
    }

    public async Task ChangeAsync(ClaimsPrincipal actor, ChangePasswordRequest input, CancellationToken ct)
    {
        var account = await accounts.CurrentAsync(actor);
        if (input.CurrentPassword == input.NewPassword) throw new ApiException(400);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        Accounts.Check(await users.ChangePasswordAsync(account, input.CurrentPassword, input.NewPassword));
        audit.Record(AuditAction.PasswordChanged, "Account", account.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await signIn.SignOutAsync();
    }

    // Only the trusted operator console calls this method.
    public async Task<string> IssueRecoveryAsync(string email, CancellationToken ct)
    {
        var account = await users.FindByEmailAsync(email);
        if (account is not { Active: true }) throw new ApiException(400);
        audit.Record(AuditAction.RecoveryIssued, "Account", account.Id);
        ct.ThrowIfCancellationRequested();
        Accounts.Check(await users.UpdateSecurityStampAsync(account));
        return await users.GeneratePasswordResetTokenAsync(account);
    }

    public async Task RecoverAsync(RecoveryRequest input, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(input.Email);
        if (user is not { Active: true }) throw new ApiException(400);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!(await users.ResetPasswordAsync(user, input.Token, input.Password)).Succeeded)
            throw new ApiException(400);
        Accounts.Check(await users.ResetAccessFailedCountAsync(user));
        Accounts.Check(await users.SetLockoutEndDateAsync(user, null));
        audit.Record(AuditAction.PasswordRecovered, "Account", user.Id, user.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
