using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using UniPass.Api.Controllers;
using Xunit;
using Receipt = UniPass.Api.Controllers.PortalController.Receipt;

namespace UniPass.Tests;

public sealed class CampusAccessTests
{
    [SqlFact]
    public async Task InvitationScopeExpiryRotationRecoveryAndSingleUse()
    {
        await using var rig = await DemoRig.StartAsync();
        var admin = rig.Operator;
        using var anon = Browser.Connect(rig.App);
        using var student = Browser.Connect(rig.App);
        await student.LoginAsync("demo1@example.invalid", rig.Password);
        var email = "invite@example.invalid";
        var request = new { email, role = "Student", institutionalId = "DEMO-S02" };
        const string path = "/api/portal/invite", activate = "/api/portal/activate", manage = "/api/portal/manage";
        await student.ExpectAsync(403, "POST", path, request);
        await admin.ExpectAsync(400, "POST", path, new { email, role = "Student", institutionalId = "DEMO-S01" });
        await admin.ExpectAsync(400, "POST", path, new { email, role = "Teacher" });
        await admin.ExpectAsync(400, "POST", path, new { email, role = "Librarian", password = Browser.Password() });
        var id = (await admin.ReadAsync<Receipt>("POST", path, request)).Id;
        await admin.ExpectAsync(409, "POST", path, request);
        await using var scope = rig.App.Services.CreateAsyncScope();
        var delivery = scope.ServiceProvider.GetRequiredService<DevelopmentMailbox>();
        var token = await delivery.CollectAsync(email);
        await Assert.ThrowsAsync<InvalidOperationException>(() => delivery.CollectAsync(email));
        var password = Browser.Password();
        await anon.ExpectAsync(400, "POST", activate, new { email, password = "weak", token });
        await admin.ExpectAsync(200, "POST", manage, new { id, operation = "Resend" });
        await anon.ExpectAsync(400, "POST", activate, new { email, password, token });
        await using var again = rig.App.Services.CreateAsyncScope();
        token = await again.ServiceProvider.GetRequiredService<DevelopmentMailbox>().CollectAsync(email);
        await rig.Db.Invitations.ExecuteUpdateAsync(u => u.SetProperty(x => x.ExpiresUtc, DateTime.UtcNow.AddDays(-2)));
        await anon.ExpectAsync(400, "POST", activate, new { email, password, token });
        await admin.ExpectAsync(200, "POST", manage, new { id, operation = "Revoke" });
        await admin.ExpectAsync(409, "POST", manage, new { id, operation = "Resend" });
        await anon.ExpectAsync(400, "POST", activate, new { email, password, token });
        await admin.ExpectAsync(200, "POST", path, request);
        await using var final = rig.App.Services.CreateAsyncScope();
        token = await final.ServiceProvider.GetRequiredService<DevelopmentMailbox>().CollectAsync(email);
        await anon.ExpectAsync(400, "POST", activate, new { email, password, token }, csrf: "");
        await anon.ExpectAsync(200, "POST", activate, new { email, password, token });
        await anon.ExpectAsync(400, "POST", activate, new { email, password, token });
        var user = await anon.LoginAsync(email, password);
        Assert.Equal("Student", user.Role);
        Assert.Equal((await rig.Db.Students.SingleAsync(x => x.InstitutionalId == "DEMO-S02")).Id, user.StudentId);
        Assert.True(await rig.Db.AuditEvents.AnyAsync(a => a.Action == AuditAction.InvitationRedeemed));
        Assert.False(await rig.Db.Invitations.AnyAsync(x => x.SealedDelivery != null));
    }

    [SqlFact]
    public async Task ReviewRejectionConcurrencyAndRollback()
    {
        await using var r = await DemoRig.StartAsync();
        using var teacher = Browser.Connect(r.App);
        await teacher.LoginAsync("teacher@example.invalid", r.Password);
        var db = r.Db;
        var manual = new { sessionId = r.Session, studentId = r.Student, verification = "Unavailable", personallyVerified = true, reason = "Supervised test" };
        await teacher.ExpectAsync(400, "POST", "/api/portal/manual", manual with { personallyVerified = false });
        var record = await teacher.ReadAsync<Receipt>("POST", "/api/portal/manual", manual);
        await teacher.ExpectAsync(409, "POST", "/api/portal/manual", manual);
        var path = "/api/attendance/" + record.Id + "/corrections";
        const string decide = "/api/portal/decide";
        var correction = new { status = "Late", reason = "Verified time" };
        await teacher.ExpectAsync(200, "POST", path, correction);
        var choice = new { id = (await db.MarkRequests.SingleAsync()).Id, status = "Rejected", decision = "No change" };
        await teacher.ExpectAsync(403, "POST", decide, choice);
        await r.Operator.ExpectAsync(200, "POST", decide, choice);
        Assert.False(await db.AttendanceCorrections.AnyAsync());
        await teacher.ExpectAsync(200, "POST", path, correction);
        var approve = choice with { id = await db.MarkRequests.MaxAsync(x => x.Id), status = "Approved", decision = "Confirmed" };
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE MarkRequests ADD CONSTRAINT CK_SimulatedFailure CHECK (Status != 'Approved')");
        await r.Operator.ExpectAsync(409, "POST", decide, approve);
        Assert.True(await db.MarkRequests.AnyAsync(x => x.Status == "Pending"));
        Assert.False(await db.AttendanceCorrections.AnyAsync());
        Assert.Equal(AttendanceStatus.Present, await db.AttendanceRecords.Select(x => x.Status).SingleAsync());
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE MarkRequests DROP CONSTRAINT CK_SimulatedFailure");
        using var peer = Browser.Connect(r.App);
        var csrf = (await r.Operator.ReadAsync<CsrfResponse>("GET", "/api/auth/csrf")).RequestToken;
        var results = await Task.WhenAll(r.Operator.SendAsync("POST", decide, approve, csrf: csrf), peer.SendAsync("POST", decide, approve, csrf: csrf, cookie: r.Operator.Cookie));
        Assert.Equal(new[] { 200, 409 }, results.Select(x => (int)x.StatusCode).Order());
        Assert.Equal(1, await db.AttendanceCorrections.CountAsync());
        Assert.Equal(AttendanceStatus.Late, await db.AttendanceRecords.Select(x => x.Status).SingleAsync());
    }
}
