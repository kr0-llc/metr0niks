#!/usr/bin/env bash
# Ubuntu port of build.ps1: builds Hardlight Raid for testers (Windows zip) and a Linux player for preflight/smoke.
#   bash tools/playtest/build.sh                         # Windows build + zip (unity/Builds/Metr0niks-Hardlight-win64.zip)
#   bash tools/playtest/build.sh --only linux            # just the Linux player (what preflight.sh and smoke.sh run)
#   bash tools/playtest/build.sh --only mac              # macOS universal (Intel + Apple Silicon) Mono app + zip; needs the mac-mono module
#   bash tools/playtest/build.sh --dev                   # DEVELOPMENT build with the dev console; never for testers
#   bash tools/playtest/build.sh --preflight             # build Windows + Linux, run preflight.sh on the Linux build
#   bash tools/playtest/build.sh --smoke                 # also run smoke.sh (two Linux copies, LAN) on the Linux build
#   add --preflight-seconds N to run the preflight for N seconds instead of its default
#   add --dry-run to print the Unity, zip, smoke, preflight and butler commands instead of running them
#   bash tools/playtest/build.sh --push USER/GAME[:CHANNEL]   # preflight first (NO-GO refuses), then butler push of the Windows folder
#   bash tools/playtest/build.sh --only mac --push USER/GAME:mac-hardlight   # same, pushing the Mac folder instead
# Env: UNITY (Editor binary), BUTLER (butler binary), BUTLER_API_KEY (or a prior `butler login`).
# Close the Editor on this project first (batch mode needs the project lock), or run it from a second worktree.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
project="$repo/unity"; builds="$project/Builds"
UNITY="${UNITY:-/home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity}"
only=win dev=0 preflight=0 smoke=0 push="" dry=0 pfsecs=""
while [ $# -gt 0 ]; do
  case "$1" in
    --only) only="$2"; shift 2;;
    --dev) dev=1; shift;;
    --preflight) preflight=1; shift;;
    --smoke) smoke=1; shift;;
    --preflight-seconds) pfsecs="$2"; shift 2;;   # run length for preflight.sh (its own default when unset)
    --push) push="$2"; shift 2;;
    --dry-run) dry=1; shift;;   # print the Unity, zip, smoke, preflight and butler commands instead of running them
    -h|--help) sed -n 2,14p "$0"; exit 0;;
    *) echo "unknown argument: $1" >&2; exit 2;;
  esac
done
case "$only" in win|linux|mac|all) ;; *) echo "--only must be win, linux, mac or all" >&2; exit 2;; esac
[ "$dry" = 1 ] || [ -x "$UNITY" ] || { echo "Unity not found at $UNITY (set UNITY=)" >&2; exit 1; }
cls=Hardlight.Runtime.HardlightBuild
sha="$(git -C "$repo" rev-parse --short HEAD)"
buildId="$(date +%Y-%m-%d).$sha"   # computed once: both builds and the preflight must carry the same id
stamp="$(date +%Y%m%d-%H%M)"
# run CMD...: runs it, or in --dry-run prints it
run() { if [ "$dry" = 1 ]; then printf 'DRY:'; printf ' %q' "$@"; echo; else "$@"; fi; }
# --push preconditions, checked before any Unity build so a bad call fails in seconds
butler=""
if [ -n "$push" ]; then
  [ "$dev" = 0 ] || { echo "--push with --dev would ship the development build (dev console); refused" >&2; exit 2; }
  case "$only" in win|mac) ;; *) echo "--push ships one platform: --only win or --only mac" >&2; exit 2;; esac
  case "$push" in */*) ;; *) echo "--push wants USER/GAME[:CHANNEL]" >&2; exit 2;; esac
  case "$push" in *:) echo "--push has an empty channel" >&2; exit 2;; esac
  butler="${BUTLER:-$(command -v butler || true)}"
  if [ "$dry" = 1 ]; then [ -n "$butler" ] || butler=butler
  else [ -n "$butler" ] && [ -x "$butler" ] || { echo "butler not found (set BUTLER= or put it on PATH)" >&2; exit 1; }; fi
  dirty="$(git -C "$repo" status --porcelain -- . ':!unity/Builds')"
  if [ -n "$dirty" ]; then
    if [ "$dry" = 1 ]; then echo "DRY: a real --push would refuse this dirty tree:"; echo "$dirty" | head -5
    else echo "--push needs a clean tree (uncommitted changes would ship under commit $sha):" >&2; echo "$dirty" >&2; exit 1; fi
  fi
fi
mkdir -p "$builds"
dirName=Hardlight; zipName=Metr0niks-Hardlight
if [ "$dev" = 1 ]; then dirName=Hardlight-Dev; zipName=Metr0niks-Hardlight-DEV; fi

# unity_build METHOD OUTDIR DEV(0|1)
unity_build() {
  local method="$1" out="$2" isdev="$3" log="$builds/build-$1-$stamp.log"
  echo "Building $method -> $out (log: $log)"
  local args=(-batchmode -quit -projectPath "$project" -logFile "$log" -executeMethod "$cls.$method" -buildOutput "$out" -hlBuildId "$buildId")
  [ "$isdev" = 1 ] && args+=(-hlDevBuild)
  if [ "$dry" = 1 ]; then run "$UNITY" "${args[@]}"; return 0; fi
  local rc=0; "$UNITY" "${args[@]}" || rc=$?
  if [ "$rc" != 0 ]; then
    echo "Unity build $method FAILED (exit $rc); see $log" >&2; tail -n 30 "$log" >&2 || true; exit 1
  fi
  grep -E '(NETPOC|HLBUILD)' "$log" || true
}

winDir="$builds/$dirName-Win64"; linDir="$builds/$dirName-Linux64"; macDir="$builds/$dirName-Mac"
need_linux=0
{ [ "$only" = linux ] || [ "$only" = all ] || [ "$preflight" = 1 ] || [ -n "$push" ] || [ "$smoke" = 1 ]; } && need_linux=1

# The performance and bug report note every tester zip carries (Mac performance plan, kr0 2026-11-15)
readme_perf() {
  cat <<'TXT'

## If it stutters, or something breaks

- If it stutters: Settings > VSync (on), Render scale (75% or 50%). Settings > Show FPS monitor shows the frame times.
- Report a bug: Settings > Keep performance log (optional, stays on this computer), play until it happens, then Settings > Report a bug.
  Type what happened and press Save. The game writes a zip and opens its folder. Send that zip to kr0. Nothing is uploaded.
- Where the files live:
  Mac: ~/Library/Logs/kr0/Metr0niks Hardlight Raid/Player.log; reports in ~/Library/Application Support/kr0/Metr0niks Hardlight Raid/bug-reports/
  Windows: %USERPROFILE%\AppData\LocalLow\kr0\Metr0niks Hardlight Raid\ (Player.log, bug-reports\)
  Linux: ~/.config/unity3d/kr0/Metr0niks Hardlight Raid/ (Player.log, bug-reports/)
TXT
}

if [ "$only" = win ] || [ "$only" = all ]; then
  run rm -rf "$winDir"
  unity_build Windows "$winDir" "$dev"
  zip="$builds/$zipName-win64.zip"
  if [ "$dry" = 1 ]; then echo "DRY: drop *DontShip* from $winDir, copy TESTERS-HARDLIGHT.md as READ ME FIRST.txt, (cd $winDir && zip -r -q $zip .)"
  else
    find "$winDir" -maxdepth 1 -type d -name '*DontShip*' -exec rm -rf {} +
    cp "$here/TESTERS-HARDLIGHT.md" "$winDir/READ ME FIRST.txt"
    readme_perf >> "$winDir/READ ME FIRST.txt"
    rm -f "$zip"
    (cd "$winDir" && zip -r -q "$zip" .)   # zip stores forward-slash paths
    echo "Windows zip: $zip ($(du -m "$zip" | cut -f1) MB)"
  fi
fi

if [ "$only" = mac ] || [ "$only" = all ]; then
  run rm -rf "$macDir"
  unity_build MacOS "$macDir" "$dev"
  zip="$builds/$zipName-mac.zip"
  if [ "$dry" = 1 ]; then echo "DRY: drop *DontShip* from $macDir, copy TESTERS-HARDLIGHT.md as READ ME FIRST.txt, (cd $macDir && zip -r -y -q $zip .)"
  else
    find "$macDir" -maxdepth 1 -type d -name '*DontShip*' -exec rm -rf {} +
    chmod +x "$macDir"/*.app/Contents/MacOS/*   # the exec bit must survive into the zip and the butler push
    cp "$here/TESTERS-HARDLIGHT.md" "$macDir/READ ME FIRST.txt"
    readme_perf >> "$macDir/READ ME FIRST.txt"
    rm -f "$zip"
    (cd "$macDir" && zip -r -y -q "$zip" .)   # -y keeps any symlinks inside the .app as links
    echo "Mac zip: $zip ($(du -m "$zip" | cut -f1) MB)"
  fi
fi

if [ "$need_linux" = 1 ]; then
  # The preflight and smoke run this Linux build of the same commit; the dev flag only follows an explicit --only linux --dev.
  ldev=0; [ "$only" = linux ] && ldev="$dev"
  [ "$ldev" = 1 ] && linDir="$builds/Hardlight-Dev-Linux64"
  run rm -rf "$linDir"
  unity_build Linux "$linDir" "$ldev"
fi
linExe="$linDir/Metr0niks-Hardlight.x86_64"

[ "$smoke" = 1 ] && { run bash "$here/smoke.sh" --lan --exe "$linExe" || exit 1; }

# The pre-itch preflight: always before a push, or on its own with --preflight. The Linux player stands in for the Windows
# one: same commit, same build id (preflight.sh fails if player.json's build differs from HL_EXPECT_BUILD), clean tree.
if [ "$preflight" = 1 ] || [ -n "$push" ]; then
  if [ "$dry" = 1 ]; then echo "DRY: HL_EXPECT_BUILD=$buildId bash $here/preflight.sh --exe $linExe${pfsecs:+ --seconds $pfsecs}"
  else HL_EXPECT_BUILD="$buildId" bash "$here/preflight.sh" --exe "$linExe" ${pfsecs:+--seconds "$pfsecs"} || { echo "Preflight NO-GO; nothing pushed. See unity/Builds/preflight/report.md" >&2; exit 1; }; fi
fi

# Opt-in upload to itch.io, only after the preflight. Push to a restricted page; making it public is kr0's call.
# butler reads BUTLER_API_KEY or a prior login.
if [ -n "$push" ]; then
  pushDir="$winDir"; [ "$only" = mac ] && pushDir="$macDir"
  target="$push"; case "$push" in *:*) ;; *) target="$push:$([ "$only" = mac ] && echo mac || echo windows)";; esac
  if [ "$dry" = 1 ]; then run "$butler" push "$pushDir" "$target" --userversion "$stamp-$sha"; echo "DRY: would report Pushed $stamp-$sha to $target."
  else
    "$butler" push "$pushDir" "$target" --userversion "$stamp-$sha" || { echo "butler push FAILED (exit $?); nothing is marked pushed" >&2; exit 1; }
    echo "Pushed $stamp-$sha to $target."
  fi
fi
