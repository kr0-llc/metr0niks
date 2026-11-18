#!/usr/bin/env bash
# Auto deploy of the latest main to the local web server (see tools/web/README.md "Auto deploy"). Run by the systemd timer
# metr0niks-autodeploy.timer every 10 minutes, or by hand: systemctl --user start metr0niks-autodeploy.service
# Thin on purpose: the decisions (changed paths, retries, Editor cap, release pruning, link swap) live in tools/web/deploy-lib.mjs.
# Env: HL_DEPLOY_CLONE (default ~/Developer/Metr0niks-web, a throwaway clone that this script resets to origin/main), HL_DEPLOY_DIR.
set -uo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
clone="${HL_DEPLOY_CLONE:-$HOME/Developer/Metr0niks-web}"
deploy="${HL_DEPLOY_DIR:-$HOME/.local/share/metr0niks-web/deploy}"
remote="${HL_DEPLOY_REMOTE:-git@github.com:kr0-llc/metr0niks.git}"
mkdir -p "$deploy/logs"
exec 9>"$deploy/autodeploy.lock"
flock -n 9 || { echo "another autodeploy is running; leaving it alone"; exit 0; }

if [ ! -d "$clone/.git" ]; then
  echo "creating deploy clone $clone"
  git clone --reference "${HL_DEPLOY_REFERENCE:-$HOME/Developer/Metr0niks}" "$remote" "$clone" || exit 1
fi
cd "$clone" || exit 1
git remote set-url origin "$remote"
git fetch --quiet origin main || { echo "git fetch failed"; exit 1; }
head="$(git rev-parse origin/main)"
tool="$here/deploy-state.mjs"    # this script runs from $deploy/bin, a copy refreshed after every build, so a reset of the clone never changes it mid-run
last="$(node -e 'try{console.log(JSON.parse(require("fs").readFileSync(process.argv[1],"utf8")).commit||"")}catch{console.log("")}' "$deploy/state.json")"
changed=1
if [ -n "$last" ] && git cat-file -e "$last^{commit}" 2>/dev/null; then
  git diff --quiet "$last" "$head" -- unity/Assets unity/Packages unity/ProjectSettings && changed=0
fi
editors="$(node "$tool" editors "$clone/unity")"
verdict="$(node "$tool" decide "$deploy" "$head" "$changed" "$editors")"
echo "origin/main ${head:0:8}: $verdict"
[ "$verdict" = build ] || exit 0

git reset --hard --quiet "$head" && git clean -fdq -e unity/Library -e unity/Builds   # throwaway clone: drop whatever Unity rewrote
log="$deploy/logs/$(date +%Y%m%d-%H%M%S)-${head:0:8}.log"
start=$SECONDS
if bash tools/web/build.sh >"$log" 2>&1; then
  node "$tool" publish "$deploy" "$clone/unity/Builds/Hardlight-WebGL" "$head" "$((SECONDS - start))" "$log" && ok=1 || ok=0
else ok=0; fi
if [ "$ok" = 1 ]; then
  # refresh the stable copy of the deploy tools (atomic rename: a running copy keeps its old inode)
  for f in autodeploy.sh deploy-lib.mjs deploy-state.mjs; do
    [ -f "tools/web/$f" ] && [ "$here" = "$deploy/bin" ] && cp "tools/web/$f" "$here/.$f.new" && mv -f "$here/.$f.new" "$here/$f"
  done
  # the server runs from this clone: pick up a changed serve.mjs or dashboard
  if [ -z "$last" ] || ! git diff --quiet "$last" "$head" -- tools/web 2>/dev/null; then
    systemctl --user try-restart metr0niks-web.service metr0niks-dashboard.service || true
  fi
  exit 0
fi
node "$tool" fail "$deploy" "$head" "$((SECONDS - start))" "$log"
tail -n 20 "$log" >&2; exit 1
