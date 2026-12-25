using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using UniPass.Api.Middleware;

namespace UniPass.Api.Infrastructure;

public interface IFaceVerifier
{
    Task CheckAsync(CancellationToken ct);
    Task<float[]> EnrollAsync(byte[] image, Guid correlation, CancellationToken ct);
    Task<double> CompareAsync(byte[] image, float[] reference, Guid correlation, CancellationToken ct);
}

// One private loopback service. Never forward cookies, request headers or redirects.
public sealed class FaceClient(HttpClient client, IConfiguration settings, ILogger<FaceClient> log) : IFaceVerifier
{
    private sealed record Reply(
        [property: JsonPropertyName("feature_version")] string? Version,
        [property: JsonPropertyName("correlation_id")] Guid? Id,
        float[]? Feature, double? Similarity, string? Status, string? Models, string? Service);

    public async Task CheckAsync(CancellationToken ct)
    {
        var reply = await SendAsync("health", null, null, Guid.NewGuid(), ct);
        if (reply.Status != "healthy" || reply.Models != "loaded" || reply.Service != "UniPass FaceService") throw new ApiException(502);
    }

    public async Task<float[]> EnrollAsync(byte[] image, Guid correlation, CancellationToken ct)
    {
        var result = await SendAsync("v1/enroll", image, null, correlation, ct);
        return result.Feature is { Length: 128 } feature && feature.All(float.IsFinite) && feature.Any(v => v != 0)
            ? feature : throw new ApiException(502);
    }

    public async Task<double> CompareAsync(byte[] image, float[] reference, Guid correlation, CancellationToken ct)
    {
        if (reference.Length != 128 || !reference.All(float.IsFinite) || !reference.Any(x => x != 0))
            throw new ApiException(409);
        var result = await SendAsync("v1/verify", image, reference, correlation, ct);
        return result.Similarity is >= -1 and <= 1 ? result.Similarity.Value : throw new ApiException(502);
    }

    private async Task<Reply> SendAsync(string path, byte[]? image, float[]? reference, Guid id, CancellationToken ct)
    {
        var key = settings["FaceService:ApiKey"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32 || key.Any(c => c < 33 || c > 126))
            throw new ApiException(503);
        var port = settings.GetValue("FaceService:Port", 5001);
        var timeout = settings.GetValue("FaceService:TimeoutMs", 10000);
        if (port is < 1 or > 65535 || timeout is < 100 or > 30000) throw new ApiException(503);
        using var request = new HttpRequestMessage(image == null ? HttpMethod.Get : HttpMethod.Post,
            $"http://127.0.0.1:{port}/{path}");
        request.Headers.Add("X-UniPass-Service-Key", key);
        request.Headers.Add("X-Correlation-ID", id.ToString());
        if (image != null)
        {
            var form = new MultipartFormDataContent();
            request.Content = form;
            var part = new ByteArrayContent(image);
            part.Headers.ContentType = new MediaTypeHeaderValue(CaptureInput.Format(image));
            form.Add(part, "image", "capture");
            if (reference != null)
                form.Add(new StringContent(JsonSerializer.Serialize(reference)), "reference_feature");
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(timeout);
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            log.LogInformation("Verifier {Operation} HTTP {Status} correlation {Correlation}", path, (int)response.StatusCode, id);
            if (response.StatusCode == HttpStatusCode.BadRequest) throw new ApiException(422);
            if (!response.IsSuccessStatusCode) throw new ApiException(503);
            if (response.Content.Headers.ContentType?.MediaType != "application/json") throw new ApiException(502);
            await response.Content.LoadIntoBufferAsync(16384, deadline.Token);
            var result = await response.Content.ReadFromJsonAsync<Reply>(new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                AllowDuplicateProperties = false, NumberHandling = JsonNumberHandling.Strict,
                UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
            }, deadline.Token);
            if (result?.Version != "sface-128-v1" || (image != null && result.Id != id)) throw new ApiException(502);
            return result;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new ApiException(504); }
        catch (JsonException) { throw new ApiException(502); }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            throw new ApiException(503);
        }
    }
}

public static class CaptureInput
{
    public const int Limit = 4 * 1024 * 1024;
    public static string Format(byte[] image)
    {
        if (image.Length == 0) throw new ApiException(400);
        if (image.Length > Limit) throw new ApiException(413);
        if (image.AsSpan().StartsWith(new byte[] { 255, 216, 255 })) return "image/jpeg";
        if (image.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "image/png";
        throw new ApiException(415);
    }

    public static async Task<byte[]> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        if (request.ContentLength is > Limit) throw new ApiException(413);
        using var stream = new MemoryStream();
        var buffer = new byte[16384];
        try
        {
            int read;
            while ((read = await request.Body.ReadAsync(buffer, ct)) != 0)
            {
                if (stream.Length + read > Limit) throw new ApiException(413);
                stream.Write(buffer, 0, read);
            }
            var image = stream.ToArray();
            try
            {
                if (Format(image) != request.ContentType) throw new ApiException(415);
                return image;
            }
            catch { Array.Clear(image); throw; }
        }
        finally
        {
            Array.Clear(buffer);
            Array.Clear(stream.GetBuffer());
        }
    }
}
