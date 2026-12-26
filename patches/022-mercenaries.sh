#!/usr/bin/env bash
# Our own mercenaries: twelve creatures, also as gold cards with half as much Attack and Defense again, which replace the
# original ones (CardSwap.cs). They play in any lane, have no trait and about a quarter less Attack and Defense than a nation's.
# The old rows stay in the file, because older patches look for them, but the game no longer loads them.
# Pictures and models are borrowed until there is art. How to write text and flavor: docs/card-text.md.
# Safe to run repeatedly. Usage: 022-mercenaries.sh <project-dir>
set -euo pipefail
CARDS="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints/db_Creatures.json"
NAMES="$1/Assets/Resources/languages/EN_Names.bytes"
ROWS="$(mktemp)"; WORDS="$(mktemp)"
PRICES=(0 10 100 5000 25000 50000)

row() {   # row <ID> <quality> <attack> <defense> <price>
  printf '\t{"ID":"%s",%s"Name":"!!NAME_%s","ShortHandName":"!!NAME_%s","IconAtlas":"?","SpriteName":"Creature_%s","FrameAtlas":"","FrameSpriteName":"","ObjectName":"?","AudioName":"","Faction":"%s","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"%s","Rarity":"%s","Quality":"%s","Cost":"%s","ATK":"%s","DEF":"%s","ScriptName":"%s","VizOverride":"%s","FloopCost":"%s","val1":"%s","val2":"%s","Desc":"!!TEXT_%s"},\n' \
    "$1" "$mount" "$key" "$key" "$look" "$NATION" "$5" "$cost" "$2" "$cost" "$3" "$4" "$effect" "$visual" "$floop" "$value" "$second" "$key" >> "$ROWS"
}
# creature <Id> <name> <foot|mounted|beast> <cost> <attack> <defense> <floop cost> <effect> <visual> <val1> <val2> <borrowed look> <text> <flavor>
creature() {
  local cost="$4" floop="$7" effect="$8" visual="$9" value="${10}" second="${11}" look="${12}" mount="" key="CREATURE_NC5_${1^^}"
  case "$3" in mounted) mount='"Mount":"Rider",';; beast) mount='"Mount":"Beast",';; esac
  printf '<entry name="!!NAME_%s">%s</entry>\n<entry name="!!TEXT_%s">%s</entry>\n<entry name="!!FLAVOR_%s">%s</entry>\n' "$key" "$2" "$key" "${13}" "$key" "${14}" >> "$WORDS"
  row "Creature_NC5_$1" Standard "$5" "$6" "${PRICES[$4]}"
  row "Creature_GL_NC5_$1" Gold "$((($5 * 3 + 1) / 2))" "$((($6 * 3 + 1) / 2))" "${PRICES[$4]}0"
}

NATION=Universal
creature HiredBlade         "Hired Blade"          foot  1  4  2 1 DamageOpponent "" 2 "" Ninja \
  "Deal &lt;val1&gt; Damage to creature in opposing lane." \
  "&quot;Half now, and half when it is done.&quot; - Hired Blade"
creature CampCook           "Camp Cook"            foot  1  1  5 1 HealAdjacent "" 2 "" Pig \
  "Heal adjacent creatures &lt;val1&gt; points." \
  "&quot;It was a very old triceratops, so chew.&quot; - Camp Cook, at breakfast"
creature SmoothTalker       "Smooth Talker"        foot  1  2  4 2 BlockFloop "" "" "" Mouthball \
  "Creature in opposing lane cannot use its Floop ability next turn." \
  "He sold a general his own tent."
creature OldCampaigner      "Old Campaigner"       foot  2  5  8 1 ATKPerNation ATKBonus 1 "" ChadBear \
  "Gain +&lt;val1&gt; Attack for each different nation among your creatures." \
  "He has fought for all eight nations and has friends buried in each of them."
creature BountyHunter       "Bounty Hunter"        foot  2  6  7 2 Bounty DamageOpponent 3 2 WhiteNinja \
  "Deal &lt;val1&gt; Damage to creature in opposing lane. If that destroys it, gain &lt;val2&gt; Magic Points this turn." \
  "&quot;Alive pays more. Dead is less trouble.&quot; - Bounty Hunter"
creature FieldBarber        "Field Barber"         foot  2  2 11 1 HealTarget "" 4 "" PeachDjini \
  "Heal one of your creatures &lt;val1&gt; points." \
  "He learned to sew on uniforms, and now he sews up the men inside them."
creature EggSmuggler        "Egg Smuggler"         foot  3  5 15 3 HatchMount HealTarget "" "" FutureScholar \
  "An adjacent creature becomes Mounted." \
  "&quot;It&apos;s a melon.&quot; - Egg Smuggler, as the melon starts to hatch"
creature RaptorOutrider     "Raptor Outrider"      mounted 3  9 11 2 DamageTarget "" 4 "" FuriousChick \
  "Deal &lt;val1&gt; Damage to any opposing creature." \
  "She rides a day ahead of the army and sleeps in the saddle."
creature Turncoat           "Turncoat"             foot  4  9 17 3 SwapATK SwapATKDEFOpponent "" "" Phyllis \
  "Swap Attack with creature in opposing lane." \
  "&quot;I was always on your side.&quot; - Turncoat, to both sides"
creature SiegeCrew          "Siege Crew"           mounted 4 12 14 3 DamageOpponentAdjacents "" 4 "" Rocktopus \
  "Deal &lt;val1&gt; Damage to creature in opposing lane and its adjacent creatures." \
  "They can bring down a wall in an afternoon, and they are paid by the stone."
creature FreeCompanyCaptain "Free Company Captain" foot  5 11 25 4 BonusPerNation ATKBonusAll 1 "" TheMariachi \
  "Your creatures gain +&lt;val1&gt; Attack and +&lt;val1&gt; Defense for each different nation among them." \
  "Her soldiers come from eight nations, and they would follow her into any of them."
creature UnpaidTyrannosaur  "Unpaid Tyrannosaur"   mounted 5 18 17 1 SpendMagicDamage DamageOpponent 2 "" TheDrooler \
  "Spend all your Magic Points. Deal &lt;val1&gt; Damage to creature in opposing lane for each." \
  "We sent a man to explain why its pay is late. Send another man."

[ "$(grep -c . "$ROWS")" = 24 ] || { echo "patch 022 made $(grep -c . "$ROWS") rows" >&2; exit 1; }

# The borrowed picture says which sheet its icon is on and what its model is called.
awk 'function value(name) { match($0, "\"" name "\":\"[^\"]*\""); split(substr($0, RSTART, RLENGTH), bit, "\""); return bit[4] }
  !/"ID":/ { next }
  FNR == NR { if ($0 !~ /_NC[0-9]?_/) { look = value("SpriteName"); sheet[look] = value("IconAtlas"); model[look] = value("ObjectName") } next }
  { look = value("SpriteName"); if (!(look in model)) { print "patch 022: no card looks like " look > "/dev/stderr"; exit 1 }
    sub(/"IconAtlas":"\?"/, "\"IconAtlas\":\"" sheet[look] "\""); sub(/"ObjectName":"\?"/, "\"ObjectName\":\"" model[look] "\""); print }
' "$CARDS" "$ROWS" > "$ROWS.done"
mv "$ROWS.done" "$ROWS"

sed -i '/name="!![A-Z]*_CREATURE_NC5_/d' "$NAMES"
sed -i "$(($(grep -n '</entries>' "$NAMES" | cut -d: -f1) - 1))r $WORDS" "$NAMES"
sed -i '/"ID":"Creature_\(GL_\)\{0,1\}NC5_/d' "$CARDS"
sed -i "2r $ROWS" "$CARDS"
rm -f "$ROWS" "$WORDS"
[ "$(grep -c '"ID":"Creature_\(GL_\)\{0,1\}NC5_' "$CARDS")" = 24 ] && [ "$(grep -c 'name="!![A-Z]*_CREATURE_NC5_' "$NAMES")" = 36 ] \
  || { echo "patch 022 failed on $CARDS" >&2; exit 1; }
