#!/bin/bash
# The ZeldaDiff regression (Git Bash): the 13 reference chapters replayed 600000 frames and 3 random plays, WRAM +
# video, 4 at a time (JOBS=9 on 16 cores), from a copy of ZeldaDiff in $T/zd (a running ZeldaDiff locks its dlls). About 30 minutes.
# Every line must end "OK: WRAM identical".
R=$(cd "$(dirname "$0")/../.." && pwd)
T=${TF_AUTOTEST:-$R/local/tf_autotest}
cd "$R"
dotnet build tools/ZeldaDiff -c Debug 2>&1 | grep -E " error |rror\(s\)" && exit 1
rm -rf "$T/zd" "$T"/reg_*.txt && mkdir -p "$T" && cp -r tools/ZeldaDiff/bin/Debug/net9.0 "$T/zd"
run() { "$T/zd/ZeldaDiff.exe" "$@" > "$T/reg_$(echo "$@" | tr -d ' -').txt" 2>&1; }
for n in 1 2 3 4 5 6 7 8 9 10 11 12 13; do
  run --replay $n --frames 600000 --video &
  while [ "$(jobs -r | wc -l)" -ge ${JOBS:-4} ]; do sleep 5; done
done
for seed in 1 2 3; do
  run --load 2 --random $seed --frames 60000 --video &
  while [ "$(jobs -r | wc -l)" -ge ${JOBS:-4} ]; do sleep 5; done
done
wait
for f in "$T"/reg_*.txt; do echo "$(basename $f): $(grep -E '^OK|Divergence|DIVERG|Exception' $f | tail -2 | tr '\n' ' ')"; done
