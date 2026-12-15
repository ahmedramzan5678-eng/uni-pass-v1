using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Controllers;

[ApiController,Route("api/portal"),Authorize]
public sealed partial class PortalController(UniPassDbContext db, Accounts accounts, AuditLog audit, TimeProvider clock) : ControllerBase
{
    private const string Admin = CampusRoles.Administrator, StudentRole = CampusRoles.Student, TeacherRole = CampusRoles.Teacher;
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private CancellationToken Ct => HttpContext.RequestAborted;
    private Task<Account> Self() => accounts.CurrentAsync(User);
    private static void Require(bool ok, int status=409) { if(!ok) throw new ApiException(status); }
    private void Notify(Guid id, string topic, string message, string? area=null, object? reference=null) =>
        db.InboxItems.Add(new(){UserId=id,Topic=topic,RelatedArea=area,RelatedId=reference?.ToString(),Message=message,CreatedUtc=Now});
    private async Task NotifyGroup(string role,string topic,string message,string? area=null,object? reference=null)
    {
        foreach(var id in await (from u in db.Users join ur in db.UserRoles on u.Id equals ur.UserId
            join r in db.Roles on ur.RoleId equals r.Id where r.Name==role && u.Active select u.Id).ToListAsync(Ct))
            Notify(id,topic,message,area,reference);
    }
    private async Task NotifyPerson(long? student,long? teacher,string topic,string message,string? area=null,object? reference=null)
    {
        foreach(var id in await db.Users.Where(u=>u.Active && ((student!=null && u.StudentId==student) ||
            (teacher!=null && u.TeacherId==teacher))).Select(u=>u.Id).ToListAsync(Ct)) Notify(id,topic,message,area,reference);
    }
    // Keep mutations, messages and audit evidence within the same transaction.
    private async Task<Receipt> Commit(AuditAction action,string kind,Func<Task<object>> apply)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,Ct);
        var id=await apply();
        audit.Record(action,kind,id);
        await db.SaveChangesAsync(Ct);
        await tx.CommitAsync(Ct);
        return new(id.ToString()!);
    }
    public sealed record Receipt(string Id);
    public sealed record Key(long Id);
    public sealed record Review(long Id,[Required,RegularExpression("Approved|Rejected")]string Status,[Required,StringLength(500)]string Decision);
    private static DateTime Utc(DateTime value)
    {
        Require(value.Kind==DateTimeKind.Utc && value.Year>1,400);
        return value;
    }
}
