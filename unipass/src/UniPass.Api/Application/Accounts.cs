using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class Accounts(UniPassDbContext db, UserManager<Account> users, AuditLog audit, TimeProvider time)
{
    public async Task<string?> EligibleRoleAsync(Account? account, CancellationToken ct)
    {
        if (account is not { Active: true } || await users.IsLockedOutAsync(account)) return null;
        var roles = await users.GetRolesAsync(account);
        if (roles.Count != 1) return null;
        var valid = roles[0] switch
        {
            CampusRoles.Student => account.TeacherId == null &&
                await db.Students.AnyAsync(s => s.Id == account.StudentId && s.Active, ct),
            CampusRoles.Teacher => account.StudentId == null &&
                await db.Teachers.AnyAsync(t => t.Id == account.TeacherId && t.Active, ct),
            CampusRoles.Administrator or CampusRoles.SecurityStaff or CampusRoles.Librarian =>
                account.StudentId == null && account.TeacherId == null,
            _ => false
        };
        return valid ? roles[0] : null;
    }

    public async Task<Account> CurrentAsync(ClaimsPrincipal principal) =>
        await users.GetUserAsync(principal) ?? throw new ApiException(401);

    public async Task<AccountResponse> DescribeAsync(Account user)
    {
        var role = (await users.GetRolesAsync(user)).Single();
        return new(user.Id, user.Email!, role, user.Active, user.StudentId, user.TeacherId);
    }

    public async Task<AccountResponse> FindAsync(Guid id, CancellationToken ct) =>
        await DescribeAsync(await FindUserAsync(id, ct));

    private async Task<Account> FindUserAsync(Guid id, CancellationToken ct) =>
        await db.Users.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException();

    internal static void Check(IdentityResult result)
    {
        if (result.Succeeded) return;
        var conflict = result.Errors.Any(e => e.Code.StartsWith("Duplicate", StringComparison.Ordinal)
            || e.Code == "ConcurrencyFailure");
        throw new ApiException(conflict ? 409 : 400);
    }

    public async Task<AccountResponse> CreateAsync(ProvisionRequest input, CancellationToken ct, bool bootstrap = false)
    {
        Validator.ValidateObject(input, new ValidationContext(input), true);
        await using var tx = db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        if (bootstrap && (input.Role != CampusRoles.Administrator || await db.Users.AnyAsync(ct)))
            throw new ApiException(409);
        long? student = null, teacher = null;
        if (input.Role == CampusRoles.Student)
            student = await db.Students.Where(s => s.Active && s.InstitutionalId == input.InstitutionalId)
                .Select(s => (long?)s.Id).SingleOrDefaultAsync(ct) ?? throw new ApiException(400);
        if (input.Role == CampusRoles.Teacher)
            teacher = await db.Teachers.Where(t => t.Active && t.InstitutionalId == input.InstitutionalId)
                .Select(t => (long?)t.Id).SingleOrDefaultAsync(ct) ?? throw new ApiException(400);

        var account = new Account
        {
            Id = Guid.NewGuid(), UserName = input.Email, Email = input.Email, StudentId = student,
            TeacherId = teacher, CreatedUtc = time.GetUtcNow().UtcDateTime
        };
        Check(await users.CreateAsync(account, input.Password));
        Check(await users.AddToRoleAsync(account, input.Role));
        audit.Record(AuditAction.AccountCreated, "Account", account.Id);
        audit.Record(AuditAction.RoleAssigned, input.Role, account.Id);
        await db.SaveChangesAsync(ct);
        if(tx!=null) await tx.CommitAsync(ct);
        return await DescribeAsync(account);
    }

    public async Task UpdateAsync(ClaimsPrincipal actor, Guid id, string? newRole, CancellationToken ct)
    {
        if (users.GetUserId(actor) == id.ToString()) throw new ApiException(409);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var target = await FindUserAsync(id, ct);
        if (!target.Active) throw new ApiException(409);
        var previous = (await users.GetRolesAsync(target)).Single();
        if (newRole == null)
        {
            target.Active = false;
            audit.Record(AuditAction.AccountDeactivated, "Account", id);
        }
        else
        {
            // A domain link is permanent. Only staff-to-staff reassignment is supported.
            if (target.StudentId != null || target.TeacherId != null || previous == newRole ||
                newRole is not (CampusRoles.Administrator or CampusRoles.Librarian or CampusRoles.SecurityStaff))
                throw new ApiException(409);
            Check(await users.RemoveFromRoleAsync(target, previous));
            Check(await users.AddToRoleAsync(target, newRole));
            audit.Record(AuditAction.RoleRemoved, previous, id);
            audit.Record(AuditAction.RoleAssigned, newRole, id);
        }
        foreach (var device in await db.TrustedDevices.Where(d => d.OwnerId == id && d.RevokedUtc == null).ToListAsync(ct))
        {
            device.RevokedUtc = time.GetUtcNow().UtcDateTime;
            audit.Record(AuditAction.DeviceRevoked, "Device", device.Id);
        }
        Check(await users.UpdateSecurityStampAsync(target));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
