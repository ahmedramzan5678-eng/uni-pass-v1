using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace UniPass.Tests;

public sealed class IdentitySchemaTests
{
    [SqlFact]
    public async Task IdentityScriptIsAdditiveRepeatableAndEnforcesPersonConstraints()
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("FoundationAudit");
        await db.Database.ExecuteSqlRawAsync("INSERT Students(InstitutionalId,DisplayName,Active) VALUES ('TEST','Synthetic student',1); INSERT Teachers(InstitutionalId,DisplayName,Active) VALUES ('TEST','Synthetic teacher',1);");
        var sql = migrator.GenerateScript("FoundationAudit", "IdentityAndDevices", MigrationsSqlGenerationOptions.Idempotent);
        Assert.DoesNotContain("DROP ", sql);
        Assert.DoesNotContain("ALTER TABLE", sql);
        var batch = sql[..sql.LastIndexOf("GO", StringComparison.Ordinal)];
        await db.Database.ExecuteSqlRawAsync(batch);
        await db.Database.ExecuteSqlRawAsync(batch);
        Assert.Equal(3, (await db.Database.GetAppliedMigrationsAsync()).Count());
        Assert.Equal(5, await db.Roles.CountAsync());
        Assert.Equal(17, await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS [Value] FROM sys.tables WHERE is_ms_shipped = 0 AND name <> '__EFMigrationsHistory'").SingleAsync());
        Assert.Equal(16, await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS [Value] FROM sys.foreign_keys WHERE is_disabled=0 AND is_not_trusted=0").SingleAsync());
        Assert.Equal(1, await db.Students.CountAsync());
        Assert.Equal(1, await db.Teachers.CountAsync());

        async Task Invalid(string statement)
        {
            var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(statement));
            Assert.Equal(547, error.Number);
        }
        const string insert = "INSERT AspNetUsers (Id,Active,StudentId,TeacherId,CreatedUtc,EmailConfirmed," +
            "PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount) VALUES (NEWID(),1,";
        const string values = ",SYSUTCDATETIME(),0,0,0,1,0)";
        await Invalid(insert + "-1,NULL" + values);
        await Invalid(insert + "NULL,-1" + values);
        await Invalid(insert + "1,1" + values);
        await Invalid("INSERT AspNetRoles (Id,Name,NormalizedName) VALUES (NEWID(),'Admin','ADMIN')");
    }
}
