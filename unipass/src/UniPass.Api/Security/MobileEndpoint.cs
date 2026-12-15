using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Data.SqlClient;

namespace UniPass.Api.Security;

// This additional listener is available only with the local isolated launcher.
internal sealed record MobileEndpoint(IPAddress Address, IPAddress Peer, X509Certificate2 Server)
{
    public static MobileEndpoint? Configure(WebApplicationBuilder builder)
    {
        var config=builder.Configuration.GetSection("UniPassMobile");
        if(config["Certificate"] is not string encoded) return null;
        Environment.SetEnvironmentVariable("UniPassMobile__Certificate",null);
        var cs=new SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("UniPass"));
        var address=IPAddress.Parse(config["Address"]!);
        var peer=IPAddress.Parse(config["Peer"]!);
        if(!builder.Environment.IsDevelopment() || cs.InitialCatalog!="UniPassFrontendTest" ||
            !String.Equals(cs.DataSource,@".\SQLEXPRESS",StringComparison.OrdinalIgnoreCase) ||
            !cs.IntegratedSecurity || !Allowed(address) || !Allowed(peer) ||
            IPAddress.IsLoopback(address)!=IPAddress.IsLoopback(peer))
            throw new InvalidOperationException("Invalid mobile development scope.");
        var server=X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(encoded),null,X509KeyStorageFlags.DefaultKeySet);
        builder.WebHost.ConfigureKestrel(k=>{
            k.Listen(IPAddress.Loopback,5186);
            k.Listen(address,5443,o=>o.UseHttps(server));
        });
        return new(address,peer,server);
    }
    private static bool Allowed(IPAddress ip)
    {
        var b=ip.GetAddressBytes();
        return b.Length==4 && (ip.Equals(IPAddress.Loopback) || b[0]==10 || b[0]==192 && b[1]==168 ||
            b[0]==172 && b[1]>=16 && b[1]<=31);
    }
    public void Restrict(WebApplication app)
    {
        app.Lifetime.ApplicationStopped.Register(Server.Dispose);
        var diagnostics = app.Configuration.GetValue<bool>("UniPassMobile:LocalStatus") ? new MobileRequestLog() : null;
        app.Use(async(ctx,next)=>{
            if(ctx.Connection.LocalPort==5443){
                diagnostics?.Observe(ctx,Peer);
                var remote=ctx.Connection.RemoteIpAddress;
                var host=ctx.Request.Host;
                var health=ctx.Request.Path=="/api/health/ready";
                if(!ctx.Request.IsHttps || host.Port!=5443 ||
                    (host.Host!=Address.ToString() && !(Address.Equals(IPAddress.Loopback) && host.Host=="10.0.2.2")) ||
                    !(Peer.Equals(remote) || (health && Address.Equals(remote))) ||
                    (!ctx.Request.Path.StartsWithSegments("/api") && ctx.Request.Path.Value is not ("/station.html" or "/station.js" or "/station.css")) ||
                    ctx.Request.Headers.Origin.Count>0 && ctx.Request.Headers.Origin.ToString()!="https://"+host.Value){
                    ctx.Response.StatusCode=403;
                    return;
                }
            }
            await next();
        });
    }
}
