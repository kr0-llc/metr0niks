#!/usr/bin/env bash
# One-time per clone (worktrees share it): the pre-push hook and the merge driver named in .gitattributes. tools/git/README.md.
set -e
git config core.hooksPath .githooks
git config merge.hlprotocol.name "Metr0niks protocol line: keep the higher number"
git config merge.hlprotocol.driver 'node tools/git/merge-protocol.mjs %O %A %B'
echo "git setup: hooks .githooks, merge driver hlprotocol"
