using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using UniPass.Api;
using UniPass.Api.Middleware;
using Xunit;

namespace UniPass.Tests;

public sealed class ApiContractTests
{
    [Fact]
    public async Task ProductionDeniesCleartextAndThrottlesSensitiveRequests()
    {
        await using var app = Program.CreateApplication([], b => b.WebHost.UseTestServer(), "Production");
        await app.StartAsync();
        using var client = app.GetTestClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/auth/csrf")).StatusCode);
        using var secure = Browser.Connect(app);
        for (var i = 0; i < 60; i++)
            await secure.ExpectAsync(400, "POST", "/api/auth/login", csrf: "");
        await secure.ExpectAsync(429, "POST", "/api/auth/login", csrf: "");
        await secure.ExpectAsync(200, "GET", "/api/health/live");
    }

    [SqlTheory]
    [InlineData("")]
    [InlineData("?term=bad%20term")]
    [InlineData("?term=DEMO&limit=0")]
    [InlineData("?term=DEMO&limit=101")]
    [InlineData("?term=DEMO&limit=private-value")]
    [InlineData("?term=abcdefghijklmnopqrstuvwxyz123456789")]
    public async Task InvalidOfferingFiltersAreRejectedBeforeSql(string query)
    {
        await using var box = await SqlSandbox.CreateAsync();
        await using var db = box.Context();
        await db.Database.MigrateAsync();
        await using var app = box.Application();
        await app.StartAsync();
        using var client = await Browser.BootstrapAsync(app);
        using var response = await client.SendAsync("GET", "/api/offerings" + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("traceId", body);
        Assert.Contains("errors", body);
        Assert.DoesNotContain("private-value", body);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task SanitizesException(int status)
    {
        const string secret = "internal-detail";
        Exception error = status switch
        {
            400 => new ValidationException(secret),
            404 => new KeyNotFoundException(secret),
            409 => new InvalidOperationException(secret),
            503 => new DbUpdateException(secret),
            _ => new Exception(secret)
        };
        var context = new DefaultHttpContext { TraceIdentifier = "trace-test" };
        context.Response.Body = new MemoryStream();
        await new ApiErrors(_ => throw error, NullLogger<ApiErrors>.Instance).InvokeAsync(context);
        Assert.Equal(status, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var result = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("trace-test", result.RootElement.GetProperty("traceId").GetString());
        Assert.DoesNotContain(secret, result.RootElement.ToString());
    }

    [Fact]
    public Task CancellationEscapes()
    {
        var ctx = new DefaultHttpContext { RequestAborted = new CancellationToken(true) };
        return Assert.ThrowsAsync<OperationCanceledException>(() =>
            new ApiErrors(_ => throw new OperationCanceledException(), NullLogger<ApiErrors>.Instance).InvokeAsync(ctx));
    }
}
