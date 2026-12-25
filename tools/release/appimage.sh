#!/bin/bash
# Makes the AppImage (one file to start, nothing to install: a Steam Deck, any Linux since 2022) from the linux-x64
# package's folder. The launcher's window needs WebKitGTK, GTK and libnotify, which many systems do not have: they are in
# the file, in Launcher/gtk, taken from Ubuntu 22.04 (what comes later runs them; the launcher takes them from there:
# src/Triforge.Launcher/Shell/LinuxDesktop.cs). The game and the GD Editor use nothing of them.
# Runs as root on Linux, in a clean Ubuntu 22.04 of its own (a folder, /opt/triforge-appimage, made the first time:
# 1.7 GB); from Windows it runs itself again in WSL, where nothing else is installed.
# Every download is checked: SHA-256 (the runtime, Ubuntu's base), commit (Photino), Ubuntu's own signatures (packages).
# When Photino.NET changes version: change PHOTINO and its commit, here and in win-x86-natives.sh.
# Usage: tools/release/appimage.sh <the Triforge folder of the package> <version> <the .AppImage to write>
set -eo pipefail
HERE=$(cd "$(dirname "$0")" && pwd)
if [[ "$(uname)" != Linux ]]; then
  for d in $(wsl -l -q | tr -d '\r\0'); do   # the first of WSL's systems that has curl and bash
    MSYS2_ARG_CONV_EXCL='*' wsl -d "$d" -u root -- sh -c 'command -v curl && command -v bash && command -v chroot' > /dev/null 2>&1 && DISTRO=$d && break
  done
  [[ -n "$DISTRO" ]] || { echo "appimage: no Linux in WSL (docs/dev/release.md)"; exit 1; }
  w() { echo "/mnt/$(cygpath -ma "$1" | sed -E 's#^([A-Za-z]):#\L\1#')"; }
  OUTDIR=$(cd "$(dirname "$3")" && pwd)
  MSYS2_ARG_CONV_EXCL='*' wsl -d "$DISTRO" -u root -- bash -lc "tr -d '\r' < '$(w "$HERE/appimage.sh")' > /tmp/triforge-appimage.sh && HERE_FILES='$(w "$HERE/flatpak")' bash /tmp/triforge-appimage.sh '$(w "$1")' '$2' '$(w "$OUTDIR")/$(basename "$3")'"
  exit
fi
FROM=$1; V=$2; OUT=$3; FILES=${HERE_FILES:-$HERE/flatpak}
ID=io.github.lejiww.triforge
ROOT=/opt/triforge-appimage
BASE=ubuntu-base-22.04.5-base-amd64.tar.gz; BASE_SHA=242cd8898b33ea806ef5f13b1076ed7c76f9f989d18384452f7166692438ff1a
PHOTINO=4.0.22; PHOTINO_COMMIT=3ba4b937d6337b5c58344445db08a5a9a63f07c8
RUNTIME=20251108; RUNTIME_SHA=2fca8b443c92510f1483a883f60061ad09b46b978b2631c807cd873a47ec260d
[[ $(id -u) = 0 ]] || { echo "appimage: to be run as root (it makes a system of its own in $ROOT)"; exit 1; }

# ---- the clean Ubuntu 22.04
if [[ ! -f $ROOT/root/made ]]; then
  for d in dev sys proc; do ! mountpoint -q "$ROOT/$d" || umount "$ROOT/$d"; done
  rm -rf --one-file-system $ROOT; mkdir -p $ROOT; T=$(mktemp -d)   # (one half made: from the start again)
  curl -sSfL -o "$T/$BASE" "https://cdimage.ubuntu.com/ubuntu-base/releases/22.04/release/$BASE"
  [[ "$(sha256sum "$T/$BASE" | cut -d' ' -f1)" == "$BASE_SHA" ]] || { echo "appimage: $BASE is not the file expected"; exit 1; }
  tar xpf "$T/$BASE" -C $ROOT; rm -rf "$T"
  printf '#!/bin/sh\nexit 101\n' > $ROOT/usr/sbin/policy-rc.d; chmod 755 $ROOT/usr/sbin/policy-rc.d   # (no service started there)
fi
cp /etc/resolv.conf $ROOT/etc/resolv.conf
for d in proc sys dev; do mountpoint -q $ROOT/$d || mount --bind /$d $ROOT/$d; done
W=$ROOT/root/work; rm -rf "$W"; mkdir -p "$W"
trap 'rm -rf "$W"; for d in dev sys proc; do umount $ROOT/$d 2> /dev/null || true; done' EXIT
cat > "$W/system.sh" <<EOF
set -e; export DEBIAN_FRONTEND=noninteractive
[ -f /root/made ] || { apt-get -qq update; apt-get -qqy install --no-install-recommends g++ pkg-config git ca-certificates curl binutils patchelf squashfs-tools python3 \\
  libwebkit2gtk-4.1-dev libnotify-dev librsvg2-common glib-networking gsettings-desktop-schemas; touch /root/made; }
S=/root/photino-$PHOTINO; [ -f \$S/Photino.Native.so ] && exit 0
rm -rf \$S; git -c advice.detachedHead=false clone -q --depth 1 --branch v$PHOTINO https://github.com/tryphotino/photino.Native.git \$S; cd \$S
[ "\$(git rev-parse HEAD)" = $PHOTINO_COMMIT ] || { echo "Photino v$PHOTINO: another commit than expected"; exit 1; }
g++ -o Photino.Native.so -std=c++2a -O2 -shared -fPIC Photino.Native/Photino.Linux.Dialog.cpp Photino.Native/Photino.Linux.cpp Photino.Native/Exports.cpp \$(pkg-config --cflags --libs gtk+-3.0 webkit2gtk-4.1 libnotify)
strip -s Photino.Native.so
EOF
chroot $ROOT bash /root/work/system.sh > "$W/log" 2>&1 || { tail -15 "$W/log"; exit 1; }

# ---- the application's folder
A=$W/app; G=$A/usr/lib/triforge; K=$G/Launcher/gtk
mkdir -p "$A/usr/lib" "$A/usr/share/metainfo" "$A/usr/share/icons/hicolor/256x256/apps"
cp -r "$FROM" "$G"
find "$G" -type d -exec chmod 755 {} + ; find "$G" -type f -exec chmod 644 {} +
chmod 755 "$G/Triforge" "$G/Triforge.Server" "$G/Launcher/TriforgeLauncher" "$G/Editor/TriforgeEditor"
# (the launcher is told which file it is in: it changes it for a newer one, Model/ProgramUpdate)
cat > "$A/AppRun" <<'EOF'
#!/bin/sh
exec "$(dirname "$(readlink -f "$0")")/usr/lib/triforge/Launcher/TriforgeLauncher" "--APPIMAGE=$APPIMAGE" "$@"
EOF
chmod 755 "$A/AppRun"
tr -d '\r' < "$FILES/$ID.desktop" | sed 's/^Exec=.*/Exec=TriforgeLauncher %F/' > "$A/$ID.desktop"; echo "X-AppImage-Version=$V" >> "$A/$ID.desktop"
tr -d '\r' < "$FILES/$ID.metainfo.xml" | sed "s/@VERSION@/$V/; s/@DATE@/$(date +%F)/" > "$A/usr/share/metainfo/$ID.metainfo.xml"

cat > "$W/fill.py" <<'PY'
# The libraries the launcher's window needs, in its folder gtk: those of Ubuntu 22.04 that a system may not have. What
# speaks to the graphics card, the screen, the sound and the C library stays the system's (AppImage's own list of what
# every system has: github.com/AppImage/pkg2appimage, excludelist).
import os, re, shutil, subprocess, sys
app, launcher, icon, name = sys.argv[1:]
for to in (f'{app}/{name}.png', f'{app}/.DirIcon', f'{app}/usr/share/icons/hicolor/256x256/apps/{name}.png'):
    shutil.copy(icon, to)

gtk, lib = f'{launcher}/gtk', '/usr/lib/x86_64-linux-gnu'
systems = set('''ld-linux-x86-64.so.2 libanl.so.1 libc.so.6 libdl.so.2 libm.so.6 libmvec.so.1 libpthread.so.0 libresolv.so.2 librt.so.1 libutil.so.1
 libstdc++.so.6 libgcc_s.so.1 libGL.so.1 libEGL.so.1 libGLESv2.so.2 libGLdispatch.so.0 libGLX.so.0 libOpenGL.so.0 libdrm.so.2 libglapi.so.0 libgbm.so.1
 libxcb.so.1 libX11.so.6 libX11-xcb.so.1 libxcb-dri2.so.0 libxcb-dri3.so.0 libxcb-present.so.0 libxcb-sync.so.1 libxcb-xfixes.so.0 libxshmfence.so.1
 libwayland-client.so.0 libasound.so.2 libjack.so.0 libpipewire-0.3.so.0
 libfontconfig.so.1 libfreetype.so.6 libexpat.so.1 libz.so.1 libuuid.so.1 libICE.so.6 libSM.so.6 libusb-1.0.so.0 libudev.so.1'''.split())
def needs(file):
    out = subprocess.run(['objdump', '-p', file], capture_output=True, text=True).stdout
    return re.findall(r'^\s+NEEDED\s+(\S+)', out, re.M)
where = {}
for line in subprocess.run(['ldconfig', '-p'], capture_output=True, text=True).stdout.splitlines():
    m = re.match(r'\s+(\S+) \(libc6,x86-64.*\) => (\S+)', line)
    if m: where.setdefault(m[1], m[2])
taken = {}
def take(so):
    if so in taken or so in systems: return
    taken[so] = os.path.realpath(where[so])
    for n in needs(taken[so]): take(n)
# what is not a library asked by name: WebKit's own programs, the pictures' readers, the secure connections
extra = {f'{lib}/webkit2gtk-4.1/{x}': f'webkit2gtk-4.1/{x}' for x in ('WebKitNetworkProcess', 'WebKitWebProcess', 'WebKitGPUProcess')}
bundle = 'webkit2gtk-4.1/injected-bundle/libwebkit2gtkinjectedbundle.so'
extra[f'{lib}/{bundle}'] = bundle
for x in os.listdir(f'{lib}/gdk-pixbuf-2.0/2.10.0/loaders'):
    extra[f'{lib}/gdk-pixbuf-2.0/2.10.0/loaders/{x}'] = f'gdk-pixbuf-2.0/2.10.0/loaders/{x}'
extra[f'{lib}/gio/modules/libgiognutls.so'] = 'gio/modules/libgiognutls.so'
photino = [f for f in os.listdir('/root') if f.startswith('photino-')][0]
shutil.copy(f'/root/{photino}/Photino.Native.so', f'{launcher}/Photino.Native.so')
for f in [*extra, f'{launcher}/Photino.Native.so']:
    for n in needs(f): take(n)
for n in ('libgdk-3.so.0', 'libnotify.so.4', 'libssl.so.3'): take(n)

# Ubuntu's folder written in them becomes gtk, from the launcher's folder (where the launcher goes before its window): the
# same length, filled with slashes
old, new = lib.encode(), b'./gtk'
new = b'./' + b'/' * (len(old) - len(b'./gtk')) + b'gtk'
# (these two under a name of their own: not every system has them, and one whose graphics driver uses a newer one keeps its own)
own = {'libwayland-server.so.0': 'libwayland-server-gtk.so.0', 'libwayland-egl.so.1': 'libwayland-egl-gtk.so.1'}
def put(source, name, rpath):
    target = f'{gtk}/{own.get(name, name)}'
    os.makedirs(os.path.dirname(target), exist_ok=True)
    data = re.sub(re.escape(old) + rb'(?=[/\0])', new, open(source, 'rb').read())
    if name.startswith('libcrypto'):   # the sites' certificates: where every system has them, not Ubuntu's own link to it
        data = data.replace(b'/usr/lib/ssl/cert', b'/////etc/ssl/cert')
    open(target, 'wb').write(data)
    os.chmod(target, 0o755)
    subprocess.run(['patchelf', '--force-rpath', '--set-rpath', rpath, target], check=True)
    if name in own: subprocess.run(['patchelf', '--set-soname', own[name], target], check=True)
    for n in set(needs(target)) & set(own): subprocess.run(['patchelf', '--replace-needed', n, own[n], target], check=True)
for so, file in sorted(taken.items()): put(file, so, '$ORIGIN')
for file, name in extra.items(): put(file, name, '$ORIGIN/' + '/'.join(['..'] * name.count('/')))
subprocess.run(['patchelf', '--force-rpath', '--set-rpath', '$ORIGIN/gtk', f'{launcher}/Photino.Native.so'], check=True)
# .NET, in the game's folder and in both programs': OpenSSL 3 from there (the newest systems only have OpenSSL 4, which
# .NET 9 does not know), and ICU when the system has none
for folder, up in ((f'{launcher}/..', 'Launcher/gtk'), (launcher, 'gtk'), (f'{launcher}/../Editor', '../Launcher/gtk')):
    for x in ('libSystem.Security.Cryptography.Native.OpenSsl.so', 'libSystem.Globalization.Native.so'):
        subprocess.run(['patchelf', '--force-rpath', '--set-rpath', f'$ORIGIN/{up}', f'{folder}/{x}'], check=True)
cache = subprocess.run([f'{lib}/gdk-pixbuf-2.0/gdk-pixbuf-query-loaders'], capture_output=True, text=True, check=True).stdout
open(f'{gtk}/gdk-pixbuf-2.0/2.10.0/loaders.cache', 'w').write(cache.replace(lib, new.decode()))
open(f'{gtk}/gio/modules/giomodule.cache', 'w').write('libgiognutls.so: gio-tls-backend\n')
os.makedirs(f'{gtk}/schemas')
for x in os.listdir('/usr/share/glib-2.0/schemas'):
    if x.startswith(('org.gtk.', 'org.gnome.desktop.enums', 'org.gnome.desktop.interface', 'org.gnome.desktop.a11y', 'org.gnome.system.proxy')) and x.endswith('.xml'):
        shutil.copy(f'/usr/share/glib-2.0/schemas/{x}', f'{gtk}/schemas/')
subprocess.run([f'{lib}/glib-2.0/glib-compile-schemas', f'{gtk}/schemas'], check=True)

# their licenses, and where their sources are
packages = {}
for file in [*taken.values(), *extra]:
    for path in (file, file.replace('/usr/lib/', '/lib/', 1)):
        r = subprocess.run(['dpkg', '-S', path], capture_output=True, text=True)
        if r.returncode == 0:
            p = r.stdout.split(':')[0]; packages[p] = None; break
    else: sys.exit(f'{file}: of no package')
said = ['The libraries in this folder are those of Ubuntu 22.04, unchanged but for where they look for their own files.',
        'Each one\'s license is here, in the file of its package. Their sources: https://launchpad.net/ubuntu/jammy/+source/<source>/<version>', '',
        f'{"package":34}{"version":36}source']
os.makedirs(f'{gtk}/licenses')
for p in sorted(packages):
    v, s = subprocess.run(['dpkg-query', '-W', '-f', '${Version}\t${source:Package}', p], capture_output=True, text=True, check=True).stdout.split('\n')[0].split('\t')
    said.append(f'{p:34}{v:36}{s}')
    shutil.copy(f'/usr/share/doc/{p}/copyright', f'{gtk}/licenses/{p}.txt')
for x in ('GPL-2', 'GPL-3', 'LGPL-2', 'LGPL-2.1', 'LGPL-3', 'Apache-2.0', 'MPL-1.1', 'MPL-2.0'):
    if os.path.exists(f'/usr/share/common-licenses/{x}'): shutil.copy(f'/usr/share/common-licenses/{x}', f'{gtk}/licenses/{x}.txt')
open(f'{gtk}/licenses/README.txt', 'w').write('\n'.join(said) + '\n')
print(len(taken), 'libraries of', len(packages), 'packages')
PY
r() { echo "${1#"$ROOT"}"; }
chroot $ROOT python3 /root/work/fill.py "$(r "$A")" "$(r "$G/Launcher")" "$(r "$G/Launcher/Icon.png")" $ID

# ---- one file: AppImage's own starting program, then the folder packed
curl -sSfL -o "$W/runtime" "https://github.com/AppImage/type2-runtime/releases/download/$RUNTIME/runtime-x86_64"
[[ "$(sha256sum "$W/runtime" | cut -d' ' -f1)" == "$RUNTIME_SHA" ]] || { echo "appimage: the runtime is not the file expected"; exit 1; }
chroot $ROOT mksquashfs "$(r "$A")" /root/work/app.squashfs -root-owned -noappend -no-progress -comp zstd -Xcompression-level 19 -b 256K > "$W/log" 2>&1 || { tail -5 "$W/log"; exit 1; }
cat "$W/runtime" "$W/app.squashfs" > "$W/out.AppImage"; chmod 755 "$W/out.AppImage"
cp "$W/out.AppImage" "$OUT"
echo "$(basename "$OUT"): $(($(stat -c %s "$OUT") >> 20)) MB"
