> Historical checkpoint for 12 December 2026. The [Stage 4 report](docs/Testing/STAGE4_REPORT.md) and [test matrix](docs/Testing/STAGE4_MATRIX.md) supersede the implementation status and next steps below.

# UniPass · Stage 2 and Stage 3 acceptance report

12 December 2026 · Windows x64 · Local SQL Server Express

## A. Executive summary

**Both stages passed.** The existing project now has a verified API and database foundation, ASP.NET Core Identity sessions, five scoped human roles and separate device authentication. The final regression passed 27 .NET cases and 28 Python cases, with no failures or skips. The approved database upgrade was applied after a checksum backup and a separate restore rehearsal. The shared database has all five role definitions and no users, devices or synthetic fixtures.

The backend is ready for the next development stage. Phase 4 has not started. This acceptance covers the development environment and the specified foundation and access controls.

## B. Initial audit

| Starting condition | Resolution |
|---|---|
| No Git metadata. Direct inventory contained 44 files | Preserved relative paths, sizes and SHA-256 values. Excluded the nested archive, virtual environment, caches and generated build output |
| Controller health probes, academic and RFID entities, EF context, eight-table migration and four .NET tests | Retained the original migration and all original tests. Checked model snapshot, SQL constraints, failure handling and live readiness |
| Shared SQL was online with one migration and seven FKs. A SQL fixture explicitly required the shared database | Changed the fixture to refuse shared targets. SQL tests create uniquely named databases on local Express and clean up only what they create |
| DTO validation, centralized errors, audit storage and seeding were absent | Added typed contracts, mapping, safe HTTP errors and transactional audited seed data |
| The role vocabulary had no authentication, resource checks or device trust | Added the Identity stores and protected API after the Stage 2 gate |
| Private Flask service, 15 Python tests, two models, one supplied synthetic image | Matched both local model hashes, tightened request and error handling and added real model, authentication and failure tests |

## C. Architecture

One controller-based ASP.NET Core application owns business decisions. Scoped C# services use EF Core against SQL Server. Narrow DTOs select allowed input and output fields explicitly. Identity and the original domain model share one database context. ASP.NET Core authorization checks claims, account eligibility and the relevant academic relationship. The independent loopback Python verifier has no database dependency or public C# route.

## D. Stage 2 implementation

- Added bounded offering queries, validation problem details, safe exception mapping, server trace IDs and cancellation preservation. Liveness avoids SQL. Readiness requires a reachable, migrated database.
- Added audit events for action, optional authenticated actor, target, UTC time and correlation ID. No request payload, credential, photo or feature column is recorded.
- Added an explicit Development-only seed command with five students, one teacher, two offerings, ten enrollments, two assignments and two dated sessions. The seed transaction refuses identifier collisions and leaves prior data unchanged on replay.
- Retained the computed class windows, assignment keys, delete restrictions, cancellation rules, filtered card index and SQL rowversion. Checked them on SQL Express.
- Hardened private verifier authentication, upload and image limits, vector validation, serialized model access, cache control, UUID handling and redacted failure responses. The local test image was used only in process for checks.
- Locked the .NET dependency graph and pinned the tested Python runtime packages. Verified the Bootstrap 5.3.9 distribution and recorded asset hashes in the repository progress log. No frontend was deployed.

**Stage 2 gate passed before Identity work.** The clean build produced zero warnings and errors, the snapshot matched, and 19 .NET and 28 Python tests passed. The gate included SQL rollback and retry. The later deployment rehearsal also demonstrated physical backup recovery.

## E. Stage 3 implementation

The first administrator can be provisioned only from an interactive operator console against an empty user store. Subsequent account creation is administrator-only. The server resolves active academic links by institutional identifier. It rejects overposting, invalid role names, missing people and duplicate person links. One account has one current role. Staff can change staff roles. Existing academic links cannot be reassigned via a role change. Deactivation denies access and invalidates sessions. Security Staff and Librarian have separate policies and self-service only.

Students can read their profile, enrollments and timetable. Teachers can read their own profile, assignments and session data. Administrators can provision and deactivate accounts, change staff roles and manage their own registered devices. No role provides universal access to another person’s academic records.

## F. Database changes

| Order | Migration | Forward and recovery implications |
|---|---|---|
| 1 | `20261211134249_InitialAcademicFoundation` | Existing baseline, eight academic and card tables with seven restrictive relationships. Reverse would delete this foundation |
| 2 | `20261212172508_FoundationAudit` | Adds AuditEvents and actor/time and target/time indexes. ActorId is nullable so an unauthenticated action has no fabricated operator. Reverse deletes the log |
| 3 | `20261212173001_IdentityAndDevices` | Adds AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetRoleClaims, AspNetUserClaims, AspNetUserLogins, AspNetUserTokens and TrustedDevices. Inserts five stable role rows. Reverse drops dependent tables before users and roles and loses credentials, links and device history |

All three history entries were verified on UniPassDevelopment with EF 10.0.16. The last two were added after explicit approval, checksum backup, separate restore and isolated verification. Only the five official role rows and the two EF history entries were inserted. No academic values changed. The restored rehearsal database was removed. The SQL-managed pre-upgrade backup remains in the local instance backup directory.

Accounts use GUIDs. Unique filtered indexes guard normalized username, email, StudentId and TeacherId. The person check permits at most one academic link. The service resolves an active institutional identifier for the corresponding role and rejects missing, mismatched or duplicate links. The FK restricts deletion. A unique UserId on AspNetUserRoles allows one current role. The role check limits names to the official five. Identity subordinate rows cascade within Identity only. The application deactivates accounts instead of deleting them. Login and token key components are limited to 128 characters. A device has a restrictive owner FK, unique active owner/name, type and timestamp checks, a 32-byte verifier and rowversion. A null RevokedUtc indicates current registration. Account and device identifiers in audits remain historical values.

Use separate runtime and migration principals. The runtime needs no DDL access. Restrict audit mutation privileges to inserts and permitted reads. ODBC sqlcmd requires `-I` for the filtered indexes and `-b` to stop after a SQL error. Validate all SET options before deployment. Never run the destructive Down methods on a populated database. After partial failure compare EF history and physical objects before retrying the reviewed idempotent scripts.

Both additive migrations were generated and reviewed in both directions. The initial migration files were unchanged. The current EF snapshot matches the runtime model. The combined idempotent script matched the three reviewed scripts after normalizing whitespace.

## G. API endpoints

All paths below start with `/api`. The server uses the current Identity principal and queries SQL for the relationship. Session responses contain account or authorized profile fields only. Successful reads and login return 200. Creation returns 201. Successful commands without a response model return an empty 200. Invalid input and antiforgery failures return 400, invalid credentials or sessions 401, denied roles or academic resources 403, hidden or missing administrative objects 404, duplicate or conflicting state 409, excessive sensitive requests 429 and database unavailability 503. Application errors include a trace ID. Health responses are intentionally minimal.

| Method and route | Scope and contract |
|---|---|
| GET `health/live`, `health/ready` | Public process and SQL migration readiness |
| GET `auth/csrf` | Anonymous or signed in. Keep the HttpOnly cookie and send requestToken as X-CSRF-TOKEN on browser writes. Refresh after authentication changes |
| POST `auth/login`, `auth/recover` | Anonymous with antiforgery. Email and password for login. Recovery takes email, single-use token and new password in password |
| GET `auth/me`, `auth/status` | All five roles, current account only |
| POST `auth/logout`, `auth/password` | Current account. Password change takes currentPassword and newPassword. Both operations invalidate all current sessions |
| GET `students/{id}`, `students/{id}/enrollments`, `students/{id}/timetable` | Student only, own active profile and linked course data |
| GET `teachers/{id}`, `teachers/{id}/assignments` | Teacher only, own active profile and assigned offerings |
| GET `teaching/offerings/{id}/sessions`, `teaching/sessions/{id}` | Teacher only. Require the caller’s assignment or session and scope returned rows to that teacher |
| GET `offerings?term=DEMO-V1&limit=25` | Administrator only. Term is required, limit 1–100 |
| POST `admin/accounts`, GET `admin/accounts/{id}` | Administrator only. Provision an existing verified academic identity by institutionalId, or a staff account without a person link. Only email, password, role and optional institutionalId are accepted |
| PUT `admin/accounts/{id}/role`, POST `admin/accounts/{id}/deactivate` | Administrator only. Change another active staff account’s role using role, or deactivate another account. No self-demotion, self-deactivation or relinking |
| POST `admin/devices`, GET `admin/devices/{id}`, POST `admin/devices/{id}/revoke` | Administrator only. Registration accepts name and type (Reader or Camera). The server sets the registering administrator as owner. Only that owner can inspect metadata or revoke |
| POST `devices/{id}/check-in` | Device only. No cookies. Send X-Device-Credential and replace the credential with the one returned on success. Invalid, unknown, replayed or revoked credentials fail |

Security Staff and Librarian each have a separate named role policy. Their current permissions are authenticated self-service only. No library, security, attendance or biometric operations are exposed. Administrator is excluded from personal academic routes. A revoked device or a lost rotation response requires controlled new registration. This bearer credential proves possession only. It does not establish physical custody or attest hardware.

## H. Security review

Identity handles password hashing and reset tokens. Passwords require 12–128 characters including upper and lower case, a number, a non-alphanumeric character and five distinct characters. Five failed attempts trigger a 15-minute lockout. Login errors are generic. The private operator verifies identity separately and supplies a one-use 15-minute recovery code. No ordinary API response discloses the reset token. Logout, password changes, role changes, recovery issuance and deactivation invalidate existing sessions. The principal check also rejects linked inactive people and incompatible roles.

Cookies use HttpOnly and SameSite Strict with Secure on HTTPS. The session lifetime is a fixed 30 minutes. Cleartext authentication is restricted to Development loopback. Browser writes require antiforgery, including login and recovery. The machine check-in rejects cookies. Registration and each successful check-in return a fresh 256-bit random credential. Only a SHA-256 verifier is persisted. A rowversion conflict prevents two simultaneous requests from consuming the same credential. Changing a responsible administrator’s role or deactivating that account revokes its devices. Sensitive endpoints share a 60-request per minute limit per remote IP.

The design follows Microsoft’s [Identity configuration](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0), [antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0) and [resource authorization](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resourcebased?view=aspnetcore-10.0) guidance. Verification used real cookies, antiforgery checks and SQL stores.

## I. Test results

| Run | Total | Passed | Failed | Skipped | Blocked |
|---|---:|---:|---:|---:|---:|
| Pre-change .NET | 4 | 4 | 0 | 0 | 0 |
| Pre-change Python | 15 | 15 | 0 | 0 | 0 |
| Independent Stage 2 .NET gate | 19 | 19 | 0 | 0 | 0 |
| Independent Stage 2 Python gate | 28 | 28 | 0 | 0 | 0 |
| Final full .NET suite | 27 | 27 | 0 | 0 | 0 |
| Final full Python suite | 28 | 28 | 0 | 0 | 0 |

The final totals include the foundation cases. Each row represents one completed run. The .NET tests include parameterized cases and multi-request scenarios. No coverage percentage was measured.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:UNIPASS_TEST_SQL = '1'
$env:UNIPASS_TEST_LIVE = '1'
dotnet tool restore
dotnet restore UniPass.slnx --locked-mode
dotnet restore UniPass.slnx
dotnet build UniPass.slnx --no-restore
dotnet test UniPass.slnx --no-build
.\.venv\Scripts\python.exe -m pytest src/UniPass.FaceService/tests -v
dotnet ef --version
dotnet ef migrations list --project src/UniPass.Api --startup-project src/UniPass.Api
dotnet ef migrations has-pending-model-changes --project src/UniPass.Api --startup-project src/UniPass.Api
dotnet ef migrations script --idempotent --project src/UniPass.Api --startup-project src/UniPass.Api -o foundation-review.sql
dotnet list UniPass.slnx package --vulnerable --include-transitive
```

The build passed with zero warnings and errors. SQL and live flags are necessary to reproduce the complete run. Keep port 5186 free. SQL fixtures use Windows authentication against local Express. An early environment test inherited Development and was fixed by selecting the host environment before construction. The initial Identity run exposed a missing MVC antiforgery filter registration. Registering the MVC view services fixed the issue with antiforgery still enabled. All failed checks were rerun.

**Resolved environment.** Windows build 26300 x64, SDK 10.0.405, ASP.NET Core and .NET 10.0.16, EF Core runtime, SQL Server provider, Design, Identity EF stores, TestHost and local EF CLI 10.0.16, SqlClient 6.1.8, Test SDK 17.14.1, xUnit 2.9.3 and VS adapter 3.1.4. SQL Server 2025 Express 17.0.1165.4, level 170. The existing Python 3.14.7 environment ran Flask 3.1.3, Waitress 3.0.2, OpenCV headless 4.13.0.92, NumPy 2.5.5 and pytest 9.2.0. NuGet including transitives and pip-audit on the installed package inventory reported no known vulnerabilities from available sources. pip check found no broken requirements.

## J. Verification evidence

**SQL Express.** Fresh and populated paths passed, including a simulated interruption before commit, repeated upgrades, uniqueness, foreign keys, invalid check constraints, active card filtering, rollback, stale rowversion rejection, audit evidence, seed replay and collision refusal. Identity persisted across application restart. SQL rejected invalid person links and duplicate links. The direct HTTP matrix covered all five roles, both directions for two students and two teachers, URL, query and body tampering, unauthorized management, invalid sessions, password and lockout changes, and cross-owner, unknown, invalid, repeated, concurrent and revoked device credentials.

**Backup and shared deployment.** SQL Server created a copy-only backup with checksums at `C:\Program Files\Microsoft SQL Server\MSSQL17.SQLEXPRESS\MSSQL\Backup\UniPassDevelopment_PreAccess_1822f87d6eb74cb6abc26b4b93d8904d.bak`. RESTORE VERIFYONLY passed. An independent restore with new file names passed DBCC CHECKDB and matched baseline history, constraints and table counts. The first rehearsal rolled back the Identity transaction because the ODBC client disabled QUOTED_IDENTIFIER. After confirming the audit migration alone had committed, rerunning the unchanged scripts with `sqlcmd -I -b` succeeded. The backup was reverified and script hashes and baseline rechecked before the authorized shared upgrade. DBCC CHECKDB passed afterward. The final schema has 17 application tables, 16 trusted foreign keys, eight enabled check constraints and 13 unique non-primary indexes. The original eight tables each had zero rows before and after. Five role definitions were inserted. No accounts, devices, audit fixtures or academic demo rows were created on the shared database. A post-deployment repeat of the full suite passed all 55 cases. A final SQL query found zero remaining test databases, zero shared users, devices or audit events and exactly five shared roles.

**HTTP.** A real Kestrel process on 127.0.0.1:5186 ran login, current-account, administrative creation, logout and rejection after logout against an isolated catalog. After migration, `dotnet run --project .\src\UniPass.Api --urls http://127.0.0.1:5186` in Development and Invoke-RestMethod checks against the shared configuration returned 200 alive and 200 ready. Anonymous current-user access returned 401. Temporary servers were stopped. TestServer covered the broader role and antiforgery matrix. Expiry used a controlled cookie clock. The unavailable-database case used an intentionally unreachable endpoint. No in-memory provider substituted for SQL.

**FaceService.** Flask route tests include real ONNX inference and mocked errors. A separate live Waitress loopback process returned 401 without a key, 200 on authenticated health, 200 on extraction and 200 on comparison with matching correlation. A comparison of the same supplied fixture cannot establish biometric accuracy.

## K. Change inventory

38 files created, 19 modified, 25 unchanged and none removed. The delivered UniPass-file-inventory.csv retains every inventoried path and both hashes where applicable.

- New API files include the Application services, Contracts, ApiErrors, AccessSetup, AcademicHandler, five controllers, access and audit domain models, two EF configuration classes and both migrations with designers.
- Updated Program, appsettings logging, the API project, HealthController, UniPassDbContext, the model snapshot, Python factory, routes, authentication and dependency pins. Added NuGet lock files, the Python test requirements and factory tests.
- Added SQL sandbox, browser test client, foundation and contract checks, Identity schema, session, authorization and live-process tests. Updated the test project and SQL fixture guard.
- Updated README, PROGRESS_REPORT, DEVELOPMENT_ROADMAP, TESTING_STRATEGY, DATABASE_ARCHITECTURE, SYSTEM_ARCHITECTURE and TECHNICAL_DECISIONS. The existing source archive remains an old checkpoint.

## L. Limits and operator actions

- Shared deployment was restricted to the two approved migrations. There is no first administrator yet. An authorized operator can run `dotnet run --project src/UniPass.Api -- --bootstrap-admin` from a private terminal after confirming the database. The interactive prompt itself was not automated. Its creation service was tested on isolated databases.
- Recovery requires a trusted operator and out-of-band identity verification. The operator runs `--issue-recovery` under the same application key ring. There is no email service. Protect the operator console and avoid recording credentials. Production HTTPS certificates, least-privilege SQL grants, key custody and backup retention require deployment-specific configuration. The backup above is local to the SQL Server host.
- The single-role and permanent person-link rules are implementation decisions. Cross-role account conversion, self-deactivation and academic relinking are deliberately unavailable. Lost device rotation responses require revocation and a new registration. Rate limits may need tuning for a shared campus network.
- Python remains standalone. Upstream model licensing and independent provenance checks, physical hardware, campus load, liveness and biometric accuracy remain unverified. There is no C# biometric workflow, attendance capture or Phase 4 implementation.

## M. Acceptance

**STAGE 2 COMPLETE** · **STAGE 3 COMPLETE** · **OVERALL COMPLETE** for the requested two stages.

---

## Historical evidence

The following dated entries preserve earlier observations and decisions. The report above supersedes the historical environment, blockers and status statements. The pre-change checklist records the state before implementation.

# UniPass progress report

## Pre-hardware update · 14 December 2026

See [pre-hardware progress](PRE_HARDWARE_PROGRESS.md), [the current report](PRE_HARDWARE_COMPLETION_REPORT.md) and the traceability matrix in docs/Testing. Earlier stage evidence and counts below are historical. The protected catalog remains at four migrations. The isolated test catalog has six.

---
## 11 December 2026 · Stage 2 foundation checkpoint

| Item | Status | Evidence |
|---|---|---|
| Architecture and prototype rules | Documentation revised | All seven documents align the prior C#/SQL Server architecture with the owner’s finalized attendance, volunteer, clerk and teacher decisions. |
| Published compatibility | Reviewed | Microsoft’s download, compatibility and NuGet records, Bootstrap distribution, Python package metadata, OpenCV model documentation and browser camera requirements are linked in the decisions register. |
| Workspace inventory | Observed, read-only | .NET SDK 10.0.404 and ASP.NET Core/.NET runtimes 10.0.15 are present. Windows reports SQL Server 2025 Express and Standard Developer services running with installed patch level 17.0.1155.3. VS Code is discoverable. The Windows Python launcher reports no registered interpreter. These observations apply to this workspace, not automatically to the university laptop. |
| Proposed development baseline | Recommended | SDK 10.0.405 / runtime 10.0.16, EF Core 10.0.16 and one SQL Server 2025 Express database. Python 3.13 x64 with a private OpenCV evaluation service. Version selection, sources and follow-up checks are in the decisions register. |
| API and database foundation | Implemented, partially verified | Solution, API, SQL Server provider, eight-table EF model and first migration created. Windows SQL authentication and pinned online restore remain blocked here. |
| Test execution | Four automated cases passed in isolated compatibility build | Official-patch build, live SQL migration, successful readiness, camera, biometric accuracy, throughput and recovery tests have not passed an execution gate. See evidence below. |
| Physical RFID integration | Future hardware | Reader model, protocol and actual hardware behavior await selection and device testing. The simulator is planned in C#. |

### Decisions recorded

| Area | Finalized for the prototype |
|---|---|
| Timetable and status | Automatic activation. Fixed opening 30 minutes before class start and closure 30 minutes after it. In-window success gives Present. Late has no automatic assignment. Approved leave gives On Leave. Cancelled classes produce no absences. |
| Teacher authority | Assigned teachers cancel before or after class with a reason, review five unsuccessful attempts, approve or reject, and directly correct their own class with a reason and retained original history. For unavailable or unsuccessful verification, a teacher personally checks identity; the manual route logs reason, teacher ID, date/timestamp and manual provenance. |
| Demonstration | Five unique simulated card IDs, five separate demo students, one dedicated classroom Android camera station and clerk-only enrollment through the department clerk’s Administrator account. Campus gate access uses RFID alone. |
| Biometric safeguards | Obtain explicit volunteer agreement, encrypt and restrict templates, minimize raw photos, support immediate suspension on withdrawal and demo-data deletion, and audit lifecycle events. The clerk can manage status but cannot retrieve raw templates. The six discussion preferences and their prototype dispositions appear in [TECHNICAL_DECISIONS.md](docs/Architecture/TECHNICAL_DECISIONS.md). |
| Connectivity and repeats | An outage produces an internet connection warning without unverified attendance. One official record per student/session. Additional scans of marked attendance display `Attendance already marked for this class.` |

### Remaining decisions and approvals

| Decision owner | Status | Decision needed and effect |
|---|---|---|
| Academic administration and department | PENDING | Confirm roster edge cases, teacher card use outside student attendance, status following a rejected review, and handling of any existing Present/manual record when a class is retrospectively cancelled or overlapping leave is approved. Confirm the exact closing-instant convention and treatment of technical failures in the attempt counter. The fixed window, cancellation authority, On Leave, manual procedure and five-failure escalation are settled. |
| University biometric/data authority | PENDING | Obtain required authorization and appropriate consent before using real student biometric data. Five explicitly agreeing volunteers are intended for the demonstration only. Formal wider deployment approval, detailed retention periods, backup deletion and institutional oversight remain open. |
| Supervisor and biometric evaluation owner | PENDING | Approve participant/evaluation protocol, usability and error criteria, threshold, tested model versions and any liveness requirement. Required before claiming operational biometric performance. |
| University IT and station custodian | PENDING | Confirm phone/Chrome, physical custody, device enrollment and key portability tests, trusted HTTPS, network path, load, recovery objectives, backup schedule, supported browser versions and approved offline event types. |
| Service owners | PENDING | Confirm library loan and reminder rules, visitor authorization/retention, complaint confidentiality, notification policy, exports and audit retention. |
| Data owner and academic supervisor | PENDING | Approve prediction dataset, target, horizon, access, evaluation criteria and explanation. Advisory-only output or clearly unavailable state. |
| Project owner | START PROJECT received | Stage 2 engineering is authorized. Significant architecture changes still require approval. Institutional/biometric authorization remains separate. |

### Foundation evidence

| Check executed | Observed result |
|---|---|
| Baseline inspection | Confirmed archive version 1 and all seven document contents against the workspace copy before scaffolding. |
| Fresh environment inventory | Windows x64. SDK 10.0.404, ASP.NET Core 10.0.15, VS Code, sqlcmd, EF CLI 10.0.0, and running SQL Server 2025 Express build 17.0.1155.3. Python launcher reported no registered interpreter. No Android phone or face data was used. |
| API shell restore and compilation | Passed using the installed SDK and framework. Zero compiler warnings and errors. |
| Approved dependency restore | NuGet socket access denied. Offline restore returned NU1102 for EF SQL Server and Design 10.0.16. Cache contains 10.0.0. No production dependency downgrade was made. |
| Isolated integrated build | Source compiled with EF Core provider and Design 10.0.0, CLI 10.0.0 and TestHost 10.0.15. Zero compiler warnings and errors. Local offline validation did not check online package advisories. |
| HTTP tests through ASP.NET Core TestServer | GET live returned 200 with alive. Against an intentionally unavailable database GET ready returned 503 with database_unavailable. These are HTTP pipeline checks, with no claim of physical network/device testing. |
| Schema and vocabulary tests | Provider-generated SQL contained both 30-minute computed offsets, cancellation guard, teaching-assignment FK and filtered index. Migration snapshot matched the model in the compatibility build. Status and role vocabulary and exact duplicate message matched the baseline. Four total passing cases including both HTTP tests. |
| Migration generation | Generated InitialAcademicFoundation, its designer and model snapshot. Generated an idempotent SQL script and inspected eight application tables plus EF history. Runtime SQL constraint behavior still needs the supplied live transaction test. |
| Real SQL connection | sqlcmd reached an encryption/security-package error. A separate Windows-integrated client reported failure to generate an SSPI context. EF migrations list identified the local migration but could not query deployment status. No migration applied, data seeded or existing database altered. |

**Next gate.** Restore on a NuGet-enabled host or approved offline feed, run the tests using the pinned packages, connect using the intended Windows identity and trusted SQL certificate, then apply only to a fresh authorized development database. Run the rollback-only SQL acceptance case and confirm successful API readiness before building the next module. No project-stack decision is required.

---

## Follow-up audit and execution · 11 December 2026

### Repository and implementation audit

The workspace directory has no `.git` metadata, so `git status` and `git diff` cannot establish which files changed in earlier work. The present source tree was inspected directly. It contains one .NET API project, one C# test project, a separate Python FaceService, one EF migration, two ONNX model files and the project documents.

| Area | Status | Evidence and remaining work |
|---|---|---|
| .NET foundation | COMPLETE for current documented checkpoint | `Program.cs`, SQL Server DbContext, academic entities, health controller and initial migration exist. Restore, build and four C# tests passed in this run. |
| Database migration chain | COMPLETE as source; live database state NEEDS VERIFICATION | EF lists only `20261211134249_InitialAcademicFoundation`; its verbose listing reports that applied/pending status could not be determined because database access failed. `has-pending-model-changes` reports no drift; idempotent script generated (8,629 bytes). The migration was not applied in this run. |
| SQL Server readiness | BLOCKED | Live `/api/health/ready` returned 503. `sqlcmd` failed before query execution with “No credentials are available in the security package” and an encryption client error. No migration or data operation was performed. |
| Python FaceService | PARTIALLY COMPLETE | Authenticated `/v1/enroll` and `/v1/verify`, constant-time service-key comparison, bounded upload and model-backed feature extraction exist. Python tests and real local HTTP smoke checks passed. Error and model-failure coverage remains limited. |
| C# ↔ Python integration | NOT IMPLEMENTED | No typed client, C# enrollment/verification endpoint, service-key configuration, biometric persistence, encryption, audit entities or end-to-end test exists. The Python service is not part of the solution and the API has no route to it. |
| Authentication/authorization | NOT IMPLEMENTED in the API | No user authentication, role/resource authorization or station authorization is present. Public biometric endpoints must not be added until a real authorization design is implemented. |
| Attendance transaction workflow | NOT IMPLEMENTED; later roadmap phases | Current Stage 2 documentation identifies the present deliverable as the API/database foundation and places biometric capture and attendance transactions in subsequent phases. No attendance controller or transaction entity exists. |
| Git provenance | NEEDS VERIFICATION | `.git` is absent in the workspace; this limits change-history attribution but does not prevent direct source inspection. |

### Commands and observed results

| Check | Result |
|---|---|
| `dotnet tool restore` | PASSED; restored local `dotnet-ef` 10.0.16. |
| `dotnet restore UniPass.slnx` | PASSED after running with access to the user NuGet configuration. |
| `dotnet build UniPass.slnx --no-restore` | PASSED; 0 warnings, 0 errors. |
| `dotnet test UniPass.slnx --no-build` | PASSED; 4 passed, 0 failed, 0 skipped. These are foundation tests, not integration or DB tests. |
| `python -m pip install -r src/UniPass.FaceService/requirements.txt` | PASSED; pinned dependencies were already installed in the existing Python 3.14.7 virtual environment. |
| `python -m pytest src/UniPass.FaceService/tests -v` | PASSED; 15 passed. |
| EF migration list | PASSED; one migration listed. |
| `dotnet ef migrations has-pending-model-changes` | PASSED; no model changes since migration. |
| `dotnet ef migrations script --idempotent` | PASSED; generated SQL review script; it was not applied. |
| Actual .NET API `GET /api/health/live` | PASSED; HTTP 200, `{"status":"alive"}`. |
| Actual .NET API `GET /api/health/ready` | BLOCKED by SQL connectivity; HTTP 503, `{"status":"database_unavailable"}`. |
| FaceService `GET /health` | PASSED; HTTP 200 and both models reported loaded. |
| Real FaceService enrollment with `test_face.jpg` | PASSED; HTTP 200, 128-element `sface-128-v1` response and matching correlation ID. The vector was kept in memory and not printed. |
| Real FaceService verification with same synthetic image | PASSED; HTTP 200, similarity 1.0 and matching correlation ID. This is a single-image smoke check, not an accuracy evaluation. |
| FaceService missing key / invalid correlation / invalid feature length | PASSED; HTTP 401 / 400 / 400 respectively. |
| Live SQL Server history/table query | BLOCKED before query execution by the local SQL client SSPI/encryption error. Database migration state and table contents were not verified. |
| C# → Python real HTTP integration | NOT RUN; there is no C# FaceService client or C# biometric endpoint to exercise. Direct Python HTTP checks do not count as this integration. |

### Security and packaging notes

The default SQL connection still targets the documented SQL Server Express instance and `UniPassDevelopment`, uses Windows integrated authentication and requires certificate validation (`TrustServerCertificate=False`). Runtime logs did not include captures or feature vectors. The FaceService test key was ephemeral and test-only. No database migration was applied. The source package ZIP `UniPass-Stage2-Source.zip` was opened and verified: 43 entries, all nine required project/model/test paths present, with no generated build/cache folders or local secret files. Model artifacts remain included because the service needs them.

**Current verdict: STAGE 2 PARTIALLY COMPLETE.** The documented API/database foundation and standalone Python model service are present and their executable tests pass. The user-requested secure C#-to-Python biometric workflow and live database readiness are not complete or verified, so the broader acceptance checklist is not met.

---

## SQL readiness follow-up · 11 December 2026

### Configuration and connection result

- The API originally had only `appsettings.json`; there was no `appsettings.Development.json`, no relevant process environment override, and no `ConnectionStrings:UniPass` user-secret key. The only listed user-secret key was `FaceService:ApiKey` (value not displayed).
- The base `appsettings.json` retains encrypted transport with `TrustServerCertificate=False`. Added `appsettings.Development.json` for only the local `.\SQLEXPRESS` / `UniPassDevelopment` connection, with `Encrypt=True;TrustServerCertificate=True`. This allows the local Express certificate while retaining transport encryption; production's base setting remains strict.
- Started the API with `ASPNETCORE_ENVIRONMENT=Development`. The host confirmed Development, EF attempted to open database `UniPassDevelopment` on `.\SQLEXPRESS`, and the actual responses were `GET /api/health/live` HTTP 200 (`alive`) and `GET /api/health/ready` HTTP 503 (`database_unavailable`).
- Therefore, certificate chain validation alone does **not** explain or resolve the current readiness failure: the Development connection with trust bypass enabled still fails. The earlier `sqlcmd` probe with certificate trust enabled (`-C`) failed with “No credentials are available in the security package” and an encryption client error. The available evidence points to a local integrated-authentication/SQL-client connectivity problem, but does not establish its precise root cause. No database query completed.
- No schema/data changes were made, and no migration was applied.

The original C# foundation suite was rerun after adding the Development configuration: `dotnet build UniPass.slnx --no-restore` passed with 0 warnings and 0 errors; `dotnet test UniPass.slnx --no-build` passed all 4 tests, 0 failed and 0 skipped. These tests include a simulated unavailable-database readiness case, not a successful SQL-backed readiness check.

### README and roadmap scope comparison

The README calls the current deliverable “Stage 2 · API and database foundation.” It describes broad approved product scope separately, and explicitly says identity, complete attendance, and biometric capture follow the roadmap. The roadmap's Phase 2 is narrower than later campus functionality and explicitly calls for EF migrations, DTOs, validation, error middleware, configuration, audit primitives and synthetic seed data. Its exit evidence requires a clean migration and upgrade against SQL Server Express plus relationship and rollback/recovery evidence.

Current source has the API/EF configuration, entities and initial migration, but no application request DTOs, validation workflow, general error middleware, audit primitives or synthetic seed process. A migration script was generated and reviewed, but neither a live migration nor rollback/recovery check could be verified because SQL access failed. Thus even the documented Phase 2 exit conditions are **not yet fully verified**. The roadmap's phases 3 onward (Identity, demo people/cards, camera, enrollment/verification, attendance workflow and other campus modules) are later milestones; they were not implemented as part of this SQL investigation. The README was clarified so planned biometric safeguards are not described as implemented features.

## 12 December 2026 · Pre-change audit

- [x] Inventory 44 source, model, fixture and document files with SHA-256. No Git worktree. Excluded build output, package environments, caches and the nested archive.
- [x] Inspect both projects, seven documents, Python app and tests, SQL fixture, configuration, manifest, designer, snapshot and initial migration. Both model hashes match the local manifest.
- [x] Verify SQL Express 17.0.1165.4 read-only. UniPassDevelopment online with InitialAcademicFoundation at 10.0.16, eight application tables and seven restrictive relationships. The original snapshot identifies its generating tool as 10.0.0.
- [x] Identify a dangerous test guard requiring the shared database, stale readiness notes and a README update command that could target it. Preserve strict certificate validation outside Development.
- [ ] Stage 2 needs request and response mapping, validation, safe centralized errors, persistent audit events, opt-in synthetic seeding and successful readiness coverage. Exercise real constraints, concurrency, populated upgrade and recovery on isolated SQL.
- [ ] Harden the standalone verifier against malformed vectors, oversized requests, exposed exception text and concurrent use of mutable models. Pin the actual environment and verify model loading. No public face route.
- [ ] Stage 3 has role names only. Add Identity, controlled provisioning, link integrity, password and session lifecycle, antiforgery, scoped policies, trusted devices, audits and direct HTTP denial tests after the foundation gate.
- [ ] Preserve the eight academic tables. Review additive SQL before isolated application. No shared schema or data changes without separate approval.

## 12 December 2026 · Stage 2 exit gate

**STAGE 2 COMPLETE** on isolated Express. Clean restore and build with SDK 10.0.405 and runtime 10.0.16, zero warnings and errors. EF Core, provider, Design, TestHost and CLI 10.0.16, SqlClient 6.1.8. No snapshot drift. Reviewed both migration directions and idempotent SQL before disposable application. Production keeps strict SQL trust. Shared database untouched, Audit pending.

19/19 .NET and 28/28 Python tests passed without skips. SQL Server Express 17.0.1165.4 level 170 accepted fresh and populated paths. Verified rollback before commit, idempotent retry, seven academic FKs, unique and check rejections, computed offsets, active card assignment, concurrency, ready/behind/unavailable, audit and safe repeat seeding. An initial test incorrectly set the environment after creating the host. Supplying the environment at creation fixed the test and confirmed Production refusal. Physical backup restoration is a later integrated acceptance item.

Python 3.14.7, Flask 3.1.3, Waitress 3.0.2, OpenCV headless 4.13.0.92, NumPy 2.5.5 and pytest 9.2.0 worked with both local models. pip check, pip-audit of installed application dependencies and NuGet transitive checks reported no known problems. Bootstrap 5.3.9 npm tarball verified against registry integrity. Pinned SHA384 for bootstrap.min.css is C843D9EE33FD4B440A8944349B78E3B0EE0FAE8216EF0BD1F605E423B24E19AD9756CC39DD891ED9BB1D9016E39A6897 and bootstrap.bundle.min.js is 5B23B15AF4F2AF541A30F7E23C94AFEFA891795B61A2B979B96945B593F22B4204074846CE8F72E41A7D9986A7AFC06E. No browser deployment, biometric accuracy or C# verifier integration is claimed.
