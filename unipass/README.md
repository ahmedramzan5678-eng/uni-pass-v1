For Android 1.4.0, see the [phone demo](../PHONE-DEMO.md).

# UniPass

For the 1.3.0 evaluation build, current tests and RFID limitations, start with [the handoff](../PROJECT-STATUS.md). The sections below record the previous baseline.

## Earlier local build · 15 December 2026

Use LOCAL_STARTUP_GUIDE.md with the prepared seven-migration UniPassFrontendTest catalog. Android v1.1.0 (code 3) is a controlled debug build. Start-UniPass.bat opens local services, Start-UniPass-Mobile.bat adds scoped HTTPS, and Stop-UniPass.bat signals the owned launcher. See docs/Android and PRE_HARDWARE_COMPLETION_REPORT.md. Earlier milestones below are historical.

## Pre-hardware update · 14 December 2026

The current local build uses six migrations on **UniPassFrontendTest**. Keep UniPassDevelopment protected. Start with [the local guide](LOCAL_STARTUP_GUIDE.md) and [the completion report](PRE_HARDWARE_COMPLETION_REPORT.md). The operator bootstrap remains available for an empty authorized test target. New portal accounts use private invitations, one role and immutable academic links. Teacher corrections require review. Hardware and external delivery remain unverified.

---
## Stage 4 · Historical integrated demonstration

These earlier notes describe Stage 4. Follow LOCAL_STARTUP_GUIDE.md for the current isolated setup. Do not apply historical migration or bootstrap commands to an existing catalog.

UniPass is UET Lahore’s campus management project. This checkpoint implements the .NET 10 API, SQL Server persistence, ASP.NET Core Identity, academic read scopes and trusted device registration. The C# DEMO MODE workflow integrates a simulated reader, a dedicated mobile camera page, private Flask/OpenCV verification and transactional attendance recording. The [earlier Stage 4 evidence and limitations](docs/Testing/STAGE4_REPORT.md) separate the implemented scope from later roadmap work.

### Repository map and demonstration

| Location | Purpose |
|---|---|
| src/UniPass.Api | ASP.NET Core API, Identity, policies, DTOs, application services, EF migrations, private client and same-origin wwwroot station |
| src/UniPass.FaceService | Flask, Waitress, OpenCV, Python tests and supplied fixture |
| models/face | ONNX files and hash manifest |
| tests/UniPass.Tests and tests/sql | .NET integration tests and disposable SQL fixture |
| tests/browser | Playwright driver for Chrome with synthetic camera input |
| docs/Architecture, docs/Database, docs/API and docs/Testing | Decisions, schema, operator instructions, reproducible checks and Stage 4 results |
| archive | Historical ZIP preserved separately from current code |

Read [the integrated demo guide](docs/API/STAGE4.md) before starting. The station is served by the existing API at /station.html for capture and /station.html#reader for the simulator. It uses HTML, CSS and JavaScript without a build step. It requires Development with Demo__Enabled=true and a separately provisioned isolated demo catalog. The integration refuses the shared development database. The current five-role application is in src/UniPass.Web.

Synthetic browser checks use the fixture through a simulated video stream and a real local Chrome process. No physical reader or phone is needed for those tests. Hardware acceptance needs an approved reader adapter, a dedicated Android phone, Chrome and a trusted HTTPS deployment. The C# server alone authorizes and writes attendance. A simulator scan or face result alone never marks attendance.

For the full suite install the Python test requirements below first. Install Node.js 24, Chrome and the pinned Playwright package with npm install --prefix tests/browser, or supply that exact package through NODE_PATH. The live flag runs both the port 5186 smoke test and the browser case. Use the [test guide](docs/Testing/TESTING_STRATEGY.md) for commands and prerequisites. Run the browser suite in an isolated local environment.

### Build and verify

Use PowerShell in the directory containing `UniPass.slnx`. Tested on Windows x64 with SDK 10.0.405, ASP.NET Core 10.0.16, SQL Express 2025 at compatibility 170 and CPython 3.14.7. The SDK selector permits servicing patches in the 10.0.4xx band. The local EF tool, EF packages, Identity stores and ASP.NET TestHost use 10.0.16. Restore the versioned NuGet graphs.

```powershell
dotnet tool restore
dotnet restore UniPass.slnx --locked-mode
dotnet build UniPass.slnx --no-restore
# Enable these only on a local Express instance with permission for disposable databases.
# Keep port 5186 free for the live process test.
$env:UNIPASS_TEST_SQL = '1'
$env:UNIPASS_TEST_LIVE = '1'
dotnet test UniPass.slnx --no-build
```

Omitting the flags skips the corresponding integration checks. SQL tests never accept a configured application database name. They create and clean up unique `UniPassTest_<guid>` catalogs on `.\SQLEXPRESS`. The test fixture runs `tests/sql/academic-foundation.sql` inside a disposable catalog. Never direct test data at a shared database.

### Database and local startup

Use Windows integrated authentication and encrypted transport. The base configuration requires a trusted certificate. Development allows the local Express certificate. Override `ConnectionStrings__UniPass` only in the intended process and verify the actual target. Migration, administrator creation and demo seeding are separate operator actions.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef migrations list --project src/UniPass.Api --startup-project src/UniPass.Api
dotnet ef migrations has-pending-model-changes --project src/UniPass.Api --startup-project src/UniPass.Api
dotnet ef migrations script --idempotent --project src/UniPass.Api --startup-project src/UniPass.Api -o foundation-review.sql
dotnet run --project .\src\UniPass.Api --urls http://127.0.0.1:5186
```

Startup makes no schema or seed changes. See [migration and recovery](docs/Database/DATABASE_ARCHITECTURE.md) before any deployment. Use `sqlcmd -I -b` when running reviewed SQL through the ODBC command line. The uppercase I enables quoted identifiers for filtered indexes. Do not reapply an approved change to a different database without checking its history, backup and authorization.

`GET /api/health/live` checks the process. `GET /api/health/ready` returns 200 for available and migrated SQL, or 503 for unavailable or behind. HTTP authentication is permitted only on Development loopback. Require trusted HTTPS elsewhere, protect the Data Protection key ring, use least-privilege SQL access and set the allowed hosts for deployment.

### Operator actions

- On a separate, authorized Development database, `dotnet run --project src/UniPass.Api -- --seed-demo` creates the DEMO-V1 term with five fictional students, a teacher, two offerings, ten enrollments and two dated lessons. It is transactional, refuses collisions and does nothing on a repeat. This command creates no logins.
- After checking the target, an authorized operator can use `dotnet run --project src/UniPass.Api -- --bootstrap-admin` in a private interactive console. It prompts for the verified email and a hidden password. It works only with an empty account store. Access to the host and its database credentials is privileged. No public registration exists.
- The Administrator creates subsequent accounts via `POST /api/admin/accounts` with email, password and an exact role. Student and Teacher also require a verified existing active institutionalId. An administrator must independently verify that the email belongs to the intended person. Never pass a database person ID or store credentials in source, shell history, browser storage or logs.
- For recovery verify identity out of band, then use `dotnet run --project src/UniPass.Api -- --issue-recovery` under the same operator identity, key ring and application path. Use a private terminal without transcription. Hand the one-use code directly to the verified user. Issuance revokes older sessions and codes. Submit email, token and the new password as `password` to `POST /api/auth/recover` within 15 minutes. No email service is configured.
- Use a fresh same-origin `GET /api/auth/csrf` before login and again after every identity transition. Keep cookies and send the returned requestToken as `X-CSRF-TOKEN` on every browser write. Login accepts email and password. Password changes accept currentPassword and newPassword. Passwords require 12–128 characters, five distinct characters, upper and lower case, a digit and a non-alphanumeric character. Five failed logins lock the account for 15 minutes.

See [the endpoint and security contract](docs/Architecture/SYSTEM_ARCHITECTURE.md) and [testing strategy](docs/Testing/TESTING_STRATEGY.md). The remaining campus scope below describes the approved product target. Physical reader and Android acceptance are pending.

## Documents

| Read this file | For this decision |
|---|---|
| [TECHNICAL_DECISIONS.md](docs/Architecture/TECHNICAL_DECISIONS.md) | Selected versions, publisher evidence, alternatives resolved, and outstanding approvals |
| [SYSTEM_ARCHITECTURE.md](docs/Architecture/SYSTEM_ARCHITECTURE.md) | Device trust, C# layers, private face API, capture and commit sequence |
| [DATABASE_ARCHITECTURE.md](docs/Database/DATABASE_ARCHITECTURE.md) | SQL Server entities, relationships, constraints, transaction and migration strategy |
| [DEVELOPMENT_ROADMAP.md](DEVELOPMENT_ROADMAP.md) | Dependencies, first integrated milestone and release sequence |
| [TESTING_STRATEGY.md](docs/Testing/TESTING_STRATEGY.md) | Compatibility checks, acceptance cases, biometric evaluation and evidence |
| [STAGE4_REPORT.md](docs/Testing/STAGE4_REPORT.md) | Integration, execution results, recovery and outstanding acceptance |
| [STAGE4_MATRIX.md](docs/Testing/STAGE4_MATRIX.md) | Requirement-level observations and coverage gaps |
| [PROGRESS_REPORT.md](PROGRESS_REPORT.md) | Historical Stage 2 and Stage 3 acceptance |

## Run the private standalone FaceService

The C# client calls the private verifier over loopback. Use only the supplied synthetic fixture. To set up a fresh Python environment from the root, run the following commands.

```powershell
py -3.14 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r src/UniPass.FaceService/requirements-test.txt
```

In a separate terminal, start it on loopback with a test/development key held only in the process environment:

```powershell
$env:UNIPASS_FACE_SERVICE_KEY = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
Set-Location src/UniPass.FaceService
..\..\.venv\Scripts\python.exe -m waitress --listen=127.0.0.1:5001 --max-request-body-size=5242880 --call app:create_app
```

All routes require `X-UniPass-Service-Key`. Both POST routes also require a UUID `X-Correlation-ID`. The service uses `GET /health`, `POST /v1/enroll` and `POST /v1/verify`. Python tests run from the repository root with `.\.venv\Scripts\python.exe -m pytest src/UniPass.FaceService/tests -v`. Do not expose the development key or service port to an untrusted network.

## Approved scope

| Capability | Scope |
|---|---|
| Accounts and people | Authentication and recovery, role-based access control, student management, teacher management and credential deactivation. Five human roles: Student, Teacher, Administrator, Security Staff and Librarian. |
| Credentials and devices | Card registration, assignment, loss, suspension, replacement, history, reader and station management, C# RFID simulation and future hardware abstraction. |
| Attendance | Authorized face enrollment, actual Android camera capture, face verification, dual verification, class session management, roster views, exception review and audited corrections. |
| Campus services | RFID campus entry/exit, timetables and course assignments, leave, library catalog and circulation, visitor passes and check-in/out, complaints and status histories. Cafeteria is excluded throughout. |
| Interfaces | Student, teacher, administrator, security staff and librarian workspaces, and a separate station screen. |
| Operations | Notifications and preferences, descriptive attendance analytics, advisory prediction, reports and exports, offline event queue, idempotent synchronization, security and audit logs, and administrative configuration. |

## Classroom attendance in the prototype

Attendance activates automatically from the official timetable. The fixed window opens 30 minutes before class starts and closes 30 minutes after class starts. For a 9:00 AM class, the window is 8:30–9:30 AM. A successful in-window verification is `Present`, including after 9:00. The other statuses are `Absent`, `Late`, `On Leave` and `Pending Review`. The system assigns no automatic `Late` status. Approved leave gives `On Leave`. A teacher can cancel their own class before or after it takes place with a recorded reason. Cancelled sessions produce no absences.

Five distinct demo RFID card IDs map to five separate demo student identities. Only the department clerk’s Administrator account manages face enrollment. One dedicated Android smartphone in the classroom is the only attendance camera station. Personal devices support self-service only. Gate entry and exit use RFID alone.

The limit is five unsuccessful face-verification attempts per student and class session. The assigned teacher reviews the case after the fifth failure. The teacher can manually verify identity when verification is unavailable or unsuccessful, record a reason and mark attendance as manually verified. The system captures the teacher ID, date and timestamp in the audit log. Teachers can directly correct their own class records with a reason and preserved history. A repeat scan for already-marked attendance displays `Attendance already marked for this class.` An internet interruption produces a warning and cannot create an unverified attendance record.

Volunteers must explicitly agree before capture. Real student biometric use also requires university authorization and appropriate consent. The demonstration grants no university-wide deployment authorization. The approved target prototype requires encrypted templates, restricted access, minimized photographs, suspension on withdrawal and demo-data deletion; those controls are not implemented in this foundation checkpoint. Predictions remain advisory. Outstanding approvals are listed in [PROGRESS_REPORT.md](PROGRESS_REPORT.md).

The university SRS supplies the functional and non-functional acceptance requirements. The subsequent project brief controls the scope changes, including removal of FR-17 and its downstream references. The owner’s December technology decision controls this architecture.
