#!/usr/bin/env bash
# Our own creatures for the other seven nations: twelve each for Pale, Ivory, Skybound and Jade, which replace the original
# creatures there (CardSwap.cs), and five more each for Emerald, Frostfang and Sapphire, which makes twelve there too.
# Every one also as a gold card with half as much Attack and Defense again, and so do the first seven of those three nations.
# The old rows stay in the file, because older patches look for them, but the game no longer loads them.
# Pictures and models are borrowed until there is art. How to write text and flavor: docs/card-text.md.
# Safe to run repeatedly. Usage: 020-nations.sh <project-dir>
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
  local cost="$4" floop="$7" effect="$8" visual="$9" value="${10}" second="${11}" look="${12}" mount="" key="CREATURE_NC4_${1^^}"
  case "$3" in mounted) mount='"Mount":"Rider",';; beast) mount='"Mount":"Beast",';; esac
  printf '<entry name="!!NAME_%s">%s</entry>\n<entry name="!!TEXT_%s">%s</entry>\n<entry name="!!FLAVOR_%s">%s</entry>\n' "$key" "$2" "$key" "${13}" "$key" "${14}" >> "$WORDS"
  row "Creature_NC4_$1" Standard "$5" "$6" "${PRICES[$4]}"
  row "Creature_GL_NC4_$1" Gold "$((($5 * 3 + 1) / 2))" "$((($6 * 3 + 1) / 2))" "${PRICES[$4]}0"
}

NATION=Swamp   # Pale Covenant
creature BonePicker         "Bone Picker"          foot  1  2  6 2 ReturnDiscardCard "" 0 "" GrayEyeBat \
  "Return a creature from your Discard Pile to your hand." \
  "He labels every bone he finds. Two knights still came back with each other&apos;s legs."
creature RestlessSquire     "Restless Squire"      foot  1  4  3 1 SacrificeForMP "" 3 "" SpikedMaceStump \
  "Destroy this creature and gain &lt;val1&gt; Magic Points this turn." \
  "He has died for the Covenant eleven times. He would like it to count toward his knighthood."
creature CandleBearer       "Candle Bearer"        foot  1  3  5 1 LowerATKOpponent "" 2 "" TeethLeaf \
  "Creature in opposing lane loses &lt;val1&gt; Attack." \
  "She lights a candle for each enemy soldier the night before. They can see them from their camp."
creature GraveKnight        "Grave Knight"         foot  2  6 11 2 ATKPerFallen ATKBonus 1 "" SnappyDresser \
  "Gain +&lt;val1&gt; Attack for each creature in your Discard Pile." \
  "He was buried with his sword. The family has asked for the sword back."
creature Mourner            "Mourner"              foot  2  3 13 2 MournAdjacent DEFBonus "" "" GreenMerman \
  "When an adjacent creature is destroyed next Battle Phase, return it to your hand." \
  "She cries at every funeral, then waits by the grave with dry clothes and a hot meal."
creature BoneRaptor         "Bone Raptor"          beast 2  8  9 2 DamageTarget "" 4 "" Herculeye \
  "Deal &lt;val1&gt; Damage to any opposing creature." \
  "It still hunts at dawn. Everything it eats falls out onto the grass."
creature CorpseStitcher     "Corpse Stitcher"      foot  3  6 18 2 StitchAdjacent SacrificeForMP "" "" ManWitch \
  "Destroy an adjacent creature and gain half its Attack and Defense." \
  "&quot;Whose arm is this?&quot; - Corpse Stitcher, to a full waiting room"
creature SkeletalTriceratops "Skeletal Triceratops" beast 3 11 16 3 DamageOpponentDiscardPile "" 3 2 TreeEvil \
  "Deal &lt;val1&gt; Damage to creature in opposing lane for every &lt;val2&gt; cards in your Discard Pile." \
  "The museum reported it stolen. The night guard says it left by itself."
creature LichAbbot          "Lich Abbot"           foot  4  9 24 3 RenewUndying HealSelf "" "" GhostlyTree \
  "Undying can save one more of your creatures this battle." \
  "He has held his own funeral four times. The choir knows all the songs by now."
creature SkeletalStegosaurus "Skeletal Stegosaurus" beast 4 15 17 4 DamageAll "" 3 "" DarkAngel \
  "Deal &lt;val1&gt; Damage to all opposing creatures." \
  "The gravediggers found one plate too many. It has walked in circles ever since."
creature BoneTyrant         "Bone Tyrant"          beast 5 22 22 4 DamageOpponentAndHero "" 5 "" PirateBear \
  "Deal &lt;val1&gt; Damage to creature in opposing lane and to the opposing Hero." \
  "Its rider fell off a hundred years ago. Nobody has dared to tell it."
creature ThePaleKing        "The Pale King"        foot  5 13 31 5 RaiseFallen HealSelf "" "" DrDeath \
  "Put a random creature from your Discard Pile into an adjacent empty lane with 1 Defense." \
  "His heirs have waited three hundred years for the throne. Most of them now work for him."

NATION=Sand    # Ivory Sultanate
creature WaterCarrier       "Water Carrier"        foot  1  2  6 2 MagicPerAlly GainActionPoints 1 "" BeachMum \
  "Gain &lt;val1&gt; Magic Point next turn for each Ivory creature you have." \
  "The first cup is free. By the third dune you will pay whatever he asks."
creature DuneScout          "Dune Scout"           foot  1  4  4 1 LowerDEFOpponent "" 2 "" SandEyeBat \
  "Creature in opposing lane loses &lt;val1&gt; Defense." \
  "He sold the invaders a map to the nearest well. It is a very good map of another desert."
creature TentGuard          "Tent Guard"           foot  1  3  6 1 DEFBonus "" 2 "" CactusBall \
  "Gain +&lt;val1&gt; Defense." \
  "He guards the carpets. The sultan&apos;s sons have a guard too, but a cheaper one."
creature OasisHealer        "Oasis Healer"         foot  2  3 13 3 HealAll "" 3 "" AngelOfVanilla \
  "Heal all your creatures &lt;val1&gt; points." \
  "She treats both armies and sends each of them the bill for the other."
creature TollCollector      "Toll Collector"       foot  2  6 11 2 TakeMagic LowerMP 1 "" MsMummy \
  "Opponent gets &lt;val1&gt; less Magic Point next turn. You get &lt;val1&gt; more." \
  "There is no bridge. There is only a man with a table who says there will be one."
creature SandstormCaller    "Sandstorm Caller"     foot  2  5 12 3 Protection "" "" "" SandSnake \
  "Creature in opposing lane cannot attack next Battle Phase." \
  "The enemy marched all day through her storm and made camp exactly where they had started."
creature HowdahArchers      "Howdah Archers"       mounted 3 9 19 3 DamageAllPerAlly DamageAll 1 "" MudAngel \
  "Deal &lt;val1&gt; Damage to all opposing creatures for each Ivory creature you have." \
  "Twelve archers ride on one brachiosaur. The one at the back has never seen the enemy."
creature CaravanMaster      "Caravan Master"       foot  3  7 20 1 SpendMagic ATKDEFBonus 1 2 SandJackal \
  "Spend all your Magic Points. This creature gains +&lt;val1&gt; Attack and +&lt;val2&gt; Defense for each." \
  "He lost nine camels to a hungry raptor. By evening he had sold it a tenth."
creature CarnotaurLancer    "Carnotaur Lancer"     mounted 4 18 17 3 LowerDEFTarget "" 6 "" SandKnight \
  "Any opposing creature loses &lt;val1&gt; Defense." \
  "His carnotaur wears more gold than he does. It cost more, too."
creature WalkingTower       "Walking Tower"        mounted 4 10 27 3 SelfAndAdjacentDEFBonus "" 5 "" Fummy \
  "This creature and adjacent creatures gain +&lt;val1&gt; Defense." \
  "The architect wanted a tower with a view. The brachiosaur wanted leaves. They walk where the leaves are."
creature BrachiosaurFortress "Brachiosaur Fortress" mounted 5 17 28 4 DamageAll "" 4 "" LostGolem \
  "Deal &lt;val1&gt; Damage to all opposing creatures." \
  "The fortress has a kitchen, a stable and forty beds. Everybody inside is seasick."
creature TheGoldenSultan    "The Golden Sultan"    foot  5 12 33 3 BonusPerMagic ATKDEFBonus 1 2 Pieclops \
  "Your Ivory creatures gain +&lt;val1&gt; Attack and +&lt;val1&gt; Defense for every &lt;val2&gt; Magic Points you have left." \
  "He bought the enemy&apos;s army before the battle. He let them march home so they could tell people."

NATION=Cotton  # Skybound Order
creature BombApprentice     "Bomb Apprentice"      foot  1  4  4 2 DamageHeroPerAlly DamageHero 1 "" Flufflapillar \
  "Deal &lt;val1&gt; Damage to the opposing Hero for each Skybound creature you have." \
  "Lesson one is lighting the fuse. Lesson two is remembering which hand is holding it."
creature CloudMedic         "Cloud Medic"          foot  1  2  6 1 HealTarget "" 3 "" BlueberryDjini \
  "Heal one of your creatures &lt;val1&gt; points." \
  "Most of her patients fell out of something. She asks how high before she asks where it hurts."
creature KiteScout          "Kite Scout"           foot  1  3  5 2 DrawCards "" 1 "" FairyShepard \
  "Draw &lt;val1&gt; card." \
  "&quot;I can see their camp. I can see my house. Please pull me down.&quot; - Kite Scout, first flight"
creature WingGunner         "Wing Gunner"          foot  2  7  9 2 DamageTarget "" 3 "" SnakeMint \
  "Deal &lt;val1&gt; Damage to any opposing creature." \
  "He has hit a moving wagon from the clouds. He was aiming at the bridge."
creature SmokeFlier         "Smoke Flier"          foot  2  5 12 1 EvadeSelf DEFBonus "" "" PapercutTiger \
  "Damage to this creature is halved until your next turn." \
  "Forty archers shot at the smoke. She was having lunch above it."
creature RopeRescuer        "Rope Rescuer"         foot  2  4 13 1 RecallAlly ReturnTargetToHand "" "" SnuggleTree \
  "Return another of your creatures to your hand." \
  "She has pulled sixty men off the field by the belt. Three of them were not wearing one."
creature DiveBomber         "Dive Bomber"          mounted 3 13 14 3 DiveStrike DamageTarget "" "" DogBoy \
  "Deal this creature&apos;s Attack as Damage to any opposing creature. This creature cannot attack this turn." \
  "The pteranodon closes its eyes on the way down. So does he."
creature PowderMaster       "Powder Master"        foot  3  8 18 2 DoubleBombs ATKBonusAll "" "" FuriousHen \
  "Your Bombing Runs deal double Damage next Battle Phase." \
  "He has worked with powder for twenty years and still has most of his fingers."
creature StormGlider        "Storm Glider"         mounted 4 15 19 3 DamageOpponentAdjacents "" 4 "" Fluffantry \
  "Deal &lt;val1&gt; Damage to creature in opposing lane and its adjacent creatures." \
  "He waits for thunderstorms to take off. The one time it was sunny, he stayed in bed."
creature AirshipGunner      "Airship Gunner"       foot  4 12 23 3 DamageOpponentAndHero "" 4 "" FarmerTom \
  "Deal &lt;val1&gt; Damage to creature in opposing lane and to the opposing Hero." \
  "The cannon weighs more than the airship. The captain throws out the furniture before every battle."
creature ThunderPteranodon  "Thunder Pteranodon"   mounted 5 19 23 4 DamageAllAndHero DamageOpponentAndHero 3 "" Lovebird \
  "Deal &lt;val1&gt; Damage to all opposing creatures and to the opposing Hero." \
  "Farmers take in the washing when it flies over. It has eaten two blankets and a tent."
creature WingCommander      "Wing Commander"       foot  5 13 32 4 ATKBonusAll "" 3 "" KingFluff \
  "All your creatures gain +&lt;val1&gt; Attack." \
  "She has not touched the ground in six years. Her boots are still new."

NATION=Corn    # Jade Dynasty. Discipline takes 1 off these Floop costs when the cards load.
creature RiceFieldGuard     "Rice Field Guard"     foot  1  3  5 2 ATKBonus "" 1 "" CornBall \
  "Gain +&lt;val1&gt; Attack." \
  "He practices one cut each morning until noon. The scarecrow is replaced every week."
creature TeaMaster          "Tea Master"           foot  1  1  7 2 HealAdjacent "" 2 "" CornWorm \
  "Heal adjacent creatures &lt;val1&gt; points." \
  "The battle could not begin until she had finished pouring. Both generals waited."
creature SwiftCourier       "Swift Courier"        mounted 1 4 3 3 DrawCards "" 1 "" Carecrow \
  "Draw &lt;val1&gt; card." \
  "The letter was urgent, so the ornithomimus ran all night. It said to come slowly."
creature RoninDuelist       "Ronin Duelist"        foot  2  9  9 3 Riposte DEFBonus "" "" HuskerKnight \
  "When creature in opposing lane attacks next Battle Phase, deal half this creature&apos;s Attack as Damage to it." \
  "He bowed first. The other man was still bowing when he lost his hat."
creature SwordStudent       "Sword Student"        foot  2  6 11 2 ATKBonusFloopTurn "" 2 "" CornWall \
  "Gain +&lt;val1&gt; Attack for each other Floop ability you used this turn." \
  "He was told to watch the others and learn. He has written down all their mistakes."
creature CalmMonk           "Calm Monk"            foot  2  3 14 3 LowerATKTarget "" 3 "" HuskerGiant \
  "Any opposing creature loses &lt;val1&gt; Attack." \
  "He sat down in front of the charging tyrannosaur. After an hour it sat down as well."
creature DojoMaster         "Dojo Master"          foot  3  6 20 2 ReadyAdjacent HealTarget "" "" PatchyThePumpkin \
  "An adjacent creature can use its Floop ability again this turn." \
  "&quot;Good. Now once more, without falling over.&quot; - Dojo Master, to a general"
creature GallimimusArcher   "Gallimimus Archer"    mounted 3 12 13 4 DamageTarget "" 5 "" CornRonin \
  "Deal &lt;val1&gt; Damage to any opposing creature." \
  "She shoots between two steps of the gallimimus. It took her nine years and four gallimimuses."
creature BladeDancer        "Blade Dancer"         foot  4 16 18 5 FocusATK ATKBonus "" "" GhostStalker \
  "Double this creature&apos;s Attack next Battle Phase." \
  "The audience clapped for an hour. The bodyguards sitting in the front row did not."
creature GlaiveRider        "Glaive Rider"         mounted 4 15 19 4 DamageOpponentLowerATK "" 4 4 MermaidYellow \
  "Deal &lt;val1&gt; Damage to creature in opposing lane. It loses &lt;val2&gt; Attack." \
  "She cuts the spear first and the soldier second. Most soldiers leave after the spear."
creature Grandmaster        "Grandmaster"          foot  5 12 33 4 BonusPerFloop ATKDEFBonus 1 "" CornLord \
  "Your Jade creatures gain +&lt;val1&gt; Attack and +&lt;val1&gt; Defense for each Floop ability you used this turn." \
  "He has forgotten more sword forms than anyone knows. He is trying to remember where he wrote them down."
creature JadeShogun         "Jade Shogun"          mounted 5 20 25 4 DamagePerFloop DamageTarget 3 "" LegionOfEarlings \
  "Deal &lt;val1&gt; Damage to any opposing creature for each Floop ability you used this turn." \
  "His army has never lost a battle. It has twice arrived late because of the tea."

NATION=Emerald
creature FernStalker        "Fern Stalker"         foot  1  4  4 1 AmbushAgain ATKBonus "" "" YellowGnome \
  "The next attack of this creature counts as its first." \
  "The patrol stopped to rest on a mossy log. The log took their bread and left."
creature HerbGatherer       "Herb Gatherer"        foot  1  2  6 1 HealAdjacent "" 2 "" LogKnight \
  "Heal adjacent creatures &lt;val1&gt; points." \
  "One leaf cures a fever and one leaf causes it. She lets the customer choose."
creature SnareSetter        "Snare Setter"         foot  2  6 11 2 LowerATKOpponent "" 3 "" SnowCorn \
  "Creature in opposing lane loses &lt;val1&gt; Attack." \
  "She has set four hundred snares in this wood. She walks home along the river."
creature VineAssassin       "Vine Assassin"        foot  4 14 19 3 Assassinate DamageTarget 8 "" VampCorn \
  "Destroy any opposing creature with &lt;val1&gt; or less Defense." \
  "The duke searched his bedroom twice before he went to sleep. He never searched the ivy."
creature MotheroftheWood    "Mother of the Wood"   mounted 5 15 28 3 AmbushAll ATKBonusAll "" "" TreeOfUgliness \
  "The next attack of each of your Emerald creatures counts as its first." \
  "The loggers were warned three times. The fourth time, the forest was on the other side of them."

NATION=Frostfang
creature IceFisher          "Ice Fisher"           foot  1  4  5 1 DamageOpponent "" 2 "" SnowCotton \
  "Deal &lt;val1&gt; Damage to creature in opposing lane." \
  "The fish was longer than his boat. He says he let it go because he felt sorry for it."
creature MeadBrewer         "Mead Brewer"          foot  1  2  7 1 HealTarget "" 3 "" SoftEyeling \
  "Heal one of your creatures &lt;val1&gt; points." \
  "Her mead closed a warrior&apos;s wound in one night. It also took the paint off his shield."
creature OathKeeper         "Oath Keeper"          foot  2  6 13 2 BloodOath ATKBonusAll 2 "" MusicMallard \
  "Deal 1 Damage to each of your creatures. They gain +&lt;val1&gt; Attack." \
  "Every warrior cut his palm and swore to win. Nobody could hold an oar the next day."
creature ScarredVeteran     "Scarred Veteran"      foot  3 11 16 2 DamageOpponentDamage "" "" "" WellDressedWolf \
  "Deal Damage to creature in opposing lane equal to the Damage on this creature." \
  "He has a story for every scar. The one about the bear takes three evenings."
creature StormJarl          "Storm Jarl"           mounted 5 18 24 3 ATKBonusDamaged ATKBonusAll 4 "" GhostBull \
  "Your damaged creatures gain +&lt;val1&gt; Attack." \
  "He sailed into the storm to shout at it. By his own account, the storm apologized."

NATION=Sapphire
creature DeckSwabber        "Deck Swabber"         foot  1  3  5 2 Barter DrawCards 2 "" GrapeSlimey \
  "Discard a random card from your hand, then draw &lt;val1&gt; cards." \
  "He threw the captain&apos;s maps overboard by mistake. The new ones he stole are better."
creature HarborLookout      "Harbor Lookout"       foot  1  4  5 1 DamageOpponent "" 2 "" GelatinousCubeBlue \
  "Deal &lt;val1&gt; Damage to creature in opposing lane." \
  "&quot;Ship on the left! No, my other left!&quot; - the night the lighthouse was moved"
creature BoardingOfficer    "Boarding Officer"     foot  3  9 17 2 StealATK LowerATKOpponent 3 "" SnowPlain \
  "Creature in opposing lane loses &lt;val1&gt; Attack. This creature gains as much." \
  "She walks onto the other ship first and asks for the swords. She already owns two hundred."
creature PressGangCaptain   "Press Gang Captain"   foot  4 12 22 3 RaidHand DrawCards "" "" DjiniGhost \
  "Opponent discards a random card. Draw 1 card." \
  "Forty men went into the tavern on Friday. Thirty-nine woke up at sea, and one is the cook."
creature LeviathanRider     "Leviathan Rider"      mounted 5 18 26 4 DamageOpponentCards "" 2 "" MadameSeota \
  "Deal &lt;val1&gt; Damage to creature in opposing lane for each card in your hand." \
  "Sailors swear the island was not there yesterday. It has a saddle on it."

[ "$(grep -c . "$ROWS")" = 126 ] || { echo "patch 020 made $(grep -c . "$ROWS") rows" >&2; exit 1; }

# The borrowed picture says which sheet its icon is on and what its model is called.
awk 'function value(name) { match($0, "\"" name "\":\"[^\"]*\""); split(substr($0, RSTART, RLENGTH), bit, "\""); return bit[4] }
  !/"ID":/ { next }
  FNR == NR { if ($0 !~ /_NC[0-9]?_/) { look = value("SpriteName"); sheet[look] = value("IconAtlas"); model[look] = value("ObjectName") } next }
  { look = value("SpriteName"); if (!(look in model)) { print "patch 020: no card looks like " look > "/dev/stderr"; exit 1 }
    sub(/"IconAtlas":"\?"/, "\"IconAtlas\":\"" sheet[look] "\""); sub(/"ObjectName":"\?"/, "\"ObjectName\":\"" model[look] "\""); print }
' "$CARDS" "$ROWS" > "$ROWS.done"
mv "$ROWS.done" "$ROWS"

sed -i '/name="!![A-Z]*_CREATURE_NC4_/d' "$NAMES"
sed -i "$(($(grep -n '</entries>' "$NAMES" | cut -d: -f1) - 1))r $WORDS" "$NAMES"

sed -i '/"ID":"Creature_\(GL_\)\{0,1\}NC4_/d; /"ID":"Creature_GL_NC2\{0,1\}_/d' "$CARDS"
# Gold versions of the cards from 003 and 016.
awk '/"ID":"Creature_NC2?_/ {
  sub(/"ID":"Creature_/, "&GL_"); sub(/"Quality":"Standard"/, "\"Quality\":\"Gold\"")
  for (i = split("ATK DEF BaseSalePrice", part, " "); i > 0; i--) {
    match($0, "\"" part[i] "\":\"[0-9]+\"")
    split(substr($0, RSTART, RLENGTH), bit, "\"")
    now = (part[i] == "BaseSalePrice") ? bit[4] * 10 : int((bit[4] * 3 + 1) / 2)
    $0 = substr($0, 1, RSTART - 1) "\"" part[i] "\":\"" now "\"" substr($0, RSTART + RLENGTH)
  }
  print
}' "$CARDS" >> "$ROWS"
sed -i "2r $ROWS" "$CARDS"
rm -f "$ROWS" "$WORDS"
[ "$(grep -c '"ID":"Creature_\(GL_\)\{0,1\}NC4_' "$CARDS")" = 126 ] && [ "$(grep -c '"ID":"Creature_GL_NC2\{0,1\}_' "$CARDS")" = 21 ] \
  && [ "$(grep -c 'name="!![A-Z]*_CREATURE_NC4_' "$NAMES")" = 189 ] || { echo "patch 020 failed on $CARDS" >&2; exit 1; }
