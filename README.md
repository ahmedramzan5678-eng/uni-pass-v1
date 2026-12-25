# UniPass 1.3.0 · UET Lahore evaluation build

Start with [START-HERE.md](START-HERE.md) for the five-role demo. [PROJECT-STATUS.md](PROJECT-STATUS.md) lists verified results, the RFID boundary, remaining work and rebuild commands.

The web portal, Android host, ASP.NET Core API, station simulator, Python verification service and tests are in `unipass/`. Hardware specifications and older acceptance evidence are preserved under `UniPass-Deliverables/`. The older 1.1.0 results apply only to that build.

Version 1.3 adds an offline RFID practice flow, recent account activity, an optional encrypted SMTP delivery queue, and a database migration. See [mail setup](unipass/docs/MAIL_DELIVERY.md) and [software checks](unipass/tests/check-software.sh). The private delivery ZIP includes the signed Pilot APK and standalone HTML. Source checkouts can reproduce the web build using the handoff.

Keep all pilot data fictional. Live operation needs an approved environment, credentials, database and trusted HTTPS setup. No university connection or deployment is included.
