using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api;
using UniPass.Api.Contracts;
using UniPass.Api.Controllers;
using Xunit;

namespace UniPass.Tests;

public sealed class PortableHostTests
{
    [Fact]
    public async Task ApiBootsAndProtectsReportsWithoutAProvisionedDatabase()
    {
        await using var app = Program.CreateApplication([], b =>
        {
            b.WebHost.UseTestServer();
            b.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
            b.Configuration["ConnectionStrings:UniPass"] =
                "Server=localhost;Database=UniPassScriptOnly;Integrated Security=True;Connect Timeout=1;";
        }, "Production");
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.BaseAddress = new Uri("https://localhost");
        var health = await client.GetFromJsonAsync<HealthResponse>("/api/health/live");
        Assert.Equal(new HealthResponse("alive"), health);
        var proof = await client.GetFromJsonAsync<CsrfResponse>("/api/auth/csrf");
        Assert.False(string.IsNullOrWhiteSpace(proof!.RequestToken));
        foreach (var path in new[] { "users", "cases", "audit", "marks", "copies" })
        {
            using var response = await client.GetAsync("/api/portal/list/" + path + "?snapshot=true");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Null(response.Headers.Location);
        }
        await app.StopAsync();
    }

    [SqlFact]
    public async Task FullReportIsBoundedAndRequiresTheRightRoleAndFirstPage()
    {
        await using var rig = await DemoRig.StartAsync();
        using var student = Browser.Connect(rig.App);
        await student.LoginAsync("demo1@example.invalid", rig.Password);
        const string list = "/api/portal/list/";
        await student.ExpectAsync(403, "GET", list + "leave?snapshot=true");
        await rig.Operator.ExpectAsync(403, "GET", list + "invitations?snapshot=true");
        await rig.Operator.ExpectAsync(400, "GET", list + "students?snapshot=true&page=2");
        var result = await rig.Operator.ReadAsync<PortalController.Records>("GET", list + "students?snapshot=true");
        Assert.True(result.Snapshot);
        Assert.InRange(result.Total, 1, 2000);
        Assert.Equal(result.Total, result.Rows.Select(r => r.Id).Distinct().Count());
        Assert.Equal(result.Rows.Count, result.Total);
    }
}
