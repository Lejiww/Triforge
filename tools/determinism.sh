#!/bin/bash
# The determinism test of games played together and replays (Git Bash). Usage:
#   [FRAMES=36000] [SEED=7] [SNAP=120] [COPIES=2] [TF_CONFIG=Release] tools/determinism.sh [MOD...]
# Makes COPIES test copies of the game (local/tf_det1, tf_det2...: the built game, the manual test copy's save, the
# mods named), runs them at once on the hidden desktop, silent, each playing game file 1 with the same seeded random
# buttons (--TF_DETERMINISM="FRAMES,SEED,SNAP": the game's hash every 60 frames in determinism.log; SNAP > 0: the
# state captured in memory, put back and the same frames played again, every 3 x SNAP frames), then compares the logs.
# COPY2SET="display.resolution=1280x720 ...": the second copy's settings changed (COPY3SET the third's...): what is
# shown must not change play (but the picture's shape does: the wide view keeps more enemies awake).
# PTIME: seconds before a copy is stopped (default 1800).
R=$(cd "$(dirname "$0")/.." && pwd)
B=$R/src/Triforge/bin/${TF_CONFIG:-Debug}/net9.0
MB=$R/src/Triforge/bin/Debug/net9.0
. "$R/tools/usercopy.sh"
FRAMES=${FRAMES:-36000}; SEED=${SEED:-7}; SNAP=${SNAP:-0}; COPIES=${COPIES:-2}

pids=()
for i in $(seq 1 "$COPIES"); do
  T=$R/local/tf_det$i
  mkdir -p "$T/saves"
  cp -r "$B"/*.dll "$B"/Triforge.exe "$B"/Triforge.pdb "$B"/Triforge.runtimeconfig.json "$B"/Triforge.deps.json "$B"/Content "$T"/
  [ -d "$T/Assets" ] || cp -r "$B/Assets" "$T/"
  [ -d "$T/runtimes" ] || cp -r "$B/runtimes" "$T/" 2>/dev/null
  rm -rf "$T/Mods" "$T/saves" "$T/determinism.log" "$T/zelda3.ini"
  mkdir -p "$T/Mods" "$T/saves"
  cp "$U/saves/sram.dat" "$T/saves/sram.dat"
  for n in 1 2 3; do [ -f "$U/saves/file$n.json" ] && cp "$U/saves/file$n.json" "$T/saves/"; done
  for m in "$@"; do cp -r "$MB/Mods/$m" "$T/Mods/"; done
  v="COPY${i}SET"; extra="${!v}"
  python "$R/tools/settings_edit.py" "$U/settings.json" "$T/settings.json" display.showFps=off audio.enabled=false \
      system.autosave=false system.skipIntro=true $extra
  (cd "$T" && TF_DETERMINISM="$FRAMES,$SEED,$SNAP" TF_DETLOG="$(cygpath -w "$T/determinism.log")" \
     powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$R/tools/run-hidden.ps1")" Triforge.exe ${PTIME:-1800} >/dev/null 2>&1) &
  pids+=($!)
done
start=$(date +%s)
for p in "${pids[@]}"; do wait "$p"; done
echo "ran in $(( $(date +%s) - start )) s"

L1=$R/local/tf_det1/determinism.log
for i in $(seq 1 "$COPIES"); do
  L=$R/local/tf_det$i/determinism.log
  [ -f "$L" ] || { echo "copy $i: no log (crashed? see local/tf_det$i/zelda_debug.log)"; continue; }
  echo "copy $i: $(grep -vc '^#' "$L") hashes; $(tail -1 "$L")"
  grep "CHECK FAILED" "$L" | head -5 | cut -c1-400
  if [ "$i" != 1 ]; then
    d=$(diff <(grep -v '^#' "$L1") <(grep -v '^#' "$L") | head -4)
    [ -z "$d" ] && echo "copy $i: same as copy 1" || { echo "copy $i: DIFFERS from copy 1:"; echo "$d"; }
  fi
done
grep -c CRASH "$R"/local/tf_det*/zelda_debug.log 2>/dev/null | sed 's/^/crashes: /'
