#!/usr/bin/env bash
# Plays each screen of the GD Editor's --layers test (layers_cases.txt in its folder) in the game, hidden and silent,
# several at once, and compares what the game draws with what the editor drew (layers_check.py).
# Usage: bash tools/editor-play/layers-play.sh TESTFOLDER [JOBS] [FRAME] [CASESFILE] [keep: the game copies kept]
#   each case: MAPID|MAPNAME|TESTHERE|HELD BUTTONS (TF_HOLD)|CHECKS (layers_check.py)[|FRAME]
#   TESTFOLDER: the editor's --selftest folder (layers_cases.txt, layers_*_lower.png / _upper.png)
#   JOBS: games at once (default 4); FRAME: the frame pictured (default 1050; Link is there near 900)
# (four more pictures after the frame: animated tiles - water, flowers, conveyors - matched at any of their steps)
# Results: TESTFOLDER/play/<n>/ (shot, testhere.log) and TESTFOLDER/play/report.txt
set -u
here="$(cd "$(dirname "$0")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
test="$1"; jobs="${2:-4}"; frame="${3:-1050}"; cases="${4:-$test/layers_cases.txt}"
game="$repo/src/Triforge/bin/Debug/net9.0"
[ -f "$game/Triforge.exe" ] || { echo "no game build in $game"; exit 1; }
data="$(grep '^data=' "$cases" | head -1 | cut -d= -f2-)"
play="$test/play"; mkdir -p "$play"
# a copy of the game for each job (a running game keeps its log file open)
for j in $(seq 1 "$jobs"); do
  [ -f "$play/game$j/Triforge.exe" ] || cp -r "$game" "$play/game$j"
done
run_one() {
  local n="$1" line="$2" j="$3"
  local at hold; at="$(echo "$line" | cut -d'|' -f3)"; hold="$(echo "$line" | cut -d'|' -f4)"
  local fr; fr="$(echo "$line" | cut -d'|' -f6)"; fr="${fr:-$frame}"   # (a case's own frame: a walk's end)
  local out="$play/$n"; rm -rf "$out"; mkdir -p "$out/profile" "$out/shots"
  echo "$line" > "$out/case.txt"
  local w; w="$(cygpath -w "$out")"
  (cd "$play/game$j" && TF_SHOT="-1,$fr;$((fr+8));$((fr+16));$((fr+24));$((fr+40)),$w\\shots" TF_HOLD="$hold" powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$repo/tools/run-hidden.ps1")" \
     Triforge.exe 90 --profile "$w\\profile" --assets "$(cygpath -w "$data")\\zelda3_assets.dat" --TF_TESTHERE="$at" --TF_NOTOASTS=1 --TF_TESTSPRITES=1 >/dev/null 2>&1)
  cp "$out/profile/testhere.log" "$out/" 2>/dev/null
  grep -iE "CRASH|Exception|taken away" "$play/game$j/zelda_debug.log" | head -8 > "$out/errors.txt" 2>/dev/null
}
mapfile -t lines < <(grep -v '^data=' "$cases" | grep -v '^$')
# each job its own game copy, the cases j, j + JOBS, ... one after another
for j in $(seq 1 "$jobs"); do
  (
    for ((i = j - 1; i < ${#lines[@]}; i += jobs)); do run_one "$((i + 1))" "${lines[$i]}" "$j"; done
  ) &
done
wait
[ "${5:-}" = keep ] || rm -rf "$play"/game*   # (the game's copies: ~760 MB each)
python "$here/layers_check.py" "$test" "$frame" > "$play/report.txt"
tail -3 "$play/report.txt"
