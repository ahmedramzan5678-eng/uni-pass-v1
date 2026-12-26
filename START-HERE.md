# Try UniPass 1.4.0

## Android

Use `UniPass-Deliverables/Android/UniPass-1.4.0.apk` in the delivery ZIP or the matching separate APK. It is a signed evaluation package for Android 9 or later with a current Android System WebView. It uses the package ID `com.unipass.app.pilot`. This replaces Pilot 1.3.0 and can coexist with the older Lab package. Look for **UniPass Pilot** in the launcher. The package includes ARM64 and ARMv7 native libraries. Start with [Phone-to-phone demo](PHONE-DEMO.md) for a real NFC transfer, or **Explore offline demo** for the simulated five-role walkthrough.

Choose that button and select a role. Use the top bar to switch roles. No server, login or campus Wi-Fi is needed in the demo. A native device launch still needs confirmation.

## Computer

Open `UniPass-Offline-1.4.0.html` from the delivery ZIP or the separate download in a current browser. Open the account menu to switch roles. This self-contained copy uses sample data and blocks network calls. The local browser must allow JavaScript. It needs no Windows installation.

## Five-minute walkthrough

1. Choose Student. Open My Pass and flip it. The sample pass grants no access.
2. Submit a leave request. Keep its number and switch to Administrator without reloading.
3. Review the request under Leave. Switch back to Student and check the decision and notification.
4. In Librarian, issue the available copy LIB-002 to DEMO-CS-001 with a future due date. Return it using the loan number.
5. Register a fictional visitor as Security Staff. Approve the visit as Administrator. Record entry and exit as Security Staff.
6. Explore the teacher timetable. Under Administrator, use Reports to filter and export CSV, XLSX or PDF.

7. In Administrator → Attendance, open the RFID attendance simulator. Suspend the sample card and reactivate it. Scan and simulate a mismatch, then scan again and simulate a match within 90 seconds. Switch to Student → Notifications to see the recording. The simulation never opens a camera.
8. Open Account Activity for recent sample events. Connected mode shows up to 20 personal account events.

Use fictional details only. Leaving or reloading clears the sample records. Files explicitly exported to the device remain there. The native demo, HTML demo and live service keep separate data.

## Connected mode

The live option needs a private IPv4 address, the matching trusted issuer and an operator-configured backend on port 5443. This build embeds the public development issuer from the original team APK. A different issuer needs a paired build. Do not bypass certificate errors. Deploy the matching API and confirm all eight database migrations, ending with InvitationDispatch. See [project status](PROJECT-STATUS.md) before live evaluation.

The archived UniPass-Debug.apk is a separate 1.1.0 reference. Its digest and the older Android manuals describe that version.
