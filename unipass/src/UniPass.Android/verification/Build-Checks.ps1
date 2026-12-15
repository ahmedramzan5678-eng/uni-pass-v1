$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$src=$PWD.Path
$bt="$env:ANDROID_HOME/build-tools/36.0.0"
$jar="$env:ANDROID_HOME/platforms/android-36/android.jar"
$stage=Join-Path $env:TEMP ('unipass-debug-'+[guid]::NewGuid().ToString('N'))
foreach($sub in 'res','assets/public','generated','classes','dex'){
    [void][IO.Directory]::CreateDirectory("$stage/$sub")
}
$private=Join-Path $env:LOCALAPPDATA 'UniPass/Mobile'
& "$bt/aapt2.exe" link -o "$stage/unsigned.apk" -I $jar --manifest "$src/AndroidManifest.xml"
$javaFiles=@(Get-ChildItem "$src/java","$stage/generated" -Filter *.java -File -Recurse | ForEach-Object FullName)
& "$env:JAVA_HOME/bin/javac.exe" -source 8 -target 8 -encoding UTF-8 -bootclasspath $jar -classpath "$bt/core-lambda-stubs.jar" -d "$stage/classes" @javaFiles
& "$env:JAVA_HOME/bin/jar.exe" cf "$stage/app.jar" -C "$stage/classes" .
& "$env:JAVA_HOME/bin/java.exe" -Xmx256m -cp "$bt/lib/d8.jar" com.android.tools.r8.D8 --min-api 28 --lib $jar --output "$stage/dex" "$stage/app.jar"
$pkg=[IO.Compression.ZipFile]::Open("$stage/unsigned.apk",'Update')
try{
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($pkg,"$stage/dex/classes.dex",'classes.dex')
}finally{$pkg.Dispose()}
& "$bt/zipalign.exe" -P 16 -f 4 "$stage/unsigned.apk" "$stage/aligned.apk"
$key="$private/debug.p12"
$protected="$private/sign.dpapi"
$scope=[Security.Cryptography.DataProtectionScope]::CurrentUser
if(!(Test-Path $protected)){
    if(Test-Path $key){throw 'Existing debug identity requires its original protected credentials.'}
    $rnd=[Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
    [IO.File]::WriteAllBytes($protected,[Security.Cryptography.ProtectedData]::Protect($rnd,$null,$scope))
}
try{
    $env:UP_SIGN_PASS=[Convert]::ToBase64String([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($protected),$null,$scope))
    if(!(Test-Path $key)){
        & "$env:JAVA_HOME/bin/keytool.exe" -genkeypair -keystore $key -storetype PKCS12 -storepass:env UP_SIGN_PASS -keypass:env UP_SIGN_PASS -alias unipassdebug -dname 'CN=UniPass Local Debug' -keyalg RSA -keysize 3072 -validity 3650
    }
    & "$env:JAVA_HOME/bin/java.exe" -jar "$bt/lib/apksigner.jar" sign --ks $key --ks-key-alias unipassdebug --ks-pass env:UP_SIGN_PASS --key-pass env:UP_SIGN_PASS --out "$stage/signed.apk" "$stage/aligned.apk"
}finally{Remove-Item Env:UP_SIGN_PASS -ErrorAction SilentlyContinue}
& "$env:JAVA_HOME/bin/java.exe" -jar "$bt/lib/apksigner.jar" verify --verbose --print-certs "$stage/signed.apk"
& "$bt/zipalign.exe" -c -P 16 4 "$stage/signed.apk"
& "$bt/aapt.exe" dump badging "$stage/signed.apk"
& "$bt/aapt.exe" dump permissions "$stage/signed.apk"
[void][IO.Directory]::CreateDirectory("$src/../build")
Copy-Item "$stage/signed.apk" "$src/../build/check.apk" -Force
