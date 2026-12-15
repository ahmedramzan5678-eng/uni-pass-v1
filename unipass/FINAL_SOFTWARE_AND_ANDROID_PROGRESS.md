# UniPass software and Android progress

## 15 December · Physical phone connectivity and authentication

The installed UniPass 1.1.0 build 3 passed all five role logins, authenticated dashboard requests and sign-outs from the physical TECNO CL6 on 15 December 2026. ADB confirmed Student, Administrator and Teacher dashboard screens. Phone-only HTTPS responses and the test account audit confirm the other two roles after USB debugging dropped. The laptop portal also passed all five role logins in Chrome. Broader hardware and physical workflow trials remain open. The reported sign-in failure matched an unrecognized email. The registered Student address worked twice on the phone with the existing password. The phone launcher adds ownership of child processes and limited local status recording. No firewall change, account reset or APK rebuild was needed. See [physical phone guide](docs/Android/PHYSICAL_PHONE_LOGIN.md) in the checkout and Reports/Physical-login-status.txt in the handoff.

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
