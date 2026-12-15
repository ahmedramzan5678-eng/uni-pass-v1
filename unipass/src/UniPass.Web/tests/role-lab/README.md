# Five-role test console

## Pre-hardware revision · 14 December 2026

The history guard now expects six migrations through VisitReview. Existing identities and links remain in UniPassFrontendTest. Use inspect and verify for this machine. Do not prepare or seed it again. The bootstrap and direct Accounts service are for trusted local operators only. The portal uses invitations. See the root LOCAL_STARTUP_GUIDE.md for the three-service launcher. Never use these credentials or demo settings outside the isolated environment.

This Windows-only helper uses the existing UniPass API as a project reference. It does not add an endpoint, change the API configuration or modify the default development database. It connects only to the local SQLEXPRESS instance and the exact UniPassFrontendTest catalog using the current Windows identity. Both environment names must be Development and the opt-in flag is required.

## Start from PowerShell

Use a normal, interactive terminal. Do not use redirected input, shell parameters for passwords, PowerShell transcripts, screenshots or a shared session.

```powershell
Set-Location 'C:\Users\Khali\Desktop\unipass\src\UniPass.Web'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
.\tests\role-lab\Run.ps1 -Mode inspect -EnableTestLab
```

A fresh checkout needs .NET 10 SDK, Node 24 with npm 11, SQL Express, installed Chrome and Edge and Playwright Firefox. The working checkout already has the compiled operator, dependencies and frontend build. If any are missing, use the following in the Web directory before inspection.

```powershell
npm ci --ignore-scripts
npx playwright install firefox
npm run build
dotnet build tests/role-lab/RoleLab.csproj --artifacts-path ./.isolated/role-operator
```

### First setup or resume

Do not start a second setup while an operator window is open. Preparation is already complete for the named database on this machine. On a new machine, inspect SQL Express first. Only if the exact catalog is absent or empty and creation and migrations have been authorized, use the prepare mode. It applies the six reviewed migrations only to an empty database. A nonempty database must already match all six migrations. The tool never drops a database, reassigns an existing account or resets a password.

```powershell
.\tests\role-lab\Run.ps1 -Mode setup -EnableTestLab
```

The built-in --bootstrap-admin command supplies a hidden keyboard prompt when there are zero users. The public address is provided automatically. Type the Administrator password and press Enter. Nothing echoes. Repeat at the confirmation prompt. The operator uses the existing login and identity endpoints and signs out before seeding. The existing DemoSeeder creates the DEMO-V1 academic set. Then type and confirm a password for each remaining account. Use a separate test-only password with 12–128 characters, five different characters, uppercase, lowercase, a digit and a symbol. Existing identities are checked against the expected role and record. They require their current password and the original login policy applies. If a confirmation fails, check your input before retrying. Five failed sign-ins can lock the account for 15 minutes.

| Identity               | Role           | Required active record |
| ---------------------- | -------------- | ---------------------- |
| admin@unipass.test     | Administrator  | Standalone             |
| student@unipass.test   | Student        | DEMO-S01               |
| teacher@unipass.test   | Teacher        | DEMO-T01               |
| security@unipass.test  | Security Staff | Standalone             |
| librarian@unipass.test | Librarian      | Standalone             |

The service uses the institution-issued identifiers to resolve internal IDs. Separate users have a single role each. The operator checks the existing accounts before proceeding. If interrupted, inspect first and resume with setup. Unexpected existing users, invalid links, collisions or a mismatched catalog stop the run.

## Verification

Setup launches the signed-in Playwright checks automatically. Leave the console open. Credentials are passed to the local child process through its anonymous standard-input pipe. There are no recorded session files, screenshots or traces. The API uses a temporary loopback port. The production frontend is served locally on port 4196 during verification. Close any prior test preview using that port before verification. Other projects and the regular development API do not need to be stopped.

```powershell
.\tests\role-lab\Run.ps1 -Mode inspect -EnableTestLab
.\tests\role-lab\Run.ps1 -Mode public -EnableTestLab
.\tests\role-lab\Run.ps1 -Mode verify -EnableTestLab
```

Inspect is read-only. Public runs anonymous browser checks. Verify requires all five existing passwords. Each browser uses a new context per initial identity and checks a different login after logout. Staff role changes and deactivation are exercised through cancellation and readback only. Signed browser writes are restricted to sign-in and sign-out. The normal authentication and authorization audit trail remains enabled. A page with a workflow guide does not provide a business transaction. Empty marks and notifications are expected for freshly seeded accounts.

Sanitized progress is recorded under .isolated/roles/. Check the last entries of setup.log or verify.log for completion. public.json and signed.json contain the latest individual browser results. A partial run is not a passing result. No live data or credentials from UniPassDevelopment are needed.

## Open the isolated portal manually

After five eligible accounts have been verified, start the guarded API from the Web directory in the same Development terminal.

```powershell
.\tests\role-lab\Run.ps1 -Mode serve -EnableTestLab
```

Wait for the console to confirm the API on port 5196. In a second PowerShell window run the following commands.

```powershell
Set-Location 'C:\Users\Khali\Desktop\unipass\src\UniPass.Web'
$env:UNIPASS_API_ORIGIN='http://127.0.0.1:5196'
node .\node_modules\vite\bin\vite.js preview --host localhost --port 4196 --strictPort
```

Open http://localhost:4196/login in a separate browser profile or private window. The usual development portal on port 5173 can still be connected to UniPassDevelopment. Keep test credentials in the test portal only. End the two test processes with Ctrl+C and close the test terminals. No test database is removed.
