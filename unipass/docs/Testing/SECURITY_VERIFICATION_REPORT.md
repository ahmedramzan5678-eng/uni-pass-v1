# Security and privacy verification

## Final delivery checks · 15 December

The npm audit, NuGet vulnerable-package query for the API and test project and pip-audit check of the 21 installed public application and test packages reported zero known affected packages. The Python scan covered the resolved inventory with dependency resolution disabled. The 21-package list excludes the installer. npm and NuGet results are recorded in npm-final.txt and nuget-final.txt. These checks cannot rule out undisclosed issues. The physical network was Public and remained unchanged. The default launcher uses loopback.

On the installed Build 3, a wrong or inactive identity was refused and changing a disposable password ended the old session. Old credentials then failed and the replacement worked. A visible confirmation after password rotation was not observed. PINs, passwords and signing secrets are excluded from the report. The Android 35 WebView 124 test environment is unsuitable for production. The Windows system drive remained low on free space, so the heavy checks ran sequentially with caches on D.

## 15 December · local evaluation

The Development-only listener is scoped to the isolated server, a selected private address or loopback, the expected host and port, a single peer and same-origin browser requests. The local verifier and SQL service are not proxied through the app. ASP.NET Core checks authorization and CSRF on the server. The Android client requires HTTPS, trusts only the issuing workstation and blocks file and third-party content. The document picker grants a single explicit write. Android requires INTERNET only. Controlled debug signing is unsuitable for production.

All five roles signed into the emulator and a foreign dashboard was rejected for each. Browser tests also exercise all four foreign dashboard routes per role. SQL tests cover direct API access and ownership, invitation reuse, deactivation, session controls, transactions, rollback and attendance races. Debug output is limited to designated labels. Generated test data, private signing files, the copy-only backup, biometric fixtures and machine diagnostics are outside the package. Playwright records whitelisted result fields only. The failed JVM process diagnostics were moved out of source. A local pattern scan is limited to known formats and cannot establish absolute absence of secrets.

The controlled emulator has WebView 124. Use a maintained version for device trials. Rotate private credentials before any wider evaluation. Live mail, identity assurance, independent application review, policy for biometric retention and volunteer testing, managed TLS, release signing and operational monitoring remain open. The previous incident and findings below remain part of the history.

14 December 2026 · Local software assurance

## Findings and checks

| Area | Evidence | Outcome and boundary |
|---|---|---|
| Authentication | SessionTests, browser auth, password and RoleLab checks | Current-role validation, lockout, recovery, password change, sibling session invalidation, logout, expiry, browser refresh and direct route denial. No shared browser state between roles |
| Account creation | CampusAccessTests, ParallelWritesTests, LiveApiTests | Anonymous activation requires a valid code and CSRF. Identity still validates the password. The retired POST admin/accounts returns a client error. Fixture provisioning is available only inside the SQL test assembly. Bootstrap is still guarded by zero users |
| Invitations | Issue, rotate, collect, expire, revoke, redeem and race tests | 32 random bytes, SHA-256 digest, fixed-time comparison, protected delivery blob, single private collection, 24-hour expiry and one pending invite per email and academic link. Production delivery fails closed without an adapter. Operator access and key custody remain critical |
| Authorization | Five-role browser checks, AuthorizationTests, CampusWorkflowTests | Server policies plus record-level checks on academic rows, notifications, cases, loans and teacher records. No client-selected identity can change these scopes. Selected cross-role writes and direct URL accesses were denied |
| Application requests | AccessSetup, API contracts, upload and invalid-field checks | Authenticated cookies are HttpOnly, SameSite is strict, Secure is required outside local Development. CSRF stays on unsafe browser requests. Only the separate station uses machine credentials with mandatory absence of cookies. Sensitive endpoints retain rate limiting |
| Input and output | Typed DTOs, length and state checks, rejection of overposting and duplicate keys, scoped queries, React text and CSV tests | Portal query keys are allowlisted. LINQ supplies SQL parameters. Literal HTML was rendered as text. CSV quotes, control characters and formula prefixes were checked. These checks are narrower than an independent assessment |
| Transaction integrity | Concurrent workflow tests, forced constraint failure and attendance recovery tests | One winning approval, loan, return, entry, exit or resolution. Rejected corrections leave records unchanged. Rollback removes partial audit and business writes |
| Verifier | FaceContractTests, Python suite, station integration | Only C# calls loopback Waitress. Private health uses service authentication. Constant-time key comparison, bounded content, image signatures, correlation and feature contract checks. No browser feature vectors. C# accepts at most 4 MiB JPEG or PNG. Python has a separate 5 MiB request limit |
| Biometric controls | Clerk checks, consent header, protected enrollment, withdrawal, denied reuse, synthetic media test | No real campus biometrics collected. Protected features are bound to student and revision. No recognition accuracy, liveness or anti-spoofing claim. Withdrawal removes the active reference. No retention schedule or backup expiration period has been approved |
| Logs and artifacts | Targeted pattern review, API error contract and live process test | Three initial text candidates were route strings or a runtime fixture variable. No reusable password was confirmed by that review. Reports contain sanitized summaries. Raw browser state, service keys, images, protected delivery, database files and original console logs are excluded |
| Components | npm audit, NuGet transitive review, pip-audit for 21 pinned installed versions and pip check | No known advisories returned in these runs. Recheck at release. The initial pip-audit module lookup in the project environment failed. The existing separate audit environment performed the successful check |

## Browser artifact finding

A failed browser run produced a local diagnostic snapshot containing the value of a temporary form password for a disposable fixture. The fixture was removed and the value redacted. The Playwright configuration now discards test output directories and disables traces, screenshots and video by default. Treat raw JSON failure details and any optional screenshots as private even with those settings. Release evidence is reconstructed from allowlisted names, timings, statuses and assertion labels. No reusable account password or activation value belongs in a report. Raw failure logs are excluded. This finding is distinct from the application log review.

## Residual risks

The SQL and application roles here are for local verification. The local administrator console can collect invitation or recovery codes. Require recipient verification and private handoff. The database contains sensitive complaint and leave text. Restrict DB access, exports, audit viewers and backup access. Row access checks are not field encryption. Review the need for additional protection before handling real data. Do not retain operator output or enable diagnostic request-body logging. No broad assurance covers historical caches, backups outside the reviewed workspace, all browser extensions or operating system telemetry.

The attendance station and Vite dev server are loopback demos. TrustServerCertificate on local Express and loopback HTTP are unacceptable defaults for a network deployment. The real phone path needs trusted transport, reviewed device provisioning and a separate station profile. Test reader loss, camera disconnects, spoofing and realistic failure rates first. A release also needs privacy approval, retention rules, privileged operator review, incident procedures and a security assessment under realistic load.

## Production gates

All six are outstanding. These are the deployment groups used for the project coverage denominator.

1. **PR-01** Provision isolated ASP.NET Core hosting and static frontend hosting with a single trusted HTTPS origin, correct forwarded headers, controlled SPA fallback outside /api, secure cookies and a reviewed CSP.
2. **PR-02** Use least-privilege service accounts, trusted SQL transport and separate migration credentials. Verify the authorized target, matching code, backup, rollback and restoration before deployment.
3. **PR-03** Protect and rotate Data Protection keys, machine secrets, provider credentials and database credentials. Restrict verifier hosting and firewall exposure to the private application boundary.
4. **PR-04** Configure redacted security monitoring, audit review, health alerts, protected storage, recovery drills and incident response. Alert on verifier failure and rejected or delayed station transactions.
5. **PR-05** Review provider delivery, consent records, retention, withdrawal, deletion, research access and appropriate alternatives with the institution before any real records are accepted.
6. **PR-06** Complete load, reliability, accessibility, independent security and physical acceptance. Recheck dependency advisories and signed deployment artifacts at release.
