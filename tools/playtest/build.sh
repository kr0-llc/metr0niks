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
stamp="$(date +%Y%m%d-%H%M)"
mkdir -p "$builds"
dirName=Hardlight; zipName=Metr0niks-Hardlight
if [ "$dev" = 1 ]; then dirName=Hardlight-Dev; zipName=Metr0niks-Hardlight-DEV; fi

# unity_build METHOD OUTDIR [dev]
unity_build() {
  local method="$1" out="$2" isdev="$3" log="$builds/build-$1-$stamp.log"
  echo "Building $method -> $out (log: $log)"
  local args=(-batchmode -quit -projectPath "$project" -logFile "$log" -executeMethod "$cls.$method" -buildOutput "$out" -hlBuildId "$(date +%Y-%m-%d).$sha")
  [ "$isdev" = 1 ] && args+=(-hlDevBuild)
  local rc=0; "$UNITY" "${args[@]}" || rc=$?
  if [ "$rc" != 0 ]; then
    echo "Unity build $method FAILED (exit $rc); see $log" >&2; tail -n 30 "$log" >&2 || true; exit 1
  fi
  grep -E '(NETPOC|HLBUILD)' "$log" || true
}

winDir="$builds/$dirName-Win64"; linDir="$builds/$dirName-Linux64"
need_linux=0
{ [ "$only" = linux ] || [ "$only" = all ] || [ "$preflight" = 1 ] || [ -n "$push" ] || [ "$smoke" = 1 ]; } && need_linux=1

if [ "$only" = win ] || [ "$only" = all ]; then
  rm -rf "$winDir"
  unity_build Windows "$winDir" "$dev"
  find "$winDir" -maxdepth 1 -type d -name '*DontShip*' -exec rm -rf {} +
  cp "$here/TESTERS-HARDLIGHT.md" "$winDir/READ ME FIRST.txt"
  zip="$builds/$zipName-win64.zip"; rm -f "$zip"
  (cd "$winDir" && zip -r -q "$zip" .)   # zip stores forward-slash paths
  echo "Windows zip: $zip ($(du -m "$zip" | cut -f1) MB)"
fi

if [ "$need_linux" = 1 ]; then
  # The preflight and smoke run this Linux build of the same commit; the dev flag only follows an explicit --only linux --dev.
  ldev=0; [ "$only" = linux ] && ldev="$dev"
  [ "$ldev" = 1 ] && linDir="$builds/Hardlight-Dev-Linux64"
  rm -rf "$linDir"
  unity_build Linux "$linDir" "$ldev"
fi
linExe="$linDir/Metr0niks-Hardlight.x86_64"

[ "$smoke" = 1 ] && bash "$here/smoke.sh" --lan --exe "$linExe"

# The pre-itch preflight: always before a push, or on its own with --preflight.
if [ "$preflight" = 1 ] || [ -n "$push" ]; then
  bash "$here/preflight.sh" --exe "$linExe" || { echo "Preflight NO-GO; nothing pushed. See unity/Builds/preflight/report.md" >&2; exit 1; }
fi

# Opt-in upload to itch.io. Push to a restricted page; making it public is kr0's call. butler reads BUTLER_API_KEY or a prior login.
if [ -n "$push" ]; then
  butler="${BUTLER:-$(command -v butler || true)}"
  [ -x "$butler" ] || { echo "butler not found (set BUTLER= or put it on PATH)" >&2; exit 1; }
  target="$push"; case "$push" in *:*) ;; *) target="$push:windows";; esac
  [ "$only" = win ] || [ "$only" = all ] || { echo "--push needs the Windows build (--only win or all)" >&2; exit 1; }
  "$butler" push "$winDir" "$target" --userversion "$stamp-$sha"
  echo "Pushed $stamp-$sha to $target."
fi
