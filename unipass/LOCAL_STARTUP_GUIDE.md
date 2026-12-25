# UniPass local startup

## Saved phone connection · 15 December 2026

For the verified TECNO on this private Wi-Fi, double-click **Start-UniPass-Phone.bat**. Wait for **trusted mobile HTTPS ready**. Keep the window open. The phone must have 192.168.1.46. Enter **192.168.1.39** in UniPass and sign in with the full test email, for example `student@unipass.test`. Use **Stop-UniPass.bat** to finish. When the addresses change, use **Start-UniPass-Mobile.bat** and supply the new addresses. See PHYSICAL_PHONE_LOGIN.md under docs/Android in the checkout or Android in the delivery folder.

## Start with a phone or emulator

Close the desktop instance first using Stop-UniPass.bat. Double-click Start-UniPass-Mobile.bat. Leave the laptop prompt blank for an emulator, or enter both private addresses for a trusted LAN phone. A Public adapter is refused. Read docs/Android/ANDROID_BACKEND_CONNECTION_GUIDE.md before phone use. No database migration, network profile or firewall change is performed by either launcher.

## Daily operation · 15 December

Double-click Start-UniPass.bat on the prepared workstation, wait for readiness, then open http://127.0.0.1:5173. Stop-UniPass.bat signals only the current UniPass launcher. Wait for the child shutdown message before starting another instance. For Android, use the PowerShell command and private-network controls in docs/Android/ANDROID_BACKEND_CONNECTION_GUIDE.md. The liveness and readiness paths are /api/health/live and /api/health/ready. The private verifier stays on loopback port 5001.

Use PowerShell 7 and the existing Windows checkout. The launcher checks local SQL Express, eight migrations through 20261225191056_InvitationDispatch, models, executables, ports, readiness and the frontend proxy. It never provisions accounts or upgrades a database. Keep the original model files and the permitted test fixture in the local checkout. They are excluded from the portable source archive. Verify both models against models/face/MODEL_MANIFEST.md.

## Install or refresh dependencies

Run from the project root. These instructions assume the existing provisioned UniPassFrontendTest. Never seed or migrate the protected catalog. Reuse an existing healthy virtual environment. The local npm fallback uses the previously installed CLI on this machine.

```powershell
Set-Location C:\Users\Khali\Desktop\unipass
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:ConnectionStrings__UniPass = 'Server=.\SQLEXPRESS;Database=UniPassFrontendTest;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet tool restore
dotnet restore UniPass.slnx --locked-mode
dotnet build UniPass.slnx --no-restore
if (!(Test-Path .\.venv\Scripts\python.exe)) { py -3.14 -m venv .venv }
.\.venv\Scripts\python.exe -m pip install -r src\UniPass.FaceService\requirements-test.txt
function Invoke-UniPassNpm {
    if (Get-Command npm.cmd -ErrorAction SilentlyContinue) { npm.cmd @args }
    else { node 'C:\Users\Khali\Documents\Codex\2026-12-12\files-mentioned-by-the-user-unipass\work\npm-tool\package\bin\npm-cli.js' @args }
}
Push-Location src\UniPass.Web
Invoke-UniPassNpm ci
node node_modules/playwright/cli.js install firefox
Invoke-UniPassNpm run build
dotnet build tests/role-lab/RoleLab.csproj --artifacts-path ./.isolated/role-operator
dotnet build tests/host/WebFixture.csproj --artifacts-path ./.isolated
Pop-Location
```

Chrome and Edge must already be installed for their named channels. SQL Express and LocalDB 17, sqlcmd, Node 24 or later, npm 11 and .NET 10 are used here. The current shell also offers Node 26. Reinstall dependencies only if needed. No change to the permanent connection string is needed.

## Start and stop

```powershell
pwsh -NoProfile -File .\Start-UniPass.ps1 -Smoke -Station
pwsh -NoProfile -File .\Start-UniPass.ps1 -Station
```

The first run checks all three services and exits. Add -BuiltUI to serve the production build or -WebPort 5189 to use the alternate local Web port during verification. The second remains attached. Use [the portal](http://127.0.0.1:5173) and the five existing test identities. Press Ctrl+C in the launcher to stop only its children. Omit -Station for portal-only work with the verifier and API. Never start another service on the same ports.

The launcher starts private Waitress on 127.0.0.1 port 5001, the built ASP.NET Core API on 5186 and Vite on 5173. It generates the service key in process memory and passes it only to the verifier and API. The frontend uses same-origin /api. The direct checks are [live](http://127.0.0.1:5186/api/health/live) and [ready](http://127.0.0.1:5186/api/health/ready). The private verifier requires its service header. Use -Smoke for authenticated verification.

Use separate clean browser profiles, without existing portal cookies, for [the simulated reader](http://127.0.0.1:5186/station.html#reader) and [the camera](http://127.0.0.1:5186/station.html). The demo flag makes the interfaces available. A successful mark also requires registered paired devices and their current credentials, the sole authorized clerk, a consented synthetic reference, a matching card and an eligible class. Do not use real images. Follow docs/API/STAGE4.md for registration and supervised enrollment. Supply actual IDs and an explicitly approved threshold when starting a configured demo.

```powershell
$reader = [guid](Read-Host 'Registered reader ID')
$camera = [guid](Read-Host 'Registered camera ID')
$clerk = [guid](Read-Host 'Authorized clerk account ID')
$threshold = [double](Read-Host 'Approved test comparison threshold')
.\Start-UniPass.ps1 -Station -ReaderId $reader -CameraId $camera -ClerkId $clerk -Threshold $threshold
```

The browser is local only. An Android device needs its own trusted HTTPS path and network approval. For repeatable attendance without device provisioning, the automated station test below creates and tears down an isolated rig.

## Personal role checks

From the prepared checkout, start all services in one PowerShell 7 window. The launcher pins the approved isolated database. Use a second window for the portal command.

~~~powershell
Set-Location 'C:\Users\Khali\Desktop\unipass'
pwsh -NoProfile -File .\Start-UniPass.ps1 -Station -BuiltUI
~~~

~~~powershell
Start-Process 'http://127.0.0.1:5173/login'
~~~

Sign in with the privately held test password. Verify the role and email under account settings. Refresh the dashboard, navigate to a listed screen, and try the restricted URL from the same signed-in tab. Expect denial or a safe redirect, with no records for the unauthorized role. Sign out, use Back, reload the protected URL and confirm login is required. Close the private profile before starting the next role. Keep this walkthrough read-only. Use the disposable browser suite for transactions, expired sessions and password changes.

| Account | Expected landing path | Check in the portal | Restricted path |
|---|---|---|---|
| `admin@unipass.test` | /admin/dashboard | User directory, five active accounts, attendance approvals, audit and reports | /teacher/dashboard |
| `student@unipass.test` | /student/dashboard | DEMO-S01, own timetable, leave, attendance, library and notifications | /admin/dashboard |
| `teacher@unipass.test` | /teacher/dashboard | DEMO-T01, assigned timetable, attendance and own leave | /student/dashboard |
| `security@unipass.test` | /security/dashboard | Registration and visit log. Entry requires Administrator approval | /librarian/dashboard |
| `librarian@unipass.test` | /librarian/dashboard | Catalogue, inventory, borrowing and returns | /security/dashboard |

Empty lists are expected where the retained database has no transactions. Do not submit a test write merely to fill a dashboard. If access fails, check readiness and use the verified recovery process. Never place a password, code or credential in a command line.

Open the following URLs in separate clean device profiles, never in the portal profile. The fragments select the simulator or camera. Each device needs its own registration for a complete transaction. Stop both views and close the profiles before stopping the launcher.

~~~powershell
# Run each line in a Windows session with a clean, dedicated default browser profile.
Start-Process 'http://127.0.0.1:5186/station.html#reader'
Start-Process 'http://127.0.0.1:5186/station.html'
# After Ctrl+C in the launcher, inspect any remaining listeners before restarting.
Get-NetTCPConnection -State Listen -LocalPort 5001,5186,5173 -ErrorAction SilentlyContinue
~~~

## Activation and recovery

Use Administrator → User management → Create invitation, then collect the one-use code in a private, interactive terminal as the same Windows operator as the launcher. Do not redirect or record this terminal. Use the same environment block as above. The operator checks the recipient separately. The recipient opens /activate and sets their own password. Resend rotates a code, revoke invalidates it, and collection clears the protected delivery field. Use the regular launcher for this workflow. RoleLab uses a separate protection scope.

```powershell
Push-Location src\UniPass.Api
dotnet .\bin\Debug\net10.0\UniPass.Api.dll --collect-invitation
# Only for a verified recovery request, instead of invitation collection
dotnet .\bin\Debug\net10.0\UniPass.Api.dll --issue-recovery
Pop-Location
```

## Verification

Stop the local launcher first. Run in a fresh shell with the three Development and test connection variables and the npm function above. The .NET suite creates and removes random UniPassTest_ catalogs on local SQL Express. WebFixture creates separate WebFixture_ catalogs in temporary UPWeb_ LocalDB instances. Only RoleLab uses the retained accounts. It requires private keyboard input. Do not rerun setup on a populated database.

```powershell
$env:DOTNET_PROCESSOR_COUNT = '2'
$env:UNIPASS_TEST_SQL = '1'
$env:UNIPASS_TEST_LIVE = '1'
$env:NODE_PATH = (Resolve-Path .\src\UniPass.Web\node_modules).Path
$env:PATH = "$PWD\.venv\Scripts;$PWD\src\UniPass.Web\node_modules\.bin;$env:PATH"
dotnet ef migrations has-pending-model-changes --project src/UniPass.Api
dotnet test UniPass.slnx --no-build
.\.venv\Scripts\python.exe -m pytest src/UniPass.FaceService/tests -q
# For the complete simulated attendance path alone
dotnet test UniPass.slnx --no-build --filter 'FullyQualifiedName~StationBrowserTests'
Push-Location src\UniPass.Web
foreach ($task in 'typecheck','lint','checkformat','test','build') { Invoke-UniPassNpm run $task }
Invoke-UniPassNpm audit
$env:UP_ONE_PROJECT='yes'
foreach ($lane in 'Chrome','Edge','Firefox') {
    $env:UP_BROWSER_LANE=$lane
    dotnet .\.isolated\bin\WebFixture\debug\WebFixture.dll "--project=$lane"
    if ($LASTEXITCODE) { throw "Failed browser lane $lane" }
}
.\tests\role-lab\Run.ps1 -Mode inspect -EnableTestLab
.\tests\role-lab\Run.ps1 -Mode verify -EnableTestLab
Pop-Location
```

Check that port 4196 is free for RoleLab. If a dependency or readiness check fails, review SQL instance, environment and migration history before restarting. Leave an occupied port alone until its owner is identified. Do not delete a database, reset application data or lower a threshold to fix startup.

## Targeted report verification

Stop the launcher first and use the Development variables from the setup instructions. Vite allows one preview of this checkout at a time. Do not bypass the preview lock. The first case creates the synthetic transactions and the next file compares reports and dashboard values within the same disposable fixture.

~~~powershell
Push-Location src\UniPass.Web
try {
    $env:UP_ONE_PROJECT='yes'
    $env:UP_BUILT_UI='yes'
    $env:UP_BROWSER_LANE='Edge'
    dotnet .\.isolated\bin\WebFixture\debug\WebFixture.dll --project=Edge zz-campus.spec.ts zzc-reconcile.spec.ts zzd-notices.spec.ts
    if ($LASTEXITCODE) { throw 'See test-results-5174/summary.json' }
} finally { Pop-Location }
~~~

The controlled Android verification setup is in docs/Android/ANDROID_BUILD_GUIDE.md. Only install the role application on the owner's test phone.
