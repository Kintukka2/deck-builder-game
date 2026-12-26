#!/usr/bin/env bash
# Gives the 18 new-nation cards their own floops, stats and text (003 made them copies of old cards).
# Pictures and models are still borrowed. Safe to run repeatedly. Usage: 008-new-floops.sh <project-dir>
set -euo pipefail
CARDS="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints/db_Creatures.json"
NAMES="$1/Assets/Resources/languages/EN_Names.bytes"

# card <Id> <attack> <defense> <floop cost> <effect script> <effect to borrow visuals from> <val1> <val2> <text>
card() {
  local key="!!CREATURE_DESC_NC_$(echo "$1" | tr '[:lower:]' '[:upper:]')"
  grep -q "\"ID\":\"Creature_NC_$1\"" "$CARDS" || { echo "patch 008: Creature_NC_$1 not found" >&2; exit 1; }
  sed -i -E "/\"ID\":\"Creature_NC_$1\"/ {
    s|\"ATK\":\"[^\"]*\"|\"ATK\":\"$2\"|
    s|\"DEF\":\"[^\"]*\"|\"DEF\":\"$3\"|
    s|\"FloopCost\":\"[^\"]*\"|\"FloopCost\":\"$4\"|
    s|\"ScriptName\":\"[^\"]*\"|\"ScriptName\":\"$5\"|
    s|\"VizOverride\":\"[^\"]*\"|\"VizOverride\":\"$6\"|
    s|\"val1\":\"[^\"]*\"|\"val1\":\"$7\"|
    s|\"val2\":\"[^\"]*\"|\"val2\":\"$8\"|
    s|\"Desc\":\"[^\"]*\"|\"Desc\":\"$key\"|
  }" "$CARDS"
  sed -i "/name=\"$key\"/d" "$NAMES"
  sed -i "/<\/entries>/i <entry name=\"$key\">$9</entry>" "$NAMES"
}

card EmeraldScout 2 5 1 BlockFloop "" "" "" "Creature in opposing lane cannot use its Floop ability next turn."
card TreetopArcher 6 7 2 DamageTarget "" "4" "" "Deal &lt;val1&gt; Damage to any opposing creature."
card CanopySentinel 4 14 2 ProtectTarget "" "" "" "Choose one of your creatures. Block the next attack against it."
card RaptorFlanker 10 13 2 DamageOpponentAdjacents "" "4" "" "Deal &lt;val1&gt; Damage to creature in opposing lane and its adjacent creatures."
card ShadeAgent 15 16 3 HelplessOpponent "" "" "" "Damage done to opposing creature next Battle Phase is dealt to its Hero instead."
card WardenoftheGrove 14 28 3 ATKBonusCreatureFaction "" "3" "6" "All your Emerald creatures gain +&lt;val1&gt; Attack."
card FrostfangRaider 4 7 1 DamageOpponentAndSelf "DamageOpponent" "3" "2" "Deal &lt;val1&gt; Damage to creature in opposing lane and &lt;val2&gt; Damage to this creature."
card RimefeatherCharger 8 12 1 ATKBonusDamageSelf "" "3" "3" "Deal &lt;val1&gt; Damage to this creature and gain +&lt;val2&gt; Attack."
card SkaldoftheNorth 7 11 2 AdjacentATKBonus "" "2" "" "Adjacent creatures gain +&lt;val1&gt; Attack."
card LonghouseBerserker 10 16 2 GrudgeATKBonus "ATKBonus" "" "" "Gain +1 Attack for every 2 Damage on this creature."
card WoollyRhinoGuard 12 20 3 SelfAndAdjacentDEFBonus "" "5" "" "This creature and adjacent creatures gain +&lt;val1&gt; Defense."
card GlacierWarchief 16 24 4 BlockSummon "" "" "" "No Creature or Building may be summoned in the opposing lane next turn."
card SapphireMarine 2 7 2 ATKBonus "" "1" "" "Gain +&lt;val1&gt; Attack."
card MarshRanger 9 9 1 RecallAlly "ReturnTargetToHand" "" "" "Return another of your creatures to your hand."
card SpinosaurReaver 7 14 2 DamageOpponentHealSelf "" "3" "3" "Deal &lt;val1&gt; Damage to creature in opposing lane and heal this creature &lt;val2&gt; points."
card TideCaptain 10 18 3 ReturnOppnentToHand "" "0" "" "Send creature in opposing lane back to opponent&apos;s hand."
card ArmadaGunner 14 23 3 DamageOpponentAndHero "" "3" "" "Deal &lt;val1&gt; Damage to the opposing creature and Hero."
card AdmiraloftheDeep 16 32 3 DrawCards "" "2" "" "Draw &lt;val1&gt; cards."
