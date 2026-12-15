# UniPass prototype interfaces

## Pilot decision · 15 December

No issuer specification was supplied. Confirm deployed technology, operating frequency, protocol, unique identifier visibility and stability, key or vendor SDK requirements, and supported drivers in writing. A 125 kHz credential and a 13.56 MHz credential require separate compatibility evidence. Evaluate a loan reader and matching issued samples before selecting a product. The Android role APK has no reader or camera role. For camera evaluation use a supported, updated Chrome and Android build, front camera, trusted HTTPS, explicit per-site permission, adjustable eye-level mount, diffuse light, power supply and private operator supervision. End the capture session and confirm camera release after every test.

## Decision

A physical reader and specific card family have not been selected or tested. The verified software input is a supervised DEMO code over a paired C# station API. Frequency, card technology, firmware, driver and operating range are compatibility decisions. Do not buy a campus batch on this evidence. Start with written compatibility confirmation and a loan unit. A physical proof of concept remains separate from operational rollout.

## Reader boundary

The adapter belongs on the operator side of the C# station boundary. Keep vendor libraries and raw reader data outside React, Flask and attendance business rules. The existing manual reader form and HTTP scan request are the simulator. Use its registered reader identity, session and scan to exercise the server before hardware arrives.

| Candidate | Confirm on Windows 11 before selection | Software responsibility |
|---|---|---|
| USB HID keyboard | Exact prefix, suffix, layout, focus and no extra keystrokes | Dedicated scan field, strict framing, discard partial or unfocused input |
| USB serial | Signed driver, COM identity, documented framing and reconnect behavior | Bound frame length, handle unplug and timeout, resynchronize before accepting a new scan |
| PC/SC | Reader, driver and card standard support, required commands and identifier visibility | One active reader and explicit present or removed state |
| Vendor SDK | Official redistribution rights, supported .NET or documented native ABI, architecture and updates | Isolate callbacks, clear buffers and translate vendor failures to controlled station states |

Require a matched reader and credential family with stable, documented identifiers across the target campus cards. Check byte length, byte order, leading zeros, decimal versus hexadecimal presentation, encoding, randomization and collision behavior against vendor documentation. Reject ambiguous conversions. No selected device has an approved normalization mapping. The simulator accepts only uppercase ASCII DEMO- followed by 4 to 24 uppercase alphanumerics. Never relabel a physical UID as a demo code. Require an approved mapping, migration compatibility and test evidence before enabling a physical mode.

Reader scan uses POST /api/station/{reader}/scan with code and class session. The paired camera posts a raw JPEG or PNG, at most 4 MiB, to /api/station/{camera}/capture/{correlation}. Both require their own X-Device-Credential and refuse browser cookies. Keep the rotated credential private and ephemeral. An ambiguous network failure calls for readback and operator recovery. Do not queue attendance offline, silently retry a write or infer attendance from a scan. On reconnect discard partial input, verify device status and rescan only after reconciling the last result. The transaction has a 90-second lifetime and must remain inside the attendance window. After five mismatches, route the case to the assigned teacher. The permanent duplicate guard is one mark per student and session.

## Cards, Android and station

Use blank, clearly labelled test cards compatible with the evaluation reader. Register to eligible synthetic students only after a separate device pilot is authorized. Exercise suspended, inactive, released, lost, replaced and retired states. Preserve assignment history and never rely on the card identifier alone for attendance.

Use an existing supported Android phone with up-to-date Chrome, functioning front camera, charging supply and an adjustable non-slip mount. Require a trusted HTTPS hostname, a working permission prompt, a private staff-controlled profile, stable power and reliable campus networking. Confirm clear, even light, framing for different heights, background privacy and a supervised queue. Avoid glare and bystander capture. Do not expose Waitress to the phone. The operator workstation needs the approved Windows driver, available USB ports, service reachability and consistent time. The browser speaks only to C#. The verifier runs privately on loopback. No Android application or physical gate controller is included.

## Prototype purchase recommendation

Borrow first. If a purchase is necessary after compatibility review, start with one returnable reader, five matched test cards and two spares. Reuse the Windows station and Android phone where suitable. A mount and power supply are needed if unavailable. Spare cable, diffuse light and backup power are optional. Decide campus quantities, redundancy and networking only after observed queue throughput and accessibility testing. No procurement has occurred.

## Issuer and supplier checklist

Ask the card issuer for a written specification and a non-personal test card. Record the exact frequency, protocol, card generation, identifier source and whether authenticated reads or protected application data are required. If the issuer specifies 125 kHz, require that exact low-frequency format. If it specifies 13.56 MHz, require the exact supported protocol and credential technology as well. Neither example is a UniPass requirement. Decline devices that provide a random or truncated identifier without an approved stable alternative. Obtain a supplier sample for both the old and replacement card generations. Require confirmation of signed Windows 11 support, x64 SDK terms if relevant, documented errors, disconnect detection, warranty and return rights.

Compare two independently captured test readings against issuer-provided expected bytes. Specify exactly one transformation into the approved canonical format and preserve length and leading zeroes. Require documented test cases for byte order, decimal and hexadecimal representations, partial frames, duplicate reads and collisions. Never route physical values through the synthetic prefix. The adapter should emit one validated identifier with the registered reader and session. Report disconnected, invalid or ambiguous reads to the operator and clear buffers on disconnect. Keep transport retries separate from confirmed attendance.

Use one attended Windows workstation, one reader, one Android phone, a powered USB connection, rated phone charger, secured cables and one adjustable mount. Plan an isolated network with synchronized clocks and a trusted private origin accessible by the phone. Allow only station-to-API traffic from that network. Keep database and verifier access private. Demonstrate foreground focus, single-subject framing, stop and recovery with the operator. Defer multiple stations, additional spares, managed device fleets, power redundancy and support contracts until measured pilot capacity is available.
