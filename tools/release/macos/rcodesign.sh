#!/bin/bash
# The signing tool of the macOS packages (Git Bash): rcodesign, from the apple-codesign project's own release, checked
# against the SHA-256 written here. It signs an application on any system; without an Apple certificate the signature
# is an "ad hoc" one: it says the application is whole (an Apple silicon Mac refuses one without it), not who made it.
# Usage: tools/release/macos/rcodesign.sh CACHE_DIR   (the last line printed: the program)
set -o pipefail
CACHE=$1
[ -n "$CACHE" ] || { echo "Usage: tools/release/macos/rcodesign.sh CACHE_DIR"; exit 1; }
V=0.29.0; SHA=54bb500e2da7a8de02fcae0f331d1cac6e6d7173b4281042ff9c528ba3159aaa
NAME=apple-codesign-$V-x86_64-pc-windows-msvc
mkdir -p "$CACHE/rcodesign" && D=$(cd "$CACHE/rcodesign" && pwd)
if [ ! -f "$D/$NAME/rcodesign.exe" ]; then
  curl -fsSL --retry 3 -o "$D/$NAME.zip" "https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign%2F$V/$NAME.zip" || { echo "rcodesign: not downloaded"; exit 1; }
  [ "$(sha256sum "$D/$NAME.zip" | cut -d' ' -f1)" = "$SHA" ] || { echo "rcodesign: another SHA-256 than expected"; exit 1; }
  unzip -qo "$D/$NAME.zip" -d "$D" || exit 1
fi
[ -f "$D/$NAME/rcodesign.exe" ] || { echo "rcodesign: not in its archive"; exit 1; }
echo "$D/$NAME/rcodesign.exe"
