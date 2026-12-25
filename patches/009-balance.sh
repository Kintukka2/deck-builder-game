#!/usr/bin/env bash
# Pale Covenant attack values, about 12% below the port's. tools/balance.sh showed its cards winning far
# more than any other nation's, even without the Undying trait. Safe to run repeatedly.
# Usage: 009-balance.sh <project-dir>
set -euo pipefail
CARDS="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints/db_Creatures.json"

script=""
while read -r id attack; do
  script+="/\"ID\":\"$id\"/ s|\"ATK\":\"[^\"]*\"|\"ATK\":\"$attack\"|"$'\n'
done <<'EOF'
Creature_ChestBurster 9
Creature_DarkAngel 18
Creature_DrDeath 31
Creature_ExtraordinarySpider 16
Creature_GL_ChestBurster 16
Creature_GL_DarkAngel 26
Creature_GL_DrDeath 46
Creature_GL_ExtraordinarySpider 25
Creature_GL_GreenMermaid 14
Creature_GL_GreenMerman 8
Creature_GL_Herculeye 14
Creature_GL_HotEyeBat 11
Creature_GL_MaizeWalker 14
Creature_GL_PirateBear 22
Creature_GL_RainbowBarfer 21
Creature_GL_RecordThug 11
Creature_GL_RedEyeling 9
Creature_GL_SnappyDresser 5
Creature_GL_SpikedMaceStump 8
Creature_GL_SteakChop 34
Creature_GL_TeethLeaf 6
Creature_GL_TreeEvil 26
Creature_GreenMermaid 10
Creature_GreenMerman 5
Creature_Herculeye 10
Creature_HotEyeBat 7
Creature_MaizeWalker 10
Creature_PirateBear 15
Creature_RainbowBarfer 14
Creature_RecordThug 7
Creature_RedEyeling 6
Creature_SpikedMaceStump 5
Creature_SteakChop 23
Creature_TeethLeaf 4
Creature_TreeEvil 16
Creature_BL_UselessThrone 13
Creature_BL_EyeGuy 11
Creature_BL_HeadphoneJerk 6
Creature_HW_GhostlyTree 7
Creature_HW_WizardOfPoo 6
Creature_XMAS_PeaSoupBarfer 11
Creature_BanshePrincess 6
Creature_BansheQueen 9
Creature_Unicyclops 18
Creature_BogfrogBomb 14
Creature_BogbansheAngel 20
Creature_BogBum 7
Creature_ManWitch 11
Creature_FlySwatter 14
Creature_GL_BanshePrincess 9
Creature_GL_BansheQueen 13
Creature_GL_Unicyclops 26
Creature_VampBaldMan 16
Creature_WeakVampBaldMan 4
Creature_XMAS_SnowSwamp 8
Creature_REAL_FlySwatter 11
Creature_GL_BogBum 11
Creature_GL_BogfrogBomb 21
Creature_GL_BogbansheAngel 32
Creature_GL_GhostlyTree 11
EOF
sed -i "$script" "$CARDS"
