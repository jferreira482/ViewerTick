#!/bin/bash
# Builds the Android app without Gradle. Needs the Android SDK (ANDROID_HOME) and Java 17. Leaves an unsigned APK in build/android
# and, with "debug" as argument, one signed with a throw-away key for tests
set -euo pipefail
cd "$(dirname "$0")/../.."; B=build/android; rm -rf "$B"; mkdir -p "$B/assets" "$B/res" "$B/java" "$B/classes" "$B/dex"
T=$(ls -d "$ANDROID_HOME"/build-tools/[0-9]* | grep -v rc | sort -V | tail -1); J="$ANDROID_HOME/platforms/android-34/android.jar"
cp src/shared/app.html src/shared/app.js src/shared/core.js src/shared/look.js "$B/assets/"; cp -r src/android/res/* "$B/res/"; mkdir -p "$B/res/drawable-nodpi"; cp src/shared/icon.png "$B/res/drawable-nodpi/icon.png"
"$T/aapt2" compile --dir "$B/res" -o "$B/res.zip"
"$T/aapt2" link ${1:+--debug-mode} -I "$J" --manifest src/android/AndroidManifest.xml -A "$B/assets" --java "$B/java" -o "$B/base.apk" "$B/res.zip"
javac -Xlint:-options -source 8 -target 8 -encoding UTF-8 -bootclasspath "$J" -classpath "$J:$T/core-lambda-stubs.jar" -d "$B/classes" $(find "$B/java" src/android -name '*.java')
"$T/d8" --release --min-api 24 --lib "$J" --output "$B/dex" $(find "$B/classes" -name '*.class')
(cd "$B/dex" && zip -q -X ../base.apk classes.dex)
"$T/zipalign" -f -p 4 "$B/base.apk" "$B/unsigned.apk"
if [ -n "${1:-}" ]; then
  keytool -genkeypair -keystore "$B/test.p12" -storetype PKCS12 -storepass android -alias t -keyalg RSA -keysize 2048 -validity 30 -dname CN=test 2>/dev/null
  "$T/apksigner" sign --ks "$B/test.p12" --ks-pass pass:android --min-sdk-version 24 --out "$B/debug.apk" "$B/unsigned.apk"
fi
