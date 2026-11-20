#!/usr/bin/env python3
"""Paint the Foundry kit housing trim atlas (set h, ASSET-083): 2048 x 2048, value and ink line only.

  python3 art/hardlight/kit/foundry/blender/paint_atlas.py --set h      (or run this file)

Reads trim_layout_h.json and writes
  art/hardlight/kit/foundry/foundry-kit-h-trim.jpg
  unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-h-trim.jpg
Brick is value: faint courses, worn patches where the paint is gone, rust under the sills, soot at the head. The colour comes
from the role vertex colours (tenements Rust, Ochre or AwnTeal mass). Deterministic: every strip has its own seed, so a change
to one strip never moves another. Every strip tiles in U (wraps at 2048 px) and is safe under a 4 m (512 px) U shift."""
import json, os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
L = json.load(open(os.path.join(HERE, 'trim_layout_h.json')))
N = L['size_px']; PPM = L['px_per_m']; SEG = 4 * PPM
INK, MASS = 0.11, 0.92
img = np.ones((N, N), np.float32)


def strip(name):
    s = next(s for s in L['strips'] if s['name'] == name)
    return s['y_px'], s['h_px']


def wobble(x, amp, period_px, phase):
    return amp * np.sin(2 * np.pi * (x / period_px) + phase)


def fill(y0, y1, x0, x1, v):
    img[max(y0, 0):min(y1, N), np.arange(x0, x1) % N] = v


def darken(y0, y1, x0, x1, amt):
    img[max(y0, 0):min(y1, N), np.arange(x0, x1) % N] -= amt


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


def shape_streak(x, y0, length, width, amt, sy, sh):
    """A rust streak drawn as a shape: a flat darker band hanging from y0, narrowing over its last 40 %, wobbly edges."""
    for i in range(int(length)):
        y = y0 + i
        if y < sy or y >= sy + sh: continue
        f = i / length
        taper = 1.0 if f < 0.6 else 1.0 - (f - 0.6) / 0.4
        w = max(4.0, width * (0.55 + 0.45 * taper))
        c = x + wobble(i, 2.0, 41.0, x * 0.13)
        img[y, np.arange(int(c - w / 2), int(c + w / 2)) % N] -= amt * (0.5 + 0.5 * taper)


def grime_up(sy, sh, height_px, amt, phase=0.3):
    xs = np.arange(N)
    top = sy + sh - height_px + (wobble(xs, 6, 173.0, phase) + wobble(xs, 4, 61.0, 1.1 + phase)).astype(int)
    for x in range(N):
        img[max(top[x], sy):sy + sh, x] -= amt


def soot_down(sy, height_px, amt, phase=0.7):
    xs = np.arange(N)
    bot = sy + height_px + (wobble(xs, 6, 149.0, phase) + wobble(xs, 3, 53.0, 2.0 + phase)).astype(int)
    for x in range(N):
        img[sy:bot[x], x] -= amt


def blob(sy, sh, cx, cy, rx, ry, amt, rough=0.3):
    """A ragged flat patch (no gradient), wraps in U, clipped to the strip; returns its mask."""
    yy, xx = np.mgrid[0:sh, 0:N]
    dx = (xx - cx + N // 2) % N - N // 2
    ang = np.arctan2((yy - cy) / ry, dx / rx)
    edge = 1.0 + rough * (0.5 * np.sin(3 * ang + cx) + 0.3 * np.sin(7 * ang + cy) + 0.2 * np.sin(13 * ang + rx))
    m = np.sqrt((dx / rx) ** 2 + ((yy - cy) / ry) ** 2) < edge
    img[sy:sy + sh, :][m] -= amt
    return m


# ---- 0 mass: painted brick, 3 m (one storey) in 384 px
sy, sh = strip('mass')
rb = np.random.default_rng(8301)
xs = np.arange(N)
img[sy:sy + sh, :] = MASS + (0.010 * np.sin(2 * np.pi * xs / 2048.0 + 0.4) + 0.006 * np.sin(2 * np.pi * xs / 1024.0 + 1.9))[None, :]
CH, BW = 32, 64                               # course 0.25 m, brick 0.5 m (chunky: reads as brick at 20 m, a flat wall at 60 m)


def courses(mask, amt_bed, amt_head, dark_p, dark_amt):
    """Brick courses inside mask (bool, sh x N): bed joints every CH px, head joints every BW px, half a brick offset a course,
    and a few darker bricks (dark_p of them)."""
    yy, xx = np.mgrid[0:sh, 0:N]
    row = yy // CH
    bed = (yy % CH) < 2
    head = ((xx + (BW // 2) * (row % 2)) % BW) < 2
    img[sy:sy + sh, :][bed & mask] -= amt_bed
    img[sy:sy + sh, :][head & ~bed & mask] -= amt_head
    if dark_p > 0:
        brick = row * (N // BW + 1) + (xx + (BW // 2) * (row % 2)) // BW
        pick = rb.random(int(brick.max()) + 1) < dark_p
        img[sy:sy + sh, :][pick[brick] & ~bed & ~head & mask] -= dark_amt


everywhere = np.ones((sh, N), bool)
courses(everywhere, 0.045, 0.035, 0.0, 0.0)                        # the painted brick: faint courses everywhere
worn = np.zeros((sh, N), bool)
for seg in range(N // SEG):                   # one or two worn patches a 4 m segment, where the paint has come off
    for _ in range(1 if rb.random() < 0.75 else 0):   # at most one a 4 m segment, so a stack of storeys does not read as a pattern
        cx = seg * SEG + rb.uniform(0.6, 3.4) * PPM
        cy = rb.uniform(0.25, 0.85) * sh
        m = blob(sy, sh, cx, cy, rb.uniform(0.3, 0.55) * PPM, rb.uniform(0.2, 0.4) * PPM, 0.0, rough=0.45)
        worn |= m
img[sy:sy + sh, :][worn] -= 0.05                                         # bare brick, a step darker than the paint
courses(worn, 0.08, 0.06, 0.18, 0.05)                              # stronger courses and a few dark bricks in the patches
edge = worn & ~np.roll(worn, 2, axis=1) | worn & ~np.roll(worn, -2, axis=1) | worn & ~np.roll(worn, 2, axis=0) | worn & ~np.roll(worn, -2, axis=0)
img[sy:sy + sh, :][edge] = INK + 0.45                                    # the paint's ragged edge, a light ink line
SILL = sy + sh - int(0.8 * PPM)               # the bay-window sill line (y 0.8 in the storey)
for seg in range(N // SEG):
    for wx0, wx1 in ((0.75, 1.85), (2.15, 3.25)):   # rust hanging from the two window sills of bay-window, sometimes
        if rb.random() < 0.6:
            x = seg * SEG + int(rb.uniform(wx0 + 0.15, wx1 - 0.15) * PPM)
            shape_streak(x, SILL, rb.uniform(0.35, 0.75) * PPM, rb.uniform(0.18, 0.32) * PPM, 0.13, sy, sh)
    for _ in range(int(rb.integers(1, 3))):          # a long streak from the storey head (a parapet scupper or the floor above)
        x = seg * SEG + int(rb.uniform(0.4, 3.6) * PPM)
        shape_streak(x, sy, rb.uniform(1.2, 2.6) * PPM, rb.uniform(0.2, 0.35) * PPM, 0.10, sy, sh)
soot_down(sy, int(0.12 * PPM), 0.05)
grime_up(sy, sh, int(0.22 * PPM), 0.05)

# ---- 1 glazing: one housing window per 1 m U segment, 2 m tall
sy, sh = strip('glazing')
rg = np.random.default_rng(8302)
fill(sy, sy + sh, 0, N, 0.84)
for seg in range(N // PPM):
    x0, x1 = seg * PPM, (seg + 1) * PPM
    for i in range(sh):                               # glint
        a = x0 + 14 + int(i * 0.45)
        if a < x1 - 30: img[sy + i, a:a + 16] = 0.97
    darken(sy + sh - 22, sy + sh, x0, x1, 0.08)
    kind = seg % 8
    mid = sy + sh // 2
    if kind == 0:                                     # sash: two panes
        hline(mid, x0, x1, 9)
    elif kind == 1:                                   # four panes
        hline(mid, x0, x1, 8); vline(x0 + PPM // 2, sy, sy + sh, 8)
    elif kind == 2:                                   # blind half down
        fill(sy, sy + int(sh * 0.45), x0, x1, 0.70)
        for y in range(sy + 10, sy + int(sh * 0.45), 12): hline(y, x0, x1, 2, 0.55, 0.0)
        hline(mid, x0, x1, 9)
    elif kind == 3:                                   # curtain drawn to one side
        for y in range(sy, sy + sh): img[y, np.arange(x0, x0 + int(46 + 6 * np.sin(y * 0.08))) % N] = 0.66
        hline(mid, x0, x1, 9)
    elif kind == 4:                                   # one pane boarded
        hline(mid, x0, x1, 9); fill(mid + 6, sy + sh - 6, x0 + 6, x1 - 6, 0.6)
        for k in range(1, 4): vline(x0 + k * PPM // 4, mid + 6, sy + sh - 6, 3, 0.45, 0.2)
    elif kind == 5:                                   # cracked top pane
        hline(mid, x0, x1, 9)
        cx, cy = x0 + 80, sy + 40
        for ang in np.linspace(0, 2 * np.pi, 6, endpoint=False):
            for r in range(3, 40):
                px, py = int(cx + r * np.cos(ang)), int(cy + r * np.sin(ang))
                if sy < py < mid - 6 and x0 < px < x1: img[py:py + 2, px:px + 2] = INK + 0.1
    elif kind == 6:                                   # AC box in the lower pane
        hline(mid, x0, x1, 9); fill(sy + sh - 70, sy + sh - 8, x0 + 16, x1 - 16, 0.55)
        for y in range(sy + sh - 62, sy + sh - 12, 8): hline(y, x0 + 20, x1 - 20, 2, 0.35, 0.0)
    else:                                             # dark room, grimy glass
        darken(sy, sy + sh, x0, x1, 0.16); hline(mid, x0, x1, 9)
    rect(x0, sy, x1, sy + sh, 12)

# ---- 2 roller: shutter curtains, one per 4 m segment
sy, sh = strip('roller')
rr = np.random.default_rng(8303)
fill(sy, sy + sh, 0, N, 0.86)
for y in range(sy + 10, sy + sh - 20, 12):
    hline(y, 0, N, 3, 0.45, 0.0); hline(y + 3, 0, N, 2, 0.96, 0.0)
for seg in range(N // SEG):
    x0 = seg * SEG
    if seg == 2:                                      # half up: a dark gap under the bottom rail
        fill(sy + int(sh * 0.62), sy + sh, x0, x0 + SEG, 0.22)
        hline(sy + int(sh * 0.62), x0, x0 + SEG, 14)
    if seg == 3: darken(sy, sy + sh, x0, x0 + SEG, 0.07)
    for _ in range(int(rr.integers(2, 5))):
        shape_streak(x0 + int(rr.uniform(30, SEG - 30)), sy + int(rr.uniform(0, 40)), rr.uniform(40, 150), rr.uniform(8, 20), 0.10, sy, sh)
    for _ in range(int(rr.integers(1, 3))):          # dents
        blob(sy, sh, x0 + rr.uniform(40, SEG - 40), rr.uniform(40, sh - 60), rr.uniform(14, 30), rr.uniform(6, 12), 0.06)
    if seg != 2:
        fill(sy + sh - 30, sy + sh - 12, x0 + SEG // 2 - 18, x0 + SEG // 2 + 18, 0.30)   # lock plate on the bottom rail
    vline(x0 + 3, sy, sy + sh, 6, INK + 0.2, 0.3)
grime_up(sy, sh, 40, 0.10)
hline(sy + sh - 10, 0, N, 18); hline(sy + 4, 0, N, 8)

# ---- 3 plated: boarded windows, one per 1 m segment
sy, sh = strip('plated')
rp = np.random.default_rng(8304)
for seg in range(N // PPM):
    x0, x1 = seg * PPM, (seg + 1) * PPM
    kind = seg % 4
    fill(sy, sy + sh, x0, x1, 0.80 + rp.uniform(-0.03, 0.03))
    if kind == 0:                                     # vertical planks
        for k in range(1, 5): vline(x0 + k * PPM // 5, sy, sy + sh, 4, 0.35, 0.6)
        for yy in (sy + 30, sy + sh - 30):
            for k in range(5): img[yy - 2:yy + 2, x0 + k * PPM // 5 + 10:x0 + k * PPM // 5 + 14] = 0.25
    elif kind == 1:                                   # riveted sheet patch
        for x in range(x0 + 12, x1 - 6, 20):
            for yy in (sy + 14, sy + sh - 14): img[yy - 3:yy + 3, x - 3:x + 3] = 0.35
        shape_streak(x0 + int(rp.uniform(30, 98)), sy + 18, rp.uniform(60, 150), rp.uniform(14, 24), 0.12, sy, sh)
    elif kind == 2:                                   # cross-braced boards
        for k in range(1, 4): hline(sy + k * sh // 4, x0, x1, 4, 0.40, 0.4)
        for i in range(sh):
            x = x0 + int(i * (PPM - 20) / sh) + 10
            img[sy + i, x - 7:x + 7] = 0.70
            img[sy + i, x - 9:x - 7] = INK + 0.2; img[sy + i, x + 7:x + 9] = INK + 0.2
    else:                                             # corrugated sheet
        ph = (np.arange(x0, x1) % 24) / 24.0
        img[sy:sy + sh, x0:x1] += np.where(ph < 0.4, 0.05, -0.06)[None, :]
    rect(x0, sy, x1, sy + sh, 8)

# ---- 4 roof: rust and tar housing deck, 2 m of V per quad, one 4 m layout per segment
sy, sh = strip('roof')
rf = np.random.default_rng(8305)
fill(sy, sy + sh, 0, N, 0.80)
img[sy:sy + sh, :] += (0.012 * np.sin(2 * np.pi * xs / 512.0 * 3 + 0.2))[None, :]
for y in (sy + 3, sy + sh // 2):                      # tar paper laps (rolls 1 m wide, running along U)
    img[y:y + 3, :] = INK + 0.42; img[y + 3:y + 9, :] -= 0.04
for seg in range(N // SEG):
    x0 = seg * SEG
    for _ in range(int(rf.integers(0, 2))):          # a rusted sheet patch with rivet rows, in half the segments
        px, pw = x0 + int(rf.uniform(20, SEG - 200)), int(rf.uniform(110, 190))
        py, ph_ = sy + int(rf.uniform(14, sh - 120)), int(rf.uniform(70, 110))
        fill(py, py + ph_, px, px + pw, 0.70)
        for x in range(px + 8, px + pw - 4, 18):
            for yy in (py + 7, py + ph_ - 7): img[yy - 2:yy + 2, x - 2:x + 2] = 0.30
        rect(px, py, px + pw, py + ph_, 4, INK + 0.25)
        shape_streak(px + int(rf.uniform(20, pw - 20)), py + ph_, rf.uniform(30, 90), rf.uniform(12, 22), 0.08, sy, sh)
    for _ in range(int(rf.integers(2, 4))):          # ponding stains
        blob(sy, sh, x0 + rf.uniform(30, SEG - 30), rf.uniform(30, sh - 30), rf.uniform(30, 70), rf.uniform(20, 40), 0.07, rough=0.4)
    for _ in range(int(rf.integers(3, 6))):          # rust specks
        blob(sy, sh, x0 + rf.uniform(10, SEG - 10), rf.uniform(10, sh - 10), rf.uniform(5, 12), rf.uniform(5, 12), 0.08)

# ---- 5 glow: shopfront display, one per 4 m segment
sy, sh = strip('glow')
rw = np.random.default_rng(8306)
fill(sy, sy + sh, 0, N, 1.0)
for seg in range(N // SEG):
    x0 = seg * SEG
    for k in range(1, 4): vline(x0 + k * PPM, sy, sy + sh, 8, 0.22, 0.5)
    for y in (sy + int(sh * 0.45), sy + int(sh * 0.75)): hline(y, x0, x0 + SEG, 3, 0.78, 0.0)   # shelves
    for _ in range(int(rw.integers(6, 11))):                                                      # goods, flat shapes
        gx, gw = x0 + int(rw.uniform(10, SEG - 40)), int(rw.uniform(10, 30))
        top = int(rw.uniform(8, 24))
        shelf = sy + (int(sh * 0.45) if rw.random() < 0.5 else int(sh * 0.75))
        fill(shelf - top, shelf, gx, gx + gw, 0.84)
    dim = int(rw.integers(0, 4))
    darken(sy + 8, sy + sh - 8, x0 + dim * PPM + 6, x0 + (dim + 1) * PPM - 6, 0.16)
hline(sy + 5, 0, N, 10); hline(sy + sh - 5, 0, N, 10)

# ---- 6 trim
sy, sh = strip('trim')
rt = np.random.default_rng(8307)
fill(sy, sy + sh, 0, N, 0.90)
for x in range(32, N, 64):
    yy = sy + sh // 2; img[yy - 3:yy + 3, x - 3:x + 3] = 0.45
for _ in range(18): shape_streak(int(rt.integers(0, N // 64)) * 64 + 32, sy + sh // 2 + 4, rt.uniform(14, 40), 6, 0.14, sy, sh)
hline(sy + 6, 0, N, 12); hline(sy + sh - 6, 0, N, 12)

# ---- 7 plinth
sy, sh = strip('plinth')
rl = np.random.default_rng(8308)
fill(sy, sy + sh, 0, N, 0.80)
grime_up(sy, sh, int(0.55 * PPM), 0.13, 0.9)
grime_up(sy, sh, int(0.22 * PPM), 0.09, 2.1)
for _ in range(50):
    cx, cy, r = int(rl.integers(0, N)), sy + sh - int(rl.integers(4, 60)), int(rl.integers(2, 7))
    yy, xx = np.ogrid[-r:r, -r:r]; m = (xx * xx + yy * yy) < r * r
    ys = np.clip(np.arange(cy - r, cy + r), sy, sy + sh - 1)
    img[np.ix_(ys, np.arange(cx - r, cx + r) % N)] -= 0.12 * m
for k in range(N // 256): vline(k * 256, sy, sy + sh, 5, 0.3, 0.5)
hline(sy + 5, 0, N, 10)

# ---- 8 awning: canvas stripes along U
sy, sh = strip('awning')
ra = np.random.default_rng(8309)
band = ((xs // 64) % 2).astype(np.float32)
img[sy:sy + sh, :] = (0.92 - 0.16 * band)[None, :]
darken(sy, sy + 14, 0, N, 0.10)                       # shadow under the head bar
for x in range(0, N, 64): img[sy:sy + sh, np.arange(x, x + 2) % N] = INK + 0.45
for _ in range(10): shape_streak(int(ra.integers(0, N)), sy + 14, ra.uniform(30, 90), ra.uniform(10, 24), 0.07, sy, sh)
hline(sy + sh - 18, 0, N, 3, 0.40, 0.3)               # stitched hem
hline(sy + 4, 0, N, 8); hline(sy + sh - 5, 0, N, 10)

# ---- 9 grate: bars every 0.125 m on a dark ground
sy, sh = strip('grate')
fill(sy, sy + sh, 0, N, 0.40)
for x in range(0, N, 16): img[sy:sy + sh, x:x + 6] = 0.88
hline(sy + 5, 0, N, 10); hline(sy + sh - 5, 0, N, 10)
hline(sy + sh // 2, 0, N, 4, 0.75, 0.0)

# ---- 10 door: one leaf per 1 m segment
sy, sh = strip('door')
fill(sy, sy + sh, 0, N, 0.84)
for seg in range(N // PPM):
    x0 = seg * PPM
    fill(sy + sh - 9, sy + sh, x0, x0 + PPM, 0.55)                      # kick plate
    if seg % 2:                                                          # wired glass light
        fill(sy + 8, sy + sh // 2, x0 + 30, x0 + 98, 0.62)
    else:
        rect(x0 + 18, sy + 7, x0 + 110, sy + sh // 2 - 2, 3, 0.4); rect(x0 + 18, sy + sh // 2 + 2, x0 + 110, sy + sh - 12, 3, 0.4)
    img[sy + sh // 2 - 3:sy + sh // 2 + 3, x0 + 104:x0 + 114] = 0.2       # handle
    rect(x0, sy, x0 + PPM, sy + sh, 6)

img = np.clip(img, 0.0, 1.0)
im = Image.fromarray((img * 255.0 + 0.5).astype(np.uint8), 'L').convert('RGB')
for p in (os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'foundry-kit-h-trim.jpg'),
          os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'Tex', 'foundry-kit-h-trim.jpg')):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    im.save(p, quality=92, subsampling=0)
    print('wrote', os.path.relpath(p, REPO), im.size)
