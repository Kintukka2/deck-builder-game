#!/usr/bin/env bash
# Our own buildings: fourteen for any army and twenty-two that only stand on their nation's land. They replace the original
# ones (CardSwap.cs), whose rows stay in the file, but the game no longer loads them. There are no gold buildings.
# What they do: LaneBuildings.cs, AnyArmyBuildings.cs, NationBuildings.cs. How to write text and flavor: docs/card-text.md.
# Pictures and models are borrowed until there is art. Rarity is the cost: rewards treat 3 as uncommon and 4 as rare.
# Safe to run repeatedly. Usage: 023-buildings.sh <project-dir>
set -euo pipefail
CARDS="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints/db_Buildings.json"
NAMES="$1/Assets/Resources/languages/EN_Names.bytes"
ROWS="$(mktemp)"; WORDS="$(mktemp)"
PRICES=(0 100 500 5000 25000)

# building <Id> <name> <cost> <effect> <val1> <val2> <borrowed look> <text> <flavor>
building() {
  local key="BUILDING_NC6_${1^^}"
  printf '<entry name="!!NAME_%s">%s</entry>\n<entry name="!!TEXT_%s">%s</entry>\n<entry name="!!FLAVOR_%s">%s</entry>\n' "$key" "$2" "$key" "$8" "$key" "$9" >> "$WORDS"
  printf '\t{"ID":"Building_NC6_%s","Name":"!!NAME_%s","IconAtlas":"?","SpriteName":"Building_%s","FrameAtlas":"","FrameSpriteName":"","ObjectName":"?","ScriptName":"%s","VizOverride":"","Faction":"%s","AbilityType":"","CanFuse":"True","BaseSalePrice":"%s","Rarity":"%s","Quality":"Standard","Cost":"%s","val1":"%s","val2":"%s","Desc":"!!TEXT_%s"},\n' \
    "$1" "$key" "$7" "$4" "$NATION" "${PRICES[$3]}" "$3" "$3" "$5" "$6" "$key" >> "$ROWS"
}

NATION=Universal
building Palisade "Palisade" 1 LaneBonus "" 6 BlueCastle \
  "Creature in this lane gains +&lt;val2&gt; Defense." \
  "It took one night to build and has kept the raptors out for a month."
building Smithy "Smithy" 1 LaneBonus 3 "" SchoolHouse \
  "Creature in this lane gains +&lt;val1&gt; Attack." \
  "The fire has not gone out since the war began."
building Barracks "Barracks" 1 LaneBonus 2 3 SandCastle \
  "Creature in this lane gains +&lt;val1&gt; Attack and +&lt;val2&gt; Defense." \
  "The beds are hard, the soup is thin, and everyone here would fight for you."
building FieldHospital "Field Hospital" 1 HealLane 4 "" NicelandsTower \
  "Creature in this lane heals &lt;val1&gt; Damage at the start of your turn." \
  "&quot;Bitten or stepped on?&quot; - the first question at the door"
building BallistaTower "Ballista Tower" 1 DamageOnPlay 4 "" SpiritTower \
  "When you play a creature in this lane, deal &lt;val1&gt; Damage to creature in opposing lane." \
  "If you can see the tower, the tower can see you."
building CastleMoat "Castle Moat" 1 CastleMoat 3 "" ShadowPyramid \
  "Opponent cannot play creatures that cost more than &lt;val1&gt; in opposing lane." \
  "We put a crocodile in the moat. Something ate the crocodile."
building TrainingYard "Training Yard" 1 TrainingYard 1 "" StoneHenge \
  "Floop ability of creature in this lane costs &lt;val1&gt; less Magic Point." \
  "The recruits start before sunrise, and so do the dinosaurs."
building RansomOffice "Ransom Office" 1 RansomOffice "" "" Tomb \
  "When your creature in this lane is destroyed, return it to your hand and discard this Building." \
  "&quot;Your knight is alive and well. Let us talk about the price.&quot; - ransom letter"
building RoyalStables "Royal Stables" 2 MountedBonusOnPlay 3 4 ComfyCave \
  "When you play a Mounted creature in this lane, it gains +&lt;val1&gt; Attack and +&lt;val2&gt; Defense." \
  "The doors were made twice as tall when the king stopped riding horses."
building BeaconTower "Beacon Tower" 2 AvengeLane 3 "" ObeliskOfVengeance \
  "When your creature in this lane is destroyed, adjacent creatures gain +&lt;val1&gt; Attack." \
  "When this fire is lit, every town that can see it sends help."
building MercenaryCamp "Mercenary Camp" 2 NationBonusOnPlay 2 "" ElfTeepee \
  "When you play a creature in this lane, it gains +&lt;val1&gt; Attack and +&lt;val1&gt; Defense for each nation among your creatures." \
  "Soldiers from eight nations sit around one fire, and tonight nobody talks about the war."
building TaxOffice "Tax Office" 3 MagicOnTurn 1 "" SiloOfTruth \
  "Gain &lt;val1&gt; Magic Point at the start of your turn." \
  "We tax your sword, your horse and your hat. Sign here."
building GreatInfirmary "Great Infirmary" 3 HealAllOnTurn 3 "" RedParthenon \
  "All your creatures heal &lt;val1&gt; Damage at the start of your turn." \
  "There is a bed here for anyone who can reach the door."
building Colosseum "Colosseum" 4 Colosseum "" "" RedDome \
  "Attacks of creatures in this lane and opposing lane deal double Damage." \
  "The crowd goes quiet when the second gate opens."

NATION=Plains
building GuardPost "Guard Post" 1 NeighborBonus 2 "" SpiritTower \
  "Creature in this lane and adjacent creatures gain +&lt;val1&gt; Defense." \
  "&quot;Quiet night. Something ate the ladder.&quot; - Iron Dominion guard log"
building Gatehouse "Gatehouse" 2 Gatehouse "" "" RedCastle \
  "Creature in this lane counts twice for Shield Wall." \
  "No enemy has ever walked through this gate."
building SiegeWorkshop "Siege Workshop" 3 DamageOnTurn 3 "" SchoolHouse \
  "Deal &lt;val1&gt; Damage to creature in opposing lane at the start of your turn." \
  "&quot;Please stop testing it on the kitchen.&quot; - note on the workshop door"
building GreatKeep "The Great Keep" 4 SideBonus 5 "" BlueCastle \
  "All your creatures gain +&lt;val1&gt; Defense." \
  "It has been attacked eleven times and still has its first doors."

NATION=Emerald
building HuntersBlind "Hunter&apos;s Blind" 2 HuntersBlind "" "" CaveOfSolitude \
  "Ambush works on every attack of creature in this lane." \
  "The hunters can wait in here for days without making a sound."
building PoisonGarden "Poison Garden" 3 PoisonOnTurn 3 "" ComfyCave \
  "Creature in opposing lane gets POISON &lt;val1&gt; at the start of your turn." \
  "The flowers are beautiful, and the gardeners wear gloves."

NATION=Sand
building Caravanserai "Caravanserai" 2 Caravanserai 1 "" SandCastle \
  "Your Caravan gives &lt;val1&gt; more Magic Point each turn." \
  "Every traveler gets a bed, a meal and the latest news from the road."
building GrandBazaar "Grand Bazaar" 3 DrawOnTurn 1 "" SandPyramid \
  "Draw &lt;val1&gt; card at the start of your turn." \
  "He came to buy a lamp and went home with a stegosaurus."

NATION=Swamp
building TidyGraveyard "Tidy Graveyard" 1 DEFPerFallen 1 "" Tomb \
  "Creature in this lane gains +&lt;val1&gt; Defense for each creature in your Discard Pile." \
  "Someone sweeps the paths every night, and nobody has ever seen who."
building OpenCrypt "Open Crypt" 2 ReturnOtherOnDeath "" "" GhostCastle \
  "When your creature in this lane is destroyed, return another random one from your Discard Pile to your hand." \
  "The door was locked from the outside. It was opened from the inside."
building RoyalTomb "Royal Tomb" 4 RaiseOnTurn "" "" ShadowPyramid \
  "Each turn, if this lane is empty, put a random creature from your Discard Pile into it with 1 Defense." \
  "Eleven kings are buried here, and all of them still want to be in charge."

NATION=Frostfang
building FightingPit "Fighting Pit" 1 FightOnPlay 2 3 StoneHenge \
  "When you play a creature in this lane, deal &lt;val1&gt; Damage to it. It gains +&lt;val2&gt; Attack." \
  "Those who climb out of the pit are never afraid again."
building MeadHall "Mead Hall" 2 MeadHall 3 "" CandyIgloo \
  "Creature in this lane takes &lt;val1&gt; less Damage while damaged." \
  "There is always a fire burning and always a seat for the wounded."

NATION=Sapphire
building FishMarket "Fish Market" 1 MagicOnVictory 2 "" PuffyCastle \
  "When your creature in this lane destroys a creature, gain &lt;val1&gt; Magic Points next turn." \
  "Everything is fresh. Some of it is still trying to leave."
building SmugglersCove "Smuggler&apos;s Cove" 2 SmugglersCove "" "" CaveOfSolitude \
  "When your creature in this lane damages the opposing Hero, draw 1 card." \
  "If the guards ask, this is a bakery."
building CannonFort "Cannon Fort" 3 DamagePerCardOnTurn 1 "" NicelandsTower \
  "Deal &lt;val1&gt; Damage to creature in opposing lane for each card in your hand at the start of your turn." \
  "No ship enters the bay unless the fort allows it."

NATION=Corn
building MountainDojo "Mountain Dojo" 2 FloopAgain "" "" Pyramidia \
  "Creature in this lane can use its Floop ability twice each turn." \
  "&quot;You did it well. Now do it again.&quot; - master of the Mountain Dojo"
building HallOfMasters "Hall of Masters" 3 BonusOnAnyFloop 1 "" SunPyramid \
  "Creature in this lane gains +&lt;val1&gt; Attack and +&lt;val1&gt; Defense each time one of your creatures uses a Floop ability." \
  "Every master&apos;s sword hangs on this wall, and no student may touch them."
building ThousandSteps "Palace of a Thousand Steps" 4 SidePalace 1 "" RedParthenon \
  "Floop abilities of all your creatures cost &lt;val1&gt; less Magic Point." \
  "By the time you reach the top, you have forgotten why you were angry."

NATION=Cotton
building KiteTower "Kite Tower" 1 DrawOnPlay "" "" Windmill_Ghost \
  "When you play a creature in this lane, draw 1 card." \
  "On a clear day the watchers can see the enemy light their campfires."
building LaunchTower "Launch Tower" 2 LaunchTower 2 "" SiloOfTruth \
  "Bombing Run of creature in this lane deals &lt;val1&gt; more Damage." \
  "The pteranodon steps off the edge, and for a moment nothing holds you up."
building BombFactory "Bomb Factory" 3 HeroDamageOnTurn 2 "" Autoplucker \
  "Deal &lt;val1&gt; Damage to the opposing Hero at the start of your turn." \
  "No smoking. No candles. No running. No sneezing."

[ "$(grep -c . "$ROWS")" = 36 ] || { echo "patch 023 made $(grep -c . "$ROWS") rows" >&2; exit 1; }

# The borrowed picture says which sheet its icon is on and what its model is called.
awk 'function value(name) { match($0, "\"" name "\":\"[^\"]*\""); split(substr($0, RSTART, RLENGTH), bit, "\""); return bit[4] }
  !/"ID":/ { next }
  FNR == NR { if ($0 !~ /_NC[0-9]_/) { look = value("SpriteName"); sheet[look] = value("IconAtlas"); model[look] = value("ObjectName") } next }
  { look = value("SpriteName"); if (!(look in model)) { print "patch 023: no building looks like " look > "/dev/stderr"; exit 1 }
    sub(/"IconAtlas":"\?"/, "\"IconAtlas\":\"" sheet[look] "\""); sub(/"ObjectName":"\?"/, "\"ObjectName\":\"" model[look] "\""); print }
' "$CARDS" "$ROWS" > "$ROWS.done"
mv "$ROWS.done" "$ROWS"

sed -i '/name="!![A-Z]*_BUILDING_NC6_/d' "$NAMES"
sed -i "$(($(grep -n '</entries>' "$NAMES" | cut -d: -f1) - 1))r $WORDS" "$NAMES"
sed -i '/"ID":"Building_NC6_/d' "$CARDS"
sed -i "1r $ROWS" "$CARDS"
rm -f "$ROWS" "$WORDS"
[ "$(grep -c '"ID":"Building_NC6_' "$CARDS")" = 36 ] && [ "$(grep -c 'name="!![A-Z]*_BUILDING_NC6_' "$NAMES")" = 108 ] \
  || { echo "patch 023 failed on $CARDS" >&2; exit 1; }
