#!/bin/bash
# Opens the Mac app against the pretend YouTube and clock, and checks what OBS would read. Screenshots go to the folder given
set -uo pipefail
cd "$(dirname "$0")/.."; O=${1:-build}; mkdir -p "$O"; F=$(mktemp -d); bad=0; ok() { if eval "$2"; then echo "ok    $1"; else echo "FAIL  $1"; bad=1; fi; }
cat > "$F/settings.json" <<'J'
{"accepted":true,"pt":false,"channel":"@mychannel","clock":"127.0.0.1:8141","only":false,"size":"l","corner":"br"}
J
(cd tests && rm -f clock.log && node fake.js 90000) & sleep 1
A=build/mac/ViewerTick.app/Contents/MacOS/ViewerTick
"$A" --folder "$F" --api http://127.0.0.1:8141/yt --test-key boa --autostart & P=$!
for i in $(seq 20); do sleep 1; D=$(curl -s http://127.0.0.1:48765/data.json); [[ $D == *'"live"'* ]] && break; done; echo "$D"
ok 'number reaches OBS' '[[ $D == *"\"state\":\"live\""* && $D == *"\"corner\":\"br\""* ]]'
ok 'overlay page' 'curl -s http://127.0.0.1:48765/overlay | grep -q "class=\"overlay\""'; ok 'panel page' 'curl -s http://127.0.0.1:48765/panel | grep -q "class=\"panel\""'
ok 'other pages refused' '[ "$(curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:48765/x)" = 404 ]'
IP=$(ipconfig getifaddr en0 || true); ok 'closed to the network' '[ -z "$IP" ] || ! curl -s -m 3 "http://$IP:48765/data.json"'
ok 'number on the clock' 'grep -q "\"dt\"" tests/clock.log'
screencapture -x "$O/mac.png" || true
sleep 32; E=$(curl -s http://127.0.0.1:48765/data.json); echo "$E"; ok 'number moves on' '[ "$E" != "$D" ]'
osascript -e 'tell application id "io.github.jferreira482.viewertick" to quit' >/dev/null 2>&1 || kill $P; for i in 1 2 3 4 5 6 7 8; do kill -0 $P 2>/dev/null || break; sleep 1; done
ok 'closes' '! kill -0 $P 2>/dev/null'; ok 'number leaves the clock' '[[ "$(tail -1 tests/clock.log)" == *"custom?name=viewertick " ]]'; tail -2 tests/clock.log
ok 'key not in the settings file' '! grep -q boa "$F/settings.json"'
security delete-generic-password -s "ViewerTick test" >/dev/null 2>&1; kill $P 2>/dev/null; exit $bad
