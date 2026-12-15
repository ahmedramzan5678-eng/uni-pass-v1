using Microsoft.AspNetCore.TestHost;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Infrastructure;
using UniPass.Api.Middleware;
using Xunit;

namespace UniPass.Tests;

public sealed class AttendanceSafetyTests
{
    // Deterministic downstream outcomes for negative paths. The companion live test uses real SFace.
    private sealed class Probe : IFaceVerifier
    {
        public Func<CancellationToken, Task<double>> Verify = _ => Task.FromResult(1d);
        public Task CheckAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<float[]> EnrollAsync(byte[] image, Guid correlation, CancellationToken ct) =>
            Task.FromResult(Enumerable.Repeat(0.25f, 128).ToArray());
        public Task<double> CompareAsync(byte[] image, float[] reference, Guid correlation, CancellationToken ct) => Verify(ct);
    }

    private static Task<DemoRig> Start(Probe probe) =>
        DemoRig.StartAsync(b => b.Services.AddSingleton<IFaceVerifier>(probe));

    [SqlFact]
    public async Task FiveCardsAndOffboardingPreserveAssignmentHistory()
    {
        await using var r = await Start(new());
        var admin = r.Operator;
        var card = await r.IssueAsync();
        for (int i = 2; i <= 5; i++)
        {
            var person = await admin.CreateAsync($"demo{i}@example.invalid", r.Password, CampusRoles.Student, $"DEMO-S{i:00}");
            await admin.ExpectAsync(200, "POST", DemoRig.Cards, new { code = $"DEMO-{i:0000}", studentId = person.StudentId });
        }
        Assert.Equal(5, await r.Db.CardAssignments.Select(x => x.StudentId).Distinct().CountAsync());
        Assert.Equal(5, await r.Db.RfidCards.CountAsync());
        await admin.ExpectAsync(409, "POST", DemoRig.Cards, new { code = "DEMO-0001", studentId = r.Student });
        await admin.ExpectAsync(409, "POST", DemoRig.Cards, new { code = "DEMO-0999", studentId = r.Student });
        Assert.Equal(5, await r.Db.RfidCards.CountAsync());
        var path = DemoRig.Cards + "/" + card.Id;
        await admin.ExpectAsync(400, "PUT", path, new { status = "invented" });
        await admin.ExpectAsync(200, "PUT", path, new { status = "Released" });
        await r.Machine.ExpectAsync(403, "POST", r.Scan, r.ScanBody(), credential: r.Reader.Credential);
        await r.IssueAsync();
        await r.Machine.ExpectAsync(403, "POST", r.Scan, r.ScanBody(), credential: r.Reader.Credential);
        Assert.Equal(2, await r.Db.CardAssignments.CountAsync(x => x.CardId == card.Id));
        Assert.Equal(1, await r.Db.CardAssignments.CountAsync(x => x.CardId == card.Id && x.EndedUtc == null));
        await admin.ExpectAsync(200, "POST", r.Reference, DemoRig.Upload(DemoRig.Image, consent: true));
        await r.Machine.ExpectAsync(400, "POST", r.Scan, r.ScanBody("invalid"), credential: r.Reader.Credential);
        await r.Machine.ExpectAsync(403, "POST", r.Scan, r.ScanBody("DEMO-9999"), credential: r.Reader.Credential);
        foreach (var state in new[] { "Inactive", "Suspended", "Lost" })
        {
            await admin.ExpectAsync(200, "PUT", path, new { status = state });
            await r.Machine.ExpectAsync(403, "POST", r.Scan, r.ScanBody(), credential: r.Reader.Credential);
        }
        await admin.ExpectAsync(409, "PUT", path, new { status = "Active" });
        await admin.ExpectAsync(409, "POST", DemoRig.Cards, new { code = "DEMO-0001", studentId = r.Student });
        var replacement = await r.IssueAsync("DEMO-9090");
        await admin.ExpectAsync(200, "PUT", DemoRig.Cards + "/" + replacement.Id, new { status = "Revoked" });
        await r.Machine.ExpectAsync(403, "POST", r.Scan, r.ScanBody("DEMO-9090"), credential: r.Reader.Credential);
        Assert.False(await r.Db.AttendanceRecords.AnyAsync());
        Assert.True(await r.Db.AuditEvents.AnyAsync(e => e.Action == AuditAction.ScanRejected));
    }

    [SqlFact]
    public async Task ServerWindowExpiryWrongStationAndCancelledClassFailClosed()
    {
        await using var r = await Start(new());
        await r.PrepareAsync();
        var start = r.Clock.Now;
        using var student = Browser.Connect(r.App);
        await student.LoginAsync("demo1@example.invalid", r.Password);
        var path = $"/api/students/{r.Student}/timetable";
        foreach (var (offset, active) in new[] { (-31, false), (-30, true), (20, true), (30, false) })
        {
            r.Clock.Now = start.AddMinutes(offset);
            var sessions = await student.ReadAsync<SessionResponse[]>("GET", path);
            Assert.Equal(active, sessions.Single(s => s.Id == r.Session).Active);
            if (!active) await r.Machine.ExpectAsync(403, "POST", r.Scan, r.ScanBody(), credential: r.Reader.Credential);
        }
        r.Clock.Now = start;
        await student.ExpectAsync(401, "POST", r.Scan, r.ScanBody(), credential: r.Reader.Credential);
        await r.Machine.ExpectAsync(403, "POST", $"/api/station/{r.Camera.Id}/scan", r.ScanBody(), credential: r.Camera.Credential);
        await r.Machine.ExpectAsync(401, "POST", r.Scan, r.ScanBody(), credential: Browser.Password());
        var attempt = await r.BeginAsync();
        r.Clock.Now = start.AddSeconds(91);
        using var expired = await r.SubmitAsync(attempt.CorrelationId);
        Assert.Equal(HttpStatusCode.Gone, expired.StatusCode);
        var session = await r.Db.ClassSessions.SingleAsync(s => s.Id == r.Session);
        session.CancelledByTeacherId = session.TeacherId;
        session.CancellationReason = "Cancelled fixture";
        session.CancelledUtc = r.Clock.Now.UtcDateTime;
        await r.Db.SaveChangesAsync();
        await r.Machine.ExpectAsync(403, "POST", r.Scan, r.ScanBody(), credential: r.Reader.Credential);
        Assert.False(await r.Db.AttendanceRecords.AnyAsync());
    }

    [SqlFact]
    public async Task FailuresAndFifthMismatchDoNotCreateAttendance()
    {
        var probe = new Probe();
        await using var rig = await Start(probe);
        await rig.PrepareAsync();
        foreach (var status in new[] { 502, 503, 504 })
        {
            var attempt = await rig.BeginAsync();
            probe.Verify = _ => throw new ApiException(status);
            using var result = await rig.SubmitAsync(attempt.CorrelationId);
            Assert.Equal(status, (int)result.StatusCode);
        }
        probe.Verify = _ => Task.FromResult(0.01);
        for (var i = 0; i < 5; i++)
        {
            var attempt = await rig.BeginAsync();
            using var fail = await rig.SubmitAsync(attempt.CorrelationId);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, fail.StatusCode);
            using var replay = await rig.SubmitAsync(attempt.CorrelationId);
            Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
        }
        await rig.Machine.ExpectAsync(409, "POST", rig.Scan, rig.ScanBody(), credential: rig.Reader.Credential);
        Assert.Equal(5, await rig.Db.AttendanceAttempts.CountAsync(x => x.State == AttemptState.Mismatch));
        Assert.Equal(3, await rig.Db.AttendanceAttempts.CountAsync(x => x.State == AttemptState.Unavailable));
        Assert.False(await rig.Db.AttendanceRecords.AnyAsync());
    }

    [SqlFact]
    public async Task RevokingReaderDuringInferencePreventsCommit()
    {
        var probe = new Probe();
        await using var r = await Start(probe);
        await r.PrepareAsync();
        var attempt = await r.BeginAsync();
        probe.Verify = async _ =>
        {
            await r.Operator.ExpectAsync(200, "POST", DemoRig.Devices + "/" + r.Reader.Id + "/revoke");
            return 1;
        };
        using var response = await r.SubmitAsync(attempt.CorrelationId);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await r.Db.AttendanceRecords.AnyAsync());
    }

    [SqlFact]
    public async Task WithdrawalAndCardSuspensionInvalidateOutstandingScans()
    {
        var probe = new Probe();
        await using var r = await Start(probe);
        var card = await r.PrepareAsync();
        var attempt = await r.BeginAsync();
        probe.Verify = async _ =>
        {
            await r.Operator.ExpectAsync(200, "DELETE", r.Reference);
            return 1;
        };
        using var withdrawn = await r.SubmitAsync(attempt.CorrelationId);
        Assert.Equal(HttpStatusCode.Forbidden, withdrawn.StatusCode);
        await r.Operator.ExpectAsync(200, "POST", r.Reference, DemoRig.Upload(DemoRig.Image, consent: true));
        var second = await r.BeginAsync();
        await r.Operator.ExpectAsync(200, "PUT", DemoRig.Cards + "/" + card.Id, new { status = "Suspended" });
        using var suspended = await r.SubmitAsync(second.CorrelationId);
        Assert.Equal(HttpStatusCode.Forbidden, suspended.StatusCode);
        Assert.False(await r.Db.AttendanceRecords.AnyAsync());
    }

    [SqlFact]
    public async Task ClerkOnlyEnrollmentNonOwnerAccessAndStudentDeactivation()
    {
        await using var rig = await Start(new());
        await rig.PrepareAsync();
        var password = Browser.Password();
        var operator2 = await rig.Operator.CreateAsync("other-clerk@example.invalid", password, CampusRoles.Administrator);
        using var other = Browser.Connect(rig.App);
        await other.LoginAsync(operator2.Email, password);
        await other.ExpectAsync(403, "POST", rig.Reference, DemoRig.Upload(DemoRig.Image, consent: true));
        await other.ExpectAsync(403, "DELETE", rig.Reference);
        var different = await other.ReadAsync<DeviceReceipt>("POST", DemoRig.Devices, new { type = "Camera", name = "Other camera" }, 201);
        rig.App.Configuration["Demo:CameraId"] = different.Id.ToString();
        await rig.Machine.ExpectAsync(403, "POST", rig.Scan, rig.ScanBody(), credential: rig.Reader.Credential);
        rig.App.Configuration["Demo:CameraId"] = rig.Camera.Id.ToString();
        var scan = await rig.BeginAsync();
        var target = await rig.Db.Users.SingleAsync(x => x.StudentId == rig.Student);
        await rig.Operator.ExpectAsync(200, "POST", $"/api/admin/accounts/{target.Id}/deactivate");
        using var result = await rig.SubmitAsync(scan.CorrelationId);
        Assert.Equal(HttpStatusCode.Forbidden, result.StatusCode);
        Assert.False(await rig.Db.AttendanceRecords.AnyAsync());
    }

    [SqlFact]
    public async Task UnassignedTeacherAndSecondStudentCannotSeeOrCorrect()
    {
        await using var rig = await Start(new());
        await rig.PrepareAsync();
        var scan = await rig.BeginAsync();
        using var receipt = await rig.SubmitAsync(scan.CorrelationId);
        Assert.Equal(HttpStatusCode.OK, receipt.StatusCode);
        var record = await rig.Db.AttendanceRecords.SingleAsync();
        rig.Db.Teachers.Add(new Teacher { InstitutionalId = "DEMO-ALT", DisplayName = "Test teacher" });
        await rig.Db.SaveChangesAsync();
        foreach (var (name, role, link) in new[]
        {
            ("unassigned", CampusRoles.Teacher, "DEMO-ALT"), ("second", CampusRoles.Student, "DEMO-S02"),
            ("sec", CampusRoles.SecurityStaff, (string?)null), ("lib", CampusRoles.Librarian, null)
        })
        {
            var person = await rig.Operator.CreateAsync(name + "@example.invalid", rig.Password, role, link);
            using var client = Browser.Connect(rig.App);
            await client.LoginAsync(person.Email, rig.Password);
            await client.ExpectAsync(403, "GET", "/api/attendance/sessions/" + rig.Session);
            await client.ExpectAsync(403, "POST", $"/api/attendance/{record.Id}/corrections",
                new { status = "Late", reason = "Out of scope" });
            await client.ExpectAsync(403, "POST", DemoRig.Cards, new { });
            await client.ExpectAsync(403, "POST", DemoRig.Admin + "notices/retry");
            await client.ExpectAsync(403, "DELETE", rig.Reference);
            if (role == CampusRoles.Student)
            {
                Assert.Empty(await client.ReadAsync<AttendanceView[]>("GET", "/api/attendance/mine"));
                Assert.Empty(await client.ReadAsync<NoticeView[]>("GET", "/api/attendance/notices"));
                await client.ExpectAsync(400, "GET", "/api/attendance/mine?studentId=" + rig.Student);
            }
            else await client.ExpectAsync(403, "GET", "/api/attendance/mine");
        }
        Assert.False(await rig.Db.AttendanceCorrections.AnyAsync());
    }

    private sealed class NoticeFault : SaveChangesInterceptor
    {
        private int remaining = 1;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<AttendanceNotice>().Any() &&
                Interlocked.Exchange(ref remaining, 0) == 1) throw new IOException("Simulated notice interruption");
            return base.SavingChangesAsync(eventData, result, ct);
        }
    }

    [SqlFact]
    public async Task ConcurrentCaptureAndNoticeRecoveryAreIdempotent()
    {
        var fault = new NoticeFault();
        var probe = new Probe { Verify = async ct => { await Task.Delay(100, ct); return 1; } };
        await using var r = await DemoRig.StartAsync(b =>
        {
            b.Services.AddSingleton<IFaceVerifier>(probe);
            b.Services.ConfigureDbContext<UniPassDbContext>(o => o.AddInterceptors(fault));
        });
        await r.PrepareAsync();
        var scan = await r.BeginAsync();
        var replies = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            using var device = Browser.Connect(r.App);
            using var result = await device.SendAsync("POST", r.Capture(scan.CorrelationId),
                DemoRig.Upload(DemoRig.Image, scan.CorrelationId), credential: r.Camera.Credential);
            return (int)result.StatusCode;
        }));
        Assert.Single(replies, code => code == 200);
        Assert.All(replies, code => Assert.Contains(code, new[] { 200, 401, 409 }));
        var record = await r.Db.AttendanceRecords.SingleAsync();
        Assert.Empty(await r.Db.AttendanceNotices.ToListAsync());
        var retry = DemoRig.Admin + "notices/retry";
        Assert.Equal(1, await r.Operator.ReadAsync<int>("POST", retry));
        Assert.Equal(0, await r.Operator.ReadAsync<int>("POST", retry));
        Assert.Equal(1, await r.Db.AttendanceNotices.CountAsync());
        Assert.Single(await r.Db.AuditEvents.Where(e => e.Action == AuditAction.AttendanceRecorded).ToListAsync());
        var err = await Assert.ThrowsAsync<SqlException>(() => r.Db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT AttendanceRecords (Id,AttemptId,StudentId,SessionId,RecordedUtc,Status) SELECT NEWID(),AttemptId,StudentId,SessionId,RecordedUtc,Status FROM AttendanceRecords WHERE Id={record.Id}"));
        Assert.Contains(err.Number, new[] { 2601, 2627 });
        var blocked = await Assert.ThrowsAsync<SqlException>(() => r.Db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM AttendanceAttempts WHERE Id={record.AttemptId}"));
        Assert.Equal(547, blocked.Number);
    }

    [SqlFact]
    public async Task Stage4SqlIsRepeatableAfterInterruptedUpgrade()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("IdentityAndDevices");
        await db.Database.ExecuteSqlRawAsync("INSERT Students(InstitutionalId, DisplayName, Active) VALUES ('BEFORE','Synthetic',1)");
        var sql = migrator.GenerateScript("IdentityAndDevices", "Stage4Attendance", MigrationsSqlGenerationOptions.Idempotent);
        Assert.DoesNotContain("DROP ", sql);
        Assert.DoesNotContain("ALTER TABLE", sql);
        var batch = sql[..sql.LastIndexOf("GO", StringComparison.Ordinal)];
        await db.Database.ExecuteSqlRawAsync(batch.Replace("COMMIT;", "ROLLBACK;"));
        Assert.Equal(3, (await db.Database.GetAppliedMigrationsAsync()).Count());
        await db.Database.ExecuteSqlRawAsync(batch);
        await db.Database.ExecuteSqlRawAsync(batch);
        Assert.Equal(4, (await db.Database.GetAppliedMigrationsAsync()).Count());
        Assert.Equal("BEFORE", await db.Students.Select(s=>s.InstitutionalId).SingleAsync());
        Assert.Equal(27, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.foreign_keys WHERE is_disabled=0 AND is_not_trusted=0").SingleAsync());
        var missing = await Assert.ThrowsAsync<SqlException>(() =>
            db.Database.ExecuteSqlRawAsync("INSERT AttendanceNotices(RecordId,CreatedUtc) VALUES(NULL,SYSUTCDATETIME())"));
        Assert.Equal(515, missing.Number);
    }

    [SqlFact]
    public async Task StationRespectsTransportAndOptIn()
    {
        await using var db = await SqlSandbox.CreateAsync();
        foreach (var (environment, enabled, status) in new[] {
            ("Development", true, 200), ("Development", false, 404), ("Production", true, 404) })
        {
            await using var app = db.Application(b => b.Configuration["Demo:Enabled"] = enabled.ToString(),
                environment, Path.Combine(DemoRig.Root, "src/UniPass.Api"));
            await app.StartAsync();
            using var https = Browser.Connect(app);
            await https.ExpectAsync(status, "GET", "/station.html");
            // No loopback peer is supplied by TestServer. Only trusted HTTPS is eligible here.
            using var http = app.GetTestClient();
            http.BaseAddress = new Uri("http://example.invalid");
            using var insecure = await http.GetAsync("/station.html");
            Assert.Equal(HttpStatusCode.BadRequest, insecure.StatusCode);
            await app.StopAsync();
        }
    }

    private sealed class BeforeCommitFault : SaveChangesInterceptor
    {
        public bool Fired { get; private set; }

        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData data, int result,
            CancellationToken ct = default)
        {
            if (!Fired && data.Context!.ChangeTracker.Entries<AttendanceRecord>().Any())
            {
                Assert.NotNull(data.Context.Database.CurrentTransaction);
                Fired = true;
                throw new DbUpdateException("Injected interruption before transaction commit.");
            }
            return ValueTask.FromResult(result);
        }
    }

    [SqlFact]
    public async Task InterruptedCommitRollsBackAndExpiredClaimCanBeReplaced()
    {
        var fault = new BeforeCommitFault();
        await using var r = await DemoRig.StartAsync(b =>
        {
            b.Services.AddSingleton<IFaceVerifier>(new Probe());
            b.Services.ConfigureDbContext<UniPassDbContext>(options => options.AddInterceptors(fault));
        });
        await r.PrepareAsync();
        var first = await r.BeginAsync();
        using var failed = await r.SubmitAsync(first.CorrelationId);
        Assert.True(fault.Fired);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        Assert.DoesNotContain("Injected", await failed.Content.ReadAsStringAsync());
        Assert.False(await r.Db.AttendanceRecords.AnyAsync());
        Assert.False(await r.Db.AttendanceNotices.AnyAsync());
        Assert.False(await r.Db.AuditEvents.AnyAsync(e => e.Action == AuditAction.AttendanceRecorded));
        Assert.Null((await r.Db.TrustedDevices.AsNoTracking().SingleAsync(d => d.Id == r.Camera.Id)).LastSeenUtc);
        await r.Machine.ExpectAsync(409, "POST", r.Scan, r.ScanBody(), credential: r.Reader.Credential);
        r.Clock.Now = r.Clock.Now.AddSeconds(91);
        var retry = await r.BeginAsync();
        using var accepted = await r.SubmitAsync(retry.CorrelationId);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(retry.CorrelationId, (await r.Db.AttendanceRecords.SingleAsync()).AttemptId);
        Assert.Equal(1, await r.Db.AttendanceNotices.CountAsync());
    }

    [SqlFact]
    public async Task DeadlineDuringComparisonAndLostAcknowledgement()
    {
        var probe = new Probe();
        await using var r = await Start(probe);
        await r.PrepareAsync();
        r.App.Configuration["Demo:MinimumSimilarity"] = null;
        await r.Machine.ExpectAsync(503, "POST", r.Scan, r.ScanBody(), credential: r.Reader.Credential);
        Assert.False(await r.Db.AttendanceAttempts.AnyAsync());
        r.App.Configuration["Demo:MinimumSimilarity"] = "0.95";
        var first = await r.BeginAsync();
        probe.Verify = _ => { r.Clock.Now = r.Clock.Now.AddSeconds(90); return Task.FromResult(1d); };
        using var expired = await r.SubmitAsync(first.CorrelationId);
        Assert.Equal(HttpStatusCode.Gone, expired.StatusCode);
        Assert.False(await r.Db.AttendanceRecords.AnyAsync());
        Assert.Equal(AttemptState.Expired, (await r.Db.AttendanceAttempts.SingleAsync()).State);
        probe.Verify = _ => Task.FromResult(1d);
        var next = await r.BeginAsync();
        // Deliberately discard the successful response without reading the receipt or replacement key.
        (await r.SubmitAsync(next.CorrelationId)).Dispose();
        using var replay = await r.SubmitAsync(next.CorrelationId);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
        using var teacher = Browser.Connect(r.App);
        await teacher.LoginAsync("teacher@example.invalid", r.Password);
        var rows = await teacher.ReadAsync<AttendanceView[]>("GET", "/api/attendance/sessions/" + r.Session);
        Assert.Equal("Present", Assert.Single(rows).Status);
        Assert.Equal(1, await r.Db.AttendanceRecords.CountAsync());
    }

}
