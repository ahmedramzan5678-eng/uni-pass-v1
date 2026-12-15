using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;
using UniPass.Api.Security;

namespace UniPass.Api.Application;

public sealed class AcademicService(UniPassDbContext db, IAuthorizationService authorization, Accounts accounts, TimeProvider clock)
{
    private async Task RequireAsync(ClaimsPrincipal actor, AcademicScope scope, long id, CancellationToken ct)
    {
        if (id <= 0) throw new ApiException(400);
        var result = await authorization.AuthorizeAsync(actor, new AcademicResource(scope, id, ct), new OwnResource());
        if (!result.Succeeded) throw new ApiException(403);
    }

    public async Task<ProfileResponse> StudentAsync(ClaimsPrincipal actor, long id, CancellationToken ct)
    {
        await RequireAsync(actor, AcademicScope.Student, id, ct);
        return await db.Students.Where(s => s.Id == id && s.Active)
            .Select(s => new ProfileResponse(s.Id, s.InstitutionalId, s.DisplayName)).SingleAsync(ct);
    }

    public async Task<ProfileResponse> TeacherAsync(ClaimsPrincipal actor, long id, CancellationToken ct)
    {
        await RequireAsync(actor, AcademicScope.Teacher, id, ct);
        return await db.Teachers.Where(t => t.Id == id && t.Active)
            .Select(t => new ProfileResponse(t.Id, t.InstitutionalId, t.DisplayName)).SingleAsync(ct);
    }

    public async Task<List<OfferingResponse>> CoursesAsync(ClaimsPrincipal actor, long id, AcademicScope scope, CancellationToken ct)
    {
        await RequireAsync(actor, scope, id, ct);
        var courses = scope == AcademicScope.Student
            ? db.StudentEnrollments.Where(x => x.StudentId == id).Select(x => x.CourseOfferingId)
            : db.TeachingAssignments.Where(x => x.TeacherId == id).Select(x => x.CourseOfferingId);
        return await db.CourseOfferings.Where(o => courses.Contains(o.Id)).OrderBy(o => o.Id)
            .Select(o => new OfferingResponse(o.Id, o.CourseCode, o.SectionCode, o.TermCode)).ToListAsync(ct);
    }

    private IQueryable<SessionResponse> Sessions(IQueryable<ClassSession> rows)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return rows.OrderBy(x => x.ScheduledStartUtc).Select(x => new SessionResponse(x.Id, x.CourseOfferingId,
            DateTime.SpecifyKind(x.ScheduledStartUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(x.ScheduledEndUtc, DateTimeKind.Utc), x.CancelledUtc != null,
            DateTime.SpecifyKind(x.AttendanceOpensUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(x.AttendanceClosesUtc, DateTimeKind.Utc),
            x.CancelledUtc == null && x.AttendanceOpensUtc <= now && now < x.AttendanceClosesUtc));
    }

    public async Task<List<SessionResponse>> TimetableAsync(ClaimsPrincipal actor, long id, CancellationToken ct)
    {
        await RequireAsync(actor, AcademicScope.Student, id, ct);
        return await Sessions(db.ClassSessions.Where(s => db.StudentEnrollments.Any(e =>
            e.StudentId == id && e.CourseOfferingId == s.CourseOfferingId))).ToListAsync(ct);
    }

    public async Task<List<SessionResponse>> ClassesAsync(ClaimsPrincipal actor, long id, CancellationToken ct)
    {
        await RequireAsync(actor, AcademicScope.Assignment, id, ct);
        var teacher = (await accounts.CurrentAsync(actor)).TeacherId;
        return await Sessions(db.ClassSessions.Where(s => s.CourseOfferingId == id && s.TeacherId == teacher)).ToListAsync(ct);
    }

    public async Task<SessionResponse> SessionAsync(ClaimsPrincipal actor, long id, CancellationToken ct)
    {
        await RequireAsync(actor, AcademicScope.Session, id, ct);
        var teacher = (await accounts.CurrentAsync(actor)).TeacherId;
        return await Sessions(db.ClassSessions.Where(s => s.Id == id && s.TeacherId == teacher))
            .SingleOrDefaultAsync(ct) ?? throw new KeyNotFoundException();
    }
}
