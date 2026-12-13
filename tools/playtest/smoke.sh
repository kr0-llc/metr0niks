#!/usr/bin/env bash
# Ubuntu port of smoke.ps1 (Hardlight only): runs two Linux copies on this PC, a host and a guest on autopilot, and checks
# they reach the raid with equal StateHash at the same ticks, both mechs move, and no exceptions.
#   bash tools/playtest/smoke.sh --lan              # host + autopilot guest for 120 s, direct to 127.0.0.1
#   bash tools/playtest/smoke.sh --lan --chaos      # also kill/restart the guest (rejoin), then kill the host (host-left)
#   bash tools/playtest/smoke.sh                    # through Relay (needs internet and a signed-in Unity project)
#   [--exe PATH] [--out DIR] [--seconds N] [--record]
# --record: TODO (smoke.ps1 only records for the legacy NetPoc game, which is not ported). The legacy NetPoc smoke path is not ported.
# Both copies keep their save in a temp folder, never kr0's file. Captures go to art/net-hl/. Audio is left on (kr0 2026-12-07);
# a display from xvfb-run when DISPLAY is unset (each copy gets its own xvfb screen).
set -uo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; repo="$(cd "$here/../.." && pwd)"
exe="$repo/unity/Builds/Hardlight-Linux64/Metr0niks-Hardlight.x86_64"; out="$repo/unity/Builds/smoke"; lan=0 chaos=0 secs=0
while [ $# -gt 0 ]; do
  case "$1" in
    --exe) exe="$2"; shift 2;; --out) out="$2"; shift 2;; --lan) lan=1; shift;; --chaos) chaos=1; shift;;
    --seconds) secs="$2"; shift 2;; --record) echo 'note: --record is not supported for Hardlight (TODO)'; shift;;
    -h|--help) sed -n 2,10p "$0"; exit 0;;
    *) echo "unknown argument: $1" >&2; exit 2;;
  esac
done
[ -f "$exe" ] || { echo "player not found: $exe (bash tools/playtest/build.sh --only linux)" >&2; exit 1; }
exe="$(cd "$(dirname "$exe")" && pwd)/$(basename "$exe")"; chmod +x "$exe"
mkdir -p "$out"; out="$(cd "$out" && pwd)"
[ "$secs" -gt 0 ] && [ "$secs" -lt 70 ] && { echo "note: --seconds raised to 70 so -quitafter stays positive"; secs=70; }
[ "$secs" -le 0 ] && { if [ "$chaos" = 1 ]; then secs=170; else secs=120; fi; }
tag=hl-relay; [ "$lan" = 1 ] && tag=hl-lan
shots="$repo/art/net-hl"; mkdir -p "$shots"
hostLog="$out/$tag-host.log"; guestLog="$out/$tag-guest.log"; guestLog2="$out/$tag-guest2.log"; codeFile="$out/$tag.code.txt"
saveH="$out/$tag-save-host"; saveG="$out/$tag-save-guest"
rm -rf "$hostLog" "$guestLog" "$guestLog2" "$codeFile" "$saveH" "$saveG" "$out/config"
common=(-screen-fullscreen 0 -screen-width 960 -screen-height 540 -autopilot -hlplayers 2)
runner=(); if [ -z "${DISPLAY:-}" ]; then command -v xvfb-run >/dev/null && runner=(xvfb-run -a -s "-screen 0 960x540x24") || echo 'warning: no DISPLAY and no xvfb-run'; fi
# own settings file (XDG_CONFIG_HOME): smoke players never write PlayerPrefs into the copy kr0 plays (2026-12-13)
launch() { env -u METR0NIKS_AUDIO XDG_CONFIG_HOME="$out/config" "${runner[@]}" "$exe" "$@" >/dev/null 2>&1 & }
pids=()
kill_tree() { pkill -P "$1" 2>/dev/null; kill "$1" 2>/dev/null; }   # the xvfb-run wrapper and its player child
trap 'for p in "${pids[@]:-}"; do [ -n "$p" ] && kill_tree "$p"; done' EXIT

if [ "$lan" = 1 ]; then hostMode=(-hlhostlan); else hostMode=(-hlhost); fi
launch "${common[@]}" "${hostMode[@]}" -name Host -profile smokehost -hlsavedir "$saveH" -hlcodefile "$codeFile" -logFile "$hostLog" -shot "$shots/$tag-host.png" -shotafter 40 -quitafter "$secs"
h=$!; pids+=("$h")
if [ "$lan" = 1 ]; then sleep 6; joinArgs=(-hlip 127.0.0.1); else
  for _ in $(seq 120); do [ -f "$codeFile" ] && break; sleep 0.5; done
  [ -f "$codeFile" ] || { echo "The host never wrote a join code; see $hostLog" >&2; exit 1; }
  code="$(tr -d '[:space:]' < "$codeFile")"; echo "Join code: $code"; joinArgs=(-hljoin "$code")
fi
start_guest() { # LOG QUIT SHOT(0|1)
  local a=("${common[@]}" "${joinArgs[@]}" -name Guest -profile smokeguest -hlsavedir "$saveG" -logFile "$1" -quitafter "$2")
  [ "$3" = 1 ] && a+=(-shot "$shots/$tag-guest.png" -shotafter 40)
  launch "${a[@]}"; }
# states LOG -> lines "tick hash slot mechs x z"
states() { [ -f "$1" ] && grep -aoE 'HLNET state tick=[0-9]+ hash=[0-9]+ slot=[0-9]+ mechs=[0-9]+ x=\S+ z=\S+' "$1" | sed -E 's/HLNET state tick=([0-9]+) hash=([0-9]+) slot=([0-9]+) mechs=([0-9]+) x=(\S+) z=(\S+)/\1 \2 \3 \4 \5 \6/'; }
has_tick() { states "$1" | awk -v t="$2" '$1==t{f=1} END{exit f?0:1}'; }

start_guest "$guestLog" $((secs - 5)) 1; g=$!; pids+=("$g")
ok=1
if [ "$chaos" = 1 ]; then
  for _ in $(seq 45); do has_tick "$guestLog" 1200 && break; sleep 2; done
  echo 'Chaos: killing the guest'; kill_tree "$g"; sleep 4
  start_guest "$guestLog2" $((secs - 60)) 0; g2=$!; pids+=("$g2")
  for _ in $(seq 35); do [ -n "$(states "$guestLog2")" ] && break; sleep 2; done
  echo 'Chaos: killing the host'; kill_tree "$h"; sleep 12
  grep -aqE 'HLNET (ended|note) (HostLeft|Dropped)' "$guestLog2" 2>/dev/null || { ok=0; echo '!! the restarted guest never logged the host leaving'; }
  kill_tree "$g2"
else
  for _ in $(seq $((secs + 30))); do kill -0 "$h" 2>/dev/null || break; sleep 1; done
  for _ in $(seq 15); do kill -0 "$g" 2>/dev/null || break; sleep 1; done
fi
for p in "${pids[@]}"; do kill_tree "$p"; done

compare() { # NAME LOG
  local same=0 t hh
  while read -r t hh _; do
    hostHash="$(states "$hostLog" | awk -v t="$t" '$1==t{print $2}' | tail -1)"
    if [ -n "$hostHash" ]; then
      if [ "$hostHash" != "$hh" ]; then ok=0; echo "!! StateHash differs at tick $t ($1)"; else same=$((same+1)); echo "tick $t same hash ($1)"; fi
    fi
  done < <(states "$2" | sort -n)
  [ "$same" -ge 1 ] || { ok=0; echo "!! no tick where host and $1 both logged a hash"; }
}
compare guest "$guestLog"; [ "$chaos" = 1 ] && compare 'rejoined guest' "$guestLog2"
if [ "$chaos" = 0 ]; then for t in 600 1800 3600; do has_tick "$hostLog" $t && has_tick "$guestLog" $t || echo "note: tick $t not reached by both (raid ended early or too short)"; done; fi
for side in host guest; do
  log="$hostLog"; [ "$side" = guest ] && log="$guestLog"
  st="$(states "$log")"
  if [ -z "$st" ]; then ok=0; echo "!! $side never reached the raid"; continue; fi
  [ "$(echo "$st" | head -1 | cut -d' ' -f4)" = 2 ] || { ok=0; echo "!! $side did not see two mechs"; }
  [ "$(echo "$st" | awk '{print $5"/"$6}' | sort -u | wc -l)" -ge 2 ] || { ok=0; echo "!! $side's mech never moved"; }
done
for f in "$hostLog" "$guestLog" "$guestLog2"; do
  [ -f "$f" ] && if grep -a -m3 'Exception' "$f" | grep -q .; then ok=0; echo "!! exceptions in $f"; grep -a -m3 'Exception' "$f" | sed 's/^/   /'; fi
done
echo "Logs: $hostLog, $guestLog"; echo "Captures: $shots"
[ "$ok" = 1 ] || exit 1
echo 'Hardlight smoke test passed: both copies reached the raid with equal StateHash.'
