# Install UniPass on the existing phone

1. Use a test phone with Android 9 or newer and an up-to-date Android System WebView. Verify the SHA-256 in APK-SHA256.txt against Get-FileHash .\UniPass-Debug.apk on the issuing computer. Check again after transfer if the phone supports checksums.
2. Transfer only UniPass-Debug.apk using a trusted USB connection. Do not transfer signing material, database files, private certificates or the test runner.
3. Open it using the trusted file manager. Allow installation from that source only if permitted and needed. Install, then revoke the temporary source permission. Do not override device management or security warnings.
4. Follow ANDROID_BACKEND_CONNECTION_GUIDE.md. Open UniPass, enter the laptop’s private IPv4 address and choose Connect securely. Sign in using an existing lab account. Check the expected role and its dashboard. Sign out when done.
5. Verify rotation, keyboard, system back, foregrounding, failed connections, reconnect, scoped downloads, expiry and logout on this device. Confirm signed-out private pages remain hidden. Record only outcomes. Physical camera testing is a separate Chrome station task.

A signature mismatch requires the original signer or a deliberate reinstall after reviewing local app data. Never uninstall an existing production app as a workaround. If the device is managed, obtain the operator's installation policy first.
