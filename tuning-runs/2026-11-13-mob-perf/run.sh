#!/usr/bin/env bash
# bash run.sh NAME SCENARIO.json [W H] [extra args...]   -> NAME.json (probe report) and NAME.log (player log)
set -u
repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
exe="$repo/unity/Builds/Hardlight-Dev-Linux64/Metr0niks-Hardlight.x86_64"
out="${OUT:-$repo/tuning-runs/2026-11-13-mob-perf}"
name="$1"; scen="$2"; w="${3:-1920}"; h="${4:-1080}"; shift 4 2>/dev/null || shift $#
env -u METR0NIKS_AUDIO PULSE_SERVER=unix:/nonexistent/none DISPLAY=:1 timeout 200 "$exe" -screen-fullscreen 0 -screen-width "$w" -screen-height "$h" \
  -hlpreflight "$out/$name.json" -hlseed 4242 -hlpreflightsecs 45 -hlscenario "$repo/unity/Assets/Hardlight/Dev/Scenarios/$scen" "$@" \
  -logFile "$out/$name.log" -nolog 2>/dev/null
echo "$name exit $?"
