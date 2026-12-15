# UniPass web architecture

## 15 December · installed client

The same Vite output is packaged into the Android client. A private HTTPS origin handles API requests. The Java host owns endpoint selection, a fresh view during foreground validation, system navigation and document saving. The separate Android Chrome capture station retains its own device credentials. See docs/Android/ANDROID_ARCHITECTURE.md for trust and lifecycle boundaries.

## Pre-hardware update · 14 December 2026

The portal extension reuses React Query, Zod and the existing same-origin client. Actions and their field descriptors are in features/portal/actions.ts. Portal.tsx renders the allowed forms and bounded result pages. CSV generation is isolated in csv.ts. Authorization is enforced by ASP.NET Core. Protected query state is cleared at account boundaries. Existing calendar, notices and detail views remain available. Inbox topic links open the corresponding permitted module. An announcement is plain text and cannot specify an arbitrary destination.

---

A single React SPA lives in src/UniPass.Web. It integrates with the existing ASP.NET host through relative /api requests. Its package, test harness and release assets are isolated.

- src/app owns routing and providers. src/components owns accessible shadcn-style primitives, Radix-backed overlays and layout. src/features owns domain pages and hooks. src/services/api centralizes typed contracts, transport, session handling and errors. src/styles holds Inter and shared brand tokens.
- The browser uses the ASP.NET session cookie and a volatile CSRF proof. Business records are never persisted locally. Device credentials, station endpoints and the private FaceService stay outside the human session client.
- Component and unit tests live by the feature. tests/host is test infrastructure that builds the unmodified API with separate artifacts, uses a new temporary LocalDB instance, creates synthetic fixtures and destroys only its own instance. Never deploy it. There are no test identities in the production SPA.
- Deployment requires a single approved HTTPS origin, preserving /api path, status codes and cookies and excluding station files and the API from SPA fallback. Publish only dist, excluding source, .env, .isolated, tests, maps and credentials. Use a trusted TLS path to the backend. No origin or deployment is assumed approved.

<!-- Stage 10 -->

## Runtime and trust boundaries

The SPA uses React 19, Vite, React Router, TanStack Query and Table, Zod and React Hook Form. Inter is bundled locally. Shared CSS and Tailwind tokens provide light and dark palettes. Radix supplies the dialog and menu behavior. Role definitions and URL prefixes live in src/app/navigation.ts. Account state comes from the existing session. Unrecognized or mismatched roles do not obtain a dashboard. Frontend route checks supplement the controller policies.

Only the theme is persisted locally. Query state is cleared across identity transitions. The CSRF proof is renewed after authentication changes and rejected proof requests. Data reads use abort signals, a 15-second deadline and response schemas. Queries do not have automatic retries. Account and device mutations require confirmation and a readback. Page restore, tab events, visibility and a periodic check can trigger session validation. An unavailable API produces a retry state with private content hidden.

Navigation, page search and workflows use role-specific destinations. Selected workflow, attendance details, session selection and notice references can be represented in the URL. Local date and status filters and sort state reset when the page is remounted. Course lookup is limited to the server's first N results. A reusable pager has component tests but no paged API is present.

## Integration map

- Authentication owns login, recovery, profile, current status, password and preferences. Dashboard shares academic reads. The chart is deferred until needed.
- People uses only a target GUID and authorized staff operations. Academic views use linked identifiers or owned teaching assignments. Refresh covers the active teacher session and roster.
- Campus guides and the local date planner perform no transactions. The student inbox reads only attendance notices. Governance displays health and readiness independently of device or verifier availability.
- See FEATURE_STATUS.md for routes, API_INTEGRATION_REGISTER.md for contract boundaries, and FRONTEND_TEST_REPORT.md for the tested scope. Never deploy the test host or its synthetic setup.
