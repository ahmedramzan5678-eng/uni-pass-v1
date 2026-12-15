using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Claims;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;

// Test-only launcher. Never accept a server or database from settings or arguments.
var accountsOnly = args is ["--emulator-accounts"];
var reportsOnly = args is ["--emulator-reports"];
var decisions = args is ["--emulator-decisions"];
var restore = args is ["--emulator-resume"];
var mobile = decisions || restore || accountsOnly || reportsOnly || args is ["--emulator-only"];
using var tls = mobile ? System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12(
    Convert.FromBase64String(Console.ReadLine() ?? throw new InvalidOperationException("Missing isolated HTTPS configuration")), null) : null;
var id = Guid.NewGuid().ToString("N");
var instance = "UPWeb_" + id[..16];
var catalog = "WebFixture_" + id;
var connection = new SqlConnectionStringBuilder
{
    DataSource = @"(localdb)\" + instance, InitialCatalog = catalog,
    IntegratedSecurity = true, Pooling = false, TrustServerCertificate = true, ConnectTimeout=30
};
async Task LocalDb(params string[] parts)
{
    var start = new ProcessStartInfo("sqllocaldb") { UseShellExecute = false };
    foreach (var part in parts) start.ArgumentList.Add(part);
    using var process = Process.Start(start)!;
    await process.WaitForExitAsync();
    if (process.ExitCode != 0) throw new InvalidOperationException("Disposable LocalDB operation failed");
}
await LocalDb("create", instance, "17.0", "-s");
try
{
    await using var app = UniPass.Api.Program.CreateApplication([], b =>
    {
        b.Configuration["ConnectionStrings:UniPass"] = connection.ConnectionString;
        b.Configuration["Demo:Enabled"]="true";
        b.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        b.Logging.ClearProviders();
        if (mobile)
        {
            if (b.Configuration["UniPassMobile:Certificate"] != null || b.Configuration.GetSection("Kestrel:Endpoints").Exists())
                throw new InvalidOperationException("Unexpected endpoints.");
            b.WebHost.ConfigureKestrel(k => k.Listen(System.Net.IPAddress.Loopback,5443,o => o.UseHttps(tls!)));
        }
    }, "Development");
    app.Urls.Clear();
    if (!mobile) app.Urls.Add("http://127.0.0.1:0");
    await using var scope=app.Services.CreateAsyncScope();
    var services=scope.ServiceProvider;
    var db=services.GetRequiredService<UniPassDbContext>();
    var actual = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
    if (actual.DataSource!=connection.DataSource || actual.InitialCatalog!=catalog || !actual.IntegratedSecurity ||
        await db.Database.CanConnectAsync()) throw new InvalidOperationException("Expected a new isolated test catalog.");
    try
    {
        await db.Database.MigrateAsync();
        await services.GetRequiredService<DemoSeeder>().SeedAsync(default);
        var password=mobile
            ? "W7@d"+Convert.ToHexString(RandomNumberGenerator.GetBytes(10)).ToLowerInvariant()
            : "Z9!a"+Convert.ToHexString(RandomNumberGenerator.GetBytes(22));
        var accounts=services.GetRequiredService<Accounts>();
        async Task<AccountResponse> Add(string login,string role,string? record=null) =>
            await accounts.CreateAsync(new ProvisionRequest{Email=login+"@example.invalid",Password=password,Role=role,InstitutionalId=record},default);
        var admin=await Add("admin","Administrator");
        var student=await Add("student","Student","DEMO-S01");
        await Add("teacher","Teacher","DEMO-T01");
        await Add("security","Security Staff");
        await Add("librarian","Librarian");
        var subject=await Add("staff","Librarian");
        await Add("reset","Security Staff");
        await Add("change","Librarian");
        var code=await services.GetRequiredService<Sessions>().IssueRecoveryAsync("reset@example.invalid",default);
        var principal=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,admin.Id.ToString())],"Fixture"));
        if (accountsOnly) await accounts.UpdateAsync(principal,subject.Id,null,default);
        var devices=services.GetRequiredService<Devices>();
        var reader=await devices.RegisterAsync(principal,new RegisterDeviceRequest{Name="Test Reader",Type="Reader"},default);
        var camera=await devices.RegisterAsync(principal,new RegisterDeviceRequest{Name="Test Camera",Type="Camera"},default);
        // Synthetic read fixtures, no scan, capture or biometric material.
        var card=new RfidCard{Identifier="DEMO-WEB1"u8.ToArray(),Status="Active"};
        db.RfidCards.Add(card);
        await db.SaveChangesAsync();
        var now=DateTime.UtcNow;
        var person=student.StudentId!.Value;
        var link=new CardAssignment{CardId=card.Id,StudentId=person,AssignedUtc=now};
        db.CardAssignments.Add(link);
        await db.SaveChangesAsync();
        var session=await db.ClassSessions.OrderBy(x=>x.Id).FirstAsync();
        var attempt=new AttendanceAttempt{Id=Guid.NewGuid(),StudentId=person,SessionId=session.Id,ReaderId=reader.Id,CameraId=camera.Id,
            AssignmentId=link.Id,ReferenceRevision=Guid.NewGuid(),StartedUtc=now,ExpiresUtc=now.AddSeconds(90),State=AttemptState.Verified,Source="DEMO MODE"};
        db.AttendanceAttempts.Add(attempt);
        var mark=new AttendanceRecord{Id=Guid.NewGuid(),StudentId=person,SessionId=session.Id,AttemptId=attempt.Id,RecordedUtc=now,Status=AttendanceStatus.Present};
        db.AttendanceRecords.Add(mark);
        db.AttendanceNotices.Add(new AttendanceNotice{RecordId=mark.Id,CreatedUtc=now});
        await db.SaveChangesAsync();
        var activation=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var invitation=new Invitation{Email="activate@example.invalid",Role=CampusRoles.Student,InstitutionalId="DEMO-S02",
            Digest=SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(activation)),ExpiresUtc=DateTime.UtcNow.AddHours(1)};
        services.GetRequiredService<IInvitationDelivery>().Queue(invitation,activation);
        db.Invitations.Add(invitation);
        await db.SaveChangesAsync();
        var handoff=await services.GetRequiredService<DevelopmentMailbox>().CollectAsync(invitation.Email);
        var meCount=0;
        if (mobile) app.Use(async (context,next) =>
        {
            if(restore && context.Request.Path=="/api/auth/me" && context.User.Identity?.IsAuthenticated==true &&
               Interlocked.Increment(ref meCount)>=1) await Task.Delay(6500,context.RequestAborted);
            await next();
            if(context.Request.Method=="POST" && context.Request.Path.StartsWithSegments("/api/portal"))
                Console.WriteLine($"Portal operation {context.Request.Path.Value?.Split('/').Last()} HTTP {context.Response.StatusCode}");
            if (context.Request.Path=="/api/auth/login") Console.WriteLine($"Fixture sign-in HTTP {context.Response.StatusCode}");
        });
        await app.StartAsync();
        var api=app.Urls.Single();
        if(mobile ? api!="https://127.0.0.1:5443" : !api.StartsWith("http://127.0.0.1:"))throw new InvalidOperationException();
        var start=new ProcessStartInfo("node"){UseShellExecute=false};
        if (mobile)
        {
            foreach(var a in new[]{"../UniPass.Android/verification/mobile.cjs",
                Path.GetFullPath(Environment.GetEnvironmentVariable("UNIPASS_MOBILE_RESULT") ?? throw new InvalidOperationException())}) start.ArgumentList.Add(a);
            foreach (var a in decisions ? new[]{"fixtureDecisions","student"} : restore ? new[]{"fixtureResume","student"} : reportsOnly ? new[]{"fixtureReports","admin"} : accountsOnly ? new[]{"fixtureAccounts","student"} : new[]{"fixture","student","teacher","security","librarian","admin"}) start.ArgumentList.Add(a);
        }
        else
        {
            start.ArgumentList.Add("tests/launch.cjs");
            foreach(var a in args)start.ArgumentList.Add(a);
        }
        start.Environment["UNIPASS_API_ORIGIN"]=api;
        start.Environment["FIXTURE_ACTIVATION"]=handoff;
        start.Environment["FIXTURE_PASS"]=password;
        start.Environment["FIXTURE_SUBJECT"]=subject.Id.ToString();
        start.Environment["FIXTURE_CODE"]=code;
        start.Environment["FIXTURE_DEVICE"]=reader.Id.ToString();
        using var test=Process.Start(start)!;
        await test.WaitForExitAsync();
        Environment.ExitCode=test.ExitCode;
        if(decisions){
            db.ChangeTracker.Clear();
            var approvals=await db.LeaveApplications.CountAsync(x=>x.Status=="Approved" && x.ReviewerId==admin.Id);
            var corrected=await db.AttendanceRecords.CountAsync(x=>x.Id==mark.Id && x.Status==AttendanceStatus.Late);
            var loans=await db.Loans.CountAsync(x=>x.ReturnedUtc!=null);
            Console.WriteLine($"SQL readback approved leave {approvals}, corrected marks {corrected}, returned loans {loans}");
            if(approvals!=2||corrected!=1||loans!=1)Environment.ExitCode=1;
        }
        await app.StopAsync();
    }
    finally
    {
        if (new SqlConnectionStringBuilder(db.Database.GetConnectionString()).InitialCatalog==catalog)
            await db.Database.EnsureDeletedAsync();
    }
}
finally
{
    await LocalDb("stop",instance);
    await LocalDb("delete",instance);
}
