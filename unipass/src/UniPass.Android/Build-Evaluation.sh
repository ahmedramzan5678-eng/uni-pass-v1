#!/usr/bin/env bash
# Local development build, independent of the original workstation's signing identity.
set -euo pipefail
cd "$(dirname "$0")"
: "${ANDROID_HOME:?Set ANDROID_HOME to an Android SDK with API 36}"
: "${UNIPASS_ISSUER:?Path to the paired development issuer public certificate (DER)}"
: "${UNIPASS_KEYSTORE:?Provide a development PKCS12 keystore outside the repository}"
: "${UP_SIGN_PASS:?Set the keystore password in the environment}"
bt="${BUILD_TOOLS:-$ANDROID_HOME/build-tools/36.0.0}"
sdk="$ANDROID_HOME/platforms/android-36/android.jar"
sourceDir=app/src/main
web=../UniPass.Web/dist
bash prepare-mobile.sh
python3 ../UniPass.FaceService/model_files.py
test -f "$web/index.html" || { echo 'Build UniPass.Web first.' >&2; exit 1; }
stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
mkdir -p "$stage"/{res/raw,assets/public,generated,classes,dex} build
cp -R "$sourceDir/res/." "$stage/res"
openssl x509 -inform DER -in "$UNIPASS_ISSUER" -outform DER -out "$stage/res/raw/unipass_issuer.cer"
cp -R "$web/index.html" "$web/assets" "$stage/assets/public/"
if find "$stage/assets" -type f | grep -Ev '\.(js|html|woff2|css|svg|png|webp)$'; then exit 1; fi
mkdir -p "$stage/assets/face" "$stage/lib"
cp -r "$sourceDir/assets/notices" "$stage/assets/"
cp ../../models/face/face_detection_yunet_2023mar.onnx ../../models/face/face_recognition_sface_2021dec.onnx "$stage/assets/face/"
for abi in arm64-v8a armeabi-v7a; do
  mkdir -p "$stage/lib/$abi"
  for so in libopencv_java4.so libc++_shared.so; do
    unzip -p build/vendor/camera.aar "jni/$abi/$so" > "$stage/lib/$abi/$so"
  done
done
"$bt/aapt2" compile --dir "$stage/res" -o "$stage/res.zip"
"$bt/aapt2" link -o "$stage/unsigned.apk" -I "$sdk" --manifest "$sourceDir/AndroidManifest.xml" \
  --rename-manifest-package com.unipass.app.pilot --java "$stage/generated" -A "$stage/assets" "$stage/res.zip"
mapfile -t files < <(find "$sourceDir/java" "$stage/generated" -name '*.java')
java -m jdk.compiler/com.sun.tools.javac.Main -source 8 -target 8 -encoding UTF-8 -bootclasspath "$sdk" \
  -classpath "$bt/core-lambda-stubs.jar:build/vendor/zxing.jar:build/vendor/opencv.jar" -d "$stage/classes" "${files[@]}"
(cd "$stage/classes" && zip -qr ../app.jar .)
java -Xmx1024m -cp "$bt/lib/d8.jar" com.android.tools.r8.D8 --min-api 28 --lib "$sdk" --output "$stage/dex" "$stage/app.jar" build/vendor/zxing.jar build/vendor/opencv.jar
(cd "$stage/dex" && zip -q ../unsigned.apk classes.dex)
(cd "$stage" && zip -qr unsigned.apk lib)
"$bt/zipalign" -P 16 -f 4 "$stage/unsigned.apk" "$stage/aligned.apk"
out=build/UniPass-1.4.0.apk
java -jar "$bt/lib/apksigner.jar" sign --ks "$UNIPASS_KEYSTORE" --ks-pass env:UP_SIGN_PASS --key-pass env:UP_SIGN_PASS --out "$out" "$stage/aligned.apk"
java -jar "$bt/lib/apksigner.jar" verify --verbose --print-certs "$out"
"$bt/zipalign" -c -P 16 4 "$out"
"$bt/aapt" dump badging "$out" | grep -E 'package:|launchable-activity:|sdkVersion:|targetSdkVersion:|uses-permission:'
sha256sum "$out"
