using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api.Application;
using UniPass.Api.Controllers;
using UniPass.Api.Data;
using UniPass.Api.Domain;
using UniPass.Api.Middleware;
using Xunit;

namespace UniPass.Tests;

public sealed class MailTests
{
    private static MailOptions Settings() => new()
    {
        Enabled = true, Host = "smtp.example.invalid", Sender = "unipass@example.invalid",
        Username = "fixture", Password = Browser.Password(), Domains = ["example.invalid"]
    };

    private sealed class Relay : ICampusMail
    {
        public SendOutcome Result = SendOutcome.Accepted;
        public int Count;
        public string? Code;
        public Task<SendOutcome> SendAsync(Guid id, string email, string token, bool recovery, CancellationToken ct)
        {
            Count++;
            Code = token;
            return Task.FromResult(Result);
        }
    }

    [Fact]
    public void OptInRequiresCompleteSettingsAndAnExactRecipientDomain()
    {
        Assert.Throws<InvalidOperationException>(new MailOptions { Enabled = true }.Validate);
        Assert.False(new MailOptions().Permits("student@example.invalid"));
        var options = Settings();
        options.Validate();
        Assert.True(options.Permits("student@EXAMPLE.invalid"));
        Assert.False(options.Permits("student@example.invalid.example"));
        Assert.False(options.Permits("sut@example.invalid\r\nCc: x@example.invalid"));
    }

    [Theory]
    [InlineData(451, "Retry")]
    [InlineData(550, "Rejected")]
    [InlineData(-1, "Uncertain")]
    public void OnlyExplicitTemporaryRejectionsRetry(int status, string expected)
        => Assert.Equal(expected, CampusMail.Classify(status).ToString());

    [Fact]
    public void RetryBudgetAndExpiryClearProtectedBytes()
    {
        var now = DateTime.UtcNow;
        var row = NewInvite();
        row.SealedDelivery = [1];
        row.ExpiresUtc = now.AddHours(1);
        foreach (var minutes in new[] {1,5,15})
        {
            row.DeliveryAttempts++;
            MailOutbox.Apply(row, SendOutcome.Retry, now);
            Assert.Equal(now.AddMinutes(minutes), row.DispatchUtc);
            Assert.NotNull(row.SealedDelivery);
        }
        row.DeliveryAttempts++;
        MailOutbox.Apply(row, SendOutcome.Retry, now);
        Assert.Equal("Failed", row.DeliveryState);
        Assert.Null(row.DispatchUtc);
        Assert.Null(row.SealedDelivery);
        row.DeliveryAttempts = 1;
        row.ExpiresUtc = now.AddSeconds(40);
        MailOutbox.Apply(row, SendOutcome.Retry, now);
        Assert.Null(row.DispatchUtc);
        MailOutbox.Apply(row, SendOutcome.Uncertain, now);
        Assert.Equal("Unconfirmed", row.DeliveryState);
        Assert.Null(row.DispatchUtc);
    }

    private static Invitation NewInvite() => new()
    {
        Email = "invite@example.invalid", Role = CampusRoles.Librarian,
        Digest = RandomNumberGenerator.GetBytes(32), ExpiresUtc = DateTime.UtcNow.AddDays(1)
    };

    [Fact]
    public async Task RelayQueueIsDurableResendSupersedesOldCodeAndRedemptionIsSingleUse()
    {
        var relay = new Relay();
        await using var rig = new PortableDatabase();
        await rig.StartAsync();
        using var admin = await Browser.BootstrapAsync(rig.App);
        using var anon = Browser.Connect(rig.App);
        using var scope = rig.App.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<UniPassDbContext>();
        var time = new DemoTime { Now = DateTimeOffset.UtcNow };
        MailOutbox Queue(UniPassDbContext context) => new(context, services.GetRequiredService<IDataProtectionProvider>(),
            time, Settings(), relay);
        var row = NewInvite();
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var next = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        row.Digest = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(next));
        var queue = Queue(db);
        Queue(db).Queue(row, token);
        var prior = row.DeliveryId;
        queue.Queue(row, next);
        Assert.NotEqual(prior, row.DeliveryId);
        Assert.DoesNotContain(next, System.Text.Encoding.UTF8.GetString(row.SealedDelivery!));
        db.Invitations.Add(row);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        relay.Result = SendOutcome.Retry;
        Assert.True(await queue.DispatchOneAsync(default));
        Assert.False(await queue.DispatchOneAsync(default));
        using var fresh = rig.App.Services.CreateScope();
        var second = fresh.ServiceProvider.GetRequiredService<UniPassDbContext>();
        time.Now = time.Now.AddMinutes(2);
        relay.Result = SendOutcome.Accepted;
        Assert.True(await Queue(second).DispatchOneAsync(default));
        Assert.False(await Queue(second).DispatchOneAsync(default));
        Assert.Equal(2, relay.Count);
        Assert.Equal(next, relay.Code);
        var accepted = await second.Invitations.AsNoTracking().SingleAsync();
        Assert.Null(accepted.SealedDelivery);
        Assert.Equal("Accepted", accepted.DeliveryState);
        var list = await admin.ReadAsync<PortalController.Records>("GET", "/api/portal/list/invitations");
        Assert.Contains("Accepted", Assert.Single(list.Rows).Detail);
        var email = row.Email;
        var password = Browser.Password();
        const string activate = "/api/portal/activate";
        await anon.ExpectAsync(400, "POST", activate, new { email, password, token });
        await anon.ExpectAsync(200, "POST", activate, new { email, password, token = next });
        await anon.ExpectAsync(400, "POST", activate, new { email, password, token = next });
        Assert.Equal(CampusRoles.Librarian, (await anon.LoginAsync(email, password)).Role);
    }

    [Theory]
    [InlineData("Sending", "Unconfirmed")]
    [InlineData("Expired", "Expired")]
    [InlineData("Damaged", "Failed")]
    public async Task UnusableEnvelopesAreNeverSent(string condition, string final)
    {
        await using var rig = new PortableDatabase();
        await rig.StartAsync();
        using var scope = rig.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UniPassDbContext>();
        var relay = new Relay();
        var queue = new MailOutbox(db, new EphemeralDataProtectionProvider(), TimeProvider.System, Settings(), relay);
        var row = NewInvite();
        queue.Queue(row, "fixture");
        if (condition == "Expired") row.ExpiresUtc = DateTime.UtcNow.AddDays(-1);
        if (condition == "Sending") row.DeliveryState = "Sending";
        if (condition == "Damaged") row.SealedDelivery = [0];
        db.Invitations.Add(row);
        await db.SaveChangesAsync();
        Assert.True(await queue.DispatchOneAsync(default));
        Assert.Equal(0, relay.Count);
        Assert.Equal(final, row.DeliveryState);
        Assert.Null(row.SealedDelivery);
        Assert.False(await queue.DispatchOneAsync(default));
    }

    [Fact]
    public async Task DeliveryStartupAndLocalRelay()
    {
        await using var rig = new PortableDatabase();
        var port = Environment.GetEnvironmentVariable("UNIPASS_TEST_SMTP_PORT");
        if (string.IsNullOrEmpty(port))
        {
            await rig.StartAsync();
            using var s = rig.App.Services.CreateScope();
            Assert.IsType<DevelopmentMailbox>(s.ServiceProvider.GetRequiredService<IInvitationDelivery>());
            Assert.DoesNotContain(s.ServiceProvider.GetServices<Microsoft.Extensions.Hosting.IHostedService>(), worker => worker is MailWorker);
            return;
        }
        await rig.StartAsync(b =>
        {
            b.Configuration["Mail:Enabled"] = "true";
            b.Configuration["Mail:Host"] = "localhost";
            b.Configuration["Mail:Port"] = port;
            b.Configuration["Mail:Username"] = "test-user";
            b.Configuration["Mail:Password"] = Environment.GetEnvironmentVariable("UNIPASS_TEST_SMTP_PASSWORD");
            b.Configuration["Mail:Sender"] = "sender@example.invalid";
            b.Configuration["Mail:Domains:0"] = "example.invalid";
        });
        using var admin = await Browser.BootstrapAsync(rig.App);
        const string address = "test@example.invalid";
        await admin.ExpectAsync(400, "POST", "/api/portal/invite", new { email = "a@other.invalid", role = "Librarian" });
        await admin.ExpectAsync(200, "POST", "/api/portal/invite", new { email = address, role = "Librarian" });
        using var scope = rig.App.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ICampusMail>();
        var outcome = await service.SendAsync(Guid.NewGuid(), address, Browser.Password(), true, default);
        Assert.Equal(SendOutcome.Accepted, outcome);
        var db = scope.ServiceProvider.GetRequiredService<UniPassDbContext>();
        for (var i = 0; i < 75; i++)
        {
            await Task.Delay(400);
            var state = await db.Invitations.AsNoTracking().SingleAsync();
            if (state.DeliveryState == "Accepted")
            {
                Assert.Null(state.SealedDelivery);
                Assert.Equal(1, state.DeliveryAttempts);
                return;
            }
            Assert.Contains(state.DeliveryState, new[] { "Queued", "Sending" });
        }
        Assert.Fail("Local relay failed to accept the queued invitation.");
    }

    [Fact]
    public async Task RecoveryRevokesExistingLoginAndOnlyNewestCodeWorksOnce()
    {
        await using var rig = new PortableDatabase();
        await rig.StartAsync();
        using var old = await Browser.BootstrapAsync(rig.App);
        using var client = Browser.Connect(rig.App);
        const string email = "initial@example.invalid";
        const string recover = "/api/auth/recover";
        async Task<string> Issue()
        {
            using var scope = rig.App.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<Sessions>().IssueRecoveryAsync(email, default);
        }
        var first = await Issue();
        await old.ExpectAsync(401, "GET", "/api/auth/me");
        var token = await Issue();
        var password = Browser.Password();
        await client.ExpectAsync(400, "POST", recover, new { email, password, token = first });
        await client.ExpectAsync(200, "POST", recover, new { email, password, token });
        await client.ExpectAsync(400, "POST", recover, new { email, password, token });
        Assert.Equal(CampusRoles.Administrator, (await client.LoginAsync(email, password)).Role);
    }
}
