#!/bin/bash
# Writes tools/launch-names.txt: every run setting the code reads (LaunchArgs.Get / Game.Launch.Get / the panel's
# Setting, "NAME" in capitals). The test scripts pass those of them they are given as --NAME=value to the game
# (tools/launch-args.ps1): the game reads no environment variable. Run it after adding a setting.
cd "$(dirname "$0")/.."
grep -rhoE '(LaunchArgs\.(Get|Has)|Launch\.(Get|Has|TryGet)(<[A-Za-z]+>)?|Setting|Split)\("[A-Z][A-Z0-9_]*"' --include=*.cs src mods tools \
  | sed -E 's/.*\("//; s/"$//' | sort -u > tools/launch-names.txt
echo "$(wc -l < tools/launch-names.txt) settings in tools/launch-names.txt"
