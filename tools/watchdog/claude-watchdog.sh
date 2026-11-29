#!/usr/bin/env bash
# Reopens Claude desktop on kr0-linux when it is gone (README.md). Run by metr0niks-claude-watchdog.timer every minute.
#   claude-watchdog.sh [--dry-run]
# Pause: touch ~/.local/share/metr0niks-watchdog/paused (or stop the timer) before quitting Claude on purpose.
set -u
dir="${HL_WATCHDOG_DIR:-$HOME/.local/share/metr0niks-watchdog}"; mkdir -p "$dir"
log="$dir/claude-desktop.log"; gone="$dir/gone-since"; restarts="$dir/restarts"
dry=0; [ "${1:-}" = "--dry-run" ] && dry=1
say() { echo "$(date -Is) $*" >> "$log"; echo "$*"; }

[ -e "$dir/paused" ] && { echo "paused ($dir/paused)"; exit 0; }
pgrep -u "$USER" -x gnome-shell >/dev/null || { echo "no desktop session; nothing to do"; exit 0; }
if pgrep -u "$USER" -f '^/usr/lib/claude-desktop/claude-desktop$' >/dev/null || pgrep -u "$USER" -f '^/usr/lib/claude-desktop/claude-desktop( %U| claude://)' >/dev/null; then
  rm -f "$gone"; echo "Claude desktop is running"; exit 0
fi

now=$(date +%s)
# Grace of one run: an update or a quick restart by hand must not be fought.
if [ ! -e "$gone" ]; then echo "$now" > "$gone"; say "Claude desktop not running; will reopen next run if still gone"; exit 0; fi
[ $((now - $(cat "$gone"))) -lt 50 ] && exit 0

# At most 3 reopens an hour, so an app that dies on start is not looped forever.
touch "$restarts"; recent=$(awk -v t=$((now - 3600)) '$1 > t' "$restarts" | wc -l)
if [ "$recent" -ge 3 ]; then say "not reopening: already reopened $recent times in the last hour (see above); waiting"; exit 0; fi

mem=$(awk '/^MemAvailable/ {a=$2} /^SwapTotal/ {st=$2} /^SwapFree/ {sf=$2} END {printf "%.1f GB free, swap %d%% used", a/1048576, st ? 100*(st-sf)/st : 0}' /proc/meminfo)
eds=$(ps -eo args | grep -c '^[^ ]*/Editor/Unity ')
oom=$(journalctl -k --since "@$(( $(cat "$gone") - 600 ))" --no-pager -q 2>/dev/null | grep -E 'Out of memory: Killed process' | tail -1 | sed -E 's/.*Killed process ([0-9]+) \(([^)]+)\).*/OOM killed \2 (pid \1)/')
say "reopening Claude desktop (gone since $(date -Id -d "@$(cat "$gone")")T$(date +%H:%M:%S -d "@$(cat "$gone")")); $mem; $eds Unity Editors; ${oom:-no OOM kill in the kernel log}"
[ $dry = 1 ] && { say "  (dry run, not reopened)"; exit 0; }
echo "$now" >> "$restarts"; rm -f "$gone"
# 2026-11-25: the app kept closing itself because its GPU helper failed to start ("[gpu-recovery] ... terminal crash loop,
# action: exit" in ~/.config/Claude/logs/main.log), so every reopen died within a minute. After a GPU crash loop, reopen with the
# GPU off (software rendering: slower UI, same sessions).
if tail -c 2000000 "$HOME/.config/Claude/logs/main.log" 2>/dev/null | grep -q 'gpu-recovery.*terminal crash loop'; then
  say "  last exit was a GPU crash loop: reopening with --disable-gpu"
  setsid -f claude-desktop --disable-gpu >/dev/null 2>&1
else
  gtk-launch com.anthropic.Claude >/dev/null 2>&1 || setsid -f claude-desktop >/dev/null 2>&1
fi
sleep 20
if pgrep -u "$USER" -f '^/usr/lib/claude-desktop/claude-desktop' >/dev/null; then say "  reopened"; else say "  still not running after 20 s"; fi
