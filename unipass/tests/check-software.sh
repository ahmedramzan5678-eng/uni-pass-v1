#!/usr/bin/env bash
# Local Linux software checks. No external relay, campus data, SQL instance or reader.
set -euo pipefail
cd "$(dirname "$0")/.."
unset UNIPASS_TEST_SQL UNIPASS_TEST_SMTP_PORT UNIPASS_TEST_SMTP_PASSWORD
export Mail__Enabled=false
test -x .venv/bin/python || { echo 'Prepare the test environment in PROJECT-STATUS.md first.' >&2; exit 1; }
.venv/bin/python src/UniPass.FaceService/model_files.py
(cd src/UniPass.FaceService && ../../.venv/bin/python -m pytest -q)
UNIPASS_TEST_VERIFIER=1 dotnet test tests/UniPass.Tests/UniPass.Tests.csproj --no-restore
dotnet ef migrations has-pending-model-changes --no-build --project src/UniPass.Api
python3 tests/mail/loopback.py
(
  cd src/UniPass.Android
  java -m jdk.compiler/com.sun.tools.javac.Main -d build/endpoints app/src/main/java/com/unipass/app/Endpoint.java EndpointTest.java
  java -cp build/endpoints com.unipass.app.EndpointTest
)
cd src/UniPass.Web
npm run lint
npm run checkformat
npm test
npm run build
node tests/build-offline.cjs
UNIPASS_AXE=1 node tests/offline-android.cjs
STANDALONE=1 node tests/offline-android.cjs
node tests/session-matrix.cjs
node tests/station-outages.cjs
