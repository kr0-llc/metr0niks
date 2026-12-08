#!/usr/bin/env bash
# Web-only texture caps for paid packs (2026-12-08). The packs are links to the shared master (tools/packs/README.md), and a WebGL override
# written through a link would change the master's .meta files and make every linked Editor reimport them. So the web clone holds a real copy
# of each capped pack, with a WebGL maxTextureSize override in its own metas; the desktop builds keep the master's full-size maps.
#   bash tools/web/pack-caps.sh <unity dir>      # links the packs a player build needs, then copies and caps the heavy ones
# Bell-E (Frame_M_BW, the garage's coming-soon Frame) ships 26 maps at 4096: 334 MB of textures, 256 MB web download against 130 without
# it. At 1024 it adds about 8 MB.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; repo="$(cd "$here/../.." && pwd)"
unity="$(cd "${1:?unity dir}" && pwd)"; assets="$unity/Assets"
master="${HL_PACKS_DIR:-$HOME/Developer/Metr0niks-packs}"
CAPS=("Frame_M_BW:1024")
node "$repo/tools/packs/packs.mjs" link --project "$unity" --only _DLNK,FlatKit,Frame_M_BW,_IndustrialZone,Protofactor
for c in "${CAPS[@]}"; do
  name="${c%%:*}"; size="${c##*:}"
  if [ -L "$assets/$name" ]; then
    echo "Copying $name from the master into $assets for web caps"
    rm "$assets/$name"
    cp -a --reflink=auto "$master/$name" "$assets/$name"
  elif [ ! -d "$assets/$name" ]; then echo "$name missing in $assets and in the master" >&2; exit 1
  fi
  python3 "$here/webgl-texture-sizes.py" --pack "$assets/$name" --size "$size" | tail -n 2
done
# The baked droid kit (git-ignored, a real copy that build-packs.sh puts in from HL_KIT_FROM): its orb maps are 4096 (38 MB of the build) for a
# prop a few metres wide. A first build copies the kit in after this ran; the next run caps it.
droids="$assets/Hardlight/Resources/Droids"
if [ -d "$droids" ] && [ ! -L "$droids" ]; then python3 "$here/webgl-texture-sizes.py" --pack "$droids" --size 512 | tail -n 2; fi
