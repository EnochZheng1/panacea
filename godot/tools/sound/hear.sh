#!/bin/bash
# Plays the game at its proper speed with nobody looking (a small picture, few frames), and keeps what's heard:
#   tools/sound/hear.sh DIR SECONDS [game args...]     DIR/master.wav voices.wav music.wav effects.wav beds.wav, DIR/s.png (stills)
# e.g. tools/sound/hear.sh /tmp/h 30 --year --year-seed a1 --year-play kind --year-at 1:Counter --act "1:press UNBOLT"
dir=$1 secs=$2; shift 2; mkdir -p "$dir"; cd "$(dirname "$0")/../.."; fps=${FPS:-15}; tmp=$(mktemp -d)
timeout ${LIMIT:-400} xvfb-run -a -s "-screen 0 400x250x24" ~/tools/godot.sh --path . --write-movie "$tmp/m.avi" --fixed-fps $fps --quit-after $(((secs + 1) * fps)) --resolution 384x240 -- "$@" --tape "$dir" --tape-seconds "$secs" > "$dir/log" 2>&1
grep -E "xception|SCRIPT ERROR|ERROR: .*(res://|Year)|WARNING: there|^ACT|^ *at Year" "$dir/log" | sort | uniq -c | head -20
n=${STILLS:-16}; ffmpeg -v error -y -i "$tmp/m.avi" -vf "fps=$n/$secs,tile=4x$(((n + 3) / 4))" -frames:v 1 "$dir/s.png"; rm -rf "$tmp"
