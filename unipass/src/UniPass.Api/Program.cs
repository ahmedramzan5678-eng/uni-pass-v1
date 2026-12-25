 using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Application;
using UniPass.Api.Data;
using UniPass.Api.Middleware;
using UniPass.Api.Security;
using UniPass.Api.Infrastructure;

namespace UniPass.Api;

public partial class Program
{
    public static async Task Main(string[] args)
    {
        var command = args.SingleOrDefault(OperatorCommands.Names.Contains);
        await using var app = CreateApplication(args.Where(x => x != command).ToArray());
        if (command != null)
        {
            try { await OperatorCommands.RunAsync(app, command); }
            catch (Exception error)
            {
                Console.Error.WriteLine("Operator command failed ({0}). Check target, environment and input.", error.GetType().Name);
                Environment.ExitCode = 1;
            }
            return;
        }
        await app.RunAsync();
    }

    public static WebApplication CreateApplication(string[] args, Action<WebApplicationBuilder>? configure = null, string? environment = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            EnvironmentName = environment,
            ApplicationName = typeof(Program).Assembly.GetName().Name
        });
        builder.Services.AddSingleton(TimeProvider.System);

        // Do not emit query strings, SQL diagnostics, or framework exception messages.
        builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.None);
        builder.Logging.AddFilter("Microsoft.AspNetCore.HttpLogging", LogLevel.None);
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
        builder.Logging.AddFilter("Microsoft.AspNetCore.Mvc", LogLevel.Warning);
        builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 64 * 1024);
        builder.AddAccess();
        builder.Services.AddControllersWithViews()
            .AddJsonOptions(o =>
            {
                o.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
                o.JsonSerializerOptions.AllowDuplicateProperties = false;
            })
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ApiErrors.InvalidInput);

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<AuditLog>();
        builder.Services.AddScoped<DevelopmentMailbox>();

        builder.Services.AddScoped<DemoSeeder>();
        builder.Services.AddScoped<OfferingService>();
        builder.Services.AddScoped<DemoPolicy>();
        builder.Services.AddScoped<CardService>();
        builder.Services.AddScoped<Enrollment>();
        builder.Services.AddScoped<StationService>();
        builder.Services.AddScoped<AttendanceService>();
        builder.Services.AddScoped<NoticeService>();
        builder.Services.AddHttpClient<IFaceVerifier, FaceClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false, UseCookies = false, UseProxy = false
            }).RemoveAllLoggers();
        builder.Services.AddDbContext<UniPassDbContext>(options =>
        {
            var connection = builder.Configuration.GetConnectionString("UniPass")
                ?? throw new InvalidOperationException("Configure ConnectionStrings:UniPass.");
            options.UseSqlServer(connection, sql => sql.UseCompatibilityLevel(170));
        });

        configure?.Invoke(builder);
        var mail = builder.Configuration.GetSection("Mail").Get<MailOptions>() ?? new MailOptions();
        mail.Validate();
        builder.Services.AddSingleton(mail);
        builder.Services.AddSingleton<ICampusMail, CampusMail>();
        builder.Services.AddScoped<MailOutbox>();
        if (mail.Enabled)
        {
            builder.Services.AddScoped<IInvitationDelivery>(sp => sp.GetRequiredService<MailOutbox>());
            builder.Services.AddHostedService<MailWorker>();
        }
        else builder.Services.AddScoped<IInvitationDelivery>(sp => sp.GetRequiredService<DevelopmentMailbox>());
        var mobile=MobileEndpoint.Configure(builder);
        var app = builder.Build();
        mobile?.Restrict(app);
        app.UseMiddleware<ApiErrors>();
        app.UseStatusCodePages(ctx => ApiErrors.WriteAsync(ctx.HttpContext, ctx.HttpContext.Response.StatusCode));
        app.UseTransportSecurity();
        // Machine stations use separate credentials. Only serve these three public assets
        // on a trusted development origin with an explicitly enabled, isolated demo.
        app.UseWhen(ctx => ctx.Request.Path.Value?.ToLowerInvariant() is
            "/station.html" or "/station.js" or "/station.css", station =>
        {
            station.Use(async (ctx, next) =>
            {
                ctx.RequestServices.GetRequiredService<DemoPolicy>().RequireDemo();
                await next();
            });
            if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("Demo:Enabled"))
                return;
            station.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = context =>
                {
                    context.Context.Response.Headers.ContentSecurityPolicy =
                        "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'none'; form-action 'none'";
                    context.Context.Response.Headers["Permissions-Policy"] = "camera=(self), microphone=()";
                    context.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                }
            });
        });
        app.UseAccess();
        app.MapControllers();
        return app;
    }
}
