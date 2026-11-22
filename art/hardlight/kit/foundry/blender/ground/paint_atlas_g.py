#!/usr/bin/env python3
"""Paint and pack the Foundry ground atlas (set g, ASSET-094): 4 x 4 cells of 512 px, one 8 m tile each.

  python3 art/hardlight/kit/foundry/blender/ground/paint_atlas_g.py            # paint the 16 sources, then pack
  python3 art/hardlight/kit/foundry/blender/ground/paint_atlas_g.py --pack     # pack only (a painter replaced a source)

The contract is design/plans/2026-11-22-foundry-industrial-floor-look.md section 5:
- Each tile is painted at 480 px (60 px/m) as a palette-keyed source, `src/tile-<row><col>.png`:
  grey (r = g = b) is tone, pure bone #e2d8bc and pure hazard #d6a75c are paint, pure ink #141425 is the ink line.
- The pack step decodes the keys into channels (R tone, 0.5 = the street; G paint coverage; B paint colour 0 bone,
  1 hazard; A ink line), wraps a 16 px gutter round each tile, and writes the linear RGBA atlas
  `foundry-kit-g-ground.png` (2048). `foundry-kit-g-ground.jpg` is the same atlas composited on the Foundry street
  colour, for eyes only (never imported).
- Every base tile tiles on all four edges; the 8 m sawn joint sits on the tile border at half width (3 px ink, a
  7 px darker groove: two neighbours make one 0.25 m joint with a 6 px ink line). Ink lines are 6 px, hand-wobbled.
Deterministic: fixed seeds, periodic FFT noise, no clock. Same command, same bytes.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..', '..'))
KIT = os.path.abspath(os.path.join(HERE, '..', '..'))
SRC = os.path.join(HERE, 'src')
LAY = json.load(open(os.path.join(HERE, 'trim_layout_g.json')))
N = LAY['tile_px']; M = LAY['px_per_m']; CELL = LAY['cell_px']; GUT = LAY['gutter_px']; SIZE = LAY['size_px']
KEY = {k: tuple(int(LAY['keys'][k][i:i + 2], 16) for i in (1, 3, 5)) for k in ('bone', 'hazard', 'ink')}
INK_W = LAY['ink_px']
Y, X = np.mgrid[0:N, 0:N].astype(np.float32)


# ---------- periodic helpers
def wd(a):
    """Wrapped delta in px (-N/2 .. N/2)."""
    return (a + N / 2) % N - N / 2


def noise(seed, scale_px, beta=2.0):
    """Periodic smooth noise, mean 0, std 1: white noise filtered by 1/f^beta above scale_px."""
    r = np.random.default_rng(seed)
    w = r.standard_normal((N, N))
    f = np.fft.fftfreq(N)
    fr = np.sqrt(f[None, :] ** 2 + f[:, None] ** 2)
    fc = 1.0 / scale_px
    filt = 1.0 / np.maximum(fr, fc) ** (beta / 2) * np.exp(-(fr / (fc * 3)) ** 2)
    filt[0, 0] = 0
    n = np.real(np.fft.ifft2(np.fft.fft2(w) * filt))
    return ((n - n.mean()) / (n.std() + 1e-9)).astype(np.float32)


def shift(m, dy, dx):
    return np.roll(np.roll(m, dy, 0), dx, 1)


def dilate(m, r):
    out = m.copy()
    for d in range(1, r + 1):
        out |= shift(m, d, 0) | shift(m, -d, 0)
    o2 = out.copy()
    for d in range(1, r + 1):
        o2 |= shift(out, 0, d) | shift(out, 0, -d)
    return o2


def erode(m, r):
    return ~dilate(~m, r)


def outline(m, w=INK_W):
    """An ink band of width w centred on the mask's boundary (wraps)."""
    h = w // 2
    return dilate(m, h) & ~erode(m, w - h)


class Tile:
    def __init__(self, seed, base=0.5):
        self.seed = seed
        self.T = np.full((N, N), base, np.float32)
        self.P = np.zeros((N, N), np.uint8)      # 0 none, 1 bone, 2 hazard
        self.I = np.zeros((N, N), bool)
        self.WX = 0.9 * noise(seed + 900, 110); self.WY = 0.9 * noise(seed + 901, 110)   # the hand wobble
        self.Xw = X + self.WX; self.Yw = Y + self.WY

    # shapes on wobbled, wrapped coordinates
    def rect(self, x0, x1, y0, y1, wob=True):
        xs, ys = (self.Xw, self.Yw) if wob else (X, Y)
        cx, hw = (x0 + x1) / 2, (x1 - x0) / 2
        cy, hh = (y0 + y1) / 2, (y1 - y0) / 2
        mx = np.ones((N, N), bool) if hw >= N / 2 else np.abs(wd(xs - cx)) <= hw
        my = np.ones((N, N), bool) if hh >= N / 2 else np.abs(wd(ys - cy)) <= hh
        return mx & my

    def disc(self, cx, cy, r, wob=True):
        xs, ys = (self.Xw, self.Yw) if wob else (X, Y)
        return wd(xs - cx) ** 2 + wd(ys - cy) ** 2 <= r * r

    def dist(self, cx, cy):
        return np.sqrt(wd(self.Xw - cx) ** 2 + wd(self.Yw - cy) ** 2)

    def ink(self, m):
        self.I |= m

    def paint(self, m, colour, wear=0.25, seed=0):
        """Worn paint: lose about `wear` of the area to chips and scuffs (never a perfect fill)."""
        n = noise(self.seed + 300 + seed, 22, 1.6) * 0.75 + noise(self.seed + 400 + seed, 5, 1.0) * 0.45
        keep = n > np.quantile(n[m], wear) if m.any() else m
        self.P[m & keep] = 1 if colour == 'bone' else 2

    def stain(self, cx, cy, rx, ry, d1, d2, seed, rough=0.45):
        """A stain as flat shapes: two tone values at most (d1 outer, d2 inner), ragged edge."""
        dx, dy = wd(X - cx) / rx, wd(Y - cy) / ry
        r = np.sqrt(dx * dx + dy * dy) + rough * noise(self.seed + seed, 26, 1.8) * 0.5
        self.T[r < 1.0] += d1
        self.T[r < 0.55] += d2 - d1

    def joints(self, skip=None):
        """The 8 m sawn joint on all four borders: a 7 px darker groove and a 3 px half ink line, broken where skip."""
        d = np.minimum(np.minimum(X + 0.5, N - 0.5 - X), np.minimum(Y + 0.5, N - 0.5 - Y))
        dw = np.minimum(np.minimum(self.Xw + 0.5, N - 0.5 - self.Xw), np.minimum(self.Yw + 0.5, N - 0.5 - self.Yw))
        groove = d < 7.5; lip = (d >= 7.5) & (d < 10.5)
        line = dw < (INK_W / 2 + 0.35 * noise(self.seed + 77, 30))
        if skip is not None:
            groove &= ~skip; lip &= ~skip; line &= ~skip
        self.T[groove] -= 0.10; self.T[lip] += 0.025
        self.I |= line

    def concrete(self, base_shift=0.0, grain=0.012, cloud=0.035):
        self.T += base_shift + cloud * noise(self.seed + 1, 170) + 0.018 * noise(self.seed + 2, 40) + grain * noise(self.seed + 3, 4, 0.6)

    def source(self):
        """The keyed painting: grey tone, bone and hazard paint, ink on top."""
        g = np.clip(np.round(self.T * 255), 8, 247).astype(np.uint8)
        rgb = np.stack([g, g, g], -1)
        rgb[self.P == 1] = KEY['bone']; rgb[self.P == 2] = KEY['hazard']
        rgb[self.I] = KEY['ink']
        return rgb


# ---------- the sixteen tiles (row, col) as in the look paper's cell table
def slab_a():
    t = Tile(9401); t.concrete()
    t.stain(130, 300, 70, 46, -0.035, -0.06, 11)
    t.stain(360, 120, 40, 58, -0.03, -0.05, 12)
    t.joints(); return t


def slab_b():
    t = Tile(9402); t.concrete(base_shift=-0.01, cloud=0.04)
    t.stain(300, 330, 95, 60, -0.04, -0.07, 21)          # a broad tread darkening
    t.stain(90, 110, 36, 36, -0.05, -0.08, 22)
    t.stain(400, 420, 30, 22, 0.03, 0.03, 23)            # a dusty worn patch
    chip = t.rect(452, 480, 452, 480) & (wd(t.Xw - 466) + wd(t.Yw - 466) > -6)   # a spalled corner at the joint
    t.T[chip] -= 0.09
    t.joints(); return t


def slab_cross():
    t = Tile(9403); t.concrete(cloud=0.03)
    t.stain(330, 140, 50, 40, -0.035, -0.055, 31)
    # 4 m control joints: a fainter 6 px line and a narrow groove across the middle
    v = np.abs(wd(t.Xw - 240)) < 3.0; h = np.abs(wd(t.Yw - 240)) < 3.0
    gv = np.abs(wd(X - 240)) < 5; gh = np.abs(wd(Y - 240)) < 5
    t.T[gv | gh] -= 0.06
    t.ink(v | h)
    t.joints(); return t


def tarmac():
    t = Tile(9404, 0.45); t.concrete(grain=0.02, cloud=0.03)
    for (x0, x1, y0, y1, dv, s) in ((60, 230, 250, 400, -0.07, 41), (300, 420, 70, 180, 0.05, 42)):
        m = t.rect(x0, x1, y0, y1)
        t.T[m] += dv + 0.012 * noise(t.seed + s, 6, 0.8)[m]
        t.ink(outline(m))
    t.stain(380, 330, 45, 70, -0.04, -0.06, 43)
    t.joints(); return t


TR_OUT, TR_IN = 60, 45          # trench half widths: 2 m outer (0.25 m steel lip each side), 1.5 m pit


def trench(t, segs, grates, pipes_r=(11, 8), pipes_o=(-16, 18)):
    """segs: list of ('h'|'v', a0, a1) centre-line runs on y = 240 (h, x from a0 to a1) or x = 240 (v, y a0..a1),
    extended to square corners. grates: list of rects (x0, x1, y0, y1) covered by grating."""
    outer = np.zeros((N, N), bool); inner = np.zeros((N, N), bool)
    def seg(ax, a0, a1, hw):   # along the axis: raw coordinates (a run that leaves the tile never wraps back in)
        if ax == 'h':
            return (t.Xw >= a0) & (t.Xw <= a1) & (np.abs(wd(t.Yw - 240)) <= hw)
        return (t.Yw >= a0) & (t.Yw <= a1) & (np.abs(wd(t.Xw - 240)) <= hw)
    for ax, a0, a1 in segs:
        outer |= seg(ax, a0, a1, TR_OUT); inner |= seg(ax, a0, a1, TR_IN)
    lip = outer & ~inner
    t.T[lip] = 0.60 + 0.02 * noise(t.seed + 61, 20)[lip]
    t.T[inner] = 0.12 + 0.03 * noise(t.seed + 62, 30)[inner]
    pit = inner.copy()                       # the pit floor is ink (deep shadow); lit far wall, pipes and grate bars sit on it
    # the lit far wall: the inner band just below the upper (far, -y) lip and right of the left lip, as seen at 12-25 deg
    far = inner & ~shift(inner, 9, 0)
    t.T[far] = 0.33
    farv = inner & ~shift(inner, 0, 9)
    t.T[farv & ~far] = 0.27
    pit &= ~(far | farv)
    # pipes: shaded cylinders (tone only, light from -y / -x), a shadow on the pit floor, a collar every 2 m
    for o, r in zip(pipes_o, pipes_r):
        for ax, a0, a1 in segs:
            if ax == 'h':
                along, across = X, Y - (240 + o); run = t.rect(a0 - 30, a1 + 30, 0, N, wob=False)
            else:
                along, across = Y, X - (240 - o); run = t.rect(0, N, a0 - 30, a1 + 30, wob=False)
            m = (np.abs(across) <= r) & run & inner
            sh = (across > r) & (across <= r + 7) & run & inner
            t.T[sh] = np.minimum(t.T[sh], 0.10)
            k = np.clip(-across / r, -1, 1)
            tone = 0.36 + 0.24 * k + 0.12 * np.clip(1 - np.abs(k + 0.5) * 3, 0, 1)
            t.T[m] = tone[m]; pit &= ~m
            collar = m & (np.abs(wd(along - 30) % 120 - 0) < 5)
            t.T[collar] += 0.08
    # grates: lit bars across the run over the dark pit, ink frame, a panel end every 2 m
    for g in grates:
        gm = t.rect(*g) & inner
        # F1b: chunky bars, 0.23 m on a 0.6 m pitch (they read at 19 m; F1's 0.15 m on 0.4 m merged into grey)
        if g[1] - g[0] >= g[3] - g[2]:          # run along x: bars across (vertical in the image)
            bars = (np.abs(wd(X - 4) % 36 - 18) < 7)
            ends = np.abs(wd(t.Xw - g[0]) % 120) < 3
        else:
            bars = (np.abs(wd(Y - 4) % 36 - 18) < 7)
            ends = np.abs(wd(t.Yw - g[2]) % 120) < 3
        t.T[gm] *= 0.55
        t.T[gm & bars] = 0.70; pit &= ~(gm & bars)
        t.ink(outline(gm) & dilate(inner, 3) | (gm & ends))
    t.ink(outline(outer, 12) | outline(inner) | pit)    # F1b: the outer edge in thick ink (12 px, 0.2 m)
    return outer


def trench_run():
    t = Tile(9411); t.concrete()
    t.stain(120, 110, 60, 30, -0.04, -0.06, 51)
    t.stain(360, 380, 70, 35, -0.035, -0.05, 52)
    outer = trench(t, [('h', -40, 520)], [(0, 240, 240 - TR_IN, 240 + TR_IN)])
    t.joints(skip=dilate(outer, 2)); return t


def trench_corner():
    t = Tile(9412); t.concrete()
    t.stain(380, 100, 55, 40, -0.035, -0.055, 53)
    outer = trench(t, [('h', -40, 240 + TR_OUT), ('v', 240 - TR_OUT, 520)], [(240 - TR_IN, 240 + TR_IN, 300, 480)],
                   pipes_o=(-22, 3, 25))
    t.joints(skip=dilate(outer, 2)); return t


def trench_t():
    t = Tile(9413); t.concrete()
    t.stain(110, 400, 60, 40, -0.04, -0.06, 54)
    outer = trench(t, [('h', -40, 520), ('v', 240 - TR_OUT, 520)],
                   [(300, 480, 240 - TR_IN, 240 + TR_IN), (240 - TR_IN, 240 + TR_IN, 360, 480)])
    t.joints(skip=dilate(outer, 2)); return t


def hatch_slab():
    t = Tile(9414); t.concrete()
    t.stain(250, 380, 60, 45, -0.035, -0.05, 55)
    for cx, cy in ((130, 150), (330, 150)):
        m = t.rect(cx - 45, cx + 45, cy - 45, cy + 45)
        tread = (np.abs(wd(X + Y) % 30 - 15) < 4) ^ (np.abs(wd(X - Y) % 30 - 15) < 4)
        t.T[m] = 0.56 + 0.04 * tread[m]
        rim = t.rect(cx - 52, cx + 52, cy - 52, cy + 52) & ~m
        t.T[rim] = 0.40
        t.ink(outline(m))
        for hx in (cx - 30, cx + 20):          # hinges on the near edge
            h = t.rect(hx, hx + 12, cy + 36, cy + 46)
            t.T[h] = 0.30
        slot = t.rect(cx - 15, cx + 15, cy - 34, cy - 26)
        t.T[slot] = 0.15
    # the pump stencil: a bone pictogram (a ring with an outflow arrow), 1 m across
    d = t.dist(120, 360)
    ring = (d < 34) & (d > 22)
    tri = (wd(X - 104) >= 0) & (wd(X - 104) < 34) & (np.abs(wd(Y - 360)) < 17 - 0.5 * wd(X - 104))
    stem = t.rect(154, 230, 354, 366)
    head = stem & False
    t.paint(ring | tri | stem, 'bone', 0.15, 1)
    t.joints(); return t


def chequer():
    t = Tile(9421, 0.55); t.concrete(grain=0.008, cloud=0.025)
    # raised lozenges at 0.33 m, alternating, tone only (no ink, nothing finer than 6 px)
    u = X % 20; v = Y % 20; odd = ((X // 20 + Y // 20) % 2).astype(bool)
    a = np.abs((u - 10) - (v - 10)) < 3.2; b = np.abs((u - 10) + (v - 10)) < 3.2
    loz = np.where(odd, a, b) & (np.abs(u - 10) < 7) & (np.abs(v - 10) < 7)
    t.T[loz] += 0.06
    t.T[shift(loz, 2, 2) & ~loz] -= 0.04
    # 2 m plates: weld seams with a bead, rust bloom along some seams, bolt heads
    seam = np.zeros((N, N), bool)
    for k in (120, 240, 360):
        seam |= np.abs(wd(t.Xw - k)) < 3; seam |= np.abs(wd(t.Yw - k)) < 3
    bead = dilate(seam, 5) & ~seam
    t.T[bead] = 0.50 + 0.04 * noise(t.seed + 71, 3, 0.4)[bead]
    rust = dilate(seam | (np.minimum(np.minimum(X, N - 1 - X), np.minimum(Y, N - 1 - Y)) < 3), 14) & (noise(t.seed + 72, 40) > 0.35)
    t.T[rust] -= 0.07
    bolts = np.zeros((N, N), bool)
    for k in range(0, N, 30):
        for c in (12, 108, 132, 228, 252, 348, 372, 468):
            bolts |= t.disc(c, k + 15, 4.5, wob=False) | t.disc(k + 15, c, 4.5, wob=False)
    t.T[bolts] = 0.66
    t.T[shift(bolts, 3, 3) & ~bolts] = 0.32
    t.ink(seam)
    t.joints(); return t


def rail_band():
    t = Tile(9422); t.concrete()
    bed = t.rect(0, N, 132, 348)
    gravel = noise(t.seed + 81, 6, 0.8)
    t.T[bed] = 0.42 + 0.05 * np.round(gravel[bed])/2
    oil = t.rect(0, N, 196, 284) & (noise(t.seed + 82, 35) > -0.4)
    t.T[oil] -= 0.07
    for k in range(10):                           # sleepers every 0.8 m, 2.6 m long, 0.28 m wide
        x0 = k * 48 + 15
        s = t.rect(x0, x0 + 17, 162, 318)
        t.T[s] = 0.60 + 0.02 * noise(t.seed + 83 + k, 12)[s]
        t.T[t.rect(x0 + 17, x0 + 23, 162, 318, wob=False) & ~s] = 0.25
        for ry in (195, 285):                      # tie plates under the rail lines
            t.T[t.rect(x0 - 3, x0 + 20, ry - 6, ry + 6)] = 0.30
    t.ink(outline(bed))
    t.joints(skip=t.rect(-20, 20, 132, 348, wob=False)); return t


def scorched():
    t = Tile(9423); t.concrete(base_shift=-0.03)
    for cx, cy, rx, ry, s in ((150, 160, 110, 80, 91), (360, 330, 90, 110, 92)):
        t.stain(cx, cy, rx, ry, -0.12, -0.24, s, rough=0.6)
        edge = (t.dist(cx, cy) < max(rx, ry) * 1.05) & (t.dist(cx, cy) > max(rx, ry) * 0.92) & (noise(t.seed + s, 15) > 0.3)
        t.T[edge] += 0.04                           # the warm (lighter) scorch edge
    for cx, cy, r in ((380, 110, 60), (110, 380, 48)):  # burn rings, under 1.2 m radius (never a tell ring)
        d = t.dist(cx, cy)
        t.T[(d > r - 7) & (d < r + 7)] -= 0.13
    rg = np.random.default_rng(9423)
    for _ in range(70):                             # slag spatter, dark glassy specks with a 4 px glint
        cx, cy = rg.uniform(0, N, 2); r = rg.uniform(4, 9)
        m = t.disc(cx, cy, r, wob=False)
        t.T[m] = 0.13
        t.T[t.disc(cx - r * 0.35, cy - r * 0.35, 2.2, wob=False) & m] = 0.42
    for _ in range(6):                              # cooled drips, elongated
        cx, cy = rg.uniform(40, 440, 2)
        t.stain(cx, cy, rg.uniform(8, 12), rg.uniform(26, 44), -0.2, -0.2, int(rg.integers(100, 999)), rough=0.2)
    t.joints(); return t


def drain_slab():
    t = Tile(9424); t.concrete(base_shift=-0.02)
    wet = np.minimum(t.dist(140, 330), t.dist(380, 330) * 0.9)
    t.T[wet < 150] -= 0.05; t.T[wet < 85] -= 0.05
    chan = t.rect(170, 350, 318, 342)
    t.T[chan] = 0.18; t.ink(outline(chan))
    mh = t.disc(140, 330, 30); rim = t.disc(140, 330, 40) & ~mh
    t.T[rim] = 0.58
    ang = np.arctan2(wd(Y - 330), wd(X - 140))
    t.T[mh] = 0.44 + 0.05 * (np.abs(np.sin(ang * 4)) > 0.5)[mh]
    t.ink(outline(t.disc(140, 330, 40)) | outline(mh))
    g = t.rect(350, 410, 300, 360)
    slots = np.abs(wd(X - 350) % 15 - 7.5) < 3.5
    t.T[g] = 0.52; t.T[g & slots & t.rect(356, 404, 306, 354, wob=False)] = 0.10
    t.ink(outline(g))
    t.stain(300, 120, 70, 40, -0.035, -0.05, 101)
    t.joints(); return t


def overlay_hazard():
    t = Tile(9431); t.T[:] = 0.5
    band = t.rect(0, N, 420, 480 + 1)
    s = ((np.abs(wd(X - 240)) + Y) % 48) < 24
    t.T[band & ~s] = 0.26
    t.paint(band & s, 'hazard', 0.22, 1)
    t.ink(np.abs(wd(t.Yw - 420)) < 3)
    return t


def overlay_box():
    t = Tile(9432); t.T[:] = 0.5
    L = t.rect(51, 240, 51, 69) | t.rect(51, 69, 51, 240)
    walk = t.rect(0, N, 402, 420)
    t.paint(L, 'bone', 0.22, 1); t.paint(walk, 'bone', 0.3, 2)
    return t


def overlay_digits():
    t = Tile(9433); t.T[:] = 0.5
    font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 400)
    S = 4                                           # supersample, then threshold
    gap = LAY['digits']['bridge_px']
    bridges = {'0': [(0.5, 0.0, 0.2), (0.5, 0.8, 1.0)], '4': [(0.42, 0.62, 0.8)], '6': [(0.55, 0.45, 0.62), (0.5, 0.82, 1.0)],
               '8': [(0.5, 0.0, 0.16), (0.5, 0.42, 0.58), (0.5, 0.84, 1.0)], '9': [(0.45, 0.0, 0.18), (0.45, 0.38, 0.55)]}
    digits = np.zeros((N, N), bool)
    for i in range(10):
        r, c = divmod(i, 5)
        cx0, cy0 = c * 96, r * 240
        gw, gh = 74, 196                            # glyph box inside the 96 x 240 cell
        im = Image.new('L', (400, 500), 0); d = ImageDraw.Draw(im)
        bb = d.textbbox((0, 0), str(i), font=font)
        d.text((-bb[0] + 10, -bb[1] + 10), str(i), font=font, fill=255)
        im = im.crop((10, 10, 10 + bb[2] - bb[0], 10 + bb[3] - bb[1])).resize((gw * S, gh * S), Image.LANCZOS)
        g = np.asarray(im.resize((gw, gh), Image.LANCZOS)) > 110
        for bx, y0, y1 in bridges.get(str(i), []):
            x = int(bx * gw)
            g[int(y0 * gh):int(y1 * gh), x - gap // 2:x + gap // 2] = False
        ox, oy = cx0 + (96 - gw) // 2, cy0 + (240 - gh) // 2
        digits[oy:oy + gh, ox:ox + gw] |= g
    t.paint(digits, 'bone', 0.15, 3)
    return t


def overlay_stains():
    t = Tile(9434); t.T[:] = 0.5
    # F1b: about twice F1's depth, so a stain reads under the FLAT look at 19 m (the shader's HlGroundStain maps R to tone and hue)
    t.stain(120, 120, 80, 62, -0.26, -0.36, 111, rough=0.6)              # oil splat
    for k in range(3):
        t.stain(70 + 45 * k, 190, 9, 26, -0.24, -0.24, 112 + k, rough=0.2)
    t.stain(360, 120, 78, 78, -0.17, -0.27, 121, rough=0.7)              # rust bloom
    t.stain(360, 190, 14, 40, -0.17, -0.22, 122, rough=0.3)
    yy = Y - 240; xx = X                                                  # tyre smear: two curved strips 1.8 m apart
    for off in (300, 408):
        cxv = off + 0.0016 * (yy - 120) ** 2 - 24
        m = (np.abs(X - cxv) < 11) & (Y > 260) & (Y < 460) & (X < 240)
        t.T[m & (noise(t.seed + off, 18) > -0.6)] -= 0.15
    for off in (52, 160):
        cxv = off + 0.0016 * (Y - 360) ** 2
        m = (np.abs(X - cxv) < 11) & (Y > 260) & (Y < 460)
        t.T[m & (noise(t.seed + off, 18) > -0.6)] -= 0.15
    pud = t.dist(360, 360) + 18 * noise(t.seed + 131, 30)
    t.T[pud < 85] -= 0.2
    t.T[(pud < 85) & (pud > 76) & (Y < 360)] += 0.06                     # the far rim catches the sky
    return t


TILES = {(0, 0): slab_a, (0, 1): slab_b, (0, 2): slab_cross, (0, 3): tarmac,
         (1, 0): trench_run, (1, 1): trench_corner, (1, 2): trench_t, (1, 3): hatch_slab,
         (2, 0): chequer, (2, 1): rail_band, (2, 2): scorched, (2, 3): drain_slab,
         (3, 0): overlay_hazard, (3, 1): overlay_box, (3, 2): overlay_digits, (3, 3): overlay_stains}


# ---------- pack
def decode(rgb):
    """Keyed source to (R, G, B, A) float planes."""
    is_k = {k: np.all(rgb == np.array(v, np.uint8), -1) for k, v in KEY.items()}
    keyed = is_k['bone'] | is_k['hazard'] | is_k['ink']
    R = rgb[..., 0].astype(np.float32) / 255.0
    # tone under keys: grow the surrounding tone in (wrapped box mean of unkeyed pixels)
    known = ~keyed; Rk = np.where(known, R, 0.0)
    for _ in range(40):
        if known.all(): break
        s = sum(shift(Rk, dy, dx) for dy in (-1, 0, 1) for dx in (-1, 0, 1))
        c = sum(shift(known.astype(np.float32), dy, dx) for dy in (-1, 0, 1) for dx in (-1, 0, 1))
        grow = ~known & (c > 0)
        Rk = np.where(grow, s / np.maximum(c, 1), Rk); known = known | grow
    R = np.where(keyed, Rk, R)
    G = (is_k['bone'] | is_k['hazard']).astype(np.float32)
    B = is_k['hazard'].astype(np.float32)
    A = is_k['ink'].astype(np.float32)
    return R, G, B, A


def hexrgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255.0


def composite(R, G, B, A, street, night=False, hazard=None):
    """The look paper's section 4 composite, for preview only (sRGB-space approximation)."""
    st = hexrgb(street); bone = hexrgb(LAY['colours']['bone']); hz = hexrgb(hazard or LAY['colours']['hazard'])
    ink = hexrgb(LAY['colours']['ink'])
    c = st[None, None, :] * (0.72 + 0.46 * R)[..., None]
    pc = bone[None, None, :] * (1 - B[..., None]) + hz[None, None, :] * B[..., None]
    c = c + (pc - c) * (G * LAY['paint_strength'])[..., None]
    c = c + (ink[None, None, :] - c) * A[..., None]
    return np.clip(c, 0, 1)


def pack():
    planes = np.zeros((SIZE, SIZE, 4), np.float32)
    for cell in LAY['cells']:
        r, c = cell['row'], cell['col']
        rgb = np.asarray(Image.open(os.path.join(SRC, 'tile-%d%d.png' % (r, c))).convert('RGB'))
        assert rgb.shape[:2] == (N, N), cell
        R, G, B, A = decode(rgb)
        t = np.stack([R, G, B, A], -1)
        t = np.pad(t, ((GUT, GUT), (GUT, GUT), (0, 0)), mode='wrap')
        planes[r * CELL:(r + 1) * CELL, c * CELL:(c + 1) * CELL] = t
    out8 = np.clip(np.round(planes * 255), 0, 255).astype(np.uint8)
    Image.fromarray(out8, 'RGBA').save(os.path.join(KIT, LAY['atlas']), optimize=False, compress_level=9)
    col = composite(*[planes[..., i] for i in range(4)], LAY['colours']['street'])
    Image.fromarray((col * 255).round().astype(np.uint8)).save(os.path.join(KIT, LAY['atlas_view']), quality=92)
    print('wrote', LAY['atlas'], LAY['atlas_view'], SIZE)


def paint():
    os.makedirs(SRC, exist_ok=True)
    for (r, c), fn in TILES.items():
        t = fn()
        Image.fromarray(t.source()).save(os.path.join(SRC, 'tile-%d%d.png' % (r, c)), compress_level=9)
        cov = (t.P > 0).mean(); ink = t.I.mean()
        print('tile %d%d %-16s paint %4.1f%% ink %4.1f%%' % (r, c, fn.__name__, cov * 100, ink * 100))


if __name__ == '__main__':
    if '--pack' not in sys.argv: paint()
    pack()
