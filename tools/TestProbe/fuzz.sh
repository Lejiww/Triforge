#!/bin/bash
# Random-input ZeldaDiff runs (Git Bash): from the end of each given reference chapter, deterministic random inputs for
# each seed, WRAM + video, JOBS at a time, from a copy of ZeldaDiff in $T/fz (a running ZeldaDiff locks its dlls).
# Finds divergences in code the recorded playthroughs never reach. Every line must end "OK: WRAM identical".
# Usage: tools/TestProbe/fuzz.sh "CHAPTERS" "SEEDS" [FRAMES=60000] [JOBS=8]   e.g. fuzz.sh "$(seq 1 13)" "11 12" 60000 8
R=$(cd "$(dirname "$0")/../.." && pwd)
T=${TF_AUTOTEST:-$R/local/tf_autotest}
chapters=$1; seeds=$2; frames=${3:-60000}; jobs=${4:-8}
cd "$R"
dotnet build tools/ZeldaDiff -c Debug -v q > /dev/null 2>&1 || { echo "build failed"; exit 1; }
rm -rf "$T/fz" "$T"/fuzz_*.txt && mkdir -p "$T" && cp -r tools/ZeldaDiff/bin/Debug/net9.0 "$T/fz"
for n in $chapters; do
  for s in $seeds; do
    "$T/fz/ZeldaDiff.exe" --load $n --random $s --frames $frames --video > "$T/fuzz_c${n}_s${s}.txt" 2>&1 &
    while [ "$(jobs -r | wc -l)" -ge $jobs ]; do sleep 5; done
  done
done
wait
for f in "$T"/fuzz_*.txt; do echo "$(basename $f .txt): $(grep -E '^OK|DIVERG|Divergence|EXCEPTION' $f | tail -1)"; done
