# UniPass 1.4.0 · Two-phone showcase

The Android portion runs locally. Use the signed Pilot APK on both phones. No laptop, account, Wi-Fi, payment wallet change or separate reader is needed for this rehearsal. The two phones do not sync their databases. The card displays a transfer acknowledgement. Sample attendance and notifications appear on the reader only.

## First test

1. Open UniPass Pilot → Phone-to-phone demo on both phones. If you configured a live server previously, hold the connection bar to reach the demo. Enable NFC and keep both phones unlocked.
2. Try the Spark 30 Pro as the student card if its app screen reports **Card emulation (HCE) · Supported**. Use the Camon 30 Pro as the reader. Only the student device needs HCE. If necessary, swap roles or use the Pixel 8a after checking its status.
3. On the student phone choose **Student card**. On the reader select **Reader station → Test a tap or QR**. Hold their backs together near the top and move slowly until the reader reports **NFC read successful**. This test makes no attendance entry.
4. Separate the phones. If the NFC antennas do not line up, remove thick cases, keep the card visible, check NFC on both devices and retry. To demonstrate the fallback, choose **Scan QR instead** on the reader, allow camera use, point its rear camera at the displayed card QR and press **Read QR**. Only the sample QR is accepted. Present this as a QR scan.

## Attendance demonstration

1. Select **Reader options → Set up face check**. Ask an adult volunteer for permission first. Let them read the prompt and opt in. They may decline and use the connection test instead.
2. With one face in view, choose **Use this face** on the reader. This registers a temporary reference for the fictional sample pass. The student phone does not need camera access.
3. Bring the phones together again or scan the backup QR. Separate them and point the reader's front camera toward the same volunteer. Within 90 seconds choose **Check match**.
4. After a successful match choose **View in offline portal → Student → Notifications**. Show the CS-204 Present entry and its NFC or QR label. Switch to Administrator → Attendance to check that the sample station has already recorded it once. Leaving the offline portal clears the rehearsal.
5. For a failure demonstration, let the time expire. No mark should appear. A mismatched comparison requires another scan. Five mismatches end the attempt. Switching apps or closing the reader discards the current face session.

The sample identity and QR payload are public. A fresh NFC transaction challenge ties a response to one reader request. It does not prove the identity of the sender. The exercise does not emulate a real university credential, use physical UID values or grant access. The camera checks similarity against a local volunteer reference without liveness detection. A photo could match. No image or face vector is sent to another device or persisted by this flow. Keep real attendance and security decisions outside this demo.

## Before presenting

Test both phones once in the presentation room. Verify the NFC success message, the QR alternative, camera permission denial, the 90-second timeout, a successful comparison and the reader's notification. If tap emulation is unavailable use the QR flow. If camera access is unavailable use **Explore offline demo → Administrator → Attendance** for the separately labelled simulator.
