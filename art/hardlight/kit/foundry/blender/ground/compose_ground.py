#!/usr/bin/env python3
"""ASSET-094 preview helpers (system python3, numpy and PIL).

  python3 .../ground/compose_ground.py layout <dir>   # the 8 x 8 zone sampler as day and night ground textures
  blender -b -P .../ground/preview_ground.py -- --out <dir>
  python3 .../ground/compose_ground.py sheet <dir>    # art/hardlight/kit/foundry/preview/ground-sheet.png

The layout stands in for the F1 shader: each 8 m cell samples one base tile and up to one overlay from the packed atlas
(rotation, mirror, sub-index) and composites them with the look paper's section 4 formula on the cell's zone colour.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..', '..'))
KIT = os.path.abspath(os.path.join(HERE, '..', '..'))
LAY = json.load(open(os.path.join(HERE, 'trim_layout_g.json')))
N = LAY['tile_px']
CELLS = {c['name']: c for c in LAY['cells']}
ZC = {k: v['hex'] for k, v in LAY['zones'].items()}
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'


def hexrgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255.0


def atlas():
    return np.asarray(Image.open(os.path.join(KIT, LAY['atlas']))).astype(np.float32) / 255.0


def tile(A, name, rot=0, mirror=False):
    c = CELLS[name]
    t = A[c['y_px']:c['y_px'] + N, c['x_px']:c['x_px'] + N]
    if mirror: t = t[:, ::-1]
    return np.rot90(t, -rot)            # rot: quarter turns clockwise


# The sampler: (col, row) -> zone, base (name, rot, mirror), overlays [(name, rot, sub, tint)]. Row 0 is nearest the
# gameplay camera (image bottom in the top-down view). Street on cols 3-5, works yard and furnace apron west, plant
# edge, rail yard and quay east; a hall face on the west edge, water past the east edge.
def recipe():
    R = {}
    h = lambda c, r: ((c * 73856093) ^ (r * 19349663)) & 0xffff
    for c in range(8):
        for r in range(8):
            R[(c, r)] = ['street', ('slab-a' if h(c, r) % 2 else 'slab-b', h(c, r) % 4, bool(h(c, r) & 4)), []]
    # street: drains at the kerbs every 16 m, edge lines 1 m inside each kerb, a GovRed State stop line at the far end
    for r in range(8):
        R[(3, r)][2].append(('ov-baybox-walk', 1, 'q23', None))
        R[(5, r)][2].append(('ov-baybox-walk', 3, 'q23', None))
    for r in (1, 5):
        R[(3, r)][1] = ('drain-slab', 1, False); R[(5, r)][1] = ('drain-slab', 3, False)
    for c in (3, 4, 5):
        R[(c, 7)][2] = [('ov-hazard-edge', 2, None, 'govred')]
    R[(4, 2)][2].append(('ov-stains', 0, 2, None))
    # works yard (cols 0-2, rows 0-3): trench along the hall face, bays with numbers, plinth, oil
    for c in range(3):
        for r in range(4):
            R[(c, r)][0] = 'works-yard'
    R[(0, 0)][1] = ('slab-cross', 0, False); R[(0, 0)][2] = [('ov-hazard-edge', 3, None, None)]
    R[(0, 1)][1] = ('trench-corner', 1, False)
    R[(0, 2)][1] = ('trench-run', 1, False); R[(0, 3)][1] = ('trench-run', 1, False)
    R[(1, 0)][1] = ('slab-cross', 0, False); R[(1, 0)][2] = [('ov-digits', 0, (0, 7), None)]
    R[(1, 1)][2] = [('ov-baybox-walk', 0, 'q0', None)]
    R[(2, 1)][2] = [('ov-stains', 0, 0, None)]
    R[(1, 3)][2] = [('ov-digits', 0, (1, 2), None)]
    # furnace apron (cols 0-2, rows 4-7): scorch, heat plates, a banded pit rim
    for c in range(3):
        for r in range(4, 8):
            R[(c, r)][0] = 'furnace-apron'
    for c, r in ((0, 4), (1, 5), (2, 6), (0, 7), (1, 7)): R[(c, r)][1] = ('scorched-slab', (c + r) % 4, False)
    for c, r in ((1, 4), (2, 5), (0, 6)): R[(c, r)][1] = ('chequer-plate', 0, False)
    R[(2, 7)][2] = [('ov-hazard-edge', 1, None, None)]
    R[(2, 4)][2] = [('ov-stains', 0, 1, None)]
    # plant edge (cols 6-7, rows 0-3): pale slabs, a pipe trench, hatches, rust under pipes
    for c in (6, 7):
        for r in range(4):
            R[(c, r)][0] = 'plant-edge'
    for r in range(4): R[(7, r)][1] = ('trench-run', 1, False)
    R[(6, 1)][1] = ('hatch-slab', 0, False)
    R[(6, 2)][2] = [('ov-stains', 0, 1, None)]
    # rail yard (cols 6-7, rows 4-5): a track along +Y ending in a buffer stop
    for c in (6, 7):
        for r in (4, 5):
            R[(c, r)][0] = 'rail-yard'
    R[(6, 4)][1] = ('rail-band', 1, False); R[(6, 5)][1] = ('rail-band', 1, False)
    R[(6, 5)][2] = [('ov-hazard-edge', 2, None, None)]
    R[(7, 4)][2] = [('ov-stains', 0, 0, None)]
    # quay (cols 6-7, rows 6-7): plate edge strip, banded edge over water, a drain, a puddle
    for c in (6, 7):
        for r in (6, 7):
            R[(c, r)][0] = 'quay'
    R[(7, 6)][1] = ('chequer-plate', 0, False); R[(7, 7)][1] = ('chequer-plate', 1, False)
    R[(7, 6)][2] = [('ov-hazard-edge', 3, None, None)]; R[(7, 7)][2] = [('ov-hazard-edge', 3, None, None)]
    R[(6, 6)][1] = ('drain-slab', 0, False); R[(6, 7)][2] = [('ov-stains', 0, 3, None)]
    return R


def quad_mask(sub):
    m = np.zeros((N, N), bool); H = N // 2
    qs = {'q0': [0], 'q23': [2, 3]}.get(sub, [sub] if isinstance(sub, int) else [])
    for q in qs:
        y, x = divmod(q, 2)
        m[y * H:(y + 1) * H, x * H:(x + 1) * H] = True
    return m


def digits_overlay(A, pair):
    """Two stencil digits at native scale (1.6 x 4 m each), centred in the cell: the shader's sub-rect window."""
    c = CELLS['ov-digits']; out = np.zeros((N, N, 4), np.float32); out[..., 0] = 0.5
    for k, d in enumerate(pair):
        r, cc = divmod(d, 5)
        sub = A[c['y_px'] + r * 240:c['y_px'] + (r + 1) * 240, c['x_px'] + cc * 96:c['x_px'] + (cc + 1) * 96]
        x0 = 240 - 96 + k * 96
        out[120:360, x0:x0 + 96] = sub
    return out


def composite(base, ovs, zone, wear=1.0):
    st = hexrgb(ZC[zone]); bone = hexrgb(LAY['colours']['bone']); ink = hexrgb(LAY['colours']['ink'])
    def apply(col, t, hz, norm):
        R, G, B, Al = t[..., 0], t[..., 1], t[..., 2], t[..., 3]
        col = col * ((0.72 + 0.46 * R) / norm)[..., None]
        pc = bone[None, None] * (1 - B[..., None]) + hz[None, None] * B[..., None]
        col = col + (pc - col) * (G * LAY['paint_strength'] * wear)[..., None]
        return col + (ink[None, None] - col) * Al[..., None]
    col = apply(np.broadcast_to(st, (N, N, 3)).astype(np.float32), base, hexrgb(LAY['colours']['hazard']), 0.95)
    for t, tint in ovs:
        col = apply(col, t, hexrgb(LAY['colours'][tint or 'hazard']), 0.95)
    return np.clip(col, 0, 1)


LAMPS = [(24.6, y) for y in (6, 30, 54)] + [(47.4, y) for y in (18, 42)] + [(4, 20), (60, 52), (12, 46)]


def layout(out):
    os.makedirs(out, exist_ok=True)
    A = atlas(); R = recipe(); S = 8 * N
    day = np.zeros((S, S, 3), np.float32)
    info = {}
    for (c, r), (zone, (bname, rot, mir), ovs) in R.items():
        base = tile(A, bname, rot, mir)
        ol = []
        for name, orot, sub, tint in ovs:
            if name == 'ov-digits':
                t = digits_overlay(A, sub)
            else:
                t = tile(A, name, 0).copy()
                if sub is not None:          # sub-index window in the tile's own frame, before rotation
                    m = quad_mask(sub); t[~m, 0] = 0.5; t[~m, 1:] = 0
                t = np.rot90(t, -orot)
            ol.append((t, tint))
        hh = ((c * 2654435761) ^ (r * 40503)) & 0xff
        steps = (hh % 7) - 3 - (3 if hh % 6 == 0 else 0)       # +-3 steps per slab, a darker repour about 1 in 6 (zones paper)
        col = composite(base, ol, zone) * (1 + 0.025 * steps)
        y0 = (7 - r) * N
        day[y0:y0 + N, c * N:(c + 1) * N] = col
        info['%d,%d' % (c, r)] = {'zone': zone, 'base': bname, 'rot': rot, 'overlays': [o[0] for o in ovs]}
    Image.fromarray((day * 255).round().astype(np.uint8)).save(os.path.join(out, 'ground-day.png'))
    # night: cool ambient plus sodium pools from the street lamps (light multiplies albedo)
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    wx, wy = xx / N * 8, 64 - yy / N * 8
    light = np.broadcast_to(np.array([0.30, 0.33, 0.48], np.float32), (S, S, 3)).copy()
    sod = hexrgb('#ff9a2e')
    for lx, ly in LAMPS:
        f = np.exp(-((wx - lx) ** 2 + (wy - ly) ** 2) / (2 * 6.5 ** 2))
        light += sod[None, None] * (1.15 * f)[..., None]
    night = np.clip(day * light, 0, 1)
    Image.fromarray((night * 255).round().astype(np.uint8)).save(os.path.join(out, 'ground-night.png'))
    json.dump({'cells': info, 'lamps': LAMPS}, open(os.path.join(out, 'layout.json'), 'w'), indent=1)
    print('layout', out)


def label(img, text, font, xy=(10, 8), pad=6):
    d = ImageDraw.Draw(img)
    b = d.textbbox(xy, text, font=font)
    d.rectangle([b[0] - pad, b[1] - pad, b[2] + pad, b[3] + pad], fill=(244, 236, 220))
    d.text(xy, text, fill=(20, 20, 30), font=font)


def sheet(src):
    f15, f18, f24 = (ImageFont.truetype(FONT, s) for s in (15, 18, 24))
    W = 2400
    # atlas panel: the colour view with cell labels
    av = Image.open(os.path.join(KIT, LAY['atlas_view'])).convert('RGB').resize((1000, 1000), Image.LANCZOS)
    d = ImageDraw.Draw(av)
    for c in LAY['cells']:
        x, y = c['col'] * 250, c['row'] * 250
        t = '%d,%d %s' % (c['row'], c['col'], c['name'])
        b = d.textbbox((x + 8, y + 8), t, font=f15)
        d.rectangle([b[0] - 3, b[1] - 2, b[2] + 3, b[3] + 2], fill=(244, 236, 220)); d.text((x + 8, y + 8), t, fill=(20, 20, 30), font=f15)
    shots = [('game-day.png', 'gameplay camera, day (19 m back, 7.5 m up, 12 deg down, FOV 60)'),
             ('game-night.png', 'gameplay camera, night (sodium pools)'),
             ('top-day.png', 'top-down, day: 8 x 8 cells of 8 m'), ('top-night.png', 'top-down, night')]
    ims = {}
    for f, t in shots:
        p = os.path.join(src, f)
        if os.path.exists(p): ims[f] = (Image.open(p).convert('RGB'), t)
    gw = W - 1000 - 30
    g1 = ims['game-day.png'][0].resize((gw, gw * 9 // 16), Image.LANCZOS)
    g2 = ims['game-night.png'][0].resize((gw, gw * 9 // 16), Image.LANCZOS)
    label(g1, ims['game-day.png'][1], f18); label(g2, ims['game-night.png'][1], f18)
    tw = (W - 30) // 2
    t1 = ims['top-day.png'][0].resize((tw, tw), Image.LANCZOS); t2 = ims['top-night.png'][0].resize((tw, tw), Image.LANCZOS)
    label(t1, ims['top-day.png'][1], f18); label(t2, ims['top-night.png'][1], f18)
    pieces = json.load(open(os.path.join(HERE, 'ground-pieces.json')))
    PT = 290
    rowsH = PT + 50
    H = 60 + max(1000, 2 * g1.height + 10) + 20 + tw + 20 + rowsH + 70
    sh = Image.new('RGB', (W, H), (244, 236, 220)); d = ImageDraw.Draw(sh)
    d.text((14, 14), 'ASSET-094 Foundry ground (review, 0 CU): G atlas, 4 x 4 cells of 8 m tiles (left, composited on #5b5651); zone sampler with ground pieces, an 8 m mech block and a 2 m person',
           fill=(20, 20, 30), font=f24)
    y = 60
    sh.paste(av, (10, y)); sh.paste(g1, (1030, y)); sh.paste(g2, (1030, y + g1.height + 10))
    y += max(1000, 2 * g1.height + 10) + 20
    sh.paste(t1, (10, y)); sh.paste(t2, (20 + tw, y))
    # zone key on the top-down
    zk = 'zones: west cols 0-2 works yard (rows 0-3, hall face, ramp, trench, bays 07 / 12) and furnace apron (rows 4-7); street cols 3-5 (edge lines, kerb drains, GovRed State stop line row 7); east plant edge (rows 0-3), rail yard (4-5), quay (6-7, water east)'
    y += tw + 6
    d.text((14, y), zk, fill=(20, 20, 30), font=f15)
    y += 24
    x = 10
    for pid, row in pieces.items():
        p = os.path.join(src, 'piece-%s.png' % pid)
        if not os.path.exists(p): continue
        im = Image.open(p).convert('RGB').resize((PT, PT), Image.LANCZOS)
        sh.paste(im, (x, y))
        d.text((x + 4, y + PT + 2), pid, fill=(20, 20, 30), font=f18)
        d.text((x + 4, y + PT + 24), '%g x %g x %g h   tri %d / %s' % (row['w'], row['depth'], row['h'], row['tri0'], row['tri1'] or '-'),
               fill=(70, 70, 80), font=f15)
        x += PT + 5
    out = os.path.join(KIT, 'preview', 'ground-sheet.png')
    sh.save(out, optimize=True)
    print('wrote', os.path.relpath(out, REPO), sh.size)


if __name__ == '__main__':
    mode, d = sys.argv[1], sys.argv[2]
    layout(d) if mode == 'layout' else sheet(d)
