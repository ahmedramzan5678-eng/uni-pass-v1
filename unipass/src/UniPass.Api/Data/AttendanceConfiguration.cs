using Microsoft.EntityFrameworkCore;
using UniPass.Api.Domain;

namespace UniPass.Api.Data;

internal static class AttendanceConfiguration
{
    public static void ConfigureAttendance(this ModelBuilder model)
    {
        const DeleteBehavior restrict = DeleteBehavior.Restrict;
        var face = model.Entity<FaceReference>();
        face.HasKey(x => x.StudentId);
        face.Property(x => x.StudentId).ValueGeneratedNever();
        face.HasOne<Student>().WithOne().HasForeignKey<FaceReference>(x => x.StudentId).OnDelete(restrict);
        face.HasOne<Account>().WithMany().HasForeignKey(x => x.ClerkId).OnDelete(restrict);
        face.Property(x => x.Revision).IsConcurrencyToken();
        face.Property(x => x.ProtectedFeature).HasMaxLength(4096);

        var attempts = model.Entity<AttendanceAttempt>();
        attempts.Property(x => x.State).HasConversion<string>().HasMaxLength(16);
        attempts.Property(x => x.Source).HasMaxLength(16);
        attempts.Property(x => x.Version).IsRowVersion();
        attempts.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(restrict);
        attempts.HasOne<ClassSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(restrict);
        attempts.HasOne<CardAssignment>().WithMany().HasForeignKey(x => x.AssignmentId).OnDelete(restrict);
        attempts.HasOne<TrustedDevice>().WithMany().HasForeignKey(x => x.ReaderId).OnDelete(restrict);
        attempts.HasOne<TrustedDevice>().WithMany().HasForeignKey(x => x.CameraId).OnDelete(restrict);
        attempts.HasIndex(x => new { x.StudentId, x.SessionId, x.State });
        attempts.ToTable(t => t.HasCheckConstraint("CK_Attempt_Validity",
            "[ExpiresUtc] > [StartedUtc] AND [ReaderId] <> [CameraId] AND [Source]='DEMO MODE' AND " +
            "[State] IN ('Pending','Processing','Mismatch','Unavailable','Expired','Denied','Verified')"));

        var records = model.Entity<AttendanceRecord>();
        records.Property(x => x.Version).IsRowVersion();
        records.HasIndex(x => new { x.StudentId, x.SessionId }).IsUnique();
        records.HasOne<AttendanceAttempt>().WithOne()
            .HasPrincipalKey<AttendanceAttempt>(x => new { x.Id, x.StudentId, x.SessionId })
            .HasForeignKey<AttendanceRecord>(x => new { x.AttemptId, x.StudentId, x.SessionId }).OnDelete(restrict);
        records.ToTable(t => t.HasCheckConstraint("CK_Attendance_Status", "[Status] BETWEEN 0 AND 4"));

        var corrections = model.Entity<AttendanceCorrection>();
        corrections.Property(x => x.Reason).HasMaxLength(500);
        corrections.HasOne<AttendanceRecord>().WithMany().HasForeignKey(x => x.RecordId).OnDelete(restrict);
        corrections.HasOne<Teacher>().WithMany().HasForeignKey(x => x.TeacherId).OnDelete(restrict);
        corrections.ToTable(t => t.HasCheckConstraint("CK_Correction_Reason",
            "LEN(TRIM([Reason])) > 0 AND [Previous] <> [Current] AND [Previous] BETWEEN 0 AND 4 AND [Current] BETWEEN 0 AND 4"));

        var notices = model.Entity<AttendanceNotice>();
        notices.HasKey(x => x.RecordId);
        notices.HasOne<AttendanceRecord>().WithOne().HasForeignKey<AttendanceNotice>(x => x.RecordId).OnDelete(restrict);
    }
}
