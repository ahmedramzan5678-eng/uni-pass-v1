using System.ComponentModel.DataAnnotations;

namespace UniPass.Api.Domain;

public sealed class Invitation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(254)] public required string Email { get; set; }
    [MaxLength(32)] public required string Role { get; set; }
    [MaxLength(48)] public string? InstitutionalId { get; set; }
    [MaxLength(32)] public required byte[] Digest { get; set; }
    public byte[]? SealedDelivery { get; set; }
    [MaxLength(16)] public string? DeliveryState { get; set; }
    public Guid? DeliveryId { get; set; }
    public int DeliveryAttempts { get; set; }
    public DateTime? DispatchUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
    [MaxLength(12)] public string Status { get; set; } = "Pending";
    [Timestamp] public byte[] Version { get; set; } = [];
}
public sealed class Department
{
    public long Id { get; set; }
    [MaxLength(100)] public required string Name { get; set; }
}
public sealed class StudyProgram
{
    public long Id { get; set; }
    public long DepartmentId { get; set; }
    [MaxLength(100)] public required string Name { get; set; }
}
public sealed class Classroom
{
    public long Id { get; set; }
    [MaxLength(80)] public required string Name { get; set; }
}
public sealed class Term
{
    [Key, MaxLength(32)] public required string Code { get; set; }
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
}
public sealed class Course
{
    [Key, MaxLength(32)] public required string Code { get; set; }
    [MaxLength(120)] public required string Name { get; set; }
}
public sealed class MarkRequest
{
    public long Id { get; set; }
    public Guid RecordId { get; set; }
    public long TeacherId { get; set; }
    public AttendanceStatus Original { get; set; }
    public AttendanceStatus Proposed { get; set; }
    [MaxLength(500)] public required string Reason { get; set; }
    public DateTime RequestedUtc { get; set; }
    public Guid? ReviewerId { get; set; }
    public DateTime? DecidedUtc { get; set; }
    [MaxLength(500)] public string? Decision { get; set; }
    [MaxLength(12)] public string Status { get; set; } = "Pending";
    [Timestamp] public byte[] Version { get; set; } = [];
}
public sealed class LeaveApplication
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    [MaxLength(40)] public required string Kind { get; set; }
    [MaxLength(500)] public required string Reason { get; set; }
    [MaxLength(12)] public string Status { get; set; } = "Pending";
    [MaxLength(500)] public string? Decision { get; set; }
    public Guid? ReviewerId { get; set; }
    public DateTime SubmittedUtc { get; set; }
    public DateTime? DecidedUtc { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}
public sealed class BookTitle
{
    public long Id { get; set; }
    [MaxLength(180)] public required string Title { get; set; }
    [MaxLength(120)] public required string Author { get; set; }
}
public sealed class BookCopy
{
    public long Id { get; set; }
    public long BookTitleId { get; set; }
    [MaxLength(48)] public required string Barcode { get; set; }
}
public sealed class Loan
{
    public long Id { get; set; }
    public long BookCopyId { get; set; }
    public long StudentId { get; set; }
    public DateTime IssuedUtc { get; set; }
    public DateTime DueUtc { get; set; }
    public DateTime? ReturnedUtc { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}
public sealed class Visit
{
    public Guid? ReviewerId { get; set; }
    public DateTime? ReviewedUtc { get; set; }
    public bool? Approved { get; set; }
    [MaxLength(500)] public string? ReviewReason { get; set; }
    public long Id { get; set; }
    [MaxLength(100)] public required string Visitor { get; set; }
    [MaxLength(100)] public required string Host { get; set; }
    [MaxLength(240)] public required string Purpose { get; set; }
    public DateTime RegisteredUtc { get; set; }
    public DateTime UntilUtc { get; set; }
    public DateTime? EntryUtc { get; set; }
    public DateTime? ExitUtc { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}
public sealed class Complaint
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    [MaxLength(24)] public string? Category { get; set; }
    [MaxLength(120)] public required string Subject { get; set; }
    [MaxLength(1600)] public required string Details { get; set; }
    [MaxLength(12)] public string Status { get; set; } = "Open";
    public DateTime SubmittedUtc { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}
public sealed class CaseReply
{
    public long Id { get; set; }
    public long ComplaintId { get; set; }
    public Guid ActorId { get; set; }
    [MaxLength(1200)] public required string Message { get; set; }
    public DateTime SentUtc { get; set; }
    public bool Resolved { get; set; }
}
public sealed class InboxItem
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    [MaxLength(24)] public string? RelatedArea { get; set; }
    [MaxLength(64)] public string? RelatedId { get; set; }
    [MaxLength(40)] public required string Topic { get; set; }
    [MaxLength(400)] public required string Message { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? ReadUtc { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}
public sealed class AcademicChange
{
    public long Id { get; set; }
    [MaxLength(32)] public required string Kind { get; set; }
    [MaxLength(240)] public required string Description { get; set; }
    public DateTime OccurredUtc { get; set; }
}
