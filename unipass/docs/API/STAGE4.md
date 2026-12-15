# Stage 4 operator and integration guide

## Pre-hardware update · 14 December 2026

The camera, scanner and FaceService contract remains valid. For current installation use [the startup guide](../../LOCAL_STARTUP_GUIDE.md). POST attendance/{id}/corrections now creates a pending request. The Administrator decides using POST portal/decide with id, status and decision. A recorded station mark, teacher verification and correction are distinct audited operations. For the current inventory see [the API register](../../src/UniPass.Web/docs/API_INTEGRATION_REGISTER.md).

---

## Boundaries

This is a supervised, online **DEMO MODE** integration. Use the supplied synthetic test image only. Do not capture real students, staff or visitors. Simulated cards, a desktop media fixture and a fixture-only comparison threshold cannot establish hardware, liveness or accuracy. No physical Android acceptance, production credential provisioning or institutional deployment is implied.

## Isolated setup

The retained UniPassFrontendTest already has its accounts, academic graph and migrations. Skip seeding and provisioning there. The next steps describe a separate, expressly authorized new environment.

1. Use a separately authorized local SQL Express demo database. Point the API and EF at it using the process setting `ConnectionStrings__UniPass`. Confirm the target in SQL before running reviewed migrations. Never use UniPassDevelopment for demo data. Check all six migrations through VisitReview. The original Stage 4 database alone cannot run the new services. With ODBC sqlcmd use uppercase `-I` for quoted identifiers and `-b` to stop on errors. Never automate migrations on server startup.
2. Select Development. Use the README's restricted terminal procedure to bootstrap a dedicated operator on that empty database. Run `dotnet run --project src/UniPass.Api -- --seed-demo` once. The first scheduled class starts in the current UTC minute. The second starts the following day. Repeating the seed does not move the original timetable.
3. Use Identity login, antiforgery and Administrator invitations for any required eligible synthetic account. The old password creation route is retired. Keep the operator's account ID from `GET /api/auth/me`. Register one Reader and one Camera from the same responsible administrator session. Use a separate browser profile for station work.
4. Configure `Demo__Enabled=true`, `Demo__ClerkId`, `Demo__CameraId`, `Demo__ReaderId` and a decimal `Demo__MinimumSimilarity` greater than zero and at most one, using the actual provisioned GUIDs. The test-only synthetic threshold is 0.95. There is no implicit operational threshold. Set `FaceService__ApiKey` and Python's `UNIPASS_FACE_SERVICE_KEY` to the same high-entropy temporary value in trusted process environments. Keep credentials out of logs, URLs, commits, browser storage and command arguments. Start the private verifier as described in README and restart the API with the correct settings.
5. Check the verifier through `GET /api/admin/demo/verifier`. Login and administrator writes require the existing Identity cookie and a fresh X-CSRF-TOKEN. Enroll and withdraw are further restricted to the configured clerk. Do not grant a second administrator biometric privileges by role alone.

For an automated demonstration run the live browser test in the testing guide. It creates the isolated identities and paired devices itself, streams only the supplied fixture, and shuts everything down.

## RFID integration

- `POST /api/admin/demo/cards` accepts code and studentId. Use a distinct code for each linked active demo identity. The pattern is DEMO- followed by 4–24 uppercase letters or digits. The reply contains the SQL card ID, current status and mode. A second live assignment or duplicate card returns 409.
- `PUT /api/admin/demo/cards/{id}` accepts status. Active, Inactive and Suspended preserve the assignment. Released ends it and allows deliberate reissue. Lost, Replaced and Revoked close the assignment permanently. Revoked maps to the existing Retired status. Historical assignment IDs stay intact. Granting an active card requires a linked active demo student.
- Use the teacher's permitted assignments and session reads to select the dated offering. Open `/station.html#reader`. Supply the configured reader ID and device credential, session ID and demo code. A successful simulated scan returns a transaction ID for one camera for up to 90 seconds. It creates no attendance row. Transfer only that transaction ID to the paired camera. No physical reader protocol is implemented.
- The machine call is `POST /api/station/{reader}/scan` with code and sessionId in JSON. Send X-Device-Credential without cookies. Device credentials rotate on success. The tab retains the replacement only in memory. Reset or loss of a successful response may require controlled device revocation and registration, followed by updating the paired ID. Do not replay uncertain captures. Check the authorized record first.

## Private FaceService

The typed C# client only connects to 127.0.0.1 using `FaceService__Port` (default 5001). It disables redirects, cookies and proxies. Timeout defaults to 10000 ms. Set `FaceService__TimeoutMs` between 100 and 30000 ms. The API rejects oversized or incorrectly typed capture bytes before sending multipart data. The service authenticates a private key, checks the UUID, detects one face, aligns it and returns a 128-element SFace feature or a comparison score. Responses must match the configured contract version and correlation ID. Unknown fields, invalid scores and malformed responses fail closed.

The clerk sends only an authorized synthetic JPEG or PNG to `POST /api/admin/demo/references/{studentId}` as the raw request body, with the appropriate image Content-Type, CSRF header and X-Demo-Consent set to confirmed. Enrollment requires an assigned active card. The reference is protected with ASP.NET Core Data Protection scoped by student and revision. The endpoint returns no image or vector. Withdrawal uses DELETE on that same route, erases the reference row and invalidates outstanding scans. Protect the key ring independently of SQL backups. Backup retention and physical erasure require institutional policy.

## Dedicated Android camera

Use a dedicated, supervised Android phone and Chrome on a trusted HTTPS origin. Configure the intended hostname, allowed host and matching trusted certificate. Keep Python bound to loopback. Restrict network access to the supervised demo. A phone cannot reach the laptop via the phone's own 127.0.0.1. Never disable certificate validation to get camera access. See [browser camera security and permissions](https://developer.mozilla.org/en-US/docs/Web/API/MediaDevices/getUserMedia).

Open `/station.html` in the provisioned station profile. Supply its camera ID, credential and transaction ID. Enable the front camera, allow access and use Capture and verify only under an approved evaluation protocol. The browser captures one JPEG frame, stops the stream, omits cookies, posts to `/api/station/{camera}/capture/{transaction}` and sends the same UUID in X-Correlation-ID. Only a confirmed receipt displays Present. A denial, camera failure, lost response, expired transaction, offline state or service outage must never be interpreted as confirmation. For an uncertain outcome, consult the teacher's roster before authorizing another attempt. Physical acceptance must cover trusted origin, device custody, denied permission, camera release, image quality, network interruption, expired scans, revocation, latency and recovery on the actual selected phone.

## Recording, correction and notification

The SQL window opens 30 minutes before class start. The implementation treats the closing instant 30 minutes after the start as exclusive. An active session, enrollment, active student and linked account, active card assignment, current reference revision, authorized pair and unexpired transaction are checked before the claim and again before commit. The API releases SQL locks during inference. SQL rowversion protects one claim, and a unique student/session index enforces one result. After five recorded mismatches, new automatic attempts are refused. For unavailable or unsuccessful verification an assigned teacher can personally verify with a reason through POST /api/portal/manual. The server checks the window, eligibility and outstanding attempts.

Students use `GET /api/attendance/mine` and `GET /api/attendance/notices`. Only the assigned teacher can read `GET /api/attendance/sessions/{sessionId}` or post a status label and reason to `/api/attendance/{recordId}/corrections`. This creates a request. Only approval at POST /api/portal/decide changes a mark. History retains the teacher, time, reason, decision and both statuses. Atomic audits omit raw photos, vectors and credentials. A committed record without a notice is pending work. An administrator can retry batches of up to 50 with `POST /api/admin/demo/notices/retry`. Delivery is an in-app notice only. No off-device delivery, general-purpose outbox, face-only marking or offline attendance queue is implemented.
