#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build/vendor
get_asset(){
  if [ ! -f "build/vendor/$1" ]; then
    curl -fsSL "https://repo.maven.apache.org/maven2/$2" -o "build/vendor/$1.tmp"
    echo "$3  build/vendor/$1.tmp" | sha256sum -c -
    mv "build/vendor/$1.tmp" "build/vendor/$1"
  fi
  echo "$3  build/vendor/$1" | sha256sum -c -
}
get_asset zxing.jar com/google/zxing/core/3.5.3/core-3.5.3.jar 8d8064c1636fdaef7189dd9055c7d59950a8940a12f2293956446ec3c109fd82
get_asset camera.aar org/opencv/opencv/4.12.0/opencv-4.12.0.aar f71846a313388d9da667a59be1e921669fcf792d1ba264b3898253ca789bc3f0
unzip -p build/vendor/camera.aar classes.jar > build/vendor/opencv.jar
