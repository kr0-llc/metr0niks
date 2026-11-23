#!/bin/bash
# ASSET-102: re-sign, recolour and export every kitbash blend (headless Blender 5.3). Run from the repo root.
set -e
for b in art/hardlight/kit/kitbash/blend/*.blend; do
  /snap/bin/blender -b "$b" --python art/hardlight/kit/kitbash/blender/resign.py 2>&1 | grep -E "^ASSET-102|Error|Traceback" || true
done
