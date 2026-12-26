#!/usr/bin/env bash
# The second set of our own cards: three creatures, two buildings, three spells. Written after docs/card-text.md.
# Pictures, models and effects are borrowed until there is art, a creature's from the nation it is based on (VisualBase). Their flavor text is in 015-flavor.sh.
# Safe to run repeatedly. Usage: 016-set2.sh <project-dir>
set -euo pipefail
BP="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints"
NAMES="$1/Assets/Resources/languages/EN_Names.bytes"
CREATURES="$(mktemp)"; BUILDINGS="$(mktemp)"; SPELLS="$(mktemp)"

words() {   # words <ID> <name> <text>
  local key; key="$(echo "$1" | tr '[:lower:]' '[:upper:]')"
  sed -i "/name=\"!!NAME_$key\"/d; /name=\"!!TEXT_$key\"/d" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"!!NAME_$key\">$2</entry>" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"!!TEXT_$key\">$3</entry>" "$NAMES"
  KEY="$key"
}
# creature <Id> <name> <nation> <cost> <attack> <defense> <rarity> <floop cost> <effect> <val1> <borrowed look> <text>
creature() {
  words "Creature_NC2_$1" "$2" "${12}"
  printf '\t{"ID":"Creature_NC2_%s","Mount":"Rider","Name":"!!NAME_%s","ShortHandName":"!!NAME_%s","IconAtlas":"CardArtAtlas","SpriteName":"Creature_%s","FrameAtlas":"","FrameSpriteName":"","ObjectName":"%s","AudioName":"","Faction":"%s","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"100","Rarity":"%s","Quality":"Standard","Cost":"%s","ATK":"%s","DEF":"%s","ScriptName":"%s","VizOverride":"","FloopCost":"%s","val1":"%s","val2":"","Desc":"!!TEXT_%s"},\n' \
    "$1" "$KEY" "$KEY" "${11}" "${11}" "$3" "$7" "$4" "$5" "$6" "$9" "$8" "${10}" "$KEY" >> "$CREATURES"
}
# building <Id> <name> <cost> <rarity> <effect> <val1> <borrowed look> <text>
building() {
  words "Building_NC2_$1" "$2" "$8"
  printf '\t{"ID":"Building_NC2_%s","Name":"!!NAME_%s","IconAtlas":"CardArtAtlas","SpriteName":"Building_%s","FrameAtlas":"","FrameSpriteName":"","ObjectName":"%s","ScriptName":"%s","VizOverride":"","Faction":"Universal","AbilityType":"","CanFuse":"True","BaseSalePrice":"100","Rarity":"%s","Quality":"Standard","Cost":"%s","val1":"%s","val2":"","Desc":"!!TEXT_%s"},\n' \
    "$1" "$KEY" "$7" "$7" "$5" "$4" "$3" "$6" "$KEY" >> "$BUILDINGS"
}
# spell <Id> <name> <cost> <rarity> <effect> <visual> <val1> <borrowed look> <burst> <text>
spell() {
  words "Spell_NC2_$1" "$2" "${10}"
  printf '\t{"ID":"Spell_NC2_%s","Name":"!!NAME_%s","IconAtlas":"CardArtAtlas","SpriteName":"Spell_%s","FrameAtlas":"","FrameSpriteName":"","Faction":"Universal","ScriptName":"%s","VizOverride":"%s","Particles":"%s","CanFuse":"True","BaseSalePrice":"100","Rarity":"%s","Quality":"Standard","Cost":"%s","val1":"%s","val2":"","Desc":"!!TEXT_%s"},\n' \
    "$1" "$KEY" "$8" "$5" "$6" "$9" "$4" "$3" "$7" "$KEY" >> "$SPELLS"
}

creature ThornWhisperer "Thorn Whisperer" Emerald   3  8 17 3 2 BlockFloopTarget "" FieldReaper "Choose an opposing creature. It cannot use its Floop ability next turn."
creature MammothBreaker "Mammoth Breaker" Frostfang 4 15 19 4 3 DamageAll        3  CottonsaurusRex    "Deal &lt;val1&gt; Damage to all opposing creatures."
creature ReefSmuggler   "Reef Smuggler"   Sapphire  2  7 10 2 2 LowerMP          1  ElfMarauder       "Opponent gets &lt;val1&gt; less Magic Point next turn."

building RaptorRoost "Raptor Roost" 1 2 ATKOnFloop        3 ElfTeePee    "Creature in this lane gains +&lt;val1&gt; Attack each time it uses a Floop ability."
building BoneCairn   "Bone Cairn"   1 2 DamageHeroOnDeath 3 PalaceOfBone "When your creature in this lane is destroyed, deal &lt;val1&gt; Damage to the opposing Hero."

spell SupplyTrain "Supply Train"     3 2 DrawCardsSpell ""             2  HotDogRain Spell_HotDogRain_Burst "Draw &lt;val1&gt; cards."
spell Stampede    "Stampede"         3 3 Stampede       ATKBonusAll    4  PumaPaw    Spell_PumaPaw_Burst    "Your Mounted creatures gain +&lt;val1&gt; Attack this turn."
spell BreakSaddle "Break the Saddle" 2 3 BreakSaddle    LowerATKTarget "" BoneWand   Spell_BoneWand_Burst   "Choose an opposing creature and destroy its mount. Its rider fights on."
sed -i 's/"SpriteName":"Building_ElfTeePee"/"SpriteName":"Building_ElfTeepee"/' "$BUILDINGS"

put() {   # put <file> <rows> <line to put them after> <how many>
  sed -i '/"ID":"[A-Za-z]*_NC2_/d' "$BP/$1"
  sed -i "$3r $2" "$BP/$1"
  rm -f "$2"
  [ "$(grep -c '"ID":"[A-Za-z]*_NC2_[A-Za-z]*"' "$BP/$1")" = "$4" ] || { echo "patch 016 failed on $1" >&2; exit 1; }
}
put db_Creatures.json "$CREATURES" 2 3
put db_Buildings.json "$BUILDINGS" 1 2
put db_Spells.json    "$SPELLS"    1 3
