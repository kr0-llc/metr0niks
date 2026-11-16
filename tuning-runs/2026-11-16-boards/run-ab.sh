#!/usr/bin/env bash
# Boards budget (BOARD.md, Propaganda, billboards and street props, item 10): mobperf-100, seed 4242, 1080p, 45 s probe, audio muted,
# `look boards off` and `on` interleaved, 3 runs each, with the mob-perf probe (scripted spawns, no autopilot).
#   bash tuning-runs/2026-11-16-boards/run-ab.sh        -> off1..3.json, on1..3.json here
set -u
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
probe="$here/../2026-11-13-mob-perf/run.sh"
rel="../../../../../tuning-runs/2026-11-16-boards"   # run.sh looks in unity/Assets/Hardlight/Dev/Scenarios
for i in 1 2 3; do
  OUT="$here" bash "$probe" "off$i" "$rel/mobperf-100-boards-off.json"
  OUT="$here" bash "$probe" "on$i" "$rel/mobperf-100-boards-on.json"
done
python3 - "$here" <<'EOF'
import json, sys, os
d = sys.argv[1]
for k in ("off", "on"):
    rows = [json.load(open(os.path.join(d, f"{k}{i}.json"))) for i in (1, 2, 3) if os.path.exists(os.path.join(d, f"{k}{i}.json"))]
    if not rows: continue
    avg = [r["frameAvgMs"] for r in rows]; p99 = [r["frameP99Ms"] for r in rows]; ren = [r["renderers"] for r in rows]
    print(k, "avg", [round(a, 3) for a in avg], "mean", round(sum(avg) / len(avg), 3), "p99", [round(p, 2) for p in p99], "renderers", ren, "materials", [r["materials"] for r in rows], "raidBuildMs", [r["raidBuildMs"] for r in rows])
EOF
