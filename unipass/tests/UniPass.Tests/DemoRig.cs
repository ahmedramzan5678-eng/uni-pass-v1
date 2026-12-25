using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Infrastructure;
using Xunit;

namespace UniPass.Tests;

internal sealed class DemoTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class DemoRig : IAsyncDisposable
{
    internal const string Cards = "/api/admin/demo/cards";
    internal const string Admin = "/api/admin/demo/";
    internal const string Auth = "/api/auth/";
    internal const string Devices = "/api/admin/devices";
    internal static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
    internal static string Python => Path.Combine(Root, OperatingSystem.IsWindows() ? ".venv/Scripts/python.exe" : ".venv/bin/python");
    internal static string Service => Path.Combine(Root, "src/UniPass.FaceService");
    internal static byte[] Image => File.ReadAllBytes(Path.Combine(Service, "tests/synthetic/avatar.jpg"));
    private readonly SqlSandbox box;
    internal readonly DemoTime Clock = new();
    internal WebApplication App { get; private set; } = null!;
    internal UniPassDbContext Db { get; }
    internal Browser Operator { get; private set; } = null!;
    internal Browser Machine { get; private set; } = null!;
    internal DeviceReceipt Reader { get; set; } = null!;
    internal DeviceReceipt Camera { get; set; } = null!;
    internal long Student { get; private set; }
    internal long Session { get; private set; }
    internal string Scan => $"/api/station/{Reader.Id}/scan";
    internal string Capture(Guid token) => $"/api/station/{Camera.Id}/capture/{token}";
    internal string Reference => Admin + "references/" + Student;
    internal readonly string Password = Browser.Password();

    private DemoRig(SqlSandbox box)
    {
        this.box = box;
        Db = box.Context();
    }

    public static async Task<DemoRig> StartAsync(Action<WebApplicationBuilder>? configure = null)
    {
        var rig = new DemoRig(await SqlSandbox.CreateAsync());
        try { await rig.InitializeAsync(configure); return rig; }
        catch { await rig.DisposeAsync(); throw; }
    }

    private async Task InitializeAsync(Action<WebApplicationBuilder>? configure)
    {
        await Db.Database.MigrateAsync();
        App = box.Application(b =>
        {
            b.Services.AddSingleton<TimeProvider>(Clock);
            b.Configuration["Demo:Enabled"] = "true";
            b.Configuration["Demo:MinimumSimilarity"] = "0.95";
            configure?.Invoke(b);
        }, Environments.Development, Path.Combine(Root, "src/UniPass.Api"));
        await App.StartAsync();
        await using var scope = App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<UniPassDbContext>();
        var actual = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(db.Database.GetDbConnection().ConnectionString);
        var expected = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(box.Connection);
        Assert.Equal(expected.DataSource, actual.DataSource);
        Assert.Equal(expected.InitialCatalog, actual.InitialCatalog);
        Assert.Equal(expected.Encrypt, actual.Encrypt);
        Assert.True(actual.IntegratedSecurity && !actual.Pooling && actual.TrustServerCertificate);
        var differences = actual.Keys.Cast<string>().Where(k => !Equals(actual[k], expected[k])).ToArray();
        Assert.True(actual.EquivalentTo(expected), "Differing option names: " + string.Join(", ", differences));
        Assert.Equal(expected.InitialCatalog, await db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS [Value]").SingleAsync());
        var seed = scope.ServiceProvider.GetRequiredService<DemoSeeder>();
        await seed.SeedAsync(default);
        Student = (await Db.Students.SingleAsync(x => x.InstitutionalId == "DEMO-S01")).Id;
        var session = await Db.ClassSessions.OrderBy(x => x.Id).FirstAsync();
        Session = session.Id;
        Clock.Now = new DateTimeOffset(session.ScheduledStartUtc, TimeSpan.Zero);
        Operator = await Browser.BootstrapAsync(App);
        Machine = Browser.Connect(App);
        var me = await Operator.ReadAsync<AccountResponse>("GET", Auth + "me");
        App.Configuration["Demo:ClerkId"] = me.Id.ToString();
        await Operator.CreateAsync("demo1@example.invalid", Password, CampusRoles.Student, "DEMO-S01");
        await Operator.CreateAsync("teacher@example.invalid", Password, CampusRoles.Teacher, "DEMO-T01");
        Reader = await Operator.ReadAsync<DeviceReceipt>("POST", Devices, new { type = "Reader", name = "Reader 1" }, 201);
        Camera = await Operator.ReadAsync<DeviceReceipt>("POST", Devices, new { type = "Camera", name = "Camera 1" }, 201);
        App.Configuration["Demo:ReaderId"] = Reader.Id.ToString();
        App.Configuration["Demo:CameraId"] = Camera.Id.ToString();
    }

    public static ByteArrayContent Upload(byte[] image, Guid? correlation = null, bool consent = false, string mime = "image/jpeg")
    {
        var part = new ByteArrayContent(image);
        part.Headers.ContentType = new MediaTypeHeaderValue(mime);
        if (consent) part.Headers.Add("X-Demo-Consent", "confirmed");
        if (correlation != null) part.Headers.Add("X-Correlation-ID", correlation.ToString());
        return part;
    }

    public Task<CardInfo> IssueAsync(string code = "DEMO-0001") =>
        Operator.ReadAsync<CardInfo>("POST", Cards, new { code, studentId = Student });

    public async Task<CardInfo> PrepareAsync()
    {
        var card = await IssueAsync();
        await Operator.ExpectAsync(200, "POST", Reference, Upload(Image, consent: true));
        return card;
    }

    public object ScanBody(string code = "DEMO-0001") => new { code, sessionId = Session };

    public async Task<ScanReceipt> BeginAsync()
    {
        var result = await Machine.ReadAsync<ScanReceipt>("POST", Scan, ScanBody(), credential: Reader.Credential);
        Assert.Equal("DEMO MODE", result.Mode);
        Reader = new(Reader.Id, result.NextCredential);
        return result;
    }

    public Task<HttpResponseMessage> SubmitAsync(Guid token, byte[]? image = null) =>
        Machine.SendAsync("POST", Capture(token), Upload(image ?? Image, token), credential: Camera.Credential);

    public async ValueTask DisposeAsync()
    {
        Machine?.Dispose();
        Operator?.Dispose();
        if (App != null) await App.DisposeAsync();
        await Db.DisposeAsync();
        await box.DisposeAsync();
    }
}
