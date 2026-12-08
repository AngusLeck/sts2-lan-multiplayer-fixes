#!/bin/sh
# Builds the patched LAN mod and installs it over the Steam Workshop copy (macOS).
#
#   ./install.sh            build (if needed) and install
#   ./install.sh --restore  put back the workshop files saved by the first install
#
# Re-run after Steam updates the workshop item, since that replaces these files.
set -e
here="$(cd "$(dirname "$0")" && pwd)"
workshop="$HOME/Library/Application Support/Steam/steamapps/workshop/content/2868840/3823079996"
backup="$here/original-workshop-files"

if pgrep -f "Slay the Spire 2" >/dev/null; then echo "Quit Slay the Spire 2 first." >&2; exit 1; fi
[ -d "$workshop" ] || { echo "Subscribe to the LAN mod on the Steam Workshop first ($workshop not found)." >&2; exit 1; }

if [ "$1" = "--restore" ]; then
  cp "$backup/"* "$workshop/"
  echo "Restored the original workshop files."
  exit 0
fi

dll="$here/package/SlayTheSpire2.LAN.Multiplayer.dll"
if [ ! -f "$dll" ]; then
  command -v dotnet >/dev/null || { echo "Needs the .NET 9 SDK to build: https://dotnet.microsoft.com/download (or use the prebuilt zip from Releases)." >&2; exit 1; }
  dotnet build "$here/SlayTheSpire2.LAN.Multiplayer.csproj" -c Release
  cp "$here/bin/Release/net9.0/SlayTheSpire2.LAN.Multiplayer.dll" "$dll"
fi

mkdir -p "$backup"
for file in "$workshop"/*; do
  [ -e "$backup/$(basename "$file")" ] || cp "$file" "$backup/"
done
cp "$here/package/"* "$workshop/"
echo "Installed the patched LAN mod into $workshop"
