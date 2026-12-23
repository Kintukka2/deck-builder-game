#!/usr/bin/env bash
# Stage 2 (data): add the three new nations to the faction table and the English names.
# Pairs with 002-new-nations-code.patch. Safe to run repeatedly. Usage: 002-new-nations-data.sh <project-dir>
set -euo pipefail
DEST="${1:?usage: $0 <project-dir>}"
NAMES="$DEST/Assets/Resources/languages/EN_Names.bytes"
FACTIONS="$DEST/Assets/StreamingAssets/Blueprints/db_Faction.json"

if ! grep -q '"FactionID":"Emerald"' "$FACTIONS"; then
  rows="$(mktemp)"
  cat > "$rows" <<'ROWS'
	{"FactionID":"Emerald","LandscapeName":"!!FACTION_EMERALD","CardFrameAtlas":"GUIAtlas_2","CardFrameSprite":"Frame_White","CardFrameColor":"60,150,60","LandscapeIcon":"UI_CornIcon","FactionColor":"60,150,60","HighlightFX_Lane1":"FX_LandCorn_HighlightA","HighlightFX_Lane2":"FX_LandCorn_HighlightB","HighlightFX_Lane3":"FX_LandCorn_HighlightC","HighlightFX_Lane4":"FX_LandCorn_HighlightD","InvalidFX_Lane1":"FX_LandRedA","InvalidFX_Lane2":"FX_LandRedB","InvalidFX_Lane3":"FX_LandRedC","InvalidFX_Lane4":"FX_LandRedD"},
	{"FactionID":"Frostfang","LandscapeName":"!!FACTION_FROSTFANG","CardFrameAtlas":"GUIAtlas_2","CardFrameSprite":"Frame_White","CardFrameColor":"190,225,245","LandscapeIcon":"UI_CottonIcon","FactionColor":"190,225,245","HighlightFX_Lane1":"FX_LandCotton_HighlightA","HighlightFX_Lane2":"FX_LandCotton_HighlightB","HighlightFX_Lane3":"FX_LandCotton_HighlightC","HighlightFX_Lane4":"FX_LandCotton_HighlightD","InvalidFX_Lane1":"FX_LandRedA","InvalidFX_Lane2":"FX_LandRedB","InvalidFX_Lane3":"FX_LandRedC","InvalidFX_Lane4":"FX_LandRedD"},
	{"FactionID":"Sapphire","LandscapeName":"!!FACTION_SAPPHIRE","CardFrameAtlas":"GUIAtlas_2","CardFrameSprite":"Frame_White","CardFrameColor":"40,90,200","LandscapeIcon":"UI_PlainsIcon","FactionColor":"40,90,200","HighlightFX_Lane1":"FX_LandBlue_HighlightA","HighlightFX_Lane2":"FX_LandBlue_HighlightB","HighlightFX_Lane3":"FX_LandBlue_HighlightC","HighlightFX_Lane4":"FX_LandBlue_HighlightD","InvalidFX_Lane1":"FX_LandRedA","InvalidFX_Lane2":"FX_LandRedB","InvalidFX_Lane3":"FX_LandRedC","InvalidFX_Lane4":"FX_LandRedD"},
ROWS
  line="$(grep -n '"FactionID":"Sand"' "$FACTIONS" | head -1 | cut -d: -f1)"
  [ -n "$line" ] || { echo "patch 002: Sand row not found" >&2; exit 1; }
  sed -i "${line}r $rows" "$FACTIONS"
  rm -f "$rows"
fi

add_name() {   # add_name <KEY> <display name>
  grep -q "!!FACTION_$1\"" "$NAMES" || sed -i "/<\/entries>/i <entry name=\"!!FACTION_$1\">$2</entry>" "$NAMES"
}
add_name EMERALD   "Emerald Collective"
add_name FROSTFANG "Frostfang Clans"
add_name SAPPHIRE  "Sapphire Armada"

grep -q '"FactionID":"Sapphire"' "$FACTIONS" || { echo "patch 002 failed to apply" >&2; exit 1; }
