using System.Net;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using Xunit;

namespace UniPass.Tests;

public sealed class SessionTests
{
    private const string Login = "/api/auth/login";
    private const string Me = "/api/auth/me";
    private const string Password = "/api/auth/password";
    private const string AccountsPath = "/api/admin/accounts";

    [SqlFact]
    public async Task AuthenticationCookieForgeryLogoutAndExpiry()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        var clock = new TestClock();
        await using var app = box.Application(b => b.Services.PostConfigure<CookieAuthenticationOptions>(
            IdentityConstants.ApplicationScheme, o => o.TimeProvider = clock), Environments.Production);
        await app.StartAsync();
        using var client = Browser.Connect(app);
        await client.ExpectAsync(401, "GET", Me);
        await client.ExpectAsync(401, "POST", AccountsPath, new { }, csrf: "");
        var email = "user@example.invalid";
        var password = Browser.Password();
        var input = new { email, password };
        await client.ExpectAsync(400, "POST", Login, input, csrf: "");
        await client.ExpectAsync(400, "POST", Login, input, csrf: "invalid");
        await client.ExpectAsync(400, "POST", Login, new { });
        await client.ExpectAsync(400, "POST", Login, "{");
        await client.ExpectAsync(400, "POST", Login, """{"email":"a@b.c","email":"b@c.d","password":"invalid"}""");
        await client.ExpectAsync(400, "POST", Login, new { email, password, role = "Administrator" });
        await client.ExpectAsync(400, "POST", Login, new { email = "invalid", password });
        await client.ExpectAsync(401, "POST", Login, input);
        using var admin = await Browser.BootstrapAsync(app);
        var user = await admin.CreateAsync(email, password, CampusRoles.Librarian);
        await client.ExpectAsync(401, "POST", Login, new { email, password = Browser.Password() });
        var anonymous = await client.ReadAsync<CsrfResponse>("GET", "/api/auth/csrf");
        Assert.Equal(user, await client.LoginAsync(email, password));
        string flags = client.SetCookies.Single(h => h.StartsWith("UniPass.Session=")).ToLowerInvariant();
        Assert.True(flags.Contains("httponly") && flags.Contains("secure") && flags.Contains("samesite=strict"));
        var ticket = client.Cookie;
        await client.ExpectAsync(400, "POST", "/api/auth/logout", csrf: anonymous.RequestToken);
        await client.ExpectAsync(400, "POST", "/api/auth/logout", csrf: "");
        await client.ExpectAsync(200, "GET", Me);
        await client.ExpectAsync(200, "POST", "/api/auth/logout");
        await client.ExpectAsync(401, "GET", Me);
        await client.ExpectAsync(401, "GET", Me, cookie: ticket);
        await client.LoginAsync(email, password);
        clock.Advance();
        await client.ExpectAsync(401, "GET", Me);
        var events = await db.AuditEvents.ToListAsync();
        Assert.Contains(events, e => e.Action == AuditAction.LoginFailed && e.ActorId == null);
        Assert.Contains(events, e => e.Action == AuditAction.Logout && e.ActorId == user.Id);
        Assert.Contains(events, e => e.Action == AuditAction.LoginSucceeded && e.ActorId == user.Id);
        Assert.All(events, e => Assert.False(string.IsNullOrEmpty(e.CorrelationId)));
    }

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance() => now = now.AddMinutes(31);
    }

    [SqlFact]
    public async Task LockoutAndSingleUseRecovery()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        await using var app = box.Application();
        await app.StartAsync();
        using var admin = await Browser.BootstrapAsync(app);
        var email = "locked@example.invalid";
        var password = Browser.Password();
        var account = await admin.CreateAsync(email, password, CampusRoles.SecurityStaff);
        using var browser = Browser.Connect(app);
        for (var i = 0; i < 5; i++)
            await browser.ExpectAsync(401, "POST", Login, new { email, password = Browser.Password() });
        await browser.ExpectAsync(401, "POST", Login, new { email, password });
        Assert.True((await db.Users.AsNoTracking().SingleAsync(u => u.Id == account.Id)).LockoutEnd > DateTimeOffset.UtcNow);
        const string recover = "/api/auth/recover";
        await browser.ExpectAsync(400, "POST", recover, new { email, password, token = "bad" });
        await browser.ExpectAsync(400, "POST", recover, new { email = "missing@example.invalid", password, token = "bad" });
        await using var scope = app.Services.CreateAsyncScope();
        var token = await scope.ServiceProvider.GetRequiredService<Sessions>().IssueRecoveryAsync(email, default);
        var reset = new { email, password = Browser.Password(), token };
        await browser.ExpectAsync(200, "POST", recover, reset);
        await browser.ExpectAsync(400, "POST", recover, reset);
        await browser.LoginAsync(email, reset.password);
        Assert.True(await db.AuditEvents.AnyAsync(e => e.Action == AuditAction.PasswordRecovered));
    }

    [SqlFact]
    public async Task PasswordStampRoleAndAccountLifecyclePersist()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        var password = Browser.Password();
        var email = "staff@example.invalid";
        Guid id;
        var newAdminPassword = Browser.Password();
        const string newAdmin = "admin2@example.invalid";
        await using (var first = box.Application())
        {
            await first.StartAsync();
            using var admin = await Browser.BootstrapAsync(first);
            id = (await admin.CreateAsync(email, password, CampusRoles.Librarian)).Id;
            await admin.CreateAsync(newAdmin, newAdminPassword, CampusRoles.Administrator);
            await admin.ExpectAsync(409, "POST", "/api/fixtures/accounts", new { email, password, role = CampusRoles.Librarian });
            await admin.ExpectAsync(400, "POST", "/api/fixtures/accounts", new { email = "bad@example.invalid", password = "weak", role = CampusRoles.Librarian });
            await admin.ExpectAsync(400, "POST", "/api/fixtures/accounts", new { email, password, role = "Admin" });
            await admin.ExpectAsync(404, "GET", AccountsPath + "/" + Guid.NewGuid());
            var current = await admin.ReadAsync<AccountResponse>("GET", Me);
            await admin.ExpectAsync(409, "POST", AccountsPath + "/" + current.Id + "/deactivate");
        }
        await using var app = box.Application();
        await app.StartAsync();
        using var user = Browser.Connect(app);
        Assert.Equal(id, (await user.LoginAsync(email, password)).Id);
        using var other = Browser.Connect(app);
        await other.LoginAsync(email, password);
        await user.ExpectAsync(400, "POST", Password, new { currentPassword = "invalid", newPassword = Browser.Password() });
        await user.ExpectAsync(400, "POST", Password, new { currentPassword = password, newPassword = "a" });
        var replacement = Browser.Password();
        await user.ExpectAsync(200, "POST", Password, new { currentPassword = password, newPassword = replacement });
        await other.ExpectAsync(401, "GET", Me);
        await user.ExpectAsync(401, "POST", Login, new { email, password });
        await user.LoginAsync(email, replacement);
        await using var scope = app.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();
        var stored = (await manager.FindByIdAsync(id.ToString()))!;
        Assert.True(stored.PasswordHash != null && stored.PasswordHash != replacement);
        Assert.True((await manager.UpdateSecurityStampAsync(stored)).Succeeded);
        await user.ExpectAsync(401, "GET", Me);
        await user.LoginAsync(email, replacement);
        using var op = Browser.Connect(app);
        await op.LoginAsync(newAdmin, newAdminPassword);
        var path = AccountsPath + "/" + id;
        await op.ExpectAsync(200, "PUT", path + "/role", new { role = CampusRoles.SecurityStaff });
        await user.ExpectAsync(401, "GET", Me);
        Assert.Equal(CampusRoles.SecurityStaff, (await user.LoginAsync(email, replacement)).Role);
        await op.ExpectAsync(200, "POST", path + "/deactivate");
        await op.ExpectAsync(409, "POST", path + "/deactivate");
        await user.ExpectAsync(401, "GET", Me);
        await user.ExpectAsync(401, "POST", Login, new { email, password = replacement });
        Assert.False((await db.Users.AsNoTracking().SingleAsync(x => x.Id == id)).Active);
        Assert.Equal(1, await db.UserRoles.CountAsync(r => r.UserId == id));
        foreach (var kind in new[] { AuditAction.PasswordChanged, AuditAction.RoleRemoved, AuditAction.RoleAssigned,
                                     AuditAction.AccountCreated, AuditAction.AccountDeactivated })
            Assert.True(await db.AuditEvents.AnyAsync(e => e.Action == kind && e.TargetId == id.ToString()));
    }

}
