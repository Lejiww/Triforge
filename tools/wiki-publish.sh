#!/bin/bash
# Puts the mod authors' wiki (docs/wiki) into a clone of the repository's wiki (GitHub: <repository>.wiki.git) and
# commits it there. Nothing is sent: look at it, then push from that folder.
# The reference pages are made again from the game's libraries first (build the game before), then every link and
# every example of the wiki is checked; nothing is copied if the check finds a problem.
# Usage: tools/wiki-publish.sh FOLDER      (the wiki's clone)
set -o pipefail
R=$(cd "$(dirname "$0")/.." && pwd)
cd "$R"
D=$1
[[ -d "$D/.git" ]] || { echo "Usage: tools/wiki-publish.sh FOLDER (a clone of the repository's wiki)"; exit 1; }

dotnet run --project tools/ApiReference || exit 1
dotnet run --project tools/ApiReference --no-build -- --check-wiki || { echo "The wiki has problems: nothing copied."; exit 1; }

find "$D" -mindepth 1 -maxdepth 1 -name '*.md' -exec rm -f {} +
cp docs/wiki/*.md "$D/"
cd "$D" && git add -A && { git diff --cached --quiet && echo "The wiki has not changed." || git commit -q -m "Wiki: $(ls *.md | wc -l) pages"; }
echo "Wiki ready (nothing sent): $D"
