using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using UniPass.Api.Infrastructure;
using UniPass.Api.Middleware;
using Xunit;

namespace UniPass.Tests;

public sealed class FaceContractTests
{
    private sealed class Stub(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            send(request, ct);
    }

    // The short deadline is specific to the delayed handler. Contract checks use the real client default.
    private static FaceClient Client(HttpClient http, bool configured = true, bool testTimeout = false) => new(http,
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["FaceService:ApiKey"] = configured ? Browser.Password() : null, ["FaceService:TimeoutMs"] = testTimeout ? "100" : null
        }).Build(), NullLogger<FaceClient>.Instance);

    [Theory]
    [InlineData("auth", 503)]
    [InlineData("network", 503)]
    [InlineData("timeout", 504)]
    [InlineData("malformed", 502)]
    [InlineData("wrong-id", 502)]
    [InlineData("missing", 502)]
    [InlineData("range", 502)]
    [InlineData("model", 502)]
    [InlineData("unknown", 502)]
    [InlineData("unset", 503)]
    public async Task RefusesUntrustedVerification(string failure, int expected)
    {
        var id = Guid.NewGuid();
        using var http = new HttpClient(new Stub(async (request, ct) =>
        {
            Assert.Equal("127.0.0.1", request.RequestUri!.Host);
            Assert.Equal(id.ToString(), request.Headers.GetValues("X-Correlation-ID").Single());
            Assert.True(request.Headers.Contains("X-UniPass-Service-Key"));
            Assert.False(request.Headers.Contains("Cookie"));
            if (failure == "network") throw new HttpRequestException();
            if (failure == "timeout") await Task.Delay(5000, ct);
            if (failure == "auth") return new(HttpStatusCode.Unauthorized);
            if (failure == "malformed") return new() { Content = new StringContent("{", null, "application/json") };
            if (failure == "unknown") return new() { Content = JsonContent.Create(new
                { correlation_id = id, feature_version = "sface-128-v1", similarity = 1, extra = true }) };
            return new() { Content = JsonContent.Create(new
            {
                correlation_id = failure == "wrong-id" ? Guid.NewGuid() : id,
                feature_version = failure == "model" ? "unknown" : "sface-128-v1",
                similarity = failure == "missing" ? (double?)null : failure == "range" ? 1.2 : 1
            }) };
        }));
        // The stub checks transport and error handling only. No biometric fixture is needed.
        var error = await Assert.ThrowsAsync<ApiException>(() => Client(http, failure != "unset", testTimeout: failure == "timeout")
            .CompareAsync(new byte[] { 255, 216, 255, 217 }, Enumerable.Repeat(0.1f, 128).ToArray(), id, default));
        Assert.Equal(expected, error.Status);
    }

    [Fact]
    public async Task PropagatesCallerCancellationAndBoundsUpload()
    {
        using var http = new HttpClient(new Stub(async (_, ct) =>
        {
            await Task.Delay(5000, ct);
            return new();
        }));
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Client(http).CheckAsync(cancel.Token));
        Assert.Equal(413, Assert.Throws<ApiException>(() => CaptureInput.Format(new byte[CaptureInput.Limit + 1])).Status);
        Assert.Equal(415, Assert.Throws<ApiException>(() => CaptureInput.Format([1, 2, 3])).Status);
    }
}
