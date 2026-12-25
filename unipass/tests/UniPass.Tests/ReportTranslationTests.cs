using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Controllers;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;
using Xunit;

namespace UniPass.Tests;

public sealed class ReportTranslationTests : IDisposable
{
    private readonly UniPassDbContext db = new(new DbContextOptionsBuilder<UniPassDbContext>()
        .UseSqlServer("Server=localhost;Database=UniPassScriptOnly;Integrated Security=True;",
            sql => sql.UseCompatibilityLevel(170)).Options);

    private string Translate(string role, string area, PortalController.Filter filter)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, role) }, "test"));
        var actor = new Account { Id = Guid.NewGuid(), StudentId = role == CampusRoles.Student ? 1 : null,
            TeacherId = role == CampusRoles.Teacher ? 1 : null };
        var query = PortalController.BuildList(db, principal, actor, DateTime.UtcNow, area, filter);
        return query.Take(2001).ToQueryString();
    }

    public static TheoryData<string> Areas
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var area in "marks effective sessions students teachers offerings enrollments assignments leave loans books visits cases users audit".Split(' '))
                data.Add(area);
            return data;
        }
    }

    [Theory, MemberData(nameof(Areas))]
    public void AdminReportsTranslateThroughSqlServerWithSearchAndStableOrdering(string area)
    {
        foreach (var filter in new[] { new PortalController.Filter { Snapshot = true },
            new PortalController.Filter { Snapshot = true, Sort = "title", Q = "demo", Status = "Active" } })
        {
            var sql = Translate(CampusRoles.Administrator, area, filter);
            Assert.Contains("ORDER BY", sql);
            Assert.Contains("TOP(", sql);
        }
    }

    [Theory]
    [InlineData(CampusRoles.Student, "leave")]
    [InlineData(CampusRoles.Teacher, "students")]
    [InlineData(CampusRoles.SecurityStaff, "visits")]
    [InlineData(CampusRoles.Librarian, "loans")]
    [InlineData(CampusRoles.Administrator, "invitations")]
    [InlineData(CampusRoles.Administrator, "references")]
    public void AnOrdinaryListDoesNotConferExportPermission(string role, string area)
    {
        var error = Assert.Throws<ApiException>(() => Translate(role, area, new() { Snapshot = true }));
        Assert.Equal(403, error.Status);
    }

    [Fact]
    public void LibraryCatalogueReportsTranslateAndRejectPageOffsets()
    {
        foreach (var area in new[] { "books", "copies" })
        {
            Assert.Contains("ORDER BY", Translate(CampusRoles.Librarian, area, new() { Snapshot = true, Q = "book" }));
            var error = Assert.Throws<ApiException>(() => Translate(CampusRoles.Librarian, area, new() { Snapshot = true, Page = 2 }));
            Assert.Equal(400, error.Status);
        }
    }

    public void Dispose() => db.Dispose();
}
