#!/usr/bin/env python3
"""Packs the ASSET-107 screen faces into the one atlas Hardlight's Undercity screens sample (Undercity ads takeover, slice 1, GDD-D269).

  python3 tools/sailout-ads/pack_hardlight.py

Reads the 22 non-logo canon faces (art/sailout/canon/ads/) the r2 faces (kept ones are canon, the rest drafts in art/drafts/ASSET-107/r2/, make_ads.py --r2) and the six r3 EAT REAL FOOD Krew faces (art/drafts/ASSET-107/r3/, make_ads.py --r3), and writes
  unity/Assets/Hardlight/Resources/Screens/HlScreens.png   2048 x 2048 RGB, mips (WebGL override: 1024, DXT1/ETC2 compressed, about 0.67 MB)
  unity/Assets/Hardlight/Resources/Screens/HlScreens.json  id, family, shape, rect (uv, v up), glow, en, zh, draft
  unity/Assets/Hardlight/Resources/Screens/HlScreens.png.meta (only when missing)

State and megacorp faces get the commerce-safe remap here (what BoardPalette.CommerceSafe does at runtime for the paper boards): cyan and teal
become warm white or sodium amber, and every magenta within 35 degrees of the Krew pink #ff4f9a moves off it (a State red is left as it is).
Krew faces keep pink and cyan. The canon PNGs are never edited. Deterministic: the same inputs give the same bytes.
"""
import json, os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import make_ads  # noqa: E402  (the face table: id, shape, family, English, Chinese)

ROOT = make_ads.ROOT
CANON = os.path.join(ROOT, 'art/sailout/canon/ads')
R2 = os.path.join(ROOT, 'art/drafts/ASSET-107/r2')
R3 = os.path.join(ROOT, 'art/drafts/ASSET-107/r3')
OUT = os.path.join(ROOT, 'unity/Assets/Hardlight/Resources/Screens')
ATLAS = 2048
PAD = 4                      # replicated edge round every tile, so a compressed block or a mip never bleeds a neighbour in
KREW_HUE = 332.0             # #ff4f9a
GLOW_R2 = {'v-krew-food': '#ff4f9a', 'w-state-restored': '#e0283c', 'v-state-restored': '#e0283c', 's-state-restored': '#e0283c', 'v-krew-uplink': '#ff4f9a'}
GLOW_R3 = '#ff4f9a'          # the six r3 EAT REAL FOOD Krew faces


def rgb_to_hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(axis=-1), a.min(axis=-1)
    d = mx - mn
    h = np.zeros_like(mx)
    nz = d > 1e-6
    rm = nz & (mx == r); gm = nz & (mx == g) & ~rm; bm = nz & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6.0
    h[gm] = (b - r)[gm] / d[gm] + 2.0
    h[bm] = (r - g)[bm] / d[bm] + 4.0
    h = h * 60.0
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0.0)
    return h, s, mx


def hsv_to_rgb(h, s, v):
    h = (h % 360.0) / 60.0
    i = np.floor(h).astype(int) % 6
    f = h - np.floor(h)
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    out = np.zeros(h.shape + (3,), np.float32)
    for k, (r, g, b) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        m = i == k
        out[m, 0], out[m, 1], out[m, 2] = r[m], g[m], b[m]
    return out


def commerce_safe(a, min_sat=0.22, min_val=0.27):   # a little wider than the runtime gate (0.25, 0.3), so an 8-bit rounding never leaves a texel just inside it
    """a: float32 RGB 0..1 (HxWx3). Same rules as BoardPalette.CommerceSafe (cyan to white or amber, hue away from the Krew pink)."""
    h, s, v = rgb_to_hsv(a)
    live = (s >= min_sat) & (v >= min_val)
    cyan = live & (h >= 150.0) & (h <= 230.0)
    out = a.copy()
    if cyan.any():
        pale = cyan & (s < 0.6)
        sat = cyan & ~pale
        hh = np.where(pale, 36.0, 39.6)          # 0.1 and 0.11 of a turn
        ss = np.where(pale, 0.12, 0.85)
        out[cyan] = hsv_to_rgb(hh[cyan], ss[cyan], v[cyan])
    # megacorp magenta only (kr0 via the orchestrator, 2026-12-06): a hue within 35 degrees of the Krew pink on its magenta side (297 to 332) slides to violet (255 to 295, 40 degrees off at the
    # nearest), a rare pink on the red side (333 to 349) goes to State red (352). A State red itself (hue 352 to 15) is left exactly as kr0 kept it.
    pink = live & ~cyan & (h >= KREW_HUE - 35.0) & (h <= 349.0)
    if pink.any():
        nh = np.where(h <= KREW_HUE, 255.0 + (h - (KREW_HUE - 35.0)) / 35.0 * 40.0, 352.0)
        out[pink] = hsv_to_rgb(nh[pink], s[pink], v[pink])
    return out


def remap_hex(hexc):
    c = np.array([[[int(hexc[i:i + 2], 16) / 255.0 for i in (1, 3, 5)]]], np.float32)
    o = commerce_safe(c)[0, 0]
    return '#%02x%02x%02x' % tuple(int(round(x * 255)) for x in o)


def faces():
    """(id, shape, family, en, zh, glow, path, draft) for the 22 non-logo canon faces and the five r2 drafts."""
    meta = json.load(open(os.path.join(ROOT, 'unity/Assets/SailOut/Ads/ads.json'), encoding='utf-8'))['ads']
    glow = {os.path.basename(a['file']).replace('ASSET-107-', '').replace('.png', ''): a['glow_color'] for a in meta}
    out = []
    for aid, shape, fam, _fn, en, zh in make_ads.ADS:
        if shape == 'Logo':
            continue
        out.append((aid, shape, fam, en, zh, glow[aid], os.path.join(CANON, f'ASSET-107-{aid}.png'), False))
    for aid, shape, fam, _fn, en, zh in make_ads.ADS_R2:
        kept = os.path.join(CANON, f'ASSET-107-{aid}.png')   # kr0 kept it on the Review Desk: canon, no longer a draft
        if os.path.exists(kept):
            out.append((aid, shape, fam, en, zh, GLOW_R2[aid], kept, False))
        else:
            out.append((aid, shape, fam, en, zh, GLOW_R2[aid], os.path.join(R2, f'ASSET-107-{aid}.png'), True))
    for aid, shape, fam, _fn, en, zh in make_ads.ADS_R3:
        kept = os.path.join(CANON, f'ASSET-107-{aid}.png')
        if os.path.exists(kept):
            out.append((aid, shape, fam, en, zh, GLOW_R3, kept, False))
        else:
            out.append((aid, shape, fam, en, zh, GLOW_R3, os.path.join(R3, f'ASSET-107-{aid}.png'), True))
    return out


def pack(sizes):
    """Shelf packing, tallest first, first fit. sizes: [(w, h)]; returns [(x, y)] or None."""
    order = sorted(range(len(sizes)), key=lambda i: (-sizes[i][1], -sizes[i][0], i))
    shelves = []   # [y, h, x]
    pos = [None] * len(sizes)
    for i in order:
        w, h = sizes[i][0] + 2 * PAD, sizes[i][1] + 2 * PAD
        for sh in shelves:
            if h <= sh[1] and sh[2] + w <= ATLAS:
                pos[i] = (sh[2] + PAD, sh[0] + PAD); sh[2] += w; break
        else:
            y = sum(s[1] for s in shelves)
            if y + h > ATLAS:
                return None
            shelves.append([y, h, w]); pos[i] = (PAD, y + PAD)
    return pos


def main():
    fl = faces()
    for f in fl:
        if not os.path.exists(f[6]):
            sys.exit('missing ' + f[6] + (' (run make_ads.py --r2 / --r3)' if f[7] else ''))
    scale, pos, sz = None, None, None
    for k in range(32, 8, -1):   # 32/64 = 0.5 down in 1/64 steps; every size a multiple of 4
        sc = k / 64.0
        sz = []
        for f in fl:
            w, h = make_ads.SIZES[f[1]]
            sz.append((int(w * sc) // 4 * 4, int(h * sc) // 4 * 4))
        pos = pack(sz)
        if pos:
            scale = sc; break
    if not pos:
        sys.exit('the faces do not fit 2048')
    atlas = np.zeros((ATLAS, ATLAS, 3), np.uint8)
    entries = []
    for f, (x, y), (w, h) in zip(fl, pos, sz):
        im = Image.open(f[6]).convert('RGB').resize((w, h), Image.LANCZOS)
        a = np.asarray(im, np.float32) / 255.0
        if f[2] in ('state', 'megacorp'):
            a = commerce_safe(a)
        t = np.uint8(np.clip(np.round(a * 255.0), 0, 255))
        tile = np.pad(t, ((PAD, PAD), (PAD, PAD), (0, 0)), mode='edge')
        atlas[y - PAD:y + h + PAD, x - PAD:x + w + PAD] = tile
        glow = remap_hex(f[5]) if f[2] in ('state', 'megacorp') else f[5]
        entries.append(dict(id=f[0], family=f[2], shape=f[1], rect=[round(x / ATLAS, 6), round(1.0 - (y + h) / ATLAS, 6), round(w / ATLAS, 6), round(h / ATLAS, 6)],
                            glow=glow, en=f[3], zh=f[4], draft=f[7]))
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(atlas, 'RGB').save(os.path.join(OUT, 'HlScreens.png'), optimize=True)
    meta = dict(asset='ASSET-107', atlas=ATLAS, scale=scale,
                note='Packed by tools/sailout-ads/pack_hardlight.py. rect = x, y, w, h in uv (v up). State and megacorp faces carry the commerce-safe remap; '
                     'draft true = an ASSET-107 r2 or r3 draft (art/drafts/ASSET-107/), not canon; Chinese lines wait for a native reader.', faces=entries)
    with open(os.path.join(OUT, 'HlScreens.json'), 'w', encoding='utf-8') as fh:
        json.dump(meta, fh, ensure_ascii=False, indent=1); fh.write('\n')
    mp = os.path.join(OUT, 'HlScreens.png.meta')
    if not os.path.exists(mp):
        open(mp, 'w').write(META)
    print('packed', len(entries), 'faces at scale', scale, '->', OUT)


META = """fileFormatVersion: 2
guid: 5c1e9a3b7d4f4a06b8e2c1d90f3a7e11
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 4
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 0
  alphaIsTransparency: 0
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: WebGL
    maxTextureSize: 1024
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 1
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

if __name__ == '__main__':
    main()
