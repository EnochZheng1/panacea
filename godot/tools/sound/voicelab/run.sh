#!/bin/bash
# The game's voices without the game: builds the lab and does one of its jobs, into $VOICES (or /tmp/panacea-voices).
#   run.sh crowd | noises          what make_sfx.py wants for its rooms
#   run.sh six | states [who] | zh | cast | speed | who | lines       to measure, and to listen to
export PATH=$HOME/.dotnet:$PATH DOTNET_ROOT=$HOME/.dotnet
out=${VOICES:-${TMPDIR:-/tmp}/panacea-voices}; mkdir -p "$out"
cd "$(dirname "$0")" && dotnet build -c Release -v q 2>&1 | grep -E "error|warn"; dotnet "${TMPDIR:-/tmp}/panacea-voicelab/bin/Release/net8.0/VoiceLab.dll" "$out" "$@"
