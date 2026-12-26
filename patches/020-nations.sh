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
  "He walks the field after the battle and collects everyone who can still be used."
creature RestlessSquire     "Restless Squire"      foot  1  4  3 1 SacrificeForMP "" 3 "" SpikedMaceStump \
  "Destroy this creature and gain &lt;val1&gt; Magic Points this turn." \
  "He has died for us eleven times. He would like a promotion."
creature CandleBearer       "Candle Bearer"        foot  1  3  5 1 LowerATKOpponent "" 2 "" TeethLeaf \
  "Creature in opposing lane loses &lt;val1&gt; Attack." \
  "She lights a candle for each enemy, then blows them out one by one."
creature GraveKnight        "Grave Knight"         foot  2  6 11 2 ATKPerFallen ATKBonus 1 "" SnappyDresser \
  "Gain +&lt;val1&gt; Attack for each creature in your Discard Pile." \
  "He was buried with his sword, because his king knew he would need it again."
creature Mourner            "Mourner"              foot  2  3 13 2 MournAdjacent DEFBonus "" "" GreenMerman \
  "When an adjacent creature is destroyed next Battle Phase, return it to your hand." \
  "&quot;Dry your eyes. He will be back by morning.&quot; - Mourner"
creature BoneRaptor         "Bone Raptor"          beast 2  8  9 2 DamageTarget "" 4 "" Herculeye \
  "Deal &lt;val1&gt; Damage to any opposing creature." \
  "It still hunts, though it has not been hungry for a hundred years."
creature CorpseStitcher     "Corpse Stitcher"      foot  3  6 18 2 StitchAdjacent SacrificeForMP "" "" ManWitch \
  "Destroy an adjacent creature and gain half its Attack and Defense." \
  "&quot;Whose arm is this?&quot; - Corpse Stitcher, to a full waiting room"
creature SkeletalTriceratops "Skeletal Triceratops" beast 3 11 16 3 DamageOpponentDiscardPile "" 3 2 TreeEvil \
  "Deal &lt;val1&gt; Damage to creature in opposing lane for every &lt;val2&gt; cards in your Discard Pile." \
  "Every grave we dig makes it stronger."
creature LichAbbot          "Lich Abbot"           foot  4  9 24 3 RenewUndying HealSelf "" "" GhostlyTree \
  "Undying can save one more of your creatures this battle." \
  "&quot;I have died four times. You get used to it.&quot; - Lich Abbot"
creature SkeletalStegosaurus "Skeletal Stegosaurus" beast 4 15 17 4 DamageAll "" 3 "" DarkAngel \
  "Deal &lt;val1&gt; Damage to all opposing creatures." \
  "The plates on its back rattle when it walks, and that is your only warning."
creature BoneTyrant         "Bone Tyrant"          beast 5 22 22 4 DamageOpponentAndHero "" 5 "" PirateBear \
  "Deal &lt;val1&gt; Damage to creature in opposing lane and to the opposing Hero." \
  "It died before the first king was born, and it still comes when the Covenant calls."
creature ThePaleKing        "The Pale King"        foot  5 13 31 5 RaiseFallen HealSelf "" "" DrDeath \
  "Put a random creature from your Discard Pile into an adjacent empty lane with 1 Defense." \
  "&quot;Get up. I did not give you permission to die.&quot; - The Pale King"

NATION=Sand    # Ivory Sultanate
creature WaterCarrier       "Water Carrier"        foot  1  2  6 2 MagicPerAlly GainActionPoints 1 "" BeachMum \
  "Gain &lt;val1&gt; Magic Point next turn for each Ivory creature you have." \
  "In the desert, the woman who carries the water walks in the middle of the army."
creature DuneScout          "Dune Scout"           foot  1  4  4 1 LowerDEFOpponent "" 2 "" SandEyeBat \
  "Creature in opposing lane loses &lt;val1&gt; Defense." \
  "&quot;The well is just over that hill.&quot; - Dune Scout, lying"
creature TentGuard          "Tent Guard"           foot  1  3  6 1 DEFBonus "" 2 "" CactusBall \
  "Gain +&lt;val1&gt; Defense." \
  "He has stood outside the sultan&apos;s tent through three sandstorms and never sat down."
creature OasisHealer        "Oasis Healer"         foot  2  3 13 3 HealAll "" 3 "" AngelOfVanilla \
  "Heal all your creatures &lt;val1&gt; points." \
  "There is shade here, and clean water, and nobody asks which side you fought for."
creature TollCollector      "Toll Collector"       foot  2  6 11 2 TakeMagic LowerMP 1 "" MsMummy \
  "Opponent gets &lt;val1&gt; less Magic Point next turn. You get &lt;val1&gt; more." \
  "Every road through the desert has a toll, and every toll pays for the army."
creature SandstormCaller    "Sandstorm Caller"     foot  2  5 12 3 Protection "" "" "" SandSnake \
  "Creature in opposing lane cannot attack next Battle Phase." \
  "The storm came out of a clear sky and did not stop for nine days."
creature HowdahArchers      "Howdah Archers"       mounted 3 9 19 3 DamageAllPerAlly DamageAll 1 "" MudAngel \
  "Deal &lt;val1&gt; Damage to all opposing creatures for each Ivory creature you have." \
  "From up there, twelve archers can cover the whole valley."
creature CaravanMaster      "Caravan Master"       foot  3  7 20 1 SpendMagic ATKDEFBonus 1 2 SandJackal \
  "Spend all your Magic Points. This creature gains +&lt;val1&gt; Attack and +&lt;val2&gt; Defense for each." \
  "&quot;Name your price. I have never met a man without one.&quot; - Caravan Master"
creature CarnotaurLancer    "Carnotaur Lancer"     mounted 4 18 17 3 LowerDEFTarget "" 6 "" SandKnight \
  "Any opposing creature loses &lt;val1&gt; Defense." \
  "The sultan paid him in gold, and he spent it all on armor for his dinosaur."
creature WalkingTower       "Walking Tower"        mounted 4 10 27 3 SelfAndAdjacentDEFBonus "" 5 "" Fummy \
  "This creature and adjacent creatures gain +&lt;val1&gt; Defense." \
  "The archers steer it by holding a branch in front of its head."
creature BrachiosaurFortress "Brachiosaur Fortress" mounted 5 17 28 4 DamageAll "" 4 "" LostGolem \
  "Deal &lt;val1&gt; Damage to all opposing creatures." \
  "Forty soldiers live on its back, and some of them were born there."
creature TheGoldenSultan    "The Golden Sultan"    foot  5 12 33 3 BonusPerMagic ATKDEFBonus 1 2 Pieclops \
  "Your Ivory creatures gain +&lt;val1&gt; Attack and +&lt;val1&gt; Defense for every &lt;val2&gt; Magic Points you have left." \
  "&quot;Why fight an army when you can buy it?&quot; - The Golden Sultan"

NATION=Cotton  # Skybound Order
creature BombApprentice     "Bomb Apprentice"      foot  1  4  4 2 DamageHeroPerAlly DamageHero 1 "" Flufflapillar \
  "Deal &lt;val1&gt; Damage to the opposing Hero for each Skybound creature you have." \
  "Light it, then let go. He keeps forgetting the second part."
creature CloudMedic         "Cloud Medic"          foot  1  2  6 1 HealTarget "" 3 "" BlueberryDjini \
  "Heal one of your creatures &lt;val1&gt; points." \
  "&quot;You fell a long way. Lie still.&quot; - Cloud Medic"
creature KiteScout          "Kite Scout"           foot  1  3  5 2 DrawCards "" 1 "" FairyShepard \
  "Draw &lt;val1&gt; card." \
  "&quot;I can see their camp. I can see my house. Please pull me down.&quot; - Kite Scout, first flight"
creature WingGunner         "Wing Gunner"          foot  2  7  9 2 DamageTarget "" 3 "" SnakeMint \
  "Deal &lt;val1&gt; Damage to any opposing creature." \
  "At that height the wind moves every shot, so he aims a little to the left."
creature SmokeFlier         "Smoke Flier"          foot  2  5 12 1 EvadeSelf DEFBonus "" "" PapercutTiger \
  "Damage to this creature is halved until your next turn." \
  "The archers filled the smoke with arrows, and she flew out the other side."
creature RopeRescuer        "Rope Rescuer"         foot  2  4 13 1 RecallAlly ReturnTargetToHand "" "" SnuggleTree \
  "Return another of your creatures to your hand." \
  "&quot;I have you. Don&apos;t look down.&quot; - Rope Rescuer"
creature DiveBomber         "Dive Bomber"          mounted 3 13 14 3 DiveStrike DamageTarget "" "" DogBoy \
  "Deal this creature&apos;s Attack as Damage to any opposing creature. This creature cannot attack this turn." \
  "The pilot lets go of the reins and trusts the pteranodon to pull up in time."
creature PowderMaster       "Powder Master"        foot  3  8 18 2 DoubleBombs ATKBonusAll "" "" FuriousHen \
  "Your Bombing Runs deal double Damage next Battle Phase." \
  "He has done this for twenty years and still has most of his fingers."
creature StormGlider        "Storm Glider"         mounted 4 15 19 3 DamageOpponentAdjacents "" 4 "" Fluffantry \
  "Deal &lt;val1&gt; Damage to creature in opposing lane and its adjacent creatures." \
  "When the thunder starts, the other fliers land and he takes off."
creature AirshipGunner      "Airship Gunner"       foot  4 12 23 3 DamageOpponentAndHero "" 4 "" FarmerTom \
  "Deal &lt;val1&gt; Damage to creature in opposing lane and to the opposing Hero." \
  "From the ground it looks like a cloud, until the first shot."
creature ThunderPteranodon  "Thunder Pteranodon"   mounted 5 19 23 4 DamageAllAndHero DamageOpponentAndHero 3 "" Lovebird \
  "Deal &lt;val1&gt; Damage to all opposing creatures and to the opposing Hero." \
  "The windows shake first. Then the sky goes dark."
creature WingCommander      "Wing Commander"       foot  5 13 32 4 ATKBonusAll "" 3 "" KingFluff \
  "All your creatures gain +&lt;val1&gt; Attack." \
  "&quot;Follow me down. Nobody pulls up before I do.&quot; - Wing Commander"

NATION=Corn    # Jade Dynasty. Discipline takes 1 off these Floop costs when the cards load.
creature RiceFieldGuard     "Rice Field Guard"     foot  1  3  5 2 ATKBonus "" 1 "" CornBall \
  "Gain +&lt;val1&gt; Attack." \
  "He was a farmer until the war marched through his field."
creature TeaMaster          "Tea Master"           foot  1  1  7 2 HealAdjacent "" 2 "" CornWorm \
  "Heal adjacent creatures &lt;val1&gt; points." \
  "&quot;Nobody fights until everyone has finished their tea.&quot; - Tea Master"
creature SwiftCourier       "Swift Courier"        mounted 1 4 3 3 DrawCards "" 1 "" Carecrow \
  "Draw &lt;val1&gt; card." \
  "He runs from the coast to the capital in two days and sleeps when he gets there."
creature RoninDuelist       "Ronin Duelist"        foot  2  9  9 3 Riposte DEFBonus "" "" HuskerKnight \
  "When creature in opposing lane attacks next Battle Phase, deal half this creature&apos;s Attack as Damage to it." \
  "&quot;Draw first. I will wait.&quot; - Ronin Duelist"
creature SwordStudent       "Sword Student"        foot  2  6 11 2 ATKBonusFloopTurn "" 2 "" CornWall \
  "Gain +&lt;val1&gt; Attack for each other Floop ability you used this turn." \
  "He watched the masters every morning for three years. Today he fights beside them."
creature CalmMonk           "Calm Monk"            foot  2  3 14 3 LowerATKTarget "" 3 "" HuskerGiant \
  "Any opposing creature loses &lt;val1&gt; Attack." \
  "He told the tyrannosaur to breathe slowly. It worked."
creature DojoMaster         "Dojo Master"          foot  3  6 20 2 ReadyAdjacent HealTarget "" "" PatchyThePumpkin \
  "An adjacent creature can use its Floop ability again this turn." \
  "&quot;Good. Now once more, without falling over.&quot; - Dojo Master, to a general"
creature GallimimusArcher   "Gallimimus Archer"    mounted 3 12 13 4 DamageTarget "" 5 "" CornRonin \
  "Deal &lt;val1&gt; Damage to any opposing creature." \
  "She shoots between steps, when all of the animal&apos;s feet are off the ground."
creature BladeDancer        "Blade Dancer"         foot  4 16 18 5 FocusATK ATKBonus "" "" GhostStalker \
  "Double this creature&apos;s Attack next Battle Phase." \
  "The dance has forty steps, and only the last one is an attack."
creature GlaiveRider        "Glaive Rider"         mounted 4 15 19 4 DamageOpponentLowerATK "" 4 4 MermaidYellow \
  "Deal &lt;val1&gt; Damage to creature in opposing lane. It loses &lt;val2&gt; Attack." \
  "Her first cut breaks the spear, and her second is for the man holding it."
creature Grandmaster        "Grandmaster"          foot  5 12 33 4 BonusPerFloop ATKDEFBonus 1 "" CornLord \
  "Your Jade creatures gain +&lt;val1&gt; Attack and +&lt;val1&gt; Defense for each Floop ability you used this turn." \
  "He taught his students everything he knows, except one move."
creature JadeShogun         "Jade Shogun"          mounted 5 20 25 4 DamagePerFloop DamageTarget 3 "" LegionOfEarlings \
  "Deal &lt;val1&gt; Damage to any opposing creature for each Floop ability you used this turn." \
  "&quot;We bow before the battle, and we finish it before dark.&quot; - Jade Shogun"

NATION=Emerald
creature FernStalker        "Fern Stalker"         foot  1  4  4 1 AmbushAgain ATKBonus "" "" YellowGnome \
  "Ambush works again on this creature&apos;s next attack." \
  "The patrol sat down on a mossy log. The log stood up."
creature HerbGatherer       "Herb Gatherer"        foot  1  2  6 1 HealAdjacent "" 2 "" LogKnight \
  "Heal adjacent creatures &lt;val1&gt; points." \
  "The leaves that heal grow right beside the ones that kill, so she never hurries."
creature SnareSetter        "Snare Setter"         foot  2  6 11 2 LowerATKOpponent "" 3 "" SnowCorn \
  "Creature in opposing lane loses &lt;val1&gt; Attack." \
  "She sets her traps at dusk and comes back in the morning to see who is in them."
creature VineAssassin       "Vine Assassin"        foot  4 14 19 3 Assassinate DamageTarget 8 "" VampCorn \
  "Destroy any opposing creature with &lt;val1&gt; or less Defense." \
  "The guards found the window open and one green leaf on the pillow."
creature MotheroftheWood    "Mother of the Wood"   mounted 5 15 28 3 AmbushAll ATKBonusAll "" "" TreeOfUgliness \
  "Ambush works again on the next attack of all your Emerald creatures." \
  "&quot;You came here with axes. The forest noticed.&quot; - Mother of the Wood"

NATION=Frostfang
creature IceFisher          "Ice Fisher"           foot  1  4  5 1 DamageOpponent "" 2 "" SnowCotton \
  "Deal &lt;val1&gt; Damage to creature in opposing lane." \
  "&quot;It was this big!&quot; - Ice Fisher, every evening"
creature MeadBrewer         "Mead Brewer"          foot  1  2  7 1 HealTarget "" 3 "" SoftEyeling \
  "Heal one of your creatures &lt;val1&gt; points." \
  "It cures wounds, colds and common sense."
creature OathKeeper         "Oath Keeper"          foot  2  6 13 2 BloodOath ATKBonusAll 2 "" MusicMallard \
  "Deal 1 Damage to each of your creatures. They gain +&lt;val1&gt; Attack." \
  "Every scar on his hand is a promise he has kept."
creature ScarredVeteran     "Scarred Veteran"      foot  3 11 16 2 DamageOpponentDamage "" "" "" WellDressedWolf \
  "Deal Damage to creature in opposing lane equal to the Damage on this creature." \
  "&quot;This one was a bear. This one was a king.&quot; - Scarred Veteran"
creature StormJarl          "Storm Jarl"           mounted 5 18 24 3 ATKBonusDamaged ATKBonusAll 4 "" GhostBull \
  "Your damaged creatures gain +&lt;val1&gt; Attack." \
  "He sailed out into the storm, and it followed him home."

NATION=Sapphire
creature DeckSwabber        "Deck Swabber"         foot  1  3  5 2 Barter DrawCards 2 "" GrapeSlimey \
  "Discard a random card from your hand, then draw &lt;val1&gt; cards." \
  "He cleaned the whole ship. He also threw the maps into the sea."
creature HarborLookout      "Harbor Lookout"       foot  1  4  5 1 DamageOpponent "" 2 "" GelatinousCubeBlue \
  "Deal &lt;val1&gt; Damage to creature in opposing lane." \
  "&quot;Three ships, no flags. Ring the bell.&quot; - Harbor Lookout"
creature BoardingOfficer    "Boarding Officer"     foot  3  9 17 2 StealATK LowerATKOpponent 3 "" SnowPlain \
  "Creature in opposing lane loses &lt;val1&gt; Attack. This creature gains the same amount." \
  "&quot;Swords on the deck, please. This is our ship now.&quot; - Boarding Officer"
creature PressGangCaptain   "Press Gang Captain"   foot  4 12 22 3 RaidHand DrawCards "" "" DjiniGhost \
  "Opponent discards a random card. Draw 1 card." \
  "You went to the tavern for one drink. Welcome to the navy."
creature LeviathanRider     "Leviathan Rider"      mounted 5 18 26 4 DamageOpponentCards "" 2 "" MadameSeota \
  "Deal &lt;val1&gt; Damage to creature in opposing lane for each card in your hand." \
  "Sailors who see its back above the water often take it for an island."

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
