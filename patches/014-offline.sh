#!/usr/bin/env bash
# Takes the port author's server out of the settings. The switch that keeps the game from connecting at all is
# Offline.cs; this makes sure nothing it missed could find the server either (.invalid never exists).
# Usage: 014-offline.sh <project-dir>
set -euo pipefail
SETTINGS="${1:?usage: $0 <project-dir>}/Assets/StreamingAssets/server_settings.json"
sed -i -E 's|"server_url" *: *"[^"]*"|"server_url" : "http://offline.invalid/"|' "$SETTINGS"
grep -q 'http://offline.invalid/' "$SETTINGS" || { echo "patch 014 failed to apply" >&2; exit 1; }
