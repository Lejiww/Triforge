#!/bin/bash
# Automated test run of the game with mods (Git Bash). Usage:
#   [PROBE=...] [PSCRIPT=...] tools/TestProbe/play.sh TAG "TF_HOLD extra" "F1;F2..." MOD1 MOD2...
# Starts game file 1 from the title screen (A pulses on frames 100-370) with the manual test copy's save, the given mods
# (always the Probe: no enemies unless PENEMIES=1), saves pictures at game frames F1, F2... and puts them side by
# side in $T/fs_TAG.png; prints the crash count and the Probe's / errors' lines of Mods/mods.log.
# PKEEPSAVE=1 goes on from the last run (saves, mods' file data, Randomizer seeds kept).
# SET="path=value ..." changes the test copy's settings.json further (tools/settings_edit.py; e.g. the old renderer:
# see zelda-autotest).
# PARGS="--assets C:/path/zelda3_assets.dat": more arguments for the game (another version's data, its tables beside it).
# The test copy of the game is $T (default local/tf_autotest), made on the first run from the Debug build; the manual
# test copy is $U (found by tools/usercopy.sh). The game runs hidden and silent (tools/run-hidden.ps1).
R=$(cd "$(dirname "$0")/../.." && pwd)
B=$R/src/Triforge/bin/${TF_CONFIG:-Debug}/net9.0   # TF_CONFIG=Release: the optimized game (mods from the Debug build)
MB=$R/src/Triforge/bin/Debug/net9.0
T=${TF_AUTOTEST:-$R/local/tf_autotest}
. "$R/tools/usercopy.sh"
W=$(cygpath -w "$T")
tag=$1; hold=$2; fr=$3; shift 3

mkdir -p "$T/saves"
# The save file (file 1 starts in Link's house); taken once from the manual test copy.
[ -f "$T/sram_user.dat" ] || cp "$U/saves/sram.dat" "$T/sram_user.dat"
cp -r "$B"/*.dll "$B"/Triforge.exe "$B"/Triforge.pdb "$B"/Triforge.runtimeconfig.json "$B"/Triforge.deps.json "$B"/Content "$T"/
[ -d "$T/Assets" ] || cp -r "$B/Assets" "$T/"
[ -d "$T/runtimes" ] || cp -r "$B/runtimes" "$T/" 2>/dev/null
[ -d "$B/Branding" ] && cp -r "$B/Branding" "$T/"   # the HD screens' logo
# PKEEPSAVE=1: the run goes on from the last one (its saves, the mods' file data, the Randomizer's seeds kept).
if [ -n "$PKEEPSAVE" ]; then
  rm -rf "$T/seeds_kept"; [ -d "$T/Mods/Randomizer/Seeds" ] && mv "$T/Mods/Randomizer/Seeds" "$T/seeds_kept"
  rm -rf "$T/Mods" "$T"/shot_*.png
else
  rm -rf "$T/Mods" "$T/saves/mods" "$T"/shot_*.png
fi
mkdir -p "$T/Mods"
[ -z "$PKEEPSAVE" ] && cp "$T/sram_user.dat" "$T/saves/sram.dat"
for m in Probe "$@"; do rm -rf "$T/Mods/$m"; cp -r "$MB/Mods/$m" "$T/Mods/"; done   # fresh: no file a run left (a Data folder...)
[ -n "$PKEEPSAVE" ] && [ -d "$T/seeds_kept" ] && mv "$T/seeds_kept" "$T/Mods/Randomizer/Seeds"
# Extra files for a mod (EXTRA="LinkSpriteSwap/Sprites=C:/path/to/sprites"): copied into its folder.
[ -n "$EXTRA" ] && cp -r "${EXTRA#*=}" "$T/Mods/${EXTRA%%=*}"
[ -n "$EXTRA2" ] && cp -r "${EXTRA2#*=}" "$T/Mods/${EXTRA2%%=*}"   # a second one, the same way

rm -f "$T/zelda3.ini"
python "$R/tools/settings_edit.py" "$U/settings.json" "$T/settings.json" display.resolution=1720x720 display.showFps=off \
    audio.enabled=false system.autosave=false system.skipIntro=true $SET
# the game files' options as the player's (saves/fileN.json), unless going on from the last run
[ -z "$PKEEPSAVE" ] && for n in 1 2 3; do rm -f "$T/saves/file$n.json"; [ -f "$U/saves/file$n.json" ] && cp "$U/saves/file$n.json" "$T/saves/"; done
# FILESET="openWorld=true mapFog=false": those options of the 3 game files (saves/fileN.json) set for the run
[ -n "$FILESET" ] && for n in 1 2 3; do python - "$T/saves/file$n.json" $FILESET <<'PYEOF'
import json, os, sys
p = sys.argv[1]
d = json.load(open(p, encoding='utf-8')) if os.path.exists(p) else {}
for kv in sys.argv[2:]:
    k, v = kv.split('=', 1)
    d[k] = {'true': True, 'false': False}.get(v, v)
json.dump(d, open(p, 'w', encoding='utf-8'), indent=2)
PYEOF
done

H=""; [ -z "$PNOSTART" ] && for f in $(seq 100 30 370); do H="$H$f-$((f+3)):256;"; done   # PNOSTART=1: no A presses (stay on the file select with "100-103:256")
cd "$T" && TF_HOLD="${H}${hold}" TF_SHOT="-1,$fr,$W" powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$R/tools/run-hidden.ps1")" Triforge.exe ${PTIME:-120} $PARGS >/dev/null 2>&1   # hidden desktop: nothing on the screen (PTIME: seconds before it is stopped)

python -c "
from PIL import Image
fs=[int(x) for x in '$fr'.split(';')]
ims=[Image.open(r'$W\shot_%d.png'%f).convert('RGB').crop((300,0,1420,720)).resize((448,288)) for f in fs]
o=Image.new('RGB',(896,288*((len(fs)+1)//2))); [o.paste(im,((i%2)*448,(i//2)*288)) for i,im in enumerate(ims)]; o.save(r'$W\fs_$tag.png')"
grep -c CRASH "$T/zelda_debug.log" | sed 's/^/crashes: /'
grep -E "ERROR|\[Probe\]" "$T/Mods/mods.log" | cut -c1-200 | tail -${LOGN:-25}
