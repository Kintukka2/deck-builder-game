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

card EmeraldScout 2 5 1 BlockFloop "" "" "" "Opposing creature can&apos;t floop next turn."
card TreetopArcher 6 7 2 DamageTarget "" "4" "" "Deal &lt;val1&gt; damage to any enemy creature."
card CanopySentinel 4 14 2 ProtectTarget "" "" "" "Protect one of your creatures from the next attack."
card RaptorFlanker 10 13 2 DamageOpponentAdjacents "" "4" "" "Deal &lt;val1&gt; damage to the opposing creature and its neighbors."
card ShadeAgent 15 16 3 HelplessOpponent "" "" "" "Next battle, attacks on the opposing creature hit its hero instead."
card WardenoftheGrove 14 28 3 ATKBonusCreatureFaction "" "3" "6" "Your Emerald creatures gain +&lt;val1&gt; attack."
card FrostfangRaider 4 7 1 DamageOpponentAndSelf "DamageOpponent" "3" "2" "Deal &lt;val1&gt; damage to the opposing creature and &lt;val2&gt; to itself."
card RimefeatherCharger 8 12 1 ATKBonusDamageSelf "" "3" "3" "Take &lt;val1&gt; damage and gain +&lt;val2&gt; attack."
card SkaldoftheNorth 7 11 2 AdjacentATKBonus "" "2" "" "Neighbors gain +&lt;val1&gt; attack."
card LonghouseBerserker 10 16 2 GrudgeATKBonus "ATKBonus" "" "" "+1 attack for every 2 damage it has taken."
card WoollyRhinoGuard 12 20 3 SelfAndAdjacentDEFBonus "" "5" "" "This creature and its neighbors gain +&lt;val1&gt; defense."
card GlacierWarchief 16 24 4 BlockSummon "" "" "" "Nothing can be played in the opposing lane next turn."
card SapphireMarine 2 7 2 ATKBonus "" "1" "" "Gain +&lt;val1&gt; attack."
card MarshRanger 9 9 1 RecallAlly "ReturnTargetToHand" "" "" "Return another of your creatures to your hand."
card SpinosaurReaver 7 14 2 DamageOpponentHealSelf "" "3" "3" "Deal &lt;val1&gt; damage to the opposing creature and heal &lt;val2&gt;."
card TideCaptain 10 18 3 ReturnOppnentToHand "" "0" "" "Send the opposing creature back to its owner&apos;s hand."
card ArmadaGunner 14 23 3 DamageOpponentAndHero "" "3" "" "Deal &lt;val1&gt; damage to the opposing creature and hero."
card AdmiraloftheDeep 16 32 3 DrawCards "" "2" "" "Draw &lt;val1&gt; cards."
