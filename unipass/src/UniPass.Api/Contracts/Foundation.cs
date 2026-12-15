using System.ComponentModel.DataAnnotations;

namespace UniPass.Api.Contracts;

public sealed record HealthResponse(string Status);

public sealed class OfferingQuery
{
    [Required, StringLength(32), RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9._-]*$")]
    public string Term { get; init; } = "";

    [Range(1, 100)]
    public int Limit { get; init; } = 25;
}

public sealed record OfferingResponse(long Id, string CourseCode, string SectionCode, string TermCode);
