#!/bin/bash
# Makes Triforge's release packages (Git Bash): for each system, the game with its launcher, map editor and dedicated
# server, self-contained (no .NET to install). No mod comes with it: the mods are published apart. The mod makers'
# template (the NuGet package Triforge.Templates) is made too: in Windows' package (ModKit\, with the dev panel) and
# beside the archives. Nothing is
# published: the archives and their SHA256SUMS.txt are left in local/release/<version>/.
# Never in a package: the ROM nor anything made from it (the game's data is made by the launcher from the player's
# own ROM); the script stops if such a file is found.
# Usage: tools/package-release.sh <version> [rid...]   (default rids: win-x64 linux-x64 osx-x64 osx-arm64)
set -o pipefail
R=$(cd "$(dirname "$0")/.." && pwd)
cd "$R"
V=$1
[[ "$V" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.]+)?$ ]] || { echo "Usage: tools/package-release.sh <version, e.g. 1.0.0> [rid...]"; exit 1; }
shift
RIDS=${*:-win-x64 linux-x64 osx-x64 osx-arm64}
OUT=$R/local/release/$V
rm -rf "${OUT:?}"
mkdir -p "$OUT"
NUM=${V%%-*}

# the mod template, at this version
dotnet pack tools/TemplatePack -c Release -o "$OUT" -v q -nologo -p:Version="$V" > "$OUT/pack.log" 2>&1 || { grep -E "error" "$OUT/pack.log" | sort -u | head; echo "mod template: pack failed"; exit 1; }
rm -f "$OUT/pack.log"
KIT=$OUT/Triforge.Templates.$V.nupkg
[ -f "$KIT" ] || { echo "mod template: $KIT was not made"; exit 1; }

for rid in $RIDS; do
  S=$OUT/stage/$rid/Triforge
  pub() { dotnet publish "src/$1" -c Release -r "$rid" --self-contained true -o "$2" -v q -p:Version="$NUM" \
            -p:InformationalVersion="$V" > "$OUT/publish.log" 2>&1 || { cat "$OUT/publish.log" | grep -E "error" | sort -u | head; echo "$1 ($rid): publish failed"; exit 1; }; }
  pub Triforge "$S"
  pub Triforge.Server "$S"
  pub Triforge.Launcher "$S/Launcher"
  pub Triforge.Editor "$S/Editor"
  [[ $rid == win-* ]] && { dotnet publish src/Triforge.DevPanel -c Release -o "$S/DevPanel" -v q -p:Version="$NUM" > "$OUT/publish.log" 2>&1 || { echo "dev panel: publish failed"; exit 1; }; }
  [[ $rid == win-* ]] && { mkdir -p "$S/ModKit"; cp "$KIT" "$S/ModKit/Triforge.Templates.nupkg"; cp "$R/docs/release/MODKIT.txt" "$S/ModKit/README.txt"; }
  rm -f "$OUT/publish.log"
  # what a build leaves that a player's copy must not have: the game's data, saves, profiles, debugging files
  rm -rf "${S:?}/Assets" "${S:?}/Profiles" "${S:?}/saves" "${S:?}/Mods" "${S:?}/IncludedMods" "${S:?}/LauncherData" "${S:?}/Editor/Assets"
  find "$S" -name "*.pdb" -delete
  cp "$R/docs/release/README.txt" "$S/README.txt"
  cp "$R/LICENSE" "$S/LICENSE.txt"
  cp "$R/THIRD-PARTY-NOTICES.txt" "$S/THIRD-PARTY-NOTICES.txt"
done

# the check: nothing from the game's ROM (by name, by what a file holds, inside a .tfmod too)
python - "$OUT" <<'PY' || exit 1
import os, sys, zipfile
bad_ext = ('.sfc', '.smc', '.dat', '.tables', '.srm', '.bps', '.ips', '.spc', '.brr')
bad_name = ('zelda3', 'sram', 'alttp')
found = []
def check(name, data=None):
    low = name.lower().replace('\\', '/')
    base = low.rsplit('/', 1)[-1]
    if base.endswith(bad_ext) or any(b in base for b in bad_name):
        found.append(name)
    elif data is not None and len(data) >= 0x8000 and any(data[o:o + 21].startswith(t) for o in (0x7fc0, 0x81c0) for t in (b'THE LEGEND OF ZELDA', b'ZELDANODENSETSU')):
        found.append(name + ' (a ROM)')
for root, _, files in os.walk(sys.argv[1]):
    for f in files:
        p = os.path.join(root, f)
        with open(p, 'rb') as fh:
            data = fh.read()
        check(p, data)
        if f.endswith('.tfmod'):
            with zipfile.ZipFile(p) as z:
                for n in z.namelist():
                    check(p + '!' + n, z.read(n))
if found:
    print('Refused: files from the game in the packages:')
    print('\n'.join('  ' + x for x in found[:30]))
    sys.exit(1)
PY

# the archives: a zip for Windows, a tar.gz for Linux and macOS (the programs marked executable)
python - "$OUT" "$V" $RIDS <<'PY' || exit 1
import os, sys, tarfile, zipfile, hashlib
out, v, rids = sys.argv[1], sys.argv[2], sys.argv[3:]
exe = {'Triforge', 'Triforge.Server', 'TriforgeLauncher', 'TriforgeEditor', 'createdump'}
sums = []
for rid in rids:
    top = os.path.join(out, 'stage', rid)
    name = f'Triforge-{v}-{rid}'
    if rid.startswith('win'):
        arc = os.path.join(out, name + '.zip')
        with zipfile.ZipFile(arc, 'w', zipfile.ZIP_DEFLATED) as z:
            for root, _, files in os.walk(top):
                for f in sorted(files):
                    p = os.path.join(root, f)
                    z.write(p, os.path.relpath(p, top))
    else:
        arc = os.path.join(out, name + '.tar.gz')
        def mode(ti):
            ti.uid = ti.gid = 0; ti.uname = ti.gname = ''
            if ti.isdir() or os.path.basename(ti.name) in exe:
                ti.mode = 0o755
            else:
                ti.mode = 0o644
            return ti
        with tarfile.open(arc, 'w:gz') as t:
            t.add(os.path.join(top, 'Triforge'), 'Triforge', filter=mode)
    h = hashlib.sha256(open(arc, 'rb').read()).hexdigest()
    sums.append(f'{h}  {os.path.basename(arc)}')
    print(f'{os.path.basename(arc)}: {os.path.getsize(arc) // (1 << 20)} MB')
for f in sorted(os.listdir(out)):
    if f.endswith('.nupkg'):
        sums.append(f"{hashlib.sha256(open(os.path.join(out, f), 'rb').read()).hexdigest()}  {f}")
        print(f'{f}: {os.path.getsize(os.path.join(out, f)) // 1024} KB')
open(os.path.join(out, 'SHA256SUMS.txt'), 'w', newline='\n').write('\n'.join(sums) + '\n')
PY
rm -rf "${OUT:?}/stage"
echo "Release $V ready (not published): $OUT"
