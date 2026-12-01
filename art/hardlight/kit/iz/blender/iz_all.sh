#!/usr/bin/env bash
# Voxelize every piece of iz_pieces.json (plan K1/K2): shapes to art/hardlight/kit/iz/shapes/<piece>.json, previews to ~/Downloads/industrial-zone/voxels/.
# The pack stays outside git and is never sent to any AI service.  Usage: bash iz_all.sh [piece ...]
set -u
HERE="$(cd "$(dirname "$0")" && pwd)"; IZ="$(dirname "$HERE")"; PACK="${IZ_PACK:-$HOME/Downloads/industrial-zone}"
mkdir -p "$IZ/shapes" "$PACK/voxels"
python3 -I - "$IZ/iz_pieces.json" "$@" <<'PY' | while IFS=$'\t' read -r piece file scale gap out; do
import json, re, sys
want = sys.argv[2:]
for e in json.load(open(sys.argv[1])):
    out = ("set-" if e["file"] == "set" and e["piece"] == "Crane" else "") + e["piece"]
    out = re.sub(r"[^A-Za-z0-9_-]", "_", out)
    if want and out not in want and e["piece"] not in want: continue
    print("\t".join([e["piece"], e["file"], str(e["scale"]), str(e["maxgap"]), out]))
PY
  blend="$PACK/buildings/IndustrialZone_ALLBUILDINGS_2K.blend"; [ "$file" = set ] && blend="$PACK/set/Set_dressing.blend"
  blender --background --disable-autoexec "$blend" --python "$HERE/iz_voxelize.py" -- "$piece" "$IZ/shapes/$out.json" "$scale" "$gap" 2>&1 | grep -E "iz_voxelize|Error|Traceback" || echo "FAILED $piece"
  python3 "$IZ/voxel_preview.py" "$IZ/shapes/$out.json" "$PACK/voxels/$out.png" || echo "PREVIEW FAILED $piece"
done
