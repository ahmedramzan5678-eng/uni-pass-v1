# UniPass · Final software and Android report

15 December 2026 · Windows local evaluation · UniPassFrontendTest

**Conditional acceptance.** The existing web app, API, isolated SQL database and installed development APK support supervised testing. Continue software evaluation with the five existing role accounts. Hold the reader order until the card issuer confirms compatibility and a loan unit passes the physical tests. Do not deploy for official attendance.

## What is ready

- Browser and Android clients share the role routes and API contracts. One role per account, permanent academic links, invitation activation and Administrator decisions remain in force.
- The administrator calendar supports UTC month and day selection alongside list filters, scheduling, edit, cancellation and conflict checks. Audit-backed account history shows stored events only. Settings remain read-only.
- Students can submit Academic, Attendance, Library, Campus Services or Other complaints. Only Administrators can respond and resolve. Notices support recipient checks, detail and scoped related records. Access is rechecked on the destination query.
- Authorized queries support report pages, grouped totals and downloads. The 15 report options in Chrome produced 45 downloads. Across 130 row occurrences the two tabular formats agreed with the scoped API. The PDF structure and title were checked separately. Empty results disabled export. Date and term controls apply only where the records support them. Exact filenames, media types and content checks are in Android verification.
- Reader simulation and synthetic camera checks used the separate station architecture. The general-purpose installed app does not capture faces.

## Measurements

| Scope | Before | Current | Verified | Denominator |
| --- | --- | --- | --- | --- |
| Frontend | 22/34 | 29/34 | 85.3% | PH 12, 14, 15, 16, 17, 18, 19, 20, 21, 23, 26, 27, 34, 35, 36, 38, 39, 40, 41, 42, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 63, 64, 65, 66 |
| Backend | 27/42 | 34/42 | 81.0% | PH 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 26, 27, 29, 30, 31, 32, 33, 35, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 54, 55, 56, 57, 58, 59, 60, 61, 62 |
| Frontend to backend | 19/30 | 26/30 | 86.7% | PH 12, 14, 15, 16, 17, 18, 19, 20, 21, 23, 26, 27, 35, 36, 37, 38, 39, 40, 41, 42, 44, 45, 46, 47, 48, 49, 51, 52, 53, 64 |
| Original approved software | 38/58 | 45/58 | 77.6% | PH 10–67 |
| Original pre-hardware prompt | 53/73 | 60/73 | 82.2% | PH 7–79 |
| Android application | — | 12/16 | 75.0% | A 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40 |
| Android and API integration | — | 8/12 | 66.7% | A 28, 31, 32, 33, 34, 35, 36, 39, 40, 41, 42, 43 |
| APK generation | — | 3/3 | 100.0% | A 44, 45, 48 |
| Android installation and verification | — | 3/5 | 60.0% | A 42, 43, 45, 46, 47 |
| APK generation and installation | — | 4/5 | 80.0% | A 44, 45, 46, 47, 48 |
| All Android groups | — | 18/24 | 75.0% | A 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48 |
| Expanded pre-hardware software | — | 78/97 | 80.4% | 73 historical and 24 Android groups |
| Overall project | 53/92 before Android | 78/116 | 67.2% | 97 expanded, 13 HW and 6 PR gates |
| Original overall scope | 53/92 | 60/92 | 65.2% | PH 7–79 and original HW and PR gates |
| Procurement preparation | 6/6 | 6/6 | 100.0% | PH 71–76, documents only. Compatibility and order approval remain blocked. |
| Physical hardware acceptance | 0/13 | 0/13 | 0.0% | HW 01–13 |
| Production readiness | 0/6 | 0/6 | 0.0% | PR 01–06 |

Each group has one vote. Only Fully Operational and Integration Verified count. Partial and unexecuted groups receive zero. The web and Android subsets overlap and cannot be added together. Expanded scope counts each PH and Android group once. Unaffected historical evidence is carried forward. The 6/6 procurement figure measures written preparation only. It grants no purchase approval. These percentages measure coverage of the named requirements, independent of effort remaining.

## Verification results

| Check | Evidence | Boundary |
| --- | --- | --- |
| ASP.NET Core | Build succeeded, 0 warnings and 0 errors. 58/58 cases. | Includes 36 SQL-backed cases and the station test. The 3 targeted workflow runs precede the suite and are not added again. |
| SQL | 39 Express sandbox runs created and removed. 7 lab migrations. EF model current. | See compare.txt, db-final.txt, model.txt and fixtures.txt. All 21 listed LocalDB fixture instances were created and deleted, including failed attempts. |
| Attendance | 28 Chrome assertions within StationBrowserTests. Kestrel, Waitress and SQL integration passed. | Synthetic stream and simulated reader only. No physical reader or live accuracy claim. |
| Python | 33/33 plus three subtests. pip check passed. | First attempt had 31 passes and two model allocation errors. Service rerun after releasing memory passed. |
| Web | TypeScript, ESLint, Prettier and production build exited 0. Vitest 23/23 in four files. | Tests use Vitest and React Testing Library. XML control filter lint issue corrected. |
| Browsers | Chrome 19/19, Edge 19/19 and Firefox 19/19. See the separate reconciliation supplement. | 57 affected outcomes on production assets. Earlier 174 combinations were a previous revision and are not counted here. |
| Android | 16 endpoint inputs, signed v3, 44 entries and 33 identical web assets. API 35 installed and launched. | Official five-role runs, delayed response, actual outage, disposable writes and document validation. Individual results are in the trace package. |
| Dependencies | npm audit returned zero known vulnerabilities. NuGet reported no vulnerable packages in either project. pip check passed. pip-audit found 0 affected packages among 21 inspected. | See nuget-final.txt and current-py-audit.csv. A point-in-time advisory scan cannot establish a secure deployment. |

The Android package is at C:\Users\Khali\Desktop\UniPass-Deliverables\Android\UniPass-Debug.apk. SHA-256 09B9B6F9B7875CD5ABAD0610E324A66B5EE185DD8BCB1139706DE1F80B81FBA7. See APK-SHA256.txt before transfer. Fifty-six Android and web runtime inputs matched the recovered inventory. The three original station files and 34 protected project files also matched their recorded hashes. The package is signed for local debug use. No release was generated.

| Retained account | Dashboard | Build 3 evidence |
| --- | --- | --- |
| admin@unipass.test | Administrator | People directories, timetable, audit, reporting, mobile navigation and native dialog Back. The Administrator in a separate fixture added a classroom, deactivated a disposable staff member, approved both leave applications, an attendance correction and a visit, resolved a complaint and saved filtered reports. |
| student@unipass.test | Student · DEMO-S01 | Profile, timetable, attendance, leave, library, complaint and inbox views. Filed a complaint and leave, followed a related record, stored read state, saw approval and corrected mark on the fixture. |
| teacher@unipass.test | Teacher · DEMO-T01 | Profile, timetable, attendance and leave. Submitted leave and correction, then saw the closed request and corrected mark on the fixture. |
| security@unipass.test | Security Staff | Registration, authorized visitor and attendance guidance routes. Registered, entered and exited an approved visitor on the fixture. No general student attendance feed. |
| librarian@unipass.test | Librarian | Catalogue, inventory, borrowing and return pages. Added title and copy, issued and returned a loan and verified unavailable then available on the fixture. |

## Database and protection

The guarded lab contains 39 tables, seven migrations and five active accounts with five role links. DEMO-S01 and DEMO-T01 remain linked to the Student and Teacher. No untrusted or disabled foreign keys were detected. DBCC and constraints completed. UniPassDevelopment remained isolated. The original four migration records, inventory, selected counts, role index and trusted key count matched the recorded comparison. The comparison covers the named fields only. No development migration was executed.

CampusLinks adds optional complaint category and notice reference columns, domain constraints and an account history index. Original dated migration files match the recovery inventory. The lab upgrade and reversal scripts are included for review. A rollback would lose new linking and category information. The backup and private signing material remain local and are excluded from delivery.

## Performance and security

The synthetic 20-request sample measured 677.9 ms median, 700.8 ms p95 and 705.7 ms maximum. First metrics and audit reads were 292 and 228 ms. These are workstation observations under changing load. They do not establish campus throughput. Earlier FaceService fixture medians were 41.9 ms for enrollment and 51.2 ms for a same-fixture comparison. The current Python rerun establishes functionality. Latency was measured earlier.

HTTPS uses an app-scoped issuer, exact host checks, local peer restrictions, HttpOnly Strict cookies and request proofs. No firewall or Public network setting changed. SQL and the verifier remain outside the phone-facing application interface. The local verifier listens on 127.0.0.1. Protected credential and biometric materials are excluded. See the security report for the earlier diagnostic incident and the limits of pattern checks.

The supplemental Chrome and Edge runs each passed seven cases on successive test revisions. In Edge, 23 metrics across the five roles matched their scoped source lists and applicable displayed cards. Administrator activity showed four correct totals across each of four periods, including an empty custom range. Reversing the dates returned HTTP 400. All four non-administrative roles received 403 for the activity and audit queries. The browser fixture starts with new SQL data on each run, so these are separate checks of repeatability. The original 57 browser outcomes are counted separately. Firefox initially passed seven of eight supplemental cases. The inbox check required exact string equality on an attendance GUID that SQL and .NET formatted with different letter case. After validating both values against GUID syntax and comparing all digits without regard to case, the two-case transaction and inbox rerun passed. Other identifiers still require exact text. The inbox test checked all eight notification topics, authorized linked records, filtering and two-page navigation with 21 synthetic announcements. A different Student received zero rows for the original recipient’s message and complaint. Account activation produced an inbox record. Invitation secrets stayed in private operator delivery.

Selected axe, keyboard, label, focus and responsive cases passed. Campus checks used 360, 768, 1024 and 1440 CSS pixels. Mobile layouts were also used on the installed Android emulator. A full manual screen-reader assessment and real handset ergonomics remain pending.

## Failure history and corrected evidence

- The first SQL backup path failed before migration. The corrected copy-only backup processed 890 pages and passed VERIFYONLY. A read-only inspection of Development found no change in the selected baseline fields. A restore rehearsal for this backup remains outstanding.
- Windows initially closed the mobile TLS connection. Correcting certificate key loading restored trusted readiness. An unapproved hostname also failed certificate validation as expected. A separate trusted connection verified HTTP Host denial.
- The first web lint run flagged a control-character regex. The Unicode control class passed. The pinned web dependency patch cleared the audit.
- Java and OpenCV allocations failed while heavy workloads overlapped. The JVM diagnostics were excluded. A signed intermediate archive also used Windows separators. The build now stores forward slashes and verifies packaged content. Android build and Python passed separately.
- The system drive briefly filled. A later check showed about 2.35 GiB free on C and 117 GiB free on D. Verified temporary build outputs moved to D. The first two launches under load exited. A subsequent regular launch passed. Low free space on C remains a constraint. Leave large caches and emulator storage on D and run resource-intensive jobs sequentially.
- Input focus and premature submission affected early Android tests. A native tap and exact-length gate resolved them. A leave selector confused applying and reviewing. Corrected tests separately confirmed both approvals in UI and SQL. An emulator disconnect ended an earlier run, so the later reference is the code 3 rerun.
- A failed picker handoff left a zero-byte CSV. The next attempt matched an older Downloads row and timed out on Excel. After selecting the actual filename editor, cancellation created no file and all three saves passed, including return to the authenticated app. Both saved data sets were parsed. See export-validation.txt and export-recheck.txt.
- The account test initially stopped after activation at a focus check, then at a password confirmation check. A disposable inactive account was rejected. An invited student activated, signed in, changed the password and lost the old session. The old password failed and the replacement worked. The expected password-change confirmation text did not appear in this run. Session invalidation and the old and new credential results were checked independently.
- A rebuild of the test host waited for its prior instance to exit. Its subsequent clean build had zero warnings and errors. The role APK stayed unchanged during the final recovery.
- The initial extended Android checks reloaded a dashboard or leave list while reading it. One incomplete run persisted only one approval and no corrected mark. The separate test companion now waits for the fresh document. CounterFinal3 recorded both role counters and the full handoff.
- A separate Edge test fixture could not start while the existing Vite preview was running. No test ran in that attempt. After stopping the owned preview, Chrome passed the supplemental seven cases. The new spec initially failed lint on a redundant initializer. The subsequent checks passed. The Firefox notification case needed a second formatting pass before execution.

## Local operation

1. In C:\Users\Khali\Desktop\unipass use Start-UniPass.bat and wait for readiness. Open http://127.0.0.1:5173. Stop-UniPass.bat stops the launcher-owned processes.
2. For Android stop the desktop instance first. Run Start-UniPass-Mobile.bat and press Enter for the emulator or enter both private IP addresses on a trusted network. Use 10.0.2.2 in the emulator, or the laptop IP on a physical phone. See the full connection guide. No migration runs automatically.
3. Sign in with the appropriate existing test account. Passwords are intentionally absent from these files. Use separate profiles for reader and Chrome camera with registered devices, consent and an approved threshold.
4. To rebuild from the clean source, retain the provisioned test database and restore the two original model files using models/face/MODEL_MANIFEST.md. Verify the SHA-256 of each file before starting. Use a permitted fixture only for tests. No biometric test image is distributed.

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



## What remains

- Software and verification work includes additional concurrent export testing, conditional control coverage, richer PDF character support, representative overload and timeout testing, and manual accessibility review. Each unresolved historical group is retained in the matrix.
- External services include approved email transport and provider retries. In-app announcements are not evidence of external push delivery.
- Institutional decisions include card technology, biometric retention and deletion, consent and acceptable operating thresholds. No delegation or unapproved editing was introduced.
- Physical Android and hardware acceptance require trusted Wi-Fi, handset installation, a managed Chrome camera, reader evaluation, compatible test credentials, real captures, supervised volunteers, combined persistence and reliability checks. All HW cases remain unexecuted.
- Production needs release signing, a reviewed deployment endpoint, least privilege, protected key rotation, monitoring, independent checks and recovery testing. No production release or physical purchases were made.

The remaining sections give the complete matrix, installed Android evidence, operating instructions, selected control assertions and changed paths. The evidence ZIP contains the SHA-256 inventory and logs. The source ZIP includes the application, verification companion source, API, FaceService, station and model manifest. Use the complete source tree when rebuilding the Android subset.

## Reconciled historical groups

| ID | Before | Work and verification | Current | Remaining boundary |
| --- | --- | --- | --- | --- |
| PH-17 | Partial | Account timeline reads allowlisted events. People test reloaded a deactivation. Private activation and password checks are separate. | Partially Implemented | Authorized operator recovery stays separate. No general reactivation approval or invented legacy history. |
| PH-21 | Partial | Added UTC month and selectable day, schedule filters and notifications. AcademicGraphConflictsTimetableAndReadScopes and zz-campus cover conflicting rooms and staff, invalid dates and links, creation, editing, readback and cancellation. | Integration Verified | Month view covers the whole month independently of list filters. Existing attendance windows preserved. |
| PH-24 | Partial | AttendanceSafetyTests and 28 station checks added unassigned card, missing reference and disconnected media and scan handling. | Partially Implemented | Real signal loss and every database, network and camera combination unverified. |
| PH-26 | Partial | station.cjs pauses a scan, blocks duplicate submission, disconnects, verifies no ticket or replay, then recovers. Card lifecycle, credential rejection and race tests passed. | Integration Verified | Simulator only. Physical identifier, driver and repeated reads need HW tests. |
| PH-31 | Partial | Waitress and SQL integration, approved local fixture verification and contract failures passed. | Partially Implemented | Real identity pairs, field thresholds, accuracy and spoof resistance unverified. |
| PH-33 | Partial | Python 33 cases plus 3 subtests and live C# contract checks. | Partially Implemented | No independent second consented identity. A metric on a synthetic nonmatch cannot substitute. |
| PH-36 | Partial | A synthetic track ended during the station test. The track and preview were released. | Partially Implemented | Android Chrome hardware permission, capture, timeout and recovery remain. |
| PH-41 | Partial | Approved categories, owner-only records, Administrator replies and resolution, history, filters, exact links and negative tests. CampusWorkflowTests, zz-campus and installed APK confirmed readback. | Integration Verified | Only Administrator reviews. No attachments or delegation approved. |
| PH-42 | Partial | Firefox verified all eight generated topics and scoped link readback. Scoped inbox count matched each dashboard. Recipient-only detail and exact related-record queries. Read status and resolved complaint navigation verified in three browsers and on Android. | Integration Verified | zzd-notices checked eight topics, eight types of exact links, two-student isolation and 21-message paging. Student and Teacher count decrements checked on Android. Legacy notices may lack references. Invitation delivery stays private. |
| PH-43 | Partial | Development mailbox, resend and activation. CampusAccessTests and zz-campus. | Partially Implemented | Independent provider delivery, retry and bounce processing remain unverified. |
| PH-44 | Partial | All 15 report types populated. Chrome reconciled every status meter and 130 row occurrences across CSV and XLSX with the scoped API. PDF structure and metadata checked for 15 types, student contents independently parsed. Date, term, course, filtering, pagination and role restrictions tested. | Integration Verified | No consistent snapshot during concurrent edits or approved university-wide denominator. PDF has limited font coverage. |
| PH-45 | Partial | Edge reconciled 23 metrics against scoped lists and applicable visible cards for all five roles. Four UTC counts matched for each of Today, last seven days, this month and an empty custom interval. Reversed dates returned 400. Other roles were denied. See metricsEdge.json, home and returning. | Integration Verified | Coverage is for the approved metrics on a controlled fixture. No unauthorized institution-wide attendance ratio. |
| PH-48 | Partial | Confirmed the approved read-only settings boundary. Retained existing governance tests, authorization and health checks. | Fully Operational | No institutional values have editing approval. No arbitrary security, attendance or biometric controls. |
| PH-52 | Partial | Replaced missing campus data paths with role-scoped operations and receipts. Five-role handoffs and updated register. | Partially Implemented | Private operator tasks remain separate. No unapproved general attendance data for Security Staff. |
| PH-53 | Partial | 57 affected browser outcomes plus named action and field assertions and Android checks. | Partially Implemented | Historical controls are preserved as historical. All transient states were not replayed. |
| PH-58 | Partial | Same-origin transport, SQL ownership tests, authentication, CSRF, response headers and dependency review. | Partially Implemented | Independent security and production configuration assessment remain open. |
| PH-59 | Partial | Whitelisted Playwright metadata, disabled snapshots, label-only instrumentation, protected signing material and targeted delivery scan. | Partially Implemented | Historical incident retained. Prior local stores and third-party diagnostics outside the current scan. |
| PH-60 | Partial | Consent, withdrawal and race tests passed, biometric records and fixtures excluded. | Partially Implemented | Require managed station trust and institutional retention, deletion and volunteer approval. |
| PH-65 | Partial | Selected axe, keyboard, focus, labels and viewport checks passed. Installed application layout tested. | Partially Implemented | TalkBack, full screen-reader and physical usability review pending. |
| PH-67 | Partial | 20 concurrent scoped reads had median 677.9 ms and p95 700.8 ms. Added audit history index. Separated heavy workloads. | Partially Implemented | Memory pressure and a device disconnect were observed. Production load, large exports and soak testing remain. |

| ID | Scope | Status | Evidence or boundary |
| --- | --- | --- | --- |
| A-25 | Mandatory Android deliverable | Fully Operational | Actual v3-signed development APK, installed SHA-256 matches the delivery. |
| A-26 | Android tooling | Fully Operational | SDK 36, Build Tools 36.0.0, JDK 21, Gradle, emulator and ADB used. |
| A-27 | Android project configuration | Fully Operational | Version 1.1.0 code 3, minimum 28, target 36, adaptive icon, manifest and trust reviewed. |
| A-28 | Single APK for all five roles | Integration Verified | One installed client and all five official role dashboards, HTTPS. |
| A-29 | Reuse existing functionality | Integration Verified | 33 byte-identical web files, role navigation, actions and server receipts. |
| A-30 | Native mobile experience | Partially Implemented | Background protection, forms, insets and Back checked in selected contexts. Physical display and font matrix remains. |
| A-31 | Navigation | Integration Verified | Nested routes, foreign dashboards, signed-out Back, restored session and linked record coverage. Detailed mobile permutations are assessed separately in A-36 and A-42. |
| A-32 | Solve the localhost limitation | Partially Implemented | Emulator uses 10.0.2.2. LAN prepared but unverified on a real peer. Production host unprovisioned. |
| A-33 | Mobile API architecture | Integration Verified | Same-origin private HTTPS worked with Identity, session and CSRF-protected API mutations. |
| A-34 | Trusted HTTPS | Partially Implemented | Private CA, address SAN and restricted listener worked locally. LAN and managed station trust remain. |
| A-35 | Connection configuration | Fully Operational | 4 private addresses allowed and 12 inputs rejected. Change server and trust are independent of IP rotation. |
| A-36 | Mobile network behavior | Partially Implemented | Real service outage and manual recovery passed. Not all Wi-Fi change, timeout and simultaneous expiry cases tested. |
| A-37 | Android permissions | Fully Operational | INTERNET only. No storage, camera, NFC, microphone or notification permission. |
| A-38 | Camera behavior | Fully Operational | No camera workflow in the role app. Dedicated Android Chrome station remains separate under HW acceptance. |
| A-39 | Report downloads | Integration Verified | CSV, PDF and XLSX content checked against the same five synthetic students. See picker and cancellation evidence. |
| A-40 | Notifications | Integration Verified | The installed client listed messages and opened resolved complaint and leave records. Student and teacher inbox and dashboard totals agreed before and after marking one message read. Native push is outside the approved scope. |
| A-41 | Existing test accounts | Integration Verified | Five retained identities and permanent links in Test-after.txt. See retained3.txt for current APK outcomes. |
| A-42 | Android authentication tests | Partially Implemented | Correct and denied logins, inactive account, session invalidation and protected routes. The complete matrix of credential changes and timeouts for each role has not been repeated. |
| A-43 | Android business workflow tests | Integration Verified | Representative five-role transactions, approval handoffs, administrator read routes, loan and visitor lifecycle, notifications and separate database readback. See the Android report for scope. |
| A-44 | Mandatory APK generation | Fully Operational | Generated debug package. No authorized production signer available. |
| A-45 | APK verification | Fully Operational | Verified alignment, version, permissions, signer, size, digest and matching assets. |
| A-46 | Emulator installation | Integration Verified | API 35 installation, launch and role workflows. WebView 124 test environment. |
| A-47 | Physical Android installation | Not Tested | No authorized physical phone attached. Manual steps provided. |
| A-48 | APK deliverable location | Fully Operational | Desktop Android folder, checksum, guides and evidence. |
