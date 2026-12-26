#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
bash prepare-mobile.sh
src=app/src/main/java/com/unipass/app
cp="build/vendor/zxing.jar:build/vendor/opencv.jar:$ANDROID_HOME/platforms/android-36/android.jar"
java -m jdk.compiler/com.sun.tools.javac.Main -cp "$cp" -d build/test "$src"/{DemoQr,LocalFace,TapProtocol,Endpoint}.java TapTest.java EndpointTest.java
java -cp "build/test:$cp" com.unipass.app.TapTest
java -cp "build/test:$cp" com.unipass.app.EndpointTest
