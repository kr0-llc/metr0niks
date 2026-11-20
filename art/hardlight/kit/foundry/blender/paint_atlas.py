#!/usr/bin/env python3
"""Paint the Foundry kit trim atlas (set f): 2048 x 2048, value and ink line only.

  python3 art/hardlight/kit/foundry/blender/paint_atlas.py

Reads trim_layout.json (the strip table) and writes the atlas to
  art/hardlight/kit/foundry/foundry-kit-f-trim.jpg
  unity/Assets/Hardlight/Art/Meshes/Tex/foundry-kit-f-trim.jpg
Flat masses (JSR), thick dark ink lines at panel edges, rust streaks and grime as darker value,
a glow strip and a glazing strip with mullions. Colour comes from the role vertex colours.
Deterministic: one seed, one atlas. Every strip tiles in U (wraps at 2048 px)."""
import json, os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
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


# ---- 0 mass
sy, sh = strip('mass')
fill(sy, sy + sh, 0, N, MASS)
xs = np.arange(N)
img[sy:sy + sh, :] += (0.012 * np.sin(2 * np.pi * xs / 512.0) + 0.008 * np.sin(2 * np.pi * xs / 128.0 + 1.0))[None, :]
grime_up(sy, sh, int(0.75 * PPM), 0.10)
for k in range(N // 256):  # faint 2 m panel seams (the bay centre), and a horizontal seam at 2 m
    if k % 2 == 1: vline(k * 256, sy + 10, sy + sh - 10, 3, 0.55, 0.5)
for _ in range(14):
    streak(safe_x(), sy + 10, rng.integers(90, 320), rng.integers(7, 20), 0.26, sy, sh)
for _ in range(10):
    crack(safe_x(), sy + int(rng.integers(30, sh - 80)), int(rng.integers(8, 20)), sy, sh)
hline(sy + 5, 0, N, 10); hline(sy + sh - 5, 0, N, 10)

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
for k in range(N // 256): vline(k * 256, sy, sy + sh, 4, 0.35, 0.3)
hline(sy + 6, 0, N, 12); hline(sy + sh - 6, 0, N, 12)

# ---- 5 plinth
sy, sh = strip('plinth')
fill(sy, sy + sh, 0, N, 0.82)
grime_up(sy, sh, int(1.15 * PPM), 0.14)
grime_up(sy, sh, int(0.45 * PPM), 0.10)
for _ in range(40):  # street splash: small flat dark blobs near the foot
    cx, cy, r = int(rng.integers(0, N)), sy + sh - int(rng.integers(10, 110)), int(rng.integers(3, 10))
    yy, xx = np.ogrid[-r:r, -r:r]
    m = (xx * xx + yy * yy) < r * r
    ys = np.clip(np.arange(cy - r, cy + r), sy, sy + sh - 1)
    img[np.ix_(ys, np.arange(cx - r, cx + r) % N)] -= 0.12 * m
for k in range(N // 256): vline(k * 256, sy, sy + sh, 5, 0.3, 0.5)
for _ in range(14): crack(int(rng.integers(0, N)), sy + int(rng.integers(20, 120)), int(rng.integers(10, 30)), sy, sh)
hline(sy + 6, 0, N, 12)

# ---- 6 plated
sy, sh = strip('plated')
fill(sy, sy + sh, 0, N, 0.87)
for seg in range(4):
    x0 = seg * 512
    for x in range(x0 + 28, x0 + 512 - 20, 32):
        for yy in (sy + 26, sy + sh - 26):
            img[yy - 5:yy + 5, x - 5:x + 5] = 0.34
        if rng.random() < 0.45: streak(x, sy + sh - 22, rng.integers(10, 22), 7, 0.2, sy, sh)
        if rng.random() < 0.3: streak(x, sy + 30, rng.integers(60, 180), rng.integers(6, 16), 0.2, sy, sh)
    for _ in range(6):  # scratches
        x, y = x0 + int(rng.integers(40, 460)), sy + int(rng.integers(40, sh - 40))
        for i in range(int(rng.integers(20, 60))): img[y + i // 6, (x + i) % N] = 0.5
    rect(x0, sy, x0 + 512, sy + sh, 12)

# ---- 7 roof sheet
sy, sh = strip('roof')
fill(sy, sy + sh, 0, N, 0.86)
for x in range(0, N, 32):
    fill(sy, sy + sh, x + 16, x + 28, 0.76)
    vline(x + 16, sy, sy + sh, 2, 0.4, 0.0)
for _ in range(10):  # rust patches running down the slope (along V)
    x0 = int(rng.integers(0, N)); w = int(rng.integers(24, 90))
    darken(sy + int(rng.integers(0, 40)), sy + sh, x0, x0 + w, 0.10)
hline(sy + 5, 0, N, 10); hline(sy + sh - 5, 0, N, 10)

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
