# Frontend verification

## Inbox verification · 15 December

Firefox initially passed seven of eight supplemental cases. The inbox check required exact string equality on an attendance GUID that SQL and .NET formatted with different letter case. After validating both values against GUID syntax and comparing all digits without regard to case, the two-case transaction and inbox rerun passed. Other identifiers still require exact text. The inbox test checked all eight notification topics, authorized linked records, filtering and two-page navigation with 21 synthetic announcements. A different Student received zero rows for the original recipient’s message and complaint. Account activation produced an inbox record. Invitation secrets stayed in private operator delivery.

## Role analytics · 15 December

The supplemental Chrome and Edge runs each passed seven cases on successive test revisions. In Edge, 23 metrics across the five roles matched their scoped source lists and applicable displayed cards. Administrator activity showed four correct totals across each of four periods, including an empty custom range. Reversing the dates returned HTTP 400. All four non-administrative roles received 403 for the activity and audit queries. The browser fixture starts with new SQL data on each run, so these are separate checks of repeatability. The original 57 browser outcomes are counted separately.

## Supplemental catalogue checks

A fresh Chrome run executed seven cases including the SQL handoff. All 15 report types were populated and 45 files downloaded. The 130 row occurrences across these overlapping views matched in CSV and XLSX. PDF page structures and titles passed. Android student PDF contents were independently parsed. The five role-specific unread counts matched the filtered inbox totals. See the reconciliation cases at the top of INTERACTIVE_ELEMENT_VERIFICATION.md. The first supplemental Edge attempt did not start because another owned Vite preview was running. The first lint pass on the new verification case flagged one unused initial value. It was removed. No runtime or packaged asset changed.

## 15 December · updated local evidence

All 19 affected cases passed in each of Chrome, Edge and Firefox with the production web build. This gives 57 browser outcomes including role restoration, foreign dashboard denials and a five-role SQL workflow. Case files, durations and action assertions appear in web-cases.md and current-controls.md. TypeScript, lint, formatting, 23 Vitest cases and production build passed. An initial XML control-character lint finding was fixed. The Playwright reporter writes only selected test metadata. No form values, screenshots, traces, videos, error messages or bodies are captured by that suite. Prior results below describe earlier versions.

## Current pre-hardware verification

| Suite | Passed | Failed | Skipped | Scope |
|---|---:|---:|---:|---|
| .NET | 57 | 0 | 0 | Final SQL and live flags enabled, 5.73 minutes, build with zero warnings and errors |
| SQL-backed subset | 35 | 0 | 0 | Within the 57. Includes six SQL-backed invalid filter cases. All 35 temporary catalogs were created and removed |
| Access and session subset | 7 | 0 | 0 | AuthorizationTests, SessionTests and CampusAccessTests within the 57. Other security assertions overlap |
| Station assertions | 24 | 0 | 0 | Nested in StationBrowserTests using Chrome mobile emulation. Real C# to Waitress and SQL |
| Python | 33 | 0 | 0 | Plus three passed subtests. Existing unchanged FaceService and models |
| Vitest | 23 | 0 | 0 | Four suites. TypeScript, ESLint, Prettier and Vite production build each returned zero |
| Chrome | 58 | 0 | 0 | Latest distinct cases including built UI |
| Microsoft Edge | 58 | 0 | 0 | Latest distinct cases including targeted recovery and controls |
| Firefox | 58 | 0 | 0 | Latest distinct cases including invitation, campus workflow and search recovery |
| Retained account assertions | 462 | 0 | 0 | 154 in each browser after migration. Separate from disposable browser cases. Same 462 baseline checks also passed |
| Startup smoke | 2 | 0 | 0 | Built UI, API, private verifier and station. Default and alternate web ports released |

The browser total is 174 distinct browser and test combinations. It combines the original cases and affected reruns. A single clean run across every browser was not performed after the test-only fixes. Each case appears once per browser in browser-cases.md. SQL, security and station figures overlap the backend count. No combined grand total is meaningful. The final suites above reported zero skipped tests. Thirteen physical cases and six production gates are unexecuted. Open software subcases are described individually in the matrix and have no fixed test count.

The five-role checks covered 141 Administrator, 87 Student, 75 Teacher, 75 Security Staff and 84 Librarian assertions. These include all 20 forbidden dashboard pairings in each browser, 60 denials in total. Five password change and sibling-session invalidation flows ran on disposable accounts in each browser. No retained account password was changed as part of these tests.

The interactive register contains 512 distinct named route and control assertions, including 37 submit assertions. They cover accessible field names, native validation, form clearing, navigation, record types, filters and server-confirmed submissions. Different actions on a shared form can share a row. Signed role checks and station assertions are separate. The historical 700 rows refer to a different UI revision and cannot be added to the current count.

Selected axe scans and keyboard, focus, dialog, label, navigation, theme and error recovery checks passed. The campus test checks horizontal fit at 360, 768, 1024 and 1440 pixels and scans the final Administrator portal region. Station width was checked at 390 × 844. These are emulated viewports. Screen reader sessions, every transient state and real phone operation remain untested.

## Pre-hardware browser evidence · 14 December 2026

| Browser | Passed | Failed or untested | Distinct cases |
| --- | --- | --- | --- |
| Chrome | 58 | 0 | 58 |
| Edge | 58 | 0 | 58 |
| Firefox | 58 | 0 | 58 |

The table uses the latest execution per browser, test file and case. Earlier failures and timings are retained in browser-runs.json. A browser case contains several assertions. A successful action does not imply all permutations of the form were exercised. The signed RoleLab run contributes 462 separate checks. Never add these to the browser case count.

| Browser | Source | Case | Final result | Elapsed ms |
| --- | --- | --- | --- | --- |
| Chrome | academics.spec.ts | student schedule, filters, record detail and sorting | Passed | 4845 |
| Chrome | academics.spec.ts | teacher schedule, filters, record detail and sorting | Passed | 5220 |
| Chrome | academics.spec.ts | term search and owned device lookup with revocation readback | Passed | 3779 |
| Chrome | accessibility.spec.ts | anonymous protected deep links, denied return and keyboard form access | Passed | 3684 |
| Chrome | accessibility.spec.ts | dark mobile notice and personal attendance controls refresh real data | Passed | 7406 |
| Chrome | audit.spec.ts | admin complete navigation and disclosure audit | Passed | 20250 |
| Chrome | audit.spec.ts | student complete navigation and disclosure audit | Passed | 19616 |
| Chrome | audit.spec.ts | teacher complete navigation and disclosure audit | Passed | 14659 |
| Chrome | audit.spec.ts | security complete navigation and disclosure audit | Passed | 9059 |
| Chrome | audit.spec.ts | librarian complete navigation and disclosure audit | Passed | 9184 |
| Chrome | audit.spec.ts | restoring a verified identity after an interrupted sign-out | Passed | 2759 |
| Chrome | auth.spec.ts | sign in validation, forgot and invalid code, keyboard reveal | Passed | 2991 |
| Chrome | auth.spec.ts | restore, scoped profile, preferences, blocked direct link and logout | Passed | 5136 |
| Chrome | auth.spec.ts | expired session clears private view | Passed | 3206 |
| Chrome | auth.spec.ts | password change and operator recovery issue real replacement sessions | Passed | 7392 |
| Chrome | campus.spec.ts | admin campus service controls | Passed | 2702 |
| Chrome | campus.spec.ts | student campus service controls | Passed | 2971 |
| Chrome | campus.spec.ts | teacher campus service controls | Passed | 3145 |
| Chrome | campus.spec.ts | security campus service controls | Passed | 2044 |
| Chrome | campus.spec.ts | librarian campus service controls | Passed | 2647 |
| Chrome | extra.spec.ts | unknown routes, read failure retry and notice authorization | Passed | 3844 |
| Chrome | extra.spec.ts | teacher inbox is scoped and attendance notices are denied | Passed | 2084 |
| Chrome | extra.spec.ts | librarian inbox is scoped and attendance notices are denied | Passed | 2128 |
| Chrome | extra.spec.ts | security inbox is scoped and attendance notices are denied | Passed | 2602 |
| Chrome | governance.spec.ts | governance, health checks and dependency outage | Passed | 4976 |
| Chrome | home.spec.ts | admin home, menu, navigation, keyboard and mobile | Passed | 3983 |
| Chrome | home.spec.ts | student home, menu, navigation, keyboard and mobile | Passed | 3715 |
| Chrome | home.spec.ts | teacher home, menu, navigation, keyboard and mobile | Passed | 3823 |
| Chrome | home.spec.ts | security home, menu, navigation, keyboard and mobile | Passed | 3573 |
| Chrome | home.spec.ts | librarian home, menu, navigation, keyboard and mobile | Passed | 2883 |
| Chrome | insights.spec.ts | read own attendance notice, filter, inspect and close | Passed | 2630 |
| Chrome | insights.spec.ts | administrator report requirements and communications | Passed | 3242 |
| Chrome | people.spec.ts | account lookup, cancel and confirmed administrator changes | Passed | 6663 |
| Chrome | proxy.spec.ts | anonymous API reads through the real Vite origin | Passed | 1605 |
| Chrome | public.spec.ts | public routes, keyboard recovery, auth errors and responsive layout | Passed | 7984 |
| Chrome | public.spec.ts | unreachable server fails closed and the session retry recovers | Passed | 997 |
| Chrome | retry.spec.ts | teacher refresh reloads active session and roster after recovering both reads | Passed | 6714 |
| Chrome | retry.spec.ts | lookup errors recover without sending changes | Passed | 4954 |
| Chrome | retry.spec.ts | student dashboard, profile, status, calendar and history read retries | Passed | 13208 |
| Chrome | returning.spec.ts | same identity after a persisted pageshow, retry and cross-tab logout | Passed | 4906 |
| Chrome | returning.spec.ts | recover from a missing dashboard module | Passed | 3518 |
| Chrome | returning.spec.ts | admin foreign role routes and profile menu | Passed | 5810 |
| Chrome | returning.spec.ts | student foreign role routes and profile menu | Passed | 3876 |
| Chrome | returning.spec.ts | teacher foreign role routes and profile menu | Passed | 4206 |
| Chrome | returning.spec.ts | security foreign role routes and profile menu | Passed | 3659 |
| Chrome | returning.spec.ts | librarian foreign role routes and profile menu | Passed | 4495 |
| Chrome | returning.spec.ts | administrator presets, search retry and each offering sort | Passed | 2931 |
| Chrome | zy-password.spec.ts | admin changes password, invalidates sibling session and restores original test password | Passed | 8441 |
| Chrome | zy-password.spec.ts | teacher changes password, invalidates sibling session and restores original test password | Passed | 8705 |
| Chrome | zy-password.spec.ts | student changes password, invalidates sibling session and restores original test password | Passed | 10029 |
| Chrome | zy-password.spec.ts | security changes password, invalidates sibling session and restores original test password | Passed | 11948 |
| Chrome | zy-password.spec.ts | librarian changes password, invalidates sibling session and restores original test password | Passed | 12737 |
| Chrome | zz-campus.spec.ts | real campus services, role handoffs, filtered export and responsive forms | Passed | 130735 |
| Edge | academics.spec.ts | student schedule, filters, record detail and sorting | Passed | 7651 |
| Edge | academics.spec.ts | teacher schedule, filters, record detail and sorting | Passed | 6573 |
| Edge | academics.spec.ts | term search and owned device lookup with revocation readback | Passed | 5281 |
| Edge | accessibility.spec.ts | anonymous protected deep links, denied return and keyboard form access | Passed | 4393 |
| Edge | accessibility.spec.ts | dark mobile notice and personal attendance controls refresh real data | Passed | 6358 |
| Edge | audit.spec.ts | admin complete navigation and disclosure audit | Passed | 17702 |
| Edge | audit.spec.ts | student complete navigation and disclosure audit | Passed | 13623 |
| Edge | audit.spec.ts | teacher complete navigation and disclosure audit | Passed | 13585 |
| Edge | audit.spec.ts | security complete navigation and disclosure audit | Passed | 11730 |
| Edge | audit.spec.ts | librarian complete navigation and disclosure audit | Passed | 11225 |
| Edge | audit.spec.ts | restoring a verified identity after an interrupted sign-out | Passed | 3077 |
| Edge | auth.spec.ts | sign in validation, forgot and invalid code, keyboard reveal | Passed | 2549 |
| Edge | auth.spec.ts | restore, scoped profile, preferences, blocked direct link and logout | Passed | 5364 |
| Edge | auth.spec.ts | expired session clears private view | Passed | 3290 |
| Edge | auth.spec.ts | password change and operator recovery issue real replacement sessions | Passed | 5787 |
| Edge | campus.spec.ts | admin campus service controls | Passed | 2734 |
| Edge | campus.spec.ts | student campus service controls | Passed | 2980 |
| Edge | campus.spec.ts | teacher campus service controls | Passed | 3008 |
| Edge | campus.spec.ts | security campus service controls | Passed | 2854 |
| Edge | campus.spec.ts | librarian campus service controls | Passed | 2525 |
| Edge | extra.spec.ts | unknown routes, read failure retry and notice authorization | Passed | 3302 |
| Edge | extra.spec.ts | teacher inbox is scoped and attendance notices are denied | Passed | 2187 |
| Edge | extra.spec.ts | librarian inbox is scoped and attendance notices are denied | Passed | 2028 |
| Edge | extra.spec.ts | security inbox is scoped and attendance notices are denied | Passed | 2610 |
| Edge | governance.spec.ts | governance, health checks and dependency outage | Passed | 4253 |
| Edge | home.spec.ts | admin home, menu, navigation, keyboard and mobile | Passed | 3787 |
| Edge | home.spec.ts | student home, menu, navigation, keyboard and mobile | Passed | 3463 |
| Edge | home.spec.ts | teacher home, menu, navigation, keyboard and mobile | Passed | 3310 |
| Edge | home.spec.ts | security home, menu, navigation, keyboard and mobile | Passed | 3528 |
| Edge | home.spec.ts | librarian home, menu, navigation, keyboard and mobile | Passed | 2921 |
| Edge | insights.spec.ts | read own attendance notice, filter, inspect and close | Passed | 3819 |
| Edge | insights.spec.ts | administrator report requirements and communications | Passed | 3462 |
| Edge | people.spec.ts | account lookup, cancel and confirmed administrator changes | Passed | 6743 |
| Edge | proxy.spec.ts | anonymous API reads through the real Vite origin | Passed | 1463 |
| Edge | public.spec.ts | public routes, keyboard recovery, auth errors and responsive layout | Passed | 7494 |
| Edge | public.spec.ts | unreachable server fails closed and the session retry recovers | Passed | 1126 |
| Edge | retry.spec.ts | teacher refresh reloads active session and roster after recovering both reads | Passed | 7551 |
| Edge | retry.spec.ts | lookup errors recover without sending changes | Passed | 7674 |
| Edge | retry.spec.ts | student dashboard, profile, status, calendar and history read retries | Passed | 10965 |
| Edge | returning.spec.ts | same identity after a persisted pageshow, retry and cross-tab logout | Passed | 12071 |
| Edge | returning.spec.ts | recover from a missing dashboard module | Passed | 5216 |
| Edge | returning.spec.ts | admin foreign role routes and profile menu | Passed | 13837 |
| Edge | returning.spec.ts | student foreign role routes and profile menu | Passed | 7411 |
| Edge | returning.spec.ts | teacher foreign role routes and profile menu | Passed | 5976 |
| Edge | returning.spec.ts | security foreign role routes and profile menu | Passed | 7240 |
| Edge | returning.spec.ts | librarian foreign role routes and profile menu | Passed | 7586 |
| Edge | returning.spec.ts | administrator presets, search retry and each offering sort | Passed | 3541 |
| Edge | zy-password.spec.ts | admin changes password, invalidates sibling session and restores original test password | Passed | 12108 |
| Edge | zy-password.spec.ts | teacher changes password, invalidates sibling session and restores original test password | Passed | 12833 |
| Edge | zy-password.spec.ts | student changes password, invalidates sibling session and restores original test password | Passed | 11904 |
| Edge | zy-password.spec.ts | security changes password, invalidates sibling session and restores original test password | Passed | 10837 |
| Edge | zy-password.spec.ts | librarian changes password, invalidates sibling session and restores original test password | Passed | 10315 |
| Edge | zz-campus.spec.ts | real campus services, role handoffs, filtered export and responsive forms | Passed | 125387 |
| Firefox | academics.spec.ts | student schedule, filters, record detail and sorting | Passed | 12547 |
| Firefox | academics.spec.ts | teacher schedule, filters, record detail and sorting | Passed | 9652 |
| Firefox | academics.spec.ts | term search and owned device lookup with revocation readback | Passed | 5327 |
| Firefox | accessibility.spec.ts | anonymous protected deep links, denied return and keyboard form access | Passed | 6606 |
| Firefox | accessibility.spec.ts | dark mobile notice and personal attendance controls refresh real data | Passed | 8199 |
| Firefox | audit.spec.ts | admin complete navigation and disclosure audit | Passed | 27302 |
| Firefox | audit.spec.ts | student complete navigation and disclosure audit | Passed | 18058 |
| Firefox | audit.spec.ts | teacher complete navigation and disclosure audit | Passed | 15798 |
| Firefox | audit.spec.ts | security complete navigation and disclosure audit | Passed | 13018 |
| Firefox | audit.spec.ts | librarian complete navigation and disclosure audit | Passed | 16089 |
| Firefox | audit.spec.ts | restoring a verified identity after an interrupted sign-out | Passed | 2645 |
| Firefox | auth.spec.ts | sign in validation, forgot and invalid code, keyboard reveal | Passed | 2964 |
| Firefox | auth.spec.ts | restore, scoped profile, preferences, blocked direct link and logout | Passed | 6113 |
| Firefox | auth.spec.ts | expired session clears private view | Passed | 3026 |
| Firefox | auth.spec.ts | password change and operator recovery issue real replacement sessions | Passed | 9620 |
| Firefox | campus.spec.ts | admin campus service controls | Passed | 3427 |
| Firefox | campus.spec.ts | student campus service controls | Passed | 3516 |
| Firefox | campus.spec.ts | teacher campus service controls | Passed | 2343 |
| Firefox | campus.spec.ts | security campus service controls | Passed | 2949 |
| Firefox | campus.spec.ts | librarian campus service controls | Passed | 3655 |
| Firefox | extra.spec.ts | unknown routes, read failure retry and notice authorization | Passed | 3171 |
| Firefox | extra.spec.ts | teacher inbox is scoped and attendance notices are denied | Passed | 1890 |
| Firefox | extra.spec.ts | librarian inbox is scoped and attendance notices are denied | Passed | 2112 |
| Firefox | extra.spec.ts | security inbox is scoped and attendance notices are denied | Passed | 2042 |
| Firefox | governance.spec.ts | governance, health checks and dependency outage | Passed | 5360 |
| Firefox | home.spec.ts | admin home, menu, navigation, keyboard and mobile | Passed | 5418 |
| Firefox | home.spec.ts | student home, menu, navigation, keyboard and mobile | Passed | 7465 |
| Firefox | home.spec.ts | teacher home, menu, navigation, keyboard and mobile | Passed | 5978 |
| Firefox | home.spec.ts | security home, menu, navigation, keyboard and mobile | Passed | 5419 |
| Firefox | home.spec.ts | librarian home, menu, navigation, keyboard and mobile | Passed | 5803 |
| Firefox | insights.spec.ts | read own attendance notice, filter, inspect and close | Passed | 2984 |
| Firefox | insights.spec.ts | administrator report requirements and communications | Passed | 3396 |
| Firefox | people.spec.ts | account lookup, cancel and confirmed administrator changes | Passed | 7314 |
| Firefox | proxy.spec.ts | anonymous API reads through the real Vite origin | Passed | 1374 |
| Firefox | public.spec.ts | public routes, keyboard recovery, auth errors and responsive layout | Passed | 10962 |
| Firefox | public.spec.ts | unreachable server fails closed and the session retry recovers | Passed | 853 |
| Firefox | retry.spec.ts | teacher refresh reloads active session and roster after recovering both reads | Passed | 5418 |
| Firefox | retry.spec.ts | lookup errors recover without sending changes | Passed | 5351 |
| Firefox | retry.spec.ts | student dashboard, profile, status, calendar and history read retries | Passed | 13450 |
| Firefox | returning.spec.ts | same identity after a persisted pageshow, retry and cross-tab logout | Passed | 7169 |
| Firefox | returning.spec.ts | recover from a missing dashboard module | Passed | 2932 |
| Firefox | returning.spec.ts | admin foreign role routes and profile menu | Passed | 6855 |
| Firefox | returning.spec.ts | student foreign role routes and profile menu | Passed | 8407 |
| Firefox | returning.spec.ts | teacher foreign role routes and profile menu | Passed | 5414 |
| Firefox | returning.spec.ts | security foreign role routes and profile menu | Passed | 5416 |
| Firefox | returning.spec.ts | librarian foreign role routes and profile menu | Passed | 5181 |
| Firefox | returning.spec.ts | administrator presets, search retry and each offering sort | Passed | 11875 |
| Firefox | zy-password.spec.ts | admin changes password, invalidates sibling session and restores original test password | Passed | 14819 |
| Firefox | zy-password.spec.ts | teacher changes password, invalidates sibling session and restores original test password | Passed | 14368 |
| Firefox | zy-password.spec.ts | student changes password, invalidates sibling session and restores original test password | Passed | 14744 |
| Firefox | zy-password.spec.ts | security changes password, invalidates sibling session and restores original test password | Passed | 14780 |
| Firefox | zy-password.spec.ts | librarian changes password, invalidates sibling session and restores original test password | Passed | 16475 |
| Firefox | zz-campus.spec.ts | real campus services, role handoffs, filtered export and responsive forms | Passed | 129777 |
| Firefox | zzb-controls.spec.ts | portal controls for Administrator | Passed | 38566 |
| Firefox | zzb-controls.spec.ts | portal controls for Student | Passed | 12420 |
| Firefox | zzb-controls.spec.ts | portal controls for Teacher | Passed | 12873 |
| Firefox | zzb-controls.spec.ts | portal controls for Security Staff | Passed | 8523 |
| Firefox | zzb-controls.spec.ts | portal controls for Librarian | Passed | 11309 |
| Chrome | zzb-controls.spec.ts | portal controls for Administrator | Passed | 36985 |
| Chrome | zzb-controls.spec.ts | portal controls for Student | Passed | 11346 |
| Chrome | zzb-controls.spec.ts | portal controls for Teacher | Passed | 13442 |
| Chrome | zzb-controls.spec.ts | portal controls for Security Staff | Passed | 7218 |
| Chrome | zzb-controls.spec.ts | portal controls for Librarian | Passed | 9737 |
| Edge | zzb-controls.spec.ts | portal controls for Administrator | Passed | 36058 |
| Edge | zzb-controls.spec.ts | portal controls for Student | Passed | 10191 |
| Edge | zzb-controls.spec.ts | portal controls for Teacher | Passed | 10951 |
| Edge | zzb-controls.spec.ts | portal controls for Security Staff | Passed | 7005 |
| Edge | zzb-controls.spec.ts | portal controls for Librarian | Passed | 11331 |

## Historical stage runs

<!-- end current evidence -->

Test outcomes below apply to the identified case only. The fixture uses synthetic data, real ASP.NET controllers and disposable SQL LocalDB. No physical device result follows from a read test.

## Stage 1

After correcting the Inter import and CommonJS lint scope, TypeScript, ESLint 10, build, 13 transport tests and 2 Playwright proxy checks passed in Chrome and Edge. The live disposable ASP.NET host returned 200 for live, ready and CSRF, plus readable 401 for anonymous identity. The Strict HttpOnly CSRF cookie was inspected. Test instances removed. Windows denied pnpm links so this client uses npm 11 and package-lock.json.

## Stage 2

TypeScript, lint, build and all 19 tests passed. Shell component tests cover five navigation scopes, search and Escape, sidebar, theme callback, keyboard tabs, date input, select and pager boundaries. Signed-in browser navigation follows integration.

## Stage 3

Typecheck, lint, build, 19 unit/component tests and four Chrome integration flows passed after correcting an expiry redirect race. Tests exercised real login, restore, profile and status, credential failure, password change and re-login, operator recovery and re-login, logout and denial. See auth.spec.ts. Username, persistent sessions and email dispatch unavailable. The initial chunk exceeded 500 kB. Split loading is scheduled for final checks.

## Stage 4

All five Chrome role journeys passed with isolated accounts. Verified dashboard sizes, profile and assignment data, navigation and multiple viewport sizes, theme switching and forbidden dashboard routes. Fixed the accessibility adapter type mismatch by pinning the same Playwright core as the runner. No synthetic university totals are in the client.

## Stage 5

Verified real staff lookup, cancel and close actions, staff role change and deactivation with independent GET readback after reload in Chrome. Corrected a test timing issue by waiting for the new directory heading. Registration, invitation, role multiplicity, password administration and broad directories are backend blocked.

## Stage 6

Chrome exercised student and teacher calendars, course filters, period navigation, roster, history, details, sort controls, admin offering search and owned device revocation with status readback. Corrected select and heading locators on reruns. Only synthetic marks were read. No correction, camera or station request.

## Stage 7

All five roles exercised the applicable campus services, requirement selectors and local date planning. No API writes from these views. Corrected the browser assertion to await the destination heading. The four transaction systems are Backend Blocked.

## Stage 8

Chrome exercised the genuine student notices array, status filter, all sort controls, detail, close and refresh. Report catalogue, communication topics and search tested. No general delivery, read state, reporting or export support.

## Stage 9

Chrome checked API health and database readiness, simulated a dropped readiness response and verified Degraded then Healthy after recovery. Device and verifier health are Unknown. Audit and configuration topics checked individually. Security policy and event writes are not exposed.

<!-- Stage 10 -->

## Stage 10 · Final integration
14 December 2026 · Development machine · Windows · Asia/Karachi

The final result combines main runs with targeted reruns. Each scenario counts once per browser using the latest observed outcome. The first Chrome run spanned a long interruption during authentication. Edge and Firefox were serialized after competing Vite starts. A failed start completed no cases and contributes no passes. No release endorsement follows for blocked workflows.

| Browser | Cases | Passed | Failed | Not Tested |
| --- | --- | --- | --- | --- |
| Chrome | 47 | 47 | 0 | 0 |
| Edge | 47 | 47 | 0 | 0 |
| Firefox | 47 | 47 | 0 | 0 |

### Quality checks

| Check | Result | Evidence |
|---|---|---|
| Dependencies | Operational | npm ls --depth=0 succeeded. npm audit reported zero known vulnerabilities at verification time. |
| TypeScript | Operational | tsc --noEmit exited 0. |
| ESLint | Operational | eslint . --max-warnings=0 exited 0. |
| Prettier | Operational | checkformat exited 0 after formatting the audit spec. |
| Unit and component | Operational | 22 passed in 3 Vitest files, including React Testing Library. |
| Integration | Integration Verified | 141 of 141 browser cases passed on the local API and temporary SQL fixture. |
| Distribution | Operational | Vite production build and three read-only preview checks succeeded. |

Largest JavaScript assets from the production build

~~~text
dist/assets/Breakdown-CfsSRsfG.js 365.96 kB │ gzip: 106.15 kB
dist/assets/index-CfH38SP3.js 467.88 kB │ gzip: 146.45 kB
~~~

The entry bundle and deferred chart are below 500 kB each. Routes and the chart load separately. The transfer sizes do not establish a load-time or throughput target. No production load test was performed.

### Browser and proxy results

| Browser | Version | Live | Ready | CSRF | Anonymous identity | Page errors |
| --- | --- | --- | --- | --- | --- | --- |
| Chrome | 158.0.8127.108 | 200 | 200 | 200 | 401 | 0 |
| Edge | 159.0.4402.55 | 200 | 200 | 200 | 401 | 0 |
| Firefox | 153.0 | 200 | 200 | 200 | 401 | 0 |

The distribution was served on port 4173 against the original API running on port 5186. For this smoke check each browser allowed only same-origin GET requests. Direct access to /admin/users redirected to sign-in. The recovery page opened. Anonymous /api/auth/me returned readable JSON. The CSRF cookie carried HttpOnly and SameSite Strict. Zero unexpected requests or page errors were observed on this path. Actual logins and writes were verified through Vite on disposable fixtures only.

### Authentication, security and recovery

- The returning-session defect left the view waiting when verification returned the same identity. App.tsx restores the account after a matching response, ignores stale responses and resets sensitive cache state on a role or identity transition. Tests cover reload, interrupted logout, an injected persisted pageshow event, a failed identity read followed by retry, and a real second tab logging out. The event exercises the restoration handler. Actual browser back/forward cache eviction policy was not tested.
- Sign-in validates empty and invalid submissions. Password change, reset with an operator-issued code and login with the replacement were exercised. Expiry was triggered by clearing cookies and requesting a protected resource. The session also rechecks on return to a visible document and at a one-minute interval. Waiting for natural expiry, exhausting a lockout policy and testing production identity delivery were outside this run.
- Each role attempted the other four dashboard URLs. The app refused all 20 directed combinations per browser. The API separately returned 403 on scoped denials, including another student's record. Authenticated menu and page-search results match role ownership. Sign-out verifies the server no longer returns an identity.
- The transport restricts origin and path, validates JSON, carries CSRF proof in memory and never automatically replays a mutation. The browser checks inspected local storage for unintended keys. The theme is the only intended persisted value. Negative tests include server absence, a dropped response, rejected authentication, validation, cancellation, timeout, retry and a deliberately missing module.
- Normal navigation audits recorded unexpected API failures, browser exceptions and console errors. Controlled faults included an intentionally blocked lazy import to exercise Reload page, a failed ready response and aborted reads. The error-boundary test deliberately produces a React diagnostic. Expected 401 and 403 responses are assertions.

### Accessibility and layout

Sign-in was checked at widths of 320, 390, 768 and 1440 pixels. The normal desktop test uses 1280 pixels. All role menus were traversed at 390 pixels, with tablet drawer checks at 768 pixels. The horizontal overflow assertions cover the document, allowing wide tables to scroll in their own regions. Browser checks include keyboard form submission, password visibility, skip link, focus restoration, Escape in the component suite, tab movement and mobile navigation. Axe scanned sign-in and each mobile dashboard. Additional scans exercised invalid sign-in and 360-pixel dark attendance and notification details. The automated checks use WCAG A/AA rule tags through 2.2. They cannot establish conformance. Manual screen-reader, physical mobile device and exhaustive contrast review remain Not Tested.

### Failures and retests

- An avatar accessible name was corrected to include the visible identity. The role scans then passed.
- Chrome initially failed three authentication cases across the interrupted run. The tests now wait for the proper sign-in or profile state before acting. The recovery case used a fresh, short-lived code on rerun. All four authentication scenarios passed on rerun.
- One Edge student campus case timed out waiting for the initial sign-in input. The rerun passed all five campus journeys. The exact cause of the initial timeout was not established.
- Teacher Refresh initially omitted the current session and its recorded marks. It now refetches those active queries. The retry suite observes both successful GET responses after refresh.
- The final matrix contains no unresolved failures.

### Case results

| Suite | Scenario | Chrome | Edge | Firefox |
| --- | --- | --- | --- | --- |
| academics.spec.ts | student schedule, filters, record detail and sorting | passed | passed | passed |
| academics.spec.ts | teacher schedule, filters, record detail and sorting | passed | passed | passed |
| academics.spec.ts | term search and owned device lookup with revocation readback | passed | passed | passed |
| audit.spec.ts | admin complete navigation and disclosure audit | passed | passed | passed |
| audit.spec.ts | student complete navigation and disclosure audit | passed | passed | passed |
| audit.spec.ts | teacher complete navigation and disclosure audit | passed | passed | passed |
| audit.spec.ts | security complete navigation and disclosure audit | passed | passed | passed |
| audit.spec.ts | librarian complete navigation and disclosure audit | passed | passed | passed |
| audit.spec.ts | restoring a verified identity after an interrupted sign-out | passed | passed | passed |
| auth.spec.ts | sign in validation, forgot and invalid code, keyboard reveal | passed | passed | passed |
| auth.spec.ts | restore, scoped profile, preferences, blocked direct link and logout | passed | passed | passed |
| auth.spec.ts | expired session clears private view | passed | passed | passed |
| auth.spec.ts | password change and operator recovery issue real replacement sessions | passed | passed | passed |
| campus.spec.ts | admin campus service controls | passed | passed | passed |
| campus.spec.ts | student campus service controls | passed | passed | passed |
| campus.spec.ts | teacher campus service controls | passed | passed | passed |
| campus.spec.ts | security campus service controls | passed | passed | passed |
| campus.spec.ts | librarian campus service controls | passed | passed | passed |
| extra.spec.ts | unknown routes, read failure retry and notice authorization | passed | passed | passed |
| extra.spec.ts | teacher inbox is scoped and attendance notices are denied | passed | passed | passed |
| extra.spec.ts | librarian inbox is scoped and attendance notices are denied | passed | passed | passed |
| extra.spec.ts | security inbox is scoped and attendance notices are denied | passed | passed | passed |
| governance.spec.ts | governance, health checks and dependency outage | passed | passed | passed |
| home.spec.ts | admin home, menu, navigation, keyboard and mobile | passed | passed | passed |
| home.spec.ts | student home, menu, navigation, keyboard and mobile | passed | passed | passed |
| home.spec.ts | teacher home, menu, navigation, keyboard and mobile | passed | passed | passed |
| home.spec.ts | security home, menu, navigation, keyboard and mobile | passed | passed | passed |
| home.spec.ts | librarian home, menu, navigation, keyboard and mobile | passed | passed | passed |
| insights.spec.ts | read own attendance notice, filter, inspect and close | passed | passed | passed |
| insights.spec.ts | administrator report requirements and communications | passed | passed | passed |
| people.spec.ts | account lookup, cancel and confirmed administrator changes | passed | passed | passed |
| proxy.spec.ts | anonymous API reads through the real Vite origin | passed | passed | passed |
| public.spec.ts | public routes, keyboard recovery, auth errors and responsive layout | passed | passed | passed |
| public.spec.ts | unreachable server fails closed and the session retry recovers | passed | passed | passed |
| returning.spec.ts | same identity after a persisted pageshow, retry and cross-tab logout | passed | passed | passed |
| returning.spec.ts | recover from a missing dashboard module | passed | passed | passed |
| returning.spec.ts | admin foreign role routes and profile menu | passed | passed | passed |
| returning.spec.ts | student foreign role routes and profile menu | passed | passed | passed |
| returning.spec.ts | teacher foreign role routes and profile menu | passed | passed | passed |
| returning.spec.ts | security foreign role routes and profile menu | passed | passed | passed |
| returning.spec.ts | librarian foreign role routes and profile menu | passed | passed | passed |
| returning.spec.ts | administrator presets, search retry and each offering sort | passed | passed | passed |
| retry.spec.ts | teacher refresh reloads active session and roster after recovering both reads | passed | passed | passed |
| retry.spec.ts | lookup errors recover without sending changes | passed | passed | passed |
| retry.spec.ts | student dashboard, profile, status, calendar and history read retries | passed | passed | passed |
| accessibility.spec.ts | anonymous protected deep links, denied return and keyboard form access | passed | passed | passed |
| accessibility.spec.ts | dark mobile notice and personal attendance controls refresh real data | passed | passed | passed |
