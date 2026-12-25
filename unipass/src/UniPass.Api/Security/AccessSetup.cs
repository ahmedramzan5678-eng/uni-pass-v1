using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UniPass.Api.Application;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Security;

public static class AccessSetup
{
    public static void AddAccess(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        builder.Logging.AddFilter("Microsoft.AspNetCore.Identity", LogLevel.None);
        builder.Logging.AddFilter("Microsoft.AspNetCore.Authentication", LogLevel.None);
        builder.Logging.AddFilter("Microsoft.AspNetCore.Antiforgery", LogLevel.None);
        services.AddIdentity<Account, IdentityRole<Guid>>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.Password.RequiredLength = 12;
            o.Password.RequiredUniqueChars = 5;
            o.Password.RequireDigit = o.Password.RequireLowercase = o.Password.RequireUppercase = true;
            o.Password.RequireNonAlphanumeric = true;
            o.Lockout.AllowedForNewUsers = true;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<UniPassDbContext>().AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(15));

        var secure = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = "UniPass.Session";
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = secure;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            o.SlidingExpiration = false;
            o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
            o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
            o.Events.OnValidatePrincipal = async ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api/health"))
                {
                    ctx.RejectPrincipal();
                    return;
                }
                var provider = ctx.HttpContext.RequestServices;
                var signIn = provider.GetRequiredService<SignInManager<Account>>();
                var account = await signIn.ValidateSecurityStampAsync(ctx.Principal);
                var role = await provider.GetRequiredService<Accounts>()
                    .EligibleRoleAsync(account, ctx.HttpContext.RequestAborted);
                if (role == null || !ctx.Principal!.FindAll(ClaimTypes.Role).Select(c => c.Value).SequenceEqual([role]))
                    ctx.RejectPrincipal();
            };
        });
        services.AddAntiforgery(o =>
        {
            o.HeaderName = "X-CSRF-TOKEN";
            o.Cookie.Name = "UniPass.Csrf";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.Cookie.SecurePolicy = secure;
        });
        services.Configure<MvcOptions>(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        services.AddAuthorization(o =>
        {
            o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            foreach (var role in new[] { CampusRoles.Student, CampusRoles.Teacher, CampusRoles.Administrator,
                                         CampusRoles.SecurityStaff, CampusRoles.Librarian })
                o.AddPolicy(role, p => p.RequireAuthenticatedUser().RequireRole(role));
        });
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("Sensitive", context =>
                RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
                    }));
        });
        services.AddScoped<IAuthorizationHandler, AcademicHandler>();
        services.AddScoped<Accounts>();
        services.AddScoped<Sessions>();
        services.AddScoped<AcademicService>();
        services.AddScoped<Devices>();
    }

    private static async Task RecordDenialAsync(HttpContext ctx, string scope)
    {
        if (ctx.User.Identity?.IsAuthenticated != true) return;
        var services = ctx.RequestServices;
        var db = services.GetRequiredService<UniPassDbContext>();
        db.ChangeTracker.Clear();
        services.GetRequiredService<AuditLog>().Record(AuditAction.AccessDenied, "Api", scope);
        await db.SaveChangesAsync(ctx.RequestAborted);
    }

    public static void UseTransportSecurity(this WebApplication app)
    {
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers["X-Content-Type-Options"]="nosniff";
              ctx.Response.Headers["Referrer-Policy"]="no-referrer";
              ctx.Response.Headers["X-Frame-Options"]="DENY";
              if(ctx.Request.Path.StartsWithSegments("/api")){
                  ctx.Response.Headers.ContentSecurityPolicy="default-src 'none'; frame-ancestors 'none'; base-uri 'none'";
                  ctx.Response.Headers["Permissions-Policy"]="camera=(), microphone=(), geolocation=()";
              }
              var request = ctx.Request;
            if (!request.Path.StartsWithSegments("/api/health") && !request.IsHttps &&
                !(app.Environment.IsDevelopment() && ctx.Connection.RemoteIpAddress is { } ip &&
                  System.Net.IPAddress.IsLoopback(ip)))
                throw new ApiException(400);
            await next();
        });
    }

    public static void UseAccess(this WebApplication app)
    {
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.Use(async (ctx, next) =>
        {
            try { await next(); }
            catch (ApiException error) when (error.Status == 403)
            {
                await RecordDenialAsync(ctx, "Resource");
                throw;
            }
            if (ctx.Response.StatusCode == 403) await RecordDenialAsync(ctx, "Policy");
        });
        app.UseAuthorization();
        app.Use(async (ctx, next) =>
        {
            if (ctx.GetEndpoint() != null &&
                ((ctx.Request.Query.Count > 0 &&
                 (!HttpMethods.IsGet(ctx.Request.Method) || ctx.Request.Query.Any(p => p.Value.Count != 1 ||
                      !(ctx.Request.Path.StartsWithSegments("/api/portal/list") ?
                        new[]{"q","status","term","course","from","to","page","sort","ref","category","snapshot"} :
                        string.Equals(ctx.Request.Path.Value,"/api/offerings",StringComparison.OrdinalIgnoreCase) ?
                        new[] {"term","limit"} : Array.Empty<string>()).Contains(p.Key,StringComparer.OrdinalIgnoreCase)))) ||
                 (HttpMethods.IsGet(ctx.Request.Method) && (ctx.Request.ContentLength > 0 ||
                      ctx.Request.Headers.ContainsKey("Transfer-Encoding")))))
                throw new ApiException(400);
            await next();
        });
    }
}
