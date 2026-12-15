using System.ComponentModel.DataAnnotations;
using UniPass.Api.Domain;

namespace UniPass.Api.Contracts;

public class LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required, StringLength(128)]
    public required string Password { get; init; }
}

public sealed class ProvisionRequest : LoginRequest, IValidatableObject
{
    [Required, OfficialRole]
    public required string Role { get; init; }

    [StringLength(48), RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9._/-]*$")]
    public string? InstitutionalId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if ((Role is CampusRoles.Student or CampusRoles.Teacher) != (InstitutionalId != null) ||
            InstitutionalId is "")
            yield return new ValidationResult("Invalid domain link.", [nameof(InstitutionalId)]);
    }
}

public sealed class OfficialRoleAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is CampusRoles.Student or CampusRoles.Teacher
        or CampusRoles.Administrator or CampusRoles.SecurityStaff or CampusRoles.Librarian;
}

public sealed class ChangeRoleRequest
{
    [Required, OfficialRole]
    public required string Role { get; init; }
}

public sealed class ChangePasswordRequest
{
    [Required, StringLength(128)]
    public required string CurrentPassword { get; init; }
    [Required, StringLength(128, MinimumLength = 12)]
    public required string NewPassword { get; init; }
}

public sealed class RecoveryRequest : LoginRequest
{
    [Required, StringLength(2048)]
    public required string Token { get; init; }
}

public sealed class RegisterDeviceRequest
{
    [Required, StringLength(100), RegularExpression(@"^[\p{L}0-9][\p{L}\p{M}0-9 ._-]*$")]
    public required string Name { get; init; }

    [Required, RegularExpression("^(Reader|Camera)$")]
    public required string Type { get; init; }
}

public sealed record AccountResponse(Guid Id, string Email, string Role, bool Active, long? StudentId, long? TeacherId);
public sealed record StatusResponse(bool Active, DateTime CreatedUtc, DateTime? LastLoginUtc);
public sealed record CsrfResponse(string RequestToken);
public sealed record DeviceReceipt(Guid Id, string Credential);
public sealed record DeviceResponse(Guid Id, string Name, string Type, Guid OwnerId, DateTime RegisteredUtc,
    DateTime? LastSeenUtc, DateTime? RevokedUtc);
public sealed record ProfileResponse(long Id, string InstitutionalId, string DisplayName);
public sealed record SessionResponse(long Id, long OfferingId, DateTime StartUtc, DateTime EndUtc, bool Cancelled, DateTime OpensUtc, DateTime ClosesUtc, bool Active);
