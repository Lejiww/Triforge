#!/bin/bash
# Pictures of the launcher's pages without its window (Git Bash): its HTML (src/Triforge.Launcher/ui) in a hidden
# Chrome, fed with the real state of a game copy (the launcher's --TF_STATE: profiles, mods, game files, icons inline);
# the buttons' requests go nowhere. The real window (the system's web view) is for looking at by hand: it does not draw
# on the tests' hidden desktop.
# Usage: tools/launcher-shots.sh OUT_DIR [PAGE...]   (pages: home profiles profile/<id> mods ...; default: home profiles)
#   GAME=<game folder> (default local/tf_autotest), SIZE=1280,838 (the window and its title bar)
R=$(cd "$(dirname "$0")/.." && pwd)
out=$1; shift
pages=${*:-home profiles}
G=${GAME:-$R/local/tf_autotest}
L=$R/src/Triforge.Launcher/bin/Debug/net9.0/TriforgeLauncher.exe
CH="/c/Program Files/Google/Chrome/Application/chrome.exe"
W=$R/local/launcher-ui
mkdir -p "$out"
rm -rf "$W" && mkdir -p "$W/img" "$W/fonts"
cp -r "$R"/src/Triforge.Launcher/ui/. "$W/"
"$L" "--GAME=$(cygpath -w "$G")" "--TF_STATE=$(cygpath -w "$W/mock.js")" || { echo "no state"; exit 1; }
for p in $pages; do
  n=${p//\//_}
  "$CH" --headless=new --disable-gpu --hide-scrollbars --allow-file-access-from-files --user-data-dir="$(cygpath -w "$W/chrome")" \
    --window-size=${SIZE:-1280,838} --virtual-time-budget=4000 --screenshot="$(cygpath -w "$out/launcher_$n.png")" \
    "file:///$(cygpath -m "$W/index.html")#$p" >/dev/null 2>&1
  echo "$out/launcher_$n.png"
done
