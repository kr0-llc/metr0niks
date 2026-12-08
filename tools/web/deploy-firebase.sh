#!/usr/bin/env bash
# The web release: build main's WebGL player and put it on https://metr0niks.web.app. Separate from the itch path
# (autodeploy.sh, playtest/build.sh), by hand only, never on a timer (kr0 2026-12-01). See tools/web/README.md "Web release".
#   npm run web:deploy                    # build origin/main, stage it into webapp/public, print sizes; deploys NOTHING
#   npm run web:deploy -- --go            # the same, then firebase deploy (only when kr0 has said go)
#   npm run web:deploy -- --ref <sha>     # build another commit (default origin/main)
#   npm run web:deploy -- --rebuild       # build even when no Unity input changed since the live build
#   npm run web:deploy -- --no-build      # stage (and with --go deploy) the build already in the worktree
# Env: HL_WEB_WORKTREE (default ~/Developer/Metr0niks-web, the auto-deploy clone with a warm unity/Library; else ~/Developer/Metr0niks-webdeploy),
#   HL_WEB_MANUAL=1 (required when a desktop session sets INVOCATION_ID),
#   HL_FIREBASE_PROJECT (default metr0niks), HL_WEB_MIN_FREE_GB (default 16), DISPLAY (default :1; the batch build needs it).
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; repo="$(cd "$here/../.." && pwd)"
# The default worktree is the auto-deploy clone when it exists: its unity/Library is warm (a cold first import takes 15 to 40 min).
wt="${HL_WEB_WORKTREE:-$HOME/Developer/Metr0niks-web}"; [ -e "$wt/.git" ] || wt="$HOME/Developer/Metr0niks-webdeploy"
ref=origin/main go=0 build=1 force=0
while [ $# -gt 0 ]; do
  case "$1" in
    --go) go=1; shift;;
    --ref) ref="$2"; shift 2;;
    --no-build) build=0; shift;;
    --rebuild) force=1; shift;;
    *) echo "unknown argument $1 (see the header of $0)" >&2; exit 2;;
  esac
done
# Never from a timer or a service: systemd sets INVOCATION_ID for every unit it runs, and a desktop session's own scope sets it
# too, so a human or agent running it by hand says so with HL_WEB_MANUAL=1 (a unit file never sets it).
[ -z "${INVOCATION_ID:-}" ] || [ "${HL_WEB_MANUAL:-0}" = 1 ] || { echo "the web release runs by hand only: set HL_WEB_MANUAL=1 (never from a systemd unit)" >&2; exit 2; }

git -C "$repo" fetch --quiet origin main
sha="$(git -C "$repo" rev-parse --verify "$ref^{commit}")"
live="$(curl -s --max-time 15 https://metr0niks.web.app/version.json || true)"
echo "Web release of ${sha:0:9} ($ref). Live now: ${live:-unknown}"

# Nothing under the Unity folders changed since the live build, and that build is still in the worktree: re-stage it (a web page or
# shell-only change takes minutes, not a 7 minute build). --rebuild forces a build.
liveShort="$(printf '%s' "$live" | sed -n 's/.*"buildId":"[^"]*\.\([0-9a-f]*\)".*/\1/p')"
if [ "$build" = 1 ] && [ "$force" = 0 ] && [ -n "$liveShort" ] && liveFull="$(git -C "$repo" rev-parse --verify --quiet "$liveShort^{commit}")" &&
   git -C "$repo" diff --quiet "$liveFull" "$sha" -- unity/Assets unity/Packages unity/ProjectSettings &&
   [ "$(cat "$wt/unity/Builds/Hardlight-WebGL/build-id.txt" 2>/dev/null | sed 's/.*\.//')" = "$liveShort" ]; then
  echo "No Unity change since the live build ($liveShort): re-staging it with the current web page, no rebuild (--rebuild forces one)."
  build=0
  git -C "$wt" fetch -q origin main 2>/dev/null || true
  git -C "$wt" checkout -q "$sha" -- webapp   # the page and account layer come from the target commit; the Unity build stays the live one
fi

if [ "$build" = 1 ]; then
  if [ ! -e "$wt/.git" ]; then git -C "$repo" worktree add --detach "$wt" "$sha"
  else
    # a throwaway worktree: drop Unity's noise and stray .meta files first (untracked ones block a checkout), keep Library and Builds
    git -C "$wt" reset --hard -q
    git -C "$wt" clean -fdq -e unity/Library -e unity/Builds -e node_modules
    git -C "$wt" fetch -q origin main 2>/dev/null || true
    git -C "$wt" checkout --detach --quiet "$sha"
  fi
  min="${HL_WEB_MIN_FREE_GB:-16}"
  free="$(awk '/MemAvailable/ {printf "%d", $2/1048576}' /proc/meminfo)"
  [ "$free" -ge "$min" ] || { echo "only $free GB free; a WebGL build needs $min GB (peaks near 8 GB). Try later." >&2; exit 1; }
  bash "$here/pack-caps.sh" "$wt/unity"   # the packs the desktop builds link, Bell-E's 4K maps capped for the web in a copy (2026-12-08)
  (cd "$repo" && npm run --silent editor:slot -- --project "$wt/unity")
  start=$SECONDS
  (cd "$wt" && HL_KIT_FROM="${HL_KIT_FROM:-$repo/unity}" DISPLAY="${DISPLAY:-:1}" nice -n 10 bash tools/web/build.sh)
  git -C "$wt" checkout -- unity/ProjectSettings unity/Assets/Settings 2>/dev/null || true
  echo "Built in $(( (SECONDS - start) / 60 )) min."
fi

out="$wt/unity/Builds/Hardlight-WebGL"
[ -f "$out/build-id.txt" ] || { echo "no WebGL build in $out" >&2; exit 1; }
buildId="$(cat "$out/build-id.txt")"
short="${buildId##*.}"
[ "$build" = 0 ] || [ "$short" = "${sha:0:${#short}}" ] || { echo "build $buildId is not ${sha:0:9}" >&2; exit 1; }
node "$wt/webapp/stage.mjs" "$out"
echo "Download (Brotli, what a first visit fetches): $(du -sm "$out/Build" | cut -f1) MB"
if [ "$go" != 1 ]; then
  echo "Staged $buildId in $wt/webapp/public. Nothing deployed."
  echo "Check it locally:  (cd $wt/webapp && npx -y firebase-tools serve --only hosting --project ${HL_FIREBASE_PROJECT:-metr0niks})"
  echo "Deploy it (kr0's go only):  npm run web:deploy -- --no-build --go"
  exit 0
fi
(cd "$wt/webapp" && timeout 1800 npx -y firebase-tools deploy --only hosting --project "${HL_FIREBASE_PROJECT:-metr0niks}" --non-interactive)
rm -rf "$wt/webapp/public"
echo "Live now: $(curl -s --max-time 15 https://metr0niks.web.app/version.json)"
