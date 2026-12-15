using Microsoft.AspNetCore.Identity;

namespace UniPass.Api.Domain;

public sealed class Account : IdentityUser<Guid>
{
    public bool Active { get; set; } = true;
    public long? StudentId { get; init; }
    public long? TeacherId { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime? LastLoginUtc { get; set; }
}

public enum DeviceType { Reader, Camera }

public sealed class TrustedDevice
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public DeviceType Type { get; init; }
    public Guid OwnerId { get; init; }
    public required byte[] CredentialHash { get; set; }
    public DateTime RegisteredUtc { get; init; }
    public DateTime? LastSeenUtc { get; set; }
    public DateTime? RevokedUtc { get; set; }
    public byte[] Version { get; init; } = [];
}
