namespace UniPass.Api.Domain;

public enum AttendanceStatus { Present, Absent, Late, OnLeave, PendingReview }

public static class AttendanceVocabulary
{
    public const string DuplicateMessage = "Attendance already marked for this class.";

    public static string Label(this AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present => "Present",
        AttendanceStatus.Absent => "Absent",
        AttendanceStatus.Late => "Late",
        AttendanceStatus.OnLeave => "On Leave",
        AttendanceStatus.PendingReview => "Pending Review",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}

public static class CampusRoles
{
    public const string Student = "Student";
    public const string Teacher = "Teacher";
    public const string Administrator = "Administrator";
    public const string SecurityStaff = "Security Staff";
    public const string Librarian = "Librarian";
}
