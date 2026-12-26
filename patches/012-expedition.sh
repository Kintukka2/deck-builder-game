#!/usr/bin/env bash
# Lets the Expedition screens use the port's own lettering: they load it by name, so it has to be in Resources.
# Usage: 012-expedition.sh <project-dir>
set -euo pipefail
A="${1:?usage: $0 <project-dir>}/Assets"
cp "$A/Font/Pendlefont-Medium.ttf" "$A/Resources/ExpeditionFont.ttf"
