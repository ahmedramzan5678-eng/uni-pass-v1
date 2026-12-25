using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using UniPass.Api.Infrastructure;
using UniPass.Api.Middleware;
using Xunit;

namespace UniPass.Tests;

public sealed class VerifierFactAttribute : FactAttribute
{
    public VerifierFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("UNIPASS_TEST_VERIFIER") != "1")
            Skip = "Set UNIPASS_TEST_VERIFIER=1 after provisioning the local test venv and two models.";
    }
}

public sealed class LoopbackVerifierTests
{
    [VerifierFact]
    public async Task RealPrivateServiceEnrollsAndComparesSyntheticArtwork()
    {
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var info = new ProcessStartInfo(DemoRig.Python)
        {
            WorkingDirectory = DemoRig.Service, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        info.Environment["UNIPASS_FACE_SERVICE_KEY"] = key;
        info.ArgumentList.Add("-c");
        info.ArgumentList.Add("from waitress import create_server; from app import create_app; " +
            "s=create_server(create_app(),host='127.0.0.1',port=0); print(s.effective_port,flush=True); s.run()");
        using var server = Process.Start(info)!;
        var errors = server.StandardError.ReadToEndAsync();
        try
        {
            var port = await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30));
            Assert.True(int.TryParse(port, out var n) && n is > 0 and <= 65535);
            using var transport = new HttpClient(new SocketsHttpHandler
                { AllowAutoRedirect = false, UseCookies = false, UseProxy = false });
            var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["FaceService:ApiKey"] = key, ["FaceService:Port"] = port
            }).Build();
            var verifier = new FaceClient(transport, settings, NullLogger<FaceClient>.Instance);
            await verifier.CheckAsync(default);
            var image = DemoRig.Image;
            var feature = await verifier.EnrollAsync(image, Guid.NewGuid(), default);
            Assert.Equal(128, feature.Length);
            var same = await verifier.CompareAsync(image, feature, Guid.NewGuid(), default);
            Assert.InRange(same, .9999, 1);
            var negativeControl = feature.Select(x => -x).ToArray();
            Assert.InRange(await verifier.CompareAsync(image, negativeControl, Guid.NewGuid(), default), -1, -.9999);
            var invalid = await Assert.ThrowsAsync<ApiException>(() =>
                verifier.EnrollAsync([255,216,255,0], Guid.NewGuid(), default));
            Assert.Equal(422, invalid.Status);
            await VerifyStationAsync(key, port!);
            settings["FaceService:ApiKey"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var untrusted = await Assert.ThrowsAsync<ApiException>(() => verifier.CheckAsync(default));
            Assert.Equal(503, untrusted.Status);
        }
        finally
        {
            if (!server.HasExited) server.Kill(entireProcessTree: true);
            await server.WaitForExitAsync();
            await errors;
        }
    }

    private static async Task VerifyStationAsync(string key, string port)
    {
        await using var rig = new PortableDatabase();
        await rig.StartAsync(b =>
        {
            b.Configuration["FaceService:ApiKey"] = key;
            b.Configuration["FaceService:Port"] = port;
        });
        using var admin = await Browser.BootstrapAsync(rig.App);
        using var station = Browser.Connect(rig.App);
        using var student = Browser.Connect(rig.App);
        using var scope = rig.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UniPassDbContext>();
        var password = Browser.Password();
        var learner = await admin.CreateAsync("student@example.invalid", password, CampusRoles.Student, "DEMO-S01");
        await student.LoginAsync(learner.Email, password);
        var reader = await admin.ReadAsync<DeviceReceipt>("POST", DemoRig.Devices, new { type = "Reader", name = "Test Reader" }, 201);
        var camera = await admin.ReadAsync<DeviceReceipt>("POST", DemoRig.Devices, new { type = "Camera", name = "Test Camera" }, 201);
        var config = rig.App.Configuration;
        config["Demo:ClerkId"] = (await admin.ReadAsync<AccountResponse>("GET", "/api/auth/me")).Id.ToString();
        config["Demo:ReaderId"] = reader.Id.ToString();
        config["Demo:CameraId"] = camera.Id.ToString();
        const string code = "DEMO-0001";
        var card = await admin.ReadAsync<CardInfo>("POST", DemoRig.Cards, new { studentId = learner.StudentId, code });
        string reference = DemoRig.Admin + "references/" + learner.StudentId;
        await admin.ExpectAsync(400, "POST", reference, DemoRig.Upload(DemoRig.Image));
        await admin.ExpectAsync(200, "POST", reference, DemoRig.Upload(DemoRig.Image, consent: true));
        var scan = $"/api/station/{reader.Id}/scan";
        var sessionId = await db.ClassSessions.OrderBy(x => x.ScheduledStartUtc).Select(x => x.Id).FirstAsync();
        var body = new { code, sessionId };
        await admin.ExpectAsync(200, "PUT", DemoRig.Cards + "/" + card.Id, new { status = "Suspended" });
        await station.ExpectAsync(403, "POST", scan, body, credential: reader.Credential);
        await admin.ExpectAsync(200, "PUT", DemoRig.Cards + "/" + card.Id, new { status = "Active" });
        var receipt = await station.ReadAsync<ScanReceipt>("POST", scan, body, credential: reader.Credential);
        Assert.Empty(await db.AttendanceRecords.ToListAsync());
        string capture = $"/api/station/{camera.Id}/capture/{receipt.CorrelationId}";
        await station.ExpectAsync(400, "POST", capture, DemoRig.Upload(DemoRig.Image, Guid.NewGuid()), credential: camera.Credential);
        var result = await station.ReadAsync<CaptureReceipt>("POST", capture,
            DemoRig.Upload(DemoRig.Image, receipt.CorrelationId), credential: camera.Credential);
        Assert.Equal("Present", result.Status);
        await station.ExpectAsync(409, "POST", capture, DemoRig.Upload(DemoRig.Image, receipt.CorrelationId),
            credential: result.NextCredential);
        await station.ExpectAsync(409, "POST", scan, body, credential: receipt.NextCredential);
        var actual = Assert.Single(await student.ReadAsync<AttendanceView[]>("GET", "/api/attendance/mine"));
        Assert.Equal(result.RecordId, actual.Id);
        Assert.Equal(1, await db.AttendanceRecords.CountAsync());
    }
}
