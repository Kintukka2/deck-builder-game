#!/usr/bin/env bash
# Plays hundreds of quick battles without animation and prints win rates. Same needs as battle-test.sh.
#
#   tools/balance.sh                     every nation against every other
#   SIM_MODE=ai SIM_AI=traits SIM_AI_BASE=port tools/balance.sh    one enemy AI against another
#   SIM_MODE=run tools/balance.sh        whole Expeditions, how many are won and where they end
#   SIM_MODE=buildings tools/balance.sh  a deck with two of a building against one without, for each building
#   SIM_MODE=spells tools/balance.sh     the same for each spell
#   SIM_GAMES=60                         games per pairing
#   SIM_HP=25                            hero health
#   SIM_OFF=Swamp,Sand                   play without these nations' traits (internal names)
#   SIM_MATCHUPS=0                       play without strong-against bonuses
#   SIM_GEAR=4                           give each deck this many random pieces of gear
#   SIM_SEED=1                           another number plays other games
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"
BOT_SIM=1 BOT_SECONDS="${BOT_SECONDS:-600}" exec ./battle-test.sh
