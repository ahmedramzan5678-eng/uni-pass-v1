# UET Lahore campus portal

Use this revision for the Scrolltide-inspired design. It supersedes the earlier Obsidian Titanium draft. The same React application serves desktop browsers and the Android WebView.

## What changed

- The sign-in page combines a responsive titanium pass, a frosted form, animated contours and an illustrated guide to campus services. The illustration is stylized. The UET crest is the existing university asset from https://ecat.uet.edu.pk/images/logo.webp.
- Students can open the pass from the dashboard or the mobile dock, flip it to view their university email and close it. The pass is for reference only. It grants no entry and records no attendance.
- The agenda links to the timetable. The dial counts records marked Present, with the remaining statuses listed separately. This is a summary of returned records. The project has no GPA endpoint.
- The student dashboard and role-specific welcome panels use local SVG artwork and CSS perspective. The browser follows the device theme at first launch and remembers the selected theme. Reduced motion disables tilt and animated transitions.
- The Android connection screen and server bar use the same dark palette. The existing certificate, endpoint and session policies remain in place.

## Run the project

1. Extract the whole folder. Read `unipass/LOCAL_STARTUP_GUIDE.md` for the configuration and isolated test database required on your workstation. Keep your private configuration separate from the archive.
2. The compiled portal is included in `unipass/src/UniPass.Web/dist`. Use the existing local launcher with the configured API. Opening the production index directly will not establish a session.
3. For a clean rebuild, use Node 22.13 or later in `unipass/src/UniPass.Web`. Run `npm ci`, `npm test`, `npm run lint`, `npm run checkformat` and `npm run build` in that order.
4. For Android, follow `unipass/docs/Android/ANDROID_BUILD_GUIDE.md` on the Windows development machine after the web build. The packaging script uses your local issuer and signing identity. **The APK under UniPass-Deliverables is the original reference build. It does not contain this revision.**

## Verification

The web production build, type checks, lint, formatting and 26 unit tests passed. Chromium checks used simulated API responses across all five role dashboards. Checks covered responsive widths from 320 to 1440 pixels, the mobile menu, theme changes, pass interaction and automated accessibility scans on sample screens. The Android resource XML files were parsed. A live database, a signed Android build and physical hardware were unavailable for testing.

The separate offline HTML preview uses sample data and makes no requests to the university. It does not save requests or changes to university records. The production app has no demo sign-in.
