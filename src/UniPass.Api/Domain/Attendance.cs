namespace UniPass.Api.Domain;

public sealed class FaceReference
{
    public long StudentId { get; init; }
    public Guid Revision { get; set; }
    public required byte[] ProtectedFeature { get; set; }
    public DateTime ConsentUtc { get; set; }
    public Guid ClerkId { get; set; }
}

public enum AttemptState { Pending, Processing, Mismatch, Unavailable, Expired, Denied, Verified }

public sealed class AttendanceAttempt
{
    public Guid Id { get; init; }
    public long StudentId { get; init; }
    public long SessionId { get; init; }
    public long AssignmentId { get; init; }
    public Guid ReaderId { get; init; }
    public Guid CameraId { get; init; }
    public Guid ReferenceRevision { get; init; }
    public DateTime StartedUtc { get; init; }
    public DateTime ExpiresUtc { get; init; }
    public required string Source { get; init; }
    public AttemptState State { get; set; }
    public byte[] Version { get; init; } = [];
}

public sealed class AttendanceRecord
{
    public Guid Id { get; init; }
    public Guid? AttemptId { get; init; }
    public long? VerifiedByTeacherId {get;init;}
    public string? ManualReason {get;init;}
    public long StudentId { get; init; }
    public long SessionId { get; init; }
    public DateTime RecordedUtc { get; init; }
    public AttendanceStatus Status { get; set; }
    public byte[] Version { get; init; } = [];
}

public sealed class AttendanceCorrection
{
    public long Id { get; init; }
    public Guid RecordId { get; init; }
    public long TeacherId { get; init; }
    public required string Reason { get; init; }
    public AttendanceStatus Previous { get; init; }
    public AttendanceStatus Current { get; init; }
    public DateTime ChangedUtc { get; init; }
}

// The committed record itself is the durable work item until a notice exists.
public sealed class AttendanceNotice
{
    public Guid RecordId { get; init; }
    public DateTime CreatedUtc { get; init; }
}
