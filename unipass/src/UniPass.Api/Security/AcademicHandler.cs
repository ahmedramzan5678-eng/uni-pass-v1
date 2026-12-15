using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;
using UniPass.Api.Domain;

namespace UniPass.Api.Security;

public enum AcademicScope { Student, Teacher, Assignment, Session }
public sealed record AcademicResource(AcademicScope Scope, long Id, CancellationToken Cancellation);
public sealed class OwnResource : IAuthorizationRequirement;

public sealed class AcademicHandler(UniPassDbContext db) : AuthorizationHandler<OwnResource, AcademicResource>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, OwnResource requirement,
        AcademicResource resource)
    {
        if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var account)) return;
        var ct = resource.Cancellation;
        var id = resource.Id;
        var caller = db.Users.Where(u => u.Id == account && u.Active);
        var allowed = resource.Scope == AcademicScope.Student
            ? context.User.IsInRole(CampusRoles.Student) &&
              await caller.AnyAsync(u => u.StudentId == id && db.Students.Any(s => s.Id == id && s.Active), ct)
            : context.User.IsInRole(CampusRoles.Teacher) && await caller
                .Where(u => db.Teachers.Any(t => t.Id == u.TeacherId && t.Active))
                .AnyAsync(u =>
                    (resource.Scope == AcademicScope.Teacher && u.TeacherId == id) ||
                    (resource.Scope == AcademicScope.Assignment && db.TeachingAssignments.Any(a =>
                        a.CourseOfferingId == id && a.TeacherId == u.TeacherId)) ||
                    (resource.Scope == AcademicScope.Session && db.ClassSessions.Any(s =>
                        s.Id == id && s.TeacherId == u.TeacherId)), ct);
        if (allowed) context.Succeed(requirement);
    }
}
