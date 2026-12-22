#!/bin/bash
# The native libraries of the Windows x86 package (Git Bash): MonoGame and Photino ship none for that system, so they
# come from where theirs come from, at the same versions.
#   SDL2.dll            SDL's own release (win32-x86)
#   openal.dll          OpenAL Soft's own release (Win32)
#   Photino.Native.dll  built here from Photino's source (its project has a Win32 target; needs Visual Studio's C++ tools)
#   WebView2Loader.dll  Microsoft's WebView2 package (x86)
# Every download is checked against the SHA-256 written here. Made once, kept in <cache>/<versions>.
# When MonoGame.Framework.DesktopGL or Photino.NET changes version: change the versions and the SHA-256 below.
# Usage: tools/release/win-x86-natives.sh CACHE_DIR   (the last line printed: the folder holding the four libraries)
set -o pipefail
CACHE=$1
[ -n "$CACHE" ] || { echo "Usage: tools/release/win-x86-natives.sh CACHE_DIR"; exit 1; }
SDL=2.32.10;     SDL_SHA=d72b0728a315ab25ad43123b89baa2ab6fd7c335a43f737213685d29fd2aa4fe
OAL=1.24.3;      OAL_SHA=03c8c0c0bcdba9d3fb54b0d3c2f9a565f81b3e2a19a538dd394f9b8cb6caaa22
PHOTINO=4.0.22;  PHOTINO_COMMIT=3ba4b937d6337b5c58344445db08a5a9a63f07c8
WV2=1.0.2903.40; WV2_SHA=ef128016dd1e51c59178c827ed5b8aa3322c57afa8675d930f8109505542ad74
WIL=1.0.240803.1; WIL_SHA=fbc8f63269c99bc551e41e48d258b9f011bbf4a5c3fa3f706307d5ebcf70b087
mkdir -p "$CACHE" && CACHE=$(cd "$CACHE" && pwd)
OUT=$CACHE/sdl$SDL-openal$OAL-photino$PHOTINO
have() { for f in SDL2.dll openal.dll Photino.Native.dll WebView2Loader.dll; do [ -f "$OUT/$f" ] || return 1; done; }
have && { echo "$OUT"; exit 0; }

W=$CACHE/work
rm -rf "${W:?}"; mkdir -p "$W" "$OUT"
get() {   # address, file, SHA-256
  curl -fsSL --retry 3 -o "$W/$2" "$1" || { echo "$2: not downloaded ($1)"; exit 1; }
  [ "$(sha256sum "$W/$2" | cut -d' ' -f1)" = "$3" ] || { echo "$2: another SHA-256 than expected: $(sha256sum "$W/$2" | cut -d' ' -f1)"; exit 1; }
}
get "https://github.com/libsdl-org/SDL/releases/download/release-$SDL/SDL2-$SDL-win32-x86.zip" sdl.zip $SDL_SHA
get "https://github.com/kcat/openal-soft/releases/download/$OAL/openal-soft-$OAL-bin.zip" openal.zip $OAL_SHA
get "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$WV2/microsoft.web.webview2.$WV2.nupkg" webview2.zip $WV2_SHA
get "https://api.nuget.org/v3-flatcontainer/microsoft.windows.implementationlibrary/$WIL/microsoft.windows.implementationlibrary.$WIL.nupkg" wil.zip $WIL_SHA
unzip -qoj "$W/sdl.zip" SDL2.dll -d "$OUT" || exit 1
unzip -qojp "$W/openal.zip" "openal-soft-$OAL-bin/bin/Win32/soft_oal.dll" > "$OUT/openal.dll" || exit 1

git -c advice.detachedHead=false clone -q --depth 1 --branch "v$PHOTINO" https://github.com/tryphotino/photino.Native.git "$W/photino" || exit 1
[ "$(git -C "$W/photino" rev-parse HEAD)" = "$PHOTINO_COMMIT" ] || { echo "Photino v$PHOTINO: another commit than expected"; exit 1; }
mkdir -p "$W/photino/packages"
unzip -qo "$W/webview2.zip" -d "$W/photino/packages/Microsoft.Web.WebView2.$WV2" || exit 1
unzip -qo "$W/wil.zip" -d "$W/photino/packages/Microsoft.Windows.ImplementationLibrary.$WIL" || exit 1
# (Photino's own Release|Win32 settings are an old leftover, a program: its x64 ones are used, a library)
sed -i "s/=='Release|Win32'/=='Old|Win32'/; s/=='Release|x64'/=='Release|Win32'/" "$W/photino/Photino.Native/Photino.Native.vcxproj"
# (the source files' names it keeps for its error messages: from the project's folder, not this PC's)
sed -i 's#</ClCompile>#<AdditionalOptions>/d1trimfile:$(SolutionDir) %(AdditionalOptions)</AdditionalOptions></ClCompile>#' "$W/photino/Photino.Native/Photino.Native.vcxproj"
VSWHERE="/c/Program Files (x86)/Microsoft Visual Studio/Installer/vswhere.exe"
VS=$("$VSWHERE" -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath | tr -d '\r')
[ -n "$VS" ] || { echo "Visual Studio's C++ tools were not found: Photino.Native x86 cannot be built"; exit 1; }
# (the toolset of the Visual Studio found, not the one Photino's project names)
SET=v$(ls "$(cygpath -u "$VS")/VC/Auxiliary/Build" | sed -nE 's/^Microsoft\.VCToolsVersion\.v([0-9]+)\.default\.txt$/\1/p' | sort -n | tail -1)
MSYS2_ARG_CONV_EXCL='*' "$(cygpath -u "$VS")/MSBuild/Current/Bin/MSBuild.exe" "$(cygpath -w "$W/photino/Photino.Native/Photino.Native.vcxproj")" \
  -nologo -v:q -p:Configuration=Release -p:Platform=Win32 -p:PlatformToolset="$SET" "-p:SolutionDir=$(cygpath -w "$W/photino")\\" > "$W/photino.log" 2>&1 \
  || { grep -E "error" "$W/photino.log" | sort -u | head; echo "Photino.Native x86: build failed ($W/photino.log)"; exit 1; }
cp "$(find "$W/photino/Photino.Native/Win32" -name Photino.Native.dll | head -1)" "$OUT/" || exit 1
cp "$W/photino/packages/Microsoft.Web.WebView2.$WV2/build/native/x86/WebView2Loader.dll" "$OUT/" || exit 1

# x86 all of them (the PE header's machine: 0x14c), and none names a folder of this PC
python -I - "$(cygpath -w "$OUT")" "$(cygpath -w "$W")" <<'PY' || exit 1
import glob, os, struct, sys
for f in glob.glob(os.path.join(sys.argv[1], '*.dll')):
    b = open(f, 'rb').read(4096)
    pe = struct.unpack_from('<I', b, 0x3c)[0]
    if struct.unpack_from('<H', b, pe + 4)[0] != 0x14c:
        sys.exit(f + ': not an x86 library')
    if sys.argv[2].lower().encode() in open(f, 'rb').read().lower():
        sys.exit(f + ': names the folder it was built in')
PY
have || { echo "a library is missing in $OUT"; exit 1; }
rm -rf "${W:?}"
echo "$OUT"
