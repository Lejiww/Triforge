#!/bin/bash
# A prepared test to play by hand (Git Bash): the automated test copy of the game ($T, default local/tf_autotest)
# made as play.sh makes it (the Debug build, the Probe and the mods named, the manual test copy's save file), then started SHOWN,
# with sound, game file 1 loaded from the title screen at once (A pressed for it), in play straight away. Every
# setting of the mods' tests given here (PWARP, LW_HOUR, RANDO_TESTSEED...) goes to the game as a launch argument
# --NAME=value (tools/launch-args.ps1; the game reads no environment variable). The game keeps running
# until it is closed. Usage:
#   [VAR=... ] tools/TestProbe/live.sh MOD1 MOD2...
# EXTRA="Mod/Folder=C:/path" copies a folder into a mod's (e.g. Randomizer seeds).
R=$(cd "$(dirname "$0")/../.." && pwd)
B=$R/src/Triforge/bin/Debug/net9.0
T=${TF_AUTOTEST:-$R/local/tf_autotest}
. "$R/tools/usercopy.sh"
W=$(cygpath -w "$T")

mkdir -p "$T/saves"
[ -f "$T/sram_user.dat" ] || cp "$U/saves/sram.dat" "$T/sram_user.dat"
cp -r "$B"/*.dll "$B"/Triforge.exe "$B"/Triforge.pdb "$B"/Triforge.runtimeconfig.json "$B"/Triforge.deps.json "$B"/Content "$T"/
[ -d "$T/Assets" ] || cp -r "$B/Assets" "$T/"
[ -d "$T/runtimes" ] || cp -r "$B/runtimes" "$T/" 2>/dev/null
rm -rf "$T/Mods" "$T/saves/mods" "$T"/shot_*.png
mkdir -p "$T/Mods"
cp "$T/sram_user.dat" "$T/saves/sram.dat"
for m in Probe "$@"; do cp -r "$B/Mods/$m" "$T/Mods/"; done
[ -n "$EXTRA" ] && cp -r "${EXTRA#*=}" "$T/Mods/${EXTRA%%=*}"
# a visible window and sound; no autosave into the copy's file
rm -f "$T/zelda3.ini"
python "$R/tools/settings_edit.py" "$U/settings.json" "$T/settings.json" system.autosave=false system.skipIntro=true
for n in 1 2 3; do rm -f "$T/saves/file$n.json"; [ -f "$U/saves/file$n.json" ] && cp "$U/saves/file$n.json" "$T/saves/"; done

H=""; for f in $(seq 100 30 370); do H="$H$f-$((f+3)):256;"; done   # file 1 from the title screen
# (TF_SHOT drives the held buttons; its picture frame is never reached: the game runs until closed)
cd "$T" && PENEMIES=${PENEMIES:-1} TF_HOLD="${H}${HOLD}" TF_SHOT="-1,4000000000,$W" \
  powershell -NoProfile -Command ". '$(cygpath -w "$R/tools/launch-args.ps1")'; \$p = Start-Process -FilePath '$W\\Triforge.exe' -WorkingDirectory '$W' -ArgumentList (\$LaunchArgs + @('--profile', '$W')) -PassThru; \$p.Id"   # (the run settings as --NAME=value; the copy played as a profile)
