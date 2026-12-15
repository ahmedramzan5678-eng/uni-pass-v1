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

public sealed class ParallelWritesTests(Xunit.Abstractions.ITestOutputHelper output)
{
    [SqlFact]
    public async Task SingleIdentitySingleRoleAndSingleCardSurviveConcurrentCommands()
    {
        await using var r = await DemoRig.StartAsync();
        var admin = r.Operator;
        using var other = Browser.Connect(r.App);
        async Task Compete(string method, string path, object body)
        {
            var token = (await admin.ReadAsync<CsrfResponse>("GET", "/api/auth/csrf")).RequestToken;
            var results = await Task.WhenAll(admin.SendAsync(method, path, body, token),
                other.SendAsync(method, path, body, token, admin.Cookie));
            Assert.Equal(new[] { 200, 409 }, results.Select(x => (int)x.StatusCode).Order());
        }
        await Compete("POST", DemoRig.Cards, new { code = "DEMO-PAR1", studentId = r.Student });
        Assert.Equal(1, await r.Db.CardAssignments.CountAsync(x => x.StudentId == r.Student && x.EndedUtc == null));

        const string email = "parallel@example.invalid";
        await Compete("POST", "/api/portal/invite", new { email, role = "Librarian" });
        await using var scope = r.App.Services.CreateAsyncScope();
        var token = await scope.ServiceProvider.GetRequiredService<DevelopmentMailbox>().CollectAsync(email);
        using var one = Browser.Connect(r.App);
        using var two = Browser.Connect(r.App);
        var credentials = new { email, token, password = Browser.Password() };
        var responses = await Task.WhenAll(one.SendAsync("POST", "/api/portal/activate", credentials),
            two.SendAsync("POST", "/api/portal/activate", credentials));
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, x => x.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict);
        var id = (await r.Db.Users.SingleAsync(x => x.Email == email)).Id;
        await one.LoginAsync(email, credentials.password);
        await Compete("PUT", $"/api/admin/accounts/{id}/role", new { role = "Security Staff" });
        await one.ExpectAsync(401, "GET", "/api/auth/me");
        Assert.Equal("Security Staff", (await admin.ReadAsync<AccountResponse>("GET", "/api/admin/accounts/" + id)).Role);
        Assert.Equal(1, await r.Db.UserRoles.CountAsync(x => x.UserId == id));
        Assert.Equal(1, await r.Db.AuditEvents.CountAsync(x => x.Action == AuditAction.InvitationRedeemed));

        var timing = System.Diagnostics.Stopwatch.StartNew();
        var metrics = await admin.ReadAsync<Dictionary<string, int>>("GET", "/api/portal/metrics");
        var ms = timing.ElapsedMilliseconds;
        Assert.Equal(await r.Db.Users.CountAsync(x => x.Active), metrics["Active accounts"]);
        timing.Restart();
        var first = await admin.ReadAsync<PortalController.Records>("GET", "/api/portal/list/audit?page=1");
        var report = timing.ElapsedMilliseconds;
        Assert.Equal(await r.Db.AuditEvents.CountAsync(), first.Total);
        Assert.InRange(first.Rows.Count, 1, 20);
        output.WriteLine($"Synthetic TestServer first metrics read {ms} ms, first audit page {report} ms, {first.Total} events.");
    }
}
