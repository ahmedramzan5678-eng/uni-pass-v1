// Local operator console. No HTTP provisioning routes, credentials in config, or changes to the API.
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using Api = UniPass.Api.Program;

internal static class RoleLab
{
    const string Catalog = "UniPassFrontendTest";
    const string Instance = @".\SQLEXPRESS";
    const string Email = "admin@unipass.test";
    static readonly string[] History = ["20261211134249_InitialAcademicFoundation", "20261212172508_FoundationAudit",
        "20261212173001_IdentityAndDevices", "20261213072122_Stage4Attendance","20261214170052_CampusOperations","20261214171605_VisitReview","20261214184554_CampusLinks","20261225191056_InvitationDispatch"];
    static readonly (string Name, string Role, string? Link)[] People = [
        ("admin", CampusRoles.Administrator, null), ("student", CampusRoles.Student, "DEMO-S01"),
        ("teacher", CampusRoles.Teacher, "DEMO-T01"), ("security", CampusRoles.SecurityStaff, null),
        ("librarian", CampusRoles.Librarian, null)];
    static readonly string Connection = new SqlConnectionStringBuilder {
        DataSource = Instance, InitialCatalog = Catalog, IntegratedSecurity = true,
        Encrypt = true, TrustServerCertificate = true, ApplicationName = "UniPass.RoleLab"
    }.ConnectionString;
    static string Step = "configuration";
    static string? Evidence;
    static void Check(bool ok) { if (!ok) throw new InvalidOperationException(); }
    static void Report(string safe)
    {
        Console.WriteLine(safe);
        if (Evidence != null) File.AppendAllText(Evidence, DateTimeOffset.Now.ToString("s")+" "+safe+Environment.NewLine);
    }
    static void Settings()
    {
        Check(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development" &&
              Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") == "Development" &&
              Environment.GetEnvironmentVariable("UNIPASS_ROLE_LAB") == "enabled" &&
              Environment.GetEnvironmentVariable("ConnectionStrings__UniPass") is string configured &&
              Safe(configured));
    }
    static bool Safe(string input)
    {
        var b = new SqlConnectionStringBuilder(input);
        return b.DataSource == Instance && b.InitialCatalog == Catalog && b.IntegratedSecurity &&
            string.IsNullOrEmpty(b.AttachDBFilename) && string.IsNullOrEmpty(b.FailoverPartner)
            && string.IsNullOrEmpty(b.UserID) && string.IsNullOrEmpty(b.Password);
    }
    static async Task Target(SqlConnection sql, string expected = Catalog)
    {
        Settings();
        Check(sql.DataSource == Instance && sql.Database == expected);
        if (sql.State != System.Data.ConnectionState.Open) await sql.OpenAsync();
        using var cmd = sql.CreateCommand();
        cmd.CommandText = "SELECT DB_NAME(), CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'))";
        using var r = await cmd.ExecuteReaderAsync();
        Check(await r.ReadAsync() && r.GetString(0) == expected &&
            string.Equals(r.GetString(1), Environment.MachineName+@"\SQLEXPRESS",StringComparison.OrdinalIgnoreCase));
    }
    static async Task Guard(UniPassDbContext db)
    {
        var sql = (SqlConnection)db.Database.GetDbConnection();
        Check(Safe(sql.ConnectionString));
        await Target(sql);
    }
    static async Task CreateIfMissing()
    {
        Step = "master inventory";
        await using var master = new SqlConnection(new SqlConnectionStringBuilder(Connection){InitialCatalog="master"}.ConnectionString);
        await Target(master,"master");
        using var find = master.CreateCommand();
        find.CommandText = "SELECT name FROM sys.databases WHERE name=N'UniPassFrontendTest'";
        if (await find.ExecuteScalarAsync() is string name) {Check(name==Catalog);return;}
        find.CommandText = "SELECT HAS_PERMS_BY_NAME(NULL,NULL,'VIEW ANY DATABASE')";
        Check(Convert.ToInt32(await find.ExecuteScalarAsync())==1);
        Report("Missing UniPassFrontendTest. Existing accounts 0. Creating only this database.");
        Step = "create test database";
        await Target(master,"master");
        find.CommandText = "CREATE DATABASE [UniPassFrontendTest]";
        await find.ExecuteNonQueryAsync();
    }
    static async Task Prepare(UniPassDbContext db)
    {
        Step = "inventory before migrations";
        await Guard(db);
        using var tables = db.Database.GetDbConnection().CreateCommand();
        tables.CommandText="SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0";
        int count = Convert.ToInt32(await tables.ExecuteScalarAsync());
        Check(db.Database.GetMigrations().SequenceEqual(History));
        if(count==0)
        {
            Report("UniPassFrontendTest has 0 tables and 0 accounts. Applying the seven reviewed migrations.");
            foreach (var id in History) Report(id);
            Step="seven existing migrations";
            await Guard(db);
            await db.Database.MigrateAsync();
        }
        else
        {
            Report($"Existing test database has {count} tables. No migration or reset attempted.");
        }
    }
    static async Task Inspect(UniPassDbContext db, Accounts accounts)
    {
        Step="test inventory";
        await Guard(db);
        Check((await db.Database.GetAppliedMigrationsAsync()).SequenceEqual(History)
              && !(await db.Database.GetPendingMigrationsAsync()).Any());
        var rows = await db.Users.AsNoTracking().ToListAsync();
        Report($"UniPassFrontendTest: accounts={rows.Count}, roles={await db.Roles.CountAsync()}, links={await db.UserRoles.CountAsync()}, students={await db.Students.CountAsync()}, teachers={await db.Teachers.CountAsync()}, offerings={await db.CourseOfferings.CountAsync()}, enrollments={await db.StudentEnrollments.CountAsync()}, assignments={await db.TeachingAssignments.CountAsync()}, sessions={await db.ClassSessions.CountAsync()}.");
        Check(await db.Roles.CountAsync()==5 && await db.UserRoles.CountAsync()==rows.Count);
        foreach(var user in rows)
        {
            var p=People.Single(x=>x.Name+"@unipass.test"==user.Email);
            var a=await accounts.FindAsync(user.Id,default);
            Check(a.Active && a.Role==p.Role && a.Email==user.Email && await accounts.EligibleRoleAsync(user,default)==p.Role);
            Check(await db.UserRoles.CountAsync(x=>x.UserId==a.Id)==1);
            if(a.StudentId!=null) Check(await db.Students.AnyAsync(x=>x.Id==a.StudentId && x.InstitutionalId==p.Link && x.Active));
            if(a.TeacherId!=null) Check(await db.Teachers.AnyAsync(x=>x.Id==a.TeacherId && x.InstitutionalId==p.Link && x.Active));
            Report($"Verified active {p.Role}: {p.Name}@unipass.test, one role, {p.Link ?? "standalone"}.");
        }
    }
    static async Task Academics(UniPassDbContext db)
    {
        await Guard(db);
        var ids=Enumerable.Range(1,5).Select(x=>$"DEMO-S{x:00}").ToArray();
        Check(await db.Students.CountAsync(x=>x.Active && ids.Contains(x.InstitutionalId))==5);
        var teacher=await db.Teachers.SingleAsync(x=>x.InstitutionalId=="DEMO-T01" && x.Active);
        foreach(var course in new[]{"DEMO101","DEMO102"})
        {
            var c=await db.CourseOfferings.SingleAsync(x=>x.TermCode=="DEMO-V1" && x.CourseCode==course);
            Check(await db.StudentEnrollments.CountAsync(x=>x.CourseOfferingId==c.Id &&
                db.Students.Any(s=>s.Id==x.StudentId && ids.Contains(s.InstitutionalId)))==5);
            Check(await db.TeachingAssignments.AnyAsync(x=>x.CourseOfferingId==c.Id && x.TeacherId==teacher.Id));
            Check(await db.ClassSessions.AnyAsync(x=>x.CourseOfferingId==c.Id && x.TeacherId==teacher.Id));
        }
        Report("Verified DEMO-S01 through DEMO-S05 and DEMO-T01 active, DEMO101 and DEMO102 each with five enrollments, assigned teacher and session.");
    }
    static string Hidden(string prompt)
    {
        Console.Write(prompt);
        var value=new StringBuilder();
        while(true)
        {
            var key=Console.ReadKey(intercept:true);
            if(key.Key==ConsoleKey.Escape) throw new OperationCanceledException();
            if(key.Key==ConsoleKey.Enter){Console.WriteLine();return value.ToString();}
            if(key.Key==ConsoleKey.Backspace && value.Length>0)value.Length--;
            else if(!char.IsControl(key.KeyChar))value.Append(key.KeyChar);
        }
    }
    static async Task<Dictionary<string,string>> Provision(WebApplication app, bool setup)
    {
        var fields=new Dictionary<string,string>();
        await using var scope=app.Services.CreateAsyncScope();
        var services=scope.ServiceProvider;
        var db=services.GetRequiredService<UniPassDbContext>();
        var accounts=services.GetRequiredService<Accounts>();
        var users=services.GetRequiredService<UserManager<Account>>();
        await Guard(db);
        Check(!Console.IsInputRedirected && !Console.IsOutputRedirected);
        Console.WriteLine("Use unique test-only passwords. No characters will be echoed.");
        Console.WriteLine("12 to 128 characters, 5 different characters, uppercase, lowercase, digit and symbol.");
        bool first=!await db.Users.AnyAsync();
        if(first)
        {
            Check(setup && !await db.Students.AnyAsync() && !await db.Teachers.AnyAsync() && !await db.CourseOfferings.AnyAsync());
            Step="administrator bootstrap";
            Report("UniPassFrontendTest: --bootstrap-admin for admin@unipass.test. Email is prefilled.");
            await Guard(db);
            // Supply only the fixed public email. The unchanged command reads the password from the real keyboard.
            var terminal=Console.In;
            try
            {
                Console.SetIn(new StringReader(Email+Environment.NewLine));
                await Api.Main(["--bootstrap-admin","--ConnectionStrings:UniPass="+Connection]);
                Check(Environment.ExitCode==0);
            }
            finally {Console.SetIn(terminal);}
            await Guard(db);
            Check(await db.Users.CountAsync()==1 && await db.Users.AnyAsync(x=>x.Email==Email));
        }
        foreach(var (key,role,link) in People)
        {
            Step=role+" verification";
            await Guard(db);
            string email=key+"@unipass.test";
            var existing=await users.FindByEmailAsync(email);
            if(existing!=null)
            {
                Check(await accounts.EligibleRoleAsync(existing,default)==role);
                Report($"Reusing {email}. No account change.");
            }
            else {Check(setup && key!="admin");Report($"UniPassFrontendTest: create {email} as {role} through Accounts.CreateAsync.");}
            while(true)
            {
                var password=Hidden((first && key=="admin"?"Confirm new administrator":existing==null?"New "+role:role)+" password: ");
                if(existing!=null)await AuthCheck(app.Urls.Single(),email,role,password);
                else
                {
                    if(password.Length>128 || !(await users.PasswordValidators.Single().ValidateAsync(users,new Account{Email=email,UserName=email},password)).Succeeded)
                    {Console.WriteLine("Password requirements were not met. Try again.");continue;}
                    if(Hidden("Confirm "+role+" password: ")!=password){Console.WriteLine("Confirmation did not match.");continue;}
                    await Guard(db);
                    Check(!await db.Users.AnyAsync(x=>x.Email==email));
                    await accounts.CreateAsync(new ProvisionRequest{Email=email,Password=password,Role=role,InstitutionalId=link},default);
                }
                fields[key]=password;
                break;
            }
            var found=await users.FindByEmailAsync(email);
            Check(found!=null && (await accounts.FindAsync(found.Id,default)).Role==role && await accounts.EligibleRoleAsync(found,default)==role);
            if(key=="admin")
            {
                Step="real administrator sign-in";

                if(setup)
                {
                    Step="academic demo seed";
                    if(!await db.AuditEvents.AnyAsync(a=>a.Action==AuditAction.DemoSeeded && a.TargetId=="DEMO-V1"))
                    {
                        Check(!await db.Students.AnyAsync() && !await db.Teachers.AnyAsync() && !await db.CourseOfferings.AnyAsync());
                        Report("UniPassFrontendTest: seeding DEMO-V1 with the existing DemoSeeder.");
                        await Guard(db);
                        await services.GetRequiredService<DemoSeeder>().SeedAsync(default);
                    }
                }
                await Academics(db);
            }
        }
        await Inspect(db,accounts);
        Check(await db.Users.CountAsync()==5);
        fields["subject"]=(await db.Users.AsNoTracking().SingleAsync(x=>x.Email=="librarian@unipass.test")).Id.ToString();
        var day=await db.ClassSessions.MinAsync(x=>x.ScheduledStartUtc);
        fields["classDay"]=DateTime.SpecifyKind(day,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd");
        return fields;
    }
    static async Task AuthCheck(string origin,string email,string role,string password)
    {
        using var http = new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false}){BaseAddress=new Uri(origin)};
        async Task Post(string route, object? value)
        {
            var token=await http.GetFromJsonAsync<CsrfResponse>("/api/auth/csrf");
            using var msg=new HttpRequestMessage(HttpMethod.Post,"/api/auth/"+route);
            msg.Headers.Add("X-CSRF-TOKEN",token!.RequestToken);
            if(value!=null)msg.Content=JsonContent.Create(value);
            using var result=await http.SendAsync(msg);
            Check(result.StatusCode==HttpStatusCode.OK);
        }
        await Post("login",new LoginRequest{Email=email,Password=password});
        var a=await http.GetFromJsonAsync<AccountResponse>("/api/auth/me");
        Check(a is {Active:true} && a.Email==email && a.Role==role);
        await Post("logout",null);
        using var end=await http.GetAsync("/api/auth/me");
        Check(end.StatusCode==HttpStatusCode.Unauthorized);
        Report(role+": actual login, identity, CSRF and logout verified.");
    }
    static async Task<int> Main(string[] args)
    {
        try
        {
            Settings();
            Check(args.Length==1 && args[0] is "prepare" or "inspect" or "setup" or "verify" or "serve" or "public");
            var mode=args[0];
            if(mode is "setup" or "verify")Check(!Console.IsInputRedirected && !Console.IsOutputRedirected);
            Check(File.Exists("tests/role-lab/RoleLab.csproj"));
            Directory.CreateDirectory(".isolated/roles");
            Evidence=Path.GetFullPath(".isolated/roles/"+mode+".log");
            Report("Development only | "+Instance+" | "+Catalog+" | "+mode);
            await using var app=Api.CreateApplication(["--ConnectionStrings:UniPass="+Connection], b=>{
                b.Logging.ClearProviders();
                b.Services.AddDataProtection().SetApplicationName("UniPassFrontendTest");
            });
            Check(app.Environment.IsDevelopment() && app.Configuration.GetConnectionString("UniPass")==Connection);
            if(mode=="prepare")await CreateIfMissing();
            await using(var scope=app.Services.CreateAsyncScope())
            {
                var db=scope.ServiceProvider.GetRequiredService<UniPassDbContext>();
                if(mode=="prepare")await Prepare(db);
                await Inspect(db,scope.ServiceProvider.GetRequiredService<Accounts>());
                if(await db.Users.CountAsync()==5)await Academics(db);
                if(mode=="serve")Check(await db.Users.CountAsync()==5);
            }
            if(mode is "prepare" or "inspect")return 0;
            Step="loopback API";
            app.Urls.Clear();
            app.Urls.Add(mode=="serve"?"http://127.0.0.1:5196":"http://127.0.0.1:0");
            await app.StartAsync();
            try
            {
                var origin=app.Urls.Single();
                Check(origin.StartsWith("http://127.0.0.1:",StringComparison.Ordinal));
                if(mode=="serve"){Report("Test API is listening at "+origin);await app.WaitForShutdownAsync();return 0;}
                Dictionary<string,string> credentials=mode=="public"?new():await Provision(app,mode=="setup");
                Step="browser verification";
                var start=new ProcessStartInfo("node"){UseShellExecute=false,RedirectStandardInput=true,StandardInputEncoding=new UTF8Encoding(false)};
                start.ArgumentList.Add("tests/roles.cjs");
                start.Environment["UNIPASS_API_ORIGIN"]=origin;
                start.Environment["DEBUG"]="";
                start.Environment["PWDEBUG"]="";
                using var child=Process.Start(start)!;
                await child.StandardInput.WriteLineAsync(JsonSerializer.Serialize(credentials));
                child.StandardInput.Close();
                credentials.Clear();
                await child.WaitForExitAsync();
                Check(child.ExitCode==0);
                Report("Browser verification passed. This database is retained.");
                return 0;
            }
            finally {await app.StopAsync();}
        }
        catch(Exception ex)
        {
            Report($"Stopped at {Step} ({ex.GetType().Name}). No reset or deletion performed.");
            return 1;
        }
    }
}
