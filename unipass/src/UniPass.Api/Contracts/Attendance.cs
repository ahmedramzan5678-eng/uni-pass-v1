using System.ComponentModel.DataAnnotations;

namespace UniPass.Api.Contracts;

public class CardInput
{
    internal const string DemoCodePattern = @"^DEMO-[A-Z0-9]{4,24}\z";
    [Required, RegularExpression(DemoCodePattern)]
    public required string Code { get; init; }
}

public sealed class IssueCard : CardInput
{
    [Range(1, long.MaxValue)]
    public long StudentId { get; init; }
}

public sealed class ScanRequest : CardInput
{
    [Range(1, long.MaxValue)]
    public long SessionId { get; init; }
}

public sealed class ChangeCard
{
    [Required, RegularExpression("^(Active|Inactive|Lost|Suspended|Replaced|Revoked|Released)$")]
    public required string Status { get; init; }
}

public sealed class CorrectionRequest
{
    [Required, RegularExpression("^(Present|Absent|Late|On Leave|Pending Review)$")]
    public required string Status { get; init; }
    [Required, StringLength(500)]
    public required string Reason { get; init; }
}

public sealed record CardInfo(long Id, string Status, long? StudentId, string Mode);
public sealed record ScanReceipt(Guid CorrelationId, DateTime ExpiresUtc, string Mode, string NextCredential);
public sealed record CaptureReceipt(Guid RecordId, string Status, string Mode, string NextCredential);
public sealed record AttendanceView(Guid Id, long SessionId, long StudentId, DateTime RecordedUtc, string Status, string Mode);
public sealed record NoticeView(Guid RecordId, DateTime CreatedUtc, string Status);
