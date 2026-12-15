# UniPass system architecture

## Pre-hardware update · 14 December 2026

React feature pages now share features/portal with explicit action schemas, data validation and scoped paged queries. ASP.NET Core PortalController is split by responsibility across Portal*.cs. It enforces Identity roles, validates ownership in SQL and commits domain changes, inbox and audit records together. The local mailbox seals invitation delivery with Data Protection. A private operator collects it once. The station remains a separate same-host interface with machine credentials. All face calls pass through C# and loopback Waitress. See HARDWARE_INTEGRATION_SPECIFICATION.md.

---

## Stage 4 integration · 13 December 2026

The integrated demonstration uses the existing single deployment. ASP.NET Core serves the station and controls both machine calls. A Reader credential creates a 90-second attempt bound to the live assignment, student, dated session, reference revision and configured Camera under the same active owner. The Camera submits a bounded raw JPEG or PNG with the same transaction UUID. Browser administration still requires an authenticated role and antiforgery. Machine endpoints refuse cookies and authenticate only with a registered, current device credential. Successful transactions rotate that credential.

The API claims the attempt using SQL rowversion, releases database locks for private inference, then opens a serializable transaction and rechecks eligibility and authority. Only a valid score from the configured private client can reach the automatic presence write. A unique index, FK and optimistic concurrency protect retry paths. Audit, device rotation, attempt and record commit together. A separate in-app notice operation can recover from a delivery error. Sessions and reference protection rely on the application's Data Protection identity and key ring. A different content root must not be assumed to share those keys.

See [the Stage 4 API guide](../API/STAGE4.md) for endpoints, permitted fixtures and limits. The sections below retain the earlier checkpoint and future target design. They do not imply deployment of all modules.

## Identity checkpoint · 12 December 2026

ASP.NET Core owns authorization, DTO projection, validation and writes. Controllers delegate to scoped services. EF Core persists both academic and Identity state through one SQL Server context. The API accepts bounded JSON, rejects unknown and duplicate properties and disallows query overrides. Only the offering lookup accepts query parameters. Exceptions are mapped centrally with trace IDs and sanitized logging. The public health probes never require a user lookup.

ASP.NET Core Identity hashes passwords, tracks failed sign-ins and validates the security stamp, current role, account status and academic link on each session request. The 30-minute session has a fixed expiry. The cookie is HttpOnly and SameSite Strict, with Secure on HTTPS and mandatory HTTPS outside Development loopback. Anti-forgery validation applies to all browser writes including login and recovery. The only exemption is credential-only device check-in, which refuses cookies. Login, recovery and device check-in share a limit of 60 requests per minute per remote address. The JSON API has a 64 KiB Kestrel body limit.

Staff role replacement, account deactivation and device revocation are audited. Deactivation and staff role changes revoke owned devices. Device secrets use 32 random bytes. SQL stores a SHA-256 verifier. An atomic rowversion update rotates it after each successful check-in. Registration and check-in are the only calls returning a fresh device secret. Use protected provisioning and storage on the device. Audit events store only action, GUID actor where known, target, UTC time and correlation ID.

## HTTP access contract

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

## Target communication and authority

| Boundary | Caller and destination | Data and authority |
|---|---|---|
| Student and staff portal | HTML, Bootstrap and JavaScript → same-origin ASP.NET Core Web API over HTTPS | Scoped requests and DTOs for accounts, students, teaching, timetable, leave, library, gates, visitors, complaints, reports and administration. The server derives identity, role and record scope. |
| Attendance station | Registered Android Chrome → C# station endpoints over trusted HTTPS | Only the dedicated classroom phone may submit live front-camera captures. Student self-service sessions have no station authority. Enrollment requires the department clerk’s Administrator account. |
| Reader acquisition | C# simulator or future authenticated physical adapter → C# reader event service | Common event ID, opaque card identifier, reader identity, observation time and requested operation. C# resolves the registered provider, source mode, pairing, card assignment and eligibility. |
| Face processing | C# typed HTTP client → private Python/OpenCV process | An authenticated request carries an opaque correlation ID, a bounded capture and, for comparison, the single authorized template. The verifier performs quality assessment, face detection, feature extraction and one-to-one comparison. |
| Authoritative persistence | C# application services → EF Core → SQL Server | Profiles, protected templates, attempts, verification events, official attendance, corrections, audit and business data. The verifier has no database credentials. |
| Deferred work | ASP.NET Core hosted workers → SQL Server outbox, sync records and projections | Retry durable jobs and deliver notifications after commit. Work carries a stable ID. A worker restart can safely resume processing. |

### C# application structure

Group capabilities by module, with the following responsibilities inside one deployment. Controllers and infrastructure depend on application contracts. Domain rules can be tested independently of HTTP and hardware.

| Layer | Owns |
|---|---|
| API and DTOs | Versioned routes, request/response models, multipart upload limits, media validation, cancellation and HTTP status mapping. Map each accepted input explicitly. |
| Application services | Authenticate devices, authorize resources, orchestrate enrollment, manage reader and attendance transactions, invoke verification, handle corrections, queues, reports and service workflows. |
| Domain models | Person, card assignment, class session, scan, attempt, verification event, official attendance and campus service entities. Express valid status transitions and policy decisions here. |
| Data access | EF Core DbContext, entity configurations, relationships, SQL Server indexes, migrations, concurrency handling and short transaction boundaries. |
| Security and validation | ASP.NET Core Identity, role and resource authorization, device registration/revocation, antiforgery, typed input checks and domain validation. Deny unassigned classes, other students’ records, and unauthorized fields at the API. |
| Middleware and configuration | Consistent problem details, authorized audit context, correlation IDs, rate/size limits and secure configuration. Keep secrets and template encryption keys outside source control and separate from database backups. |

### Internal face API proposal

| Operation | Request and response |
|---|---|
| Health/readiness | Private authenticated readiness check reports API/model versions and whether required models loaded. Return no records or sample captures. |
| Extract enrollment reference | Only the department clerk’s Administrator account may initiate enrollment at registration or later. C# validates student identity, active card assignment and explicit agreement before sending a transient capture. Python returns the quality outcome and versioned vector privately to C#. C# encrypts the template and links it to the student and card assignment. The clerk receives status only and cannot view or download the template. |
| Verify claimed identity | C# sends transaction and capture IDs, image, compatible reference, and approved model/policy version. Python returns the matching IDs, model version, quality, match metric, match outcome, reason, and liveness status if configured. C# validates the response and decides attendance. |

Only C# can call these endpoints. For the initial single-laptop design bind the verifier to loopback, authenticate calls with a service credential and disable request-body logging. Keep the external HTTPS listener separate. Any future cross-host deployment needs an authenticated encrypted service channel. Reject unexpected models, malformed data, mismatched correlation IDs and oversized images. A timeout, unavailable verifier, low quality, or required liveness check with no result leads to an explicit retry/review outcome. Configure timeouts, concurrency and image limits after measurement.

### Classroom transaction

1. The official timetable automatically activates each dated session. The fixed window opens 30 minutes before class starts and closes 30 minutes after it starts. For 9:00 AM the window is 8:30–9:30 AM. The station can display its assigned active class without teacher intervention. C# checks the reader-to-station pairing, room, server time and cancellation state. Use supervised device enrollment and a revocable station credential. Key portability on the actual phone still needs testing.
2. Five unique C# simulator card IDs identify five separate demo students. Each active card resolves to exactly one student and that student’s active enrollment. Bind the short-lived challenge to the student, card assignment, reader, station, class session, expiry and registered source. Keep **DEMO MODE** on inputs, receipts, audit and reports. For an already-marked result, display exactly `Attendance already marked for this class.` A reissued challenge cannot reset the student/session failure count.
3. The authorized phone polls its own pending transaction. Chrome requests camera permission, selects and confirms the front-facing camera, previews and captures one face. If permission is denied, the front camera is unavailable, or several people are in view, show a reason and a retry/review path. Stop tracks and clear the previous student’s display on success, expiry, navigation or cancellation.
4. C# authenticates the submitting station and claims the capture atomically. It obtains the active encrypted reference, decrypts it only for this comparison and calls Python outside the database transaction. The verifier compares against that reference alone. Release raw capture and temporary comparison vectors as soon as processing finishes. Liveness and a similarity score have different meanings.
5. At commit, C# rechecks station authorization, consent, active enrollment/reference, card assignment, class/session status, fixed window, expiry and replay state. Successful automatic verification within the window produces Present, including after scheduled start. Commit the official record, evidence, audit and notification intent together. A retry retrieves the existing receipt. Only one official record may exist per student/session.
6. Log each unsuccessful face verification with a distinct capture ID and minimal reason metadata. On the fifth failure set the case to Pending Review, stop automatic attempts and assign it to that class’s teacher. The teacher may approve or reject. A rejection records the review disposition; any resulting official status requires the applicable approved rule. Retransmission of the same capture does not consume another attempt.

### Teacher actions and attendance states

The five attendance statuses are Present, Absent, Late, On Leave and Pending Review. Late has no automatic assignment rule. Approved leave gives On Leave and prevents absence. The assigned teacher may cancel their own class before or after its scheduled time and must supply a reason. Suppress absences for the cancelled session. If cancellation is retrospective, reconcile effective absences, reports and analytics while preserving the earlier evidence and cancellation history.

When face verification is unavailable or unsuccessful, the teacher may immediately verify the student’s identity in person. Require a reason, record teacher ID and server date/timestamp, mark the decision as manually verified and preserve it in the audit log. Manual approval uses this same evidence. Keep verification method separate from attendance status. Corrections to the teacher’s own classes can be made directly and require a reason, old/new values, actor and timestamp. Preserve the original record and the sequence of changes.

### Biometric lifecycle

Only the department clerk’s Administrator account manages enrollment, suspension, deactivation and deletion. Require explicit agreement from volunteers and institutional authorization and consent for real student biometrics. Minimize raw photographs, encrypt templates and restrict decryption to the authorized backend path. Record enrollment, suspension, verification and deletion events. Withdrawal immediately suspends matching and invalidates in-flight use of that reference. Provide demo-data deletion. Classroom attendance is the only biometric purpose. Personal phones and gate readers cannot submit attendance captures.

If Student B scans Student A’s card, Python compares the station capture with A’s enrolled reference. A at home cannot complete the challenge using a student login. This assumes physical control of the station and sound identity enrollment. Ordinary RGB capture, the station’s IP and GPS alone cannot establish liveness or prevent a compromised endpoint. Calibrate and evaluate any presentation-attack detector separately.

### Peripheral replacement and availability

A future C# reader adapter normalizes the purchased device’s output without dropping significant bytes, attaches registered device identity and calls the existing scan service. Hardware protocol, drivers, reconnect logic and debounce behavior belong in this adapter. A future camera provider implements preview, capture and cleanup and supplies the same bounded capture to the station workflow. Register the device, verify transport, lighting and thresholds, and run provider contract tests before enabling either replacement.

On internet interruption display an internet connection warning and never create an unverified attendance record. Once connected, query the server for any committed receipt before offering a fresh permitted attempt or teacher verification. Keep raw images and templates out of queues and browser caches. Only separately approved event types for other modules may use the offline queue. Authorize each replay, preserve conflict evidence and clear transient data on sign-out.

### Phone deployment acceptance

Use the laptop’s reachable HTTPS name, a matching certificate trusted by the Android phone, and a permitted campus or demo Wi-Fi network. Restrict network exposure to the web entry point. Check name resolution, firewall and Wi-Fi isolation for connection failures. Check browser site permissions and the secure context for camera failures. Record actual Chrome/Android versions, capture success, camera release, and full scan-to-reset latency. A desktop preview does not satisfy this acceptance case.
