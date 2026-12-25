using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api.Contracts;
using UniPass.Api.Controllers;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using Xunit;

namespace UniPass.Tests;

public sealed class PortableJourneyTests
{
    [Fact]
    public async Task AdminStudentAndCardLifecycle()
    {
        await using var rig = new PortableDatabase();
        await rig.StartAsync();
        using var admin = await Browser.BootstrapAsync(rig.App);
        var email = "teststudent@example.invalid";
        var password = Browser.Password();
        var student = await admin.CreateAsync(email, password, CampusRoles.Student, "DEMO-S01");
        using var learner = Browser.Connect(rig.App);
        await learner.LoginAsync(email, password);
        rig.App.Configuration["Demo:ClerkId"] = (await admin.ReadAsync<AccountResponse>("GET", "/api/auth/me")).Id.ToString();
        var activity = await learner.ReadAsync<AuthController.Activity[]>("GET", "/api/auth/activity");
        Assert.Equal(new[] { "LoginSucceeded", "AccountCreated" }, activity.Select(x => x.Event));
        Assert.All(activity, x => Assert.Equal(DateTimeKind.Utc, x.AtUtc.Kind));
        await learner.ExpectAsync(400, "GET", "/api/auth/activity?id=" + student.Id);
        using var stranger = Browser.Connect(rig.App);
        await stranger.ExpectAsync(401, "GET", "/api/auth/activity");
        var issue = new { studentId = student.StudentId, code = "DEMO-0099" };
        await learner.ExpectAsync(403, "POST", DemoRig.Cards, issue);
        var card = await admin.ReadAsync<CardInfo>("POST", DemoRig.Cards, issue);
        await admin.ExpectAsync(409, "POST", DemoRig.Cards, issue);
        var path = DemoRig.Cards + "/" + card.Id;
        foreach (string status in new[] { "Suspended", "Active", "Released" })
            await admin.ExpectAsync(200, "PUT", path, new { status });
        var again = await admin.ReadAsync<CardInfo>("POST", DemoRig.Cards, issue);
        Assert.Equal(card.Id, again.Id);
        await admin.ExpectAsync(200, "PUT", path, new { status = "Lost" });
        await admin.ExpectAsync(409, "POST", DemoRig.Cards, issue);
        await using var scope = rig.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<UniPassDbContext>();
        Assert.Equal(2, await db.CardAssignments.CountAsync(a => a.EndedUtc != null));
        Assert.False(await db.CardAssignments.AnyAsync(a => a.EndedUtc == null));
        Assert.Equal("Lost", (await db.RfidCards.SingleAsync()).Status);
        await learner.ExpectAsync(403, "GET", "/api/portal/list/leave?snapshot=true");
        await admin.ExpectAsync(400, "GET", "/api/portal/list/students?snapshot=true&page=2");
        await admin.ExpectAsync(400, "GET", "/api/portal/list/students?snapshot=true&snapshot=false");
        await admin.ExpectAsync(400, "GET", "/api/portal/list/students?unknown=1");
        var report = await admin.ReadAsync<PortalController.Records>("GET", "/api/portal/list/students?snapshot=true");
        Assert.Equal(5, report.Total);
        Assert.Equal(report.Total, report.Rows.Count);
    }

    [Fact]
    public async Task FiveRolesCompleteCampusHandoffsWithPersistedOwnershipAndReceipts()
    {
        await using var rig = new PortableDatabase();
        await rig.StartAsync();
        using var admin = await Browser.BootstrapAsync(rig.App);
        async Task<Browser> Person(string email, string role, string? identifier = null)
        {
            var password = Browser.Password();
            await admin.CreateAsync(email, password, role, identifier);
            var client = Browser.Connect(rig.App);
            await client.LoginAsync(email, password);
            return client;
        }
        using var student = await Person("one@example.invalid", CampusRoles.Student, "DEMO-S01");
        using var other = await Person("two@example.invalid", CampusRoles.Student, "DEMO-S02");
        using var teacher = await Person("teacher@example.invalid", CampusRoles.Teacher, "DEMO-T01");
        using var library = await Person("lib@example.invalid", CampusRoles.Librarian);
        using var gate = await Person("gate@example.invalid", CampusRoles.SecurityStaff);
        const string root = "/api/portal/";
        static async Task<long> Write(Browser client, string op, object body) =>
            long.Parse((await client.ReadAsync<PortalController.Receipt>("POST", root + op, body)).Id);
        static Task<PortalController.Records> Read(Browser client, string area) =>
            client.ReadAsync<PortalController.Records>("GET", root + "list/" + area);
        var request = new { start = "2030-06-06", end = "2030-06-07", kind = "Medical", reason = "Test" };
        var leave = await Write(student, "apply", request);
        await student.ExpectAsync(409, "POST", root+"apply", request);
        var review = new { id = leave, status = "Approved", decision = "Sample decision" };
        await teacher.ExpectAsync(403, "POST", root+"review", review);
        await Write(admin,"review", review);
        Assert.Equal("Approved", Assert.Single((await Read(student, "leave")).Rows).Status);
        Assert.Empty((await Read(other, "leave")).Rows);
        var complaint = await Write(student, "file", new {subject = "Room", details = "Test", category = "Academic"});
        await Write(admin, "answer", new { id = complaint, message = "Checked", resolve = true });
        Assert.Equal("Resolved", Assert.Single((await Read(student, "cases")).Rows).Status);
        Assert.Empty((await Read(other, "replies")).Rows);
        var bookId = await Write(library, "book", new {title = "Networks", author = "Sample"});
        const string barcode = "TEST-001";
        await Write(library, "copy", new {bookId, barcode});
        var loanInput = new {barcode, institutionalId = "DEMO-S01", due = DateTime.UtcNow.AddDays(2)};
        var loan = await Write(library, "lend", loanInput);
        await library.ExpectAsync(409, "POST", root+"lend", loanInput);
        Assert.Single((await Read(student, "loans")).Rows);
        Assert.Empty((await Read(other, "loans")).Rows);
        await Write(library, "return", new {id = loan});
        Assert.Equal("Returned", Assert.Single((await Read(student, "loans")).Rows).Status);
        var visit = await Write(gate, "visit", new { visitor = "Guest", host = "Lab", purpose = "Test", until = DateTime.UtcNow.AddHours(1) });
        await gate.ExpectAsync(409, "POST", root+"enter", new {id = visit});
        await Write(admin, "authorize-visit", new { id = visit, status = "Approved", decision = "Test" });
        await Write(gate, "enter", new {id = visit});
        await Write(gate, "exit", new {id = visit});
        Assert.Equal("Exited", Assert.Single((await Read(gate, "visits")).Rows).Status);
        await admin.ExpectAsync(200, "POST", root+"broadcast", new {role = CampusRoles.Teacher, message = "Staff only"});
        Assert.Contains((await Read(teacher,"notifications")).Rows, r => r.Detail == "Staff only");
        Assert.DoesNotContain((await Read(student,"notifications")).Rows, r => r.Detail == "Staff only");
    }

    [Fact]
    public async Task ReportLimitDoesNotTruncateOrBreakNormalPaging()
    {
        await using var rig = new PortableDatabase();
        await rig.StartAsync();
        using var admin = await Browser.BootstrapAsync(rig.App);
        await using var scope = rig.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<UniPassDbContext>();
        db.Students.AddRange(Enumerable.Range(1,1996).Select(n =>
            new Student { InstitutionalId = $"RPT-{n:D5}", DisplayName = "Sample" }));
        await db.SaveChangesAsync();
        const string list = "/api/portal/list/students?";
        await admin.ExpectAsync(413, "GET", list+"snapshot=true");
        var page = await admin.ReadAsync<PortalController.Records>("GET", list+"page=101");
        Assert.Equal(2001, page.Total);
        Assert.Single(page.Rows);
        var filtered = await admin.ReadAsync<PortalController.Records>("GET", list+"q=Sample&snapshot=true");
        Assert.Equal(1996, filtered.Rows.Count);
        Assert.Equal(1996, filtered.Rows.DistinctBy(r => r.Id).Count());
    }
}
