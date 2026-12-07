#!/usr/bin/env bash
# The hosted web build of Hardlight (TDD-D44, design/plans/2026-11-18-online-play-plan.md). Separate from tools/playtest/build.sh:
# the itch builds (Windows, Mac) never pass through here.
#   bash tools/web/build.sh            # release WebGL build -> unity/Builds/Hardlight-WebGL (Brotli, hashed file names)
#   bash tools/web/build.sh --dev      # development build with the dev console
#   HL_WEB_CONSOLE=0 bash tools/web/build.sh   # release build with the dev console left out (the default carries it: backquote opens it, kr0 2026-11-23)
#   node tools/web/serve.mjs           # then play it at http://localhost:8377
# Env: UNITY (the Unity CLI command, default `unity`). Needs Web Build Support (unity install-modules --editor-version 6000.6.5f1 -m webgl).
# Close the Editor on this project first (batch mode needs the project lock), or run it from its own worktree.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; repo="$(cd "$here/../.." && pwd)"
project="$repo/unity"; builds="$project/Builds"; out="$builds/Hardlight-WebGL"
UNITY="${UNITY:-unity}"
dev=0; [ "${1:-}" = "--dev" ] && dev=1
command -v "$UNITY" >/dev/null || { echo "Unity not found at $UNITY (set UNITY=)" >&2; exit 1; }
buildId="$(date +%Y-%m-%d).$(git -C "$repo" rev-parse --short HEAD)"
mkdir -p "$builds"; log="$builds/build-WebGL-$(date +%Y%m%d-%H%M).log"
extra="-hlBuildId $buildId -hlWebHosted"
[ "$dev" = 1 ] && extra+=" -hlDevBuild"
[ "$dev" = 0 ] && [ "${HL_WEB_CONSOLE:-1}" != 0 ] && extra+=" -hlDevConsole"
args=(build "$project" --target WebGL --execute-method Hardlight.Runtime.HardlightBuild.WebGL --output-path "$out" --log-file "$log" --no-tail --allow-dirty-build --non-interactive --no-banner --args "$extra")
# the baked Neon ad kit in (from HL_KIT_FROM when this checkout lacks it), the _DLNK link out for the build and back on exit (QA 2026-12-07 Q2)
. "$repo/tools/packs/build-packs.sh"; trap restore_packs EXIT; prep_packs "$project"
rm -rf "$out"
echo "Building WebGL $buildId -> $out (log: $log)"
"$UNITY" "${args[@]}" || { echo "WebGL build FAILED; see $log" >&2; tail -n 40 "$log" >&2; exit 1; }
grep -E 'HLBUILD' "$log" | head -40 || true
echo "$buildId" > "$out/build-id.txt"
echo "Download size: $(du -sm "$out/Build" | cut -f1) MB"; ls -la "$out/Build"
