#!/usr/bin/env bash
# The Iron Dominion's own twelve creatures, each also as a gold card with half as much Attack and Defense again.
# They replace every original Plains creature; which one becomes which is in CardSwap.cs. The old rows stay in the file,
# because older patches look for them, but the game no longer loads them.
# Pictures and models are borrowed until there is art. Flavor text is in 015-flavor.sh.
# Safe to run repeatedly. Usage: 019-iron.sh <project-dir>
set -euo pipefail
CARDS="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints/db_Creatures.json"
NAMES="$1/Assets/Resources/languages/EN_Names.bytes"
ROWS="$(mktemp)"
PRICES=(0 10 100 5000 25000 50000)

row() {   # row <ID> <quality> <attack> <defense> <price>
  printf '\t{"ID":"%s",%s"Name":"!!NAME_%s","ShortHandName":"!!NAME_%s","IconAtlas":"CardArtAtlas","SpriteName":"Creature_%s","FrameAtlas":"","FrameSpriteName":"","ObjectName":"%s","AudioName":"","Faction":"Plains","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"%s","Rarity":"%s","Quality":"%s","Cost":"%s","ATK":"%s","DEF":"%s","ScriptName":"%s","VizOverride":"%s","FloopCost":"%s","val1":"%s","val2":"","Desc":"!!TEXT_%s"},\n' \
    "$1" "$mount" "$key" "$key" "$look" "$look" "$5" "$cost" "$2" "$cost" "$3" "$4" "$effect" "$visual" "$floop" "$value" "$key" >> "$ROWS"
}
# creature <Id> <name> <foot|mounted> <cost> <attack> <defense> <floop cost> <effect> <visual> <val1> <borrowed look> <text>
creature() {
  local key cost="$4" floop="$7" effect="$8" visual="$9" value="${10}" look="${11}" mount=""
  key="$(echo "Creature_NC3_$1" | tr '[:lower:]' '[:upper:]')"
  if [ "$3" = mounted ]; then mount='"Mount":"Rider",'; fi
  sed -i "/name=\"!!NAME_$key\"/d; /name=\"!!TEXT_$key\"/d" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"!!NAME_$key\">$2</entry>" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"!!TEXT_$key\">${12}</entry>" "$NAMES"
  row "Creature_NC3_$1" Standard "$5" "$6" "${PRICES[$4]}"
  row "Creature_GL_NC3_$1" Gold "$((($5 * 3 + 1) / 2))" "$((($6 * 3 + 1) / 2))" "${PRICES[$4]}0"
}

creature ShieldSquire      "Shield Squire"      foot    1  2  7 2 AdjacentDEFBonus        ""          2  CoolDog          "Adjacent creatures gain +&lt;val1&gt; Defense."
creature WallCrossbowman   "Wall Crossbowman"   foot    1  4  4 1 DamageOpponent          ""          2  ManowarElf       "Deal &lt;val1&gt; Damage to creature in opposing lane."
creature Quartermaster     "Quartermaster"      foot    1  1  6 1 GainActionPoints        ""          2  Poultrygeist     "Gain &lt;val1&gt; Magic Points next turn."
creature IronPikeman       "Iron Pikeman"       foot    2  4 13 2 BraceSelf               DEFBonus    4  PunkCat          "When creature in opposing lane attacks next Battle Phase, deal &lt;val1&gt; Damage to it."
creature FieldSurgeon      "Field Surgeon"      foot    2  3 12 2 HealAdjacent            ""          4  WizardElf        "Heal adjacent creatures &lt;val1&gt; points."
creature WallCaptain       "Wall Captain"       foot    2  5 11 2 DEFPerAdjacentAlly      DEFBonus    3  Ghost            "Gain +&lt;val1&gt; Defense for each adjacent Iron creature."
creature TriceratopsBreacher "Triceratops Breacher" mounted 3 10 17 2 DestroyOpponentBuilding "" ""      StruzanJinn      "Destroy the Building in opposing lane."
creature DrillSergeant     "Drill Sergeant"     foot    3  7 19 3 FloopAdjacent           ""          "" GhostHag         "Use the Floop ability of an adjacent creature."
creature BannerKnight      "Banner Knight"      mounted 4 13 20 3 DoubleShieldWall        ATKBonusAll "" EmbarrassingBard "Double the Shield Wall of all your creatures until your next turn."
creature RoyalGuard        "Royal Guard"        mounted 4 10 25 2 GuardAdjacent           DEFBonus    "" ElfChief         "Damage to adjacent creatures next Battle Phase is dealt to this creature instead."
creature TyrannosaurKnight "Tyrannosaur Knight" mounted 5 20 24 4 DamageOpponentAdjacents ""          5  DragonClaw       "Deal &lt;val1&gt; Damage to creature in opposing lane and its adjacent creatures."
creature MarshaloftheWall  "Marshal of the Wall" foot   5 12 34 4 BonusPerAlly            ATKBonusAll 1  KnightOfObesity  "All your Iron creatures gain +&lt;val1&gt; Attack and +&lt;val1&gt; Defense for each Iron creature you have."

sed -i '/"ID":"Creature_\(GL_\)\{0,1\}NC3_/d' "$CARDS"
sed -i "2r $ROWS" "$CARDS"
rm -f "$ROWS"
[ "$(grep -c '"ID":"Creature_\(GL_\)\{0,1\}NC3_' "$CARDS")" = 24 ] || { echo "patch 019 failed on $CARDS" >&2; exit 1; }
