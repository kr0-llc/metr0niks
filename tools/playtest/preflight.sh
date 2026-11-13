#!/usr/bin/env bash
# Ubuntu port of preflight.ps1: deterministic go/no-go checks on a built Hardlight Raid (same checks, budgets and report.md).
#   bash tools/playtest/preflight.sh                      # default: unity/Builds/Hardlight-Linux64/Metr0niks-Hardlight.x86_64
#   bash tools/playtest/preflight.sh --exe PATH
#   bash tools/playtest/preflight.sh --editor             # also the Editor checks (shaders, golden hash tests; Editor on this worktree must be CLOSED)
#   bash tools/playtest/preflight.sh --record-hash        # after a deliberate sim change: write the new tick-3600 hash into preflight-budgets.json
#   [--seed N] [--seconds N] [--width N] [--height N]
# Output: unity/Builds/preflight/ (report.md, player.json, logs). Exit 1 on NO-GO. Needs node. Audio: the player is muted by
# pointing PulseAudio at nothing (a non-batch player is not muted by AudioGate); this script never sets METR0NIKS_AUDIO.
set -uo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$here/../.." && pwd)"; project="$repo/unity"; out="$project/Builds/preflight"
UNITY="${UNITY:-/home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity}"
exe="$project/Builds/Hardlight-Linux64/Metr0niks-Hardlight.x86_64"; editor=0; record=0; seed=4242; secs=90; width=1920; height=1080
while [ $# -gt 0 ]; do
  case "$1" in
    --exe) exe="$2"; shift 2;; --editor) editor=1; shift;; --record-hash) record=1; shift;;
    --seed) seed="$2"; shift 2;; --seconds) secs="$2"; shift 2;; --width) width="$2"; shift 2;; --height) height="$2"; shift 2;;
    -h|--help) sed -n 2,9p "$0"; exit 0;;
    *) echo "unknown argument: $1" >&2; exit 2;;
  esac
done
mkdir -p "$out"; budgets="$here/preflight-budgets.json"
fail=0; rows=(); notes=()
# jq-free JSON: bj KEY.SUB reads the budgets file, pj KEY the player report.
bj() { node -e 'const b=JSON.parse(require("fs").readFileSync(process.argv[1],"utf8"));let v=b;for(const k of process.argv[2].split("."))v=v[k];console.log(v)' "$budgets" "$1"; }
pj() { node -e 'const r=JSON.parse(require("fs").readFileSync(process.argv[1],"utf8"));let v=r[process.argv[2]];if(Array.isArray(v))v=v.length;console.log(v===undefined||v===null?"":v)' "$out/player.json" "$1"; }
pjlist() { node -e 'const r=JSON.parse(require("fs").readFileSync(process.argv[1],"utf8"));for(const l of r[process.argv[2]]||[])console.log(l)' "$out/player.json" "$1"; }
round() { node -e 'console.log(String(+(+process.argv[1]).toFixed(+process.argv[2])))' "$1" "$2"; }
# add_row CHECK VALUE MAX [UNIT]
add_row() {
  local ok=FAIL
  if [ -n "$2" ] && node -e 'process.exit(+process.argv[1]<=+process.argv[2]?0:1)' "$2" "$3"; then ok=pass; else fail=1; fi
  rows+=("| $1 | $2${4:-} | $3${4:-} | $ok |")
}

# 1. Editor checks
if [ "$editor" = 1 ]; then
  rm -f "$out/shaders.txt"; echo 'Editor: shader compile check'
  "$UNITY" -batchmode -quit -projectPath "$project" -logFile "$out/editor-shaders.log" -executeMethod Hardlight.Runtime.HlPreflightShaders.Run -hlPreflightOut "$out/shaders.txt"
  if [ -f "$out/shaders.txt" ]; then problems=$(($(wc -l < "$out/shaders.txt") - 1)); [ "$problems" -lt 0 ] && problems=0
    tail -n +2 "$out/shaders.txt" | head -10 | while IFS= read -r l; do echo "shader: $l"; done > "$out/.shader-notes"
    while IFS= read -r l; do notes+=("$l"); done < "$out/.shader-notes"
  else problems=99; notes+=("shader: no result; see $out/editor-shaders.log"); fi
  add_row 'Shaders compile (Editor)' "$problems" 0 ' problems'
  rm -f "$out/golden-hash.xml"; echo 'Editor: golden state-hash tests'
  "$UNITY" -batchmode -projectPath "$project" -logFile "$out/editor-tests.log" -runTests -testPlatform EditMode -testFilter HardlightGoldenHashTests -testResults "$out/golden-hash.xml"
  failed=99
  if [ -f "$out/golden-hash.xml" ]; then
    failed=$(grep -o '<test-run [^>]*' "$out/golden-hash.xml" | sed -n 's/.* failed="\([0-9]*\)".*/\1/p' | head -1)
    total=$(grep -o '<test-run [^>]*' "$out/golden-hash.xml" | sed -n 's/.* total="\([0-9]*\)".*/\1/p' | head -1)
    if [ "${total:-0}" = 0 ]; then failed=99; notes+=('golden hash: no tests ran'); fi
  else notes+=("golden hash: no result; see $out/editor-tests.log"); fi
  add_row 'Golden state hashes (EditMode)' "${failed:-99}" 0 ' failed'
fi

# 2. Build size
[ -f "$exe" ] || { echo "player not found: $exe (build it: bash tools/playtest/build.sh --only linux)" >&2; exit 1; }
exe="$(cd "$(dirname "$exe")" && pwd)/$(basename "$exe")"
mb=$(( $(du -sk "$(dirname "$exe")" | cut -f1) / 1024 ))
add_row 'Build folder size' "$mb" "$(bj buildMB.max)" ' MB'

# 3. Player run (muted by an unreachable PulseAudio; a display from xvfb-run when DISPLAY is unset)
rm -rf "$out/player.json" "$out/player.log" "$out/save"
echo "Player: solo raid, seed $seed, $secs s at ${width}x${height}"
runner=(); if [ -z "${DISPLAY:-}" ]; then
  if command -v xvfb-run >/dev/null; then runner=(xvfb-run -a -s "-screen 0 ${width}x${height}x24"); else notes+=('player: no DISPLAY and no xvfb-run'); fi
fi
chmod +x "$exe"
env -u METR0NIKS_AUDIO PULSE_SERVER=unix:/nonexistent/none timeout $((secs + 120)) "${runner[@]}" "$exe" -screen-fullscreen 0 -screen-width "$width" -screen-height "$height" \
  -hlpreflight "$out/player.json" -hlseed "$seed" -hlpreflightsecs "$secs" -hlsavedir "$out/save" -logFile "$out/player.log" >/dev/null 2>&1
rc=$?; [ "$rc" = 124 ] && notes+=('player: timed out and was killed')
if [ ! -f "$out/player.json" ]; then
  fail=1; notes+=("player: wrote no report (exit $rc); see $out/player.log")
else
  [ "$(pj finished)" = true ] || { fail=1; notes+=("player: $(pj note)"); }
  add_row 'Boot to title' "$(round "$(pj bootToTitleS)" 1)" "$(bj bootToTitleS.max)" ' s'
  add_row 'Drop in to first tick' "$(round "$(pj dropInToFirstTickS)" 2)" "$(bj dropInToFirstTickS.max)" ' s'
  add_row 'Raid build (Restart)' "$(round "$(pj raidBuildMs)" 0)" "$(bj raidBuildMs.max)" ' ms'
  add_row 'Frame average' "$(round "$(pj frameAvgMs)" 2)" "$(bj frameAvgMs.max)" ' ms'
  add_row 'Frame p99' "$(round "$(pj frameP99Ms)" 2)" "$(bj frameP99Ms.max)" ' ms'
  add_row 'Worst frame' "$(round "$(pj frameMaxMs)" 1)" "$(bj frameMaxMs.max)" ' ms'
  add_row 'Hitches over 50 ms' "$(pj hitches50Ms)" "$(bj hitches50Ms.max)"
  add_row 'Reserved memory' "$(pj reservedMB)" "$(bj reservedMB.max)" ' MB'
  add_row 'Errors in log' "$(pj errors)" "$(bj errors.max)"
  add_row 'Exceptions in log' "$(pj exceptions)" "$(bj exceptions.max)"
  add_row 'Broken shaders in play' "$(pj badShaders)" "$(bj badShaders.max)"
  # Determinism: read the 19-digit hash from the raw text (JSON numbers would lose precision).
  hash=$(grep -o '"hashAtTick3600" *: *"\?[0-9]*' "$out/player.json" | grep -o '[0-9]*$' | head -1)
  hashTick="$(pj hashTick)"; pinSeed="$(bj hash3600.seed)"; pinVal="$(bj hash3600.value)"
  if [ -z "$hash" ]; then fail=1; notes+=('hash: the raid never reached tick 3600')
  elif [ "$hashTick" != 3600 ]; then notes+=("hash: read at tick $hashTick, not 3600 (a slow frame stepped past it); not compared")
  elif [ "$record" = 1 ] && [ "$seed" = "$pinSeed" ]; then
    node -e 'const fs=require("fs");const p=process.argv[1];let t=fs.readFileSync(p,"utf8");t=t.replace(/("hash3600"[^}]*?"value": *")\d+/,"$1"+process.argv[2]);fs.writeFileSync(p,t)' "$budgets" "$hash"
    notes+=("hash: recorded $hash for seed $seed; commit preflight-budgets.json and say which rule changed")
  elif [ "$seed" = "$pinSeed" ]; then
    if [ "$hash" = "$pinVal" ]; then d=0; else d=1; notes+=("hash: $hash, pinned $pinVal. If sim rules changed on purpose, re-record with --record-hash"); fi
    add_row 'State hash at tick 3600 matches pin' "$d" 0 ' diff'
  fi
  while IFS= read -r l; do [ -n "$l" ] && notes+=("log: $l"); done < <(pjlist firstErrors)
  while IFS= read -r l; do [ -n "$l" ] && notes+=("shader: $l"); done < <(pjlist badShaders)
  notes+=("info: $(pj build); $(pj gpu); $(pj width)x$(pj height); $(pj frames) frames, $(round "$(pj fpsAvg)" 0) fps avg, p95 $(round "$(pj frameP95Ms)" 1) ms; tick $(pj ticks), wave $(pj wave), $(pj raidState); hash@3600 ${hash:-}; $(pj renderers) renderers, $(pj materials) materials")
fi

verdict=GO; [ "$fail" = 1 ] && verdict=NO-GO
sha="$(git -C "$repo" rev-parse --short HEAD)"
{
  echo "# Preflight $verdict ($sha, $(date '+%Y-%m-%d %H:%M'))"; echo
  echo '| Check | Value | Max | Result |'; echo '| --- | --- | --- | --- |'
  for r in "${rows[@]:-}"; do [ -n "$r" ] && echo "$r"; done
  if [ "${#notes[@]}" -gt 0 ]; then echo; for n in "${notes[@]}"; do echo "- $n"; done; fi
} > "$out/report.md"
cat "$out/report.md"
echo "Preflight $verdict. Report: $out/report.md"
[ "$fail" = 1 ] && exit 1
exit 0
