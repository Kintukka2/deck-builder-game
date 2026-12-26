#!/usr/bin/env bash
# Plays a full battle automatically and reports crashes. Linux, needs Xvfb and the Unity Editor.
#
#   tools/battle-test.sh                 quest 2 with the selected deck
#   BOT_QUEST=1 tools/battle-test.sh     another quest
#   BOT_PLAYER_DECK=Nations_Test_Deck    give the player that deck
#   BOT_PLAYER_NATION=Swamp  BOT_ENEMY_NATION=Emerald   full decks of one nation (internal names)
#   BOT_PLAYER_CARDS=Creature_Pig,...    a deck of just these cards
#   BOT_ENEMY_CARDS=...                  the same for the enemy
#   BOT_RING=Crit                        tap the battle ring for Hit, Crit or Miss instead of auto-battle
#   BOT_MAGIC=10                         both sides start with this much magic
#   BOT_SPEED=4                          run the game faster
#   BOT_DECK_BUILDER=1                   first build a deck in the deck builder, then fight with it
#   BOT_RUN=Swamp                        play an Expedition of that nation; BOT_RUN_WIN=1 weakens its enemies,
#                                        BOT_RUN_LATE=40 starts just before a stable with 40 health
#                                        BOT_RUN_ALL=1 starts with every artifact and an army from the Forge
#                                        BOT_RUN_AT=Forge starts with two stops of that kind and 200 Silver
#   BOT_ZOOM=Spell_NC2_Stampede         the card to enlarge for a picture
#   BOT_CAST=Spell_NC7_ArrowStorm,...   cast each of these once, with creatures of BOT_PLAYER_CARDS on the board
#   BOT_FLOOP=0                          the player never floops
#   BOT_ZOOM=all                        a picture of each card in BOT_PLAYER_CARDS, then stop
#   BOT_HP=300                           health for both sides (0 keeps the quest's own)
#   BOT_SAVE=/some/folder                keep the save there and continue from it next time
#   BOT_TURNS=10  BOT_SECONDS=240        limits
#
# Result: unity-project/Logs/battle/report.txt and pictures. Exit code 0 means it passed.
set -uo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="${DEST:-$ROOT/unity-project}"
VERSION="$(tr -d '[:space:]' < "$ROOT/UNITY_VERSION")"
UNITY="${UNITY:-$HOME/Unity/Hub/Editor/$VERSION/Editor/Unity}"
OUT="$PROJECT/Logs/battle"

[ -x "$UNITY" ] || { echo "Unity $VERSION not found at $UNITY" >&2; exit 2; }

# Fresh save every run (unless BOT_SAVE names a folder), sharing only Unity's own licence and preferences.
config="${BOT_SAVE:-$(mktemp -d)}"; mkdir -p "$config/unity3d"
for d in Unity Preferences; do [ -e "$HOME/.config/unity3d/$d" ] && ln -sfn "$HOME/.config/unity3d/$d" "$config/unity3d/$d"; done
export XDG_CONFIG_HOME="$config"
[ -n "${BOT_SAVE:-}" ] || trap 'rm -rf "$config"' EXIT

rm -rf "$OUT"; mkdir -p "$OUT"
timeout "$(( ${BOT_SECONDS:-240} + 150 ))" xvfb-run -a -s "-screen 0 1280x720x24" \
  "$UNITY" -batchmode -force-glcore -projectPath "$PROJECT" -executeMethod BattleBot.Run -logFile "$OUT/editor.log" >/dev/null 2>&1
code=$?
if [ -f "$OUT/report.txt" ]; then cat "$OUT/report.txt"; else echo "no report (exit $code)"; grep -E "error CS|refuses" "$OUT/editor.log" | sort -u | head; tail -5 "$OUT/editor.log"; fi
exit $code
