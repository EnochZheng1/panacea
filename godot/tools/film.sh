#!/bin/bash
# Films the game at its proper speed, however slow the machine, with its sound:
#   tools/film.sh OUT.mp4 SECONDS [game args...]      also writes OUT.png, a sheet of stills (12 by default; STILLS=20)
# e.g. tools/film.sh /tmp/k.mp4 20 --year --puppets wc_kraus
out=$1 secs=$2; shift 2; cd "$(dirname "$0")/.."; tmp=$(mktemp -d); fps=${FPS:-30}
timeout 400 xvfb-run -a -s "-screen 0 1280x800x24" ~/tools/godot.sh --path . --write-movie "$tmp/m.avi" --fixed-fps $fps --quit-after $((secs * fps)) --resolution 1280x800 -- "$@" > "$tmp/log" 2>&1
grep -E "xception|SCRIPT ERROR|ERROR: .*(res://|Year)" "$tmp/log" | sort | uniq -c | head
ffmpeg -v error -y -i "$tmp/m.avi" -c:v libx264 -crf 23 -pix_fmt yuv420p -c:a aac -b:a 160k "$out"
n=${STILLS:-12}; ffmpeg -v error -y -i "$tmp/m.avi" -vf "fps=$n/$secs,scale=640:-1,tile=4x$(((n + 3) / 4))" -frames:v 1 "${out%.*}.png"
rm -rf "$tmp"
