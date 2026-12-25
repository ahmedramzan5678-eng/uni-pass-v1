namespace UniPass.Api.Domain;

public enum AuditAction
{
    DemoSeeded, LoginSucceeded, LoginFailed, Logout, AccountCreated, RoleAssigned, RoleRemoved,
    PasswordChanged, RecoveryIssued, PasswordRecovered, AccountDeactivated, AccessDenied,
    DeviceRegistered, DeviceRevoked, DeviceAuthenticated, DeviceDenied,
    CardRegistered, CardStatusChanged, CardReleased, CardAssigned, FaceEnrolled, FaceWithdrawn,
    ScanRejected, ScanAccepted, CaptureRejected, AttendanceRecorded, AttendanceCorrected, NoticeCreated,
    InvitationCreated, InvitationRevoked, InvitationResent, InvitationRedeemed, PersonChanged,
    AcademicChanged, ManualVerification, CorrectionRequested, CorrectionDecided, LeaveSubmitted,
    LeaveDecided, BookRegistered, CopyRegistered, LoanIssued, LoanReturned, VisitRegistered,
    VisitEntered, VisitExited, ComplaintFiled, ComplaintAnswered, NotificationRead, AnnouncementSent, VisitReviewed, InvitationBounced
}

public sealed class AuditEvent
{
    public long Id { get; init; }
    public Guid? ActorId { get; init; }
    public AuditAction Action { get; init; }
    public required string TargetType { get; init; }
    public required string TargetId { get; init; }
    public DateTime OccurredUtc { get; init; }
    public required string CorrelationId { get; init; }
}
