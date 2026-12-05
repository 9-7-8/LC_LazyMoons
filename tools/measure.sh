#!/bin/sh
# One measured launch of the MoonMem-Test profile: sh measure.sh <label> [first|known] [land]
#   land = also host a LAN game on a throwaway save and visit moons (about 6 minutes)
#   first = forget LLL's list of known moons first, so this counts as the first launch after adding them.
# Results go to results/<label>.txt and .csv. Won't start while the game is open. The probe closes the game by itself.
HERE="$(cd "$(dirname "$0")" && pwd)"
P="$APPDATA/Thunderstore Mod Manager/DataFolder/LethalCompany/profiles/MoonMem-Test"
running() { tasklist //FI "IMAGENAME eq Lethal Company.exe" //NH | grep -qi "lethal company"; }
[ -n "$1" ] || { echo "usage: sh measure.sh <label> [first]"; exit 2; }
running && { echo "Lethal Company is open: not measuring."; exit 2; }
[ -d "$P" ] || { echo "No MoonMem-Test profile"; exit 2; }
mkdir -p "$HERE/results" "$P/BepInEx/plugins/MoonMemProbe"
cp "$HERE/probe/bin/Release/netstandard2.1/MoonMemProbe.dll" "$P/BepInEx/plugins/MoonMemProbe/" || exit 2
rm -f "$P/BepInEx/moonmem.txt" "$P/BepInEx/moonmem.csv" "$P/BepInEx/LogOutput.log"
[ "$2" = "first" ] && rm -f "$P/BepInEx/cache/scenebundles.txt"
# Blame Finder in every mod test (her rule, 2026-12-05); skipped with MB_NO_BLAME=1
[ -f "$(dirname "$0")/../../blame-finder/tools/add-to-profile.sh" ] && sh "$(dirname "$0")/../../blame-finder/tools/add-to-profile.sh" "$P"
echo "== $1: known moons before launch: $(($(cat "$P/BepInEx/cache/scenebundles.txt" 2>/dev/null | wc -l)))"
"/c/Program Files (x86)/Steam/steam.exe" -applaunch 1966720 --doorstop-enabled true \
  --doorstop-target-assembly "$(cygpath -w "$P/BepInEx/core/BepInEx.Preloader.dll")" --moonmem $([ "$3" = "land" ] && echo --moonland) >/dev/null 2>&1 </dev/null &
i=0; until running; do i=$((i+1)); [ $i -gt 60 ] && { echo "The game didn't start."; exit 1; }; sleep 2; done
i=0; while running; do i=$((i+1)); [ $i -gt 480 ] && { echo "Still open after 16 minutes: please close the game."; exit 1; }; sleep 2; done
for e in txt csv; do cp "$P/BepInEx/moonmem.$e" "$HERE/results/$1.$e" 2>/dev/null; done
cp "$P/BepInEx/LogOutput.log" "$HERE/results/$1.log" 2>/dev/null
cat "$HERE/results/$1.txt" 2>/dev/null || echo "No results: see results/$1.log"
echo "LLL skipped $(grep -ac 'Skipping streaming bundle' "$HERE/results/$1.log") known moons; out-of-memory errors: $(grep -aic 'out of memory' "$HERE/results/$1.log")"
