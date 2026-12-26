#!/usr/bin/env bash
# Our own spells: seventeen for any army and nineteen that need a lane of their nation's land. They replace the original
# ones (CardSwap.cs), whose rows stay in the file, but the game no longer loads them. There are no gold spells.
# What they do: OwnSpell.cs, AnyArmySpells.cs, NationSpells.cs; each effect is named after its card. How to write text
# and flavor: docs/card-text.md. Pictures are borrowed until there is art. Rarity is the cost: rewards treat 3 as
# uncommon and 4 as rare, and 5 gets the game's big entrance.
# Safe to run repeatedly. Usage: 024-spells.sh <project-dir>
set -euo pipefail
BP="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints"
CARDS="$BP/db_Spells.json"
SHOWS="$BP/db_FloopActions.json"
NAMES="$1/Assets/Resources/languages/EN_Names.bytes"
ROWS="$(mktemp)"; WORDS="$(mktemp)"; ACTS="$(mktemp)"
PRICES=(0 100 500 5000 25000 25000)

# spell <Id> <name> <cost> <val1> <val2> <borrowed look> <what it looks like: db_FloopActions.json> <text> <flavor>
spell() {
  local key="SPELL_NC7_${1^^}"
  printf '<entry name="!!NAME_%s">%s</entry>\n<entry name="!!TEXT_%s">%s</entry>\n<entry name="!!FLAVOR_%s">%s</entry>\n' "$key" "$2" "$key" "$8" "$key" "$9" >> "$WORDS"
  printf '\t{"ID":"Spell_NC7_%s","Name":"!!NAME_%s","IconAtlas":"?","SpriteName":"Spell_%s","FrameAtlas":"","FrameSpriteName":"","Faction":"%s","ScriptName":"%s","VizOverride":"%s","Particles":"?","CanFuse":"True","BaseSalePrice":"%s","Rarity":"%s","Quality":"Standard","Cost":"%s","val1":"%s","val2":"%s","Desc":"!!TEXT_%s"},\n' \
    "$1" "$key" "$6" "$NATION" "$1" "$7" "${PRICES[$3]}" "$3" "$3" "$4" "$5" "$key" >> "$ROWS"
}

# show <Id> <animation of a creature that is hit> <animation of a building> <seconds until it happens> <effect> <seconds afterwards>
show() {
  printf '\t{"FloopActionID":"NC7_%s","TextDisplay":"","TrailFX":"","ImpactFX":"","OwnerCreatureAnim":"%s","TargetCreatureAnim":"%s","OwnerBuildingAnim":"%s","TargetBuildingAnim":"%s","TargetCreatureAnimDelay":"0","DelayAfterAnimation":"%s","SpawnFX":"%s","SpawnFXOwner":"%s","SpawnFXNeutral":"","SpawnFXATK":"","SpawnFXDEF":"","SpawnFXMagic":"","SpawnFXCost":"","SpawnFXBanner":"","SpawnFXCard":"","SpawnFXEnemyStatus":"","PersistFX":"","ContextFX":"","FloopCameraDelay":"%s","CameraOffsetX":"","CameraOffsetY":"","CameraTargetOffsetY":""},\n' \
    "$1" "$2" "$2" "$3" "$3" "$4" "$5" "$5" "$6" >> "$ACTS"
}
show Fire     Hammer ""    0.8 FX_Battle_Spell_Volcano_Damage         1
show Arrows   Hammer ""    0.8 FX_Battle_Spell_ClairvoyantDaggerStorm 1.6
show Strike   Hammer ""    0.8 FX_Battle_Spell_BoneWand               1
show TearDown ""     Derez 0.8 FX_Battle_Spell_Volcano_Damage         1.6

NATION=Universal
spell ForcedMarch "Forced March" 1 "" "" WitchWay ReturnCreature \
  "Move one of your creatures to an adjacent empty lane." \
  "Nobody slept last night, and the bridge is still an hour away."
spell Retreat "Retreat" 1 "" "" PortalToNowhere ReturnCreature \
  "Return one of your creatures to your hand." \
  "The captain who ran away that day won the war ten years later."
spell SellTheSilver "Sell the Silver" 1 4 "" TaxReduction ActionPointCreatures \
  "Discard your hand. Gain &lt;val1&gt; Magic Points." \
  "&quot;We can eat from wooden plates.&quot; - the queen, to her treasurer"
spell EarlyRetirement "Early Retirement" 1 4 "" ToiletOfDoom NC7_Strike \
  "Destroy one of your creatures. Gain &lt;val1&gt; Magic Points." \
  "You get a small pension, a warm handshake and a very short speech."
spell BoilingOil "Boiling Oil" 1 4 "" SkullJuice NC7_Fire \
  "Deal &lt;val1&gt; Damage to any opposing creature." \
  "The cooks are in charge of it, because they own the biggest pots."
spell ArrowStorm "Arrow Storm" 2 2 "" ClairvoyantDaggerstorm NC7_Arrows \
  "Deal &lt;val1&gt; Damage to all opposing creatures." \
  "First you hear it, and then the sky over the field turns dark."
spell KingsSurgeon "The King&apos;s Surgeon" 2 10 "" BloodTransfusion HealCreature \
  "Heal one of your creatures &lt;val1&gt; points." \
  "He has sewn the same knight back together four times this year."
spell SackOfBees "Sack of Bees" 2 "" "" Migraine Protection \
  "Choose an opposing creature. It cannot attack next turn." \
  "The hard part is finding somebody to carry it."
spell BorrowedArmor "Borrowed Armor" 2 "" "" KungFuManual SwapATKDEFSelf \
  "Swap the Attack and Defense of one of your creatures." \
  "It was made for a bigger knight, so do not turn around too quickly."
spell ChangeOfPlans "Change of Plans" 2 5 "" CrystalBall ShuffleAndDraw \
  "Shuffle your hand into your deck. Draw &lt;val1&gt; cards." \
  "&quot;Forget everything I told you this morning.&quot; - the general, over breakfast"
spell DiggingParty "Digging Party" 2 "" "" IncredibleEgg ReturnCard \
  "Return a Spell or Building from your Discard Pile to your hand." \
  "They went out for stones and came back with half of the old chapel."
spell BatteringRam "Battering Ram" 2 "" "" DoorOfStrength NC7_TearDown \
  "Destroy any opposing Building." \
  "It takes twelve people to lift it and one good swing to open a gate."
spell WarDrums "War Drums" 3 3 "" WizardRawk ATKBonusAll \
  "Your creatures gain +&lt;val1&gt; Attack this turn." \
  "You feel them in your chest before you hear them."
spell SmallMeteor "Small Meteor" 3 6 "" FallingStar NC7_Fire \
  "Deal &lt;val1&gt; Damage to all creatures, including yours." \
  "The astronomer called it small, but she was standing very far away."
spell CutTheBridge "Cut the Bridge" 4 "" "" Volcano BlockCardCreature \
  "Opponent cannot play creatures next turn." \
  "The last rider crossed at dawn, and they cut the ropes behind her."
spell DoubleRations "Double Rations" 4 "" "" PieStorm HealCreatures \
  "All your creatures can use their Floop abilities again this turn." \
  "Everyone eats twice tonight, because tomorrow they march."
spell KingsAssassin "The King&apos;s Assassin" 5 "" "" FieldOfNightmares NC7_Strike \
  "Destroy any opposing creature." \
  "The guards found the window open and every candle still burning."

NATION=Plains
spell RequisitionForm "Requisition Form" 1 "" "" ScrollOfFreshBreath ShuffleAndDraw \
  "Put a random Building from your deck into your hand." \
  "Please allow six weeks for your castle to arrive."
spell FormUp "Form Up" 2 2 "" PowerRing DEFBonus \
  "Your creatures take &lt;val1&gt; less Damage until your next turn." \
  "&quot;Shields together. Breathe. Here they come.&quot; - Iron Dominion sergeant"
spell EveryoneDigs "Everyone Digs" 3 4 "" PumaPaw DEFBonus \
  "Your creatures gain +&lt;val1&gt; Defense." \
  "Even the king took a shovel, and by morning the trench was done."

NATION=Emerald
spell PoisonedWell "Poisoned Well" 2 2 "" FountainOfForgiveness ReduceDEF \
  "All opposing creatures get POISON &lt;val1&gt;." \
  "The army drank at noon, and by evening it could not march."
spell BackIntoTheTrees "Back into the Trees" 2 "" "" ElfBlood ATKBonusAll \
  "Ambush works again on the next attack of all your Emerald creatures." \
  "The scouts were here a moment ago, and now there are only leaves."

NATION=Sand
spell CollectTheTolls "Collect the Tolls" 1 1 "" Ankh ActionPointCreatures \
  "Gain &lt;val1&gt; Magic Point for each of your creatures." \
  "&quot;Two coins for the road, and one for the view.&quot; - toll collector"
spell GenerousOffer "Generous Offer" 3 "" "" UltimateMagicHands ReturnOpponentCreature \
  "Return any opposing creature to its owner&apos;s hand." \
  "He came here to fight us, and he rode home with a chest of gold."

NATION=Swamp
spell WakeUpCall "Wake-up Call" 2 "" "" UnemptyCoffin ReturnCard \
  "Return a creature from your Discard Pile to your hand." \
  "&quot;Five more years, please.&quot; - voice from a coffin"
spell BlackCandle "Black Candle" 2 "" "" SpiritTorch NC7_Strike \
  "Destroy one of your creatures. Deal Damage equal to its Attack to any opposing creature." \
  "Every family in the valley keeps one and hopes never to light it."
spell OpenGraves "Night of the Open Graves" 5 "" "" BoneWand ReturnCard \
  "Put random creatures from your Discard Pile into your empty lanes with 1 Defense." \
  "In the morning, the cemetery gates had been opened from the inside."

NATION=Frostfang
spell SpicedMead "Spiced Mead" 2 2 3 BriefPower ATKBonusAll \
  "Deal &lt;val1&gt; Damage to all your creatures. They gain +&lt;val2&gt; Attack." \
  "It burns all the way down, and then you stop feeling the cold."
spell AxThrowingContest "Ax-Throwing Contest" 3 3 "" ToiletOfGloom AttackCreaturePlains \
  "Each of your damaged creatures deals &lt;val1&gt; Damage to creature in opposing lane." \
  "The winner gets a barrel of mead. The target gets a head start."

NATION=Sapphire
spell MessageInABottle "Message in a Bottle" 1 1 "" ScrollOfBadBreath DrawCardsSpell \
  "Draw &lt;val1&gt; card for each creature destroyed since your last turn." \
  "The ship went down in spring, and the captain&apos;s last letter arrived in autumn."
spell BoardingParty "Boarding Party" 2 "" "" UFOabduction RandomCard \
  "Take a random card from your opponent&apos;s hand." \
  "&quot;We are only here for the maps. And the silver.&quot; - Sapphire Armada officer"
spell Broadside "Broadside" 3 1 "" CerebralBloodstorm NC7_Fire \
  "Deal &lt;val1&gt; Damage to all opposing creatures for each card in your hand." \
  "Forty cannons fired at once, and the whole harbor woke up."

NATION=Corn
spell MastersLesson "Master&apos;s Lesson" 1 "" "" "Subliminal Strength" HealCreature \
  "One of your creatures can use its Floop ability again this turn." \
  "The master moved one of her fingers, and her sword never missed again."
spell PerfectMorning "Perfect Morning" 4 "" "" "ZaZo'sMagicSeeds" FlatFloopCost \
  "Floop abilities of your creatures cost 0 Magic Points this turn." \
  "The mist lifts off the rice fields, and every student is already awake."

NATION=Cotton
spell Tailwind "Tailwind" 1 3 "" PsychicTempest ReturnCreature \
  "Move one of your creatures to any empty lane. It gains +&lt;val1&gt; Attack this turn." \
  "With the wind behind you, the enemy camp is only an hour away."
spell DropEverything "Drop Everything" 3 2 "" BananaButt DamageHero \
  "Deal &lt;val1&gt; Damage to the opposing Hero for each of your creatures." \
  "The order was meant for the bombs. We also lost our lunch."

[ "$(grep -c . "$ROWS")" = 36 ] || { echo "patch 024 made $(grep -c . "$ROWS") rows" >&2; exit 1; }

# The borrowed picture says which sheet its icon is on and what flies over the board when it is cast.
awk 'function value(name) { match($0, "\"" name "\":\"[^\"]*\""); split(substr($0, RSTART, RLENGTH), bit, "\""); return bit[4] }
  !/"ID":/ { next }
  FNR == NR { if ($0 !~ /"ID":"Spell_(NC[0-9]|Gear|Mount)_/) { look = value("SpriteName"); sheet[look] = value("IconAtlas"); burst[look] = value("Particles") } next }
  { look = value("SpriteName"); if (!(look in burst)) { print "patch 024: no spell looks like " look > "/dev/stderr"; exit 1 }
    sub(/"IconAtlas":"\?"/, "\"IconAtlas\":\"" sheet[look] "\""); sub(/"Particles":"\?"/, "\"Particles\":\"" burst[look] "\""); print }
' "$CARDS" "$ROWS" > "$ROWS.done"
mv "$ROWS.done" "$ROWS"

sed -i '/name="!![A-Z]*_SPELL_NC7_/d' "$NAMES"
sed -i "$(($(grep -n '</entries>' "$NAMES" | cut -d: -f1) - 1))r $WORDS" "$NAMES"
sed -i '/"ID":"Spell_NC7_/d' "$CARDS"
sed -i "1r $ROWS" "$CARDS"
sed -i '/"FloopActionID":"NC7_/d' "$SHOWS"
sed -i "1r $ACTS" "$SHOWS"
rm -f "$ROWS" "$WORDS" "$ACTS"
[ "$(grep -c '"ID":"Spell_NC7_' "$CARDS")" = 36 ] && [ "$(grep -c 'name="!![A-Z]*_SPELL_NC7_' "$NAMES")" = 108 ] && [ "$(grep -c '"FloopActionID":"NC7_' "$SHOWS")" = 4 ] \
  || { echo "patch 024 failed on $1" >&2; exit 1; }
