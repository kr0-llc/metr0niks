#!/usr/bin/env bash
# Ubuntu port of preflight.ps1: deterministic go/no-go checks on a built Hardlight Raid (same checks, budgets and report.md).
#   bash tools/playtest/preflight.sh                      # default: unity/Builds/Hardlight-Linux64/Metr0niks-Hardlight.x86_64
#   bash tools/playtest/preflight.sh --exe PATH
#   bash tools/playtest/preflight.sh --editor             # also the Editor checks (shaders, golden hash tests; Editor on this worktree must be CLOSED)
#   bash tools/playtest/preflight.sh --record-hash        # after a deliberate sim change: write the new tick-3600 hash into preflight-budgets.json
#   [--seed N] [--seconds N] [--width N] [--height N]
# Output: unity/Builds/preflight/ (report.md, player.json, logs). Exit 1 on NO-GO. Needs node. Audio: the player is muted by
# audio left alone (kr0 2026-12-07 "just allow music": no PULSE_SERVER or pactl mutes); this script never sets METR0NIKS_AUDIO.
set -uo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$here/../.." && pwd)"; project="$repo/unity"; out="$project/Builds/preflight"
UNITY="${UNITY:-unity}"   # the Unity CLI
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
plat=linux   # the hash pin follows the player build; this script runs the Linux player (the Windows pin is for preflight.ps1)
# jq-free JSON: bj KEY.SUB reads the budgets file, pj KEY the player report.
bj() { node -e 'const b=JSON.parse(require("fs").readFileSync(process.argv[1],"utf8"));let v=b;for(const k of process.argv[2].split("."))v=v[k];console.log(v)' "$budgets" "$1"; }
pj() { node -e 'const r=JSON.parse(require("fs").readFileSync(process.argv[1],"utf8"));let v=r[process.argv[2]];if(Array.isArray(v))v=v.length;console.log(v===undefined||v===null?"":v)' "$out/player.json" "$1"; }
pjlist() { node -e 'const r=JSON.parse(require("fs").readFileSync(process.argv[1],"utf8"));for(const l of r[process.argv[2]]||[])console.log(l)' "$out/player.json" "$1"; }
round() { [ -n "$1" ] || return 0; node -e 'console.log(String(+(+process.argv[1]).toFixed(+process.argv[2])))' "$1" "$2"; }   # empty in, empty out, so add_row fails a missing metric
# add_row CHECK VALUE MAX [UNIT]
add_row() {
  local ok=FAIL
  if [ -n "$2" ] && node -e 'process.exit(+process.argv[1]<=+process.argv[2]?0:1)' "$2" "$3"; then ok=pass; else fail=1; fi
  rows+=("| $1 | $2${4:-} | $3${4:-} | $ok |")
}

# 1. Editor checks
if [ "$editor" = 1 ]; then
  rm -f "$out/shaders.txt"; echo 'Editor: shader compile check'
  "$UNITY" run "$project" --log-file "$out/editor-shaders.log" --no-tail --non-interactive --no-banner -- -quit -executeMethod Hardlight.Runtime.HlPreflightShaders.Run -hlPreflightOut "$out/shaders.txt"
  if [ -f "$out/shaders.txt" ]; then problems=$(($(wc -l < "$out/shaders.txt") - 1)); [ "$problems" -lt 0 ] && problems=0
    tail -n +2 "$out/shaders.txt" | head -10 | while IFS= read -r l; do echo "shader: $l"; done > "$out/.shader-notes"
    while IFS= read -r l; do notes+=("$l"); done < "$out/.shader-notes"
  else problems=99; notes+=("shader: no result; see $out/editor-shaders.log"); fi
  add_row 'Shaders compile (Editor)' "$problems" 0 ' problems'
  rm -f "$out/golden-hash.xml"; echo 'Editor: golden state-hash tests'
  "$UNITY" test "$project" --mode EditMode --filter HardlightGoldenHashTests --output "$out/golden-hash.xml" --non-interactive --no-banner --quiet -- -logFile "$out/editor-tests.log"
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

# 3. Player run (audio on; a display from xvfb-run when DISPLAY is unset)
rm -rf "$out/player.json" "$out/player.log" "$out/save" "$out/config"
echo "Player: solo raid, seed $seed, $secs s at ${width}x${height}"
runner=(); if [ -z "${DISPLAY:-}" ]; then
  if command -v xvfb-run >/dev/null; then runner=(xvfb-run -a -s "-screen 0 ${width}x${height}x24"); else notes+=('player: no DISPLAY and no xvfb-run'); fi
fi
chmod +x "$exe"
# own settings file (XDG_CONFIG_HOME): a run never writes PlayerPrefs (reduced effects, volumes, camera) into the copy kr0 plays (2026-12-13)
env -u METR0NIKS_AUDIO XDG_CONFIG_HOME="$out/config" timeout $((secs + 120)) "${runner[@]}" "$exe" -screen-fullscreen 0 -screen-width "$width" -screen-height "$height" \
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
  # Determinism: read the 19-digit hash from the raw text (JSON numbers would lose precision). The pin is per platform.
  hash=$(grep -o '"hashAtTick3600" *: *"\?[0-9]*' "$out/player.json" | grep -o '[0-9]*$' | head -1)
  hashTick="$(pj hashTick)"; pinSeed="$(bj hash3600.seed)"; pinVal="$(bj "hash3600.$plat")"
  if [ -z "$hash" ]; then fail=1; notes+=('hash: the raid never reached tick 3600'); add_row 'State hash read at tick 3600' 1 0 ' missing'
  elif [ "$hashTick" != 3600 ]; then notes+=("hash: read at tick $hashTick, not 3600 (a slow frame stepped past it)"); add_row 'State hash read at tick 3600' 1 0 ' off-tick'
  elif [ "$record" = 1 ] && [ "$seed" = "$pinSeed" ]; then
    node -e 'const fs=require("fs");const p=process.argv[1];let t=fs.readFileSync(p,"utf8");const k=process.argv[3];const re=new RegExp("(\"hash3600\"[^}]*?\""+k+"\": *\")\\d*");if(!re.test(t))throw new Error("no "+k+" pin");t=t.replace(re,(m,a)=>a+process.argv[2]);fs.writeFileSync(p,t)' "$budgets" "$hash" "$plat"
    notes+=("hash: recorded $hash as the $plat pin for seed $seed; commit preflight-budgets.json and say which rule changed")
  elif [ "$seed" = "$pinSeed" ]; then
    if [ -z "$pinVal" ]; then d=1; notes+=("hash: no $plat pin yet ($hash); run once with --record-hash after confirming the run is clean")
    elif [ "$hash" = "$pinVal" ]; then d=0
    else d=1; notes+=("hash: $hash, $plat pin $pinVal. If sim rules changed on purpose, re-record with --record-hash"); fi
    add_row "State hash at tick 3600 matches $plat pin" "$d" 0 ' diff'
  fi
  while IFS= read -r l; do [ -n "$l" ] && notes+=("log: $l"); done < <(pjlist firstErrors)
  while IFS= read -r l; do [ -n "$l" ] && notes+=("shader: $l"); done < <(pjlist badShaders)
  notes+=("info: $(pj build); $(pj gpu); $(pj width)x$(pj height); $(pj frames) frames, $(round "$(pj fpsAvg)" 0) fps avg, p95 $(round "$(pj frameP95Ms)" 1) ms; tick $(pj ticks), wave $(pj wave), $(pj raidState); hash@3600 ${hash:-}; $(pj renderers) renderers, $(pj materials) materials")
fi

verdict=GO; [ "$fail" = 1 ] && verdict=NO-GO
head="$(git -C "$repo" rev-parse --short HEAD)"
sha="$(pj build 2>/dev/null | sed -E 's/.*\.//')"; [ -n "$sha" ] || sha="no player"
if [ "$sha" != "$head" ]; then fail=1; verdict=NO-GO; notes+=("player: build $sha is not HEAD $head (stale --exe?)"); fi
build_id() { local b="$1"; echo "${b##* }"; }   # the player writes "<version> <id>"; compare the id
if [ -n "${HL_EXPECT_BUILD:-}" ] && [ "$(build_id "$(pj build)")" != "$HL_EXPECT_BUILD" ]; then fail=1; verdict=NO-GO; notes+=("player: build $(pj build) is not the expected $HL_EXPECT_BUILD"); fi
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
