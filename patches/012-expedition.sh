#!/usr/bin/env bash
# Lets the Expedition screens use the port's own lettering: they load it by name, so it has to be in Resources.
# Usage: 012-expedition.sh <project-dir>
set -euo pipefail
A="${1:?usage: $0 <project-dir>}/Assets"
cp "$A/Font/Pendlefont-Medium.ttf" "$A/Resources/ExpeditionFont.ttf"
# And its own buttons, frames and game board (RunWidgets.Art and NewPage). Only these small files are copied:
# they point at the port's textures.
cp "$A/PrefabInstance/GUIAtlas.prefab" "$A/Resources/ExpeditionArt1.prefab"
cp "$A/PrefabInstance/GUIAtlas_2.prefab" "$A/Resources/ExpeditionArt2.prefab"
cp "$A/PrefabInstance/low_GUIAtlas_3.prefab" "$A/Resources/ExpeditionArt3.prefab"
cp "$A/Material/GameBoardGrid.mat" "$A/Resources/ExpeditionBoard.mat"
