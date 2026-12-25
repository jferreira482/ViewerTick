#!/bin/bash
# Builds ViewerTick.app for Apple and Intel Macs and zips it. Needs only Apple's command line tools
set -euo pipefail
cd "$(dirname "$0")/../.."; B=build/mac; A=$B/ViewerTick.app/Contents
rm -rf "$B"; mkdir -p "$A/MacOS" "$A/Resources" "$B/icon.iconset"
for x in arm64 x86_64; do swiftc -swift-version 5 -O -target $x-apple-macos11.0 -o "$B/$x" src/mac/main.swift; done
lipo -create "$B/arm64" "$B/x86_64" -output "$A/MacOS/ViewerTick"
cp src/mac/Info.plist "$A/"; cp src/shared/app.html src/shared/app.js src/shared/core.js src/shared/look.js src/overlay.html "$A/Resources/"
for s in 16 32 128 256 512; do d=$((s*2)); sips -z $s $s src/shared/icon.png --out "$B/icon.iconset/icon_${s}x${s}.png" >/dev/null; sips -z $d $d src/shared/icon.png --out "$B/icon.iconset/icon_${s}x${s}@2x.png" >/dev/null; done
iconutil -c icns "$B/icon.iconset" -o "$A/Resources/icon.icns"
codesign --force --sign - "$B/ViewerTick.app"; codesign --verify --strict "$B/ViewerTick.app"
ditto -c -k --keepParent "$B/ViewerTick.app" ViewerTick-Mac.zip
