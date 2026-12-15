namespace UniPass.Api.Domain;

public sealed class Student
{
    public long? ProgramId {get;set;}
    public long Id { get; set; }
    public required string InstitutionalId { get; set; }
    public required string DisplayName { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class Teacher
{
    public long? DepartmentId {get;set;}
    [System.ComponentModel.DataAnnotations.MaxLength(100)] public string? Designation {get;set;}
    public long Id { get; set; }
    public required string InstitutionalId { get; set; }
    public required string DisplayName { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class CourseOffering
{
    public long Id { get; set; }
    public required string CourseCode { get; set; }
    public required string SectionCode { get; set; }
    public required string TermCode { get; set; }
}

public sealed class StudentEnrollment
{
    public long StudentId { get; set; }
    public long CourseOfferingId { get; set; }
}

public sealed class TeachingAssignment
{
    public long TeacherId { get; set; }
    public long CourseOfferingId { get; set; }
}

public sealed class ClassSession
{
    public long? RoomId {get;set;}
    public long Id { get; set; }
    public long CourseOfferingId { get; set; }
    public long TeacherId { get; set; }
    public DateTime ScheduledStartUtc { get; set; }
    public DateTime ScheduledEndUtc { get; set; }
    public DateTime AttendanceOpensUtc { get; private set; }
    public DateTime AttendanceClosesUtc { get; private set; }
    public DateTime? CancelledUtc { get; set; }
    public long? CancelledByTeacherId { get; set; }
    public string? CancellationReason { get; set; }
    public byte[] Version { get; set; } = [];
}
