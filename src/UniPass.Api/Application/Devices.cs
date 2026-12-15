using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class Devices(UniPassDbContext db, Accounts accounts, AuditLog audit, TimeProvider clock)
{
    private static string NewCredential() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private static byte[] Hash(string credential) => SHA256.HashData(Encoding.UTF8.GetBytes(credential));

    public async Task<DeviceReceipt> RegisterAsync(ClaimsPrincipal actor, RegisterDeviceRequest request, CancellationToken ct)
    {
        var owner = await accounts.CurrentAsync(actor);
        var credential = NewCredential();
        var device = new TrustedDevice
        {
            Id = Guid.NewGuid(), Name = request.Name.Trim(), Type = Enum.Parse<DeviceType>(request.Type),
            OwnerId = owner.Id, RegisteredUtc = clock.GetUtcNow().UtcDateTime, CredentialHash = Hash(credential)
        };
        db.TrustedDevices.Add(device);
        audit.Record(AuditAction.DeviceRegistered, "Device", device.Id);
        await db.SaveChangesAsync(ct);
        return new(device.Id, credential);
    }

    private async Task<TrustedDevice> OwnedAsync(ClaimsPrincipal actor, Guid id, CancellationToken ct)
    {
        var owner = await accounts.CurrentAsync(actor);
        return await db.TrustedDevices.SingleOrDefaultAsync(d => d.Id == id && d.OwnerId == owner.Id, ct)
            ?? throw new KeyNotFoundException();
    }

    public async Task<DeviceResponse> FindAsync(ClaimsPrincipal actor, Guid id, CancellationToken ct)
    {
        var d = await OwnedAsync(actor, id, ct);
        return new(d.Id, d.Name, d.Type.ToString(), d.OwnerId, d.RegisteredUtc, d.LastSeenUtc, d.RevokedUtc);
    }

    public async Task RevokeAsync(ClaimsPrincipal actor, Guid id, CancellationToken ct)
    {
        var device = await OwnedAsync(actor, id, ct);
        if (device.RevokedUtc != null) throw new ApiException(409);
        device.RevokedUtc = clock.GetUtcNow().UtcDateTime;
        audit.Record(AuditAction.DeviceRevoked, "Device", id);
        await db.SaveChangesAsync(ct);
    }

    public async Task<TrustedDevice> AuthenticateAsync(Guid id, string? credential, CancellationToken ct)
    {
        var device = await db.TrustedDevices.SingleOrDefaultAsync(x => x.Id == id && x.RevokedUtc == null, ct);
        if (device == null || credential?.Length != 64 ||
            !CryptographicOperations.FixedTimeEquals(device.CredentialHash, Hash(credential)) ||
            await accounts.EligibleRoleAsync(await db.Users.FindAsync([device.OwnerId], ct), ct) != CampusRoles.Administrator)
        {
            audit.Record(AuditAction.DeviceDenied, "Device", id);
            await db.SaveChangesAsync(ct);
            throw new ApiException(401);
        }
        return device;
    }

    public async Task<DeviceReceipt> CheckInAsync(Guid id, string? credential, CancellationToken ct)
    {
        var device = await AuthenticateAsync(id, credential, ct);
        // Rotate atomically. The rowversion permits at most one winner for each credential.
        var replacement = NewCredential();
        device.CredentialHash = Hash(replacement);
        device.LastSeenUtc = clock.GetUtcNow().UtcDateTime;
        audit.Record(AuditAction.DeviceAuthenticated, "Device", id);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new ApiException(401); }
        return new(id, replacement);
    }
}
