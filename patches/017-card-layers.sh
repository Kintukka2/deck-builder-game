#!/usr/bin/env bash
# The strip behind "Creature" shared a layer with the magic badge, so it could be drawn over the badge.
# One layer lower on the two cards where the port has them equal: the enlarged card in battle and the daily gift card.
# Usage: 017-card-layers.sh <project-dir>
set -euo pipefail
S="${1:?usage: $0 <project-dir>}/Assets/Scene/_hirez/Scenes"
lower() { # scene, id of the strip's sprite, old layer, new layer
  sed -i "/^--- !u!114 &$2[^0-9]*\$/,/^--- /s/^  mDepth: $3\([^0-9]*\)\$/  mDepth: $4\1/" "$S/$1.unity"
}
lower BattleScene   5326 -1 -2
lower AdventureTime 9597 40 39
