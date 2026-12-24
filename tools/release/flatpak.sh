#!/bin/bash
# Makes the Flatpak (one file, for any Linux: a Steam Deck and older systems too) from the linux-x64 package's folder.
# Runs on Linux; from Windows it runs itself again in WSL. It needs flatpak, python3 with Pillow (python3-pil), curl
# and dpkg-deb there (apt install flatpak python3-pil curl). The game's folder is put in /app, never written to: the
# player's files are in ~/.var/app/io.github.lejiww.triforge/data/Triforge (src/Triforge.Game/PlayerFolder.cs).
# The system part (WebKitGTK, GTK...) is GNOME's runtime, which the player's system takes from Flathub.
# Usage: tools/release/flatpak.sh <the Triforge folder of the package> <version> <the .flatpak to write>
set -eo pipefail
HERE=$(cd "$(dirname "$0")" && pwd)
if [[ "$(uname)" != Linux ]]; then
  for d in $(wsl -l -q | tr -d '\r\0'); do   # the first of WSL's systems that has flatpak
    MSYS2_ARG_CONV_EXCL='*' wsl -d "$d" -- sh -c 'command -v flatpak && command -v bash' > /dev/null 2>&1 && DISTRO=$d && break
  done
  [[ -n "$DISTRO" ]] || { echo "flatpak: no Linux in WSL has flatpak (docs/dev/release.md)"; exit 1; }
  w() { echo "/mnt/$(cygpath -ma "$1" | sed -E 's#^([A-Za-z]):#\L\1#')"; }
  OUTDIR=$(cd "$(dirname "$3")" && pwd)
  MSYS2_ARG_CONV_EXCL='*' wsl -d "$DISTRO" -- bash -lc "tr -d '\r' < '$(w "$HERE/flatpak.sh")' > /tmp/triforge-flatpak.sh && HERE_FILES='$(w "$HERE/flatpak")' bash /tmp/triforge-flatpak.sh '$(w "$1")' '$2' '$(w "$OUTDIR")/$(basename "$3")'"
  exit
fi
FROM=$1; V=$2; OUT=$3; FILES=${HERE_FILES:-$HERE/flatpak}
ID=io.github.lejiww.triforge
RUNTIME=org.gnome.Platform/x86_64/51
for t in flatpak python3 curl dpkg-deb; do command -v $t > /dev/null || { echo "flatpak: $t is missing (apt install flatpak python3-pil curl)"; exit 1; }; done
python3 -c "import PIL" 2> /dev/null || { echo "flatpak: Pillow is missing (apt install python3-pil)"; exit 1; }
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT
A=$W/app; mkdir -p "$A/files/lib" "$A/files/bin" "$A/files/share/applications" "$A/files/share/metainfo"

cp -r "$FROM" "$A/files/lib/triforge"
find "$A/files/lib/triforge" -type d -exec chmod 755 {} + ; find "$A/files/lib/triforge" -type f -exec chmod 644 {} +
G=$A/files/lib/triforge
chmod 755 "$G/Triforge" "$G/Triforge.Server" "$G/Launcher/TriforgeLauncher" "$G/Editor/TriforgeEditor"
ln -s ../lib/triforge/Launcher/TriforgeLauncher "$A/files/bin/triforge"
ln -s ../lib/triforge/Triforge.Server "$A/files/bin/triforge-server"

# libnotify, which the launcher's window library asks for and GNOME's runtime has no more (Debian's build of it)
DEB=libnotify4_0.8.1-1_amd64.deb; SUM=00faff691fcfc7df906fea00733493ef85197a0a478412dd355af269bc6e4b5e
curl -sSfL -o "$W/$DEB" "https://snapshot.debian.org/archive/debian/20230601T000000Z/pool/main/libn/libnotify/$DEB"
[[ "$(sha256sum "$W/$DEB" | cut -d' ' -f1)" == "$SUM" ]] || { echo "flatpak: $DEB is not the file expected"; exit 1; }
dpkg-deb -x "$W/$DEB" "$W/deb"
cp -L "$W/deb/usr/lib/x86_64-linux-gnu/libnotify.so.4" "$A/files/lib/"
mkdir -p "$A/files/share/licenses/libnotify"; cp "$W/deb/usr/share/doc/libnotify4/copyright" "$A/files/share/licenses/libnotify/"

tr -d '\r' < "$FILES/$ID.desktop" > "$A/files/share/applications/$ID.desktop"
mkdir -p "$A/files/share/mime/packages"; tr -d '\r' < "$FILES/$ID.mime.xml" > "$A/files/share/mime/packages/$ID.xml"
tr -d '\r' < "$FILES/$ID.metainfo.xml" | sed "s/@VERSION@/$V/; s/@DATE@/$(date +%F)/" > "$A/files/share/metainfo/$ID.metainfo.xml"
python3 - "$A/files" "$ID" "$G/Launcher/Icon.ico" <<'PY'
import gzip, os, re, sys
from PIL import Image
files, app, icon = sys.argv[1:]
im = Image.open(icon); im.size = max(im.info['sizes']); im = im.convert('RGBA')
cached = ''
for n in (64, 128, 256):
    d = f'{files}/share/icons/hicolor/{n}x{n}/apps'; os.makedirs(d); im.resize((n, n), Image.LANCZOS).save(f'{d}/{app}.png')
    if n < 256:
        d = f'{files}/share/app-info/icons/flatpak/{n}x{n}'; os.makedirs(d); im.resize((n, n), Image.LANCZOS).save(f'{d}/{app}.png')
        cached += f'<icon type="cached" width="{n}" height="{n}">{app}.png</icon>'
# what a software centre shows of the file before it is installed
x = open(f'{files}/share/metainfo/{app}.metainfo.xml', encoding='utf-8').read()
x = re.sub(r'<\?xml.*?\?>\s*', '', x).replace('</component>', cached + '</component>')
os.makedirs(f'{files}/share/app-info/xmls')
with gzip.open(f'{files}/share/app-info/xmls/{app}.xml.gz', 'wt', encoding='utf-8') as f:
    f.write(f'<?xml version="1.0" encoding="UTF-8"?>\n<components version="0.8" origin="flatpak">{x}</components>\n')
PY

# What it may use: the screen (X11: the launcher moves its own window), the sound, the controllers, the network (the
# catalogue, playing together); of the player's files, those they choose in the system's dialog - and the downloads and
# memory cards to read, for a desktop whose dialog does not give them (a Steam Deck in Gaming Mode).
cat > "$A/metadata" <<META
[Application]
name=$ID
runtime=$RUNTIME
sdk=org.gnome.Sdk/x86_64/51
command=triforge
META
flatpak build-finish "$A" --share=network --share=ipc --socket=x11 --socket=pulseaudio --device=all \
  --filesystem=xdg-download:ro --filesystem=/run/media:ro > "$W/log" 2>&1 || { cat "$W/log"; exit 1; }
flatpak build-export --arch=x86_64 --subject="Triforge $V" "$W/repo" "$A" stable > "$W/log" 2>&1 || { cat "$W/log"; exit 1; }
flatpak build-bundle --arch=x86_64 --runtime-repo=https://dl.flathub.org/repo/flathub.flatpakrepo "$W/repo" "$W/out.flatpak" "$ID" stable > "$W/log" 2>&1 || { cat "$W/log"; exit 1; }
cp "$W/out.flatpak" "$OUT"
echo "$(basename "$OUT"): $(($(stat -c %s "$OUT") >> 20)) MB"
