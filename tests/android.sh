#!/bin/bash
# Runs the test build on an emulator against the pretend YouTube and clock
set -uo pipefail
cd "$(dirname "$0")/.."; O=build/out; mkdir -p "$O"; bad=0; ok() { if eval "$2"; then echo "ok    $1"; else echo "FAIL  $1"; bad=1; fi; }
N=io.github.jferreira482.viewertick; S=$(adb shell getprop ro.build.version.sdk | tr -d '\r'); echo "Android API $S"
(cd tests && rm -f clock.log && node fake.js 220000) & adb reverse tcp:8141 tcp:8141; adb reverse tcp:8142 tcp:8142; adb logcat -c
adb install -r build/android/debug.apk; [ "$S" -ge 33 ] && adb shell pm grant $N android.permission.POST_NOTIFICATIONS
adb shell am start -W -n $N/.Main --es api http://127.0.0.1:8141/yt; for i in $(seq 30); do sleep 1; grep -q '"dt"' tests/clock.log 2>/dev/null && break; done
ok 'number on the clock' 'grep -q "\"dt\"" tests/clock.log'; sleep 2; adb exec-out screencap -p > "$O/android-$S.png"
note() { adb shell dumpsys notification --noredact | grep -m1 'android.title=.*watching on YouTube'; }
for i in $(seq 12); do [ -n "$(note)" ] && break; sleep 1; done; echo "$(note)"; ok 'notification with the number' 'note | grep -q "watching on YouTube"'; [ "$S" -ge 29 ] && ok 'service running' 'adb shell dumpsys activity services $N | grep -q "isForeground=true"'
L=$(wc -l < tests/clock.log); adb shell input keyevent HOME; sleep 36; ok 'goes on behind another app' '[ "$(wc -l < tests/clock.log)" -gt "$L" ]'
adb shell cmd statusbar expand-notifications; sleep 2; adb exec-out screencap -p > "$O/android-note-$S.png"; adb shell cmd statusbar collapse
# The same with an AWTRIX NG clock
adb shell am force-stop $N; : > tests/clock.log; adb shell am start -W -n $N/.Main --es api http://127.0.0.1:8141/yt --es clock 127.0.0.1:8142 | grep Status
for i in $(seq 30); do sleep 1; grep -q '^NG PUT .*"text"' tests/clock.log && break; done; ok 'number on an AWTRIX NG clock' 'grep -q "^NG PUT .*pushed/viewertick.*\"text\"" tests/clock.log'
ok 'no crash' '! adb logcat -d -b crash | grep -q "$N"'; adb logcat -d | grep -E "AndroidRuntime|chromium.*(Error|Refused)" | head -20
adb uninstall $N >/dev/null; if [ -f signed.apk ]; then adb install signed.apk && adb shell am start -W -n $N/.Main --es api http://x | grep Status; sleep 5; adb exec-out screencap -p > "$O/signed-$S.png"; ok 'published app opens' 'adb shell pidof $N'; fi
exit $bad
