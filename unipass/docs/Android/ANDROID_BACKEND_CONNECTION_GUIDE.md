# Connect the Android client

## Saved phone connection

For the verified TECNO on this private Wi-Fi, double-click **Start-UniPass-Phone.bat**. Wait for **trusted mobile HTTPS ready**. Keep the window open. The phone must have 192.168.1.46. Enter **192.168.1.39** in UniPass and sign in with the full test email, for example `student@unipass.test`. Use **Stop-UniPass.bat** to finish. When the addresses change, use **Start-UniPass-Mobile.bat** and supply the new addresses. See [phone setup and verified results](PHYSICAL_PHONE_LOGIN.md).

Use PowerShell 7 in C:\Users\Khali\Desktop\unipass under the Windows account that built this APK. Stop any previous instance with Stop-UniPass.bat and wait for shutdown. Keep the launcher open until finished.

## Windows emulator

~~~powershell
pwsh -NoProfile -File .\Start-UniPass.ps1 -Station -BuiltUI -Mobile
~~~

Wait for trusted mobile HTTPS readiness. The Android emulator maps 10.0.2.2 to the host loopback listener. Enter **10.0.2.2** in the app. The phone’s 127.0.0.1 points to the phone itself. The APK uses HTTPS on 5443. The browser portal at port 5173 is local to the laptop.

## Phone on a trusted private network

Connect both devices to the same trusted network without client isolation. Confirm the laptop's active adapter is Private or DomainAuthenticated. Do not change an untrusted network profile. Find both current IPv4 addresses. Replace these examples with the actual laptop and phone addresses.

~~~powershell
Get-NetConnectionProfile
Get-NetIPAddress -AddressFamily IPv4
pwsh -NoProfile -File .\Start-UniPass.ps1 -Station -BuiltUI -Mobile -BindAddress 192.168.1.20 -PhoneAddress 192.168.1.21
~~~

Use the laptop address shown by the launcher, without a scheme, path or port. The application trusts the embedded public issuer for the corresponding workstation. No system-wide root installation is required for the APK. Each launch creates a short-lived server certificate with the selected address. Restart after IP changes and change server in the app. Stop if validation fails. Check clock, address, signing workstation, approved peer and certificate validity. Never click through TLS errors.

No firewall settings were changed. If required, ask the network administrator for a temporary inbound TCP rule limited to port 5443, the selected private interface and local address, the single phone source address and the application. Remove the rule after testing. No router forwarding, database, Vite or FaceService exposure. The dedicated Chrome station at `https://LAPTOP-IP:5443/station.html` needs separately managed, verified browser trust and registered devices. APK trust does not apply to Chrome. Never install a private signing key on a phone.

When offline, verify the result of the last transaction after reconnection before submitting anything again. Use the Change server option to return to setup. A real deployment requires a reviewed production hostname, certificate chain and release build.

## Quick launch and acceptance

On this computer, stop the current portal with Stop-UniPass.bat. Wait for the shutdown message. Double-click Start-UniPass-Mobile.bat in the project or Launchers folder. Press Enter for emulator mode, or supply the laptop and phone private IPv4 addresses when prompted. The launcher prints both the desktop URL and the exact Android address. It refuses a Public network for LAN mode. Do not change the profile of a public or untrusted network.

Verify the checksum and follow ANDROID_INSTALLATION_GUIDE.md. On the phone select Change server if needed. Enter only the laptop IP. Wait for the login form. Check the following accounts one at a time, using the separately provided passwords. Confirm the expected dashboard, open the named screen, sign out, press Back and confirm the previous screen stays private.

| Account | Expected dashboard | Example read |
|---|---|---|
| admin@unipass.test | Administrator | Audit and reports |
| student@unipass.test | Student | DEMO-S01 timetable |
| teacher@unipass.test | Teacher | DEMO-T01 assigned classes |
| security@unipass.test | Security Staff | Authorized visitor records |
| librarian@unipass.test | Librarian | Catalogue and returns |

Do not create sample domain transactions on the retained catalog for a smoke test. Schedule authorized physical write tests with the operator in an isolated trial. Verify controlled network failure and recovery before retrying a transaction. Repeat foreground and sign-out tests. Record only OS, WebView version, outcome and timing. Stop mobile mode and start the desktop launcher when finished.

## Trial record checks

Phone authentication and dashboard data passed. Physical write trials are pending. For a supervised write trial the operator must first provide approved disposable records and a separately reviewed target for the phone. The supplied launcher deliberately pins UniPassFrontendTest. Keep the retained-account smoke check read-only. Do not repoint this launcher at a different database.

1. Use synthetic identities and a classroom with an eligible test record. Have the Student file a test complaint and leave request, then reload both lists. Have the Teacher submit leave and request a correction. Check the original mark before approval.
2. Register a fictitious visitor as Security Staff. Verify that entry is unavailable before review. In the Administrator session decide the visit, both leave requests, complaint and correction. Verify audit records and export only the approved test records.
3. Reopen each decision as its owner, check exact links and compare unread counts before and after marking a message read. Verify the final attendance mark, then record and confirm visitor entry and exit.
4. As Librarian issue one synthetic copy, verify availability, return it and reopen loan history. After testing compare expected counts and confirm cleanup with the operator. Keep the personal phone out of the separate Chrome station trial until the institution authorizes it.
