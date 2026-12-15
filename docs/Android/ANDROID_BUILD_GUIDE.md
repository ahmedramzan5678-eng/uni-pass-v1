# Rebuild UniPass Debug

This machine uses a portable Windows SDK under D:\UniPass-Build. The required components are JDK 21, Gradle 8.14.3, Android platform 36, Build Tools 36.0.0, platform tools, PowerShell 7, Node and the existing locked npm dependencies. Set up local dependencies as described in LOCAL_STARTUP_GUIDE.md. Gradle invokes SDK tools directly. No Android Studio project sync or remote Gradle plugins are required.

~~~powershell
Set-Location C:\Users\Khali\Desktop\unipass
$tools = 'D:\UniPass-Build'
$env:JAVA_HOME = "$tools\jdk"
$env:ANDROID_HOME = "$tools\sdk"
$env:GRADLE_USER_HOME = "$tools\gradle-cache"
$env:ANDROID_USER_HOME = "$tools\user-android"
$env:ANDROID_AVD_HOME = "$tools\avd"
$env:TEMP = "$tools\tmp"
$env:TMP = $env:TEMP
$env:Path = "$env:JAVA_HOME\bin;$env:ANDROID_HOME\platform-tools;$env:ANDROID_HOME\emulator;$tools\gradle-8.14.3\bin;$env:Path"
Push-Location src\UniPass.Web
node node_modules/vite/bin/vite.js build
if ($LASTEXITCODE) { throw 'Web build failed' }
Pop-Location
Set-Location src\UniPass.Android
gradle --no-daemon --max-workers 2 --project-cache-dir "$tools\gradle-project" verifyEndpoint assembleDebug
if ($LASTEXITCODE) { throw 'Android build failed' }
Get-FileHash .\build\outputs\apk\debug\UniPass-Debug.apk -Algorithm SHA256
~~~

The build initializes a per-user development issuer and local signing identity in LocalAppData under UniPass/Mobile. DPAPI protects the issuer and signing password. Never distribute that directory. Only the CA public certificate enters the app. Rebuilding with another issuer changes trust. Another signing identity also prevents updating an installed copy in place. The script prints the signature, alignment check failures, permissions, label, version and hash. Verify the new archive before replacing a distributed package. Stop the emulator and memory-heavy jobs before rebuilding.

The separate verification folder contains the test instrumentation. It is excluded from the app. Build it only on the test workstation with Build-Checks.ps1, using the same signing identity. Test on the dedicated UniPassTest emulator at emulator-5562 only. Never install the test runner on a user's phone or include it in a release. Remove it after testing.


## Reproduce the disposable checks

Use the SDK environment above on the original issuing Windows profile. Set the two Development variables and the explicit test connection from LOCAL_STARTUP_GUIDE.md. Build WebFixture with that guide. Stop the portal and wait for port 5443 to close. Use only the existing isolated UniPassTest emulator on port 5562. Confirm the selected AVD, app signer, APK checksum and a clean test Downloads folder first. Leave personal files alone. Start with the verified app installed and configured for 10.0.2.2. These commands exercise synthetic data in temporary LocalDB instances. They do not use the retained account passwords.

~~~powershell
Set-Location C:\Users\Khali\Desktop\unipass
if ((@(adb -s emulator-5562 emu avd name)[0]).Trim() -ne 'UniPassTest') { throw 'Wrong device' }
& .\src\UniPass.Android\verification\Build-Checks.ps1
if ($LASTEXITCODE) { throw 'Companion build failed' }
adb -s emulator-5562 install -r .\src\UniPass.Android\build\check.apk
if ($LASTEXITCODE) { throw 'Companion install failed' }
$run = Join-Path $env:TEMP ('UniPass-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run | Out-Null
try {
    .\tools\Test-UniPassMobile.ps1 -Results "$run\accounts.txt" -AccountsOnly
    .\tools\Test-UniPassMobile.ps1 -Results "$run\decisions.txt" -DecisionsOnly
    .\tools\Test-UniPassMobile.ps1 -Results "$run\resume.txt" -ResumeOnly
    .\tools\Test-UniPassMobile.ps1 -Results "$run\picker.txt" -ReportsOnly
} finally {
    adb -s emulator-5562 uninstall com.unipass.check
}
~~~

The decision test uses an extra disposable staff identity. The report test uses Android DocumentsUI with English labels and Downloads selected. Before another run verify the three files, then remove only the synthetic outputs from this run. The no-switch business sequence includes the picker. Do not combine repeated saves into one result. Never log raw field values, share a test runner or send the APK private credentials.
