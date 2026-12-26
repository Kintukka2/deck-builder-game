#!/usr/bin/env bash
# The gear cards: which gear, its number (val1) and its text. The rules are in Gears.cs.
# Pictures and effects are borrowed from the port's spells until there is art. Safe to run repeatedly.
# Usage: 011-gear.sh <project-dir>
set -euo pipefail
BP="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints"
NAMES="$1/Assets/Resources/languages/EN_Names.bytes"
SPELLS="$BP/db_Spells.json"
RETURNS="Back to hand if the wearer dies."

rows="$(mktemp)"
# gear <Id> <name> <cost> <val1> <rarity> <picture> <atlas> <burst> <effect to borrow> <text>
gear() {
  local key; key="$(echo "$1" | tr '[:lower:]' '[:upper:]')"
  printf '\t{"ID":"Spell_Gear_%s","Gear":"%s","Name":"!!SPELL_NAME_GEAR_%s","IconAtlas":"%s","SpriteName":"%s","FrameAtlas":"","FrameSpriteName":"","Faction":"Universal","ScriptName":"GearCard","VizOverride":"%s","Particles":"%s","CanFuse":"False","BaseSalePrice":"10","Rarity":"%s","Quality":"Standard","Cost":"%s","val1":"%s","val2":"","Desc":"!!SPELL_GEAR_%s"},\n' \
    "$1" "$1" "$key" "$7" "$6" "$9" "$8" "$5" "$3" "$4" "$key" >> "$rows"
  sed -i "/name=\"!!SPELL_NAME_GEAR_$key\"/d; /name=\"!!SPELL_GEAR_$key\"/d" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"!!SPELL_NAME_GEAR_$key\">$2</entry>" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"!!SPELL_GEAR_$key\">${10} $RETURNS</entry>" "$NAMES"
}
A=CardArtAtlas
gear FalconersEye   "Falconer&apos;s Eye" 1 ""  2 Spell_RingOfSnakeEye          $A    Spell_SnakeEyeRing_Burst           ATKBonus     "Attacks never miss and can&apos;t be blocked."
gear DuelistsLance  "Duelist&apos;s Lance" 2 15 3 Spell_ClairvoyantDaggerstorm  $A    Spell_ClairvoyantDaggerStorm_Burst ATKBonus     "+&lt;val1&gt;% chance to crit for double damage."
gear FeatheredCloak "Feathered Cloak"      2 15 2 Spell_PsychicTempest          $A    Spell_PsychicTempest_Burst         HealCreature "+&lt;val1&gt;% chance to dodge an attack."
gear VenomFang      "Venom Fang"           2 3  2 Spell_SkullJuice              $A    Spell_SkullJuice_Burst             ATKBonus     "Hits poison for &lt;val1&gt;. Poison hurts every turn, 1 less each time."
gear NetLauncher    "Net Launcher"         2 "" 3 Spell_PortalToNowhere         $A    Spell_PortalToNowhere_Burst        ATKBonus     "The first creature it hits can&apos;t attack next turn."
gear SpikedBarding  "Spiked Barding"       1 2  1 Spell_PumaPaw                 $A    Spell_PumaPaw_Burst                HealCreature "Creatures that attack it take &lt;val1&gt; damage."
gear VampiricBanner "Vampiric Banner"      2 33 3 Spell_BloodTransfusion        ${A}02 Spell_BloodTransfusion_Burst      HealCreature "Heals &lt;val1&gt;% of the damage it deals."
gear WarBanner      "War Banner"           1 2  1 Spell_CornScepter             $A    Spell_CornScepter_Burst            ATKBonus     "Neighbors attack for +&lt;val1&gt;."

sed -i '/"ID":"Spell_Gear_/d' "$SPELLS"
sed -i "1r $rows" "$SPELLS"

# Quest 2's enemy brings two pieces, so gear shows up early.
if ! grep -q '"Cards":"Spell_Gear_' "$BP/db_Decks.json"; then
  : > "$rows"
  for id in VenomFang SpikedBarding; do
    printf '\t{"DeckID":"","Landscapes":"","Cards":"Spell_Gear_%s","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},\n' "$id" >> "$rows"
  done
  line="$(grep -n '"DeckID":"Nations_Quest2_Deck"' "$BP/db_Decks.json" | head -1 | cut -d: -f1)"
  [ -n "$line" ] || { echo "patch 011: Nations_Quest2_Deck not found" >&2; exit 1; }
  sed -i "$((line+5))r $rows" "$BP/db_Decks.json"
fi
rm -f "$rows"
[ "$(grep -c '"ID":"Spell_Gear_' "$SPELLS")" = 8 ] || { echo "patch 011 failed to apply" >&2; exit 1; }
