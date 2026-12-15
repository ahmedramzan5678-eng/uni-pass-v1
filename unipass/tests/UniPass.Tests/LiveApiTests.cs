using System.Diagnostics;
using System.Net.NetworkInformation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using Xunit;

namespace UniPass.Tests;

public sealed class LiveApiFactAttribute : FactAttribute
{
    public LiveApiFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("UNIPASS_TEST_SQL") != "1" ||
            Environment.GetEnvironmentVariable("UNIPASS_TEST_LIVE") != "1")
            Skip = "Set UNIPASS_TEST_SQL=1 and UNIPASS_TEST_LIVE=1 with port 5186 available.";
    }
}

public sealed class LiveApiTests
{
    [LiveApiFact]
    public async Task DevelopmentLoopbackRunsAgainstDisposableSql()
    {
        const string origin = "http://127.0.0.1:5186";
        Assert.DoesNotContain(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners(), l => l.Port == 5186);
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        var password = Browser.Password();
        const string email = "operator@example.invalid";
        await using (var setup = box.Application(environment: Environments.Development))
        {
            await using var scope = setup.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<Accounts>().CreateAsync(new ProvisionRequest
            {
                Email = email, Password = password, Role = CampusRoles.Administrator
            }, default, bootstrap: true);
        }

        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "UniPass.slnx"))) root = root.Parent;
        var start = new ProcessStartInfo("dotnet", $"run --no-build --project src/UniPass.Api --urls {origin}")
        {
            WorkingDirectory = root!.FullName, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        start.Environment["ASPNETCORE_ENVIRONMENT"] = Environments.Development;
        start.Environment["DOTNET_ENVIRONMENT"] = Environments.Development;
        start.Environment["ConnectionStrings__UniPass"] = box.Connection;
        using var server = Process.Start(start)!;
        var output = server.StandardOutput.ReadToEndAsync();
        var errors = server.StandardError.ReadToEndAsync();
        try
        {
            using var probe = new HttpClient { BaseAddress = new Uri(origin) };
            for (var attempt = 0; attempt < 100; attempt++)
            {
                Assert.False(server.HasExited, "The Development process terminated before readiness.");
                try
                {
                    if ((await probe.GetAsync("/api/health/live")).IsSuccessStatusCode) break;
                }
                catch (HttpRequestException) { }
                await Task.Delay(200);
            }
            using var client = new Browser(new HttpClient(new HttpClientHandler
            {
                UseCookies = false, AllowAutoRedirect = false
            }) { BaseAddress = new Uri(origin) });
            await client.ExpectAsync(200, "GET", "/api/health/live");
            await client.ExpectAsync(200, "GET", "/api/health/ready");
            await client.ExpectAsync(401, "GET", "/api/auth/me");
            await client.LoginAsync(email, password);
            await client.ExpectAsync(200, "GET", "/api/auth/me");
            var student = new { email = "missing@example.invalid", password, role = CampusRoles.Student,
                                institutionalId = "NO-RECORD" };
            await client.ExpectAsync(400, "POST", "/api/admin/accounts", student);
            await client.ExpectAsync(400,"POST","/api/admin/accounts",new { email="staff@example.invalid", password, role=CampusRoles.Librarian });
            await client.ExpectAsync(404,"POST","/api/fixtures/accounts",student);
            var staff = await client.ReadAsync<AccountResponse>("GET","/api/auth/me");
            await client.ExpectAsync(200, "GET", "/api/admin/accounts/" + staff.Id);
            await client.ExpectAsync(200, "POST", "/api/auth/logout");
            await client.ExpectAsync(401, "GET", "/api/auth/me");
            Assert.True(await db.AuditEvents.AnyAsync(e => e.Action == AuditAction.Logout));
        }
        finally
        {
            if (!server.HasExited) server.Kill(entireProcessTree: true);
            await server.WaitForExitAsync();
        }
        var log = await output + await errors;
        Assert.False(log.Contains(password) || log.Contains("UniPass.Session=") || log.Contains("UniPass.Csrf="));
    }
}
