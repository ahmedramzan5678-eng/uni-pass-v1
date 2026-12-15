using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using UniPass.Api.Infrastructure;
using Xunit;
using Xunit.Abstractions;

namespace UniPass.Tests;

public sealed class AttendanceIntegrationTests(ITestOutputHelper output)
{
    [SqlFact]
    public async Task RealWaitressAndSqlBindCardReferenceCaptureAndCorrection()
    {
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var start = new ProcessStartInfo(DemoRig.Python)
        {
            WorkingDirectory = DemoRig.Service, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        start.Environment["UNIPASS_FACE_SERVICE_KEY"] = key;
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("from waitress import create_server; from app import create_app; " +
            "s=create_server(create_app(),host='127.0.0.1',port=0); print(s.effective_port,flush=True); s.run()");
        using var python = Process.Start(start)!;
        var errors = python.StandardError.ReadToEndAsync();
        try
        {
            var port = await python.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20));
            Assert.True(int.TryParse(port, out var number) && number > 0);
            await using var rig = await DemoRig.StartAsync(b =>
            {
                b.Configuration["FaceService:Port"] = port;
                b.Configuration["FaceService:ApiKey"] = key;
            });
            var admin = rig.Operator;
            var db = rig.Db;
            await admin.ExpectAsync(200, "GET", DemoRig.Admin + "verifier");
            rig.App.Configuration["FaceService:ApiKey"] = Browser.Password();
            await admin.ExpectAsync(503, "GET", DemoRig.Admin + "verifier");
            rig.App.Configuration["FaceService:ApiKey"] = key;
            await rig.IssueAsync();
            await admin.ExpectAsync(400, "POST", rig.Reference, DemoRig.Upload(DemoRig.Image));
            await admin.ExpectAsync(400, "POST", rig.Reference, DemoRig.Upload([], consent: true));
            await admin.ExpectAsync(415, "POST", rig.Reference, DemoRig.Upload([1,2,3], consent: true));
            await admin.ExpectAsync(422, "POST", rig.Reference, DemoRig.Upload([255,216,255,0], consent: true));
            await admin.ExpectAsync(400, "POST", rig.Reference, DemoRig.Upload(DemoRig.Image, consent: true), csrf: "");
            await admin.ExpectAsync(200, "POST", rig.Reference, DemoRig.Upload(DemoRig.Image, consent: true));
            Assert.True((await db.FaceReferences.SingleAsync()).ProtectedFeature.Length > 512);
            Assert.False(await db.AttendanceRecords.AnyAsync());
            var scan = await rig.BeginAsync();
            await rig.Machine.ExpectAsync(400, "POST", rig.Capture(scan.CorrelationId),
                DemoRig.Upload(DemoRig.Image, Guid.NewGuid()), credential: rig.Camera.Credential);
            await rig.Machine.ExpectAsync(401, "POST", rig.Capture(scan.CorrelationId),
                DemoRig.Upload(DemoRig.Image, scan.CorrelationId), credential: rig.Reader.Credential);
            Assert.False(await db.AttendanceRecords.AnyAsync());
            var watch = Stopwatch.StartNew();
            using var response = await rig.SubmitAsync(scan.CorrelationId);
            output.WriteLine($"Real API capture, private inference, SQL and notice: {watch.ElapsedMilliseconds} ms");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var receipt = (await response.Content.ReadFromJsonAsync<CaptureReceipt>())!;
            Assert.Equal("Present", receipt.Status);
            Assert.Equal("DEMO MODE", receipt.Mode);
            rig.Camera = new(rig.Camera.Id, receipt.NextCredential);
            await rig.Machine.ExpectAsync(409, "POST", rig.Capture(scan.CorrelationId),
                DemoRig.Upload(DemoRig.Image, scan.CorrelationId), credential: rig.Camera.Credential);
            using var duplicate = await rig.Machine.SendAsync("POST", rig.Scan, rig.ScanBody(), credential: rig.Reader.Credential);
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            Assert.Contains(AttendanceVocabulary.DuplicateMessage, await duplicate.Content.ReadAsStringAsync());
            Assert.Equal(1, await db.AttendanceRecords.CountAsync());
            using var student = Browser.Connect(rig.App);
            await student.LoginAsync("demo1@example.invalid", rig.Password);
            Assert.Single(await student.ReadAsync<AttendanceView[]>("GET", "/api/attendance/mine"));
            Assert.Single(await student.ReadAsync<NoticeView[]>("GET", "/api/attendance/notices"));
            await student.ExpectAsync(403, "POST", DemoRig.Cards, new { });
            await student.ExpectAsync(403, "GET", DemoRig.Admin + "verifier");
            var path = "/api/attendance/" + receipt.RecordId + "/corrections";
            var correction = new { status = "Late", reason = "Synthetic supervised correction" };
            await student.ExpectAsync(403, "POST", path, correction);
            await admin.ExpectAsync(403, "POST", path, correction);
            using var teacher = Browser.Connect(rig.App);
            var actor = await teacher.LoginAsync("teacher@example.invalid", rig.Password);
            await teacher.ExpectAsync(200, "GET", "/api/attendance/sessions/" + rig.Session);
            await teacher.ExpectAsync(400, "POST", path, new { status = "Late", reason = " " });
            await teacher.ExpectAsync(200, "POST", path, correction);
            await teacher.ExpectAsync(409, "POST", path, correction);
            var pending=await db.MarkRequests.SingleAsync();
            Assert.Equal("Pending",pending.Status);
            Assert.Equal(AttendanceStatus.Present,await db.AttendanceRecords.Select(r=>r.Status).SingleAsync());
            Assert.False(await db.AttendanceCorrections.AnyAsync());
            var decision=new {pending.Id,status="Approved",decision="Verified by administrator"};
            await student.ExpectAsync(403,"POST","/api/portal/decide",decision);
            await admin.ExpectAsync(200,"POST","/api/portal/decide",decision);
            await admin.ExpectAsync(409,"POST","/api/portal/decide",decision);
            var reviewer=await admin.ReadAsync<AccountResponse>("GET","/api/auth/me");
            var change = await db.AttendanceCorrections.SingleAsync();
            Assert.Equal(AttendanceStatus.Present, change.Previous);
            Assert.Equal(AttendanceStatus.Late, change.Current);
            Assert.Equal(actor.TeacherId, change.TeacherId);
            Assert.Equal(correction.reason, change.Reason);
            Assert.True(await db.AuditEvents.AnyAsync(e => e.Action == AuditAction.AttendanceCorrected && e.ActorId == reviewer.Id));
            Assert.True(await db.AuditEvents.AnyAsync(e => e.Action == AuditAction.AttendanceRecorded));
            var times = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
            {
                var timer = Stopwatch.StartNew();
                using var concurrent = Browser.Connect(rig.App);
                await concurrent.ExpectAsync(200, "GET", "/api/attendance/mine", cookie: student.Cookie);
                return timer.Elapsed.TotalMilliseconds;
            }));
            output.WriteLine($"20 concurrent scoped GETs: median {times.Order().ElementAt(9):F1} ms, p95 {times.Order().ElementAt(18):F1} ms, max {times.Max():F1} ms");
            await admin.ExpectAsync(200, "DELETE", rig.Reference);
            Assert.False(await db.FaceReferences.AnyAsync());
            Assert.Equal(1, await db.AttendanceRecords.CountAsync());
        }
        finally
        {
            if (!python.HasExited) python.Kill(entireProcessTree: true);
            await python.WaitForExitAsync();
            var leaked = (await errors).Contains(key, StringComparison.Ordinal);
            Assert.False(leaked);
        }
    }
}
