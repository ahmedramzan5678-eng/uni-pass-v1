using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

public sealed class DemoPolicy(IConfiguration config, IWebHostEnvironment environment, UniPassDbContext db)
{
    public const string Mode = "DEMO MODE";
    public void RequireDemo()
    {
        if (!environment.IsDevelopment() || !config.GetValue<bool>("Demo:Enabled") ||
            string.Equals(db.Database.GetDbConnection().Database.Trim(), "UniPassDevelopment", StringComparison.OrdinalIgnoreCase))
            throw new ApiException(404);
    }

    public Guid Id(string key)
    {
        RequireDemo();
        return Guid.TryParse(config["Demo:" + key], out var id) && id != Guid.Empty ? id : throw new ApiException(503);
    }

    public Guid Clerk(ClaimsPrincipal principal)
    {
        var clerk = Id("ClerkId");
        if (principal.FindFirstValue(ClaimTypes.NameIdentifier) != clerk.ToString()) throw new ApiException(403);
        return clerk;
    }

    public double Threshold()
    {
        RequireDemo();
        return double.TryParse(config["Demo:MinimumSimilarity"], System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var value) && value is > 0 and <= 1
            ? value : throw new ApiException(503);
    }

    public Task<bool> EligibleAsync(long student, CancellationToken ct) =>
        db.Students.AnyAsync(s => s.Id == student && s.Active && s.InstitutionalId.StartsWith("DEMO-") &&
            db.Users.Any(a => a.StudentId == s.Id && a.Active &&
                db.UserRoles.Any(ur => ur.UserId == a.Id &&
                    db.Roles.Any(role => role.Id == ur.RoleId && role.Name == CampusRoles.Student))), ct);
}
