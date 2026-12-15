# UniPass on the TECNO CL6

## Start both the phone service and the laptop portal

1. Connect the laptop and phone to the same trusted private Wi-Fi. This shortcut uses laptop `192.168.1.39` on the Windows adapter named `WiFi` and allows phone `192.168.1.46`. Use your normal Windows account on this laptop. Keep the laptop awake.
2. In `Desktop\UniPass-Deliverables\Launchers`, double-click **Start-UniPass-Phone.bat**. If another UniPass mode is running, use **Stop-UniPass.bat** first and wait for shutdown. Leave the startup window open until you finish. Wait for **trusted mobile HTTPS ready**.
3. Open the existing Android app. Under **Change server**, enter just `192.168.1.39`. The APK adds HTTPS and port 5443. USB and debugging are unnecessary for normal use.
4. Sign in with the exact email below and its existing password. If a keyboard or password manager fills the address, check the whole value including the final `.test`. Prefer copying the email from this table. Open the profile menu and choose **Sign out** before switching roles.
5. Open [the laptop portal](http://127.0.0.1:5173) to use the web app. **Stop-UniPass.bat** in the same folder shuts down this local session.

| Role | Exact test account |
| --- | --- |
| Student | `student@unipass.test` |
| Administrator | `admin@unipass.test` |
| Teacher | `teacher@unipass.test` |
| Security Staff | `security@unipass.test` |
| Librarian | `librarian@unipass.test` |

If either IP changes, check the laptop Wi-Fi properties and phone Wi-Fi details. Stop the old session. Double-click **Start-UniPass-Mobile.bat** and enter the current laptop IP first and approved phone IP second. Then enter the new laptop IP in the app. Leaving the first prompt blank selects emulator mode. The fixed shortcut does not track DHCP renewals. Only use it while the approved phone holds the saved address. Reserve both addresses on a network you control if you want them to stay fixed.

## What caused the failed Student login

The original server audit at 16:03:45 PKT on 15 December 2026 recorded `LoginFailed` with target `Unknown`, matching the reported attempt. Five earlier failures between 15:45 and 15:53 showed the same outcome. In `src/UniPass.Api/Application/Sessions.cs`, this target means Identity could not find an account for the email that arrived at the API. A failed password for a known account would have recorded its account ID instead. This code path returns HTTP 401, displayed by the app as “Sign-in failed.” The 401 for that attempt is reconstructed from the audit, response code in source and displayed message. Raw traffic from that attempt was not recorded. The exact submitted string and the cause of the difference are unknown.

The registered Student identity is enabled and linked to `DEMO-S01`. The correct email and existing password succeeded on this handset. No password reset or APK update was required. Keep the generic login error to avoid revealing registered accounts.

## If it happens again

- Confirm the address at the top of the app and the phone IP. The login screen itself can load from the APK before the API is available.
- On the laptop open `%LOCALAPPDATA%\UniPass\Mobile`. Check timestamps in `launcher-status.log` and `phone-status.log`. The phone log records up to 100 recent responses for five operations on the configured peer. It records status, role on successful session or dashboard checks and presence of headers. It excludes entered values, IDs, cookie contents, request bodies and tokens. Prior entries can remain until the next monitored request. Keep local logs private.
- A signed-out session check returning 401 is expected. A **login** 401 means the API rejected sign-in. Check the registered email and password once. Avoid repeated retries. A 403 on the phone port warrants checking the approved peer and destination. If CSRF retrieval or submission fails, reopen the app and retry once with the current server. Keep the protections enabled.
- If no new status line appears, check launcher readiness, the exact IP pair, the private Wi-Fi profile and any guest network isolation. Restart via the two shortcuts for a fresh short-lived server certificate. Keep the original local issuer and the existing APK together. Do not click through certificate errors. The phone trusts its embedded test issuer for this service.
- If startup reports occupied ports, check the current UniPass launcher. Never stop unrelated processes. Keep several GiB free on C for Windows and temporary files. Large development caches are on D.

## Verification on 15 December 2026

The existing com.unipass.app version 1.1.0 build 3 on a physical TECNO CL6 running Android 16 with WebView 158.0.8127.92 matched the delivered APK byte hash. The app was configured for 192.168.1.39. All five login sequences below were recorded on the dedicated 5443 listener from 192.168.1.46, separate from laptop traffic and the emulator. Test database audit entries corroborated the successful roles. Times are local to Pakistan.

| Role | Login time | CSRF / login / session / dashboard | Direct phone screen check |
| --- | --- | --- | --- |
| Student | 16:11:09 | 200 / 200 / 200 / 200 | Dashboard confirmed through ADB |
| Administrator | 16:13:16 | 200 / 200 / 200 / 200 | Dashboard confirmed through ADB |
| Teacher | 16:15:16 | 200 / 200 / 200 / 200 | Dashboard confirmed through ADB |
| Librarian | 16:25:02 | 200 / 200 / 200 / 200 | Server responses verified, screen not observed |
| Security Staff | 16:26:32 | 200 / 200 / 200 / 200 | Server responses verified, screen not observed |

All five POST requests to `/api/auth/login` included the cookie and X-CSRF-TOKEN headers. The authenticated `/api/auth/me` and `/api/portal/metrics` responses returned the expected roles. Both cookies are HttpOnly with SameSite Strict. The mobile service runs over HTTPS, with Secure cookies on that connection and a non-sliding 30-minute authentication lifetime. For each role the phone logout returned 200 and the following signed-out session check returned 401. Another Student login, session and dashboard succeeded at 16:28:54.

The initial app-scoped Logcat sample contained no matching TLS, network or crash error. USB debugging later lost its connection during Teacher logout. Later phone results use restricted server logs and the test audit. No USB forwarding, emulator, custom WebView debugging or certificate exemption was used for these physical sign-ins. The laptop Chrome check ran separately through the local web proxy. All five Chrome logins, dashboards and sign-outs succeeded. See `Reports\Physical-login-status.txt` in the delivery folder for request-level evidence. The automated sign-in checks did not submit domain transactions. Other activity on the phone was outside the scope of these checks.

## Connectivity and service reliability

- Windows reported the WiFi profile as Private. An established TCP connection and successful responses on the actual Wi-Fi path rule out client isolation blocking this pair at test time. The API binds 5443 to the selected laptop IP. Only the approved phone IP may reach the mobile application endpoints. The laptop can check mobile readiness. A laptop request for the phone's session endpoint was denied with 403 as expected.
- Windows Firewall stayed enabled. Existing Private .NET Host allow rules are broader than this service requires. No new rule or exception was needed. Have the Windows administrator review the existing shared rules separately. They can affect other .NET services. No forwarding, public profile or broad inbound exception was added. The web portal, HTTP API and private verifier remain on loopback.
- The issuer embedded in the APK matched the launcher's public CA byte for byte. The HTTPS check used the embedded trust anchor and validated the IP name and chain with TLS 1.3. The launcher generates a seven-day leaf with the chosen IP in its subject alternative name on startup. Do not replace the local issuer for routine restarts.
- An earlier launcher exited while its API, web and verifier processes remained. The precise reason the parent exited could not be established. The affected processes were identified before shutdown. The new launcher groups the services it starts in a Windows job and closes them when it exits. An isolated abrupt-exit test verified cleanup of an assigned process. The phone startup script launched the services, confirmed trusted HTTPS readiness, and served the five logins. Double-clicking the delivered shortcut again detected the same process. A new Student session was active when the stop and cold restart check was attempted. The check stopped before sending any shutdown signal. The final batch stop and restart cycle was therefore not tested on this live session. The launcher warns when C has less than 3 GiB free. C dropped to 0.93 GiB free during the investigation. Nothing tied the reported authentication failure to storage exhaustion.
- The API changes record response metadata for the isolated mobile launcher. The existing mobile restrictions and login flow remain in force. The solution built cleanly and the two focused .NET tests for authentication, forgery protection, expiry, logout, cleartext denial and throttling passed. The APK was not rebuilt. The launcher stays pinned to UniPassFrontendTest. No account reset, schema changes or access to UniPassDevelopment was needed.
