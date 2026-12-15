using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using Xunit;

namespace UniPass.Tests;

public sealed class AuthorizationTests
{
    private const string AccountsPath = "/api/admin/accounts";
    private const string DevicesPath = "/api/admin/devices";
    private const string Auth = "/api/auth/";

    [SqlFact]
    public async Task DirectRequestsForAllRolesAndResourceOwners()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        await using var app = box.Application(environment: Environments.Development);
        await app.StartAsync();
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(default);
        var secondTeacher = new Teacher { InstitutionalId = "TEST-T02", DisplayName = "Synthetic second teacher" };
        var course = new CourseOffering { CourseCode = "TEST", SectionCode = "TEST", TermCode = "TEST" };
        db.AddRange(secondTeacher, course);
        await db.SaveChangesAsync();
        db.TeachingAssignments.Add(new() { CourseOfferingId = course.Id, TeacherId = secondTeacher.Id });
        var extra = new ClassSession
        {
            TeacherId = secondTeacher.Id, CourseOfferingId = course.Id,
            ScheduledStartUtc = DateTime.UtcNow, ScheduledEndUtc = DateTime.UtcNow.AddHours(1)
        };
        db.ClassSessions.Add(extra);
        await db.SaveChangesAsync();
        var first = await db.ClassSessions.OrderBy(s => s.Id).FirstAsync();
        using var admin = await Browser.BootstrapAsync(app);
        var adminAccount = await admin.ReadAsync<AccountResponse>("GET", Auth + "me");
        var password = Browser.Password();
        var a = await admin.CreateAsync("a@example.invalid", password, CampusRoles.Student, "DEMO-S01");
        var b = await admin.CreateAsync("b@example.invalid", password, CampusRoles.Student, "DEMO-S02");
        var t = await admin.CreateAsync("t@example.invalid", password, CampusRoles.Teacher, "DEMO-T01");
        var u = await admin.CreateAsync("u@example.invalid", password, CampusRoles.Teacher, "TEST-T02");
        var s = await admin.CreateAsync("s@example.invalid", password, CampusRoles.SecurityStaff);
        var l = await admin.CreateAsync("l@example.invalid", password, CampusRoles.Librarian);
        var ownerDevice = await admin.ReadAsync<DeviceReceipt>("POST", DevicesPath, new { name = "Test", type = "Camera" }, 201);
        var policies = scope.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>();
        Assert.NotNull(await policies.GetPolicyAsync(CampusRoles.SecurityStaff));
        Assert.NotNull(await policies.GetPolicyAsync(CampusRoles.Librarian));
        Assert.Equal(5, await db.Roles.CountAsync());
        Assert.Equal(7, await db.UserRoles.CountAsync());
        Assert.True(await db.Users.AnyAsync(x => x.Id == a.Id && x.StudentId == a.StudentId && x.TeacherId == null));
        Assert.True(await db.Users.AnyAsync(x => x.Id == t.Id && x.TeacherId == first.TeacherId && x.StudentId == null));

        foreach (var account in new[] { a, b, t, u, s, l, adminAccount })
        {
            using var session = Browser.Connect(app);
            var browser = account == adminAccount ? admin : session;
            if (browser == session) Assert.Equal(account, await browser.LoginAsync(account.Email, password));
            Assert.Equal(account, await browser.ReadAsync<AccountResponse>("GET", Auth + "me"));
            Assert.True((await browser.ReadAsync<StatusResponse>("GET", Auth + "status")).Active);
            await browser.ExpectAsync(400, "POST", Auth + "password", new { });
            foreach (var student in new[] { a, b })
            {
                var path = "/api/students/" + student.StudentId;
                foreach (var suffix in new[] { "", "/enrollments", "/timetable" })
                    await browser.ExpectAsync(account == student ? 200 : 403, "GET", path + suffix);
                if (account == student)
                {
                    var other = account == a ? b.StudentId : a.StudentId;
                    await browser.ExpectAsync(400, "GET", path + "?studentId=" + other);
                    await browser.ExpectAsync(400, "GET", path, new { studentId = other });
                    await browser.ExpectAsync(400, "POST", Auth + "password", new
                    {
                        currentPassword = password, newPassword = Browser.Password(), studentId = other
                    });
                    Assert.Equal(2, (await browser.ReadAsync<SessionResponse[]>("GET", path + "/timetable")).Length);
                }
            }
            foreach (var (teacher, lesson) in new[] { (t, first), (u, extra) })
            {
                var expected = account == teacher ? 200 : 403;
                var path = "/api/teachers/" + teacher.TeacherId;
                var schedule = "/api/teaching/offerings/" + lesson.CourseOfferingId + "/sessions";
                await browser.ExpectAsync(expected, "GET", path);
                await browser.ExpectAsync(expected, "GET", path + "/assignments");
                await browser.ExpectAsync(expected, "GET", schedule);
                await browser.ExpectAsync(expected, "GET", "/api/teaching/sessions/" + lesson.Id);
                if (account == teacher)
                {
                    var other = account == t ? u.TeacherId : t.TeacherId;
                    await browser.ExpectAsync(400, "GET", schedule + "?teacherId=" + other);
                    await browser.ExpectAsync(400, "GET", schedule, new { teacherId = other });
                    await browser.ExpectAsync(400, "POST", Auth + "password", new
                    {
                        currentPassword = password, newPassword = Browser.Password(), teacherId = other
                    });
                }
            }

            var read = account == adminAccount ? 200 : 403;
            await browser.ExpectAsync(read, "GET", "/api/offerings?term=DEMO-V1");
            await browser.ExpectAsync(read, "GET", AccountsPath + "/" + a.Id);
            await browser.ExpectAsync(read, "GET", DevicesPath + "/" + ownerDevice.Id);
            if (account != adminAccount)
            {
                await browser.ExpectAsync(403, "POST", AccountsPath, new { email = "example@example.invalid", password,
                    role = CampusRoles.Administrator });
                await browser.ExpectAsync(403, "PUT", AccountsPath + "/" + l.Id + "/role", new { role = CampusRoles.Administrator });
                await browser.ExpectAsync(403, "POST", AccountsPath + "/" + l.Id + "/deactivate");
                await browser.ExpectAsync(403, "POST", DevicesPath, new { name = "Unexpected", type = "Reader" });
                await browser.ExpectAsync(403, "POST", DevicesPath + "/" + ownerDevice.Id + "/revoke");
                await browser.ExpectAsync(200, "POST", Auth + "logout");
            }
        }
        Assert.True(await db.AuditEvents.AnyAsync(x => x.Action == AuditAction.AccessDenied && x.ActorId == a.Id && x.TargetId == "Resource"));
        await admin.ExpectAsync(409, "POST", "/api/fixtures/accounts", new { email = "other@example.invalid",
            password, role = CampusRoles.Student, institutionalId = "DEMO-S01" });
        await admin.ExpectAsync(409, "POST", "/api/fixtures/accounts", new { email = "other@example.invalid",
            password, role = CampusRoles.Teacher, institutionalId = "DEMO-T01" });
        await admin.ExpectAsync(400, "POST", "/api/fixtures/accounts", new { email = "other@example.invalid",
            password, role = CampusRoles.Student, studentId = b.StudentId, institutionalId = "DEMO-S03" });
        foreach (var invalid in new[] { "", " ", "bad id", "MISSING", new string('a', 49) })
            await admin.ExpectAsync(400, "POST", "/api/fixtures/accounts", new { email = "other@example.invalid",
                password, role = CampusRoles.Student, institutionalId = invalid });
        await admin.ExpectAsync(409, "PUT", AccountsPath + "/" + a.Id + "/role", new { role = CampusRoles.Administrator });
        using var active = Browser.Connect(app);
        await active.LoginAsync(a.Email, password);
        var linked = await db.Students.SingleAsync(x => x.Id == a.StudentId);
        linked.Active = false;
        await db.SaveChangesAsync();
        await active.ExpectAsync(401, "GET", Auth + "me");
    }

    [SqlFact]
    public async Task DeviceOwnershipRotationRevocationAndRaces()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        await using var app = box.Application();
        await app.StartAsync();
        using var admin = await Browser.BootstrapAsync(app);
        using var other = Browser.Connect(app);
        var password = Browser.Password();
        var staff = await admin.CreateAsync("other@example.invalid", password, CampusRoles.Administrator);
        await other.LoginAsync(staff.Email, password);
        var input = new { name = "Desk 1", type = "Reader" };
        await admin.ExpectAsync(400, "POST", DevicesPath, new { input.name, type = "Invalid" });
        await admin.ExpectAsync(400, "POST", DevicesPath, new { input.name, input.type, ownerId = staff.Id });
        await admin.ExpectAsync(400, "POST", DevicesPath, input, csrf: "");
        var first = await admin.ReadAsync<DeviceReceipt>("POST", DevicesPath, input, 201);
        var second = await other.ReadAsync<DeviceReceipt>("POST", DevicesPath, input, 201);
        await admin.ExpectAsync(409, "POST", DevicesPath, input);
        string path = DevicesPath + "/" + first.Id;
        await other.ExpectAsync(404, "GET", path);
        await other.ExpectAsync(404, "POST", path + "/revoke");
        using var machine = Browser.Connect(app);
        static string CheckIn(Guid id) => "/api/devices/" + id + "/check-in";
        var check = CheckIn(first.Id);
        await admin.ExpectAsync(401, "POST", check, credential: first.Credential);
        await machine.ExpectAsync(401, "POST", CheckIn(Guid.NewGuid()), credential: first.Credential);
        await machine.ExpectAsync(401, "POST", check, credential: Browser.Password());
        await machine.ExpectAsync(401, "POST", check, credential: second.Credential);
        var issued = await machine.ReadAsync<DeviceReceipt>("POST", check, credential: first.Credential);
        Assert.True(issued.Credential != first.Credential);
        await machine.ExpectAsync(401, "POST", check, credential: first.Credential);
        var overview = await admin.ReadAsync<JsonElement>("GET", path);
        Assert.False(overview.TryGetProperty("credentialHash", out _));
        Assert.False(overview.TryGetProperty("credential", out _));
        Assert.NotNull(overview.GetProperty("lastSeenUtc").GetString());
        using var rival = Browser.Connect(app);
        var results = await Task.WhenAll(machine.SendAsync("POST", check, credential: issued.Credential),
            rival.SendAsync("POST", check, credential: issued.Credential));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Unauthorized);
        var accepted = Assert.Single(results, r => r.IsSuccessStatusCode);
        var rotated = (await System.Net.Http.Json.HttpContentJsonExtensions.ReadFromJsonAsync<DeviceReceipt>(accepted.Content))!;
        await admin.ExpectAsync(200, "POST", path + "/revoke");
        await admin.ExpectAsync(409, "POST", path + "/revoke");
        await machine.ExpectAsync(401, "POST", check, credential: rotated.Credential);
        await admin.ExpectAsync(200, "POST", AccountsPath + "/" + staff.Id + "/deactivate");
        await machine.ExpectAsync(401, "POST", CheckIn(second.Id), credential: second.Credential);
        Assert.Equal(2, await db.TrustedDevices.CountAsync(d => d.RevokedUtc != null && d.CredentialHash.Length == 32));
        foreach (var action in new[] { AuditAction.DeviceRegistered, AuditAction.DeviceRevoked,
                                       AuditAction.DeviceAuthenticated, AuditAction.DeviceDenied })
            Assert.True(await db.AuditEvents.AnyAsync(x => x.Action == action));
    }
}
