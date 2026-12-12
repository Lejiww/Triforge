#!/bin/bash
# Refreshes the manual test copy of the game (Git Bash): builds the solution and copies the game into $U
# (tools/usercopy.sh: local/Triforge_test). Its Mods/ folder is
# never touched unless mods are named: tools/deploy-test.sh MOD... copies only those. The copy's saves and settings.json
# are kept (a first run starts with the game's default settings); the save file comes from the Debug build.
R=$(cd "$(dirname "$0")/.." && pwd)
C=${TF_CONFIG:-Release}   # the optimized game for playing (TF_CONFIG=Debug: the debug build)
B=$R/src/Triforge/bin/$C/net9.0
. "$R/tools/usercopy.sh"
cd "$R"
dotnet build Triforge.sln -c $C -v q || exit 1

mkdir -p "$U/saves" "$U/Mods"
cp -r "$B"/*.dll "$B"/Triforge.exe "$B"/Triforge.pdb "$B"/Triforge.runtimeconfig.json "$B"/Triforge.deps.json \
      "$B"/Content "$B"/Assets "$U"/
[ -d "$B/Branding" ] && cp -r "$B/Branding" "$U/"
# the dedicated server (Triforge.Server.exe [folder], docs/SERVEUR.md), beside the game
[ -f "$B/Triforge.Server.exe" ] && cp "$B"/Triforge.Server.exe "$B"/Triforge.Server.runtimeconfig.json "$B"/Triforge.Server.deps.json "$U"/
rm -f "$U"/Triforge.Modding.*   # (merged into Triforge.Api: ModApi 5.0)
[ -d "$B/DevPanel" ] && cp -r "$B/DevPanel" "$U/"   # the dev panel (--panel: the mod template's Play)
[ -d "$B/Launcher" ] && cp -r "$B/Launcher" "$U/"   # the launcher (Launcher/TriforgeLauncher: profiles and mods)
[ -d "$B/Editor" ] && cp -r "$B/Editor" "$U/"   # the map editor (Editor/TriforgeEditor: every map of the game)
cp "$B"/Triforge.*.xml "$U"/ 2>/dev/null   # the API's comments: Visual Studio's help for a mod made from this copy
[ -d "$B/runtimes" ] && cp -r "$B/runtimes" "$U/"
[ -f "$U/saves/sram.dat" ] || { [ -f "$B/saves/sram.dat" ] && cp "$B/saves/sram.dat" "$U/saves/sram.dat"; }

mods=("$@")
for m in "${mods[@]}"; do   # each mod named built in the same configuration as the game
  for d in mods/$m tools/$m; do [ -f "$d/$m.csproj" ] || [ -n "$(ls $d/*.csproj 2>/dev/null)" ] && { dotnet build "$d" -c $C -v q | grep -E " error |Erreur\(s\)"; break; }; done
done
# the mod's files
# (into the copy's Mods, what the launcher's first profile is made from, and into each profile having it, on or off)
for m in "${mods[@]}"; do
  mkdir -p "$U/Mods/$m"
  cp -r "$B/Mods/$m"/. "$U/Mods/$m/"
  for d in "$U"/Profiles/*/Mods/$m "$U"/Profiles/*/Mods.off/$m; do [ -d "$d" ] && cp -r "$B/Mods/$m"/. "$d/"; done
done
echo "Deployed to $U: ${mods[*]}"
