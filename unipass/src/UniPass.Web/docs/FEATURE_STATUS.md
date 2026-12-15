# Feature status

## 15 December · tested scope

The current acceptance matrix is docs/Testing/PRE_HARDWARE_REQUIREMENTS_MATRIX.md. UTC timetable calendar, five complaint categories, administrator review, linked notices, recorded account timeline and filtered CSV, PDF and XLSX export are implemented. The desktop and installed Android checks are identified in the current verification register. Earlier status tables below are historical.

## Pre-hardware update · 14 December 2026

Current scope is listed in [the acceptance report](../../../PRE_HARDWARE_COMPLETION_REPORT.md). Authentication, single-role navigation, people, academic administration, correction requests and decisions, campus workflows, notifications and report exports have current implementations. Historical guide clicks alone were never counted as transactions.

## Historical frontend status before the pre-hardware work

The older status codes that follow are retained for comparison. Current limitations and test boundaries are in the requirements matrix.

---

14 December 2026 · The status applies to the scope stated in each row. The full university platform remains **Backend Blocked**. Availability guides describe requirements without creating records.

| Stage | Status | Scope and limitations |
| --- | --- | --- |
| 1 · Foundation | Operational | React, TypeScript, package lock, development proxy, validated transport and automated test host. |
| 2 · Layout and design | Operational | Responsive shell, keyboard navigation, dialogs, tabs, themes, component library and role menu. |
| 3 · Authentication | Integration Verified | Login and restore, activity, change password, operator-issued recovery, expiry and logout. Extended account features blocked. |
| 4 · Dashboards | Integration Verified | Five protected homes and scoped actions. Personal data when available. University, security and circulation statistics blocked. |
| 5 · People | Integration Verified | Lookup, eligible staff role replacement and deactivation. Registration, invitations and directories blocked. |
| 6 · Attendance and timetable | Integration Verified | Personal calendars, session details, marks, course search and owned device lookup/revoke. Recording, changes and scheduling blocked. |
| 7 · Campus services | Frontend Only | Local leave planner and searchable requirements. No campus transactions. |
| 8 · Reports and notifications | Integration Verified | Personal attendance notices verified. Report and communication catalogues are informational. |
| 9 · Audit and settings | Integration Verified | Live and ready checks and outage recovery verified. No event query or configuration writes. |
| 10 · Final verification | Integration Verified | Local browser and build evidence below. Deployment, hardware and blocked workflows excluded. |

## Module acceptance

| Module | Designed | Frontend Implemented | API Connected | Integration Verified | Operational | Limitations |
| --- | --- | --- | --- | --- | --- | --- |
| Authentication | Yes | Sign-in, password reset with operator code, change password, sign-out | Scoped | Listed scope | Listed scope only | Username, remember-me and reset email delivery unavailable. |
| Account | Yes | Profile, activity and preferences | Scoped | Listed scope | Listed scope only | Self reads and local theme only. No profile edits or complete session history. |
| Administrator dashboard | Yes | Range and service navigation | No | Frontend Only | Backend Blocked | Institutional statistics require aggregate services. |
| Student dashboard | Yes | Linked profile, courses, classes and recorded mark counts | Scoped | Listed scope | Listed scope only | No reliable attendance rate without the denominator. |
| Teacher dashboard | Yes | Profile, assigned courses and schedule | Scoped | Listed scope | Listed scope only | No aggregate student totals. |
| Security Staff dashboard | Yes | Access links and monitoring availability | No | Frontend Only | Backend Blocked | No live visitors, events or campus alerts. |
| Librarian dashboard | Yes | Library links and availability | No | Frontend Only | Backend Blocked | Inventory, circulation and debt statistics unavailable. |
| User management | Yes | Account lookup by GUID, replace one unlinked staff role, deactivate | Scoped | Listed scope | Listed scope only | No invitation, reactivation, multi-role or directory. |
| Student management | Yes | Self profile and management requirements | Scoped | Listed scope | Listed scope only | No registration, administration, photo, import or export. |
| Teacher management | Yes | Self profile, assignments and student information boundary | Scoped | Listed scope | Listed scope only | No teacher administration or personal student directory. |
| Attendance | Yes | Student history and teacher marks for an assigned session | Scoped | Listed scope | Listed scope only | No eligible roster, manual posting, production monitoring or approved correction route. |
| Owned devices | Yes | Find and revoke owned device | Scoped | Listed scope | Listed scope only | Registration issues a secret. No station credentials in this UI. |
| Timetable | Yes | Term search and personal day, week and month views | Scoped | Listed scope | Listed scope only | No rooms, edits, conflict checks, publication or change history. |
| Leave | Yes | Type and date range planner, invalid range feedback | No | Frontend Only | Backend Blocked | No saved application, balance or decision. |
| Library | Yes | Books, inventory, borrowing, returns, overdue and oversight topics | No | Frontend Only | Backend Blocked | No catalog records, loans, reservations, financial actions or receipts. |
| Visitors | Yes | Registration, records and entry or exit topics | No | Frontend Only | Backend Blocked | No persistent visits, credentials or gate transactions. |
| Complaints | Yes | Role-scoped topics | No | Frontend Only | Backend Blocked | No intake, case assignment, escalation or files. |
| Reports and analytics | Yes | Report catalogue and availability search | No | Frontend Only | Backend Blocked | No generated reports, builder, scheduling or exports. |
| Notifications | Yes | Student attendance notice filter, sort, details and reload | Scoped | Listed scope | Listed scope only | No general communications, read receipts, preferences or delivery. |
| Audit | Yes | Audit requirements and availability search | No | Frontend Only | Backend Blocked | No event stream, query, details, export or retention controls. |
| Settings | Yes | Manual live and ready checks | Scoped | Listed scope | Listed scope only | Device and verifier health unknown. Configuration changes unavailable. |

## Route directory

The root resolves through session state. Unknown paths recover via the sign-in or missing-page view. Each privileged path is checked against the authenticated role.

| Scope | Path | Destination | Evidence |
| --- | --- | --- | --- |
| Administrator | /admin/dashboard | Dashboard | audit.spec.ts |
| Administrator | /admin/users | User management | audit.spec.ts |
| Administrator | /admin/students | Student management | audit.spec.ts |
| Administrator | /admin/teachers | Teacher management | audit.spec.ts |
| Administrator | /admin/timetable | Timetable management | audit.spec.ts |
| Administrator | /admin/attendance | Attendance management | audit.spec.ts |
| Administrator | /admin/leave | Leave management | audit.spec.ts |
| Administrator | /admin/library | Library oversight | audit.spec.ts |
| Administrator | /admin/visitors | Visitor management | audit.spec.ts |
| Administrator | /admin/complaints | Complaint management | audit.spec.ts |
| Administrator | /admin/reports | Reports and analytics | audit.spec.ts |
| Administrator | /admin/audit | Audit logs | audit.spec.ts |
| Administrator | /admin/settings | System settings | audit.spec.ts |
| Administrator | /admin/profile | My profile | audit.spec.ts |
| Administrator | /admin/account | Account settings | audit.spec.ts |
| Administrator | /admin/activity | Account activity | audit.spec.ts |
| Administrator | /admin/notifications | Notifications | audit.spec.ts |
| Student | /student/dashboard | Dashboard | audit.spec.ts |
| Student | /student/profile | My profile | audit.spec.ts |
| Student | /student/timetable | My timetable | audit.spec.ts |
| Student | /student/attendance | My attendance | audit.spec.ts |
| Student | /student/leave | Leave applications | audit.spec.ts |
| Student | /student/library | Library | audit.spec.ts |
| Student | /student/complaints | Complaints | audit.spec.ts |
| Student | /student/notifications | Notifications | audit.spec.ts |
| Student | /student/account | Account settings | audit.spec.ts |
| Student | /student/activity | Account activity | audit.spec.ts |
| Teacher | /teacher/dashboard | Dashboard | audit.spec.ts |
| Teacher | /teacher/timetable | My timetable | audit.spec.ts |
| Teacher | /teacher/attendance | Class attendance | audit.spec.ts |
| Teacher | /teacher/students | Student information | audit.spec.ts |
| Teacher | /teacher/profile | My profile | audit.spec.ts |
| Teacher | /teacher/leave | Leave applications | audit.spec.ts |
| Teacher | /teacher/notifications | Notifications | audit.spec.ts |
| Teacher | /teacher/account | Account settings | audit.spec.ts |
| Teacher | /teacher/activity | Account activity | audit.spec.ts |
| Security Staff | /security/dashboard | Dashboard | audit.spec.ts |
| Security Staff | /security/registration | Visitor registration | audit.spec.ts |
| Security Staff | /security/visitors | Visitor records | audit.spec.ts |
| Security Staff | /security/entry | Entry and exit records | audit.spec.ts |
| Security Staff | /security/attendance | Attendance monitoring | audit.spec.ts |
| Security Staff | /security/profile | My profile | audit.spec.ts |
| Security Staff | /security/account | Account settings | audit.spec.ts |
| Security Staff | /security/activity | Account activity | audit.spec.ts |
| Security Staff | /security/notifications | Notifications | audit.spec.ts |
| Librarian | /librarian/dashboard | Dashboard | audit.spec.ts |
| Librarian | /librarian/books | Book management | audit.spec.ts |
| Librarian | /librarian/inventory | Book inventory | audit.spec.ts |
| Librarian | /librarian/borrowing | Borrowing records | audit.spec.ts |
| Librarian | /librarian/returns | Returns | audit.spec.ts |
| Librarian | /librarian/overdue | Overdue records | audit.spec.ts |
| Librarian | /librarian/profile | My profile | audit.spec.ts |
| Librarian | /librarian/account | Account settings | audit.spec.ts |
| Librarian | /librarian/activity | Account activity | audit.spec.ts |
| Librarian | /librarian/notifications | Notifications | audit.spec.ts |
| Administrator | /admin/users/:accountId | Account details | people.spec.ts |
| Public or error | /login | login | public.spec.ts |
| Public or error | /forgot-password | forgot-password | public.spec.ts |
| Public or error | /reset-password | reset-password | public.spec.ts |
| Public or error | /session-expired | session-expired | public.spec.ts |
| Public or error | /403 | 403 | home.spec.ts |
| Public or error | /404 | 404 | public.spec.ts |
| Public or error | /auth-error | auth-error | public.spec.ts |
| Public or error | /locked | locked | public.spec.ts |
