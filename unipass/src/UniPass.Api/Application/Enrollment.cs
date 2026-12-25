using System.Data;
using System.Runtime.InteropServices;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Infrastructure;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class Enrollment(UniPassDbContext db, DemoPolicy policy, IFaceVerifier verifier,
    IDataProtectionProvider protection, TimeProvider clock, AuditLog audit)
{
    private IDataProtector Protector(long student, Guid revision) =>
        protection.CreateProtector("UniPass.SFace.v1", student.ToString(), revision.ToString());

    public async Task EnrollAsync(ClaimsPrincipal actor, long student, HttpRequest request, CancellationToken ct)
    {
        var clerk = policy.Clerk(actor);
        if (request.Headers["X-Demo-Consent"] != "confirmed") throw new ApiException(400);
        await RequireEligibleAsync(student, ct);
        var input = await CaptureInput.ReadAsync(request, ct);
        var revision = Guid.NewGuid();
        byte[] encrypted;
        float[]? feature = null;
        byte[]? raw = null;
        try
        {
            feature = await verifier.EnrollAsync(input, revision, ct);
            raw = MemoryMarshal.AsBytes(feature.AsSpan()).ToArray();
            encrypted = Protector(student, revision).Protect(raw);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(input);
            if (feature != null) Array.Clear(feature);
            if (raw != null) CryptographicOperations.ZeroMemory(raw);
        }
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await RequireEligibleAsync(student, ct);
        if (await db.FaceReferences.AnyAsync(f => f.StudentId == student, ct)) throw new ApiException(409);
        db.FaceReferences.Add(new FaceReference
        {
            StudentId = student, Revision = revision, ProtectedFeature = encrypted,
            ConsentUtc = clock.GetUtcNow().UtcDateTime, ClerkId = clerk
        });
        audit.Record(AuditAction.FaceEnrolled, "Student", student);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task RequireEligibleAsync(long student, CancellationToken ct)
    {
        if (!await policy.EligibleAsync(student, ct) ||
            !await db.CardAssignments.AnyAsync(x => x.StudentId == student && x.EndedUtc == null &&
                db.RfidCards.Any(c => c.Id == x.CardId && c.Status == "Active"), ct))
            throw new ApiException(403);
    }

    public async Task WithdrawAsync(ClaimsPrincipal actor, long student, CancellationToken ct)
    {
        policy.Clerk(actor);
        var existing = await db.FaceReferences.FindAsync([student], ct) ?? throw new KeyNotFoundException();
        db.FaceReferences.Remove(existing);
        audit.Record(AuditAction.FaceWithdrawn, "Student", student);
        await db.SaveChangesAsync(ct);
    }

    public async Task<double> CompareAsync(AttendanceAttempt attempt, byte[] capture, CancellationToken ct)
    {
        var reference = await db.FaceReferences.AsNoTracking().SingleOrDefaultAsync(x =>
            x.StudentId == attempt.StudentId && x.Revision == attempt.ReferenceRevision, ct) ?? throw new ApiException(403);
        byte[] bytes;
        try { bytes = Protector(reference.StudentId, reference.Revision).Unprotect(reference.ProtectedFeature); }
        catch (CryptographicException) { throw new ApiException(503); }
        var feature = MemoryMarshal.Cast<byte, float>(bytes).ToArray();
        CryptographicOperations.ZeroMemory(bytes);
        try { return await verifier.CompareAsync(capture, feature, attempt.Id, ct); }
        finally { Array.Clear(feature); }
    }
}
