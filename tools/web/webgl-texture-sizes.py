#!/usr/bin/env python3
"""WebGL-only texture size & compression overrides for mesh, splash, UI, and item card textures.
Writes the buildTarget: WebGL platformSettings entry (overridden: 1, maxTextureSize N, textureCompression 1)
in each .meta and touches Standalone/Default platform entries only to read defaults on --revert.
For flat 2D UI textures (Art/Splash, Resources/Ui, Resources/HlItemCards) it also sets enableMipMap: 0
so NPOT UI textures DXT-compress on WebGL instead of falling back to uncompressed RGB/RGBA+mips.
Idempotent.
  python3 tools/web/webgl-texture-sizes.py --dry-run   # print the plan and changes, write nothing
  python3 tools/web/webgl-texture-sizes.py             # apply
  python3 tools/web/webgl-texture-sizes.py --revert    # overridden: 0, WebGL back to Default entry's values
Sizes: SIZES below for Art/Meshes/Tex; Splash/UI/HlItemCards rules in groups below."""
import glob, os, re, sys

ASSETS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'unity', 'Assets', 'Hardlight')
DEFAULT = 1024
SIZES = [  # small or far props: 512; everything else (mechs, bosses, big vehicles): DEFAULT
    ('tick-', 512), ('riot-drone', 512), ('breaker-barrels', 512), ('street-mast', 512), ('street-vending', 512),
    ('street-kiosk', 512), ('street-barricade', 512), ('ac-unit', 512), ('dumpster-crates', 512), ('rubble-pile', 512),
    ('foundry-ground', 1024),  # the Foundry floor's atlas G (slice F1): 1024 on the web, 30 px/m (look paper s5)
]

def tex_size_for(name):
    for p, s in SIZES:
        if name.startswith(p):
            return s
    return DEFAULT

def ui_size_for(rel):
    r = rel.replace(os.sep, '/')
    if r.startswith('Art/Splash/'):
        base = os.path.basename(r)
        return 512 if base in ('breaker.png.meta', 'rest.png.meta') else 1024
    if r.startswith('Resources/Ui/'):
        if '/Feeds/' in r or '/Portraits/' in r or '/Crew/' in r or r.endswith('/graffiti-kr0.png.meta'):
            return 512
        return 1024
    if r.startswith('Resources/HlItemCards/'):
        return 512
    return DEFAULT

def default_settings(text):
    m = re.search(r'  - serializedVersion: 4\n    buildTarget: DefaultTexturePlatform\n(.*?)(?=\n  [a-zA-Z]|\n  - serializedVersion)', text, re.S)
    if not m:
        return 2048, 1, 50
    b = m.group(1)
    sz = int(re.search(r'maxTextureSize:\s*(\d+)', b).group(1))
    tc = int(re.search(r'textureCompression:\s*(\d+)', b).group(1))
    cq = int(re.search(r'compressionQuality:\s*(\d+)', b).group(1))
    return sz, tc, cq

def patch(text, size, revert, compress=None, quality=None, disable_mips=False):
    if revert:
        size, compress, quality = default_settings(text)
    out = text
    if disable_mips and not revert:
        out = re.sub(r'(    enableMipMap: )\d+', r'\g<1>0', out, 1)
    m = re.search(r'(  - serializedVersion: 4\n    buildTarget: WebGL\n)(.*?)(?=\n  [a-zA-Z]|\n  - serializedVersion)', out, re.S)
    if not m:
        if revert:
            return out
        entry = ('  - serializedVersion: 4\n    buildTarget: WebGL\n    maxTextureSize: %d\n    resizeAlgorithm: 0\n    textureFormat: -1\n'
                 '    textureCompression: %d\n    compressionQuality: %d\n    crunchedCompression: 0\n    allowsAlphaSplitting: 0\n'
                 '    overridden: 1\n    ignorePlatformSupport: 0\n    androidETC2FallbackOverride: 0\n'
                 '    forceMaximumCompressionQuality_BC6H_BC7: 0\n') % (size, compress if compress is not None else 1, quality if quality is not None else 50)
        i = out.find('  spriteSheet:\n')
        return None if i < 0 else out[:i] + entry + out[i:]
    body = m.group(2)
    nb = re.sub(r'(    maxTextureSize: )\d+', r'\g<1>%d' % size, body, 1)
    if compress is not None:
        nb = re.sub(r'(    textureCompression: )\d+', r'\g<1>%d' % compress, nb, 1)
    if quality is not None:
        nb = re.sub(r'(    compressionQuality: )\d+', r'\g<1>%d' % quality, nb, 1)
    nb = re.sub(r'(    overridden: )\d', r'\g<1>%d' % (0 if revert else 1), nb, 1)
    return out[:m.start(2)] + nb + out[m.end(2):]

def iter_targets():
    mesh_dir = os.path.join(ASSETS, 'Art', 'Meshes', 'Tex')
    for f in sorted(os.listdir(mesh_dir)):
        if f.endswith('.jpg.meta') or f.endswith('.png.meta'):
            yield os.path.join(mesh_dir, f), f[:-9], tex_size_for(f[:-9]), False, None, None
    for pat in ('Art/Splash/*/*.jpg.meta', 'Art/Splash/*/*.png.meta',
                'Resources/Ui/**/*.jpg.meta', 'Resources/Ui/**/*.png.meta',
                'Resources/HlItemCards/*.jpg.meta'):
        for p in sorted(glob.glob(os.path.join(ASSETS, pat), recursive=True)):
            rel = os.path.relpath(p, ASSETS)
            yield p, rel, ui_size_for(rel), True, 1, 50

def main():
    dry, revert = '--dry-run' in sys.argv, '--revert' in sys.argv
    changed = 0
    groups = {}
    for p, label, s, disable_mips, comp, qual in iter_targets():
        t = open(p).read()
        n = patch(t, s, revert, compress=comp, quality=qual, disable_mips=disable_mips)
        if n is None:
            print('NO WebGL entry in', label)
            continue
        groups.setdefault(s, []).append(label)
        if n != t:
            changed += 1
            if not dry:
                open(p, 'w').write(n)
        print(f'{label:55s} {s:5d}  {"change" if n != t else "same"}')
    print(f'total files: {sum(len(v) for v in groups.values())}, changed: {changed}')
    for s, g in sorted(groups.items()):
        print(f'  cap {s}: {len(g)} files')

if __name__ == '__main__':
    main()
