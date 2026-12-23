#!/usr/bin/env bash
# Stage 1: re-theme the five port factions as five nations (display names and colours only).
# Edits the port's files in place; safe to run repeatedly. Usage: 001-nation-names.sh <project-dir>
set -euo pipefail
DEST="${1:?usage: $0 <project-dir>}"
NAMES="$DEST/Assets/Resources/languages/EN_Names.bytes"
FACTIONS="$DEST/Assets/StreamingAssets/Blueprints/db_Faction.json"

rename() {   # rename <PORT_KEY> <display name>
  sed -i.bak -E "s|(<entry name=\"!!FACTION_$1\">)[^<]*(</entry>)|\1$2\2|" "$NAMES"
}
recolor() {  # recolor <FactionID> <r,g,b>
  sed -i.bak -E "/\"FactionID\":\"$1\"/ { s|(\"CardFrameColor\":\")[^\"]*|\1$2|; s|(\"FactionColor\":\")[^\"]*|\1$2| }" "$FACTIONS"
}

rename PLAINS    "Iron Dominion"
rename SAND      "Ivory Sultanate"
rename SWAMP     "Pale Covenant"
rename COTTON    "Skybound Order"
rename CORN      "Jade Dynasty"
rename UNIVERSAL "Mercenary"

recolor Plains "210,60,50"
recolor Sand   "235,200,110"
recolor Swamp  "160,110,220"
recolor Cotton "120,190,255"
recolor Corn   "90,210,170"

rm -f "$NAMES.bak" "$FACTIONS.bak"
grep -q '!!FACTION_PLAINS">Iron Dominion<' "$NAMES" || { echo "patch 001 failed to apply" >&2; exit 1; }
