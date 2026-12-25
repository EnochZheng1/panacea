#!/bin/bash
# The whole score over again, one piece after another (twelve minutes or so), or only the pieces named: tools/sound/make_music.sh [title back_room ...]
# Each says what it measured: anything ringed in pencil, what rubs, how loud, how it meets itself at the join.
cd "$(dirname "$0")" && export PYTHONDONTWRITEBYTECODE=1
for p in ${@:-title back_room copy_desk counter_winter counter_spring counter_summer counter_autumn counter_december round saloon post lamp reckoning ledger label last names stings}; do nice -n 5 python3 "pieces/$p.py" || echo "$p DIDN'T COME OUT"; done
