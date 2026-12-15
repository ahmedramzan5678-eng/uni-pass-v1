# UniPass · Stage 4 integration and verification

13 December 2026 · Local Windows x64 development environment

The supervised **DEMO MODE** pathway now runs from a simulated student card through a camera page, private Python comparison and one authorized attendance write in SQL Server. A student can see the result and in-app notice. The assigned teacher can correct it with an audited reason. Physical acceptance, manual review and wider campus workflows remain open. No separate Stage 5 work was started.

## 1. Repository cleanup and recovery

The supplied directory contained an API, an xUnit project and Python service with models, tests and documentation. It had no human-facing frontend project and no Git metadata. Git could not supply a working-tree diff or recover prior uncommitted edits. A file comparison to the prior handoff identified differences in both existing appsettings files. Both were kept byte-for-byte. No Git history was created, rewritten or removed.

Before editing, 82 primary project files were copied and SHA-256 verified under the chat workspace's private `work/Stage4-recovery` folder with `work/stage4-before.csv`. This recovery point contains configuration and is intentionally excluded from the handoff. The historical ZIP was retained separately and verified by hash. Restore individual originals after reviewing intervening edits. SQL recovery is separate.

### Before

~~~text
unipass/
  .config/    models/face/
  src/
    UniPass.Api/{Application,Contracts,Controllers,Data/Migrations,Domain,Middleware,Security}
    UniPass.FaceService/{app/services,tests/images}
  tests/{UniPass.Tests,sql}
  UniPass.slnx    global.json    NuGet.Config    .gitignore
  README.md    PROGRESS_REPORT.md    DEVELOPMENT_ROADMAP.md
  SYSTEM_ARCHITECTURE.md    TECHNICAL_DECISIONS.md
  DATABASE_ARCHITECTURE.md    TESTING_STRATEGY.md
  UniPass-Stage2-Source.zip
~~~

### After

~~~text
unipass/
  .config/    models/face/
  src/
    UniPass.Api/{Application,Contracts,Controllers,Data/Migrations,Domain,Infrastructure,
                 Middleware,Security,wwwroot}
    UniPass.FaceService/{app/services,tests/images}
  tests/{UniPass.Tests,browser,sql}
  docs/{API,Architecture,Database,Testing}
  archive/UniPass-Stage2-Source.zip
  UniPass.slnx    global.json    NuGet.Config    .gitignore
  README.md    PROGRESS_REPORT.md    DEVELOPMENT_ROADMAP.md
~~~

| Former root file | Destination |
|---|---|
| SYSTEM_ARCHITECTURE.md | docs/Architecture/SYSTEM_ARCHITECTURE.md |
| TECHNICAL_DECISIONS.md | docs/Architecture/TECHNICAL_DECISIONS.md |
| DATABASE_ARCHITECTURE.md | docs/Database/DATABASE_ARCHITECTURE.md |
| TESTING_STRATEGY.md | docs/Testing/TESTING_STRATEGY.md |
| UniPass-Stage2-Source.zip | archive/UniPass-Stage2-Source.zip |

**Deleted files — none.** All 83 original project items are accounted for, including the ZIP. There are 26 additions. The file-by-file ledger in `Stage4-inventory.csv` lists every retained, moved, updated and new project file with sizes and both available hashes. No obsolete source or redundant documentation was established as safe to remove. The archive preserves the old checkpoint separately from active code. The local virtual environment, build output and test caches were left in place. They regenerate and are outside the primary file comparison. No existing test, lockfile, model, solution reference or migration was removed. EF migrations stay beside the DbContext, Python tests stay with their service and the small same-origin frontend lives in the existing API. The solution built and focused tests passed after the moves.

## 2. Scope and implementation status

The current brief governs this integration. The repository had no local SRS. The matching UniPass document `finalSRSch1-4 change.docx` from the adjacent `unipasssss` folder was used for traceability alongside the repository decisions. Its historic FR-17 is excluded. The only roles remain Student, Teacher, Administrator, Security Staff and Librarian. The clerk is a configured Administrator identity. A reader and camera are devices. No extra human roles, prediction-based permissions or unrelated campus modules were added.

The scope labels below apply to the named capabilities. The repository matrix `docs/Testing/STAGE4_MATRIX.md` and exported `Stage4-matrix.csv` distinguish tested paths from the missing parts of each SRS requirement.

| Capability | Classification | Evidence and remaining scope |
|---|---|---|
| .NET, EF and SQL integration | Complete | Startup, migration, failure handling, recovery, relationships and concurrency tested for the implemented schema |
| Identity and access | Complete | Login, lockout, stamps, CSRF, cookies, operator-assisted recovery, roles, resource owners and rotating device credentials verified |
| Student and teacher records | Partially complete | Linked accounts and scoped reads work. Staff editing, search, assignment maintenance and coordinated offboarding remain |
| Timetable | Partially complete | Dated seed, assigned sessions and active window work. Schedule administration and session cancellation workflow remain |
| Student RFID simulator | Complete | Registration, unique assignments, release and reissue, inactive, suspended, lost and revoked paths, history, authorization and DEMO MODE checks |
| Physical RFID and teacher credentials | Blocked / Missing | Reader and adapter unavailable. Current demo handles students only |
| Private FaceService connection | Complete | Loopback-only Waitress, service authentication, versioned response and UUID checks, image validation and failure handling |
| Enrollment and biometric evaluation | Partially complete | Clerk consent, protected synthetic feature and withdrawal work. Operational consent, retention, liveness and threshold validation remain |
| Android station | Partially complete | Mobile-sized Chrome test exercised the integrated software. Physical Android acceptance is blocked |
| Attendance | Partially complete | Dual verification, one mark, views and teacher corrections work. Automatic absence handling, manual exception review and leave coupling remain |
| Notifications and audit | Partially complete | In-app attendance and retry, security and attendance events, correction history. General delivery, preferences, audit search and retention remain |
| Student app, staff dashboards and human sign-in UI | Missing | API authentication exists. The two station views are the only web client |
| Leave, library, visitor management, complaints, gates and security alerts | Missing | No end-to-end implementations to integrate |
| Analytics, risk prediction, exports and reports | Missing | No predictive or reporting pipeline. Decisions do not depend on predictions |
| Offline queue, synchronization, status and institution-wide configuration | Missing | Online-only warning and duplicate protection. No offline collection or replay |

### Decisions that affect acceptance

- The first demo class starts in the current UTC minute and the second is scheduled for the following day. The fixed window is inclusive 30 minutes before start and exclusive 30 minutes after start. Institutional confirmation of the exact closing instant remains open.
- Demo writes require Development, explicit opt-in, an isolated catalog, active linked demo people and credentials for a configured same-owner device pair. The station rejects human cookies. The client stores rotated device credentials only in memory. A lost response can require checking the roster and controlled device replacement.
- A scan creates a 90-second attempt. A rowversion claim precedes inference. C# revalidates the account, eligibility, devices, assignment, consent revision, class and expiry before committing in a serializable transaction. The database enforces one student and session pair. Python has no attendance writer. Five recorded mismatches stop automatic retries. Teacher routing and adjudication remain outstanding.
- Tests used the supplied synthetic image and an explicit fixture threshold of 0.95. No default production threshold is supplied. Raw photos are not stored in SQL. Protect the Data Protection key ring separately. A database backup alone cannot recover protected features without the keys. These tests establish neither biometric accuracy nor liveness. Model provenance and deployment rights remain outside the test evidence.

## 3. Test results

The baseline was rerun before Stage 4 changes. Both SQL and live flags were enabled. The previously reported totals were not carried over. Three additional regression scenarios were added after the first successful integrated suite.

| Runner or subset | Passed | Failed | Skipped | Interpretation |
|---|---:|---:|---:|---|
| Fresh baseline .NET | 27 | 0 | 0 | Earlier stages, including live loopback |
| Fresh baseline unittest | 15 | 0 | 0 | Python discovery command |
| Fresh baseline pytest | 28 | 0 | 0 | Broader Python collection including unittest |
| First integrated suite | 49 | 0 | 0 | Before extra transport, interrupted write and expiry coverage |
| Expanded run before timing fix | 51 | 1 | 0 | Protocol test reached short deadline first |
| Focused protocol and transport rerun | 12 | 0 | 0 | Includes separate delayed-handler case |
| Final .NET | **52** | **0** | **0** | Full test project, SQL and live enabled |
| SQL-backed subset | 30 | 0 | 0 | 30 distinct sandbox catalogs in final run including live and browser |
| Standalone live API rerun | 1 | 0 | 0 | Already counted inside full .NET, separately repeated on port 5186 |
| Browser subset | 1 | 0 | 0 | Chrome with Playwright, 24 individual checks in the focused pass |
| Security-focused .NET subset | 9 | 0 | 0 | Three session, two authorization, one production transport and throttling, three access and isolation tests |
| Final unittest | **20** | **0** | **0** | Discovery in src/UniPass.FaceService/tests |
| Final pytest | **33** | **0** | **0** | Includes the 20 unittest cases. Three subtests reported separately |
| Physical hardware | 0 | 0 | 0 | Two hardware scenarios blocked outside the test runners |

The runner ledger `Stage4-tests.csv` gives per-method counts with parameter values omitted. The final .NET suite took 2.6947 minutes, the filtered live rerun 30.8949 seconds, unittest 2.256 seconds and pytest 4.12 seconds.

The nine security cases count SessionTests, AuthorizationTests, ProductionDeniesCleartextAndThrottlesSensitiveRequests, ClerkOnlyEnrollmentNonOwnerAccessAndStudentDeactivation, UnassignedTeacherAndSecondStudentCannotSeeOrCorrect and StationRespectsTransportAndOptIn. Further security assertions overlap the protocol and integration tests. The 24 browser checks use desktop Chrome at 390 × 844 with a synthetic video stream. A real API process, private Waitress and SQL back the success path. Permission denial, missing camera, offline or aborted upload, 410, 504 and an incomplete receipt are controlled browser scenarios. Invalid credentials are submitted to the real API.

**Matrix** — 109 scenarios, including 74 PASS, 0 FAIL, 3 BLOCKED, 30 NOT IMPLEMENTED and 2 NOT TESTED. The separate categories include hardware, biometric evaluation and broader SRS items. They are not extra test-runner cases. No automated tests were skipped or deleted.

**Build and environment** — Restore succeeded. UniPass.Api and UniPass.Tests built with zero warnings and zero errors. Windows x64, .NET SDK 10.0.405, ASP.NET Core and EF 10.0.16, SQL Express 17.0.1165.4 at compatibility 170, Python 3.14.7, Flask 3.1.3, Waitress 3.0.2, OpenCV 4.13.0.92, NumPy 2.5.5, pytest 9.2.0, Node 24.22.3, Playwright 1.62.1 and Chrome 158.0.8127.108. The test used the local bundled Playwright package through NODE_PATH. See `docs/Testing/TESTING_STRATEGY.md` for commands and flags.

### Observed performance and recovery

| Local observation | Result | Limits |
|---|---|---|
| Twenty simultaneous authorized attendance reads | 20 successful, 145.3 ms lower median, 153.6 ms nearest-rank p95, 157.4 ms max | Single focused TestServer and SQL run, includes client setup |
| Capture, private inference, SQL and notice | 896 ms | Single synthetic end-to-end service sample, excludes real phone and reader |
| Five simultaneous requests for one attempt | One HTTP 200, one SQL record and one attendance audit | Deterministic comparison delay in a SQL race test |
| Notification save interruption | One committed record, zero notices, then one on retry and zero additional on repeat | Injected I/O failure and separate delivery transaction |
| Interruption before transaction commit | 503, no committed record or successful audit, unchanged device key state, new scan worked after expiry | EF interceptor after saving inside a real SQL transaction |
| Interrupted or uncertain client response | Offline submit stopped. Discarded receipt followed by a denied replay and one roster result | Controlled disconnect and discarded receipt, no offline synchronization |
| Process lifecycle | Live smoke started, authenticated, provisioned test user, logged out and stopped. Port 5186 free before and after | Separate Kestrel process and disposable SQL |

These results describe one development computer. They do not establish capacity, continuous availability or biometric accuracy.

### Security and diagnostics

Reviewed role enforcement, antiforgery, cookie settings, ownership queries, error bodies, SQL parameterization, image limits, credentials, source configuration and logging. No exposed operational secrets were identified in the inspected paths. Existing synthetic authentication fixtures are isolated to tests. Verifier logging records operation, status and correlation. SQL diagnostics and request body logging are disabled on the application paths reviewed. The final test log was screened for credential fields and encoded image content without exporting raw logs.

NuGet including transitives and the installed Python environment reported no known issues in the checks performed. Python package consistency passed. The Python advisory check used resolved versions and no dependency resolution. Its hash-pinning advisory is a reproducibility caveat. Browser tooling used an existing package installation. No separate npm advisory audit or independent infrastructure security assessment was performed.

TestServer lacks the Kestrel body-size feature and reports warnings when MVC tries to set it. The application checks size separately during reading and the validator rejects oversized data. The integrated Kestrel path passed. The notice warning in the fault test is intentional. Expected denial and error-path logs were reviewed separately from failed assertions. Each size warning appeared 52 times for the respective TestServer feature in the final full run. The single notice warning came from the deliberate failure. The web-root warning in nonstation hosts was addressed by enabling static-file middleware only in the configured demo.

### Defects found and retested

| Symptom | Cause and repair | Regression evidence |
|---|---|---|
| Test compilation and analyzer warning | Corrected a conflicting local name in the helper and avoided including a key in an assertion failure. Final build clean | Build and integration tests |
| Database comparison differed | EF supplied a client application name. SqlSandbox now names the test application explicitly. DemoRig.InitializeAsync checks equivalent options and the actual DB_NAME() | SQL-backed demo cases |
| Healthy service rejected with 502 | Infrastructure/FaceClient.cs Reply and CheckAsync omitted the service field from a strict contract. Added and validated it | RealWaitressAndSqlBindCardReferenceCaptureAndCorrection |
| Negative tests produced 503 instead of controlled outcomes | Program.CreateApplication registered defaults after the test setup. Configure now runs after the defaults. Production still registers the typed private client | AttendanceSafetyTests and separate real-service tests |
| Decodable BMP passed as JPEG and multipart ambiguity | app/services/face_recognizer.py extract_face_feature now checks JPEG or PNG signatures, routes.py read_image rejects extra files | test_verifier_contract.py and full pytest |
| Browser reset failed | wwwroot/station.js reset control shadowed the native form function. reset now calls HTMLFormElement.prototype.reset | Chrome manual reset, navigation and stream cleanup |
| Browser reached a closed lesson or unreadable reference | DemoTime differed from real UTC and service content roots gave different protection scopes. DemoRig and SqlSandbox.Application align time and application root | Kestrel and Waitress browser success |
| Station assets preceded transport enforcement | Security/AccessSetup.cs separates UseTransportSecurity from human session enforcement. Program.CreateApplication gates three public station assets by demo policy. Applying the entire human fallback first produced 401 and was corrected | StationRespectsTransportAndOptIn and StationBrowserTests |
| Invalid verifier field produced 504 in one loaded run | FaceContractTests.Client applied a 100 ms test timeout to every case. Only the delayed case now uses that deadline. Other protocol cases use the regular client setting. Expected 502 and 504 assertions are unchanged | Focused 12-case run and full rerun |

## 4. Database safety

The approved change to **UniPassDevelopment** was applied once, after the initial 49-case suite, standalone live rerun, Python tests, checksum verification, separate restore, integrity check and migration rehearsal. Later test additions used only disposable databases. Neither of the earlier migrations was reapplied.

| Check | Evidence |
|---|---|
| Applied this stage | 20261213072122_Stage4Attendance, reviewed script 04-Stage4Attendance.sql |
| Script SHA-256 | `22887FC89B792A6A6DCB3312C56AD36929CDD4FD4E2063FEE6B607B8C29A9D09` |
| Backup retained | `C:\Program Files\Microsoft SQL Server\MSSQL17.SQLEXPRESS\MSSQL\Backup\UniPassDevelopment_PreStage4_d7cc28bf3a3d4a0aaf0ee50a3453f05d.bak` |
| Backup checks | COPY_ONLY with CHECKSUM, VERIFYONLY, separate restore to unique data and log paths and DBCC CHECKDB. Reverified before deployment |
| History | InitialAcademicFoundation, FoundationAudit, IdentityAndDevices and Stage4Attendance, all EF 10.0.16. No pending migration or model changes |
| Before and after | 17 to 22 application tables, 16 to 27 trusted foreign keys, 3 to 4 migration history rows. Original counts unchanged |
| New tables | AttendanceAttempts, FaceReferences, AttendanceRecords, AttendanceCorrections and AttendanceNotices each contain zero rows |
| Shared data | Only the five existing role records. All other application tables empty, including users, cards, people, devices, audits and attendance. No test data inserted |
| Rehearsal | UniPassTest_d7cc28bf3a3d4a0aaf0ee50a3453f05d removed after validating its physical file |
| Test catalogs | All 142 observed disposable databases were removed, including the rehearsal. See Stage4-databases.csv for names from baseline, development runs, final acceptance, live reruns and restore. No UniPassTest_ catalog remained |

The rollout verified the script hash, target instance, expected history and old counts. The reviewed script adds one history row and the five empty tables with constraints and indexes. Reversing it drops these tables and any future evidence. No rollback was run on the shared database. The backup is retained in the SQL-managed location. Both the restored copy and the shared target passed consistency checks. On the final build, live and ready returned 200, anonymous attendance returned 401 and /station.html returned 404 with DEMO MODE disabled. The API stopped and port 5186 was released. A second port check resolved an earlier shutdown timing race.

## 5. Outstanding acceptance items

1. Exercise an approved physical reader with a real adapter and a supervised Android Chrome handset on trusted HTTPS. No phone or reader was available to this run. No hardware purchase is needed for the software tests.
2. Define the biometric evaluation and data-retention protocol before any real participant use. Liveness, anti-spoofing, operating threshold validation and representative false accept or reject rates are unverified.
3. Resolve manual verification and exception routing, cancellation, absence and leave rules. A failed check never authorizes attendance. An interrupted attempt may need its 90-second expiry before rescan.
4. The broader SRS gaps are listed individually in the matrix. Dashboard workflows, full administrative maintenance, campus services, sync and analytics cannot be certified. The project has no version-control metadata in the supplied directory.
5. Full deployment load, independent security review and physical recovery after network interruption are still open. Test fixture success does not certify those environments.

## 6. Final verdict

**STAGE 4 PARTIALLY COMPLETE — some criteria remain.**
