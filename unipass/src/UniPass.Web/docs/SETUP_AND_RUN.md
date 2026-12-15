# Running UniPass Web

## 15 December · current workstation

Use LOCAL_STARTUP_GUIDE.md in the root for the dependency commands, seven-migration guard and UniPassFrontendTest launcher. Stop the desktop instance before running a production preview or starting Start-UniPass-Mobile.bat. Phone testing requires the approved private network and the Android connection guide. Older instructions below describe earlier test stages.

## Pre-hardware update · 14 December 2026

Use [LOCAL_STARTUP_GUIDE.md](../../../LOCAL_STARTUP_GUIDE.md) for current commands. The launcher targets UniPassFrontendTest and checks readiness before Vite startup. Existing RoleLab operators must be rebuilt for the six migrations. Do not run two dev servers for this project simultaneously.

## Prepared local checkout

~~~powershell
Set-Location 'C:\Users\Khali\Desktop\unipass'
pwsh -NoProfile -File .\Start-UniPass.ps1 -BuiltUI -Station
~~~

Keep the portal and station in separate clean profiles. Stop the launcher with Ctrl+C. Use the root guide for the test target environment variables, the local npm fallback, browser prerequisites and smoke test. The following commands assume those variables and npm on PATH.

## Local verification

Use the frontend directory for the remaining commands. Stop the development server before running the browser suite. Keep ports 5173, 5174 and 5175 free. For the full fixture install .NET SDK 10, SQL Server 2025 LocalDB version 17 with sqllocaldb on PATH, Chrome and Edge. The test host builds the sibling API using output paths under the frontend and runs with disposable credentials. One new instance per browser allows the destructive fixture cases to start fresh. These steps are for isolated tests only.

~~~powershell
npm run typecheck
npm run lint
npm run checkformat
npm test
npm audit --audit-level=high
npm run build
npx playwright install firefox
dotnet build tests/host/WebFixture.csproj --artifacts-path ./.isolated
if ($LASTEXITCODE) { throw "Fixture build failed" }
try {
  $env:UP_ONE_PROJECT = 'yes'
  foreach ($browser in @('Chrome','Edge','Firefox')) {
    $env:UP_BROWSER_LANE = $browser
    dotnet ./.isolated/bin/WebFixture/debug/WebFixture.dll "--project=$browser"
    if ($LASTEXITCODE) { throw "Browser failed in $browser" }
  }
} finally {
  Remove-Item Env:UP_ONE_PROJECT, Env:UP_BROWSER_LANE -ErrorAction SilentlyContinue
}
~~~

Run these browser jobs sequentially. The Vite project uses an exclusive lock. The host creates, checks and cleans its own isolated SQL instance. It needs Windows integrated authentication for LocalDB. Never provide live fixture values. Bare npm run e2e skips authenticated tests without the launcher. A passing proxy-only run does not validate login or write behavior. Run the retry spec by itself on a fresh instance to include dismissal checks on active, unrevoked fixtures.

For a local build preview keep the API running and use npm run preview after npm run build. Open http://127.0.0.1:4173. This is a preview server. Production needs an approved HTTPS origin and an API proxy that preserves cookies and status codes. Exclude /api and station files from SPA rewrites. Publish only dist.

There were no account rows in UniPassDevelopment at the final read-only check. The login screen can be viewed without provisioning. For authorized end-to-end verification use the fixture. Do not create demo users in the shared database. The fixture password and recovery codes are generated in memory and expire with the instance.
