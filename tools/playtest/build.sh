#!/usr/bin/env bash
# Ubuntu port of build.ps1: builds Hardlight Raid for testers (Windows zip) and a Linux player for preflight/smoke.
#   bash tools/playtest/build.sh                         # Windows build + zip (unity/Builds/Metr0niks-Hardlight-win64.zip)
#   bash tools/playtest/build.sh --only linux            # just the Linux player (what preflight.sh and smoke.sh run)
#   bash tools/playtest/build.sh --dev                   # DEVELOPMENT build with the dev console; never for testers
#   bash tools/playtest/build.sh --preflight             # build Windows + Linux, run preflight.sh on the Linux build
#   bash tools/playtest/build.sh --smoke                 # also run smoke.sh (two Linux copies, LAN) on the Linux build
#   bash tools/playtest/build.sh --push USER/GAME[:CHANNEL]   # preflight first (NO-GO refuses), then butler push of the Windows folder
# Env: UNITY (Editor binary), BUTLER (butler binary), BUTLER_API_KEY (or a prior `butler login`).
# Close the Editor on this project first (batch mode needs the project lock), or run it from a second worktree.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
project="$repo/unity"; builds="$project/Builds"
UNITY="${UNITY:-/home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity}"
only=win dev=0 preflight=0 smoke=0 push=""
while [ $# -gt 0 ]; do
  case "$1" in
    --only) only="$2"; shift 2;;
    --dev) dev=1; shift;;
    --preflight) preflight=1; shift;;
    --smoke) smoke=1; shift;;
    --push) push="$2"; shift 2;;
    -h|--help) sed -n 2,11p "$0"; exit 0;;
    *) echo "unknown argument: $1" >&2; exit 2;;
  esac
done
case "$only" in win|linux|all) ;; *) echo "--only must be win, linux or all" >&2; exit 2;; esac
[ -x "$UNITY" ] || { echo "Unity not found at $UNITY (set UNITY=)" >&2; exit 1; }
cls=Hardlight.Runtime.HardlightBuild
sha="$(git -C "$repo" rev-parse --short HEAD)"
buildId="$(date +%Y-%m-%d).$sha"   # computed once: both builds and the preflight must carry the same id
# --push preconditions, checked before any Unity build so a bad call fails in seconds
if [ -n "$push" ]; then
  [ "$dev" = 0 ] || { echo "--push with --dev would ship the development build (dev console); refused" >&2; exit 2; }
  case "$only" in win|all) ;; *) echo "--push needs the Windows build (--only win or all)" >&2; exit 2;; esac
  case "$push" in */*) ;; *) echo "--push wants USER/GAME[:CHANNEL]" >&2; exit 2;; esac
  case "$push" in *:) echo "--push has an empty channel" >&2; exit 2;; esac
  target="$push"; case "$push" in *:*) ;; *) target="$push:windows";; esac
  "$butler" push "$winDir" "$target" --userversion "$stamp-$sha" || { echo "butler push FAILED (exit $?); nothing is marked pushed" >&2; exit 1; }
  echo "Pushed $stamp-$sha to $target."
fi
