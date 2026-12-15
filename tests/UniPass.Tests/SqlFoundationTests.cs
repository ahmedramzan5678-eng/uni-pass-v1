using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using Xunit;

namespace UniPass.Tests;

public sealed class SqlFoundationTests
{
    [SqlFact]
    public async Task PopulatedUpgradeRecoversFromInterruptedScript()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await using var app = box.Application();
        await app.StartAsync();
        using var client = app.GetTestClient();
        const string ready = "/api/health/ready";
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("InitialAcademicFoundation");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(ready)).StatusCode);
        await db.Database.ExecuteSqlRawAsync("INSERT Students(InstitutionalId, DisplayName, Active) VALUES ('PRE-UPGRADE','Synthetic baseline',1)");

        var script = migrator.GenerateScript("InitialAcademicFoundation", "FoundationAudit",
            MigrationsSqlGenerationOptions.Idempotent);
        var batch = script[..script.LastIndexOf("GO", StringComparison.Ordinal)];
        // Simulate losing the upgrade transaction immediately before commit.
        await db.Database.ExecuteSqlRawAsync(batch.Replace("COMMIT;", "ROLLBACK;"));
        Assert.Single(await db.Database.GetAppliedMigrationsAsync());
        await db.Database.ExecuteSqlRawAsync(batch);
        await db.Database.ExecuteSqlRawAsync(batch);
        Assert.Equal(2, (await db.Database.GetAppliedMigrationsAsync()).Count());
        await db.Database.MigrateAsync();
        Assert.Equal("PRE-UPGRADE", (await db.Students.AsNoTracking().SingleAsync()).InstitutionalId);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(ready)).StatusCode);
        Assert.Equal(8, await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS [Value] FROM sys.foreign_keys WHERE name LIKE 'FK_ClassSessions%' OR name LIKE 'FK_CardAssignments%' OR name LIKE 'FK_StudentEnrollments%' OR name LIKE 'FK_TeachingAssignments%'").SingleAsync());
    }

    [SqlFact]
    public async Task SeedAndVerifyRelationalRules()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        await using var app = box.Application(environment: Environments.Development);
        await app.StartAsync();
        await using var scope = app.Services.CreateAsyncScope();
        var seed = scope.ServiceProvider.GetRequiredService<DemoSeeder>();
        await seed.SeedAsync(default);
        await seed.SeedAsync(default);
        Assert.Equal(5, await db.Students.CountAsync());
        Assert.Equal(1, await db.Teachers.CountAsync());
        Assert.Equal(10, await db.StudentEnrollments.CountAsync());
        Assert.Equal(2, await db.TeachingAssignments.CountAsync());
        Assert.Equal(2, await db.ClassSessions.CountAsync());
        var audit = await db.AuditEvents.SingleAsync();
        Assert.Null(audit.ActorId);
        Assert.Equal(AuditAction.DemoSeeded, audit.Action);
        Assert.NotEmpty(audit.CorrelationId);
        Assert.InRange(audit.OccurredUtc, DateTime.UtcNow.AddMinutes(-2), DateTime.UtcNow);
        using var client = await Browser.BootstrapAsync(app);
        var dto = Assert.Single((await client.ReadAsync<OfferingResponse[]>("GET", "/api/offerings?term=DEMO-V1&limit=1"))!);
        Assert.Equal("DEMO101", dto.CourseCode);
        Assert.Equal("DEMO", dto.SectionCode);

        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "academic-foundation.sql")));
        Assert.Empty(await db.RfidCards.ToListAsync());
        Assert.Equal(5, await db.Students.CountAsync());
        async Task Reject(string sql, params int[] codes)
        {
            var ex = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(sql));
            Assert.Contains(ex.Number, codes);
        }
        await Reject("INSERT StudentEnrollments VALUES (-1,-1)", 547);
        await Reject("INSERT Students(InstitutionalId, DisplayName, Active) VALUES ('DEMO-S01','Duplicate',1)", 2601, 2627);
        await Reject("UPDATE ClassSessions SET ScheduledEndUtc=ScheduledStartUtc", 547);
        await Reject("UPDATE ClassSessions SET CancelledUtc=SYSUTCDATETIME()", 547);
        await Reject("INSERT RfidCards VALUES (0x11,'Unknown')", 547);

        var session = await db.ClassSessions.OrderBy(s => s.Id).FirstAsync();
        await using var writer = box.Context();
        var other = await writer.ClassSessions.SingleAsync(s => s.Id == session.Id);
        other.ScheduledEndUtc = other.ScheduledEndUtc.AddMinutes(1);
        await writer.SaveChangesAsync();
        Assert.NotEqual(session.Version, other.Version);
        session.ScheduledEndUtc = session.ScheduledEndUtc.AddMinutes(2);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
    }

    [SqlFact]
    public async Task SeedRefusesProductionAndConflictingIdentities()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        db.Students.Add(new() { InstitutionalId = "DEMO-S01", DisplayName = "Existing synthetic" });
        await db.SaveChangesAsync();
        foreach (var env in new[] { Environments.Production, Environments.Development })
        {
            await using var app = box.Application(environment: env);
            await using var scope = app.Services.CreateAsyncScope();
            var seed = scope.ServiceProvider.GetRequiredService<DemoSeeder>();
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => seed.SeedAsync(default));
            Assert.Contains(env == Environments.Production ? "Development only" : "already in use", ex.Message);
        }
        Assert.Equal("Existing synthetic", (await db.Students.AsNoTracking().SingleAsync()).DisplayName);
        Assert.Empty(await db.Teachers.ToListAsync());
    }
}

