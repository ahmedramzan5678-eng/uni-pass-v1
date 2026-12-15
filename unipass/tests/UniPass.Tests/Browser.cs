using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Domain;
using Xunit;

namespace UniPass.Tests;

internal sealed class Browser(HttpClient client) : IDisposable
{
    private readonly CookieContainer cookies = new();
    private Uri Origin => client.BaseAddress!;
    public string Cookie => cookies.GetCookieHeader(Origin);
    public string[] SetCookies { get; private set; } = [];
    public static string Password() => Convert.ToHexString(RandomNumberGenerator.GetBytes(18)) + "!zA5";

    public static Browser Connect(WebApplication app)
    {
        var http = app.GetTestClient();
        http.BaseAddress = new Uri("https://localhost");
        return new Browser(http);
    }

    public static async Task<Browser> BootstrapAsync(WebApplication app)
    {
        var password = Password();
        var email = "initial@example.invalid";
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<Accounts>().CreateAsync(new ProvisionRequest
        {
            Email = email, Password = password, Role = CampusRoles.Administrator
        }, default, bootstrap: true);
        var browser = Connect(app);
        await browser.LoginAsync(email, password);
        return browser;
    }

    public async Task<HttpResponseMessage> SendAsync(string method, string url, object? body = null,
        string? csrf = null, string? cookie = null, string? credential = null)
    {
        using var message = new HttpRequestMessage(new HttpMethod(method), url);
        if (body is HttpContent content) message.Content = content;
        else if (body is string raw) message.Content = new StringContent(raw, Encoding.UTF8, "application/json");
        else if (body != null) message.Content = JsonContent.Create(body);
        if (message.Content != null)
        {
            foreach (string key in new[] { "X-Demo-Consent", "X-Correlation-ID" })
                if (message.Content.Headers.TryGetValues(key, out var headerValues))
                {
                    message.Headers.Add(key, headerValues);
                    message.Content.Headers.Remove(key);
                }
        }
        if (method != "GET" && csrf == null && credential == null)
            csrf = (await ReadAsync<CsrfResponse>("GET", "/api/auth/csrf")).RequestToken;
        if (!string.IsNullOrEmpty(csrf)) message.Headers.Add("X-CSRF-TOKEN", csrf);
        if (!string.IsNullOrEmpty(cookie ?? Cookie)) message.Headers.Add("Cookie", cookie ?? Cookie);
        if (credential != null) message.Headers.Add("X-Device-Credential", credential);
        var response = await client.SendAsync(message);
        SetCookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToArray() : [];
        foreach (var header in SetCookies) cookies.SetCookies(Origin, header);
        return response;
    }

    public async Task ExpectAsync(int status, string method, string url, object? body = null,
        string? csrf = null, string? cookie = null, string? credential = null)
    {
        using var response = await SendAsync(method, url, body, csrf, cookie, credential);
        Assert.True((int)response.StatusCode == status,
            $"{method} {url} expected {status}, got {(int)response.StatusCode}");
        if (status >= 400)
        {
            var text = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain("SecurityStamp", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("PasswordHash", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ConnectionString", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    public async Task<T> ReadAsync<T>(string method, string url, object? body = null, int status = 200,
        string? credential = null)
    {
        using var response = await SendAsync(method, url, body, credential: credential);
        Assert.True((int)response.StatusCode == status,
            $"{method} {url} expected {status}, got {(int)response.StatusCode}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public Task<AccountResponse> LoginAsync(string email, string password) =>
        ReadAsync<AccountResponse>("POST", "/api/auth/login", new { email, password });

    public Task<AccountResponse> CreateAsync(string email, string password, string role, string? institutionalId = null) =>
        ReadAsync<AccountResponse>("POST", "/api/fixtures/accounts", new { email, password, role, institutionalId }, 201);

    public void Dispose() => client.Dispose();
}

public sealed class SqlTheoryAttribute : TheoryAttribute
{
    public SqlTheoryAttribute()
    {
        if (Environment.GetEnvironmentVariable("UNIPASS_TEST_SQL") != "1")
            Skip = "Set UNIPASS_TEST_SQL=1 to run disposable SQL Express tests.";
    }
}
