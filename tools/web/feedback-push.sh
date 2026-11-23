#!/usr/bin/env bash
# Pushes new player feedback (the game's feedback button, every surface) from kr0-linux to main, so cloud threads and the
# "Metr0niks Review Desk submit" scheduled task can triage it (tools/web/README.md "feedback:push").
# Run by metr0niks-feedback-push.timer every 15 minutes, or by hand: systemctl --user start metr0niks-feedback-push.service
# Uses its own clone (HL_FEEDBACK_CLONE, default ~/Developer/Metr0niks-feedback); never touches kr0's checkout or the deploy clone.
# Local commits that failed to push are kept and pushed on the next run (rebase, never reset), because pull marks reports "pulled".
set -uo pipefail
clone="${HL_FEEDBACK_CLONE:-$HOME/Developer/Metr0niks-feedback}"
remote="${HL_DEPLOY_REMOTE:-git@github.com:kr0-llc/metr0niks.git}"
data="${HL_WEB_DATA:-$HOME/.local/share/metr0niks-web}"
mkdir -p "$data"
exec 9>"$data/feedback-push.lock"
flock -n 9 || { echo "another feedback push is running"; exit 0; }
if [ ! -d "$clone/.git" ]; then
  git clone --reference "${HL_DEPLOY_REFERENCE:-$HOME/Developer/Metr0niks}" "$remote" "$clone" || exit 1
fi
cd "$clone" || exit 1
git remote set-url origin "$remote"
git checkout --quiet main 2>/dev/null || git checkout --quiet -B main origin/main
git fetch --quiet origin main || { echo "git fetch failed"; exit 1; }
git rebase --quiet origin/main || { git rebase --abort; echo "rebase failed; leaving local commits for a person"; exit 1; }
# Firebase players first (TDD-D53): Firestore intake -> the data folder; a failure (no login, Firestore off) never stops the push.
node tools/web/firebase-pull.mjs || echo "firebase:pull skipped"
out="$(node tools/web/feedback-pull.mjs)" || { echo "pull failed: $out"; exit 1; }
echo "$out"
git add feedback/human/web
if ! git diff --cached --quiet; then
  n="$(git diff --cached --name-only -- 'feedback/human/web/*/report.md' | wc -l)"
  git -c user.name="${HL_FEEDBACK_NAME:-kr0-linux feedback}" -c user.email="${HL_FEEDBACK_EMAIL:-feedback@kr0-linux.local}" \
    commit --quiet -m "Feedback: push $n new player report(s) from the game server" -m "Triaged and routed by the Review Desk submit task (npm run feedback:route)."
fi
[ "$(git rev-list --count origin/main..main)" = 0 ] && exit 0
for i in 1 2 3 4; do
  git push --quiet origin main && { echo "pushed"; exit 0; }
  sleep $((2 ** i)); git fetch --quiet origin main && git rebase --quiet origin/main || { git rebase --abort; exit 1; }
done
echo "push failed; will retry next run"; exit 1
