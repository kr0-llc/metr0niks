# Sourced by the player builds (tools/playtest/build.sh, tools/web/build.sh); see tools/packs/README.md, "Player builds".
# A player build needs the baked Neon ad kit (Resources/NeonAds, git-ignored) but cannot compile the Neon Ads pack: _DLNK ships editor scripts
# outside an Editor folder, so the player compile stops with CS0246 in PrefabSelector.cs (QA 2026-12-07 Q2).
#   prep_packs PROJ [KIT_FROM]  copies the kit from KIT_FROM (a unity dir, default $HL_KIT_FROM) when PROJ lacks it, and takes a _DLNK link out
#   restore_packs               links _DLNK back into every project prep_packs took it from (packs:link --only _DLNK); call it on EXIT
# Uses the caller's run() and $dry when set (build.sh's --dry-run). A real _DLNK copy (not a link) stops the build: it is never deleted.
kitRel=Assets/Hardlight/Resources/NeonAds
# GDD-D278: the field repair droids' baked Maintenance Orb (Resources/Droids, git-ignored) is copied the same way; without it the build
# still runs and the droids draw as plain orbs, so a missing droid kit only warns.
droidRel=Assets/Hardlight/Resources/Droids
packsHere="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
unlinked=()
type run >/dev/null 2>&1 || run() { if [ "${dry:-0}" = 1 ]; then echo "+ $*"; else "$@"; fi; }   # honours $dry when sourced without build.sh's run()
prep_packs() {
  local proj="$1" from="${2:-${HL_KIT_FROM:-}}" isdry="${dry:-0}" rel p
  if [ ! -f "$proj/$kitRel/NeonAdKit.asset" ]; then
    if [ -n "$from" ] && [ "$from" != "$proj" ] && [ -f "$from/$kitRel/NeonAdKit.asset" ]; then
      echo "Copying the Neon ad kit from $from into $proj"
      run mkdir -p "$proj/Assets/Hardlight/Resources"
      run cp -a "$from/$kitRel" "$proj/Assets/Hardlight/Resources/"
      [ ! -f "$from/$kitRel.meta" ] || run cp -a "$from/$kitRel.meta" "$proj/Assets/Hardlight/Resources/"
    else
      echo "Neon ad kit missing in $proj: npm run packs:link, then Hardlight > Build > Bake Neon Ad Kit (batch: unity run . -- -executeMethod Hardlight.Runtime.NeonAdKitBake.Bake)" >&2
      [ "$isdry" = 1 ] || exit 1
    fi
  fi
  if [ ! -f "$proj/$droidRel/DroidRepair.prefab" ]; then
    if [ -n "$from" ] && [ "$from" != "$proj" ] && [ -f "$from/$droidRel/DroidRepair.prefab" ]; then
      echo "Copying the droid kit from $from into $proj"
      run mkdir -p "$proj/Assets/Hardlight/Resources"
      run cp -a "$from/$droidRel" "$proj/Assets/Hardlight/Resources/"
      [ ! -f "$from/$droidRel.meta" ] || run cp -a "$from/$droidRel.meta" "$proj/Assets/Hardlight/Resources/"
    else
      echo "Warning: droid kit missing in $proj (the field repair droids draw as plain orbs): npm run packs:link, then Hardlight > Build > Bake Droid Kit (batch: unity run . -- -executeMethod Hardlight.Runtime.DroidKitBake.Bake)" >&2
    fi
  fi
  # Never pull _DLNK from under an open Editor (kr0's checkout): it would drop the 7 GB pack from that Library and import it again on relink.
  if [ -L "$proj/Assets/_DLNK" ] && pgrep -fi "projectpath $(cd "$proj" && pwd -P)( |\$)" >/dev/null; then
    echo "An Editor has $proj open: close it (or build from a build worktree) before a player build takes _DLNK out." >&2
    [ "$isdry" = 1 ] || exit 1
  fi
  for rel in _DLNK _DLNK.meta; do
    p="$proj/Assets/$rel"
    if [ -L "$p" ]; then echo "Unlinking $rel from $proj for the player build"; run rm "$p"; unlinked+=("$proj")
    elif [ -e "$p" ]; then
      echo "$p is a real copy: a player build cannot compile it (CS0246 in PrefabSelector.cs). Swap it for a link (npm run packs:link -- --replace --only _DLNK, Editor closed) or move it out of Assets." >&2
      [ "$isdry" = 1 ] || exit 1
    fi
  done
}
restore_packs() {
  local proj
  while IFS= read -r proj; do
    [ -n "$proj" ] || continue
    echo "Linking _DLNK back into $proj"; run node "$packsHere/packs.mjs" link --project "$proj" --only _DLNK || true
  done < <(printf '%s\n' ${unlinked[@]+"${unlinked[@]}"} | sort -u)
}
