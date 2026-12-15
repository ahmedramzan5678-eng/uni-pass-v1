# Backend dependencies

## Current boundaries · 15 December

One role and permanent academic associations are approved. Administrator reviews leave, attendance corrections, visitor requests and complaints. Categories are Academic, Attendance, Library, Campus Services and Other. No complaint delegation or attachments. Calendar, status history from recorded audit events, scoped links, and filtered exports now have real data paths. Missing historic events cannot be inferred.

System settings remain read-only. Operator recovery and local invitation collection stay separate from ordinary account administration. There is no public role switch, unapproved attendance feed for Security Staff, mobile reader, native push or confirmed external mail. Physical camera trust, retention, external delivery, deployment controls and any institution-specific aggregates still require acceptance. PDF uses a limited character set and fails if a value cannot be represented. Prefer CSV or XLSX for multilingual records.

## Pre-hardware update · 14 December 2026

The gaps below describe the earlier release. See API_INTEGRATION_REGISTER.md for current endpoints. The owner explicitly retained a single role and immutable academic links. The implemented workflow uses invitations and Administrator review. The campus modules, paginated reports, audit views and role metrics now use SQL-backed APIs. Pending items include a real email provider, approved policy changes, physical devices, any separate Security Staff attendance feed and institution-specific advanced reporting.

## Historical frontend status before the pre-hardware work

The older status codes that follow are retained for comparison. Current limitations and test boundaries are in the requirements matrix.

---

The table below records the final portal status. Release checks from the original inspection follow it. B01 and B05 are cleared for isolated local integration. The release and production checks remain subject to the stated limits.

| ID | Stage 10 outcome |
| --- | --- |
| B01 | Local proxy verified. Production HTTPS hosting remains open. |
| B02 | Single role routing verified. Multiple roles and default selection blocked. |
| B03 | Invitation blocked. No administrator-created password flow. |
| B04 | No correction write exposed. Approval and rejection endpoints needed. |
| B05 | Isolated browser fixtures verified. Shared database remains empty. |
| B06 | Email and operator recovery verified. Username and delivery blocked. |
| B07 | Linked profile and self status verified. Edits and full history blocked. |
| B08 | Role pages and page search verified. Enterprise totals and record search blocked. |
| B09 | Staff GUID lookup, one role replacement and deactivation verified. No directory or activation. |
| B10 | Self read verified. Institutional record management blocked. |
| B11 | Assigned schedule verified. Broad teacher records and student directory blocked. |
| B12 | Course limit and client sort verified. No server paging contract. |
| B13 | Personal and assigned marks verified. No eligible roster, submission or university rates. |
| B14 | Owned lookup and revocation verified. No device credential, biometric or event operations. |
| B15 | Personal schedules verified. Scheduling writes and conflicts blocked. |
| B16 | Local dates and type verified. Submission, balance and decisions blocked. |
| B17 | Library information only. Circulation and payments blocked. |
| B18 | Visitor information only. Entry and departure writes blocked. |
| B19 | Information only. Case handling blocked. |
| B20 | Catalogue only. Aggregation, PDF and workbook generation blocked. |
| B21 | Student attendance notices verified. Shared inbox and delivery blocked. |
| B22 | Audit availability guide only. Query and export blocked. |
| B23 | API and database health verified. Configuration writes blocked. |
| B24 | No general attachment management. |

## Priority and sequencing

**P0** blocks a safe integration or risks an incorrect business operation. **P1** affects a major feature or role. **P2** covers narrower extensions. Stage numbers refer to the frontend sequence in the implementation plan. Backend work would require separate scope and approval.

| ID · priority · stage | Capability | Available today | Missing capability and release check |
|---|---|---|---|
| B01 · P0 · 1–3 | Browser transport | Direct reads work. Cross-origin browser access fails. | Establish the same-origin client proxy and verify real cookies, CSRF, 401 and logout. Production needs approved HTTPS hosting. No backend edit needed to test the proposed development path. |
| B02 · P0 · 3–5 | Roles and dashboard selection | One eligible role, five role policies | Multiple assignments, a validated default and authorization semantics for linked and unlinked roles. Verify server-selected landing and denial of unauthorized actions. No switcher. |
| B03 · P0 · 5 | Account activation and provisioning | Current create requires an administrator-supplied password and a permanent link for Student or Teacher. | Eligible-record selection, pending invitation, expiring activation, delivery status, resend, self-set password and activation. Do not send a generated temporary password as a workaround. |
| B04 · P0 · 6 | Correction approval | Teacher can immediately update an existing mark and append history. | Request, review queue, administrator approve or reject, history and server enforcement. Prove the original remains unchanged until approval and rejection preserves it. Keep the current mutation disconnected from this workflow. |
| B05 · P0 · 3–10 | Authenticated test data | Five role rows and no accounts in development | Approved isolated test identities, separate owners, enrollments, assignments and safe reset inputs. Avoid seeding the development database. Prove every role boundary before release. |
| B06 · P1 · 3 | Sign-in and reset | Email login, password change and operator-code redemption | Username or persistent session support if required, self-service email request, reset delivery and authorized administrator trigger. Generic login failures cannot confirm lockout. Never send a false email confirmation. |
| B07 · P1 · 3–5 | Profiles and account activity | Account email, single role and dates. Minimal academic profiles. | Staff identities, departments, programs, designation, contact fields, authorized edits, optional photos and paged personal activity. Keep identity and assignment data read-only. Theme can be a local preference. |
| B08 · P1 · 4 | Five dashboards and global search | Some self-data and assigned classes. Health reports process and database readiness. | Authorized aggregates, reference dates, people and department totals, alerts, activity, task queues and scoped search. Confirm missing data stays distinguishable from a real zero. |
| B09 · P1 · 5 | User management | Known GUID lookup, one-way deactivation of another active user, single staff role replacement. Both changes revoke devices and invalidate sessions. | Paged search, account lifecycle, verification of links, activation, role history and permissions. Require confirmation of side effects and readback. No self-change or reversible toggle. |
| B10 · P1 · 5 | Student management | Student can read own name, institutional ID, offerings and timetable. | Administrator directory, individual registration, uniqueness, academic and enrollment history, edit, enrollment and status transitions. Verify registration and read back both person and link. |
| B11 · P1 · 5 | Teacher management and student information | Teacher reads own profile and assignments. | Administrator directory, registration, edits, departments, teaching assignment changes, history, employment status and authorized student detail for assigned classes. Test unassigned denial. |
| B12 · P1 · 5–9 | Large lists and filters | Admin offering list takes a term and first 1–100 rows. Several self-lists return arrays. | Server pagination, stable order, scoped search, filters, totals or continuation semantics on each relevant dataset. Validate page boundaries. Never imply the first 25 results are the whole university. |
| B13 · P1 · 6 | Attendance recording and analytics | Own marks and assigned-session marks. DEMO MODE projection. | Eligible roster, individual and bulk marking, submission state, administrator detail, student correction requests, policy denominators, method and verification data, reviewed exceptions and reporting. Missing rows cannot be counted as absences. |
| B14 · P1 · 6 | RFID, face and device operations | Owned device actions, isolated demo card, paired scan and private verification. | Production hardware evidence, enrollment authority, consent, monitored events, approved retention, exception handling and status views. Keep service keys, templates and raw biometric material outside the portal. |
| B15 · P1 · 6 | Timetables | Student calendar source, teacher assignments and per-offering sessions with UTC windows. | Room and capacity details, institutional time zone, day/week/month scope, administrator scheduling, availability, conflict checks, approval, publication, change history and analytics. Test simultaneous conflicting edits. |
| B16 · P1 · 7 | Leave | No application controller for leave | Student and employee applications, attachments, policies, balances, review rights, dates, cancellation, history, calendar and attendance effects. Verify decisions and balances persist. |
| B17 · P1 · 7 | Library | Librarian identity only | Catalog, copies, member eligibility, issue, return, renewal, holds, overdue, inventory, reporting and administrator oversight. Verify concurrent circulation and copy availability. |
| B18 · P1 · 7 | Visitors | Security Staff identity only | Approved visitor records, protected ID access, hosts, expected visits, passes, entry, exit, occupancy and immutable history. Require confirmation and readback before recording a movement in the UI. |
| B19 · P1 · 7 | Complaints | No case routes | Confidential central case, attachments, assignment, restricted internal notes, investigation, communications, resolution, appeal and reporting. Verify per-case visibility and file permissions. |
| B20 · P1 · 8 | Reporting and analytics | No reporting operations | Server-side aggregation across academic, people, attendance, timetable, leave, library, visitors, complaints, access and audit domains. Require scoped builder, exports, schedules, status, secure downloads and history. Test filtered counts against the source. |
| B21 · P1 · 8 | Notifications and communication | Student attendance notices reflect the linked mark. Demo administrator retry handles missing notices. | General inbox, unread state, mark-read and archive, announcements, audience selection, preferences, delivery channels, templates, rules and logs. Retry is not a general send action. |
| B22 · P1 · 9 | Audit logs | Backend services append audit events. | Read-authorized directory, details, filters, activity, authentication/security events, change history, safe exports, retention policy and redaction. Verify entries against a known action. |
| B23 · P1 · 9 | System settings | Two health checks and static server configuration | Governed university, academic, permission, account, session, upload, integration, retention and module policies with validation, approval, versioning and change history. Readiness alone cannot certify integrations. |
| B24 · P2 · 3–9 | Shared file handling | Only specialized demo image paths | Authorized upload, type and size rules, scanning, ownership, protected download and retention for profile, leave, complaint, visitor and export files. No reuse of biometric endpoints. |

## Workflow rule

A missing capability should have a plain explanation at its relevant page. Omit unavailable actions or state why they are disabled. Keep useful authorized reads available independently. No synthetic totals, fake receipts, frontend-only business records or invented requests. Mark each blocked case separately in the feature and test registers. A backend dependency is cleared only after its actual contract, role boundaries, state change and readback have been verified.
