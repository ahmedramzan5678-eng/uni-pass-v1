#requires -Version 7.0
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location $PSScriptRoot
$repo=(Resolve-Path '../..').Path
$web="$repo/src/UniPass.Web/dist"
$src="$PSScriptRoot/app/src/main"
$bt="$env:ANDROID_HOME/build-tools/36.0.0"
$jar="$env:ANDROID_HOME/platforms/android-36/android.jar"
if(!(Test-Path "$web/index.html")){throw 'Build the web application first.'}
$stage=Join-Path $env:TEMP ('unipass-debug-'+[guid]::NewGuid().ToString('N'))
foreach($sub in 'res','assets/public','generated','classes','dex'){
    [void][IO.Directory]::CreateDirectory("$stage/$sub")
}
Copy-Item "$src/res/*" "$stage/res" -Recurse
Copy-Item "$web/index.html" "$stage/assets/public"
Copy-Item "$web/assets" "$stage/assets/public" -Recurse
if(Get-ChildItem "$stage/assets" -File -Recurse | Where-Object Extension -NotIn '.js','.html','.woff2','.css','.svg','.png','.webp'){throw 'Unexpected web content'}
# Fetch the same pinned Android dependencies as the evaluation build.
function Get-UniPassArtifact([string]$Path,[string]$Remote,[string]$Hash) {
    Invoke-WebRequest "https://repo.maven.apache.org/maven2/$Remote" -OutFile $Path
    if((Get-FileHash -Algorithm SHA256 -Path $Path).Hash -ne $Hash){throw 'Mobile dependency mismatch'}
}
Get-UniPassArtifact "$stage/zxing.jar" 'com/google/zxing/core/3.5.3/core-3.5.3.jar' '8d8064c1636fdaef7189dd9055c7d59950a8940a12f2293956446ec3c109fd82'
Get-UniPassArtifact "$stage/camera.aar" 'org/opencv/opencv/4.12.0/opencv-4.12.0.aar' 'f71846a313388d9da667a59be1e921669fcf792d1ba264b3898253ca789bc3f0'
[IO.Compression.ZipFile]::ExtractToDirectory("$stage/camera.aar","$stage/opencv")
[void][IO.Directory]::CreateDirectory("$stage/lib")
foreach($abi in 'arm64-v8a','armeabi-v7a'){
    Copy-Item "$stage/opencv/jni/$abi" "$stage/lib/$abi" -Recurse
}
& "$repo/.venv/Scripts/python.exe" "$repo/src/UniPass.FaceService/model_files.py"
if($LASTEXITCODE -ne 0){throw 'Face model integrity check failed'}
Copy-Item "$src/assets/notices" "$stage/assets/notices" -Recurse
[void][IO.Directory]::CreateDirectory("$stage/assets/face")
foreach($name in 'face_detection_yunet_2023mar.onnx','face_recognition_sface_2021dec.onnx'){
    Copy-Item "$repo/models/face/$name" "$stage/assets/face"
}
& "$repo/tools/MobileCertificate.ps1" -Initialize -Address '127.0.0.1' | Out-Null
$private=Join-Path $env:LOCALAPPDATA 'UniPass/Mobile'
[void][IO.Directory]::CreateDirectory("$stage/res/raw")
Copy-Item "$private/unipass-dev.cer" "$stage/res/raw/unipass_issuer.cer"
& "$bt/aapt2.exe" compile --dir "$stage/res" -o "$stage/res.zip"
& "$bt/aapt2.exe" link -o "$stage/unsigned.apk" -I $jar --manifest "$src/AndroidManifest.xml" --java "$stage/generated" "$stage/res.zip"
$javaFiles=@(Get-ChildItem "$src/java","$stage/generated" -Filter *.java -File -Recurse | ForEach-Object FullName)
& "$env:JAVA_HOME/bin/javac.exe" -source 8 -target 8 -encoding UTF-8 -bootclasspath $jar -classpath "$bt/core-lambda-stubs.jar;$stage/zxing.jar;$stage/opencv/classes.jar" -d "$stage/classes" @javaFiles
& "$env:JAVA_HOME/bin/jar.exe" cf "$stage/app.jar" -C "$stage/classes" .
& "$env:JAVA_HOME/bin/java.exe" -Xmx1024m -cp "$bt/lib/d8.jar" com.android.tools.r8.D8 --min-api 28 --lib $jar --output "$stage/dex" "$stage/app.jar" "$stage/zxing.jar" "$stage/opencv/classes.jar"
$pkg=[IO.Compression.ZipFile]::Open("$stage/unsigned.apk",'Update')
try{
    # AAPT2 on Windows may preserve backslashes in nested asset names.
    foreach($f in Get-ChildItem "$stage/assets","$stage/lib" -File -Recurse){
        $relative=[IO.Path]::GetRelativePath($stage,$f.FullName).Replace('\','/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($pkg,$f.FullName,$relative)
    }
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
    & "$env:JAVA_HOME/bin/java.exe" -Xmx128m -jar "$bt/lib/apksigner.jar" sign --ks $key --ks-key-alias unipassdebug --ks-pass env:UP_SIGN_PASS --key-pass env:UP_SIGN_PASS --out "$stage/signed.apk" "$stage/aligned.apk"
}finally{Remove-Item Env:UP_SIGN_PASS -ErrorAction SilentlyContinue}
& "$env:JAVA_HOME/bin/java.exe" -Xmx128m -jar "$bt/lib/apksigner.jar" verify --verbose --print-certs "$stage/signed.apk"
& "$bt/zipalign.exe" -c -P 16 4 "$stage/signed.apk"
& "$bt/aapt.exe" dump badging "$stage/signed.apk"
& "$bt/aapt.exe" dump permissions "$stage/signed.apk"
$result="$PSScriptRoot/build/outputs/apk/debug"
[void][IO.Directory]::CreateDirectory($result)
Copy-Item "$stage/signed.apk" "$result/UniPass-Debug.apk" -Force
Get-FileHash "$result/UniPass-Debug.apk" | ForEach-Object Hash
