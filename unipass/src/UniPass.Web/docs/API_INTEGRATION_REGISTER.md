# API integration register

## Scoped verification supplement

The standalone test companion received HTTP 200 on the isolated approval and loan paths. SQL independently showed two approved applications, one corrected mark and one returned loan. Browser reconciliation issued authorized list reads for all 15 report options and the distinct role metrics. In Edge, all four non-administrative roles received 403 from both the activity and audit routes. An invalid activity date range returned 400. Dashboard and inbox totals are recorded in metricsEdge.json. See the installed app register for the before-and-after counters.

## CampusLinks and Android · 15 December

The portal and signed APK call the same JSON contracts. The browser preview proxies /api to loopback. The app serves its own UI, then calls the HTTPS authority directly on port 5443. Both use credentialed same-origin requests and a CSRF header on writes. No new public FaceService or SQL endpoint.

| Endpoint | Role and scope | Integration evidence |
|---|---|---|
| GET /api/portal/activity/{from}/{to} | Administrator, UTC totals for scheduled classes, marks, applications and visits | ScopedDashboardHistoryAndPrivateEvents, home, returning |
| GET /api/portal/accounts/{id}/history | Administrator, allowlisted account events without payloads | people, stored deactivation and role scope |
| POST /api/portal/file | Student, subject, details and required approved category | CampusRoleIsolationTransitionsRacesAndPersistence and zz-campus |
| POST /api/portal/answer | Administrator alone, respond or resolve | Response, final state and closed-case refusal |
| GET /api/portal/list/cases?category=Academic | Owner or Administrator | Category search, ownership and filter validation |
| GET /api/portal/list/notifications?ref={id} | Recipient only | Detail panel and mark-as-read readback |
| GET /api/portal/list/{area}?ref={id} | Existing resource authorization with exact reference | Scoped complaint, enrollment and cross-record checks |
| GET /api/portal/list/sessions | Role-filtered sessions, UTC administration calendar | Term, course, month and day controls |
| GET /api/portal/list/{area} | Administrator reports use successive authorized pages and active filters | Page counts, IDs, grouping, CSV, PDF and XLSX on selected records |

Record links are optional for legacy rows. Use the signed-in user's permitted view. Announcements and private invitation handoff do not expose credentials through the inbox. Date filters require dated records. No policy or security threshold editor was added.

## Pre-hardware integrations · 14 December 2026

This section supersedes the initial contracts below. All URLs are relative to /api. Read access comes from the authenticated principal. The service checks server scope again on every write. The shared React client sends same-origin credentials, no-store and CSRF headers. A receipt is shown only after a successful write. The browser then invalidates query caches. The server rejects unknown JSON members and duplicate properties. Identifiers are references, never proof of authorization.

| UI area | Read operations | Write operations | Authority and evidence |
|---|---|---|---|
| Login, activation and settings | auth/me, auth/status, auth/csrf | POST auth/login, auth/logout, auth/password, auth/recover, portal/activate | Anonymous activation and recovery with CSRF and rate limits. Existing signed-in settings use current credentials. CampusAccessTests and SessionTests |
| User management | portal/list/users, portal/list/invitations, admin/accounts/{id} | POST portal/invite, portal/manage, admin/accounts/{id}/deactivate and PUT admin/accounts/{id}/role | Administrator. Former POST admin/accounts rejects password-based creation. Staff changes revoke sessions. No role switch |
| Student and teacher management | portal/list/students, teachers, enrollments, assignments, history | POST portal/person and portal/assign | Administrator writes. Teacher directory access is restricted to assigned students |
| Timetable | portal/list/sessions, rooms, courses, offerings, terms, departments, programs and existing scoped reads | POST portal/catalogue and portal/schedule for Administrator, portal/cancel for assigned Teacher | Server verifies term bounds, overlaps, assignment and active teacher |
| Attendance | attendance/mine, attendance/notices, attendance/sessions/{session}, portal/list/marks, effective, corrections, reviews | Teacher POST attendance/{id}/corrections or portal/manual. Administrator POST portal/decide | Pending corrections cannot edit the mark. Original and proposed status, teacher, reviewer, reason and outcome are retained. The effective register suppresses cancellation and covered absences |
| Enrollment, devices and RFID | portal/list/cards, references, devices, admin/devices/{id}, admin/demo/verifier | POST admin/demo/cards, PUT admin/demo/cards/{id}, existing device and enrollment APIs | Demo guards, clerk and device ownership apply. The portal exposes assignment history and status, never face vectors. Registration and reference handling use the supervised operator flow |
| Station | station.html and station.html#reader on the direct API origin | POST station/{device}/scan and station/{device}/capture/{correlation} | Separate credential, no browser cookies. Live simulated integration runs with the private Waitress process |
| Leave | portal/list/leave | POST portal/apply and portal/review | Students and teachers apply. Only Administrator decides. Overlapping open or approved requests for the same applicant are rejected |
| Library | portal/list/books, copies, loans | POST portal/book, copy, lend, return | Librarian writes, Administrator reads, Student sees catalogue and own loans |
| Visitors | portal/list/visits | POST portal/visit, authorize-visit, enter, exit | Security Staff registers and records movements. Administrator reviews before entry |
| Complaints | portal/list/cases, replies | POST portal/file, answer | Student and reviewing Administrator only. Resolution closes further replies |
| Notifications | portal/list/notifications and attendance/notices | POST portal/read, broadcast | Recipient only, with Administrator announcements to a single role. No external delivery claim |
| Dashboards, reports, audit | portal/metrics, portal/list/{area}, portal/list/audit | Client CSV export of the authorized filtered report | Administrator reports and audit. Role counts exclude unrelated records. Health cards use health/live and health/ready |

Each list alias inherits the /portal/list/ prefix. Supported query keys are q, status, term, course, from, to, page and sort. Course and term apply to academic views. Dates are inclusive UTC days on the first displayed timestamp. Page size is 20. The CSV path applies filters to every page, rejects mismatched totals or duplicate IDs, flattens line breaks, escapes quotes and prefixes formula-like text. Downloaded copies require secure handling. It is not a point-in-time snapshot across concurrent writes.

### Current controller inventory

63 route declarations. POST /api/admin/accounts is retired and rejects attempts. Device credentials, the private verifier and operator commands never use the regular portal session.

~~~text
DELETE /api/admin/demo/references/{student:long} · AttendanceController.cs
GET /api/admin/accounts/{id:guid} · AccountsController.cs
GET /api/admin/demo/verifier · AttendanceController.cs
GET /api/admin/devices/{id:guid} · DevicesController.cs
GET /api/attendance/mine · AttendanceController.cs
GET /api/attendance/notices · AttendanceController.cs
GET /api/attendance/sessions/{session:long} · AttendanceController.cs
GET /api/auth/csrf · AuthController.cs
GET /api/auth/me · AuthController.cs
GET /api/auth/status · AuthController.cs
GET /api/health/live · HealthController.cs
GET /api/health/ready · HealthController.cs
GET /api/offerings · OfferingsController.cs
GET /api/portal/list/{area} · PortalLists.cs
GET /api/portal/metrics · PortalMetrics.cs
GET /api/students/{id:long} · AcademicController.cs
GET /api/students/{id:long}/enrollments · AcademicController.cs
GET /api/students/{id:long}/timetable · AcademicController.cs
GET /api/teachers/{id:long} · AcademicController.cs
GET /api/teachers/{id:long}/assignments · AcademicController.cs
GET /api/teaching/offerings/{id:long}/sessions · AcademicController.cs
GET /api/teaching/sessions/{id:long} · AcademicController.cs
POST /api/admin/accounts · AccountsController.cs
POST /api/admin/accounts/{id:guid}/deactivate · AccountsController.cs
POST /api/admin/demo/cards · AttendanceController.cs
POST /api/admin/demo/notices/retry · AttendanceController.cs
POST /api/admin/demo/references/{student:long} · AttendanceController.cs
POST /api/admin/devices · DevicesController.cs
POST /api/admin/devices/{id:guid}/revoke · DevicesController.cs
POST /api/attendance/{id:guid}/corrections · AttendanceController.cs
POST /api/auth/login · AuthController.cs
POST /api/auth/logout · AuthController.cs
POST /api/auth/password · AuthController.cs
POST /api/auth/recover · AuthController.cs
POST /api/devices/{id:guid}/check-in · DevicesController.cs
POST /api/portal/activate · PortalInvitations.cs
POST /api/portal/answer · PortalServices.cs
POST /api/portal/apply · PortalAttendance.cs
POST /api/portal/assign · PortalAcademics.cs
POST /api/portal/authorize-visit · PortalServices.cs
POST /api/portal/book · PortalServices.cs
POST /api/portal/broadcast · PortalServices.cs
POST /api/portal/cancel · PortalAcademics.cs
POST /api/portal/catalogue · PortalAcademics.cs
POST /api/portal/copy · PortalServices.cs
POST /api/portal/decide · PortalAttendance.cs
POST /api/portal/enter · PortalServices.cs
POST /api/portal/exit · PortalServices.cs
POST /api/portal/file · PortalServices.cs
POST /api/portal/invite · PortalInvitations.cs
POST /api/portal/lend · PortalServices.cs
POST /api/portal/manage · PortalInvitations.cs
POST /api/portal/manual · PortalAttendance.cs
POST /api/portal/person · PortalAcademics.cs
POST /api/portal/read · PortalServices.cs
POST /api/portal/return · PortalServices.cs
POST /api/portal/review · PortalAttendance.cs
POST /api/portal/schedule · PortalAcademics.cs
POST /api/portal/visit · PortalServices.cs
POST /api/station/{device:guid}/capture/{id:guid} · AttendanceController.cs
POST /api/station/{device:guid}/scan · AttendanceController.cs
PUT /api/admin/accounts/{id:guid}/role · AccountsController.cs
PUT /api/admin/demo/cards/{id:long} · AttendanceController.cs
~~~

## Historical frontend baseline


---

14 December 2026 · 40 operations reviewed. The client connects 25 of 37 ASP.NET operations. All three private Flask operations stay outside the browser. Locations in the first 37 rows refer to UniPass.Api/Controllers. Source symbols, DTOs and permissions follow the existing controllers. Tests use only the isolated host. One positive path does not imply that every possible rejection has been replayed.

The portal sends /api requests through the same origin. All human writes require the antiforgery header and cookie, including recovery. The integration evidence includes the proxy and role audits, as well as the suite listed per operation. No direct service, demo, biometric or device credential calls are made.

| Module | Controller / source | Action | Method | Route | Request | Response | Authorization | Validation | Pagination | Frontend usage | Verification status | Limitations | Evidence | Success HTTP | Representative errors |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Health | HealthController.cs:15 | Health.Live | GET | /api/health/live | — | HealthResponse | Public | Process only | None | API health | Integration Verified | Only the documented scope | governance.spec.ts | 200 | 500 |
| Health | HealthController.cs:18 | Health.Ready | GET | /api/health/ready | — | HealthResponse | Public | Can connect and no pending migration | None | Database readiness | Integration Verified | Only the documented scope | governance.spec.ts | 200 | 503 |
| Auth | AuthController.cs:15 | Auth.Token | GET | /api/auth/csrf | — | CsrfResponse | Public | Fresh same-origin request | None | Session proof before writes | Integration Verified | Only the documented scope | auth.spec.ts | 200 | 400 |
| Auth | AuthController.cs:19 | Auth.Login | POST | /api/auth/login | LoginRequest | AccountResponse | Public + CSRF | Email ≤254, password ≤128, signed out | None | Email sign-in | Integration Verified | Email only. Sign in without persistence. | auth.spec.ts | 200 | 400 401 409 429 |
| Auth | AuthController.cs:26 | Auth.Me | GET | /api/auth/me | — | AccountResponse | Signed in | Current eligible account | None | Session bootstrap, login, logout and password readback | Integration Verified | Only the documented scope | auth.spec.ts | 200 | 401 |
| Auth | AuthController.cs:29 | Auth.Status | GET | /api/auth/status | — | StatusResponse | Signed in | Current eligible account | None | My account activity | Integration Verified | Only the documented scope | auth.spec.ts | 200 | 401 |
| Auth | AuthController.cs:32 | Auth.Logout | POST | /api/auth/logout | — | Empty | Signed in | CSRF, invalidate security stamp | None | Profile menu | Integration Verified | Only the documented scope | auth.spec.ts | 200 | 400 401 |
| Auth | AuthController.cs:35 | Auth.Change | POST | /api/auth/password | ChangePasswordRequest | Empty | Signed in | Current password valid, different replacement 12–128 | None | Security tab | Integration Verified | Only the documented scope | auth.spec.ts | 200 | 400 401 |
| Auth | AuthController.cs:39 | Auth.Recover | POST | /api/auth/recover | RecoveryRequest | Empty | Public + CSRF | Signed out, email, new password, operator-issued token ≤2048 | None | Operator code recovery | Integration Verified | Operator-issued reset code only. No request-email action. | auth.spec.ts | 200 | 400 409 429 |
| Accounts | AccountsController.cs:13 | Accounts.Find | GET | /api/admin/accounts/{id:guid} | Path | AccountResponse | Administrator | Existing account | None | User lookup by GUID | Integration Verified | Only the documented scope | people.spec.ts | 200 | 401 403 404 |
| Accounts | AccountsController.cs:16 | Accounts.Create | POST | /api/admin/accounts | ProvisionRequest | AccountResponse | Administrator | Approved role, email, strong password, institutionalId only for Student or Teacher | None | Excluded | Backend Blocked | Conflicts with invitation-based activation. Do not wire. | Source inspection | 201 | 400 401 403 409 |
| Accounts | AccountsController.cs:23 | Accounts.Assign | PUT | /api/admin/accounts/{id:guid}/role | ChangeRoleRequest | Empty | Administrator | Other active unlinked staff, supported destination role | None | Single unlinked staff role replacement | Integration Verified | Single unlinked staff role replacement only. Revokes devices. | people.spec.ts | 200 | 400 401 403 404 409 |
| Accounts | AccountsController.cs:27 | Accounts.Deactivate | POST | /api/admin/accounts/{id:guid}/deactivate | Path | Empty | Administrator | Other active account | None | One-way deactivation after confirmation | Integration Verified | No reverse activation route. Revokes devices. | people.spec.ts | 200 | 400 401 403 404 409 |
| Offerings | OfferingsController.cs:12 | Offerings.List | GET | /api/offerings | OfferingQuery | OfferingResponse[] | Administrator | term required ≤32, limit 1–100 default 25 | First N only | Term search with limit | Integration Verified | Fixed course then section order. First N only. | academics.spec.ts | 200 | 400 401 403 |
| Academic | AcademicController.cs:14 | Academic.Student | GET | /api/students/{id:long} | Path | ProfileResponse | Student | Positive id. Own linked profile | None | Linked profile and welcome | Integration Verified | Own or assigned resources only. | home.spec.ts | 200 | 400 401 403 |
| Academic | AcademicController.cs:17 | Academic.Enrollments | GET | /api/students/{id:long}/enrollments | Path | OfferingResponse[] | Student | Positive id. Own enrolled courses | None | Enrolled courses | Integration Verified | Own or assigned resources only. | academics.spec.ts | 200 | 400 401 403 |
| Academic | AcademicController.cs:21 | Academic.Timetable | GET | /api/students/{id:long}/timetable | Path | SessionResponse[] | Student | Positive id. Own timetable | None | Student calendar | Integration Verified | Own or assigned resources only. | academics.spec.ts | 200 | 400 401 403 |
| Academic | AcademicController.cs:24 | Academic.Teacher | GET | /api/teachers/{id:long} | Path | ProfileResponse | Teacher | Positive id. Own profile | None | Linked profile and welcome | Integration Verified | Own or assigned resources only. | home.spec.ts | 200 | 400 401 403 |
| Academic | AcademicController.cs:27 | Academic.Assignments | GET | /api/teachers/{id:long}/assignments | Path | OfferingResponse[] | Teacher | Positive id. Own assignments | None | Assigned courses | Integration Verified | Own or assigned resources only. | academics.spec.ts | 200 | 400 401 403 |
| Academic | AcademicController.cs:31 | Academic.Classes | GET | /api/teaching/offerings/{id:long}/sessions | Path | SessionResponse[] | Teacher | Positive id. Assigned offering | None | Assigned offering schedule | Integration Verified | Own or assigned resources only. | academics.spec.ts | 200 | 400 401 403 |
| Academic | AcademicController.cs:34 | Academic.Session | GET | /api/teaching/sessions/{id:long} | Path | SessionResponse | Teacher | Positive id. Assigned class | None | Selected class details | Integration Verified | Own or assigned resources only. | academics.spec.ts | 200 | 400 401 403 404 |
| Devices | DevicesController.cs:15 | Devices.Register | POST | /api/admin/devices | RegisterDeviceRequest | DeviceReceipt | Administrator | Reader or Camera, valid name 1–100, owner derived on server | None | Excluded | Not Tested | Sensitive receipt. No general dashboard display. | Source inspection | 201 | 400 401 403 409 |
| Devices | DevicesController.cs:22 | Devices.Find | GET | /api/admin/devices/{id:guid} | Path | DeviceResponse | Administrator | Owned device | None | Administrator owned device lookup | Integration Verified | Owner administrator only. | academics.spec.ts | 200 | 401 403 404 |
| Devices | DevicesController.cs:25 | Devices.Revoke | POST | /api/admin/devices/{id:guid}/revoke | Path | Empty | Administrator | Owned and unrevoked | None | Owned device revoke and readback | Integration Verified | Owner administrator only. | academics.spec.ts | 200 | 400 401 403 404 409 |
| Devices | DevicesController.cs:30 | Devices.CheckIn | POST | /api/devices/{id:guid}/check-in | Device header | DeviceReceipt | Machine · device proof | No human cookie, valid rotating proof, active owner | None | Excluded | Not Tested | Machine only. Rotating credential. No browser cookies. | Source inspection | 200 | 401 429 |
| Demo | AttendanceController.cs:16 | Demo.Issue | POST | /api/admin/demo/cards | IssueCard | CardInfo | Administrator · demo | DEMO- and 4–24 uppercase letters or digits, positive eligible studentId | None | Excluded | Not Tested | Gated Development demo only. | Source inspection | 200 | 400 401 403 404 409 |
| Demo | AttendanceController.cs:19 | Demo.Change | PUT | /api/admin/demo/cards/{id:long} | ChangeCard | CardInfo | Administrator · demo | Supported status and active link. Released maps to Inactive and Revoked to Retired | None | Excluded | Not Tested | Gated Development demo only. | Source inspection | 200 | 400 401 403 404 409 |
| Demo | AttendanceController.cs:22 | Demo.Check | GET | /api/admin/demo/verifier | — | mode, status | Administrator · demo | Private verifier configured | None | Excluded | Not Tested | Gated Development demo only. | Source inspection | 200 | 401 403 404 502 503 504 |
| Demo | AttendanceController.cs:30 | Demo.Enroll | POST | /api/admin/demo/references/{student:long} | Raw JPEG or PNG | Empty | Configured Administrator clerk · demo | X-Demo-Consent confirmed, active card and eligible student, 4 MiB max | None | Excluded | Not Tested | Gated Development demo only. | Source inspection | 200 | 400 401 403 404 409 413 415 422 429 5xx |
| Demo | AttendanceController.cs:33 | Demo.Withdraw | DELETE | /api/admin/demo/references/{student:long} | Path | Empty | Configured Administrator clerk · demo | Existing protected reference | None | Excluded | Not Tested | Gated Development demo only. | Source inspection | 200 | 400 401 403 404 |
| Demo | AttendanceController.cs:36 | Demo.Retry | POST | /api/admin/demo/notices/retry | — | Integer count | Administrator · demo | Missing notices, batch up to 50 | None | Excluded | Not Tested | Gated Development demo only. | Source inspection | 200 | 401 403 404 503 |
| Station | AttendanceController.cs:54 | Station.Scan | POST | /api/station/{device:guid}/scan | ScanRequest | ScanReceipt | Reader · demo · device proof | Paired reader, active DEMO code, sessionId > 0, eligible and in window | None | Excluded | Not Tested | Dedicated station only. No cookies. | Source inspection | 200 | 400 401 403 404 409 429 503 |
| Station | AttendanceController.cs:58 | Station.Capture | POST | /api/station/{device:guid}/capture/{id:guid} | Raw JPEG or PNG | CaptureReceipt | Camera · demo · device proof | Paired camera, pending UUID equals X-Correlation-ID, 4 MiB max | None | Excluded | Not Tested | Dedicated station only. No cookies. | Source inspection | 200 | 400 401 403 404 409 410 413 415 422 429 502 503 504 |
| Attendance | AttendanceController.cs:66 | Attendance.Mine | GET | /api/attendance/mine | — | AttendanceView[] | Student | Derive student from account | None | Personal history and recorded mark counts | Integration Verified | Recorded statuses only. No denominator for attendance rate. | academics.spec.ts | 200 | 401 403 |
| Attendance | AttendanceController.cs:69 | Attendance.Notices | GET | /api/attendance/notices | — | NoticeView[] | Student | Own notices only | None | Personal attendance notifications | Integration Verified | Read-only attendance notices. No read state. | insights.spec.ts | 200 | 401 403 |
| Attendance | AttendanceController.cs:73 | Attendance.Roster | GET | /api/attendance/sessions/{session:long} | Path | AttendanceView[] | Teacher | Assigned session only | None | Teacher class recorded marks | Integration Verified | Existing records only. No eligibility list. | academics.spec.ts | 200 | 401 403 |
| Attendance | AttendanceController.cs:77 | Attendance.Correct | POST | /api/attendance/{id:guid}/corrections | CorrectionRequest | Empty | Teacher | Assigned uncancelled class, permitted different status, nonblank reason ≤500 | None | Excluded | Backend Blocked | Applies immediately. Block pending-review workflow. | Source inspection | 200 | 400 401 403 409 |
| app | app/__init__.py:40 | app.health | GET | /health | — | Service, feature version, status and model state | Private service key | Valid service key | None | Excluded | Not Tested | API to service only. No web client access. | Source inspection | 200 | 401 500 |
| routes | app/routes.py:71 | routes.enroll | POST | /v1/enroll | Multipart image | Version, UUID, 128-element feature | Private service key | Authenticated, valid UUID, one supported file, one detected face | None | Excluded | Not Tested | API to service only. No web client access. | Source inspection | 200 | 400 401 413 500 |
| routes | app/routes.py:77 | routes.verify | POST | /v1/verify | Multipart image and reference_feature | Version, UUID, similarity | Private service key | Same checks plus one finite 128-element reference | None | Excluded | Not Tested | API to service only. No web client access. | Source inspection | 200 | 400 401 413 500 |

## ASP.NET wire contracts

Sources are `Contracts/Access.cs`, `Contracts/Foundation.cs`, `Contracts/Attendance.cs` and the named service methods. These are field names, without values. A question mark marks a nullable field. “Path” means route parameters only. “Empty” means the client must allow a successful response with no JSON body. Path constraints specify the identifier type and are not literal URL characters.

| Request | Fields or format |
|---|---|
| LoginRequest | `email` (valid email, max 254), `password` (required, max 128). |
| ProvisionRequest | Login fields plus `role` and conditional `institutionalId` (max 48, starts with a letter or digit, then letters, digits, dot, underscore, slash or hyphen). Active eligible record required for Student and Teacher. Omit link for staff. |
| ChangeRoleRequest | `role` from the five exact role strings. Service permits a different staff role only for an active unlinked account other than self. |
| ChangePasswordRequest | `currentPassword`, `newPassword`. The new value must meet Identity policy and differ from the current password. Confirmation stays in the form. |
| RecoveryRequest | `email`, `password`, `token`. The field is `password` here, unlike the change-password operation. |
| OfferingQuery | Required `term` up to 32, begins alphanumeric, then alphanumerics, dots, underscores or hyphens. Optional `limit` 1–100, default 25. |
| RegisterDeviceRequest | `name`, `type`. Name starts with a letter or digit. Type is Reader or Camera. |
| IssueCard / ScanRequest | `code` plus positive `studentId` for issue or positive `sessionId` for scan. Code starts with DEMO- and has 4–24 uppercase alphanumerics after the prefix. |
| ChangeCard | `status` accepts Active, Inactive, Lost, Suspended, Replaced, Revoked or Released subject to transition rules. |
| CorrectionRequest | `status` accepts Present, Absent, Late, On Leave or Pending Review. `reason` is required. **The service changes the record immediately even if the status label is Pending Review.** |
| Machine requests | `X-Device-Credential` proof. Capture also requires `X-Correlation-ID` matching its path ID. Image bodies are raw bytes to ASP.NET. Demo enrollment needs `X-Demo-Consent` set to confirmed plus clerk authorization. |

| Response | Returned fields |
|---|---|
| HealthResponse / CsrfResponse | `status` / `requestToken` respectively. Readiness can use a 503 HealthResponse. |
| AccountResponse | `id` (GUID), `email`, `role`, `active`, `studentId?`, `teacherId?`. |
| StatusResponse | `active`, `createdUtc`, `lastLoginUtc?`. No session expiry field. |
| ProfileResponse | `id`, `institutionalId`, `displayName`. |
| OfferingResponse | `id`, `courseCode`, `sectionCode`, `termCode`. |
| SessionResponse | `id`, `offeringId`, `startUtc`, `endUtc`, `cancelled`, `opensUtc`, `closesUtc`, `active`. Active refers to the attendance window. |
| AttendanceView | `id` (GUID), `sessionId`, `studentId`, `recordedUtc`, `status`, `mode`. Projection uses DEMO MODE. There is no attendance method or face outcome field. |
| NoticeView | `recordId`, `createdUtc`, `status`. The status comes from the joined attendance record. |
| DeviceResponse | `id`, `name`, `type`, `ownerId`, `registeredUtc`, `lastSeenUtc?`, `revokedUtc?`. |
| DeviceReceipt / CardInfo | `id`, `credential` for a device receipt. `id`, `status`, `studentId?`, `mode` for card info. |
| ScanReceipt / CaptureReceipt | `correlationId`, `expiresUtc`, `mode`, `nextCredential` for scans. `recordId`, `status`, `mode`, `nextCredential` for captures. Keep receipts out of portal state. |

## Integration boundaries and errors

- Academic reads return ordered arrays for enrollments, assignments and sessions. Teacher classes require an assigned offering and are filtered to the current teacher. The roster projects **existing marks**. It cannot determine which missing students were absent. Record and notice lists use descending time.
- The private `Infrastructure/FaceClient.cs` makes authenticated loopback requests. Flask uses a service credential, UUID correlation for the two POSTs and multipart image input. Enroll returns `feature_version`, `correlation_id` and a protected-workflow feature vector. Verify accepts the reference separately and returns `similarity` with the version and correlation. Health returns service, version, status and model state. No direct React integration is appropriate.
- `Middleware/ApiErrors.cs` uses Problem Details with optional validation errors and a trace identifier. Handle 400 input, 401 authentication, 403 authorization, 404 unavailable, 409 conflict, 410 expired scan, 413 too large, 415 unsupported format, 422 rejected verification, 429 rate limit and 5xx dependency failures. A 409 can cover a duplicate or a state conflict. Do not assume each 409 has the same meaning.
- Sensitive endpoints have a shared per-address fixed-window limit of 60 requests per minute. Timeout, offline, cancellation and ambiguous write outcomes need separate handling. Read back before offering a retry for uncertain writes. Individual operations may have additional error responses. Transport, antiforgery, request-size, routing and server errors can also occur.
