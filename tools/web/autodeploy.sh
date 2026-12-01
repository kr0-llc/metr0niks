#!/usr/bin/env bash
# Auto deploy of the latest main to the local web server (see tools/web/README.md "Auto deploy"). Run by the systemd timer
# metr0niks-autodeploy.timer every 10 minutes, or by hand: systemctl --user start metr0niks-autodeploy.service
# Thin on purpose: the decisions (changed paths, retries, free-memory floor, release pruning, link swap) live in tools/web/deploy-lib.mjs.
# Env: HL_DEPLOY_CLONE (default ~/Developer/Metr0niks-web, a throwaway clone that this script resets to origin/main), HL_DEPLOY_DIR,
#   HL_ITCH_TARGET (default kr0nies/metr0niks), HL_DEPLOY_DRY=1 (print the verdict, build and push nothing, restart nothing).
# Never the same thing twice (kr0 2026-12-01): the commit already on itch (`butler status`, both channels, or the last pushed commit
# in $deploy/itch-commit when butler can't answer) is skipped, and so is any newer commit that changes no Unity input since it.
set -uo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
clone="${HL_DEPLOY_CLONE:-$HOME/Developer/Metr0niks-web}"
deploy="${HL_DEPLOY_DIR:-$HOME/.local/share/metr0niks-web/deploy}"
remote="${HL_DEPLOY_REMOTE:-git@github.com:kr0-llc/metr0niks.git}"
mkdir -p "$deploy/logs"
exec 9>"$deploy/autodeploy.lock"
flock -n 9 || { echo "another autodeploy is running; leaving it alone"; exit 0; }

if [ ! -e "$clone/.git" ]; then
  echo "creating deploy clone $clone"
  git clone --reference "${HL_DEPLOY_REFERENCE:-$HOME/Developer/Metr0niks}" "$remote" "$clone" || exit 1
fi
cd "$clone" || exit 1
git remote set-url origin "$remote"
git fetch --quiet origin main || { echo "git fetch failed"; exit 1; }
head="$(git rev-parse origin/main)"
git reset --hard --quiet "$head" && git clean -fdq -e unity/Library -e unity/Builds   # throwaway clone: follow main, drop whatever Unity rewrote
# Stable copies in $deploy/bin: the script and the server must not change under a running process. Refreshed only once the deploy tools exist on main.
if [ -f tools/web/deploy-lib.mjs ] && [ "$here" = "$deploy/bin" ]; then
  for f in autodeploy.sh deploy-lib.mjs deploy-state.mjs serve.mjs landing.html; do
    cmp -s "tools/web/$f" "$here/$f" || { cp "tools/web/$f" "$here/.$f.new" && mv -f "$here/.$f.new" "$here/$f"; }   # atomic rename: a running copy keeps its old inode
  done
fi
dry="${HL_DEPLOY_DRY:-0}"
# serve.mjs and the dashboard changed on main (tools/web tree hash differs from the last one served): restart both units
tree="$(git rev-parse HEAD:tools/web 2>/dev/null)"
if [ "$dry" != 1 ] && [ -n "$tree" ] && [ "$tree" != "$(cat "$deploy/tools-tree" 2>/dev/null)" ]; then
  systemctl --user try-restart metr0niks-web.service metr0niks-dashboard.service && echo "$tree" > "$deploy/tools-tree"
fi
tool="$here/deploy-state.mjs"    # this script runs from $deploy/bin (a copy refreshed from main on each run), so a reset of the clone never changes it mid-run
last="$(node -e 'try{console.log(JSON.parse(require("fs").readFileSync(process.argv[1],"utf8")).commit||"")}catch{console.log("")}' "$deploy/state.json")"
itch="${HL_ITCH_TARGET:-kr0nies/metr0niks}"
onItch="$(timeout 120 "${BUTLER:-butler}" status "$itch" 2>/dev/null | node "$tool" itch)"
[ -n "$onItch" ] || onItch="$(cat "$deploy/itch-commit" 2>/dev/null)"
if [ -n "$onItch" ] && full="$(git rev-parse --verify --quiet "$onItch^{commit}")"; then
  if [ "$full" = "$head" ]; then echo "origin/main ${head:0:8}: skip already on itch ($itch)"; exit 0; fi
  last="$full"   # compare with what players have, not with the last local build
fi
changed=1
if [ -n "$last" ] && git cat-file -e "$last^{commit}" 2>/dev/null; then
  git diff --quiet "$last" "$head" -- unity/Assets unity/Packages unity/ProjectSettings && changed=0
fi
editors="$(node "$tool" editors "$clone/unity")"
verdict="$(node "$tool" decide "$deploy" "$head" "$changed" "$editors")"
echo "origin/main ${head:0:8}: $verdict${onItch:+ (itch has ${onItch:0:9})}"
[ "$dry" = 1 ] && { echo "dry run: nothing built or pushed"; exit 0; }
[ "$verdict" = build ] || exit 0

log="$deploy/logs/$(date +%Y%m%d-%H%M%S)-${head:0:8}.log"
start=$SECONDS
# nice 10: parallel multi-platform build (Windows, Linux, WebGL), preflight gate, and itch.io push
if nice -n 10 bash tools/playtest/build.sh --parallel --with-web --push "${HL_ITCH_TARGET:-kr0nies/metr0niks}" >"$log" 2>&1; then
  git rev-parse --short "$head" > "$deploy/itch-commit"   # build.sh pushed both channels: remember what itch has
  node "$tool" publish "$deploy" "$clone/unity/Builds/Hardlight-WebGL" "$head" "$((SECONDS - start))" "$log" && ok=1 || ok=0
else ok=0; fi
if [ "$ok" = 1 ]; then
  # Firebase (TDD-D53; kr0 2026-11-23: "yes do that"): the same release goes to https://metr0niks.web.app. Needs the firebase-tools
  # login of this user; a failure is logged and never fails the local deploy (kr0-home already serves the new build).
  # HL_FIREBASE_DEPLOY=0 turns it off.
  if [ "${HL_FIREBASE_DEPLOY:-1}" != 0 ] && [ -f "$clone/webapp/stage.mjs" ]; then
    fb="$deploy/logs/$(date +%Y%m%d-%H%M%S)-${head:0:8}-firebase.log"
    if node "$clone/webapp/stage.mjs" "$deploy/current" >"$fb" 2>&1 &&
       (cd "$clone/webapp" && timeout 1800 npx -y firebase-tools deploy --only hosting --project "${HL_FIREBASE_PROJECT:-metr0niks}" --non-interactive) >>"$fb" 2>&1; then
      echo "$(date -u +%Y-%m-%dT%H:%M:%S.000Z) firebase ${head:0:8} deployed to metr0niks.web.app" >>"$deploy/deploy.log"
    else
      echo "$(date -u +%Y-%m-%dT%H:%M:%S.000Z) firebase ${head:0:8} FAILED (see $fb)" >>"$deploy/deploy.log"
    fi
    rm -rf "$clone/webapp/public"
  fi
  exit 0
fi
node "$tool" fail "$deploy" "$head" "$((SECONDS - start))" "$log"
tail -n 20 "$log" >&2; exit 1
