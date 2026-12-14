#!/usr/bin/env bash
# Developer setup for building outside the game (Linux/macOS, needs the .NET 8 SDK, curl and unzip).
# Downloads tModLoader into .tml/ and writes tModLoader.targets next to the mod folder so `dotnet build` works.
# (Inside the game this file is not needed: tModLoader provides its own in its ModSources folder.)
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
tml="$root/.tml"
mkdir -p "$tml/tModLoader"
if [ ! -f "$tml/tModLoader/tModLoader.dll" ]; then
  curl -sSL --fail -o "$tml/tModLoader.zip" https://github.com/tModLoader/tModLoader/releases/latest/download/tModLoader.zip
  unzip -q -o "$tml/tModLoader.zip" -d "$tml/tModLoader"
  rm "$tml/tModLoader.zip"
fi
printf '<Project><Import Project="%s/tModLoader/tMLMod.targets" /></Project>\n' "$tml" > "$root/tModLoader.targets"
echo "Ready. Build with: (cd $root/ChineseTerraria && dotnet build)"
