using System.Text;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;

namespace UniPass.Api.Application;

internal static class OperatorCommands
{
    public static readonly string[] Names = ["--seed-demo", "--bootstrap-admin", "--issue-recovery","--collect-invitation", "--email-recovery", "--record-bounce"];

    public static async Task RunAsync(WebApplication app, string command)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        if (command == "--seed-demo")
        {
            await services.GetRequiredService<DemoSeeder>().SeedAsync(default);
            return;
        }
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            throw new InvalidOperationException("An interactive operator console is required.");
        if (command == "--record-bounce")
        {
            Console.Write("Verified provider bounce, X-UniPass-Delivery ID: ");
            var id = Guid.Parse(Console.ReadLine() ?? "");
            var db = services.GetRequiredService<UniPassDbContext>();
            var row = await db.Invitations.SingleAsync(x => x.DeliveryId == id && x.Status == "Pending"
                && (x.DeliveryState == "Accepted" || x.DeliveryState == "Unconfirmed"));
            MailOutbox.Finish(row, "Bounced");
            services.GetRequiredService<AuditLog>().Record(AuditAction.InvitationBounced, "Invitation", row.Id);
            await db.SaveChangesAsync();
            Console.WriteLine("Bounce recorded. Review the recipient before resending or revoking.");
            return;
        }
        Console.Write("Verified account email: ");
        var email = Console.ReadLine() ?? "";
        if (command == "--collect-invitation")
        {
            var code=await services.GetRequiredService<DevelopmentMailbox>().CollectAsync(email);
            Console.WriteLine("Development only. Hand to the verified recipient privately. Use /activate.");
            Console.WriteLine(code);
            return;
        }
        if (command == "--email-recovery")
        {
            if (!services.GetRequiredService<MailOptions>().Permits(email))
                throw new InvalidOperationException("Delivery is unavailable for this recipient.");
            var token = await services.GetRequiredService<Sessions>().IssueRecoveryAsync(email, default);
            var result = await services.GetRequiredService<ICampusMail>().SendAsync(Guid.NewGuid(), email, token, true, default);
            if (result != SendOutcome.Accepted)
                throw new InvalidOperationException("Recovery delivery unconfirmed.");
            Console.WriteLine("Relay accepted the recovery message. Check recipient delivery.");
            return;
        }
        if (command == "--issue-recovery")
        {
            var token = await services.GetRequiredService<Sessions>().IssueRecoveryAsync(email, default);
            Console.WriteLine("Hand this single-use code to the verified recipient privately. Expires in 15 minutes.");
            Console.WriteLine(token);
            return;
        }
        Console.Write("Initial administrator password: ");
        var input = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace && input.Length > 0) input.Length--;
            else if (!char.IsControl(key.KeyChar)) input.Append(key.KeyChar);
        }
        await services.GetRequiredService<Accounts>().CreateAsync(new ProvisionRequest
        {
            Email = email, Password = input.ToString(), Role = CampusRoles.Administrator
        }, default, bootstrap: true);
        Console.WriteLine("Administrator created.");
    }
}
