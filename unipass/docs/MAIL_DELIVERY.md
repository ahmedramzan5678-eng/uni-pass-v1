# Invitation and recovery mail

Mail is off by default. The development mailbox remains restricted to approved local development catalogs. The offline APK and HTML never send messages. Use only synthetic recipients during evaluation.

## Enable an approved relay

Use API process settings from your secret manager. Keep credentials out of repository files, logs and command history. Supply a persistent, access-controlled ASP.NET Data Protection key ring for all processes that use the same database and app identity. Back it up and test key recovery before use. Do not reuse the test key ring. Apply the InvitationDispatch migration first.

| Setting | Meaning |
|---|---|
| Mail__Enabled | Set to true only after the sender and recipient domains have been approved. |
| Mail__Host | Relay DNS hostname with a trusted certificate. |
| Mail__Port | 587 by default. The relay must support STARTTLS and username/password authentication. |
| Mail__Username and Mail__Password | Dedicated relay credentials supplied privately. |
| Mail__Sender | One verified sender address without a display name. |
| Mail__Domains__0 | Exact allowed recipient domain without @. Use further numbered entries for additional domains. |

Before enabling a worker on an existing catalog, review pending dispatches. Disabling the worker pauses delivery. Enabling it resumes eligible queued work. A private invitation stays private until resent. Never use a production relay with seeded demo accounts.

## What the operator sees

Creating or resending an invitation commits an encrypted code alongside its digest. The worker claims it under SQL rowversion control. Temporary SMTP rejections can retry after 1, 5 and 15 minutes within the 24-hour validity period. A permanent rejection fails the dispatch. A lost acknowledgement or abandoned send is marked Unconfirmed without automatic replay. A worker that restarts can resolve an abandoned claim after two minutes. Resending rotates the code. A revoked or used code no longer works, even if a message was already in transit.

Accepted means the relay accepted the message. Confirm inbox delivery separately. For a verified bounce, run the API with the interactive operator argument `--record-bounce` and enter the X-UniPass-Delivery identifier from the provider's report. It only applies to a pending invitation with that current identifier. Revoke the invitation if the address is incorrect. Marking a bounce alone does not invalidate a code. No automatic provider webhook is configured.

For password recovery, verify identity first. Run the API interactively with `--email-recovery` and enter the account email at the private prompt. A single-use code expires after 15 minutes. Recovery is sent directly with no background retry. Resolve an uncertain delivery with the recipient before issuing a replacement. Never ask for the code or store it with a ticket.

## Rehearsal

From unipass, use `python3 tests/mail/loopback.py` after a locked .NET restore on Linux. The test requires OpenSSL and an available loopback port. Its temporary relay requires TLS before authentication and accepts only synthetic example.invalid addresses. The temporary trust setting is scoped to the child test process. No external mail is sent. A real provider still needs an authorized sandbox delivery, rejection and bounce test.
