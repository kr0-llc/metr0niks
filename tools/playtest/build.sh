#!/usr/bin/env bash
# Ubuntu port of build.ps1: builds Hardlight Raid for testers (Windows zip) and a Linux player for preflight/smoke.
#   bash tools/playtest/build.sh                         # Windows build + zip (unity/Builds/Metr0niks-Hardlight-win64.zip)
#   bash tools/playtest/build.sh --only linux            # just the Linux player (what preflight.sh and smoke.sh run)
#   bash tools/playtest/build.sh --only mac              # macOS universal (Intel + Apple Silicon) Mono app + zip; needs the mac-mono module
#   bash tools/playtest/build.sh --only mac --sign       # ...then sign, notarize and staple it (tools/macsign/README.md); a Mac --push needs it
#   bash tools/playtest/build.sh --parallel              # parallel multi-platform build (Windows + Linux in target-pinned worktrees)
#   bash tools/playtest/build.sh --parallel --with-web   # parallel build of Windows, Linux, and WebGL
#   bash tools/playtest/build.sh --dev                   # DEVELOPMENT build with the dev console; never for testers
#   HL_PUBLIC_CONSOLE=1 bash tools/playtest/build.sh     # a release build with the short public dev console (backquote): help, clear, killall, wave, stop, op (kr0 2026-12-01)
#   bash tools/playtest/build.sh --preflight             # build Windows + Linux, run preflight.sh on the Linux build
#   bash tools/playtest/build.sh --smoke                 # also run smoke.sh (two Linux copies, LAN) on the Linux build
#   add --preflight-seconds N to run the preflight for N seconds instead of its default
#   add --dry-run to print the Unity, zip, smoke, preflight and butler commands instead of running them
#   bash tools/playtest/build.sh --push USER/GAME[:CHANNEL]   # preflight first (NO-GO refuses), then butler push
# Env: UNITY (the Unity CLI command, default `unity`), BUTLER (butler binary), BUTLER_API_KEY (or a prior `butler login`).
# Close the Editor on this project first (batch mode needs the project lock), or run it from a second worktree.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
project="$repo/unity"; builds="$project/Builds"
UNITY="${UNITY:-unity}"
only=win sign=0 dev=0 preflight=0 smoke=0 push="" dry=0 pfsecs="" parallel=0 with_web=0
while [ $# -gt 0 ]; do
  case "$1" in
    --only) only="$2"; shift 2;;
    --dev) dev=1; shift;;
    --sign) sign=1; shift;;   # Mac: sign, notarize, staple (tools/macsign)
    --parallel) parallel=1; only=all; shift;;
    --with-web) with_web=1; shift;;
    --preflight) preflight=1; shift;;
    --smoke) smoke=1; shift;;
    --preflight-seconds) pfsecs="$2"; shift 2;;   # run length for preflight.sh (its own default when unset)
    --push) push="$2"; shift 2;;
    --dry-run) dry=1; shift;;   # print the Unity, zip, smoke, preflight and butler commands instead of running them
    -h|--help) sed -n 2,17p "$0"; exit 0;;
    *) echo "unknown argument: $1" >&2; exit 2;;
  esac
done
case "$only" in win|linux|mac|all) ;; *) echo "--only must be win, linux, mac or all" >&2; exit 2;; esac
[ "$dry" = 1 ] || command -v "$UNITY" >/dev/null || { echo "Unity CLI not found: $UNITY (set UNITY=)" >&2; exit 1; }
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
  case "$only" in win|mac|linux|all) ;; *) echo "--push ships win, linux, mac, or all" >&2; exit 2;; esac
  case "$push" in */*) ;; *) echo "--push wants USER/GAME[:CHANNEL]" >&2; exit 2;; esac
  case "$push" in *:) echo "--push has an empty channel" >&2; exit 2;; esac
  if [ "$only" = mac ] && [ "$sign" = 0 ] && [ "${HL_MAC_UNSIGNED:-0}" != 1 ]; then echo "--push of the Mac build needs --sign (HL_MAC_UNSIGNED=1 to ship it unsigned)" >&2; exit 2; fi
  if [ "$sign" = 1 ] && [ "$dry" = 0 ]; then bash "$repo/tools/macsign/macsign.sh" status >/dev/null || { echo "--sign: signing setup incomplete; run bash tools/macsign/macsign.sh status" >&2; exit 1; }; fi
  butler="${BUTLER:-$(command -v butler || true)}"
  if [ "$dry" = 1 ]; then [ -n "$butler" ] || butler=butler
  else [ -n "$butler" ] && [ -x "$butler" ] || { echo "butler not found (set BUTLER= or put it on PATH)" >&2; exit 1; }; fi
  dirty="$(git -C "$repo" status --porcelain -- . ':!unity/Builds')"
  if [ -n "$dirty" ] && [ "$parallel" = 0 ]; then
    if [ "$dry" = 1 ]; then echo "DRY: a real --push would refuse this dirty tree:"; echo "$dirty" | head -5
    else echo "--push needs a clean tree (uncommitted changes would ship under commit $sha):" >&2; echo "$dirty" >&2; exit 1; fi
  fi
fi
mkdir -p "$builds"
dirName=Hardlight; zipName=Metr0niks-Hardlight
if [ "$dev" = 1 ]; then dirName=Hardlight-Dev; zipName=Metr0niks-Hardlight-DEV; fi

# unity_build METHOD OUTDIR DEV(0|1) [PROJECT_DIR] [LOGFILE]
unity_build() {
  local method="$1" out="$2" isdev="$3" proj="${4:-$project}" log="${5:-$builds/build-$1-$stamp.log}"
  echo "Building $method -> $out (project: $proj, log: $log)"
  local tgt=StandaloneWindows64 extra="-hlBuildId $buildId"
  case "$method" in Linux) tgt=StandaloneLinux64;; MacOS) tgt=StandaloneOSX;; WebGL) tgt=WebGL; extra+=" -hlWebHosted";; esac
  [ "$isdev" = 1 ] && extra+=" -hlDevBuild"
  [ "${HL_PUBLIC_CONSOLE:-0}" = 1 ] && [ "$isdev" != 1 ] && extra+=" -hlPublicConsole"   # kr0 2026-12-01: a release build with the short public dev console (backquote)
  # `unity build` reads the Editor version from the project; --allow-dirty-build because the --push guard above already checks the tree.
  local args=(build "$proj" --target "$tgt" --execute-method "$cls.$method" --output-path "$out" --log-file "$log" --no-tail --allow-dirty-build --non-interactive --no-banner --args "$extra")
  if [ "$dry" = 1 ]; then run "$UNITY" "${args[@]}"; return 0; fi
  local rc=0; "$UNITY" "${args[@]}" || rc=$?
  if [ "$rc" != 0 ]; then
    echo "Unity build $method FAILED (exit $rc); see $log" >&2; tail -n 30 "$log" >&2 || true; return $rc
  fi
  grep -E '(NETPOC|HLBUILD)' "$log" || true
  return 0
}

# Packs: the baked Neon ad kit in, the _DLNK link out for the build and back on exit (QA 2026-12-07 Q2; tools/packs/build-packs.sh).
. "$repo/tools/packs/build-packs.sh"; trap restore_packs EXIT

winDir="$builds/$dirName-Win64"; linDir="$builds/$dirName-Linux64"; macDir="$builds/$dirName-Mac"
need_linux=0
{ [ "$only" = linux ] || [ "$only" = all ] || [ "$preflight" = 1 ] || [ -n "$push" ] || [ "$smoke" = 1 ]; } && need_linux=1

# Every player folder carries READ ME FIRST.txt (TESTERS-HARDLIGHT.md: install per platform, first game, controls, co-op, bugs;
# kr0 2026-12-01: someone new plays within 5 minutes). readme DIR copies it and drops Unity's do-not-ship symbols folder.
readme() { find "$1" -maxdepth 1 -type d -name '*DontShip*' -exec rm -rf {} +; cp "$here/TESTERS-HARDLIGHT.md" "$1/READ ME FIRST.txt"; }

if [ "$parallel" = 1 ]; then
  winWorktree="${HL_BUILD_WIN:-$HOME/Developer/Metr0niks-build-win}"
  linWorktree="${HL_BUILD_LINUX:-$HOME/Developer/Metr0niks-build-linux}"
  webWorktree="${HL_BUILD_WEB:-$HOME/Developer/Metr0niks-web}"

  echo "=== Parallel Multi-Platform Build: $buildId ($sha) ==="
  echo "  Windows worktree: $winWorktree"
  echo "  Linux worktree:   $linWorktree"
  [ "$with_web" = 1 ] && echo "  WebGL worktree:   $webWorktree"

  # Sync worktrees to $sha
  for wt in "$winWorktree" "$linWorktree"; do
    if [ ! -d "$wt" ]; then
      echo "Creating $wt at $sha..."
      git -C "$repo" worktree add --detach "$wt" "$sha"
    else
      git -C "$wt" checkout --detach "$sha" --quiet 2>/dev/null || true
      git -C "$wt" clean -fdq -e unity/Library -e unity/Builds
    fi
  done
  if [ "$with_web" = 1 ]; then
    if [ -d "$webWorktree" ]; then
      git -C "$webWorktree" checkout --detach "$sha" --quiet 2>/dev/null || true
      git -C "$webWorktree" clean -fdq -e unity/Library -e unity/Builds
    fi
  fi

  prep_packs "$winWorktree/unity" "$project"; prep_packs "$linWorktree/unity" "$project"
  if [ "$with_web" = 1 ] && [ -d "$webWorktree" ]; then prep_packs "$webWorktree/unity" "$project"; fi

  winDir="$winWorktree/unity/Builds/$dirName-Win64"
  linDir="$linWorktree/unity/Builds/$dirName-Linux64"
  webDir="$webWorktree/unity/Builds/Hardlight-WebGL"
  mkdir -p "$(dirname "$winDir")" "$(dirname "$linDir")" "$(dirname "$webDir")"
  run rm -rf "$winDir" "$linDir" "$webDir"

  pids=()
  names=()

  # 1. Windows build
  if [ "$dry" = 1 ]; then
    unity_build Windows "$winDir" "$dev" "$winWorktree/unity" "$winWorktree/unity/Builds/build-Windows-$stamp.log"
  else
    ( unity_build Windows "$winDir" "$dev" "$winWorktree/unity" "$winWorktree/unity/Builds/build-Windows-$stamp.log" ) &
    pids+=($!)
    names+=("Windows")
  fi

  # 2. Linux build
  if [ "$dry" = 1 ]; then
    unity_build Linux "$linDir" "$dev" "$linWorktree/unity" "$linWorktree/unity/Builds/build-Linux-$stamp.log"
  else
    ( unity_build Linux "$linDir" "$dev" "$linWorktree/unity" "$linWorktree/unity/Builds/build-Linux-$stamp.log" ) &
    pids+=($!)
    names+=("Linux")
  fi

  # 3. WebGL build (if requested)
  if [ "$with_web" = 1 ]; then
    if [ "$dry" = 1 ]; then
      unity_build WebGL "$webDir" "$dev" "$webWorktree/unity" "$webWorktree/unity/Builds/build-WebGL-$stamp.log"
    else
      ( unity_build WebGL "$webDir" "$dev" "$webWorktree/unity" "$webWorktree/unity/Builds/build-WebGL-$stamp.log" ) &
      pids+=($!)
      names+=("WebGL")
    fi
  fi

  # Wait for background builds
  fail_build=0
  for i in "${!pids[@]}"; do
    pid="${pids[$i]}"
    nm="${names[$i]}"
    if ! wait "$pid"; then
      echo "Parallel build for $nm FAILED (pid $pid)" >&2
      fail_build=1
    else
      echo "Parallel build for $nm SUCCEEDED"
    fi
  done
  [ "$fail_build" = 0 ] || exit 1

  [ "$dry" = 1 ] || readme "$linDir"

  # Package Windows zip
  if [ "$dry" = 1 ]; then
    echo "DRY: drop *DontShip* from $winDir, copy TESTERS-HARDLIGHT.md, zip Windows"
  else
    find "$winDir" -maxdepth 1 -type d -name '*DontShip*' -exec rm -rf {} +
    cp "$here/TESTERS-HARDLIGHT.md" "$winDir/READ ME FIRST.txt"
    zip="$winWorktree/unity/Builds/$zipName-win64.zip"
    rm -f "$zip"
    (cd "$winDir" && zip -r -q "$zip" .)
    echo "Windows zip: $zip ($(du -m "$zip" | cut -f1) MB)"
  fi

  # WebGL build id
  if [ "$with_web" = 1 ] && [ -d "$webDir" ]; then
    echo "$buildId" > "$webDir/build-id.txt"
  fi

else
  # Serial build fallback (in main project repo)
  prep_packs "$project"
  if [ "$only" = win ] || [ "$only" = all ]; then
    run rm -rf "$winDir"
    unity_build Windows "$winDir" "$dev"
    zip="$builds/$zipName-win64.zip"
    if [ "$dry" = 1 ]; then echo "DRY: drop *DontShip* from $winDir, copy TESTERS-HARDLIGHT.md as READ ME FIRST.txt, (cd $winDir && zip -r -q $zip .)"
    else
      find "$winDir" -maxdepth 1 -type d -name '*DontShip*' -exec rm -rf {} +
      cp "$here/TESTERS-HARDLIGHT.md" "$winDir/READ ME FIRST.txt"
      rm -f "$zip"
      (cd "$winDir" && zip -r -q "$zip" .)   # zip stores forward-slash paths
      echo "Windows zip: $zip ($(du -m "$zip" | cut -f1) MB)"
    fi
  fi

  if [ "$only" = mac ] || [ "$only" = all ]; then
    run rm -rf "$macDir"
    unity_build MacOS "$macDir" "$dev"
    zip="$builds/$zipName-mac.zip"
    if [ "$dry" = 1 ]; then [ "$sign" = 1 ] && echo "DRY: bash tools/macsign/macsign.sh sign $macDir/Metr0niks.app"; echo "DRY: drop *DontShip* from $macDir, copy TESTERS-HARDLIGHT.md as READ ME FIRST.txt, (cd $macDir && zip -r -y -q $zip .)"
    else
      find "$macDir" -maxdepth 1 -type d -name '*DontShip*' -exec rm -rf {} +
      chmod +x "$macDir"/*.app/Contents/MacOS/*   # the exec bit must survive into the zip and the butler push
      [ "$sign" = 1 ] && bash "$repo/tools/macsign/macsign.sh" sign "$macDir/Metr0niks.app"   # Developer ID, notarized, stapled
      cp "$here/TESTERS-HARDLIGHT.md" "$macDir/READ ME FIRST.txt"
      rm -f "$zip"
      (cd "$macDir" && zip -r -y -q "$zip" .)   # -y keeps any symlinks inside the .app as links
      echo "Mac zip: $zip ($(du -m "$zip" | cut -f1) MB)"
    fi
  fi

  if [ "$need_linux" = 1 ]; then
    ldev=0; [ "$only" = linux ] && ldev="$dev"
    [ "$ldev" = 1 ] && linDir="$builds/Hardlight-Dev-Linux64"
    run rm -rf "$linDir"
    unity_build Linux "$linDir" "$ldev"
    [ "$dry" = 1 ] || readme "$linDir"
  fi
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
  case "$push" in
    *:*)
      pushDir="$winDir"; [ "$only" = mac ] && pushDir="$macDir"; [ "$only" = linux ] && pushDir="$linDir"
      target="$push"
      if [ "$dry" = 1 ]; then run "$butler" push "$pushDir" "$target" --userversion "$stamp-$sha"; echo "DRY: would report Pushed $stamp-$sha to $target."
      else
        "$butler" push "$pushDir" "$target" --userversion "$stamp-$sha" || { echo "butler push FAILED (exit $?); nothing is marked pushed" >&2; exit 1; }
        echo "Pushed $stamp-$sha to $target."
      fi
      ;;
    *)
      targetBase="$push"
      if [ "$only" = win ] || [ "$only" = all ] || [ "$parallel" = 1 ]; then
        echo "Pushing Windows to $targetBase:windows-hardlight..."
        if [ "$dry" = 1 ]; then run "$butler" push "$winDir" "$targetBase:windows-hardlight" --userversion "$stamp-$sha"
        else "$butler" push "$winDir" "$targetBase:windows-hardlight" --userversion "$stamp-$sha"; fi
      fi
      if [ "$need_linux" = 1 ] || [ "$only" = linux ] || [ "$only" = all ] || [ "$parallel" = 1 ]; then
        echo "Pushing Linux to $targetBase:linux-hardlight..."
        if [ "$dry" = 1 ]; then run "$butler" push "$linDir" "$targetBase:linux-hardlight" --userversion "$stamp-$sha"
        else "$butler" push "$linDir" "$targetBase:linux-hardlight" --userversion "$stamp-$sha"; fi
      fi
      # WebGL: ONLY on webapp (never pushed to itch per kr0 directive)
      if [ "$with_web" = 1 ] && [ -d "${webDir:-}" ]; then
        # Off by default since kr0 2026-12-01: the web release is its own manual step (npm run web:deploy). HL_FIREBASE_DEPLOY=1 for one run.
        if [ "${HL_FIREBASE_DEPLOY:-0}" = 1 ] && [ -f "$repo/webapp/stage.mjs" ]; then
          echo "Deploying WebGL to Firebase Hosting (metr0niks.web.app)..."
          if [ "$dry" = 1 ]; then
            echo "DRY: node $repo/webapp/stage.mjs $webDir && (cd $repo/webapp && firebase deploy --only hosting)"
          else
            node "$repo/webapp/stage.mjs" "$webDir"
            (cd "$repo/webapp" && timeout 1800 npx -y firebase-tools deploy --only hosting --project "${HL_FIREBASE_PROJECT:-metr0niks}" --non-interactive)
            rm -rf "$repo/webapp/public"
          fi
        fi
      fi
      echo "Release push complete ($stamp-$sha)."
      ;;
  esac
fi
