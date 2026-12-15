using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

// No plaintext outbox or HTTP retrieval. Replace this adapter for a production mail provider.
public interface IInvitationDelivery
{
    void Queue(Invitation invite, string token);
}
public sealed class DevelopmentMailbox(IDataProtectionProvider provider, IHostEnvironment env,
    UniPassDbContext db, TimeProvider clock) : IInvitationDelivery
{
    private readonly IDataProtector protector = provider.CreateProtector("UniPass.Invitation.Development.v1");
    private void Check()
    {
        var name = db.Database.GetDbConnection().Database;
        if (!env.IsDevelopment() || !(name == "UniPassFrontendTest" ||
            (name.StartsWith("UniPassTest_", StringComparison.Ordinal) && Guid.TryParseExact(name[12..], "N", out _)) ||
            (name.StartsWith("WebFixture_", StringComparison.Ordinal) && Guid.TryParseExact(name[11..], "N", out _))))
            throw new ApiException(503);
    }
    public void Queue(Invitation invite, string token)
    {
        Check();
        invite.SealedDelivery = protector.CreateProtector(invite.Id.ToString()).Protect(System.Text.Encoding.UTF8.GetBytes(token));
    }
    public async Task<string> CollectAsync(string email)
    {
        Check();
        var now = clock.GetUtcNow().UtcDateTime;
        var invite = await db.Invitations.SingleAsync(i => i.Email == email && i.Status == "Pending" && i.ExpiresUtc > now && i.SealedDelivery != null);
        var bytes = protector.CreateProtector(invite.Id.ToString()).Unprotect(invite.SealedDelivery!);
        invite.SealedDelivery = null;
        await db.SaveChangesAsync();
        return System.Text.Encoding.UTF8.GetString(bytes);
    }
}
