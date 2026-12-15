using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class AttendanceService(UniPassDbContext db, Accounts accounts, AuditLog audit, TimeProvider time)
{
    private static IQueryable<AttendanceView> Project(IQueryable<AttendanceRecord> rows) =>
        rows.OrderByDescending(x => x.RecordedUtc).Select(x => new AttendanceView(x.Id, x.SessionId, x.StudentId,
            DateTime.SpecifyKind(x.RecordedUtc, DateTimeKind.Utc), x.Status.Label(), x.AttemptId==null?"Teacher verified":DemoPolicy.Mode));

    public async Task<List<AttendanceView>> MineAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        var user = await accounts.CurrentAsync(actor);
        return await Project(db.AttendanceRecords.Where(r => r.StudentId == user.StudentId)).ToListAsync(ct);
    }

    public async Task<List<AttendanceView>> RosterAsync(ClaimsPrincipal actor, long session, CancellationToken ct)
    {
        var user = await accounts.CurrentAsync(actor);
        if (!await db.ClassSessions.AnyAsync(s => s.Id == session && s.TeacherId == user.TeacherId, ct))
            throw new ApiException(403);
        return await Project(db.AttendanceRecords.Where(r => r.SessionId == session &&
            db.ClassSessions.Any(s => s.Id == r.SessionId && s.TeacherId == user.TeacherId))).ToListAsync(ct);
    }

    public async Task CorrectAsync(ClaimsPrincipal actor, Guid id, CorrectionRequest input, CancellationToken ct)
    {
        var user = await accounts.CurrentAsync(actor);
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var record = await db.AttendanceRecords.SingleOrDefaultAsync(r => r.Id == id &&
            db.ClassSessions.Any(s => s.Id == r.SessionId && s.TeacherId == user.TeacherId && s.CancelledUtc == null), ct)
            ?? throw new ApiException(403);
        var status = Enum.GetValues<AttendanceStatus>().Single(x => x.Label() == input.Status);
        if (record.Status == status) throw new ApiException(409);
        var request = new MarkRequest
        {
            TeacherId=user.TeacherId!.Value, RecordId=id, Reason=input.Reason.Trim(),
            Original=record.Status, Proposed=status, RequestedUtc=time.GetUtcNow().UtcDateTime
        };
        db.MarkRequests.Add(request);
        await db.SaveChangesAsync(ct);
        audit.Record(AuditAction.CorrectionRequested,"MarkRequest",request.Id);
        foreach(var admin in await (from u in db.Users join ur in db.UserRoles on u.Id equals ur.UserId
            join role in db.Roles on ur.RoleId equals role.Id where u.Active && role.Name==CampusRoles.Administrator
            select u.Id).ToListAsync(ct))
            db.InboxItems.Add(new(){UserId=admin,Topic="Attendance",RelatedArea="corrections",RelatedId=request.Id.ToString(),Message=$"Correction #{request.Id} awaits review.",CreatedUtc=request.RequestedUtc});
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}

public sealed class NoticeService(UniPassDbContext db, TimeProvider clock, Accounts accounts, AuditLog audit)
{
    public async Task DeliverAsync(Guid id, CancellationToken ct)
    {
        if (await db.AttendanceNotices.AnyAsync(n => n.RecordId == id, ct)) return;
        db.AttendanceNotices.Add(new() { RecordId = id, CreatedUtc = clock.GetUtcNow().UtcDateTime });
        var recipient=await (from r in db.AttendanceRecords join u in db.Users on (long?)r.StudentId equals u.StudentId
            where r.Id==id select (Guid?)u.Id).SingleOrDefaultAsync(ct);
        if(recipient.HasValue) db.InboxItems.Add(new(){UserId=recipient.Value,Topic="Attendance",RelatedArea="marks",RelatedId=id.ToString(),Message=$"Attendance recorded. Reference {id}.",CreatedUtc=clock.GetUtcNow().UtcDateTime});
        audit.Record(AuditAction.NoticeCreated, "Attendance", id);
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> RetryAsync(CancellationToken ct)
    {
        var pending = await db.AttendanceRecords.Where(r => !db.AttendanceNotices.Any(n => n.RecordId == r.Id))
            .OrderBy(r => r.RecordedUtc).Select(r => r.Id).Take(50).ToListAsync(ct);
        foreach (var id in pending) await DeliverAsync(id, ct);
        return pending.Count;
    }

    public async Task<List<NoticeView>> MineAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        var student = (await accounts.CurrentAsync(actor)).StudentId;
        return await (from n in db.AttendanceNotices
                      join r in db.AttendanceRecords on n.RecordId equals r.Id
                      where r.StudentId == student
                      orderby n.CreatedUtc descending
                      select new NoticeView(r.Id, DateTime.SpecifyKind(n.CreatedUtc, DateTimeKind.Utc),
                          r.Status.Label())).ToListAsync(ct);
    }
}
