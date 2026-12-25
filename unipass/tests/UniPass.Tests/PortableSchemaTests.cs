using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using Xunit;

namespace UniPass.Tests;

public sealed class PortableSchemaTests
{
    [Fact]
    public void SqlServerSchemaMatchesMigrationsWithoutOpeningADatabase()
    {
        using var db = new UniPassDbContext(new DbContextOptionsBuilder<UniPassDbContext>()
            .UseSqlServer("Server=localhost;Database=UniPassScriptOnly;Integrated Security=True;",
                sql => sql.UseCompatibilityLevel(170)).Options);
        Assert.False(db.Database.HasPendingModelChanges());
        var sql = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CK_RfidCards_Status", sql);
        Assert.Contains("CK_CardAssignments_Dates", sql);
        var assignment = db.Model.FindEntityType(typeof(CardAssignment))!;
        var index = Assert.Single(assignment.GetIndexes(), i => i.IsUnique && i.Properties[0].Name == "CardId");
        Assert.Equal("[EndedUtc] IS NULL", index.GetFilter());
        Assert.Equal(2, assignment.GetForeignKeys().Count());
        Assert.Equal(128, db.Model.FindEntityType(typeof(RfidCard))!.FindProperty("Identifier")!.GetMaxLength());
    }
}
