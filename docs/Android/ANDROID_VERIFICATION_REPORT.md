# Android verification · 15 December 2026

## Physical login update · 15 December 2026, 16:29 PKT

The installed UniPass 1.1.0 build 3 passed all five role logins, authenticated dashboard requests and sign-outs from the physical TECNO CL6 on 15 December 2026. ADB confirmed Student, Administrator and Teacher dashboard screens. Phone-only HTTPS responses and the test account audit confirm the other two roles after USB debugging dropped. The laptop portal also passed all five role logins in Chrome. Broader hardware and physical workflow trials remain open. See [physical test evidence and startup](PHYSICAL_PHONE_LOGIN.md). The earlier emulator evaluation follows.

## Original verification

**Conditional acceptance for supervised test use.** UniPass 1.1.0, version code 3, com.unipass.app. The debug package is 782,003 bytes. It targets API 36 and supports API 28 and later. The Desktop APK, local debug output and installed Android base package had the same SHA-256.

~~~text
09B9B6F9B7875CD5ABAD0610E324A66B5EE185DD8BCB1139706DE1F80B81FBA7
~~~

The SDK verified alignment and one RSA v3 debug signer. INTERNET is the sole requested permission. A targeted scan found no configured credential patterns. The 33 web assets were byte-compared with dist, the runtime source inventory matched the code 3 checkpoint, and the APK contained 44 entries. Gradle used the installed SDK directly. The old Java 8 source target and deprecated Android back callback generated warnings. There is no release key or production-signed package.

## Installed application

ADB installed the exact package on an Android 35 x86_64 emulator. The cold launch took 3,503 ms in the recorded build 3 install. Its WebView was version 124. No physical phone was attached during that emulator run. Webview content debugging is disabled, screenshots are blocked and no real user records are included. The evidence screenshots show clean web login screens only.

The retained run used the guarded HTTPS launcher on 10.0.2.2 port 5443. Each of five logins checked the role heading, dashboard, horizontal fit, nested pages, another role's dashboard denial, menu sign-out and absence of a private page on Back. Browser tests exercise all four foreign dashboard routes for each role. The disposable transaction runner used the same installed app, a separate signed companion, production API code, a loopback TLS fixture and synthetic identities in temporary SQL. It used normal sign-in and CSRF. The runner is excluded from the application and device installation instructions.

| Retained account | Dashboard | Build 3 evidence |
| --- | --- | --- |
| admin@unipass.test | Administrator | People directories, timetable, audit, reporting, mobile navigation and native dialog Back. The Administrator in a separate fixture added a classroom, deactivated a disposable staff member, approved both leave applications, an attendance correction and a visit, resolved a complaint and saved filtered reports. |
| student@unipass.test | Student · DEMO-S01 | Profile, timetable, attendance, leave, library, complaint and inbox views. Filed a complaint and leave, followed a related record, stored read state, saw approval and corrected mark on the fixture. |
| teacher@unipass.test | Teacher · DEMO-T01 | Profile, timetable, attendance and leave. Submitted leave and correction, then saw the closed request and corrected mark on the fixture. |
| security@unipass.test | Security Staff | Registration, authorized visitor and attendance guidance routes. Registered, entered and exited an approved visitor on the fixture. No general student attendance feed. |
| librarian@unipass.test | Librarian | Catalogue, inventory, borrowing and return pages. Added title and copy, issued and returned a loan and verified unavailable then available on the fixture. |

## Session and access verification

- Lifecycle3 records direct Student API denial, both themes, native route Back, foreground restoration, normal CSRF-protected server logout, session-expired routing and anonymous API rejection. Server-side invalidation exercised expiry handling. No claim of waiting out the full 30-minute idle interval.
- Resume3 delayed the authenticated session response by 6.5 seconds. The old WebView was invisible while backgrounded and detached on foregrounding. The replacement contained no private DOM during prevalidation samples. Authorized metrics returned after validation. These checks sampled the view hierarchy and DOM. No frame-by-frame recording was made.
- A forced process restart required sign-in again. The system Back test after logout reopened only the sign-in form. Offline3 confirms that an unavailable listener did not reveal a dashboard. Check session recovered after the listener returned. Physical Wi-Fi loss and all timeout combinations remain unverified.
- A disposable inactive account was rejected. An invited student activated, signed in, changed the password and lost the old session. The old password failed and the replacement worked. The expected password-change confirmation text did not appear in this run. Session invalidation and the old and new credential results were checked independently. The five existing identities were never used for password mutation. The earlier invalid-input run and build 2 logs remain historical. An unapproved origin, Host and anonymous identity were separately refused by the local service.
- CounterFinal3 verified an Administrator creating a classroom, deactivating a synthetic staff account and reloading the inactive status. The Student and Teacher each opened their own linked decision. The unread count on each dashboard matched the API before and after the action, decreasing by exactly one. The original fixture-final file contains seven completed business sessions plus the failed export handoff. Decisions3 separately validated the two individual approvals and teacher/student readback. The fixture host independently read two approved leaves, one late mark and one returned loan. The retained database had zero complaints, visits, loans, leave requests, attendance records and face references at final inspection.

## Document picker

| Actual Android filename | Bytes | Android intent MIME |
| --- | --- | --- |
| UniPass-students-2026-12-15.csv | 401 | text/csv |
| UniPass-students-2026-12-15.pdf | 1917 | application/pdf |
| UniPass-students-2026-12-15.xlsx | 1765 | application/vnd.openxmlformats-officedocument.spreadsheetml.sheet |

The Administrator selected the five synthetic students. Cancelling the picker created no file. A subsequent Save succeeded for each format without broad storage permission. The CSV and XLSX rows match across all 60 cells including headings. The parsed one-page PDF contains the five expected names and identifiers. No other account email appeared. The XLSX workbook contained no formula cells. Files are named using UTC. The first failed export and rerun have separate evidence. Contents, private keys and credentials are excluded from the handoff.

## Verification boundaries

During the original emulator evaluation the workstation adapter was Public. Broader phone workflows, managed Chrome camera trust, permission prompts, lighting, network switching, loss of storage, representative load, independent accessibility testing and production release controls remain pending. Use the existing phone and follow the connection and installation guides.
