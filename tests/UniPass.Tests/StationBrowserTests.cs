using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using UniPass.Api;
using Xunit;
using Xunit.Abstractions;

namespace UniPass.Tests;

public sealed class StationBrowserTests(ITestOutputHelper output)
{
    private static ProcessStartInfo Tool(string file, string directory) => new(file)
    {
        WorkingDirectory = directory, CreateNoWindow = true, UseShellExecute = false,
        RedirectStandardError = true, RedirectStandardOutput = true, RedirectStandardInput = true
    };

    [LiveApiFact]
    public async Task MobileChromeWithSyntheticMediaStreamThroughKestrelWaitressAndSql()
    {
        var py = Tool(DemoRig.Python, DemoRig.Service);
        var key = Browser.Password();
        py.Environment["UNIPASS_FACE_SERVICE_KEY"] = key;
        py.ArgumentList.Add("-c");
        py.ArgumentList.Add("from waitress import create_server; from app import create_app; " +
            "s=create_server(create_app(),host='127.0.0.1',port=0); print(s.effective_port,flush=True); s.run()");
        using var python = Process.Start(py)!;
        var diagnostic = python.StandardError.ReadToEndAsync();
        try
        {
            var port = await python.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20));
            Assert.True(int.TryParse(port, out var number) && number > 0);
            await using var rig = await DemoRig.StartAsync(b =>
            {
                b.Configuration["FaceService:Port"] = port;
                b.Configuration["FaceService:ApiKey"] = key;
            });
            await rig.PrepareAsync();
            await using var server = Program.CreateApplication(
                ["--contentRoot", Path.Combine(DemoRig.Root, "src/UniPass.Api"), "--urls", "http://127.0.0.1:0"],
                b =>
                {
                    foreach (var name in new[] { "Demo:Enabled", "Demo:CameraId", "Demo:ReaderId",
                         "Demo:MinimumSimilarity", "FaceService:Port", "FaceService:ApiKey", "ConnectionStrings:UniPass" })
                        b.Configuration[name] = rig.App.Configuration[name];
                    Assert.True(b.Configuration.GetConnectionString("UniPass") == rig.App.Configuration.GetConnectionString("UniPass"));
                }, "Development");
            await server.StartAsync();
            var js = Tool("node", Path.Combine(DemoRig.Root, "tests/browser"));
            js.ArgumentList.Add("station.cjs");
            using var chrome = Process.Start(js)!;
            try
            {
                await chrome.StandardInput.WriteAsync(JsonSerializer.Serialize(new
                {
                    origin = server.Urls.Single(), reader = rig.Reader, camera = rig.Camera, session = rig.Session
                }, JsonSerializerOptions.Web));
                chrome.StandardInput.Close();
                var result = chrome.StandardOutput.ReadToEndAsync();
                var errors = chrome.StandardError.ReadToEndAsync();
                await chrome.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(100));
                var summary = (await result).Trim();
                var reason = (await errors).Split('\n').FirstOrDefault(x => x.StartsWith("Browser failure"));
                Assert.True(chrome.ExitCode == 0, reason ?? "Browser harness failed to launch. Check Node, Playwright and Chrome.");
                Assert.StartsWith("Browser checks:", summary);
                output.WriteLine(summary);
                Assert.Equal(1, await rig.Db.AttendanceRecords.CountAsync());
            }
            finally
            {
                if (!chrome.HasExited) chrome.Kill(entireProcessTree: true);
                await server.StopAsync();
            }
        }
        finally
        {
            if (!python.HasExited) python.Kill(entireProcessTree: true);
            await python.WaitForExitAsync();
            await diagnostic;
        }
    }
}
