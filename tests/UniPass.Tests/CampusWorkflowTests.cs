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

public sealed class CampusWorkflowTests
{
    private static async Task<string> Post(Browser b, string op, object data) =>
        (await b.ReadAsync<Receipt>("POST", "/api/portal/" + op, data)).Id;
    private static async Task Race(Browser b, DemoRig r, string op, object data)
    {
        var token = (await b.ReadAsync<CsrfResponse>("GET", "/api/auth/csrf")).RequestToken;
        using var peer = Browser.Connect(r.App);
        var path = "/api/portal/" + op;
        var results = await Task.WhenAll(b.SendAsync("POST", path, data, token), peer.SendAsync("POST", path, data, token, b.Cookie));
        Assert.Equal(new[] { 200, 409 }, results.Select(x => (int)x.StatusCode).Order());
    }
    private static async Task<Browser> Signed(DemoRig r, string name, string? role = null)
    {
        var client = Browser.Connect(r.App);
        var email = name + "@example.invalid";
        if (role != null) await r.Operator.CreateAsync(email, r.Password, role);
        await client.LoginAsync(email, r.Password);
        return client;
    }
    [SqlFact]
    public async Task ScopedDashboardHistoryAndPrivateEvents()
    {
        await using var r=await DemoRig.StartAsync();
        var a=r.Operator;
        using var student=await Signed(r,"demo1");
        var who=await student.ReadAsync<AccountResponse>("GET","/api/auth/me");
        var history="/api/portal/accounts/"+who.Id+"/history";
        await student.ExpectAsync(403,"GET",history);
        var trail=await a.ReadAsync<List<PortalController.Entry>>("GET",history);
        Assert.Contains(trail,x=>x.Title=="AccountCreated");
        Assert.Contains(trail,x=>x.Title=="RoleAssigned" && x.Detail=="Student");
        var from=DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
        var to=DateTime.UtcNow.AddDays(2).ToString("yyyy-MM-dd");
        var url=$"/api/portal/activity/{from}/{to}";
        await student.ExpectAsync(403,"GET",url);
        await a.ExpectAsync(400,"GET",$"/api/portal/activity/{to}/{from}");
        var counts=await a.ReadAsync<int[]>("GET",url);
        Assert.Equal(4,counts.Length);
        int index=0;
        foreach(var area in new[]{"sessions","marks","leave","visits"})
            Assert.Equal((await a.ReadAsync<PortalController.Records>("GET",$"/api/portal/list/{area}?from={from}&to={to}")).Total,counts[index++]);
        foreach(var category in new[]{"Academic","Attendance","Library","Campus Services","Other"}){
            var key=await Post(student,"file",new{category,subject="Synthetic",details="Fixture"});
            Assert.Equal(category,Assert.Single((await a.ReadAsync<PortalController.Records>("GET","/api/portal/list/cases?ref="+key)).Rows).Category);
        }
        var note=Assert.Single((await a.ReadAsync<PortalController.Records>("GET","/api/portal/list/notifications?ref=1")).Rows);
        Assert.Equal("cases",note.RelatedArea);
        Assert.Empty((await student.ReadAsync<PortalController.Records>("GET","/api/portal/list/notifications?ref="+note.Id)).Rows);
        var previous=(await a.ReadAsync<Dictionary<string,int>>("GET","/api/portal/metrics"))["Unread notifications"];
        await Post(a,"read",new{id=long.Parse(note.Id)});
        Assert.Equal(previous-1,(await a.ReadAsync<Dictionary<string,int>>("GET","/api/portal/metrics"))["Unread notifications"]);
        await a.ExpectAsync(409,"POST","/api/portal/read",new{id=long.Parse(note.Id)});
    }

    [SqlFact]
    public async Task AcademicGraphConflictsTimetableAndReadScopes()
    {
        await using var r = await DemoRig.StartAsync();
        var a = r.Operator;
        using var teacher = await Signed(r, "teacher");
        using var student = await Signed(r, "demo1");
        var dept = long.Parse(await Post(a, "catalogue", new { kind = "Department", name = "Computing" }));
        var program = long.Parse(await Post(a, "catalogue", new { kind = "Program", name = "Software", departmentId = dept }));
        var id = long.Parse(await Post(a, "person", new { role = "Student", name = "Sample", unitId = program }));
        await Post(a, "person", new { role = "Student", id, name = "Sample", unitId = program, active = false });
        await Post(a, "person", new { role = "Teacher", name = "Lecturer", unitId = dept, designation = "Visiting" });
        Assert.False((await r.Db.Students.SingleAsync(s => s.Id == id)).Active);
        var room = long.Parse(await Post(a, "catalogue", new { kind = "Room", name = "Lab" }));
        var start = DateTime.UtcNow.AddDays(14);
        await Post(a, "catalogue", new { kind = "Term", code = "NEW", start = DateOnly.FromDateTime(start.AddDays(-2)), end = DateOnly.FromDateTime(start.AddDays(2)) });
        await Post(a, "catalogue", new { kind = "Course", code = "DS", name = "Data" });
        var offeringId = long.Parse(await Post(a, "catalogue", new { kind = "Offering", code = "DS", term = "NEW", section = "A" }));
        var teacherId = (await teacher.ReadAsync<AccountResponse>("GET", "/api/auth/me")).TeacherId;
        await Post(a, "assign", new { role = "Teacher", personId = teacherId, offeringId });
        await Post(a, "assign", new { role = "Student", personId = r.Student, offeringId });
        await a.ExpectAsync(400, "POST", "/api/portal/assign", new { role = "Student", personId = id, offeringId });
        var linkId = r.Student+"-"+offeringId;
        Assert.Single((await student.ReadAsync<PortalController.Records>("GET","/api/portal/list/enrollments?ref="+linkId)).Rows);
        Assert.Empty((await student.ReadAsync<PortalController.Records>("GET","/api/portal/list/enrollments?ref=9000-1")).Rows);
        await student.ExpectAsync(403,"GET","/api/portal/list/enrollments");
        var info = new { teacherId, roomId = room, offeringId, start, end = start.AddHours(1) };
        await student.ExpectAsync(403, "POST", "/api/portal/schedule", info);
        await a.ExpectAsync(400,"POST","/api/portal/schedule",info with {end=start});
        await a.ExpectAsync(400,"POST","/api/portal/schedule",info with {offeringId=999999});
        await a.ExpectAsync(400,"POST","/api/portal/schedule",info with {roomId=999999});
        var session = long.Parse(await Post(a, "schedule", info));
        await a.ExpectAsync(409,"POST","/api/portal/schedule", info);
        var conflict = long.Parse(await Post(a, "catalogue",new {kind="Offering",code="DS",term="NEW",section="B"}));
        var faculty=long.Parse(await Post(a,"person",new{role="Teacher",name="Second faculty"}));
        var otherRoom=long.Parse(await Post(a,"catalogue",new{kind="Room",name="Annex"}));
        await Post(a,"assign",new{role="Teacher",personId=faculty,offeringId=conflict});
        await Post(a,"assign",new{role="Teacher",personId=teacherId,offeringId=conflict});
        await a.ExpectAsync(409,"POST","/api/portal/schedule",info with {offeringId=conflict,teacherId=faculty});
        await a.ExpectAsync(409,"POST","/api/portal/schedule",info with {offeringId=conflict,roomId=otherRoom});
        await Post(a,"person",new{role="Teacher",name="Inactive faculty",id=faculty,active=false});
        await a.ExpectAsync(400,"POST","/api/portal/schedule",info with {offeringId=conflict,teacherId=faculty,roomId=otherRoom});
        await a.ExpectAsync(409, "POST", "/api/portal/schedule", info with { start = start.AddMinutes(5) });
        await Post(a, "schedule", new { id = session, teacherId, roomId = room, offeringId, start, end = start.AddHours(2) });
        var scoped = await student.ReadAsync<PortalController.Records>("GET", "/api/portal/list/sessions?term=NEW&course=DS");
        Assert.Equal(session.ToString(), Assert.Single(scoped.Rows).Id);
        var day = DateOnly.FromDateTime(start);
        var leaveId = await Post(student, "apply", new { start = day, end = day, kind = "Personal", reason = "Fixture" });
        await Post(a, "review", new { id = long.Parse(leaveId), status = "Approved", decision = "Confirmed" });
        var effective = "/api/portal/list/effective?term=NEW&course=DS";
        Assert.Equal("On Leave", Assert.Single((await student.ReadAsync<PortalController.Records>("GET", effective)).Rows).Status);
        await Post(teacher, "cancel", new { id = session, reason = "Closed" });
        Assert.Equal("Cancelled", Assert.Single((await student.ReadAsync<PortalController.Records>("GET", effective)).Rows).Status);
        await teacher.ExpectAsync(409, "POST", "/api/portal/cancel", new { id = session, reason = "Again" });
        await student.ExpectAsync(403, "GET", "/api/portal/list/users");
        await a.ExpectAsync(400, "GET", "/api/portal/list/users?q=a&q=b");
        await a.ExpectAsync(400, "GET", "/api/portal/list/users?unapproved=true");
        foreach (var view in "users invitations students teachers departments programs courses rooms terms offerings enrollments assignments history sessions marks corrections reviews cards references devices audit".Split(' '))
        {
            await a.ExpectAsync(200, "GET", "/api/portal/list/" + view);
            await a.ExpectAsync(200, "GET", "/api/portal/list/" + view + "?q=abc&page=1&sort=title");
        }
    }

    [SqlFact]
    public async Task CampusRoleIsolationTransitionsRacesAndPersistence()
    {
        await using var r = await DemoRig.StartAsync();
        var a = r.Operator;
        using var student = await Signed(r, "demo1");
        using var teacher = await Signed(r, "teacher");
        using var library = await Signed(r, "library", "Librarian");
        using var security = await Signed(r, "security", "Security Staff");
        using var other = Browser.Connect(r.App);
        await a.CreateAsync("other@example.invalid", r.Password, "Student", "DEMO-S02");
        await other.LoginAsync("other@example.invalid", r.Password);
        var leave = new { kind = "Personal", reason = "Synthetic", start = "2030-01-01", end = "2030-01-03" };
        await student.ExpectAsync(400, "POST", "/api/portal/apply", leave with { end = "2029-12-10" });
        var application = await Post(student, "apply", leave);
        await student.ExpectAsync(409, "POST", "/api/portal/apply", leave with { start = "2030-01-02" });
        var review = new { id = long.Parse(application), status = "Approved", decision = "Checked" };
        await teacher.ExpectAsync(403, "POST", "/api/portal/review", review);
        await Race(a, r, "review", review);
        await Post(a, "review", review with { id = long.Parse(await Post(teacher, "apply", leave)), status = "Rejected" });
        var bookId = long.Parse(await Post(library, "book", new { title = "Test book", author = "Synthetic" }));
        await Post(library, "copy", new { barcode = "B01", bookId });
        await Race(library, r, "lend", new { barcode = "B01", institutionalId = "DEMO-S01", due = DateTime.UtcNow.AddDays(4) });
        var loan = await r.Db.Loans.SingleAsync();
        await r.Db.Loans.ExecuteUpdateAsync(s => s.SetProperty(x => x.IssuedUtc, DateTime.UtcNow.AddDays(-3)).SetProperty(x => x.DueUtc, DateTime.UtcNow.AddDays(-1)));
        Assert.Equal(1, (await student.ReadAsync<PortalController.Records>("GET", "/api/portal/list/loans?status=Overdue")).Total);
        await Race(library, r, "return", new { loan.Id });
        var visit = long.Parse(await Post(security, "visit", new { visitor = "Test", host = "Office", purpose = "Visit", until = DateTime.UtcNow.AddHours(2) }));
        await security.ExpectAsync(409, "POST", "/api/portal/exit", new { id = visit });
        await security.ExpectAsync(409, "POST", "/api/portal/enter", new { id = visit });
        await Post(a, "authorize-visit", new { id = visit, status = "Approved", decision = "Host confirmed" });
        await Race(security, r, "enter", new { id = visit });
        await Race(security, r, "exit", new { id = visit });
        await student.ExpectAsync(400,"POST","/api/portal/file",new{category="Unknown",subject="Bad category",details="Example"});
        var issue = long.Parse(await Post(student, "file", new { category = "Academic", subject = "Confidential", details = "Private message" }));
        await Post(a, "answer", new { id = issue, message = "Reply", resolve = false });
        await Race(a, r, "answer", new { id = issue, message = "Done", resolve = true });
        Assert.Equal(2, await r.Db.CaseReplies.CountAsync());
        await a.ExpectAsync(409,"POST","/api/portal/answer",new{id=issue,message="Closed",resolve=false});
        await other.ExpectAsync(403,"POST","/api/portal/answer",new{id=issue,message="No",resolve=false});
        var exact="/api/portal/list/cases?category=Academic&ref="+issue;
        Assert.Equal("Resolved", Assert.Single((await student.ReadAsync<PortalController.Records>("GET",exact)).Rows).Status);
        Assert.Empty((await other.ReadAsync<PortalController.Records>("GET",exact)).Rows);
        Assert.Empty((await other.ReadAsync<PortalController.Records>("GET","/api/portal/list/replies")).Rows);
        Assert.Contains((await student.ReadAsync<PortalController.Records>("GET","/api/portal/list/notifications")).Rows, n=>n.RelatedArea=="cases" && n.RelatedId==issue.ToString());
        await Post(a, "broadcast", new { role = "Teacher", message = "Check your timetable" });
        foreach (var area in new[] { "leave", "loans", "cases", "replies", "notifications" })
            Assert.Equal(0, (await other.ReadAsync<PortalController.Records>("GET", "/api/portal/list/" + area)).Total);
        foreach (var area in new[] { "leave", "books", "copies", "loans", "cases", "replies", "visits", "notifications" })
            await a.ExpectAsync(200, "GET", "/api/portal/list/" + area + "?sort=title&q=Test");
        foreach (var area in new[] { "cases", "leave", "audit", "visits", "users", "marks", "devices" })
            await library.ExpectAsync(403, "GET", "/api/portal/list/" + area);
        var note = (await student.ReadAsync<PortalController.Records>("GET", "/api/portal/list/notifications?status=Unread")).Rows.First();
        await other.ExpectAsync(404, "POST", "/api/portal/read", new { id = long.Parse(note.Id) });
        await Post(student, "read", new { id = long.Parse(note.Id) });
        Assert.True(await r.Db.AuditEvents.AnyAsync(e => e.Action == AuditAction.LeaveDecided));
        foreach (var user in new[] { student, teacher, library, security, a }) await user.ExpectAsync(200, "GET", "/api/portal/metrics");
    }
}
