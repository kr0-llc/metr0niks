#!/usr/bin/env python3
"""WebGL-only texture size override for the mesh textures (Assets/Hardlight/Art/Meshes/Tex/*.jpg, and the .png atlases).
Writes the buildTarget: WebGL platformSettings entry (overridden: 1, maxTextureSize N) in each .meta and touches nothing else:
the Standalone and Default entries, the sources and the desktop builds stay as they are. Idempotent.
  python3 tools/web/webgl-texture-sizes.py --dry-run   # print the plan and the diff size, write nothing
  python3 tools/web/webgl-texture-sizes.py             # apply
  python3 tools/web/webgl-texture-sizes.py --revert    # overridden: 0, size back to the default entry's
Sizes: SIZES below (first matching prefix wins), DEFAULT for the rest."""
import os, re, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'Tex')
DEFAULT = 1024
SIZES = [  # small or far props: 512; everything else (mechs, bosses, big vehicles): DEFAULT
    ('tick-', 512), ('riot-drone', 512), ('breaker-barrels', 512), ('street-mast', 512), ('street-vending', 512),
    ('street-kiosk', 512), ('street-barricade', 512), ('ac-unit', 512), ('dumpster-crates', 512), ('rubble-pile', 512),
    ('foundry-ground', 1024),  # the Foundry floor's atlas G (slice F1): 1024 on the web, 30 px/m (look paper s5)
]
def size_for(name):
    for p, s in SIZES:
        if name.startswith(p): return s
    return DEFAULT
def patch(text, size, revert):
    # find the WebGL platformSettings entry and edit only its maxTextureSize and overridden lines
    m = re.search(r'(  - serializedVersion: 4\n    buildTarget: WebGL\n)(.*?)(?=\n  [a-zA-Z]|\n  - serializedVersion)', text, re.S)
    if not m:  # no WebGL entry yet: append one after the last platformSettings entry (before spriteSheet:)
        if revert: return text
        entry = ('  - serializedVersion: 4\n    buildTarget: WebGL\n    maxTextureSize: %d\n    resizeAlgorithm: 0\n    textureFormat: -1\n'
                 '    textureCompression: 1\n    compressionQuality: 50\n    crunchedCompression: 0\n    allowsAlphaSplitting: 0\n'
                 '    overridden: 1\n    ignorePlatformSupport: 0\n    androidETC2FallbackOverride: 0\n'
                 '    forceMaximumCompressionQuality_BC6H_BC7: 0\n') % size
        i = text.find('  spriteSheet:\n')
        return None if i < 0 else text[:i] + entry + text[i:]
    body = m.group(2)
    nb = re.sub(r'(    maxTextureSize: )\d+', r'\g<1>%d' % (2048 if revert else size), body, 1)
    nb = re.sub(r'(    overridden: )\d', r'\g<1>%d' % (0 if revert else 1), nb, 1)
    return text[:m.start(2)] + nb + text[m.end(2):]
def main():
    dry, revert = '--dry-run' in sys.argv, '--revert' in sys.argv
    tot_b = tot_a = 0; groups = {}
    for f in sorted(os.listdir(ROOT)):
        if not (f.endswith('.jpg.meta') or f.endswith('.png.meta')): continue
        name = f[:-9]; p = os.path.join(ROOT, f); t = open(p).read()
        s = size_for(name); n = patch(t, s, revert)
        if n is None: print('NO WebGL entry in', f); continue
        b = 2730; a = 2730 * (s / 2048) ** 2
        tot_b += b; tot_a += a; groups.setdefault(s, []).append(name)
        if n != t and not dry: open(p, 'w').write(n)
        print(f'{name:40s} {s:5d}  {"change" if n != t else "same"}')
    print('estimated DXT1+mips MB: before %.0f, after %.0f' % (tot_b / 1024, tot_a / 1024))
    for s, g in sorted(groups.items()): print(s, len(g))
main()
