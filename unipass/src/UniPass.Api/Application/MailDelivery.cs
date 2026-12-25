using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;

namespace UniPass.Api.Application;

// Opt in explicitly. The sender and all recipient domains are operator-controlled.
internal sealed class MailOptions
{
    public bool Enabled { get; init; }
    public string Host { get; init; } = "";
    public int Port { get; init; } = 587;
    public string Sender { get; init; } = "";
    public string Username { get; init; } = "";
    public string Password { get; init; } = "";
    public string[] Domains { get; init; } = [];

    public void Validate()
    {
        if (!Enabled) return;
        if (Uri.CheckHostName(Host) != UriHostNameType.Dns || Port is < 1 or > 65535 ||
            string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password) ||
            !MailAddress.TryCreate(Sender, out var from) || from.Address != Sender ||
            Domains.Length == 0 || Domains.Any(d => Uri.CheckHostName(d) != UriHostNameType.Dns))
            throw new InvalidOperationException("Mail settings are incomplete or invalid.");
    }

    public bool Permits(string email) => Enabled && MailAddress.TryCreate(email, out var to)
        && to.Address == email && Domains.Contains(to.Host, StringComparer.OrdinalIgnoreCase);
}

internal enum SendOutcome { Accepted, Retry, Rejected, Uncertain }
internal interface ICampusMail
{
    Task<SendOutcome> SendAsync(Guid id, string email, string token, bool recovery, CancellationToken ct);
}

internal sealed class CampusMail(MailOptions options) : ICampusMail
{
    internal static SendOutcome Classify(int status) => status switch
    {
        >= 400 and < 500 => SendOutcome.Retry,
        >= 500 and < 600 => SendOutcome.Rejected,
        _ => SendOutcome.Uncertain
    };

    public async Task<SendOutcome> SendAsync(Guid id, string email, string token, bool recovery, CancellationToken ct)
    {
        if (!options.Permits(email)) return SendOutcome.Rejected;
        using var mail = new MailMessage(options.Sender, email);
        mail.Headers.Add("X-UniPass-Delivery", id.ToString("D"));
        mail.Subject = recovery ? "UniPass password recovery" : "Your UniPass invitation";
        string action = recovery ? "Reset password" : "Activate account";
        mail.Body = $"Open the UniPass portal you normally use and select {action}.\n\n" +
            $"Your single-use code is\n{token}\n\n" +
            (recovery ? "It expires 15 minutes after issue." : "It expires 24 hours after issue.") +
            "\nNever share this code. If you did not expect it, contact university support.";
        using var smtp = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = true, DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false, Credentials = new NetworkCredential(options.Username, options.Password)
        };
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            await smtp.SendMailAsync(mail, deadline.Token);
            return SendOutcome.Accepted;
        }
        catch (SmtpException e) { return Classify((int)e.StatusCode); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return SendOutcome.Uncertain; }
    }
}

internal sealed class MailOutbox(UniPassDbContext db, IDataProtectionProvider provider,
    TimeProvider clock, MailOptions options, ICampusMail transport) : IInvitationDelivery
{
    private readonly IDataProtector protector = provider.CreateProtector("UniPass.Invitation.Smtp.v1");
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    public void Queue(Invitation invite, string token)
    {
        if (!options.Permits(invite.Email)) throw new ApiException(400);
        var id = Guid.NewGuid();
        invite.DeliveryId = id;
        invite.DeliveryState = "Queued";
        invite.DeliveryAttempts = 0;
        invite.DispatchUtc = Now;
        invite.SealedDelivery = protector.CreateProtector(id.ToString()).Protect(System.Text.Encoding.UTF8.GetBytes(token));
    }

    internal static void Finish(Invitation row, string state)
    {
        row.SealedDelivery = null;
        row.DispatchUtc = null;
        row.DeliveryState = state;
    }

    // Each dispatch is scoped to the current invitation version. Losing a rowversion
    // race means a concurrent sender, redemption, revocation or resend already won.
    public async Task<bool> DispatchOneAsync(CancellationToken ct)
    {
        var now = Now;
        var row = await db.Invitations.Where(i => i.Status == "Pending" && i.DispatchUtc <= now)
            .OrderBy(i => i.DispatchUtc).ThenBy(i => i.Id).FirstOrDefaultAsync(ct);
        if (row is null) return false;
        if (row.ExpiresUtc <= now) Finish(row, "Expired");
        else if (row.DeliveryState == "Sending") Finish(row, "Unconfirmed");
        else if (row.DeliveryId is not Guid id || row.SealedDelivery is null ||
            row.DeliveryState is not ("Queued" or "Retry") || !options.Permits(row.Email))
            Finish(row, "Failed");
        else
        {
            row.DeliveryState = "Sending";
            row.DeliveryAttempts++;
            row.DispatchUtc = now.AddMinutes(2);
            await db.SaveChangesAsync(ct);
            try
            {
                var code = protector.CreateProtector(id.ToString()).Unprotect(row.SealedDelivery);
                try
                {
                    var outcome = await transport.SendAsync(id, row.Email, System.Text.Encoding.UTF8.GetString(code), false, ct);
                    Apply(row, outcome, Now);
                }
                finally { CryptographicOperations.ZeroMemory(code); }
            }
            catch (CryptographicException) { Finish(row, "Failed"); }
        }
        await db.SaveChangesAsync(ct);
        return true;
    }

    internal static void Apply(Invitation row, SendOutcome result, DateTime now)
    {
        // Retry explicit temporary SMTP rejections only. A dropped reply can mean acceptance.
        if (result == SendOutcome.Retry && row.DeliveryAttempts < 4)
        {
            var due = now.AddMinutes(row.DeliveryAttempts switch { 1 => 1, 2 => 5, _ => 15 });
            if (due < row.ExpiresUtc)
            {
                row.DeliveryState = "Retry";
                row.DispatchUtc = due;
                return;
            }
        }
        Finish(row, result switch
        {
            SendOutcome.Accepted => "Accepted",
            SendOutcome.Uncertain => "Unconfirmed",
            _ => "Failed"
        });
    }
}

internal sealed class MailWorker(IServiceScopeFactory scopes, ILogger<MailWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (await scope.ServiceProvider.GetRequiredService<MailOutbox>().DispatchOneAsync(stoppingToken))
                    continue;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (DbUpdateConcurrencyException) { /* A newer version owns the delivery. */ }
            catch (Exception error)
            {
                log.LogWarning("Mail dispatcher paused after {Type}.", error.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
}
