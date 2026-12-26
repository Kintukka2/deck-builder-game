#!/usr/bin/env bash
# Sounds for the Expedition's Forge and Paymaster: the port's own, copied to where they can be loaded by name.
# The code that goes with them is 025-expedition-stops.patch. Usage: 025-expedition-stops.sh <project-dir>
set -euo pipefail
A="${1:?usage: $0 <project-dir>}/Assets"
mkdir -p "$A/Resources/ExpeditionSounds"
for pair in Recipe_Craft_Hammer:Hammer Recipe_Craft_FuseCard:Forged Deck_SellCard:Silver FX_BattleEnd_CardReveal:Artifact; do
  cp "$A/AudioClip/${pair%%:*}.wav" "$A/Resources/ExpeditionSounds/${pair##*:}.wav"
done
