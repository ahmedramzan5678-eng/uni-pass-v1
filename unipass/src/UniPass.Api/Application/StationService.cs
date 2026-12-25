using System.Data;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Infrastructure;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class StationService(UniPassDbContext db, Devices devices, DemoPolicy policy, TimeProvider clock,
    Enrollment enrollment, AuditLog audit, IServiceScopeFactory scopes, ILogger<StationService> log)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task RequireStationAsync(Guid caller, DeviceType type, string credential, CancellationToken ct)
    {
        var reader = policy.Id("ReaderId");
        var camera = policy.Id("CameraId");
        if (caller != (type == DeviceType.Reader ? reader : camera)) throw new ApiException(403);
        var device = await devices.AuthenticateAsync(caller, credential, ct);
        if (device.Type != type || !await db.TrustedDevices.AsNoTracking().AnyAsync(x =>
                x.Id == (type == DeviceType.Reader ? camera : reader) && x.RevokedUtc == null &&
                x.Type != type && x.OwnerId == device.OwnerId, ct))
            throw new ApiException(403);
    }

    private async Task RequireClassAsync(long student, long session, CancellationToken ct)
    {
        var now = Now;
        if (!await policy.EligibleAsync(student, ct) ||
            !await db.ClassSessions.AnyAsync(s => s.Id == session && s.CancelledUtc == null &&
                s.AttendanceOpensUtc <= now && now < s.AttendanceClosesUtc &&
                db.Teachers.Any(t => t.Id == s.TeacherId && t.Active) &&
                db.StudentEnrollments.Any(e => e.StudentId == student && e.CourseOfferingId == s.CourseOfferingId), ct))
            throw new ApiException(403);
        if (await db.AttendanceRecords.AnyAsync(r => r.SessionId == session && r.StudentId == student, ct))
            throw new AlreadyRecordedException();
        if (await db.AttendanceAttempts.CountAsync(a => a.StudentId == student && a.SessionId == session &&
            a.State == AttemptState.Mismatch, ct) >= 5) throw new ApiException(409);
    }

    public async Task<ScanReceipt> ScanAsync(Guid reader, string credential, ScanRequest input, CancellationToken ct)
    {
        policy.RequireDemo();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await RequireStationAsync(reader, DeviceType.Reader, credential, ct);
            _ = policy.Threshold();
            var identifier = CardService.Identifier(input.Code);
            var link = await db.CardAssignments.AsNoTracking().SingleOrDefaultAsync(x => x.EndedUtc == null &&
                db.RfidCards.Any(c => c.Id == x.CardId && c.Status == "Active" && c.Identifier == identifier), ct)
                ?? throw new ApiException(403);
            await RequireClassAsync(link.StudentId, input.SessionId, ct);
            var reference = await db.FaceReferences.AsNoTracking().SingleOrDefaultAsync(f => f.StudentId == link.StudentId, ct)
                ?? throw new ApiException(403);
            var start = Now;
            if (await db.AttendanceAttempts.AnyAsync(a => a.StudentId == link.StudentId && a.SessionId == input.SessionId &&
                a.ExpiresUtc > start && (a.State == AttemptState.Pending || a.State == AttemptState.Processing), ct))
                throw new ApiException(409);
            var attempt = new AttendanceAttempt
            {
                Id = Guid.NewGuid(), ReaderId = reader, CameraId = policy.Id("CameraId"), AssignmentId = link.Id,
                SessionId = input.SessionId, StudentId = link.StudentId, ReferenceRevision = reference.Revision,
                StartedUtc = start, ExpiresUtc = start.AddSeconds(90), Source = DemoPolicy.Mode
            };
            db.AttendanceAttempts.Add(attempt);
            audit.Record(AuditAction.ScanAccepted, "Attempt", attempt.Id);
            var rotated = await devices.CheckInAsync(reader, credential, ct);
            await tx.CommitAsync(ct);
            return new(attempt.Id, attempt.ExpiresUtc, attempt.Source, rotated.Credential);
        }
        catch (ApiException)
        {
            db.ChangeTracker.Clear();
            audit.Record(AuditAction.ScanRejected, "Reader", reader);
            await db.SaveChangesAsync(ct);
            throw;
        }
    }

    private async Task RequireValidAsync(AttendanceAttempt attempt, CancellationToken ct)
    {
        if (attempt.ExpiresUtc <= Now) throw new ApiException(410);
        if (attempt.ReaderId != policy.Id("ReaderId") || attempt.CameraId != policy.Id("CameraId") ||
            !await db.CardAssignments.AnyAsync(a => a.Id == attempt.AssignmentId && a.EndedUtc == null &&
                a.StudentId == attempt.StudentId && db.RfidCards.Any(c => c.Id == a.CardId && c.Status == "Active"), ct) ||
            !await db.FaceReferences.AnyAsync(f => f.StudentId == attempt.StudentId && f.Revision == attempt.ReferenceRevision, ct))
            throw new ApiException(403);
        await RequireClassAsync(attempt.StudentId, attempt.SessionId, ct);
    }

    public async Task<CaptureReceipt> CaptureAsync(Guid camera, string credential, Guid id, HttpRequest request,
        CancellationToken ct)
    {
        await RequireStationAsync(camera, DeviceType.Camera, credential, ct);
        if (!Guid.TryParseExact(request.Headers["X-Correlation-ID"], "D", out var header) || header != id)
            throw new ApiException(400);
        var attempt = await db.AttendanceAttempts.SingleOrDefaultAsync(a => a.Id == id && a.CameraId == camera, ct)
            ?? throw new KeyNotFoundException();
        if (attempt.State != AttemptState.Pending) throw new ApiException(409);
        await RequireValidAsync(attempt, ct);
        var threshold = policy.Threshold();
        var capture = await CaptureInput.ReadAsync(request, ct);
        // Claim once using SQL rowversion, without holding locks during private inference.
        attempt.State = AttemptState.Processing;
        try { await db.SaveChangesAsync(ct); }
        catch { Array.Clear(capture); throw; }
        db.ChangeTracker.Clear();
        CaptureReceipt receipt;
        try
        {
            var score = await enrollment.CompareAsync(attempt, capture, ct);
            if (!double.IsFinite(score) || score is < -1 or > 1) throw new ApiException(502);
            if (score < threshold) throw new MismatchException();
            receipt = await CommitAsync(id, credential, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            await FailAsync(id, AttemptState.Unavailable, CancellationToken.None);
            throw;
        }
        catch (ApiException failure)
        {
            var state = failure switch
            {
                MismatchException => AttemptState.Mismatch,
                { Status: 410 } => AttemptState.Expired,
                { Status: >= 500 } => AttemptState.Unavailable,
                _ => AttemptState.Denied
            };
            await FailAsync(id, state, ct);
            throw;
        }
        finally { Array.Clear(capture); }

        // A missing notice remains retryable. Never reverse a committed attendance decision.
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<NoticeService>().DeliverAsync(receipt.RecordId, ct);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log.LogWarning("Notice pending for {RecordId} ({Failure})", receipt.RecordId, error.GetType().Name);
        }
        return receipt;
    }

    private async Task FailAsync(Guid id, AttemptState state, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        var attempt = await db.AttendanceAttempts.SingleAsync(x => x.Id == id, ct);
        if (attempt.State != AttemptState.Processing) return;
        attempt.State = state;
        if(state==AttemptState.Mismatch && await db.AttendanceAttempts.CountAsync(x=>x.StudentId==attempt.StudentId &&
            x.SessionId==attempt.SessionId && x.State==AttemptState.Mismatch,ct)==4)
        {
            var owner=await (from session in db.ClassSessions join u in db.Users on (long?)session.TeacherId equals u.TeacherId
                where session.Id==attempt.SessionId select (Guid?)u.Id).SingleOrDefaultAsync(ct);
            if(owner.HasValue) db.InboxItems.Add(new(){UserId=owner.Value,Topic="Attendance",
                Message=$"Pending Review · Session {attempt.SessionId}, student {attempt.StudentId}. Five unsuccessful comparisons.",CreatedUtc=Now});
        }
        audit.Record(AuditAction.CaptureRejected, "Attempt." + state, id);
        await db.SaveChangesAsync(ct);
    }

    private async Task<CaptureReceipt> CommitAsync(Guid id, string credential, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var attempt = await db.AttendanceAttempts.SingleAsync(a => a.Id == id, ct);
        if (attempt.State != AttemptState.Processing) throw new ApiException(409);
        await RequireStationAsync(attempt.CameraId, DeviceType.Camera, credential, ct);
        await RequireValidAsync(attempt, ct);
        attempt.State = AttemptState.Verified;
        var record = new AttendanceRecord
        {
            Id = Guid.NewGuid(), StudentId = attempt.StudentId, SessionId = attempt.SessionId,
            AttemptId = id, RecordedUtc = Now, Status = AttendanceStatus.Present
        };
        db.AttendanceRecords.Add(record);
        audit.Record(AuditAction.AttendanceRecorded, "Attendance", record.Id);
        var rotated = await devices.CheckInAsync(attempt.CameraId, credential, ct);
        await tx.CommitAsync(ct);
        return new(record.Id, record.Status.Label(), attempt.Source, rotated.Credential);
    }
}

public sealed class MismatchException() : ApiException(422);
public sealed class AlreadyRecordedException() : ApiException(409);
