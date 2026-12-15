using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Domain;

namespace UniPass.Api.Data;

public sealed partial class UniPassDbContext(DbContextOptions<UniPassDbContext> options) : IdentityDbContext<Account, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<FaceReference> FaceReferences => Set<FaceReference>();
    public DbSet<AttendanceAttempt> AttendanceAttempts => Set<AttendanceAttempt>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<AttendanceCorrection> AttendanceCorrections => Set<AttendanceCorrection>();
    public DbSet<AttendanceNotice> AttendanceNotices => Set<AttendanceNotice>();
    public DbSet<TrustedDevice> TrustedDevices => Set<TrustedDevice>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<CourseOffering> CourseOfferings => Set<CourseOffering>();
    public DbSet<StudentEnrollment> StudentEnrollments => Set<StudentEnrollment>();
    public DbSet<TeachingAssignment> TeachingAssignments => Set<TeachingAssignment>();
    public DbSet<ClassSession> ClassSessions => Set<ClassSession>();
    public DbSet<RfidCard> RfidCards => Set<RfidCard>();
    public DbSet<CardAssignment> CardAssignments => Set<CardAssignment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.ConfigureAccess();
        ConfigureCampus(model);
        model.ConfigureAttendance();
        model.ApplyConfiguration(new AuditConfiguration());
        var students = model.Entity<Student>();
        students.Property(x => x.InstitutionalId).HasMaxLength(48);
        students.Property(x => x.DisplayName).HasMaxLength(160);
        students.HasIndex(x => x.InstitutionalId).IsUnique();

        var teachers = model.Entity<Teacher>();
        teachers.Property(x => x.InstitutionalId).HasMaxLength(48);
        teachers.Property(x => x.DisplayName).HasMaxLength(160);
        teachers.HasIndex(x => x.InstitutionalId).IsUnique();

        var offerings = model.Entity<CourseOffering>();
        offerings.Property(x => x.CourseCode).HasMaxLength(32);
        offerings.Property(x => x.SectionCode).HasMaxLength(32);
        offerings.Property(x => x.TermCode).HasMaxLength(32);
        offerings.HasIndex(x => new { x.CourseCode, x.SectionCode, x.TermCode }).IsUnique();

        var enrollments = model.Entity<StudentEnrollment>();
        enrollments.HasKey(x => new { x.StudentId, x.CourseOfferingId });
        enrollments.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        enrollments.HasOne<CourseOffering>().WithMany().HasForeignKey(x => x.CourseOfferingId).OnDelete(DeleteBehavior.Restrict);

        var assignments = model.Entity<TeachingAssignment>();
        assignments.HasKey(x => new { x.TeacherId, x.CourseOfferingId });
        assignments.HasOne<Teacher>().WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
        assignments.HasOne<CourseOffering>().WithMany().HasForeignKey(x => x.CourseOfferingId).OnDelete(DeleteBehavior.Restrict);

        var sessions = model.Entity<ClassSession>();
        sessions.HasOne<TeachingAssignment>().WithMany()
            .HasForeignKey(x => new { x.TeacherId, x.CourseOfferingId }).OnDelete(DeleteBehavior.Restrict);
        sessions.HasIndex(x => new { x.CourseOfferingId, x.ScheduledStartUtc }).IsUnique();
        sessions.Property(x => x.AttendanceOpensUtc).HasComputedColumnSql("DATEADD(minute, -30, [ScheduledStartUtc])", stored: true);
        sessions.Property(x => x.AttendanceClosesUtc).HasComputedColumnSql("DATEADD(minute, 30, [ScheduledStartUtc])", stored: true);
        sessions.Property(x => x.CancellationReason).HasMaxLength(500);
        sessions.Property(x => x.Version).IsRowVersion();
        sessions.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ClassSessions_Schedule", "[ScheduledEndUtc] > [ScheduledStartUtc]");
            t.HasCheckConstraint("CK_ClassSessions_Cancellation",
                "([CancelledUtc] IS NULL AND [CancelledByTeacherId] IS NULL AND [CancellationReason] IS NULL) OR " +
                "([CancelledUtc] IS NOT NULL AND [CancelledByTeacherId] IS NOT NULL AND [CancelledByTeacherId] = [TeacherId] " +
                "AND [CancellationReason] IS NOT NULL AND LEN(TRIM([CancellationReason])) > 0)");
        });

        var cards = model.Entity<RfidCard>();
        cards.Property(x => x.Identifier).HasMaxLength(128);
        cards.HasIndex(x => x.Identifier).IsUnique();
        cards.Property(x => x.Status).HasMaxLength(16);
        cards.ToTable(t => t.HasCheckConstraint("CK_RfidCards_Status",
            "[Status] IN ('Active','Inactive','Suspended','Lost','Replaced','Retired') AND DATALENGTH([Identifier]) > 0"));

        var cardAssignments = model.Entity<CardAssignment>();
        cardAssignments.HasOne<RfidCard>().WithMany().HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Restrict);
        cardAssignments.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        cardAssignments.HasIndex(x => x.CardId).IsUnique().HasFilter("[EndedUtc] IS NULL");
        cardAssignments.ToTable(t => t.HasCheckConstraint("CK_CardAssignments_Dates",
            "[EndedUtc] IS NULL OR [EndedUtc] >= [AssignedUtc]"));
    }
}
