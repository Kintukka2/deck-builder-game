#!/usr/bin/env bash
# Stage 3 (data): first cards for the three new nations, a test enemy deck, and quest 2 uses it.
# Cards are clones of existing creatures (same stats, effects and art) with new names.
# Safe to run repeatedly. Usage: 003-new-nation-cards.sh <project-dir>
set -euo pipefail
DEST="${1:?usage: $0 <project-dir>}"
BP="$DEST/Assets/StreamingAssets/Blueprints"
NAMES="$DEST/Assets/Resources/languages/EN_Names.bytes"

if ! grep -q '"ID":"Creature_NC_EmeraldScout"' "$BP/db_Creatures.json"; then
  rows="$(mktemp)"
  cat > "$rows" <<'ROWS'
	{"ID":"Creature_NC_EmeraldScout","Name":"!!CREATURE_NAME_NC_EMERALDSCOUT","ShortHandName":"!!CREATURE_SHORTNAME_NC_EMERALDSCOUT","IconAtlas":"CardArtAtlas","SpriteName":"Creature_BurningBush","FrameAtlas":"","FrameSpriteName":"","ObjectName":"BurningBush","AudioName":"BurningBush","Faction":"Emerald","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"10","Rarity":"1","Quality":"Standard","Cost":"1","ATK":"5","DEF":"1","ScriptName":"ATKPenaltySacrifice","VizOverride":"","FloopCost":"1","val1":"3","val2":"","Desc":"!!CREATURE_BURNINGBUSH"},
	{"ID":"Creature_NC_TreetopArcher","Name":"!!CREATURE_NAME_NC_TREETOPARCHER","ShortHandName":"!!CREATURE_SHORTNAME_NC_TREETOPARCHER","IconAtlas":"CardArtAtlas","SpriteName":"Creature_ArcherDan","FrameAtlas":"","FrameSpriteName":"","ObjectName":"ArcherDan","AudioName":"ArcherDan","Faction":"Emerald","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"100","Rarity":"2","Quality":"Standard","Cost":"2","ATK":"12","DEF":"6","ScriptName":"LowerATKTarget","VizOverride":"","FloopCost":"2","val1":"4","val2":"","Desc":"!!CREATURE_ARCHERDAN"},
	{"ID":"Creature_NC_RaptorFlanker","Name":"!!CREATURE_NAME_NC_RAPTORFLANKER","ShortHandName":"!!CREATURE_SHORTNAME_NC_RAPTORFLANKER","IconAtlas":"CardArtAtlas","SpriteName":"Creature_CornEyeBat","FrameAtlas":"","FrameSpriteName":"","ObjectName":"CornEyeBat","AudioName":"","Faction":"Emerald","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"5000","Rarity":"3","Quality":"Standard","Cost":"3","ATK":"4","DEF":"22","ScriptName":"LowerATKByATK","VizOverride":"","FloopCost":"2","val1":"","val2":"","Desc":"!!CREATURE_CORNEYEBAT"},
	{"ID":"Creature_NC_ShadeAgent","Name":"!!CREATURE_NAME_NC_SHADEAGENT","ShortHandName":"!!CREATURE_SHORTNAME_NC_SHADEAGENT","IconAtlas":"CardArtAtlas","SpriteName":"Creature_Cornataur","FrameAtlas":"","FrameSpriteName":"","ObjectName":"Cornataur","AudioName":"Generic_Horse","Faction":"Emerald","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"25000","Rarity":"4","Quality":"Standard","Cost":"4","ATK":"17","DEF":"19","ScriptName":"SelfAndAdjacentATKBonus","VizOverride":"","FloopCost":"3","val1":"5","val2":"","Desc":"!!CREATURE_CORNATAUR"},
	{"ID":"Creature_NC_WardenoftheGrove","Name":"!!CREATURE_NAME_NC_WARDENOFTHEGROVE","ShortHandName":"!!CREATURE_SHORTNAME_NC_WARDENOFTHEGROVE","IconAtlas":"CardArtAtlas","SpriteName":"Creature_CaptainTaco","FrameAtlas":"","FrameSpriteName":"","ObjectName":"CaptainTaco","AudioName":"","Faction":"Emerald","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"50000","Rarity":"5","Quality":"Standard","Cost":"5","ATK":"19","DEF":"26","ScriptName":"LowerATKOpponentCards","VizOverride":"","FloopCost":"1","val1":"1","val2":"","Desc":"!!CREATURE_CAPTAINTACO"},
	{"ID":"Creature_NC_CanopySentinel","Name":"!!CREATURE_NAME_NC_CANOPYSENTINEL","ShortHandName":"!!CREATURE_SHORTNAME_NC_CANOPYSENTINEL","IconAtlas":"CardArtAtlas","SpriteName":"Creature_CornDog","FrameAtlas":"","FrameSpriteName":"","ObjectName":"CornDog","AudioName":"Generic_Dog","Faction":"Emerald","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"100","Rarity":"2","Quality":"Standard","Cost":"2","ATK":"9","DEF":"11","ScriptName":"LandscapeATKBonus","VizOverride":"","FloopCost":"2","val1":"1","val2":"","Desc":"!!CREATURE_CORNDOG"},
	{"ID":"Creature_NC_FrostfangRaider","Name":"!!CREATURE_NAME_NC_FROSTFANGRAIDER","ShortHandName":"!!CREATURE_SHORTNAME_NC_FROSTFANGRAIDER","IconAtlas":"CardArtAtlas","SpriteName":"Creature_AngelHeart","FrameAtlas":"","FrameSpriteName":"","ObjectName":"AngelHeart","AudioName":"AngelHeart","Faction":"Frostfang","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"10","Rarity":"1","Quality":"Standard","Cost":"1","ATK":"1","DEF":"6","ScriptName":"HealTarget","VizOverride":"","FloopCost":"1","val1":"3","val2":"","Desc":"!!CREATURE_ANGELHEART"},
	{"ID":"Creature_NC_RimefeatherCharger","Name":"!!CREATURE_NAME_NC_RIMEFEATHERCHARGER","ShortHandName":"!!CREATURE_SHORTNAME_NC_RIMEFEATHERCHARGER","IconAtlas":"CardArtAtlas","SpriteName":"Creature_CottonEyeBat","FrameAtlas":"","FrameSpriteName":"","ObjectName":"CottonEyeBat","AudioName":"CottonEyeBat","Faction":"Frostfang","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"100","Rarity":"2","Quality":"Standard","Cost":"2","ATK":"7","DEF":"10","ScriptName":"HealTargetCards","VizOverride":"","FloopCost":"3","val1":"3","val2":"","Desc":"!!CREATURE_COTTONEYEBAT"},
	{"ID":"Creature_NC_LonghouseBerserker","Name":"!!CREATURE_NAME_NC_LONGHOUSEBERSERKER","ShortHandName":"!!CREATURE_SHORTNAME_NC_LONGHOUSEBERSERKER","IconAtlas":"CardArtAtlas02","SpriteName":"Creature_BadRose","FrameAtlas":"","FrameSpriteName":"","ObjectName":"BadRose","AudioName":"","Faction":"Frostfang","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"25000","Rarity":"3","Quality":"Standard","Cost":"3","ATK":"16","DEF":"15","ScriptName":"ReturnHandsDrawCardsAddMP","VizOverride":"","FloopCost":"6","val1":"2","val2":"2","Desc":"!!CREATURE_BADROSE"},
	{"ID":"Creature_NC_WoollyRhinoGuard","Name":"!!CREATURE_NAME_NC_WOOLLYRHINOGUARD","ShortHandName":"!!CREATURE_SHORTNAME_NC_WOOLLYRHINOGUARD","IconAtlas":"CardArtAtlas02","SpriteName":"Creature_DrStuffenstein","FrameAtlas":"","FrameSpriteName":"","ObjectName":"DrStuffenstein","AudioName":"","Faction":"Frostfang","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"25000","Rarity":"4","Quality":"Standard","Cost":"4","ATK":"15","DEF":"22","ScriptName":"HealTargetBuildings","VizOverride":"","FloopCost":"2","val1":"5","val2":"","Desc":"!!CREATURE_DRSTUFFENSTEIN"},
	{"ID":"Creature_NC_GlacierWarchief","Name":"!!CREATURE_NAME_NC_GLACIERWARCHIEF","ShortHandName":"!!CREATURE_SHORTNAME_NC_GLACIERWARCHIEF","IconAtlas":"CardArtAtlas02","SpriteName":"Creature_Cottonpult","FrameAtlas":"","FrameSpriteName":"","ObjectName":"Cottonpult","AudioName":"","Faction":"Frostfang","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"50000","Rarity":"5","Quality":"Standard","Cost":"5","ATK":"25","DEF":"20","ScriptName":"DamageOpponentHealSelf","VizOverride":"","FloopCost":"1","val1":"7","val2":"7","Desc":"!!CREATURE_COTTONPULT"},
	{"ID":"Creature_NC_SkaldoftheNorth","Name":"!!CREATURE_NAME_NC_SKALDOFTHENORTH","ShortHandName":"!!CREATURE_SHORTNAME_NC_SKALDOFTHENORTH","IconAtlas":"CardArtAtlas","SpriteName":"Creature_FatGoat","FrameAtlas":"","FrameSpriteName":"","ObjectName":"FatGoat","AudioName":"","Faction":"Frostfang","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"100","Rarity":"2","Quality":"Standard","Cost":"2","ATK":"5","DEF":"14","ScriptName":"HealAdjacent","VizOverride":"","FloopCost":"2","val1":"4","val2":"","Desc":"!!CREATURE_FATGOAT"},
	{"ID":"Creature_NC_SapphireMarine","Name":"!!CREATURE_NAME_NC_SAPPHIREMARINE","ShortHandName":"!!CREATURE_SHORTNAME_NC_SAPPHIREMARINE","IconAtlas":"CardArtAtlas","SpriteName":"Creature_AngelEye","FrameAtlas":"","FrameSpriteName":"","ObjectName":"AngelEye","AudioName":"AngelEye","Faction":"Sapphire","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"10","Rarity":"1","Quality":"Standard","Cost":"1","ATK":"1","DEF":"7","ScriptName":"DrawCards","VizOverride":"","FloopCost":"2","val1":"1","val2":"","Desc":"!!CREATURE_ANGELEYE"},
	{"ID":"Creature_NC_SpinosaurReaver","Name":"!!CREATURE_NAME_NC_SPINOSAURREAVER","ShortHandName":"!!CREATURE_SHORTNAME_NC_SPINOSAURREAVER","IconAtlas":"CardArtAtlas","SpriteName":"Creature_AncientScholar","FrameAtlas":"","FrameSpriteName":"","ObjectName":"AncientScholar","AudioName":"Generic_Scholar","Faction":"Sapphire","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"100","Rarity":"2","Quality":"Standard","Cost":"2","ATK":"3","DEF":"13","ScriptName":"ReturnDiscardCard","VizOverride":"","FloopCost":"3","val1":"0","val2":"","Desc":"!!CREATURE_ANCIENTSCHOLAR"},
	{"ID":"Creature_NC_TideCaptain","Name":"!!CREATURE_NAME_NC_TIDECAPTAIN","ShortHandName":"!!CREATURE_SHORTNAME_NC_TIDECAPTAIN","IconAtlas":"CardArtAtlas","SpriteName":"Creature_CowGhost","FrameAtlas":"","FrameSpriteName":"","ObjectName":"GhostCow","AudioName":"","Faction":"Sapphire","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"5000","Rarity":"3","Quality":"Standard","Cost":"3","ATK":"10","DEF":"15","ScriptName":"ResetSelf","VizOverride":"","FloopCost":"3","val1":"","val2":"","Desc":"!!CREATURE_COWGHOST"},
	{"ID":"Creature_NC_ArmadaGunner","Name":"!!CREATURE_NAME_NC_ARMADAGUNNER","ShortHandName":"!!CREATURE_SHORTNAME_NC_ARMADAGUNNER","IconAtlas":"CardArtAtlas","SpriteName":"Creature_DragonFoot","FrameAtlas":"","FrameSpriteName":"","ObjectName":"DragonFoot","AudioName":"Generic_Foot","Faction":"Sapphire","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"25000","Rarity":"4","Quality":"Standard","Cost":"4","ATK":"5","DEF":"32","ScriptName":"DestroyOpponentBuilding","VizOverride":"","FloopCost":"2","val1":"","val2":"","Desc":"!!CREATURE_DRAGONFOOT"},
	{"ID":"Creature_NC_AdmiraloftheDeep","Name":"!!CREATURE_NAME_NC_ADMIRALOFTHEDEEP","ShortHandName":"!!CREATURE_SHORTNAME_NC_ADMIRALOFTHEDEEP","IconAtlas":"CardArtAtlas","SpriteName":"Creature_DiamondDan","FrameAtlas":"","FrameSpriteName":"","ObjectName":"DiamondDan","AudioName":"","Faction":"Sapphire","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"50000","Rarity":"5","Quality":"Standard","Cost":"5","ATK":"1","DEF":"47","ScriptName":"SacrificeForMP","VizOverride":"","FloopCost":"1","val1":"6","val2":"","Desc":"!!CREATURE_DIAMONDDAN"},
	{"ID":"Creature_NC_MarshRanger","Name":"!!CREATURE_NAME_NC_MARSHRANGER","ShortHandName":"!!CREATURE_SHORTNAME_NC_MARSHRANGER","IconAtlas":"CardArtAtlas","SpriteName":"Creature_Axey","FrameAtlas":"","FrameSpriteName":"","ObjectName":"Axey","AudioName":"Axey","Faction":"Sapphire","AbilityType":"FLOOP","CanFuse":"True","BaseSalePrice":"100","Rarity":"2","Quality":"Standard","Cost":"2","ATK":"13","DEF":"5","ScriptName":"ReturnOppnentToHand","VizOverride":"","FloopCost":"1","val1":"1","val2":"","Desc":"!!CREATURE_AXEY"},
ROWS
  sed -i "2r $rows" "$BP/db_Creatures.json"   # after the first card row, which ends in a comma
  rm -f "$rows"
fi

if ! grep -q '"DeckID":"Nations_Test_Deck"' "$BP/db_Decks.json"; then
  rows="$(mktemp)"
  cat > "$rows" <<'ROWS'
	{"DeckID":"Nations_Test_Deck","Landscapes":"Emerald","Cards":"Creature_NC_EmeraldScout","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"Frostfang","Cards":"Creature_NC_TreetopArcher","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"Sapphire","Cards":"Creature_NC_RaptorFlanker","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"Emerald","Cards":"Creature_NC_ShadeAgent","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"","Cards":"Creature_NC_FrostfangRaider","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"","Cards":"Creature_NC_RimefeatherCharger","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"","Cards":"Creature_NC_LonghouseBerserker","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"","Cards":"Creature_NC_WoollyRhinoGuard","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"","Cards":"Creature_NC_SapphireMarine","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"","Cards":"Creature_NC_SpinosaurReaver","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"","Cards":"Creature_NC_TideCaptain","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
	{"DeckID":"","Landscapes":"","Cards":"Creature_NC_ArmadaGunner","Level":"1","DropChance":"1","DropLevel":"1","StaticWeight":"0","CoinChance":"0.5","CoinReward":"10"},
ROWS
  line="$(grep -n '"DeckID":"Remix2_Deck"' "$BP/db_Decks.json" | head -1 | cut -d: -f1)"
  [ -n "$line" ] || { echo "patch 003: Remix2_Deck not found" >&2; exit 1; }
  sed -i "$((line-1))r $rows" "$BP/db_Decks.json"   # just before an existing deck starts
  rm -f "$rows"
fi

# Quest 2 fights the test deck.
sed -i '/"QuestID":"2",/ s/"Deck":"Remix2_Deck"/"Deck":"Nations_Test_Deck"/' "$BP/db_Quest.json"

add_name() {   # add_name <KEY> <display name>
  grep -q "name=\"$1\"" "$NAMES" || sed -i "/<\/entries>/i <entry name=\"$1\">$2</entry>" "$NAMES"
}
add_name "!!CREATURE_NAME_NC_EMERALDSCOUT" "Emerald Scout"
add_name "!!CREATURE_SHORTNAME_NC_EMERALDSCOUT" "Emerald Scout"
add_name "!!CREATURE_NAME_NC_TREETOPARCHER" "Treetop Archer"
add_name "!!CREATURE_SHORTNAME_NC_TREETOPARCHER" "Treetop Archer"
add_name "!!CREATURE_NAME_NC_RAPTORFLANKER" "Raptor Flanker"
add_name "!!CREATURE_SHORTNAME_NC_RAPTORFLANKER" "Raptor Flanker"
add_name "!!CREATURE_NAME_NC_SHADEAGENT" "Shade Agent"
add_name "!!CREATURE_SHORTNAME_NC_SHADEAGENT" "Shade Agent"
add_name "!!CREATURE_NAME_NC_WARDENOFTHEGROVE" "Warden of the Grove"
add_name "!!CREATURE_SHORTNAME_NC_WARDENOFTHEGROVE" "Warden of the Grove"
add_name "!!CREATURE_NAME_NC_CANOPYSENTINEL" "Canopy Sentinel"
add_name "!!CREATURE_SHORTNAME_NC_CANOPYSENTINEL" "Canopy Sentinel"
add_name "!!CREATURE_NAME_NC_FROSTFANGRAIDER" "Frostfang Raider"
add_name "!!CREATURE_SHORTNAME_NC_FROSTFANGRAIDER" "Frostfang Raider"
add_name "!!CREATURE_NAME_NC_RIMEFEATHERCHARGER" "Rimefeather Charger"
add_name "!!CREATURE_SHORTNAME_NC_RIMEFEATHERCHARGER" "Rimefeather Charger"
add_name "!!CREATURE_NAME_NC_LONGHOUSEBERSERKER" "Longhouse Berserker"
add_name "!!CREATURE_SHORTNAME_NC_LONGHOUSEBERSERKER" "Longhouse Berserker"
add_name "!!CREATURE_NAME_NC_WOOLLYRHINOGUARD" "Woolly Rhino Guard"
add_name "!!CREATURE_SHORTNAME_NC_WOOLLYRHINOGUARD" "Woolly Rhino Guard"
add_name "!!CREATURE_NAME_NC_GLACIERWARCHIEF" "Glacier Warchief"
add_name "!!CREATURE_SHORTNAME_NC_GLACIERWARCHIEF" "Glacier Warchief"
add_name "!!CREATURE_NAME_NC_SKALDOFTHENORTH" "Skald of the North"
add_name "!!CREATURE_SHORTNAME_NC_SKALDOFTHENORTH" "Skald of the North"
add_name "!!CREATURE_NAME_NC_SAPPHIREMARINE" "Sapphire Marine"
add_name "!!CREATURE_SHORTNAME_NC_SAPPHIREMARINE" "Sapphire Marine"
add_name "!!CREATURE_NAME_NC_SPINOSAURREAVER" "Spinosaur Reaver"
add_name "!!CREATURE_SHORTNAME_NC_SPINOSAURREAVER" "Spinosaur Reaver"
add_name "!!CREATURE_NAME_NC_TIDECAPTAIN" "Tide Captain"
add_name "!!CREATURE_SHORTNAME_NC_TIDECAPTAIN" "Tide Captain"
add_name "!!CREATURE_NAME_NC_ARMADAGUNNER" "Armada Gunner"
add_name "!!CREATURE_SHORTNAME_NC_ARMADAGUNNER" "Armada Gunner"
add_name "!!CREATURE_NAME_NC_ADMIRALOFTHEDEEP" "Admiral of the Deep"
add_name "!!CREATURE_SHORTNAME_NC_ADMIRALOFTHEDEEP" "Admiral of the Deep"
add_name "!!CREATURE_NAME_NC_MARSHRANGER" "Marsh Ranger"
add_name "!!CREATURE_SHORTNAME_NC_MARSHRANGER" "Marsh Ranger"

# (006 later moves quest 2 to another deck, so check the deck itself, not the quest.)
grep -q '"DeckID":"Nations_Test_Deck"' "$BP/db_Decks.json" || { echo "patch 003 failed to apply" >&2; exit 1; }
