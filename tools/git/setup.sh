#!/usr/bin/env bash
# One-time per clone (worktrees share it): the pre-push hook. tools/git/README.md.
set -e
git config core.hooksPath .githooks
git config --remove-section merge.hlprotocol 2>/dev/null || true   # the retired protocol-line merge driver (2026-12-15)
echo "git setup: hooks .githooks"
