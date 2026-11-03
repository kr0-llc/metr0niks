#!/usr/bin/env bash
# Quick QA sweep for tuning: tools/qa/sweep.sh <outDir> <personas> <levels> [seeds]
# e.g. tools/qa/sweep.sh /tmp/runs rookie,optimizer,feel 1,3,5 4,5,6,7,8,9. Needs the Editor open on unity/ (see README.md).
set -e
ROOT="$(cd "$(dirname "$0")/../.." && (cygpath -m "$(pwd)" 2>/dev/null || pwd))"
export UNITY_PROJECT_PATH="${UNITY_PROJECT_PATH:-$(cygpath -w "$ROOT/unity" 2>/dev/null || echo "$ROOT/unity")}"
OUT="$(cygpath -m "$(mkdir -p "$1" && cd "$1" && pwd)" 2>/dev/null || echo "$1")"; PERSONAS="$2"; LEVELS="$3"; SEEDS="${4:-4,5,6,7,8,9}"
mkdir -p "$OUT"
node -e "const n=v=>v.split(',').map(Number);require('fs').writeFileSync('$ROOT/tools/qa/.qa-config.json',JSON.stringify({seeds:n('$SEEDS'),levels:n('$LEVELS'),outDir:require('path').resolve('$OUT'),personas:'$PERSONAS'}))"
cd "$ROOT/unity"
unity recompile >/dev/null
sleep 15; for i in $(seq 1 30); do unity status 2>/dev/null | grep -q ready && break; sleep 5; done
for try in 1 2 3; do unity command test run --mode EditMode --filter Playthrough --timeout 3000 > "$ROOT/tools/qa/.sweep.out" 2>&1 && break; sleep 20; done; cat "$ROOT/tools/qa/.sweep.out" | grep -o "\"Summary\":{[^}]*}"
rm -f "$ROOT/tools/qa/.qa-config.json"
