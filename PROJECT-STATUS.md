# UniPass 1.4.0 · Android pilot

26 December 2026 · Offline phone demonstration

[Walkthrough and device checklist](PHONE-DEMO.md)

* Native Android NFC-A / ISO-DEP reader mode and a foreground, unlocked, non-payment HostApduService exchange one fictional pass. The app checks NFC and HCE separately. QR scanning works independently. NFC and camera hardware are optional for opening the existing portal.
* The reader captures individual frames on request. It uses YuNet and SFace locally with a demonstration cosine threshold of 0.50. The reader's native flow can transfer one successful result into its isolated offline WebView. No access to live campus records or phone-to-phone backend sync is provided.
* Verified in software with 113 Java assertions, 16 endpoint examples, 32 web unit tests, lint, formatting, build, both versions of the Chromium five-role journey, a mocked native receipt for each method and an invalid result, and failure and reconnect scenarios. Synthetic desktop OpenCV checks covered an illustration and blank frame. Physical NFC, camera, Android permission behavior, native JNI execution, device installation and accuracy remain unverified.
* On Linux build the web portal, verify the two face models with the existing helper, then run `bash test-mobile.sh` and `bash Build-Evaluation.sh` in unipass/src/UniPass.Android with the SDK and signing environment below. The scripts verify OpenCV Android 4.12.0 and ZXing Core 3.5.3 from Maven Central. Licenses are in app/src/main/assets/notices. The updated Windows debug path is untested. No Windows installation was changed.
* For each of NFC, QR and INVALID set TAP to that value when running `node tests/offline-android.cjs` in the web project after building. Omit TAP for the full offline simulator suite.
* No migration beyond InvitationDispatch is required. The server and Python service are unchanged from 1.3. See the earlier test record below. Windows, device acceptance and real deployment remain separate.

Pilot 1.4.0 APK SHA-256

`668d01cd86d31d994362445ce13a52592e1d61aa3bdb7550b395fa836e537ee1`

The APK has the same signing certificate as Pilot 1.3.0. The signing key is excluded.

---

## Historical baseline · UniPass 1.3.0

26 December 2026 · Evaluation only

## What changed

* Both offline demos include a simulated RFID and face comparison in Administrator → Attendance. A successful match updates the class, student notification and sample audit history. Five failed comparisons require review. All demo state resets when the demo closes.
* The signed-in account can read its 20 most recent permitted account events. The API selects the account from the authenticated session. No administrator search is exposed through this endpoint.
* Invitation mail includes optional authenticated STARTTLS delivery with retry limits, delivery status, manually confirmed bounces and operator-initiated recovery. No external relay is configured. See [operator notes](unipass/docs/MAIL_DELIVERY.md).
* The API now accepts the report snapshot query used by the app. The verifier checks model files at startup, rejects malformed inputs and clears working buffers after use. The Android host recovers to setup if its web renderer exits.

## Database compatibility

Use the matching backend. The eighth SQL Server migration, 20261225191056_InvitationDispatch, adds delivery metadata and an index. The delivery archive contains a review script for a test catalog already at CampusLinks. Check the target and backup first. The launcher checks the version without applying migrations. The schema was checked against EF metadata and an idempotent upgrade script generated. No Windows database was changed.

## RFID and attendance

The station accepts registered uppercase DEMO- identifiers with 4–24 ASCII letters or digits. The software keeps leading zeros. It refuses arbitrary physical card numbers. No reader model, campus card technology, driver or identifier mapping has been confirmed. The role APK does not operate as an RFID reader or camera station.

The intended flow starts with an authenticated reader and eligible class session. A successful simulated scan starts a transaction with a 90-second deadline. The paired camera submits evidence separately. The server checks the active assignment, class window, reference and duplicate rules before writing attendance. A scan alone never means Present. After a connection failure check the official record before a new attempt. No automatic write replay is provided.

| Card action | Stored status | Assignment |
|---|---|---|
| Suspend | Suspended | Kept, scan blocked |
| Deactivate | Inactive | Kept, scan blocked |
| Release | Inactive | Ended, eligible for a later issue |
| Lost or replaced | Lost or Replaced | Ended, direct restoration blocked |
| Revoke | Retired | Ended, direct restoration blocked |

The RFID models missing from the source were restored to match the existing migrations. No new migration is required for that repair. The API now validates demo codes both at request binding and in the card service. The station closes the preview on a disconnect and handles late permission responses, duplicate requests and reset during a scan.

## Evidence for this revision

| Area | Result | Scope |
|---|---|---|
| .NET 10 API and tests | 83 passed, 32 skipped | Includes 22 card checks, EF migration parity, SQL translation for 15 admin and two library reports, role restrictions, API host startup, anonymous access denial, private Waitress round trip. SQL Express integration was skipped. |
| Python verification | 37 tests and 3 subtests passed | Pinned YuNet and SFace models, synthetic illustration, HTTP responses and error handling. |
| Web | 32 unit tests passed | TypeScript production build, formatting and lint passed. Concurrent requests no longer expire a replacement session. |
| Five-role demo | 55 screens exercised in Chromium | Pass flip, leave approval, complaints, notices, visitor authorization, entry, exit, loan and return. No campus API requests. |
| Reports | CSV, XLSX and PDF opened or parsed | Urdu checked in all formats. Arabic-script PDF runs are rendered as images. Use XLSX or CSV for editable text. Live reports request a single bounded, serializable read of up to 2,000 rows. Live load and lock behavior remain unmeasured. |
| Network and roles | Simulated in Chromium | All five roles exercised initial outage, rejected login, confirmed login, interruption, recovery and expiry. Separate synthetic station disconnect and delayed reply checks passed. |
| Android | APK signature v3 and alignment verified | 52 embedded web files match the production build. Four private endpoints accepted, twelve invalid examples rejected. Native installation, renderer recovery and physical launch remain untested. |

The portable integration tests use an isolated SQLite schema and synthetic row versions. They exercise all five roles through the ASP.NET test server, enrollment and attendance through the real local Python verifier, card suspension, duplicate rejection, report paging, the 2,000-row export limit, invitation redemption, session revocation and code rotation. They cannot establish SQL Server locking behavior. The separate local STARTTLS run repeated 11 mail tests, including two messages to a temporary authenticated relay. These 11 are included in the API count.

The automated axe scan found no violations under its selected WCAG A and AA rules on 55 Chromium mobile demo routes. Manual screen-reader and device testing remain open.

The synthetic drawing produced a valid face feature. This verifies interoperability and illustrates that recognition alone does not establish liveness. No claim about real-world biometric accuracy, spoof resistance or volunteer acceptance follows from these tests.

## Required before campus use

1. Run all 32 environment-gated tests on a disposable SQL Express instance following the test guide. Confirm simultaneous issuance, one active assignment, lost and replaced cards, withdrawal, duplicate taps, credential rotation, session expiry and a complete scan-to-record transaction. Run load and soak checks for the report changes.
2. Confirm the issuer's technology, driver, identifier stability, byte order, leading zeros and any randomized identifiers with a loan unit. Implement the approved station-side reader adapter. Never convert a physical UID into a demo code. All 13 [hardware acceptance cases](unipass/docs/Testing/HARDWARE_ACCEPTANCE_TEST_PLAN.md) remain open. See the [integration specification](unipass/docs/Architecture/HARDWARE_INTEGRATION_SPECIFICATION.md).
3. On a real phone, check installation, role switching, system Back, insets, font scaling, TalkBack, exports, reconnect, expiry and trusted LAN HTTPS. Exercise the separate Android Chrome station with managed camera permissions. Repeat the full password and session matrix against the real API.
4. Confirm institutional consent, retention, deletion, accessibility, supervised volunteer evaluation, independent nonmatches and liveness controls. Obtain a decision on account reactivation and private operator procedures. Test the approved provider with controlled inboxes, temporary rejections and actual bounce reports. The local development mailbox remains the default.
5. Complete the six production readiness areas, including hosting, least-privilege database access, secret rotation, monitoring, recovery, provider approvals and launch testing. Arrange team-controlled release signing. The pilot signing key and workstation secrets are excluded. No production deployment, hardware purchase or Windows setup was performed in this revision.

Earlier dated reports under UniPass-Deliverables are historical. The previous physical-phone results and completion percentages have not been carried forward as evidence for this release.

## Reproduce the checks

Work from the unipass folder. The offline artifacts can be used without this setup. For source builds, use the repository SDK band, CPython with the pinned dependencies, Node 22.13 or newer and a Chromium executable. Examples below use a POSIX shell.

```sh
dotnet tool restore
dotnet restore tests/UniPass.Tests/UniPass.Tests.csproj --locked-mode
python3 -m venv .venv
.venv/bin/python -m pip install -r src/UniPass.FaceService/requirements-test.txt
.venv/bin/python src/UniPass.FaceService/model_files.py --download
(cd src/UniPass.Web && npm ci)
bash tests/check-software.sh
```

The Linux check script needs JDK 21 and OpenSSL. Set CHROMIUM_PATH to a local Chromium executable if Playwright Chromium is unavailable. The model helper fetches missing files from OpenCV Zoo, checks length and SHA-256 and leaves existing local files intact. Without --download it only verifies. The supplied avatar is synthetic test artwork.

For the evaluation APK, build the portal first. Use Android platform 36, build tools 36.0.0, JDK 21, zip and OpenSSL. Supply ANDROID_HOME, UNIPASS_ISSUER pointing to a public DER certificate, UNIPASS_KEYSTORE pointing to a private PKCS12 test keystore outside the repository and UP_SIGN_PASS through the private build environment. Run bash Build-Evaluation.sh in src/UniPass.Android. A differently signed build cannot update an existing pilot installation in place. The original team packaging process remains separate.

## Build identity

APK SHA-256

`a3acd26dceb3391289b20a48a370d7fa07dc25e53256905e86b81ed714ebe966`

Development signer certificate SHA-256

`75fa72c18a54d37d0b83650959307debb47ea7b78cdaa7921ad621d5e75ff104`
