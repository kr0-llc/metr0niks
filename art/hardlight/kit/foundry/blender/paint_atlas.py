#!/usr/bin/env python3
"""Paint the Foundry kit trim atlas (set f): 2048 x 2048, value and ink line only.

  python3 art/hardlight/kit/foundry/blender/paint_atlas.py

Reads trim_layout.json (the strip table) and writes the atlas to
  art/hardlight/kit/foundry/foundry-kit-f-trim.jpg
  unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-f-trim.jpg
Flat masses (JSR), ink only where trim meets mass, wide rust streaks and grime as darker value (grime on the base and plinth only),
a glow strip and a glazing strip with mullions. Colour comes from the role vertex colours.
Deterministic: one seed, one atlas. Every strip tiles in U (wraps at 2048 px)."""
import json, os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
import sys
if '--set' in sys.argv and sys.argv[sys.argv.index('--set') + 1].lower() == 'h':   # the housing atlas (ASSET-086): its own painter and layout
    import runpy
    runpy.run_path(os.path.join(HERE, 'paint_atlas_h.py'), run_name='__main__')
    sys.exit(0)
L = json.load(open(os.path.join(HERE, 'trim_layout.json')))
N = L['size_px']; PPM = L['px_per_m']
INK, MASS = 0.11, 0.93
rng = np.random.default_rng(81)
img = np.ones((N, N), np.float32)


def strip(name):
    s = next(s for s in L['strips'] if s['name'] == name)
    return s['y_px'], s['h_px']


def wobble(x, amp, period_px, phase):  # hand-drawn line thickness / edge wobble, periodic over 2048
    return amp * np.sin(2 * np.pi * (x / period_px) + phase)


def fill(y0, y1, x0, x1, v):
    xs = np.arange(x0, x1) % N
    img[max(y0, 0):min(y1, N), xs] = v


def darken(y0, y1, x0, x1, amt):
    xs = np.arange(x0, x1) % N
    img[max(y0, 0):min(y1, N), xs] -= amt


def hline(y, x0, x1, th, v=INK, wob=1.5):
    for x in range(x0, x1):
        t = th + wobble(x, wob, 211.0, y * 0.37)
        a, b = int(round(y - t / 2)), int(round(y + t / 2))
        img[max(a, 0):min(b, N), x % N] = v


def vline(x, y0, y1, th, v=INK, wob=1.2):
    for y in range(y0, y1):
        t = th + wobble(y, wob, 97.0, x * 0.21)
        a, b = int(round(x - t / 2)), int(round(x + t / 2))
        img[y, np.arange(a, b) % N] = v


def rect(x0, y0, x1, y1, th, v=INK):
    hline(y0 + th // 2, x0, x1, th, v); hline(y1 - th // 2, x0, x1, th, v)
    vline(x0 + th // 2, y0, y1, th, v); vline(x1 - th // 2, y0, y1, th, v)


def streak(x, y0, length, width, amt, sy, sh):
    """A rust or grime streak running down from y0, tapered, clipped to the strip [sy, sy+sh)."""
    for i in range(int(length)):
        y = y0 + i
        if y < sy or y >= sy + sh: continue
        f = 1.0 - i / length
        w = max(1, int(width * (0.4 + 0.6 * f) + wobble(i, 1.5, 37.0, x)))
        xs = np.arange(int(x - w / 2), int(x + w / 2)) % N
        img[y, xs] -= amt * (0.35 + 0.65 * f)


def grime_up(sy, sh, height_px, amt):
    """Grime rising from the strip bottom with a ragged top edge (a flat darker mass, not a gradient)."""
    xs = np.arange(N)
    top = sy + sh - height_px + (wobble(xs, 10, 173.0, 0.3) + wobble(xs, 6, 61.0, 1.1)).astype(int)
    for x in range(N):
        img[top[x]:sy + sh, x] -= amt
        img[top[x]:top[x] + 3, x] -= amt * 0.6  # a soft ink-ish lip at the top of the grime


def crack(x, y, steps, sy, sh):
    for _ in range(steps):
        x += rng.integers(-3, 4); y += rng.integers(1, 5)
        if sy <= y < sy + sh - 2:
            img[y:y + 2, np.arange(x, x + 3) % N] = INK + 0.15


def safe_x(seg_m=4.0, margin_m=0.35):
    """A random x (px) at least margin_m from every 4 m bay line, so streaks never cross a bay seam."""
    while True:
        x = int(rng.integers(0, N))
        m = (x / PPM) % seg_m
        if margin_m < m < seg_m - margin_m: return x


def shape_streak(x, y0, length, width, amt, sy, sh):
    """A rust streak drawn as a shape (concept A): a flat darker band hanging from y0, full value for most of its length,
    narrowing and fading over the last third, with a hand-drawn wobble on both edges. Clipped to the strip."""
    for i in range(int(length)):
        y = y0 + i
        if y < sy or y >= sy + sh: continue
        f = i / length
        taper = 1.0 if f < 0.6 else 1.0 - (f - 0.6) / 0.4
        w = max(4.0, width * (0.55 + 0.45 * taper))
        c = x + wobble(i, 2.0, 41.0, x * 0.13)
        xs = np.arange(int(c - w / 2), int(c + w / 2)) % N
        img[y, xs] -= amt * (0.5 + 0.5 * taper)


def panel_wash(sy, sh):
    """The clean panel value: flat, with a faint wash over 16 m in U only, so no storey ever repeats in V."""
    xs = np.arange(N)
    wash = 0.012 * np.sin(2 * np.pi * xs / 2048.0 + 0.4) + 0.006 * np.sin(2 * np.pi * xs / 1024.0 + 1.7)
    img[sy:sy + sh, :] = MASS + wash[None, :]


# ---- 0 mass: the hall base only (V pinned from the plinth top to the base top, 6.3 m in 256 px)
sy, sh = strip('mass')
BPM = sh / 6.3                       # px per metre in V on the base
panel_wash(sy, sh)
img[sy:sy + sh, :] -= 0.03           # the base reads a touch darker than the floors above, as in concept B
grime_up(sy, sh, int(1.0 * BPM), 0.10)
for seg in range(N // 512):          # one or two wide streaks per 4 m, hanging from the base top belt
    for k in range(int(rng.integers(1, 3))):
        x = seg * 512 + int(rng.uniform(0.7, 3.3) * PPM)
        shape_streak(x, sy, rng.uniform(1.5, 3.0) * BPM, rng.uniform(0.25, 0.4) * PPM, 0.18, sy, sh)
for _ in range(6):
    crack(safe_x(), sy + int(rng.integers(20, sh - 60)), int(rng.integers(6, 14)), sy, sh)

# ---- 10 panel: middle floors, the top band, pilasters, pier shafts (clean: no lines, no grime, no streaks)
sy, sh = strip('panel')
panel_wash(sy, sh)

# ---- 11 streak: the panel with rust streaks hanging from the strip head (pinned to a sill; 4 m in 128 px)
sy, sh = strip('streak')
panel_wash(sy, sh)
SPM = sh / 4.0
for seg in range(N // 512):
    n = int(rng.integers(1, 3))
    for k in range(n):
        lo, hi = (0.7, 3.3) if n == 1 else ((0.75, 1.9) if k == 0 else (2.1, 3.25))
        x = seg * 512 + int(rng.uniform(lo, hi) * PPM)
        shape_streak(x, sy, rng.uniform(1.5, 3.5) * SPM, rng.uniform(0.25, 0.4) * PPM, 0.2, sy, sh)

# ---- 1 glazing: 4 segments of 4 m, one window pattern each
sy, sh = strip('glazing')
fill(sy, sy + sh, 0, N, 0.84)
for seg in range(4):
    x0 = seg * 512
    # a diagonal glint (lighter) and dirt in the lower corners
    for i in range(sh):
        a = x0 + 60 + int(i * 0.9); img[sy + i, a:min(a + 46, x0 + 500)] = 0.97
        a2 = x0 + 260 + int(i * 0.9); img[sy + i, a2:min(a2 + 18, x0 + 500)] = 0.95
    darken(sy + sh - 40, sy + sh, x0, x0 + 512, 0.10)
    if seg == 0:   # 3 panes + transom
        for k in (1, 2): vline(x0 + k * 512 // 3, sy, sy + sh, 12)
        hline(sy + sh // 3, x0, x0 + 512, 10)
    elif seg == 1:  # 4 tall panes, small top lights
        for k in (1, 2, 3): vline(x0 + k * 128, sy, sy + sh, 10)
        hline(sy + 52, x0, x0 + 512, 9)
    elif seg == 2:  # 2 x 2 grid and a cracked pane
        vline(x0 + 256, sy, sy + sh, 14); hline(sy + sh // 2, x0, x0 + 512, 12)
        cx, cy = x0 + 380, sy + 60
        for ang in np.linspace(0, 2 * np.pi, 7, endpoint=False):
            for r in range(4, 70):
                px, py = int(cx + r * np.cos(ang)), int(cy + r * np.sin(ang))
                if sy < py < sy + sh // 2 - 6: img[py:py + 2, (px % N):(px % N) + 2] = INK + 0.1
    else:          # dirty 3 panes, one boarded (a dark pane with plank lines)
        for k in (1, 2): vline(x0 + k * 512 // 3, sy, sy + sh, 12)
        darken(sy, sy + sh, x0, x0 + 512, 0.10)
        fill(sy + 6, sy + sh - 6, x0 + 342, x0 + 506, 0.62)
        for k in range(1, 5): hline(sy + k * sh // 5, x0 + 342, x0 + 506, 5)
    rect(x0, sy, x0 + 512, sy + sh, 14)

# ---- 2 glow: continuous furnace band / sawtooth glazing
sy, sh = strip('glow')
fill(sy, sy + sh, 0, N, 1.0)
for k in range(N // 64):
    vline(k * 64, sy, sy + sh, 6 if k % 4 else 10, 0.16, 0.6)
    if k % 7 == 3: fill(sy + 8, sy + sh - 8, k * 64 + 4, k * 64 + 60, 0.72)  # a dimmer pane, not a dark one
hline(sy + int(sh * 0.38), 0, N, 5, 0.22, 0.5)
hline(sy + 6, 0, N, 12); hline(sy + sh - 6, 0, N, 12)

# ---- 3 roller door
sy, sh = strip('roller')
fill(sy, sy + sh, 0, N, 0.88)
for y in range(sy + 14, sy + sh - 22, 16):
    hline(y, 0, N, 3, 0.42, 0.0); hline(y + 3, 0, N, 2, 0.97, 0.0)
grime_up(sy, sh, 60, 0.13)
for _ in range(16): streak(safe_x(), sy + 20, rng.integers(40, 160), rng.integers(6, 14), 0.16, sy, sh)
hline(sy + sh - 12, 0, N, 22); hline(sy + 4, 0, N, 8)

# ---- 4 trim
sy, sh = strip('trim')
fill(sy, sy + sh, 0, N, 0.91)
for x in range(32, N, 64):   # one sparse rivet row
    yy = sy + sh // 2
    img[yy - 3:yy + 3, x - 3:x + 3] = 0.45
for _ in range(16): streak(int(rng.integers(0, N // 64)) * 64 + 32, sy + sh // 2 + 4, rng.integers(14, 40), 6, 0.16, sy, sh)
hline(sy + 6, 0, N, 12); hline(sy + sh - 6, 0, N, 12)   # round 2: no 2 m joints (they doubled the pilaster and jamb lines)

# ---- 5 plinth (r3: 128 px, the r2 drawing scaled by f; the same rng calls, so later strips keep their draws)
sy, sh = strip('plinth')
f = sh / 256.0
fill(sy, sy + sh, 0, N, 0.82)
grime_up(sy, sh, int(1.15 * PPM * f), 0.14)
grime_up(sy, sh, int(0.45 * PPM * f), 0.10)
for _ in range(40):  # street splash: small flat dark blobs near the foot
    cx, cy, r = int(rng.integers(0, N)), sy + sh - int(int(rng.integers(10, 110)) * f), max(2, int(int(rng.integers(3, 10)) * 0.8))
    yy, xx = np.ogrid[-r:r, -r:r]
    m = (xx * xx + yy * yy) < r * r
    ys = np.clip(np.arange(cy - r, cy + r), sy, sy + sh - 1)
    img[np.ix_(ys, np.arange(cx - r, cx + r) % N)] -= 0.12 * m
for k in range(N // 256): vline(k * 256, sy, sy + sh, 5, 0.3, 0.5)
for _ in range(14): crack(int(rng.integers(0, N)), sy + int(int(rng.integers(20, 120)) * f), int(rng.integers(10, 30)), sy, sh)   # same steps: the rng stream stays
hline(sy + 5, 0, N, 10)

# ---- 6 plated (r4: whole-bay sheet plating, the tech-artist's change 6). One sheet per 4 m U segment, 2 m tall at 128 px/m:
# a flat mass value a touch under the panel (the implementer colours it with the wall mass, so it reads one tone darker), a rivet
# row along the head and the foot, wide rust streaks hanging from the head row, thin ink at the sheet edges. No patches, no
# outline box. Also the canopy deck and the AC casings (trim role). Own rng (7082) so the strips after it keep their draws.
sy, sh = strip('plated')
rp = np.random.default_rng(7082)
for seg in range(4):
    x0 = seg * 512
    fill(sy, sy + sh, x0, x0 + 512, 0.86 + (-0.05 if seg == 3 else rp.uniform(-0.015, 0.015)))   # seg 3: an older, darker sheet
    for x in range(x0 + 16, x0 + 512, 32):                    # rivet rows, 0.25 m pitch, 0.12 m in from head and foot
        for yy in (sy + 18, sy + sh - 18):
            img[yy - 4:yy + 4, x - 4:x + 4] = 0.38
        if rp.random() < 0.3:                                 # a short drip under a head rivet
            shape_streak(x, sy + 22, rp.uniform(16, 40), 6, 0.12, sy, sh)
    for _ in range(int(rp.integers(1, 3))):                   # one or two wide streaks from the head row (A's wear, readable at 22 m)
        shape_streak(x0 + int(rp.uniform(60, 452)), sy + 22, rp.uniform(90, 200), rp.uniform(24, 40), 0.12, sy, sh)
    grime = int(rp.uniform(14, 26))                           # a little dirt held on the foot row
    darken(sy + sh - grime, sy + sh, x0, x0 + 512, 0.05)
    vline(x0 + 2, sy, sy + sh, 4, INK + 0.25, 0.3)            # sheet end (under a pilaster on a bay; a joint on the canopy)
hline(sy + 4, 0, N, 7); hline(sy + sh - 4, 0, N, 7)

# ---- 7 roof (r4, kr0: "rust is more of a texture"; the tech-artist read r3 as clay tile): corrugated rust sheet metal.
# r3's 1 m sheets of their own value with a staggered lap on each made a brick bond, so it read as tile from 90 m. r4 keeps
# every feature long in V (down the slope): ribs every 0.5 m (lit crest, shaded flank, dark trough line) with a minor rib
# between, oxidised sheets as whole-length darker columns, one straight lap across the full width at the strip head (the
# deck repeats the strip every 2 m, so a lap every 2 m there; on a sawtooth slope the sheet runs ridge to eave), rivet rows
# on the crests at the lap and mid-sheet, rust streaks running down from the rivets, patches stretched down the slope.
# U along the ridge at 128 px/m, one 4 m segment (512 px) per roof bay; own rng (7081), so the strips after it keep their draws.
sy, sh = strip('roof')
rr = np.random.default_rng(7081)
xs = np.arange(N)
base = np.full(N, 0.86, np.float32)
for seg in range(N // 512):                       # sheets 1 m wide: near-equal values; one oxidised sheet per bay, sometimes two
    vals = rr.uniform(-0.012, 0.012, 4)
    old = rr.choice(4, 2, replace=False)
    vals[old[0]] = -0.09
    if rr.random() < 0.5: vals[old[1]] = -0.05
    for k in range(4): base[seg * 512 + k * 128:seg * 512 + (k + 1) * 128] += vals[k]
img[sy:sy + sh, :] = base[None, :]
ph = (xs % 64) / 64.0                             # major rib every 0.5 m: crest, flank, trough
corr = np.where(ph < 0.30, 0.06, np.where(ph < 0.50, 0.01, np.where(ph < 0.80, -0.08, -0.03)))
corr = corr + np.where(np.abs(((xs + 32) % 64) - 0) < 3, -0.03, 0.0)   # a faint minor rib on the crest's far side
img[sy:sy + sh, :] += corr[None, :]
for x in range(0, N, 64): img[sy:sy + sh, np.arange(x + 44, x + 48) % N] = INK + 0.33   # trough line: the rib reads at 60-90 m
for x in range(0, N, 128): img[sy:sy + sh, np.arange(x, x + 3) % N] -= 0.10          # sheet side lap, a thin darker line
yy, xx = np.mgrid[0:sh, 0:N]


def blob(cx, cy, rx, ry, amt, rough=0.3):
    """A ragged rust patch: an ellipse with a wobbly edge, flat value inside (no gradient), clipped to the strip."""
    ang = np.arctan2((yy - cy) / ry, ((xx - cx + N // 2) % N - N // 2) / rx)
    edge = 1.0 + rough * (0.5 * np.sin(3 * ang + cx) + 0.3 * np.sin(7 * ang + cy) + 0.2 * np.sin(13 * ang + rx))
    d = np.sqrt((((xx - cx + N // 2) % N - N // 2) / rx) ** 2 + ((yy - cy) / ry) ** 2)
    m = d < edge
    img[sy:sy + sh, :][m] -= amt
    return m


LAP = 26                                          # the lap: the upper sheet's edge, its shadow, its fixing row
img[sy + LAP - 3:sy + LAP, :] = INK + 0.38       # light: on a deck the strip repeats every 2 m, so a heavy lap would grid it
img[sy + LAP:sy + LAP + 6, :] -= 0.05
MID = sh // 2 + 10
for seg in range(N // 512):
    x0 = seg * 512
    for bx in range(x0 + 6, x0 + 512, 64):        # fixings on the crests: the lap row and a mid-sheet purlin row
        for ry_, p_streak in ((LAP - 12, 0.55), (MID, 0.35)):
            img[sy + ry_ - 3:sy + ry_ + 3, bx - 3:bx + 3] = 0.32
            if rr.random() < p_streak:
                shape_streak(bx, sy + ry_ + 3, rr.uniform(30, 110), rr.uniform(6, 10), 0.13, sy, sh)
    for _ in range(int(rr.integers(2, 4))):      # wide streaks from the lap, down the slope (0.2 to 0.35 m: they survive at 60 m)
        shape_streak(x0 + int(rr.uniform(20, 492)), sy + LAP + 6, rr.uniform(120, 220), rr.uniform(26, 44), 0.11, sy, sh)
    for _ in range(int(rr.integers(1, 3))):      # patches stretched down the slope (water runs down, not across)
        blob(x0 + rr.uniform(30, 482), rr.uniform(70, sh - 50), rr.uniform(12, 26), rr.uniform(36, 70), 0.10)
    for _ in range(int(rr.integers(1, 3))):      # rust where the water sits at the foot, kept narrow so it never makes a row
        blob(x0 + rr.uniform(20, 492), sh - rr.uniform(2, 10), rr.uniform(18, 40), rr.uniform(14, 24), 0.13)
# no ink at the strip head or foot (r4): the deck repeats it every 2 m and the sawtooth trims carry the ridge and eave lines

# ---- 8 pipe
sy, sh = strip('pipe')
fill(sy, sy + sh, 0, N, 0.9)
for k in range(N // 256): fill(sy, sy + sh, k * 256, k * 256 + 14, 0.32)
for _ in range(20):
    x = int(rng.integers(0, N)); img[sy + 10:sy + sh - 10, np.arange(x, x + 5) % N] -= 0.15
hline(sy + 4, 0, N, 8); hline(sy + sh - 4, 0, N, 8)

# ---- 9 door (one leaf per 2 m U segment)
sy, sh = strip('door')
fill(sy, sy + sh, 0, N, 0.85)
for seg in range(N // 256):
    x0 = seg * 256
    fill(sy + sh - 14, sy + sh, x0, x0 + 256, 0.55)          # kick plate
    vline(x0 + 128, sy + 8, sy + sh - 14, 4, 0.35, 0.2)       # two panels
    img[sy + sh // 2 - 4:sy + sh // 2 + 4, x0 + 210:x0 + 222] = 0.2  # handle
    rect(x0, sy, x0 + 256, sy + sh, 8)

img = np.clip(img, 0.0, 1.0)
out8 = (img * 255.0 + 0.5).astype(np.uint8)
im = Image.fromarray(out8, 'L').convert('RGB')
for p in (os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'foundry-kit-f-trim.jpg'),
          os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'Tex', 'foundry-kit-f-trim.jpg')):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    im.save(p, quality=92, subsampling=0)
    print('wrote', os.path.relpath(p, REPO), im.size)
