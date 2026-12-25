using Microsoft.EntityFrameworkCore;
using UniPass.Api.Domain;

namespace UniPass.Api.Data;

public sealed partial class UniPassDbContext
{
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<StudyProgram> StudyPrograms => Set<StudyProgram>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Term> Terms => Set<Term>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<MarkRequest> MarkRequests => Set<MarkRequest>();
    public DbSet<LeaveApplication> LeaveApplications => Set<LeaveApplication>();
    public DbSet<BookTitle> BookTitles => Set<BookTitle>();
    public DbSet<BookCopy> BookCopies => Set<BookCopy>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<CaseReply> CaseReplies => Set<CaseReply>();
    public DbSet<InboxItem> InboxItems => Set<InboxItem>();
    public DbSet<AcademicChange> AcademicChanges => Set<AcademicChange>();

    private static void ConfigureCampus(ModelBuilder m)
    {
        const DeleteBehavior keep = DeleteBehavior.Restrict;
        m.Entity<Student>().HasOne<StudyProgram>().WithMany().HasForeignKey(x => x.ProgramId).OnDelete(keep);
        m.Entity<Teacher>().HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(keep);
        m.Entity<ClassSession>().HasOne<Classroom>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(keep);
        m.Entity<ClassSession>().HasIndex(x => new { x.RoomId, x.ScheduledStartUtc });
        m.Entity<ClassSession>().HasIndex(x => new { x.TeacherId, x.ScheduledStartUtc });
        m.Entity<Department>().HasIndex(x => x.Name).IsUnique();
        m.Entity<StudyProgram>().HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(keep);
        m.Entity<StudyProgram>().HasIndex(x => new { x.DepartmentId, x.Name }).IsUnique();
        m.Entity<Classroom>().HasIndex(x => x.Name).IsUnique();
        m.Entity<Term>().ToTable(t => t.HasCheckConstraint("CK_Term_Dates", "[Start] <= [End]"));
        var invitations = m.Entity<Invitation>();
        invitations.HasIndex(x => x.DeliveryId).IsUnique().HasFilter("[DeliveryId] IS NOT NULL");
        invitations.HasIndex(x => x.DispatchUtc).HasFilter("[DispatchUtc] IS NOT NULL");
        invitations.HasIndex(x => x.Email).IsUnique().HasFilter("[Status]='Pending'");
        invitations.HasIndex(x => new { x.Role, x.InstitutionalId }).IsUnique().HasFilter("[Status]='Pending' AND [InstitutionalId] IS NOT NULL");
        invitations.ToTable(t => t.HasCheckConstraint("CK_Invitation", "[Status] IN ('Pending','Used','Revoked') AND DATALENGTH([Digest])=32 AND (([Role] IN ('Student','Teacher') AND [InstitutionalId] IS NOT NULL) OR ([Role] IN ('Administrator','Security Staff','Librarian') AND [InstitutionalId] IS NULL))"));
        var leave = m.Entity<LeaveApplication>();
        leave.HasOne<Account>().WithMany().HasForeignKey(x => x.UserId).OnDelete(keep);
        leave.HasOne<Account>().WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(keep);
        leave.HasIndex(x => new { x.UserId, x.Start, x.End });
        const string reviewed = "(([Status]='Pending' AND [ReviewerId] IS NULL AND [DecidedUtc] IS NULL AND [Decision] IS NULL) OR ([Status] IN ('Approved','Rejected') AND [ReviewerId] IS NOT NULL AND [DecidedUtc] IS NOT NULL AND [Decision] IS NOT NULL))";
        leave.ToTable(t => t.HasCheckConstraint("CK_Leave", "[Start]<=[End] AND " + reviewed));
        var marks = m.Entity<AttendanceRecord>();
        marks.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(keep);
        marks.HasOne<ClassSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(keep);
        marks.HasOne<Teacher>().WithMany().HasForeignKey(x => x.VerifiedByTeacherId).OnDelete(keep);
        marks.Property(x => x.ManualReason).HasMaxLength(500);
        marks.ToTable(t => t.HasCheckConstraint("CK_Attendance_Proof",
            "([AttemptId] IS NOT NULL AND [VerifiedByTeacherId] IS NULL AND [ManualReason] IS NULL) OR " +
            "([AttemptId] IS NULL AND [VerifiedByTeacherId] IS NOT NULL AND [ManualReason] IS NOT NULL AND LEN(TRIM([ManualReason]))>0)"));
        var requests = m.Entity<MarkRequest>();
        requests.HasOne<AttendanceRecord>().WithMany().HasForeignKey(x => x.RecordId).OnDelete(keep);
        requests.HasOne<Teacher>().WithMany().HasForeignKey(x => x.TeacherId).OnDelete(keep);
        requests.HasOne<Account>().WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(keep);
        requests.HasIndex(x => x.RecordId).IsUnique().HasFilter("[Status]='Pending'");
        requests.ToTable(t => t.HasCheckConstraint("CK_MarkReview", "[Proposed] BETWEEN 0 AND 4 AND [Original] BETWEEN 0 AND 4 AND [Original]<>[Proposed] AND " + reviewed));
        m.Entity<BookTitle>().HasIndex(x => new { x.Title, x.Author }).IsUnique();
        m.Entity<BookCopy>().HasOne<BookTitle>().WithMany().HasForeignKey(x => x.BookTitleId).OnDelete(keep);
        m.Entity<BookCopy>().HasIndex(x => x.Barcode).IsUnique();
        var loans = m.Entity<Loan>();
        loans.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(keep);
        loans.HasOne<BookCopy>().WithMany().HasForeignKey(x => x.BookCopyId).OnDelete(keep);
        loans.HasIndex(x => x.BookCopyId).IsUnique().HasFilter("[ReturnedUtc] IS NULL");
        loans.HasIndex(x => new { x.StudentId, x.DueUtc });
        loans.ToTable(t => t.HasCheckConstraint("CK_Loan_Dates", "[DueUtc]>[IssuedUtc] AND ([ReturnedUtc] IS NULL OR [ReturnedUtc]>=[IssuedUtc])"));
        m.Entity<Visit>().HasOne<Account>().WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(keep);
        m.Entity<Visit>().ToTable(t => t.HasCheckConstraint("CK_Visit_Review", "([ReviewedUtc] IS NULL AND [ReviewerId] IS NULL AND [Approved] IS NULL AND [ReviewReason] IS NULL AND [EntryUtc] IS NULL) OR ([ReviewedUtc] IS NOT NULL AND [ReviewerId] IS NOT NULL AND [Approved] IS NOT NULL AND [ReviewReason] IS NOT NULL AND ([EntryUtc] IS NULL OR [Approved]=1))"));
        m.Entity<Visit>().HasIndex(x => new { x.ExitUtc, x.EntryUtc });
        m.Entity<Visit>().ToTable(t => t.HasCheckConstraint("CK_Visit_Dates", "[UntilUtc]>[RegisteredUtc] AND ([EntryUtc] IS NULL OR ([EntryUtc]>=[RegisteredUtc] AND [EntryUtc]<[UntilUtc])) AND ([ExitUtc] IS NULL OR ([EntryUtc] IS NOT NULL AND [ExitUtc]>=[EntryUtc]))"));
        m.Entity<Complaint>().ToTable(t => t.HasCheckConstraint("CK_Complaint_Category",
            "[Category] IS NULL OR [Category] IN ('Academic','Attendance','Library','Campus Services','Other')"));
        m.Entity<InboxItem>().ToTable(t => t.HasCheckConstraint("CK_Inbox_Related",
            "([RelatedArea] IS NULL AND [RelatedId] IS NULL) OR ([RelatedArea] IS NOT NULL AND [RelatedId] IS NOT NULL AND LEN([RelatedId])>0 AND [RelatedArea] IN ('marks','corrections','cases','leave','loans','visits','sessions','enrollments','assignments'))"));
        m.Entity<AuditEvent>().HasIndex(a=>new{a.TargetId,a.OccurredUtc});
        m.Entity<Complaint>().HasOne<Account>().WithMany().HasForeignKey(x => x.UserId).OnDelete(keep);
        m.Entity<Complaint>().ToTable(t => t.HasCheckConstraint("CK_Case_Status", "[Status] IN ('Open','Responded','Resolved')"));
        m.Entity<CaseReply>().HasOne<Complaint>().WithMany().HasForeignKey(x => x.ComplaintId).OnDelete(keep);
        m.Entity<CaseReply>().HasOne<Account>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(keep);
        m.Entity<InboxItem>().HasOne<Account>().WithMany().HasForeignKey(x => x.UserId).OnDelete(keep);
        m.Entity<InboxItem>().HasIndex(x => new { x.UserId, x.ReadUtc, x.CreatedUtc });
    }
}
