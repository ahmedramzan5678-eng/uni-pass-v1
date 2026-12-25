using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UniPass.Api;
using UniPass.Api.Application;
using UniPass.Api.Data;

namespace UniPass.Tests;

// Test-only provider. The real SQL Server migrations and concurrency tests stay separate.
internal sealed class PortableDatabase : IAsyncDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:;Foreign Keys=True");
    public WebApplication App { get; private set; } = null!;

    private sealed class Schema(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder model, DbContext db)
        {
            base.Customize(model, db);
            foreach (var entity in model.Model.GetEntityTypes())
            {
                if (entity.FindProperty("Version") is { IsConcurrencyToken: true } version)
                    version.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
            }
            var sessions = model.Entity<UniPass.Api.Domain.ClassSession>();
            sessions.Property(s => s.AttendanceOpensUtc).HasComputedColumnSql("datetime([ScheduledStartUtc],'-30 minutes')", true);
            sessions.Property(s => s.AttendanceClosesUtc).HasComputedColumnSql("datetime([ScheduledStartUtc],'+30 minutes')", true);
        }
    }

    public async Task StartAsync(Action<WebApplicationBuilder>? configure = null)
    {
        await connection.OpenAsync();
        connection.CreateCollation("Latin1_General_100_BIN2", string.CompareOrdinal);
        connection.CreateFunction<string?,int?>("LEN", s => s?.Length);
        connection.CreateFunction<byte[]?,int?>("DATALENGTH", bytes => bytes?.Length);
        App = Program.CreateApplication([], b =>
        {
            b.WebHost.UseTestServer();
            b.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
            b.Services.AddControllers().AddApplicationPart(typeof(FixtureAccountsController).Assembly);
            b.Services.RemoveAll<IDbContextOptionsConfiguration<UniPassDbContext>>();
            b.Services.AddDbContext<UniPassDbContext>(o => o.UseSqlite(connection)
                .ReplaceService<IModelCustomizer, Schema>());
            b.Configuration["Demo:Enabled"] = "true";
            b.Configuration["Demo:MinimumSimilarity"] = "0.95";
            b.Configuration["Mail:Enabled"] = "false";
            configure?.Invoke(b);
        }, "Development");
        await using var scope = App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<UniPassDbContext>();
        await db.Database.EnsureCreatedAsync();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(default);
        await App.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (App is not null) await App.DisposeAsync();
        await connection.DisposeAsync();
    }
}
