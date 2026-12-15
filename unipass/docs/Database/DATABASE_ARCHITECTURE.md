# UniPass SQL Server architecture

## Pre-hardware update · 14 December 2026

The baseline below is extended by CampusOperations and VisitReview. See [the migration review](DATABASE_MIGRATION_REVIEW.md) for dependencies, reviewed DDL risks and safe recovery. The isolated target is UniPassFrontendTest. No automatic schema upgrades or development writes are enabled.

---

## Stage 4 migration

20261213072122_Stage4Attendance adds five tables and eleven restrictive foreign keys. It does not alter the earlier schema. AttendanceAttempts holds the DEMO MODE source, device pair, academic keys, assignment, reference revision, dates, state and rowversion. FaceReferences holds one protected feature per student, the clerk identity and consent time. No photographs are persisted. AttendanceRecords has a unique student/session index, rowversion and composite FK binding attempt, student and session. AttendanceCorrections stores the teacher, before and after status, reason and time. AttendanceNotices uses the record ID as its key, so delivery retries cannot create two notices.

Generate the review script with dotnet ef migrations script IdentityAndDevices Stage4Attendance --idempotent --project src/UniPass.Api --startup-project src/UniPass.Api. Verify history first, take a checksum backup, restore under a unique name with separate files and run DBCC CHECKDB before an authorized deployment. Use SQL client error-stop mode. Verify counts and readiness afterward. Down drops all five tables and their evidence. Never use it to recover a populated deployment. The recovery runbook below still applies.

### Deployment verified on 13 December 2026

UniPassDevelopment has all four migrations. After a checksum backup and a separate successful restore and migration rehearsal, only Stage4Attendance was applied. The 22 application tables have 27 trusted foreign keys. Five existing role rows remain and all other application tables are empty. DBCC CHECKDB passed. EF reports no pending migration or model changes. See [the Stage 4 report](../Testing/STAGE4_REPORT.md) for the retained SQL backup and evidence.

## Previous schema · 12 December 2026

| Order | Migration | Forward and recovery implications |
|---|---|---|
| 1 | `20261211134249_InitialAcademicFoundation` | Existing baseline, eight academic and card tables with seven restrictive relationships. Reverse would delete this foundation |
| 2 | `20261212172508_FoundationAudit` | Adds AuditEvents and actor/time and target/time indexes. ActorId is nullable so an unauthenticated action has no fabricated operator. Reverse deletes the log |
| 3 | `20261212173001_IdentityAndDevices` | Adds AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetRoleClaims, AspNetUserClaims, AspNetUserLogins, AspNetUserTokens and TrustedDevices. Inserts five stable role rows. Reverse drops dependent tables before users and roles and loses credentials, links and device history |

All three history entries were verified on UniPassDevelopment with EF 10.0.16. The last two were added after explicit approval, checksum backup, separate restore and isolated verification. Only the five official role rows and the two EF history entries were inserted. No academic values changed. The restored rehearsal database was removed. The SQL-managed pre-upgrade backup remains in the local instance backup directory.

Accounts use GUIDs. Unique filtered indexes guard normalized username, email, StudentId and TeacherId. The person check permits at most one academic link. The service resolves an active institutional identifier for the corresponding role and rejects missing, mismatched or duplicate links. The FK restricts deletion. A unique UserId on AspNetUserRoles allows one current role. The role check limits names to the official five. Identity subordinate rows cascade within Identity only. The application deactivates accounts instead of deleting them. Login and token key components are limited to 128 characters. A device has a restrictive owner FK, unique active owner/name, type and timestamp checks, a 32-byte verifier and rowversion. A null RevokedUtc indicates current registration. Account and device identifiers in audits remain historical values.

Use separate runtime and migration principals. The runtime needs no DDL access. Restrict audit mutation privileges to inserts and permitted reads. ODBC sqlcmd requires `-I` for the filtered indexes and `-b` to stop after a SQL error. Validate all SET options before deployment. Never run the destructive Down methods on a populated database. After partial failure compare EF history and physical objects before retrying the reviewed idempotent scripts.

The following sections describe the broader target design and future tables.

## Entities and relationships

Use stable surrogate primary keys. Each foreign key below refers to the matching primary key. Effective-dated joins and status histories preserve what was true when an event occurred.

| Area | Entities and relationships | Rules and indexes |
|---|---|---|
| Accounts and authorization | Identity Users, Roles, UserRoles and role claims/permissions. Students and Teachers link to accounts. Staff assignments scope permitted locations or departments. | Unique normalized login and institutional ID. Distinct user/role pairs. Index active assignments by user and date. Deactivate accounts and revoke credentials while preserving historical references. |
| Academics | Programs, Terms, Courses, Sections, CourseOfferings, StudentEnrollments, TeachingAssignments, Rooms, TimetableVersions, Slots and ClassSessions. Each dated session refers to an offering and the effective timetable version. | Composite unique enrollment per student/offering; valid start/end dates. Index teacher/room/time and session roster. Detect overlapping ranges under concurrency in the scheduling service. Record cancellations. |
| Cards and stations | Cards, CardAssignments, CardStatusHistory, Readers, Stations, StationCredentials and ReaderStationPairings. Card assignment references an eligible account. Readers have registered provider type, location and purpose. | Unique opaque card identifier per credential namespace; filtered unique current assignment per card. Preserve original credential record on replacement. Index current reader pairing and credential validity. |
| Event intake | ReaderEvents carry a unique public event ID, registered reader, source, observed/received times, operation, outcome, and optional resolved assignment. GateEvents reference accepted scans, user, direction and location. SecurityAlerts link to event history. | Unique reader/event key for retries. Unknown-card failures may have no assignment. Index reader/time, user/time and unresolved alerts. Record DEMO MODE provenance for simulated events. |
| Face enrollment | ConsentRecords, FaceReferences and ReferenceHistory link a student, authorized operator, consent version, model/preprocessing version and lifecycle outcome. | Encrypted template bytes with key/version identifier. Filtered unique active reference per student/model family. Default operational captures are transient. Deletion erases biometric bytes under the approved policy while preserving permitted non-biometric audit evidence. |
| Attendance | AttendanceTransactions link student, scan, card assignment, reader, station, dated class session and challenge. VerificationEvents link to transaction, capture ID and reference version. AttendanceRecords link student/session and optionally one successful transaction. Corrections and ExceptionReviews preserve provenance. | Unique challenge digest, capture request ID and student/session official result. Filtered unique successful transaction reference. Index station/status/expiry, class/session roster, student/session history and open reviews. Each failed capture is an event. The fifth failure opens one Pending Review case for the student/session. |
| Leave | LeaveApplications, LeaveCategories and LeaveDecisions link requester, date range, approver, reason and decision history. | Check date order. Index pending reviewer and student/date. Preserve approval history for attendance interpretation. |
| Library | BookTitles, BookCopies, Loans and LoanEvents connect a physical copy to one eligible borrower. LoanPolicy and due date record applicable terms. | Unique copy barcode; filtered unique open loan per copy. Index borrower/open and due date. Record return, approved corrections, overdue and configured reminder/fine status. |
| Visitors | Visitors, Visits, VisitorPasses and VisitEvents link purpose, host, authorizer, permitted interval, location and entry/exit. | Unique pass token digest, bounded validity and auditable revocation. Index current visits and expiry. Restrict host/visitor details. |
| Complaints | Complaints, Assignments and ComplaintEvents retain reporter, restricted visibility, category, assignee, status and decision history. | Unique tracking number. Index assigned queue and reporter. Apply confidentiality policy to both queries and exports. |
| Communications | Notifications, Recipients, Preferences, DeliveryAttempts and OutboxMessages. Outbox entries link to the source decision. | Unique event/recipient/channel where appropriate; distinct queued, sent, delivered when available, and read states. Index pending delivery and recipient/time. |
| Sync, audit and policy | SyncReceipts and SyncConflicts record origin, event ID, payload digest, outcome, acknowledgement and conflicts. AuditEvents capture actor/device, action, target, time, outcome and reason. PolicyVersions hold effective settings. | Unique origin/event key. A reused ID with changed payload opens a conflict. Restrict audit updates and deletes. Index audit target/time, outstanding conflicts and effective policies. |
| Analytics and exports | Permission-scoped projections derive from official records, scheduled opportunities, cancellations and approved leave. PredictionRuns and AdvisoryPredictions link approved model version, pseudonymous inputs, forecast horizon and evaluation status. ExportAudit links to actor and filters. | Exclude biometric fields. Record forecast period and contributing factors. Restrict prediction writes to advisory tables. Reconcile scoped roster, dashboard and export totals. |

## Types and access paths

Use bigint identity keys for high-volume internal events and uniqueidentifier values for cross-device event IDs. Use bounded nvarchar for names and text, binary or varbinary for opaque identifiers and encrypted payloads, bit for booleans, date for term dates, and UTC datetime2 for observation, receipt, expiry and commit times. Retain campus time zone for timetable interpretation. Distinguish a SQL Server rowversion concurrency token from a date/time. Use decimal for configured monetary amounts. Define explicit maximum lengths, nullability, allowed states, FK delete behavior and check constraints in EF mappings. Suppress cascading deletion of historical evidence.

### Attendance relationships

~~~mermaid
erDiagram
    READER ||--o{ READER_EVENT : reports
    READER_EVENT ||--o| ATTENDANCE_TRANSACTION : initiates
    STUDENT ||--o{ ATTENDANCE_TRANSACTION : claims
    STATION ||--o{ ATTENDANCE_TRANSACTION : captures
    CLASS_SESSION ||--o{ ATTENDANCE_TRANSACTION : scopes
    ATTENDANCE_TRANSACTION ||--o{ VERIFICATION_EVENT : collects
    ATTENDANCE_TRANSACTION o|--o| ATTENDANCE_RECORD : establishes
    STUDENT ||--o{ ATTENDANCE_RECORD : receives
    CLASS_SESSION ||--o{ ATTENDANCE_RECORD : contains
    ATTENDANCE_RECORD ||--o{ CORRECTION : retains
~~~

## Transaction boundaries

- **Attendance.** Deduplicate the scan and atomically claim the single-use challenge before invoking Python. Release the SQL transaction during inference. On return, conditionally update the still-valid attempt and revalidate current permissions, policy, credentials and class. Commit verification outcome, official attendance when eligible, audit and outbox in one transaction. Use guarded writes/locking for eligibility changes and a unique student/session constraint as the final concurrency guard. After a race or lost response, read the committed receipt. Reconcile abandoned processing claims by expiry. Retain a rejection or duplicate disposition without issuing a second official record.
- **Credential replacement.** Retire the old credential, close its assignment, establish the new assignment, record history and audit together. Open challenges tied to the retired assignment fail commit-time validation.
- **Circulation and sync.** Issue/return, copy state and loan history commit together. Replayed events with the same payload return their prior outcome. Conflicting offline loans retain a conflict reference for an operator. Keep acknowledgements atomic with the business effect.
- **Corrections and notifications.** Write old/new attendance status, reason, reviewer, timestamp, version and current projection together. Notification delivery follows the durable outbox and may retry independently.

## Migration and recovery plan

After development approval, maintain a reviewed EF Core migration chain and model snapshot. Match provider/database compatibility at 170 on SQL Server 2025. Exercise both fresh and populated upgrades on isolated Express, inspect constraints and concurrency, and verify restore using synthetic fixtures. Separate migration and runtime privileges. Backup schedules, retention periods and recovery objectives still require approval.

## Fit of the proposed schema to the finalized rules

This assessment compares the logical entities above with the prototype rules. The eight-table foundation migration implements the first academic and RFID constraints. The table below describes the full target and further adjustments. Verification, official attendance, leave and consent storage remain future work.

| Requirement | Existing design coverage | Recommended addition or constraint |
|---|---|---|
| Timetable activation and fixed window | ClassSessions reference dated timetable versions. | Record scheduled start/end and room. Derive attendance opens/closes from scheduled **start** minus/plus 30 minutes. If stored for history, persist the timetable version and validate both offsets. Keep them outside editable policy settings. An idempotent timetable process or time-based query activates sessions automatically. |
| Teacher cancellation and approved leave | ClassSessions, TeachingAssignments, LeaveApplications and LeaveDecisions already exist. | Record cancellation teacher FK, server timestamp and required reason. Verify the teacher’s assignment even for retrospective actions. Link approved leave to applicable student/sessions. Suppress Absent on cancellation or approved leave; reflect approved leave as On Leave. Audit reconciliation of earlier absences and refresh projections without deleting their history. |
| Status, provenance and uniqueness | AttendanceRecords already carry a unique student/session key. | Constrain status to Present, Absent, Late, On Leave or Pending Review. Store verification method separately so teacher verification can be identified without adding a sixth status. Preserve one official record on manual updates/corrections. Centralize the duplicate response `Attendance already marked for this class.` in the C# application. Late has no automatic rule. |
| Five cards, five identities | CardAssignments already have a filtered unique current assignment per card. | Require five distinct demo card IDs and five distinct demo student IDs in demo fixtures. Validate one-to-one pairing for the five active demo assignments. Reference the student and card assignment in enrollment and retain assignment/version history. Validate common ownership on enrollment and verification. |
| Enrollment authorization and lifecycle | ConsentRecords, encrypted FaceReferences and ReferenceHistory provide a base. | Record clerk actor, grant/withdrawal times, active/suspended/deactivated state, deletion time and non-biometric lifecycle evidence. Enforce clerk-only management and deny raw template retrieval/download for that account. On withdrawal suspend verification immediately and recheck at commit. Delete demo material on the authorized deletion path. Avoid retaining unnecessary enrollment photos. |
| Failed attempts across challenges | Transactions and VerificationEvents already identify a capture and result. | Introduce a student/session verification-case key shared by all challenges, and associate each distinct failed verification with it. Guard the five-attempt limit and review transition atomically. Enforce uniqueness of capture ID; a repeated request is idempotent. Preserve reason, time and outcome. Distinguish technical unavailability from completed comparisons. |
| Teacher review | ExceptionReviews exist at the logical level. | Persist case FK, assigned teacher, approve/reject disposition, reason and decision time. Route after the fifth unsuccessful face attempt. A rejected case retains its disposition independently of any attendance-status mapping still awaiting approval. |
| Manual verification and correction | AttendanceRecords, Corrections and AuditEvents support outcome history. | For teacher verification require student/session, teacher FK, manual identity check, mandatory reason, server date/timestamp and manual provenance. Link the audit event to the official record and review if applicable. For corrections preserve original, before/after values, actor, reason and time. Check own-class authority at the API and commit atomically. |
| Audit, connectivity and replay | AuditEvents, outbox and SyncReceipts support durable receipts and duplicate detection. | Record biometric enrollment, suspension, verification and deletion without raw images or vectors. Record teacher cancellation and manual actions. Receipt lookup after an outage must never turn an unverified scan into attendance. Keep biometrics out of offline queues. |

A failed scan and a failed face check are separate events. Reserving the fifth attempt, recording its failure and routing the case must withstand simultaneous scans and refreshed challenges. An already marked student, a cancelled session or a withdrawn enrollment must be rechecked before a successful record is committed. Manual verification has its own provenance and requires no successful face transaction.

### Foundation recovery runbook

Before rollout pause writers, take a copy-only checksum backup and restore to a separate name with distinct files. Check integrity, row counts, history, constraints and readiness there. Compare generated idempotent SQL with the reviewed script. After explicit target approval use a migration principal, stop on the first error and recheck history and readiness. If an interruption rolls back cleanly, verify that history and objects agree and rerun the same script. If they disagree, stop and investigate. For committed data loss or incompatible code, restore to a separate database, validate it and approve a coordinated application and connection cutover. Never reset history. The initial Down deletes all eight tables. FoundationAudit Down destroys the log. Neither is a recovery strategy on a populated deployment.
