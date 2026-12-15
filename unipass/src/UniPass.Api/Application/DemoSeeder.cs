using System.Data;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;
using UniPass.Api.Domain;

namespace UniPass.Api.Application;

public sealed class DemoSeeder(UniPassDbContext db, IHostEnvironment environment, AuditLog audit, TimeProvider clock)
{
    public async Task SeedAsync(CancellationToken ct)
    {
        if (!environment.IsDevelopment()) throw new InvalidOperationException("Development only.");
        if (string.Equals(db.Database.GetDbConnection().Database.Trim(), "UniPassDevelopment", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use an isolated demo catalog.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await db.AuditEvents.AnyAsync(x => x.Action == AuditAction.DemoSeeded && x.TargetId == "DEMO-V1", ct))
            return;

        var students = Enumerable.Range(1, 5).Select(n => new Student
        {
            InstitutionalId = $"DEMO-S{n:00}", DisplayName = $"Synthetic student {n}"
        }).ToArray();
        var teacher = new Teacher { InstitutionalId = "DEMO-T01", DisplayName = "Synthetic teacher 1" };
        var offerings = new[] { "DEMO101", "DEMO102" }.Select(code =>
            new CourseOffering { CourseCode = code, SectionCode = "DEMO", TermCode = "DEMO-V1" }).ToArray();

        // Reject collisions instead of treating existing people as demo accounts.
        var ids = students.Select(x => x.InstitutionalId).ToArray();
        if (await db.Students.AnyAsync(x => ids.Contains(x.InstitutionalId), ct) ||
            await db.Teachers.AnyAsync(x => x.InstitutionalId == teacher.InstitutionalId, ct) ||
            await db.CourseOfferings.AnyAsync(x => x.TermCode == "DEMO-V1", ct))
            throw new InvalidOperationException("Demo identifiers already in use.");

        db.Students.AddRange(students);
        db.Teachers.Add(teacher);
        db.CourseOfferings.AddRange(offerings);
        await db.SaveChangesAsync(ct);

        var now = clock.GetUtcNow().UtcDateTime;
        var start = now.Date.AddHours(now.Hour).AddMinutes(now.Minute);
        foreach (var course in offerings)
        {
            db.TeachingAssignments.Add(new() { TeacherId = teacher.Id, CourseOfferingId = course.Id });
            foreach (var student in students)
                db.StudentEnrollments.Add(new() { StudentId = student.Id, CourseOfferingId = course.Id });
            db.ClassSessions.Add(new()
            {
                TeacherId = teacher.Id, CourseOfferingId = course.Id,
                ScheduledStartUtc = start, ScheduledEndUtc = start.AddHours(1)
            });
            start = start.AddDays(1);
        }
        audit.Record(AuditAction.DemoSeeded, "Term", "DEMO-V1");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
