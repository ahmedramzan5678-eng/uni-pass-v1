# Stage 4 verification matrix

13 December 2026 · UniPass · Windows x64

Each row describes a requirement or scenario. Several rows can share an automated test. Totals for runner cases belong to the verification report. PASS covers the stated test and fixture only. BLOCKED identifies an external dependency. NOT IMPLEMENTED marks an absent capability. NOT TESTED marks a scenario without a completed check. FR numbers refer to the existing UniPass SRS, with the five roles, online demonstration restrictions and exclusions in the current project brief taking precedence. FR-17 is excluded.

## Repository, persistence and runtime

| Feature | Test case | Expected result | Actual result | Status |
|---|---|---|---|---|
| Source preservation | Compare hashes and move map | Account for all originals | 82 primary files backed up, historical archive hash matched, zero removed | PASS |
| Solution and references | Restore and build both projects after moves | No compile or restore failure | Two projects built, no warnings or errors | PASS |
| Database selection | Inspect SqlSandbox, actual EF options and database name | Use only generated test catalogs | Local Express, integrated security and expected database confirmed. DemoRig compares all options and DB_NAME() | PASS |
| Fresh database | Run all migrations on empty SQL | Current schema | Four migrations, all five roles present | PASS |
| Upgrade | Migrate a copy with populated earlier schema | Preserve earlier data | Synthetic student survived upgrade. Prior identity migration suite also passed | PASS |
| Interrupted migration | Roll back before COMMIT, run idempotent upgrade twice | Safe recovery and one history entry | Three history rows after rollback, four after repeat | PASS |
| Seed | Run twice, collide identifiers and try Production | Idempotent, restricted and transactional | Existing tests passed, no demo users created by seed | PASS |
| Constraints | Direct duplicate, null and restricted delete attempts | SQL refuses invalid rows | Duplicate errors 2601 or 2627, null 515 and FK 547 | PASS |
| Index and relationship review | Check history, key columns, unique student and session, enabled FKs | Schema matches model | 22 app tables, 27 trusted FKs, unique index present, no EF drift | PASS |
| Database unavailable | Health and error middleware | Liveness independent, readiness fails safely | Readiness 503 when unavailable, sanitized problem details | PASS |
| Transaction interruption | Inject failure after EF save before commit | No partial attendance, audit, notice or key rotation | 503, no partial rows, expired claim replaced by one successful capture | PASS |
| Restore rehearsal | Checksum, real restore, consistency and test upgrade | Existing counts retained | Restore and CHECKDB passed before deployment, copy removed | PASS |
| Deployed health | Run API, poll alive and ready, query protected resource | Ready and anonymous access denied | 200, 200 and 401 respectively, port released | PASS |
| Cleanup | Compare test manifests and SQL catalog list | No leftover test database | All tracked databases absent on final check | PASS |

## Access, security and API

| Feature | Test case | Expected result | Actual result | Status |
|---|---|---|---|---|
| FR-01 Identity | Login, incorrect password, repeated failures | Valid session or lockout | Real Identity login and lockout checks passed | PASS |
| Session lifecycle | Expiry, logout and cookie replay | Session stops working | Test clock expiry and replay denial passed | PASS |
| Browser security | Cookie flags, CSRF, forged cookie, missing request token | Reject forgeries | Session tests passed, reference POST without token returned 400 | PASS |
| Password lifecycle | Change, security stamp, restart and recovery | Invalidate old session and reject reused code | Session and recovery tests passed | PASS |
| FR-02 Roles | Student, Teacher, Administrator, Security Staff and Librarian | Direct API enforces each policy | Five roles only, resource owner and cross-role checks passed | PASS |
| Role assignment | Provision with valid links, remove role, deactivate | Validate identity and invalidate stale permission | Account lifecycle and schema limits passed | PASS |
| FR-33 Deactivation | Deactivate student during an open attempt | No capture after deactivation | 403, no mark | PASS |
| Record access | Second student and unassigned teacher | No alternate roster, corrections or notices | Empty own views, 403 on other resources and 400 on query override | PASS |
| Privileged functions | Other administrator attempts enrollment and withdrawal | Clerk identity required in addition to role | 403 for both requests | PASS |
| Machine authentication | Missing or wrong credentials, cookie mixing, device type | Deny without correct machine and credential | 401 or 403, no attendance | PASS |
| Device control | Cross-owner pair, rotation, concurrent check-ins and revocation | Only one current credential and one responsible owner | Mismatched pair rejected and credential races and revocation passed | PASS |
| Rate limit and transport | Production cleartext and 61 sensitive calls | Reject HTTP and throttle excess | 400 and 429, independent health available | PASS |
| API validation | Invalid filters, body fields, identifiers, status, missing reason | Consistent client error | 400 on validation, 409 on duplicates, denied out-of-scope IDs | PASS |
| API contract | Response schemas, exception handling and cancellation | Typed receipts, safe failure bodies and cancellation propagation | API contract and verifier tests passed | PASS |
| Secrets and logging | Inspect configs and source, check error output and verifier key leakage | No real secret, vector, raw image or credentials in reports | No exposed credential identified in reviewed code. Key absent from verifier stderr. Sensitive fields excluded from application audits | PASS |
| SQL input | Inspect user-input access paths | Parameterized access | EF LINQ in application paths. Direct DDL and constraint probes confined to fixtures and migrations | PASS |
| Dependencies | Review NuGet including transitive dependencies, pip check and Python advisory scan | No reported findings | Checks passed for audited .NET and Python environments | PASS |
| External security assessment | Independent deployment and infrastructure assessment | Institutional signoff | No deployment-level assessment conducted | NOT TESTED |

## RFID, verifier and attendance

| Feature | Test case | Expected result | Actual result | Status |
|---|---|---|---|---|
| FR-05 Card issuance | Register five codes to five students | Distinct active links | Five cards and five distinct students | PASS |
| Card duplicates | Same code and second active assignment | Deny both | 409, still five cards | PASS |
| Card lifecycle | Release and reissue, then lose or revoke | Preserve history and block reuse of lost credentials | Two historical assignments, one open after release. Lost reactivation and reuse rejected | PASS |
| FR-06 RFID validation | Malformed, unknown, inactive, suspended, lost and revoked cards | No scan authorization | 400 or 403, rejection audited | PASS |
| Simulator | Valid reader and eligible card | Explicit DEMO MODE and short transaction only | 90-second UUID and rotated credential, no attendance yet | PASS |
| Physical RFID | Read a real credential and verify reader identity | Hardware acceptance | Adapter and compatible reader absent | BLOCKED |
| FR-07 Consent | Enroll without confirmation, then with confirmed clerk approval | Require approval and protect reference | 400 without consent. Protected reference stored with revision and clerk | PASS |
| Withdrawal | Delete reference during inference and after attendance | Prevent new use, preserve valid records | 403 on pending capture, reference removed and earlier attendance preserved | PASS |
| Service startup | Real Python imports, model initialization and Waitress health | Authenticated local availability | Health 200, incorrect service key surfaced as 503 | PASS |
| Private boundary | Inspect client and receiver | Loopback, authenticated, no browser cookies, no SQL writes by Python | Client checks and architecture review passed | PASS |
| Images | Valid supplied fixture, empty, invalid bytes, corrupt JPEG, disguised BMP, extra files | Only supported inputs proceed | Valid JPEG accepted. Invalid and extra files rejected by relevant layers | PASS |
| Image size | Oversize input to C# validator | Reject over 4 MiB | 413 in explicit validator | PASS |
| No face and nonmatch | Empty scene and controlled comparison | No usable positive decision | No-face test passed. Negative metric and low-score API cases passed | PASS |
| FR-08 Verification | Same-fixture comparison with actual YuNet and SFace | Valid versioned score and UUID | Waitress, C# and browser paths passed | PASS |
| Verifier protocol | Unset key, missing result, malformed data, wrong version or UUID, unknown field, invalid score | Reject untrusted response | 502 for invalid contract and 503 for missing key | PASS |
| Network and timeout | Simulated network failure and delayed handler | Map safely without attendance | 503 and 504, failed attempts never marked | PASS |
| FR-09 Dual check | Valid scan plus matching capture | C# alone commits Present | One official record, audit and in-app notice | PASS |
| Missing threshold | Clear demo threshold | Refuse to guess | 503 and no attempt | PASS |
| Class window | Check minutes −31, −30, +20 and +30 relative to start | Active only inside fixed half-open interval | Closed, open, open, closed. Cancelled class denied | PASS |
| Expiry | Submit at 91 seconds or reach 90 seconds during comparison | No expired mark | 410 before and during verification | PASS |
| Binding | Wrong capture UUID or reader key used as camera | Reject and preserve empty attendance | 400 and 401 | PASS |
| Revalidation | Revoke reader during inference or suspend assigned card before submission | Block stale authorization | 403 and no record | PASS |
| Mismatch cap | Five failed matches with replay and a sixth scan | Count distinct failures once, stop further automatic attempts | Five mismatches, each replay 409 and next scan 409 | PASS |
| Duplicate mark | Replay receipt transaction or rescan same session | Conflict, one row | 409 with duplicate message for rescan, one record | PASS |
| Race | Five simultaneous submissions | Exactly one successful commit | Single 200, one record and one attendance audit | PASS |
| FR-10 Corrections | Assigned teacher changes Present to Late with reason | Require actor, history, reason and audit | Empty reason 400, authorized change 200, repeat 409. Both states, teacher and audit verified | PASS |
| FR-11 Views | Authorized teacher roster and student history | Scoped classes and own records | One authorized record, wrong users denied | PASS |
| FR-22 Notice failure | Interrupt separate notice save, retry twice | No attendance loss or duplicate delivery | One mark survived, retries delivered one and then zero notices | PASS |
| Lost acknowledgement | Discard receipt after commit and reuse old device key | Reject stale replay, permit authoritative check | 401 and one Present in teacher roster | PASS |
| Load sample | 20 simultaneous authorized reads | All successful | 20 HTTP 200 responses, p95 153.6 ms in one local run | PASS |
| Production throughput | Timed campus-scale load with actual terminals | Representative latency and capacity evidence | No sustained deployment benchmark | NOT TESTED |

## Camera and browser

| Feature | Test case | Expected result | Actual result | Status |
|---|---|---|---|---|
| Station isolation | Development enabled, disabled and Production. Untrusted HTTP | Serve only eligible development assets | HTTPS 200 for enabled sandbox, 404 when disabled or Production, untrusted HTTP 400 | PASS |
| Mobile layout | Desktop Chrome at 390 × 844 with touch emulation | No horizontal overflow, camera restricted to origin | Secure loopback context, width and policy checked | PASS |
| Navigation and inputs | Switch between station views, try empty fields | Correct controls, disabled capture and native validation | Both modes switched, required fields enforced | PASS |
| Camera errors | Inject permission denied and no front camera | Specific guidance | Both messages displayed | PASS |
| Capture | Synthetic front-camera stream, reader scan, JPEG upload | Real API and local Python receipt | Chrome reported attendance recorded, SQL verified one row | PASS |
| Loading and expiry | Hold capture, return 410 and malformed 200 | Disable repeat submission and refuse false receipt | Busy controls and error feedback confirmed | PASS |
| Failure feedback | Offline submit, transport abort and injected 504 | No false success, warn about uncertain outcome | Offline, record check and timeout messages shown | PASS |
| Invalid credentials | Invalid camera credential against API | Deny and clear key | Rejection shown, credential cleared | PASS |
| Cleanup | Track release, storage and reset | Stop stream and clear sensitive state | Ended video track, empty browser storage, reset without JavaScript errors | PASS |
| Android Chrome | Actual OS permissions, TLS trust, camera quality, release and network recovery | Dedicated handset acceptance | No attached Android phone or real camera session. Requires approved device, trusted HTTPS and test protocol | BLOCKED |
| Biometrics | Liveness, anti-spoofing and supervised false accept or reject evaluation | Validated controls and calibration | No liveness implementation and no operational threshold | NOT IMPLEMENTED |
| Biometric evaluation | Representative volunteer or otherwise approved evaluation | Quantified results on real inputs | Only supplied synthetic image authorized for these runs | BLOCKED |

## SRS coverage beyond tested paths

| Feature | Test case | Expected result | Actual result | Status |
|---|---|---|---|---|
| FR-03 Student | Own profile, institutional ID and linked account | Correct scoped identity | Authorized reads and account links verified | PASS |
| FR-03 Student maintenance | Create, edit, search and deactivate person records | Full staff workflow | Only fixture creation, linked users and scoped reads | NOT IMPLEMENTED |
| FR-04 Teacher | Own profile, course and assigned roster | Correct assignments | Teacher and classroom authorization tests passed | PASS |
| FR-04 Teacher maintenance | Maintain staff profiles and assignments | Administrative workflow | No complete maintenance API or UI | NOT IMPLEMENTED |
| FR-05 Teacher credentials | Assign and replace a teacher card | Credential lifecycle for teachers | Current demo assigns student cards | NOT IMPLEMENTED |
| FR-07 Reference lifecycle | Real consent, replacement and disposal policy | Approved end-to-end lifecycle | Demo withdrawal and re-enrollment only, no institutional disposal workflow | NOT IMPLEMENTED |
| FR-10 Session management | Create, reschedule, cancel with reason and compute absences | Full staff and attendance lifecycle | Fixed-window data and cancelled-session guard exist, no management workflow | NOT IMPLEMENTED |
| FR-12 Gate events | Entry and exit by location | Authorized access records | No gate module | NOT IMPLEMENTED |
| FR-13 Security alerts | Review suspicious entry | Alert workflow | No entry-alert workflow | NOT IMPLEMENTED |
| FR-14 Library catalog | Catalog search and maintenance | Item operations | No library catalog | NOT IMPLEMENTED |
| FR-15 Circulation | Issue and return | Eligible borrower and due date | No loans | NOT IMPLEMENTED |
| FR-16 Overdues | Overdue reminders | Configured reminders | No overdue processing | NOT IMPLEMENTED |
| FR-18 Student app | Personalized mobile service | Student self-service frontend | Device station only | NOT IMPLEMENTED |
| FR-19 Dashboards | Five role dashboards, login, logout, navigation, visibility | Role-specific human UI | Identity API tested. Dashboard and human login pages absent | NOT IMPLEMENTED |
| FR-20 Timetable | Read assigned sessions and active status | Scope plus fixed times | Student timetable and window tests passed | PASS |
| FR-20 Scheduling | Manage rooms, section schedules and assignments | Staff scheduling | No complete scheduling editor or write API | NOT IMPLEMENTED |
| FR-21 Leave | Submit, approve and suppress absence | Audited workflow | Status vocabulary only | NOT IMPLEMENTED |
| FR-22 General delivery | Cross-module configurable delivery | Multi-event notification channels | Attendance in-app notices and retry only | NOT IMPLEMENTED |
| FR-23 Analytics | Summaries by class, date and student | Authorized measures | No aggregate analytics | NOT IMPLEMENTED |
| FR-24 Prediction | Advisory risk estimates | Approved dataset and validation | No model or automated authorization decision | NOT IMPLEMENTED |
| FR-25 Visitors | Register visitor and track pass | Visit workflow | No visitor records | NOT IMPLEMENTED |
| FR-26 Complaints | Submit, assign and resolve | Case lifecycle | No complaint workflow | NOT IMPLEMENTED |
| FR-27 Offline queue | Persist unconfirmed events | Protected queue | Explicit online-only behavior | NOT IMPLEMENTED |
| FR-28 Synchronization | Replay offline events safely | Offline conflict handling | Online duplicate protection only | NOT IMPLEMENTED |
| FR-29 Reporting | Filter and export | Scoped export | Attendance read endpoints only | NOT IMPLEMENTED |
| FR-30 Audit | Check security, rejected scans, recording and corrections | Traceable actions | SQL event records and correction actor verified | PASS |
| FR-30 Audit operations | Authorized audit search, retention and review | Operational oversight | No complete review and retention workflow | NOT IMPLEMENTED |
| FR-31 Sync status | Pending counts and last synchronization | Operator visibility | No sync service or UI | NOT IMPLEMENTED |
| FR-32 Exception review | Fifth failure routing, teacher dispositions and manual verification | Audited review | Automatic stop implemented, manual workflow absent | NOT IMPLEMENTED |
| FR-33 Offboarding | Revoke all linked credentials and institutional access | Coordinated departure | Account deactivation and separate card and device controls only | NOT IMPLEMENTED |
| FR-34 Preferences | Manage optional channels | Preferences with mandatory exceptions | No preferences module | NOT IMPLEMENTED |
| FR-35 Consistency | Deactivate, revoke or withdraw during verification | Revalidate linked resources | Existing integrated paths refused stale claims | PASS |
| FR-35 Campus consistency | Propagate changes across all services | All modules synchronized | Incomplete module set | NOT IMPLEMENTED |
| FR-36 Settings | Manage approved institutional options | Authorized administrative configuration | Process settings and fixed window only | NOT IMPLEMENTED |
