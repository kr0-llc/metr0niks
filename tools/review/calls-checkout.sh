#!/usr/bin/env bash
# A small checkout of main for the Review Desk routine (kr0 2026-12-07): a cloud run has no shell on kr0-linux and a full
# clone times out, so it clones commits and trees only (45 days, for the fixed-report check), checks out the folders the
# slim desk reads, then the images the page embeds. About 20 s. Usage: bash calls-checkout.sh <dir>  (then cd <dir>)
set -euo pipefail
dir="${1:?usage: calls-checkout.sh <dir>}"
export GIT_TERMINAL_PROMPT=0
command -v gh >/dev/null && gh auth setup-git >/dev/null 2>&1 || true
git clone -q --filter=blob:none --no-checkout --shallow-since="45 days ago" https://github.com/kr0-llc/metr0niks.git "$dir"
cd "$dir"
git sparse-checkout set review decisions design tools feedback/human lore content/text rag
git checkout -q main
extra=$(node tools/review/calls.mjs paths)
[ -n "$extra" ] && git sparse-checkout add --skip-checks $extra
git log --oneline -1
