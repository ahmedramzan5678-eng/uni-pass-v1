# UniPass testing strategy

## Pre-hardware update · 14 December 2026

Use the guarded test instructions in [the local guide](../../LOCAL_STARTUP_GUIDE.md). The test-only controller lives in the test assembly and is installed only by SqlSandbox. The real API rejects legacy provisioning. Check both approved and rejected decisions, rollback injection, concurrent writes and actual HTTP/service readback. Run the three browser lanes sequentially to avoid the shared Vite project lock. Preserve prior failures alongside reruns.

---

Set `UNIPASS_TEST_SQL=1` before `dotnet test` for SQL Server acceptance. Fixtures create random `UniPassTest_<guid>` databases on local Express and remove only the databases they created. Without the flag, SQL-dependent tests are reported as skipped. The suite exercises a populated upgrade interrupted before commit and retried twice, clean migration, real constraints and stale rowversion writes. See [PROGRESS_REPORT.md](../../PROGRESS_REPORT.md) for tested versions and limits. The cases below define the full testing strategy.

## Reproduce Stage 4

Read the [verification report](STAGE4_REPORT.md) and [coverage matrix](STAGE4_MATRIX.md) for the observations as of 13 December 2026. The older planned cases below remain a reference for full institutional acceptance. The status matrix governs which parts have actually run.

Run from the repository root. Install the README prerequisites before running the suite. The existing Python environment is addressed explicitly. The autonomous SQL tests only accept generated local Express catalogs. Keep port 5186 free. The browser test launches its own temporary Kestrel and Waitress ports and headless Chrome. Never terminate another process to clear a port. Check the port and test database names again afterward.

~~~powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:UNIPASS_TEST_SQL = "1"
$env:UNIPASS_TEST_LIVE = "1"
$env:UNIPASS_TEST_MANIFEST = Join-Path $PWD 'TestResults/catalogs'
dotnet restore
dotnet build ".\UniPass.slnx" --no-restore
dotnet test ".\tests\UniPass.Tests\UniPass.Tests.csproj" --logger "console;verbosity=normal"
dotnet test ".\tests\UniPass.Tests\UniPass.Tests.csproj" --no-build --filter "FullyQualifiedName~LiveApiTests.DevelopmentLoopbackRunsAgainstDisposableSql" --logger "console;verbosity=normal"
.\.venv\Scripts\python.exe -m unittest discover -s ".\src\UniPass.FaceService\tests" -p "test_*.py" -v
.\.venv\Scripts\python.exe -m pytest src/UniPass.FaceService/tests -v
~~~

Run with detailed console verbosity and filter FullyQualifiedName~AttendanceIntegrationTests for timings. Do not publish raw logs. The optional manifest directory records lifecycle evidence for each generated database. A test failure between creation and cleanup warrants checking the individual catalog and ownership. Never use a wildcard drop.

AttendanceSafetyTests uses deterministic service outcomes for timing races, denial and notification faults. FaceContractTests uses a controlled HTTP handler for protocol errors and timeout. AttendanceIntegrationTests uses real Waitress, models and SQL. StationBrowserTests uses a synthetic canvas camera stream in a mobile viewport. Offline, failed transport and HTTP timeout scenarios are injected before an actual browser upload to the API. The focused run also exercises expired scans, loading state, invalid receipts, navigation and transport policy. The SQL suite injects a failure just before commit, discards a receipt after commit and checks the authoritative roster. No physical camera, gate or reader is exercised.

## Reproducing Stage 3 acceptance

Run the README build commands with both UNIPASS_TEST_SQL and UNIPASS_TEST_LIVE set to 1. Windows integrated authentication needs create and cleanup rights on local SQL Express. Release port 5186 first. A pass with skipped SQL cases is insufficient for either stage gate.

- FoundationTests, ApiContractTests and SqlFoundationTests cover process startup, unreachable SQL, anonymous health, DTO validation, redacted errors, cancellation, fresh and populated migration paths, interrupted transaction recovery, seed conflicts, real check constraints and SQL rowversion conflicts.
- IdentitySchemaTests executes the idempotent Identity SQL twice after a populated FoundationAudit upgrade. It verifies history, table and FK counts, person constraints and the five role rows.
- SessionTests drives real Identity cookies, anti-forgery, a test clock for expiry, logout replay, lockout, operator-issued recovery, password and stamp invalidation, restart persistence, role removal and deactivation. No authentication handler is replaced.
- AuthorizationTests exercises both directions for two students and two teachers, all five roles, direct URL, body and query overrides, cross-owner device access, a concurrent credential race, rotation, invalid credentials and revocation.
- LiveApiTests starts a separate Development Kestrel process on loopback against a fresh disposable database. It exercises login, current user, account provisioning and logout and shuts down that process. Shared-database smoke checks are read-only.
- The private Python tests use Flask’s test client, mocks for selected failures and real YuNet/SFace inference with the supplied synthetic fixture. Same-image comparison cannot establish accuracy. The live Waitress smoke check is separate.

The sections below retain the original roadmap acceptance plan. The current tested interpreter is CPython 3.14.7. Real Android capture, a C# face client and hardware acceptance remain outside this checkpoint.

## Integrated compatibility checks

1. Restore locked dependencies for net10.0 with SDK 10.0.405 or its reviewed servicing successor. Verify the runtime, Microsoft packages, SQL client, local EF tool and Identity use compatible versions. Build the solution with the chosen supported editor/CLI and inspect dependency advisories.
2. Connect using the SQL Server provider to the designated Express instance. Create a disposable test database, apply initial and upgrade migrations, inspect level 170, and confirm filtered unique indexes, rowversion, FK checks, transaction rollback and idempotent retries. Capture actual server edition/build.
3. Resolve Python dependencies in a clean standard 64-bit CPython 3.13 environment, check package consistency, record wheels/hashes, import OpenCV and NumPy, and load both ONNX files. Start the private API, authenticate a C# round trip and test incorrect model and payload versions. Use approved inputs for biometric evaluation.
4. Serve the application over trusted HTTPS, confirm local Bootstrap assets load without internet, record actual Android/Chrome versions, capture using the dedicated front camera and release it. Verify denial from an ordinary student session.
5. Capture exact versions, commands or reproducible steps, expected/actual outcomes, logs stripped of sensitive data and outstanding failures. A successful restore cannot substitute for a migration, camera capture or similarity evaluation.

## Requirements to acceptance cases

| Area and SRS trace | Exercise | Observe |
|---|---|---|
| Identity and scopes · FR-01–04, 18–20, 33, 35 | Five logins, recovery, deactivation, cross-student access, unassigned teacher, unauthorized exports and device enrollment. | Direct API, UI, report and export obey the same record/field policy. Changes propagate across modules. |
| RFID and access · FR-05, 06, 12, 13 | Valid, unknown, inactive, lost, suspended and replaced card; duplicate event and repeated physical presentation; reader failure and mispaired station. Gate entry/exit anomalies. | Each event has one business effect, traceable reason and registered provider mode. DEMO MODE remains visible downstream. Gate events create zero class attendance records. |
| Enrollment and station · FR-07, 08 | Restricted enrollment, consent/withdrawal, reference replacement/deletion, denied camera, no front camera, dim capture, multiple/no face, service outage and expired authorization. | Authorized enrollment only. Stop streams. Check deletion behavior and absence of raw images/templates in logs, caches and exports. |
| Verification quality · NFR-07–09 | After approval, use consented participants, the actual phone, multiple lighting conditions, angles and representative circumstances. Separate calibration and evaluation samples. | Report genuine/impostor comparison counts, false accepts/rejects, failure to capture, latency, threshold and uncertainty. Report subgroup results only when authorized and supportable. Evaluate presentation attacks separately if liveness is enabled. |
| Attendance and exceptions · FR-09–11, 32 | Matching capture, borrowed card, remote session, wrong/expired challenge, repeated response, enrollment replaced mid-attempt, class cancellation, correction and simultaneous scans. | One eligible student/session result, zero automatic records for disallowed attempts. Review shows old/new values, actor, time, reason and source. Timeouts are distinguishable from mismatches. |
| Campus services · FR-14–16, 20, 21, 25, 26, 36 | Competing loans/returns, overdue reminder, timetable overlap, approved leave, expired or revoked visitor pass, confidential complaint and policy update. | Consistent resource state and scoped history. Preserve earlier policy versions. Exercise create, read, update, deactivation and invalid transitions. |
| Reporting and communications · FR-19, 22–24, 29, 34 | Compare roster/dashboard/CSV/PDF under identical filters; cancel a session; test optional preferences, mandatory notices, failed delivery and read acknowledgement. | Reconciled counts, scoped exports, no biometric material and persisting delivery intent. |
| Prediction · FR-24 and NFR-18, 21 | With approved de-identified history, define outcome period and threshold, compare baseline, separate later held-out records, check leakage and label quality. Exercise insufficient-data state. | Precision, recall, F1 and confusion matrix with counts. No change to official attendance, penalties or access. Synthetic fixtures test workflow only. |
| Offline, reliability and audit · FR-27, 28, 30, 31 | Disconnect before/after commit, restart worker, deliver duplicates and conflicting payloads, restore backup and replay a queue. | Only acknowledged records appear as confirmed. Pending/failed/conflicting events remain visible. Every sensitive action is traceable. Recovery preserves committed decisions. |
| Quality · NFR-01–06, 10–17, 19–22 | Measure agreed load, denial behavior, timeouts, backup/restore, keyboard/focus, contrast, scaling and touch targets. Test frontend on supported staff/student devices. | Preserve SRS proposed target of at least 95% of routine profile, timetable and attendance queries within two seconds at agreed load. Measure inference and complete scan-to-reset throughput separately. Record outages, usability feedback and unresolved limitations. |

### Test data and reporting

Use synthetic profiles, cards, schedules and service events for repeatable development. The intended demo has five distinct RFID card IDs and five separate student identities. Real faces require explicit volunteer agreement before capture. Real student biometrics also require university authorization and appropriate consent. The UCI academic-outcome dataset in the SRS is supplementary. Campus-risk evaluation requires appropriate institutional attendance data. Exclude biometric inputs from prediction.

Use a real SQL Server instance for persistence and concurrency acceptance. Reserve mocks for isolated error paths and mark simulated outcomes in results. For each execution record the requirement ID, environment/build, fixture type, preconditions, steps, expected and observed results, evidence pointer, pass/fail/blocked status, defect and retest. A proposed target, unrun case or synthetic match cannot be reported as a measured hardware or biometric result. FR-17 and cafeteria-specific branches are outside the approved scope.

## Planned policy acceptance cases

| Case | Required observation |
|---|---|
| Automatic timetable and fixed window | Use a 9:00 AM class with no teacher login or manual opening. Verify opening at 8:30 AM and closing at 9:30 AM. Test immediately before opening, inside the window both before and after 9:00, and immediately after closure. An eligible 9:20 verification produces Present. Confirm no configuration screen/API alters the offsets. Record the exact boundary convention when finalized. |
| Status and repeat scan | Exercise Present, Absent, Late, On Leave and Pending Review as the allowed vocabulary. Confirm no automatic Late assignment. Scan a student already marked, including two concurrent submissions. One official row exists and the repeat scan displays exactly `Attendance already marked for this class.` |
| Cancellation and leave | Assigned teacher cancels before class and retrospectively, with reason. Reject missing reason or an unrelated teacher. Cancelled sessions contribute no effective absences; an earlier absence remains only as audited history. Approved leave yields On Leave and suppresses absence in the roster, reports and exports. |
| Failure count and teacher review | Submit four distinct unsuccessful face attempts, refresh or rescan, then submit a fifth. Check logs for all failures, Pending Review, assigned teacher routing, and suppression of a sixth automatic attempt. Replaying the same capture counts once. Exercise separate teacher approve and reject dispositions. |
| Manual verification and direct correction | Exercise camera unavailable and unsuccessful match before five failures. The teacher personally checks identity and supplies a reason. Verify manual provenance, teacher ID, date/timestamp and audit record. Check that the teacher can directly correct their own class only, that blank reasons are rejected, and that original and changed values remain visible to authorized reviewers. |
| Five-card mapping and clerk access | Pair five distinct demo cards with five distinct students, then attempt a second active student assignment to the same card. Verify it is rejected. Only the department clerk’s Administrator account can enroll at registration or later, or suspend/deactivate. Confirm even the clerk cannot view or download the raw template. |
| Camera and biometric purpose | Complete capture on the single dedicated classroom Android phone and deny a student’s personal phone. Check that a gate RFID event neither activates a camera nor calls the verifier. |
| Withdrawal and disposal | With approved volunteers, document explicit agreement. Withdraw while a challenge is pending, verify immediate suspension and deny the in-flight match at commit. Exercise demo-data deletion. Verify encrypted templates at rest, no unnecessary raw photographs, restricted access and enrollment/suspension/verification/deletion audit events. |
| Internet interruption | Disconnect before a verification completes and after commit but before acknowledgement. Show an internet connection warning. Create no unverified row. On reconnect distinguish an existing committed receipt from an interrupted attempt. |

These are acceptance criteria for later execution. Documentation review provides no evidence of a passing biometric, hardware or application test.
