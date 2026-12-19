#!/usr/bin/env bash
# Build and lay out dist/LethalFantasyGamepad (BepInEx layout).
# Usage: ./pack.sh [game_dir_to_deploy_to]   (deploy only while the game is closed)
set -euo pipefail
cd "$(dirname "$0")"
dotnet build src/LethalFantasyGamepad/LethalFantasyGamepad.csproj -c Release -nologo -v q
OUT=dist/LethalFantasyGamepad
rm -rf "$OUT"
P="$OUT/BepInEx/plugins/LethalFantasyGamepad"
mkdir -p "$P"
cp src/LethalFantasyGamepad/bin/Release/netstandard2.1/LFGamepad.dll "$P/"
cp README.md CHANGELOG.md "$OUT/" 2>/dev/null || true
echo "Packed: $OUT"
ZIP="dist/LethalFantasy-Gamepad-0.1.0.zip"
rm -f "$ZIP"
python -c "import os,sys,zipfile
o,src=sys.argv[1],sys.argv[2]
with zipfile.ZipFile(o,'w',zipfile.ZIP_DEFLATED) as z:
    for r,d,f in os.walk(os.path.join(src,'BepInEx')):
        for n in f:
            a=os.path.join(r,n); z.write(a,os.path.relpath(a,src).replace(os.sep,'/'))
" "$ZIP" "$OUT"
echo "Zipped: $ZIP"
if [ $# -ge 1 ]; then
  if tasklist 2>/dev/null | grep -qi lethalfantasy; then echo "Game is running, not deploying."; exit 1; fi
  cp -r "$OUT/BepInEx" "$1/"
  echo "Deployed to $1"
fi
