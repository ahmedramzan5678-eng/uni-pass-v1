# UniPass pre-hardware progress

## 15 December · Desktop delivery and verification

The final signed development APK is UniPass 1.1.0 code 3, SHA-256 09B9B6F9B7875CD5ABAD0610E324A66B5EE185DD8BCB1139706DE1F80B81FBA7. Confirmed again on the dedicated emulator. No runtime rebuild. Additional changes affect only the Android verification companion, dashboard, report and notification test cases, docs and delivery files. Full changes are in changes.csv. Tests on the installed app verified a new classroom, disposable deactivation, both leave approvals, the approved correction, both unread counters and return of a loan. Earlier driver races are recorded. Waiting for the newly loaded page fixed the Android test race. The first Firefox inbox attempt failed on the letter case of a GUID. See the completion report for the retry. Removed the companion and stopped the test emulator.

Browser supplements · catalogChrome 7/7, metricsEdge 7/7, metricsFirefox 7/8, metricsRetry 2/2. Each includes a fresh campus fixture. All 15 report types and five dashboards were reconciled. TypeScript, lint and formatting passed after the final test updates. The untouched runtime retains the 57 affected browser outcomes, 23 unit cases, 58 backend cases including the station, 33 Python cases and three subtests. Dependency scans showed no known issues within scope. The diagnostic and password-confirmation limitations remain in the completion report.

The retained database is UniPassFrontendTest with seven migrations and five linked role identities. Final checks found no integrity errors, business fixtures or selected differences from the UniPassDevelopment baseline. 21 LocalDB fixtures confirmed via process-specific creation and deletion records. The desktop launcher has been restored with the mobile port closed. See launcher-final.txt.

Original pre-hardware prompt 60/73. All Android groups 18/24. Expanded pre-hardware software 78/97. Overall project 78/116. Conditional local evaluation only. Delivery is under Desktop\UniPass-Deliverables. Use SHA256SUMS.txt to check the reports, APK and portable archives. Next action for an operator with an approved device and private network is the physical test in ANDROID_BACKEND_CONNECTION_GUIDE.md. Keep the remaining HW and PR gates open. Do not change an untrusted network profile or apply a migration. If packaging was interrupted, finish the entry and file-hash checks before transferring anything.

## 15 December · Confirmed Build 3, application recovery and reports

Rechecked SHA-256 09B9B6F9B7875CD5ABAD0610E324A66B5EE185DD8BCB1139706DE1F80B81FBA7 on emulator-5562. All five retained roles passed the Build 3 read and denial checks. Offline3 isolated an unavailable API and restored login after the mobile BAT started. Both BAT modes started, were checked and stopped. The forced restart required sign-in. The disposable account test confirmed activation, session invalidation, rejection of the old password and successful replacement. The success text after rotation remained unconfirmed. Both saved-file checks agreed. The original DBCC run and subsequent check passed on UniPassFrontendTest. Development showed zero selected differences. Changes since the previous entry include launcher scripts, separate mobile test harness, guides and tests/zzc-reconcile.spec.ts. A supplemental Edge fixture failed before discovery due to a Vite preview lock. After stopping the owned launcher, the Chrome fixture passed 7/7, including actual CSV and Excel against 130 rows, 15 PDF structure checks and five inbox counts. Removed a redundant test assignment after lint. Next complete the extra Android decisions and inbox counter checks, run expanded metric assertions, compare final database and source inventories and verify the desktop delivery.

## 15 December · Validated transactions, documents and session isolation

Build 3 applied both leave decisions and the correction through the app. Independent SQL readback found two approved applications, one corrected mark and one completed loan. In separate isolated checks, invitation activation and inactive-account refusal passed. A confirmation message was not observed after password rotation. The follow-up will verify old and new credentials explicitly. A delayed session response confirmed the old WebView detached before authentication and no private DOM appeared during the sampled interval. Android cancellation, CSV, PDF and XLSX saved-file checks and MIME, TLS and role-denial tests passed. Next complete retained Build 3 read coverage, restart, final credential rotation, launcher checks and packages.

## 15 December · Android saved reports

On the installed Build 3, parsed the three files generated from the disposable five-student report. All 60 CSV and XLSX cells agree. The PDF has all five names and identifiers. Android MIME checks and file hashes are in export-validation.txt. The initial driver matched an older empty item in Downloads, requiring direct Save and causing a harness timeout. Corrected the driver to use only the filename editor and require four outcomes including cancellation. Next finish scoped account, delayed-session and leave checks, rerun the corrected picker and verify retained logins on this exact APK.

## 15 December · Resumed Build 3

Installed APK SHA-256 matches the delivered file. The retained integrity check completed with no invalid keys and five active identities. Development comparison has zero differences. All seven handoff steps of fixture-final completed on Build 3, including approval, entry and exit, loan return, correction, complaint detail and notice readback. The initial export handoff stalled with a zero-byte CSV. Account refusal and invitation activation passed before a focus issue. No orphan LocalDB fixtures. Next run scoped picker, account, approval and foreground tests with the updated verification companion. The application APK remains unchanged.

## Isolated transactions and foreground review

Student complaint and leave, Teacher leave and correction request, Security visitor registration, Librarian catalogue, inventory, issue and return, Administrator resolution and visitor approval reached the API. A selector in the separate test harness confused Review leave with Apply for leave. The virtual device then disconnected under high memory pressure. Both LocalDB attempts cleaned up. Fixed the selector. A review found a stale-frame risk when resuming the Activity. Rebuild code 3 with a fresh WebView, repeat on the emulator and verify recovery. No data change in UniPassDevelopment.

## Five-role emulator login

Version 1.1.0 installed and launched on API 35. The first script focused a DOM field without native focus. A real tap fixed input, a generated invalid login was rejected and all five existing accounts then passed login, official role, dashboard, cross-role rejection, menu sign-out and protected Back. Chrome, Edge and Firefox each passed 19 cases. Desktop launch initially failed under memory and disk pressure. The subsequent standard launch passed all readiness probes. Test host, dedicated instrumentation and guides updated. Next run isolated mobile transactions, verify report files, restore the desktop launcher and publish evidence.

## Signed debug APK

After a JVM allocation failure with the emulator open, reduced the build heap and ran the jobs separately. Corrected Windows separators in APK assets. Debug v1.1.0 code 2 has a valid v3 signature, 33 matching assets, INTERNET only and 782003 bytes. TypeScript, ESLint, Prettier, Vitest 23/23 and production build passed. Python had two initial allocation errors, rerun 33/33 and 3 subtests. Chrome passed the affected workflows. Persistent data remains in UniPassFrontendTest. Next install on the isolated emulator and verify the five accounts.

## Android client and API regression

Added src/UniPass.Android and the optional HTTPS launcher with local issuer. UniPassFrontendTest remains the only persistent target. Trusted readiness passed after correcting Windows certificate key loading. All 58 .NET cases passed, including 28 station checks. First frontend lint flagged the XML control filter. Changed to Unicode control class. Next run the web gates, build the debug package and install it on API 35.

## Campus upgrade and secure listener

CampusLinks applied only to UniPassFrontendTest after a verified copy-only backup. Three workflow cases passed on temporary catalogs. Reviewed both SQL directions. The first backup path lacked a separator and stopped before upgrade. The initial mobile TLS probe failed with an early connection close. Retesting Windows certificate loading. Changed Campus, Portal controllers, tests, launcher, mobile certificate helper and role checks. Next verify the listener, finish the portal and build the APK.

## Stage 0 · Verified starting point

Private recovery ZIP verified against all 218 source hashes. Existing six-migration UniPassFrontendTest contains five active accounts. UniPassDevelopment remains read-only. No Git repository was introduced. JDK 21 and Gradle 8.14.3 verified on D. No APK built yet. Next apply and test the scoped campus and Android changes. The historical 73 groups are unchanged. Android work is separately tracked by brief sections 25–48.

| ID | Group | Baseline gap | Implementation and verification task |
|---|---|---|---|
| PH-17 | Administrator account management | Recovery stays operator-only. Account events are in audit, without a dedicated status timeline or a reactivation command. | Account timeline from role audit · People, PortalLists |
| PH-21 | Timetable management | Scheduling and conflicts verified. Administrator uses a filtered list. Full calendar and every invalid schedule combination lack evidence. | Month and day selection with isolated conflict tests · Academic, PortalLists |
| PH-24 | Attendance failure scenarios | Fault and rollback tests cover selected paths. No complete cross-product of card, camera, network and database failures. | Additional invalid scan and eligibility coverage · AttendanceSafetyTests |
| PH-26 | RFID simulation | Simulator, invalid inputs and duplicate control tested. Delayed and disconnected reader scenarios still need dedicated timing tests. | Delayed scan and network tests · station.cjs |
| PH-31 | Face verification | Live comparisons used a permitted fixture. Independent subject comparison, operating threshold and field accuracy are open. | Independent volunteer dataset and threshold approval needed |
| PH-33 | FaceService testing without purchasing hardware | Controlled nonmatch metric only. A second permitted identity was unavailable for a true different-person comparison. | Second person fixture requires permission |
| PH-36 | Camera behavior | Synthetic media verifies selected browser paths. Device removal and Android permission, timeout and recovery matrix remain open. | Camera disconnect and timeout simulation · station.cjs |
| PH-41 | Complaint workflows | Submission, private replies and resolution verified. No approved category taxonomy, delegation or attachment policy. | Category selection and private review · PortalServices, Campus schema |
| PH-42 | In-application notifications | Stored recipient inbox and read status verified. Topic links open permitted modules. Deep links to individual cases and all event variants remain unverified. Invitation handoff stays private. | Exact recipient record links · PortalLists, InboxItem schema |
| PH-43 | External communication preparation | Development mailbox and resend verified. External delivery, production configuration, bounce and retry handling remain untested. | Private delivery failure and retry review · InvitationDelivery |
| PH-44 | Reporting | Server filters, paging and totals verified on selected lists. Additional aggregate definitions and per-report reconciliation remain open. | Scoped aggregates and PDF, Excel and CSV · Portal, PortalLists |
| PH-45 | Dashboard analytics | Role counts verified on selected cases. No general date-range dashboard or exhaustive independent totals reconciliation. | Bounded date window and count reconciliation · PortalMetrics |
| PH-48 | System settings | Health and policy information only. No mutable institutional settings were approved. Do not add an unrestricted editor. | Read-only policies and health verification · Governance |
| PH-52 | Replace frontend-only workflows | Policy guides and restricted operator tasks remain separate. Security Staff have no general attendance feed. | Replace obsolete dependency hints, respect Security Staff scope |
| PH-53 | Interactive element verification | See individual assertions. Conditional variants and every historical control have not been independently re-exercised. | Exercise new actions and retained controls · Web tests |
| PH-58 | API security | Defensive checks cover selected contracts. Deployment headers, production CORS and an independent review remain open. | HTTPS boundary, restrictive headers and denied origin tests · AccessSetup |
| PH-59 | Secret management | A disposable password appeared in a local failed-test diagnostic. Redacted and retention reduced. Historical private stores are outside review. | Safe reporting and artifact tests · playwright.config |
| PH-60 | Biometric privacy | Consent, access and withdrawal tested locally. Trusted phone transport, retention and deletion schedule require review. | Secure test transport, consent and withdrawal · FaceService tests |
| PH-65 | Accessibility | Selected automated scans, focus and keyboard flows only. Screen reader and whole-site manual assessment outstanding. | Keyboard, scan and mobile layout checks · Web tests |
| PH-67 | Performance and reliability | Local timing samples show load sensitivity. Earlier timeouts and browser crash require representative capacity and soak testing. | Reduce dashboard reads and repeat timings · PortalMetrics |

## Stage 24 · Local acceptance and handoff

14 December 2026 · Current checkpoint. This entry supersedes pending actions in the older chronological notes below. See PRE_HARDWARE_COMPLETION_REPORT.md for scope, failure history in the evidence package and changes.csv for the full source delta. Browser changes include tests/retry.spec.ts, returning.spec.ts, support.ts, zz-campus.spec.ts and playwright.config.ts. No production timeouts or safety checks were weakened. Database target was UniPassFrontendTest with separate disposable SQL Express and LocalDB fixtures. The protected snapshot matches including three audit events.

| Suite | Passed | Failed | Skipped | Scope |
|---|---:|---:|---:|---|
| .NET | 57 | 0 | 0 | Final SQL and live flags enabled, 5.73 minutes, build with zero warnings and errors |
| SQL-backed subset | 35 | 0 | 0 | Within the 57. Includes six SQL-backed invalid filter cases. All 35 temporary catalogs were created and removed |
| Access and session subset | 7 | 0 | 0 | AuthorizationTests, SessionTests and CampusAccessTests within the 57. Other security assertions overlap |
| Station assertions | 24 | 0 | 0 | Nested in StationBrowserTests using Chrome mobile emulation. Real C# to Waitress and SQL |
| Python | 33 | 0 | 0 | Plus three passed subtests. Existing unchanged FaceService and models |
| Vitest | 23 | 0 | 0 | Four suites. TypeScript, ESLint, Prettier and Vite production build each returned zero |
| Chrome | 58 | 0 | 0 | Latest distinct cases including built UI |
| Microsoft Edge | 58 | 0 | 0 | Latest distinct cases including targeted recovery and controls |
| Firefox | 58 | 0 | 0 | Latest distinct cases including invitation, campus workflow and search recovery |
| Retained account assertions | 462 | 0 | 0 | 154 in each browser after migration. Separate from disposable browser cases. Same 462 baseline checks also passed |
| Startup smoke | 2 | 0 | 0 | Built UI, API, private verifier and station. Default and alternate web ports released |

The browser total is 174 distinct browser and test combinations. It combines the original cases and affected reruns. A single clean run across every browser was not performed after the test-only fixes. Each case appears once per browser in browser-cases.md. SQL, security and station figures overlap the backend count. No combined grand total is meaningful. The final suites above reported zero skipped tests. Thirteen physical cases and six production gates are unexecuted. Open software subcases are described individually in the matrix and have no fixed test count.

The five-role checks covered 141 Administrator, 87 Student, 75 Teacher, 75 Security Staff and 84 Librarian assertions. These include all 20 forbidden dashboard pairings in each browser, 60 denials in total. Five password change and sibling-session invalidation flows ran on disposable accounts in each browser. No retained account password was changed as part of these tests.

| Stage | Scope | PH | Status | Evidence or limitation |
|---:|---|---|---|---|
| 0 | Inventory and traceability | 7–9 | Fully Operational | 181 baseline entries preserved in a private recovery archive. Environment, requirements and final change manifest checked. |
| 1 | Test environment and roles | 10–12 | Integration Verified | Five active linked identities, five synthetic students, one teacher and the existing academic graph. All retained role checks passed. |
| 2 | Account and attendance decisions | 13–15 | Integration Verified | Single role and permanent academic links retained. Expiring invitations and Administrator correction review now use server-side transactions. |
| 3 | Authentication and accounts | 16–17 | Partially Implemented | Session recovery, session expiry, activation, directory, staff role change and deactivation. Private recovery remains an operator task. |
| 4 | Student and teacher management | 18–19 | Integration Verified | Registration, institutional IDs, linked records, updates, student enrollment, assignment and history use the academic services. |
| 5 | Academics and timetable | 20–21 | Partially Implemented | Departments, programs, terms, rooms, sections, offerings, conflicts, scheduling, edit and cancellation. Separate personal calendars and Administrator list. |
| 6 | Attendance | 22–24 | Partially Implemented | Eligibility, fixed window, manual exceptions, duplicate prevention, notices and correction review verified. Some fault combinations remain open. |
| 7 | RFID software | 25–28 | Partially Implemented | The paired simulator, assignment history and lifecycle checks work. A device-specific adapter and physical reconnection tests require a reader. |
| 8 | FaceService | 29–33 | Partially Implemented | Existing Flask, Waitress, YuNet and SFace used for real HTTP tests. Separate identities, operating threshold and accuracy remain unverified. |
| 9 | Station and camera | 34–37 | Partially Implemented | Separate reader and camera views, reset and stream cleanup. Chrome simulated media exercised 24 assertions. Android reliability requires a pilot. |
| 10 | Leave | 38 | Integration Verified | Students and teachers apply. Administrator approves or rejects. Open overlaps and unauthorized review are rejected. |
| 11 | Library | 39 | Integration Verified | Titles, inventory, borrowing, due dates, overdue views and returns. Student can read own loans. Competing writes tested. |
| 12 | Visitors | 40 | Integration Verified | Security Staff registers and logs movements after Administrator approval. Repeated transitions tested. No gate automation. |
| 13 | Complaints | 41 | Partially Implemented | Private submission, response, resolution and notifications. Further classification and assignment require approved rules. |
| 14 | Notifications and delivery | 42–43 | Partially Implemented | Stored inbox, filters, read state, scoped announcements and private development invitations. External delivery remains unverified. |
| 15 | Reports and analytics | 44–46 | Partially Implemented | Authorized list reports, scope-specific counts and filtered CSV. Broader aggregates and range reconciliation remain open. |
| 16 | Audit and settings | 47–49 | Partially Implemented | Paged audit, search, policy guidance and live health. No administrative editor for protected security or attendance settings. |
| 17 | Frontend integration | 50–53 | Partially Implemented | Existing design and themes retained. Real list and mutation contracts, recovery and refresh tested. Limited guides and untested variants remain. |
| 18 | Database integrity | 54–56 | Integration Verified | Two reviewed upgrades on isolated SQL, restoration drill, model parity, constraints, rollback and simultaneous writes checked. |
| 19 | Security and privacy | 57–60 | Partially Implemented | Authentication and server scope tests passed. One fixture diagnostic exposure addressed. Retention, hosting and independent assessment outstanding. |
| 20 | Software verification | 61–67 | Partially Implemented | Current named suites passed after corrections. Capacity limits, assistive technology review and complete fault coverage remain open. |
| 21 | Local operations | 68–70 | Integration Verified | Single launcher, health, port release, backup and recovery drill. Deployment preparation documented. No live deployment. |
| 22 | Hardware specification | 71–76 | Fully Operational | Reader and card selection, Android, station, power and acceptance plan prepared. No device certified or purchased. |
| 23 | Documentation and cleanup | 77–78 | Fully Operational | Current guidance, change list, sanitized evidence and portable project prepared. Existing local dependencies left intact. |
| 24 | Acceptance | 79 | Integration Verified | Applicable local regression evidence consolidated. This closes the report task. Product acceptance remains conditional. |

Next action is to obtain written card specifications and evaluate a loan unit after addressing the software and policy gaps in the matrix. Keep physical and production acceptance open. No procurement or migration to the development database is authorized by this checkpoint.

## Earlier checkpoints

<!-- end current evidence -->

## Stage 23 · Documentation and evidence

Updated README, progress and roadmap, architecture and database guides, API register, technical decisions, frontend guides, FaceService and RoleLab instructions. The controlled .NET rerun passed 56/56, and the additional single-identity, single-role and card race test passed. Smoke checks confirmed API, authenticated verifier, Vite proxy and station, followed by port release. Post-migration RoleLab passed 462/462 checks across three browsers. The first Chrome suite passed 52/53 then the corrected account case passed on the built UI. The first Edge run passed 52/53 and the loading-state retry now waits for the actual failed request. Next finish expanded browser runs and verification registers, then check integrity and publish sanitized archives.

## Stages 18–22 · Regression, operations and hardware

Restored locked .NET dependencies, confirmed no pending model changes and no differences in the protected metadata. Restored a five-migration SQL backup into a unique UniPassRestore catalog, ran CHECKDB and removed only that copy. Added Start-UniPass.ps1, LOCAL_STARTUP_GUIDE.md, the migration review, reader and camera specification, physical acceptance plan and remaining hardware tasks. npm, NuGet and the 21 installed Python dependency checks found no reported vulnerabilities. Prettier passed after RoleLab README cleanup. Two service timing failures during overlapping browser and .NET work are under retest. The first people browser assertion matched directory rows as well as the account detail. Narrowed it to the detail and added directory refresh and readback. Next confirm final results and record any unresolved cases in the matrix.

## Stages 17–20 · Integration checkpoint

Connected existing role pages through Web features/portal, dashboard counts, scoped class register, invitation activation, corrected guides and real CSV. Added zz-campus and zy-password browser tests. The earlier visitor approval requirement is enforced by VisitReview with an Administrator decision. Two campus SQL tests passed again including approved leave, cancellation and visitor review. UniPassFrontendTest has six migrations. The five-migration backup restored to a disposable copy and passed CHECKDB. Python passed 33 tests and three subtests. Vitest passed 23 tests. The initial formatting check flagged the RoleLab README. A browser handoff run reached the final axe check but required explicit Playwright contexts. Next verify the fixes in each browser, check the launcher and repeat the signed role lane.

## Stages 4–16 · Service implementation

PortalAcademics, PortalAttendance, PortalServices, PortalLists and PortalMetrics implement people, courses, timetables, supervised marks, correction review, leave, borrowing, visits, complaint responses, notices, scoped reports, audit reads and counts. Updated station hidden state, navigation and camera cleanup. Added CampusWorkflowTests and CampusAccessTests and updated original regression tests. Verified the backup with RESTORE VERIFYONLY. The standalone SQL batch failed compilation before any changes. Verified four migrations and used EF with the explicit isolated connection. UniPassFrontendTest now has five accounts, five migrations and zero untrusted or disabled foreign keys. First full .NET run passed 56/56 in isolated databases. Remaining checks include frontend writes, Python suite, external delivery and physical devices. Next run the portal against disposable WebFixture catalogs.

## Stages 2–3 · Access and decisions

PortalInvitations, InvitationDelivery, OperatorCommands and Accounts now issue and redeem expiring invitations. The former administrator password route rejects writes. Staff retain one role and academic links are permanent. AttendanceService and PortalAttendance require Administrator decisions. Session, safety and new identity tests passed 17/17 on disposable SQL Express. Fixed an initially anonymous CSRF token in the concurrency client. The real Waitress correction path passed. External delivery is outstanding. Next exercise scoped academic and campus writes and lists.

## Stage 2 · Schema checkpoint

Created CampusOperations, Domain/Campus.cs, CampusConfiguration.cs, guarded Down and updated legacy migration fixtures. Ran five schema tests on isolated UniPassTest databases with all five passing. Four original migrations remain unchanged. Reviewed generated DDL and found no required backfill. Next verify invitation identity and correction decisions including failure paths.

14 December 2026 · Initial baseline

## Stage 0 · Inventory and traceability

- Verified recovery archive of 181 files against individual SHA-256 values in the separate workspace. No Git metadata. Excluded generated trees, local dependencies, archive and caches.
- Inspected architecture, policies, RoleLab, station, FaceService, controller contracts, EF snapshot, frontend routing and earlier guides. Four applied migrations. Initial logical snapshot of UniPassDevelopment contains three pre-existing audit events. Read-only throughout.
- Confirmed five active test identities, five role links and DEMO-V1 in UniPassFrontendTest. Run fresh signed browser checks before migration.
- Confirmed owner decisions for one role with immutable academic links and Administrator review of both types of leave. The new correction requirement supersedes the previous direct-edit path.
- Next action is to verify the five-role baseline, then add isolated migration and service tests. See docs/Testing/PRE_HARDWARE_REQUIREMENTS_MATRIX.md for scope.

## Stage 1 · Five-role baseline

Existing RoleLab operator and signed browser lane completed 462 checks with zero failures on UniPassFrontendTest before migration. No duplicate provisioning. Saved baseline-roles.json outside the source tree. No blocked role. Next run the new migration on disposable UniPassTest databases, review upgrade and recovery, and repeat after integration.
