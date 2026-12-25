#!/usr/bin/env bash
# 1. Quest 2 fought Nations_Test_Deck, whose 12-17 attack cards could win in one hit. Give it a small
# deck of the new nations' weakest cards, in line with quests 1 and 3 (1-cost, 1-3 attack).
# 2. Lighten Emerald and Sapphire, so the black names on their landscape cards can be read.
# Safe to run repeatedly. Usage: 006-new-nation-tweaks.sh <project-dir>
set -euo pipefail
BP="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints"

if ! grep -q '"DeckID":"Nations_Quest2_Deck"' "$BP/db_Decks.json"; then
  row() { printf '\t{"DeckID":"%s","Landscapes":"%s","Cards":"Creature_NC_%s","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},\n' "$1" "$2" "$3"; }
  rows="$(mktemp)"
  {
    row Nations_Quest2_Deck Sapphire  SapphireMarine
    row ""                  Frostfang FrostfangRaider
    row ""                  Emerald   EmeraldScout
    row ""                  Sapphire  SapphireMarine
    row ""                  ""        FrostfangRaider
    row ""                  ""        SpinosaurReaver
  } > "$rows"
  line="$(grep -n '"DeckID":"Remix2_Deck"' "$BP/db_Decks.json" | head -1 | cut -d: -f1)"
  [ -n "$line" ] || { echo "patch 006: Remix2_Deck not found" >&2; exit 1; }
  sed -i "$((line-1))r $rows" "$BP/db_Decks.json"
  rm -f "$rows"
fi
sed -i -E '/"QuestID":"2",/ s/"Deck":"(Remix2_Deck|Nations_Test_Deck)"/"Deck":"Nations_Quest2_Deck"/' "$BP/db_Quest.json"
grep -q '"Deck":"Nations_Quest2_Deck"' "$BP/db_Quest.json" || { echo "patch 006 failed to apply" >&2; exit 1; }

recolor() {  # recolor <FactionID> <r,g,b>
  sed -i.bak -E "/\"FactionID\":\"$1\"/ { s|(\"CardFrameColor\":\")[^\"]*|\1$2|; s|(\"FactionColor\":\")[^\"]*|\1$2| }" "$BP/db_Faction.json"
}
recolor Emerald  "105,190,95"
recolor Sapphire "95,150,240"
rm -f "$BP/db_Faction.json.bak"
