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
  "It kept the raptors out for a month, until one of them found the gate."
building Smithy "Smithy" 1 LaneBonus 3 "" SchoolHouse \
  "Creature in this lane gains +&lt;val1&gt; Attack." \
  "The smith shoes horses for a penny and triceratopses for a written apology to his family."
building Barracks "Barracks" 1 LaneBonus 2 3 SandCastle \
  "Creature in this lane gains +&lt;val1&gt; Attack and +&lt;val2&gt; Defense." \
  "Forty beds, sixty soldiers and one ankylosaur, which got in for the warmth."
building FieldHospital "Field Hospital" 1 HealLane 4 "" NicelandsTower \
  "Creature in this lane heals &lt;val1&gt; Damage at the start of your turn." \
  "&quot;Bitten, stepped on, or both?&quot; - the first question at the door"
building BallistaTower "Ballista Tower" 1 DamageOnPlay 4 "" SpiritTower \
  "When you play a creature in this lane, deal &lt;val1&gt; Damage to creature in opposing lane." \
  "The crew has hit the same windmill three times. The miller has moved."
building CastleMoat "Castle Moat" 1 CastleMoat 3 "" ShadowPyramid \
  "Opponent cannot play creatures that cost more than &lt;val1&gt; in opposing lane." \
  "Something lives in it. The cook throws it the leftovers and does not look."
building TrainingYard "Training Yard" 1 TrainingYard 1 "" StoneHenge \
  "Floop ability of creature in this lane costs &lt;val1&gt; less Magic Point." \
  "The straw dummies are replaced every morning. The raptors think it is breakfast."
building RansomOffice "Ransom Office" 1 RansomOffice "" "" Tomb \
  "When your creature in this lane is destroyed, return it to your hand and discard this Building." \
  "Knights are priced by rank. Their dinosaurs are priced by weight."
building RoyalStables "Royal Stables" 2 MountedBonusOnPlay 3 4 ComfyCave \
  "When you play a Mounted creature in this lane, it gains +&lt;val1&gt; Attack and +&lt;val2&gt; Defense." \
  "The king&apos;s horse shares a wall with a carnotaurus and has not slept since spring."
building BeaconTower "Beacon Tower" 2 AvengeLane 3 "" ObeliskOfVengeance \
  "When your creature in this lane is destroyed, adjacent creatures gain +&lt;val1&gt; Attack." \
  "The last keeper lit it for his birthday. Two armies came, and one of them stayed for cake."
building MercenaryCamp "Mercenary Camp" 2 NationBonusOnPlay 2 "" ElfTeepee \
  "When you play a creature in this lane, it gains +&lt;val1&gt; Attack and +&lt;val1&gt; Defense for each nation among your creatures." \
  "Eight nations share one cooking pot. The fights are never about the war."
building TaxOffice "Tax Office" 3 MagicOnTurn 1 "" SiloOfTruth \
  "Gain &lt;val1&gt; Magic Point at the start of your turn." \
  "The clerk counts a stegosaurus as one animal, eleven plates and a roof."
building GreatInfirmary "Great Infirmary" 3 HealAllOnTurn 3 "" RedParthenon \
  "All your creatures heal &lt;val1&gt; Damage at the start of your turn." \
  "Soldiers on the left, raptors on the right, and a very long table between them."
building Colosseum "Colosseum" 4 Colosseum "" "" RedDome \
  "Attacks of creatures in this lane and opposing lane deal double Damage." \
  "The front rows are cheaper. The reason is printed on the back of the ticket."

NATION=Plains
building GuardPost "Guard Post" 1 NeighborBonus 2 "" SpiritTower \
  "Creature in this lane and adjacent creatures gain +&lt;val1&gt; Defense." \
  "&quot;Quiet night. Something ate the ladder.&quot; - Iron Dominion guard log"
building Gatehouse "Gatehouse" 2 Gatehouse "" "" RedCastle \
  "Creature in this lane counts twice for Shield Wall." \
  "&quot;Gate opened: 1. Gate closed: 1. Fingers lost: 0.&quot; - Iron Dominion gate report"
building SiegeWorkshop "Siege Workshop" 3 DamageOnTurn 3 "" SchoolHouse \
  "Deal &lt;val1&gt; Damage to creature in opposing lane at the start of your turn." \
  "&quot;Test shots are to be aimed away from the kitchen.&quot; - notice on the workshop door"
building GreatKeep "The Great Keep" 4 SideBonus 5 "" BlueCastle \
  "All your creatures gain +&lt;val1&gt; Defense." \
  "It has been under siege for so long that the enemy camp now has a school."

NATION=Emerald
building HuntersBlind "Hunter&apos;s Blind" 2 HuntersBlind "" "" CaveOfSolitude \
  "Each attack of creature in this lane counts as its first." \
  "A tax collector ate his lunch against it and never knew nine archers were inside."
building PoisonGarden "Poison Garden" 3 PoisonOnTurn 3 "" ComfyCave \
  "Creature in opposing lane gets POISON &lt;val1&gt; at the start of your turn." \
  "The gardener has nine fingers and labels everything now."

NATION=Sand
building Caravanserai "Caravanserai" 2 Caravanserai 1 "" SandCastle \
  "Your Caravan gives &lt;val1&gt; more Magic Point each turn." \
  "A bed costs two coins. A bed far from the carnotaurs costs nine."
building GrandBazaar "Grand Bazaar" 3 DrawOnTurn 1 "" SandPyramid \
  "Draw &lt;val1&gt; card at the start of your turn." \
  "A man came in for a lamp and left with a stegosaurus and no lamp."

NATION=Swamp
building TidyGraveyard "Tidy Graveyard" 1 DEFPerFallen 1 "" Tomb \
  "Creature in this lane gains +&lt;val1&gt; Defense for each creature in your Discard Pile." \
  "The residents do the weeding themselves, usually after dark."
building OpenCrypt "Open Crypt" 2 ReturnOtherOnDeath "" "" GhostCastle \
  "When your creature in this lane is destroyed, another random one returns from your Discard Pile to your hand." \
  "Visitors are asked to knock, so that the residents have time to dress."
building RoyalTomb "Royal Tomb" 4 RaiseOnTurn "" "" ShadowPyramid \
  "If this lane is empty, put a random creature from your Discard Pile into it with 1 Defense each turn." \
  "Eleven kings are buried here. Nine of them still attend meetings."

NATION=Frostfang
building FightingPit "Fighting Pit" 1 FightOnPlay 2 3 StoneHenge \
  "When you play a creature in this lane, deal &lt;val1&gt; Damage to it. It gains +&lt;val2&gt; Attack." \
  "The loser buys the drinks. The winner carries the loser to them."
building MeadHall "Mead Hall" 2 MeadHall 3 "" CandyIgloo \
  "Creature in this lane takes &lt;val1&gt; less Damage while damaged." \
  "Everyone here has killed a mammoth. By midnight it is the same mammoth."

NATION=Sapphire
building FishMarket "Fish Market" 1 MagicOnVictory 2 "" PuffyCastle \
  "When your creature in this lane destroys a creature, gain &lt;val1&gt; Magic Points next turn." \
  "Half the stalls sell fish. The other half sell what the fish were wrapped around."
building SmugglersCove "Smuggler&apos;s Cove" 2 SmugglersCove "" "" CaveOfSolitude \
  "When your creature in this lane damages the opposing Hero, draw 1 card." \
  "The customs officer found it once. He runs the bar there now."
building CannonFort "Cannon Fort" 3 DamagePerCardOnTurn 1 "" NicelandsTower \
  "Deal &lt;val1&gt; Damage to creature in opposing lane for each card in your hand at the start of your turn." \
  "They ran out of cannonballs in spring. The cutlery lasted until autumn."

NATION=Corn
building MountainDojo "Mountain Dojo" 2 FloopAgain "" "" Pyramidia \
  "Creature in this lane can use its Floop ability twice each turn." \
  "The door is always open. Two students are still paying for it."
building HallOfMasters "Hall of Masters" 3 BonusOnAnyFloop 1 "" SunPyramid \
  "Creature in this lane gains +&lt;val1&gt; Attack and +&lt;val1&gt; Defense each time one of your creatures uses a Floop ability." \
  "Forty masters teach here. They have been bowing each other through the door since noon."
building ThousandSteps "Palace of a Thousand Steps" 4 SidePalace 1 "" RedParthenon \
  "Floop abilities of all your creatures cost &lt;val1&gt; less Magic Point." \
  "A messenger set out from the gate with urgent news. He is expected on Thursday."

NATION=Cotton
building KiteTower "Kite Tower" 1 DrawOnPlay "" "" Windmill_Ghost \
  "When you play a creature in this lane, draw 1 card." \
  "The scouts write their reports in the air, so the handwriting is terrible."
building LaunchTower "Launch Tower" 2 LaunchTower 2 "" SiloOfTruth \
  "Bombing Run of creature in this lane deals &lt;val1&gt; more Damage." \
  "New pilots are told not to look down until they have left the tower."
building BombFactory "Bomb Factory" 3 HeroDamageOnTurn 2 "" Autoplucker \
  "Deal &lt;val1&gt; Damage to the opposing Hero at the start of your turn." \
  "The roof is made of cloth, because it was cheaper to replace."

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
