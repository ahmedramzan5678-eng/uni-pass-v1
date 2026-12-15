using System.Net;

namespace UniPass.Api.Security;

// Opt-in, local development only. Never collect input, IDs, URLs, header values,
// cookies, tokens or exception text. A failure to report is never an auth decision.
internal sealed class MobileRequestLog
{
    private readonly string file = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "UniPass", "Mobile", "phone-status.log");
    private readonly Queue<string> latest = new();

    public void Observe(HttpContext ctx, IPAddress peer)
    {
        var operation = (ctx.Request.Method, ctx.Request.Path.Value) switch
        {
            ("GET", "/api/auth/csrf") => "csrf",
            ("POST", "/api/auth/login") => "login",
            ("GET", "/api/auth/me") => "session",
            ("POST", "/api/auth/logout") => "logout",
            ("GET", "/api/portal/metrics") => "dashboard",
            _ => null
        };
        if (operation == null || !peer.Equals(ctx.Connection.RemoteIpAddress)) return;
        var proof = ctx.Request.Headers.ContainsKey("X-CSRF-TOKEN");
        var cookie = ctx.Request.Headers.ContainsKey("Cookie");
        ctx.Response.OnCompleted(() =>
        {
            var role = "-";
            if (ctx.Response.StatusCode == 200 && operation is "dashboard" or "session")
            {
                foreach (var candidate in new[] {"Administrator", "Student", "Teacher", "Security Staff", "Librarian"})
                    if (ctx.User.IsInRole(candidate)) { role = candidate; break; }
            }
            var line = $"{DateTimeOffset.Now:O} {operation} HTTP {ctx.Response.StatusCode} role={role} proofHeader={proof} cookieHeader={cookie}";
            lock (latest)
            {
                if (latest.Count == 100) latest.Dequeue();
                latest.Enqueue(line);
                try { File.WriteAllLines(file, latest); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return Task.CompletedTask;
        });
    }
}
