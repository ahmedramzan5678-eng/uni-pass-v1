using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UniPass.Api;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using Xunit;

namespace UniPass.Tests;

public sealed class FoundationTests
{
    private const string UnavailableDatabase =
        "Server=tcp:127.0.0.1,1;Database=UniPassTest;Integrated Security=True;Encrypt=True;Connect Timeout=1;ConnectRetryCount=0";

    [Theory]
    [InlineData("/api/health/live", HttpStatusCode.OK, "alive")]
    [InlineData("/api/health/ready", HttpStatusCode.ServiceUnavailable, "database_unavailable")]
    public async Task HealthSeparatesApplicationAndDatabase(string route, HttpStatusCode expected, string state)
    {
        await using var app = Program.CreateApplication([], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Configuration["ConnectionStrings:UniPass"] = UnavailableDatabase;
        });
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync(route);
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal($"{{\"status\":\"{state}\"}}", await response.Content.ReadAsStringAsync());
    }

    private static UniPassDbContext CreateContext() => new(
        new DbContextOptionsBuilder<UniPassDbContext>()
            .UseSqlServer(UnavailableDatabase, sql => sql.UseCompatibilityLevel(170)).Options);

    [Fact]
    public void MigrationContainsFixedWindowAssignmentAndCancellationGuards()
    {
        using var db = CreateContext();
        var script = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("DATEADD(minute, -30, [ScheduledStartUtc])", script);
        Assert.Contains("DATEADD(minute, 30, [ScheduledStartUtc])", script);
        Assert.Contains("CK_ClassSessions_Cancellation", script);
        Assert.Contains("WHERE [EndedUtc] IS NULL", script);
        Assert.Contains("FK_ClassSessions_TeachingAssignments", script);
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void VocabularyMatchesBaseline()
    {
        Assert.Equal(new[] { "Present", "Absent", "Late", "On Leave", "Pending Review" },
            Enum.GetValues<AttendanceStatus>().Select(x => x.Label()));
        Assert.Equal("Attendance already marked for this class.", AttendanceVocabulary.DuplicateMessage);
        Assert.Equal(new[] { "Student", "Teacher", "Administrator", "Security Staff", "Librarian" },
            new[] { CampusRoles.Student, CampusRoles.Teacher, CampusRoles.Administrator, CampusRoles.SecurityStaff, CampusRoles.Librarian });
    }
}
