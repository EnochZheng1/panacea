#!/bin/bash
# Start the game for scripted playtesting, listening for driver commands on 127.0.0.1:PORT.
# Usage: tools/drive_start.sh PORT [seed] [extra game args...]   (run from the godot/ folder)
# HEADLESS=1 tools/drive_start.sh ...   nothing is drawn: no pictures, and much faster (for whoever only reads the screen).
# Logs to /tmp/panacea-driver-PORT.log; the PID is in /tmp/panacea-driver-PORT.pid.
# Stop with: tools/drive_stop.sh PORT
tools_dir="$(dirname "$0")"; "$tools_dir/drive_stop.sh" "$1" >/dev/null 2>&1
PORT=$1; SEED=${2:-ward-7}; shift 2 || shift $#
cd "$(dirname "$0")/.."
LOG=/tmp/panacea-driver-$PORT.log
# (HEADLESS=1: nothing is drawn, so no pictures can be taken; everything else is as it is, and many times faster)
if [ -n "$HEADLESS" ]; then nohup ~/tools/godot.sh --headless --path . -- --driver "$PORT" --seed "$SEED" "$@" > "$LOG" 2>&1 &
else nohup xvfb-run -a -s "-screen 0 1280x800x24" ~/tools/godot.sh --path . --rendering-driver vulkan --resolution 1280x800 -- --driver "$PORT" --seed "$SEED" "$@" > "$LOG" 2>&1 &
fi
echo $! > /tmp/panacea-driver-$PORT.pid
for i in $(seq 1 120); do grep -q "DRIVER listening" "$LOG" 2>/dev/null && { echo "ready on $PORT"; exit 0; }; sleep 1; done
echo "game did not start; see $LOG"; exit 1
