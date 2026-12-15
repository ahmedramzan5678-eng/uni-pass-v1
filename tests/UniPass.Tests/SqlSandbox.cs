using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api;
using UniPass.Api.Data;
using Xunit;

namespace UniPass.Tests;

public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("UNIPASS_TEST_SQL") != "1")
            Skip = "Set UNIPASS_TEST_SQL=1 to run disposable SQL Express tests.";
    }
}

// Deliberately cannot accept an application connection string or an existing database name.
internal sealed class SqlSandbox : IAsyncDisposable
{
    private const string Server = @"Server=.\SQLEXPRESS;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Pooling=False;Application Name=UniPass.Tests;";
    private readonly string name = "UniPassTest_" + Guid.NewGuid().ToString("N");
    private bool owned;
    private SqlSandbox() { }
    public string Connection => Server + "Database=" + name;

    public static async Task<SqlSandbox> CreateAsync()
    {
        if (Environment.GetEnvironmentVariable("UNIPASS_TEST_SQL") != "1" ||
            Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") != "Development")
            throw new InvalidOperationException("Disposable test environment required.");
        var box = new SqlSandbox();
        await box.MasterAsync($"CREATE DATABASE [{box.name}]");
        box.owned = true;
        await using (var check = new SqlConnection(box.Connection))
        {
            await check.OpenAsync();
            await using var probe = new SqlCommand("SELECT DB_NAME() WHERE SERVERPROPERTY('InstanceName')='SQLEXPRESS' AND SERVERPROPERTY('MachineName')=HOST_NAME()",check);
            if ((string?)await probe.ExecuteScalarAsync()!=box.name) throw new InvalidOperationException("Wrong isolated SQL target.");
        }
        var evidence = Environment.GetEnvironmentVariable("UNIPASS_TEST_MANIFEST");
        if (!string.IsNullOrWhiteSpace(evidence))
        {
            Directory.CreateDirectory(evidence);
            await File.WriteAllTextAsync(Path.Combine(evidence, box.name + ".txt"), "Created");
        }
        return box;
    }

    private async Task MasterAsync(string sql)
    {
        await using var connection = new SqlConnection(Server + "Database=master");
        await connection.OpenAsync();
        await using var cmd = new SqlCommand(sql, connection);
        await cmd.ExecuteNonQueryAsync();
    }

    public UniPassDbContext Context() => new(new DbContextOptionsBuilder<UniPassDbContext>()
        .UseSqlServer(Connection, sql => sql.UseCompatibilityLevel(170)).Options);

    public WebApplication Application(Action<WebApplicationBuilder>? customize = null, string? environment = null, string? contentRoot = null) =>
        Program.CreateApplication(contentRoot is null ? [] : ["--contentRoot", contentRoot], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Services.AddControllers().AddApplicationPart(typeof(FixtureAccountsController).Assembly);
            builder.Configuration["ConnectionStrings:UniPass"] = Connection;
            customize?.Invoke(builder);
            if (builder.Configuration.GetConnectionString("UniPass") != Connection)
                throw new InvalidOperationException("Sandbox connection was overridden.");
        }, environment);

    public async ValueTask DisposeAsync()
    {
        if (owned && name.StartsWith("UniPassTest_", StringComparison.Ordinal) &&
            Guid.TryParseExact(name[12..], "N", out _))
        {
            await MasterAsync($"DROP DATABASE [{name}]");
            owned = false;
            var evidence = Environment.GetEnvironmentVariable("UNIPASS_TEST_MANIFEST");
            if (!string.IsNullOrWhiteSpace(evidence))
                await File.AppendAllTextAsync(Path.Combine(evidence, name + ".txt"), " and removed");
        }
    }
}
