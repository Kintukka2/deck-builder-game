#!/usr/bin/env bash
# Says which cards are mounted and who fights on when they die: Rider, or Beast for the Pale Covenant.
# The rules are in Mounts.cs. Safe to run repeatedly. Usage: 010-mounts.sh <project-dir>
set -euo pipefail
CARDS="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/Blueprints/db_Creatures.json"

script='s|"Mount":"[^"]*",||'$'\n'
script+='s|"ID":"Creature_NC_[^"]*",|&"Mount":"Rider",|'$'\n'
for id in WanderingBaldMan Herculeye TreeEvil DarkAngel PirateBear; do
  for card in "Creature_$id" "Creature_GL_$id"; do
    grep -q "\"ID\":\"$card\"" "$CARDS" || { echo "patch 010: $card not found" >&2; exit 1; }
    script+="s|\"ID\":\"$card\",|&\"Mount\":\"Beast\",|"$'\n'
  done
done
sed -i "$script" "$CARDS"
