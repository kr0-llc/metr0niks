#!/usr/bin/env python3
"""ASSET-107: SailOut lore ads. Our own State, megacorp and Krew screen images in the Neon Ads pack's four
screen shapes (Vertical 768x1536, Wide 1536x768, UltraWide 2048x512, Square 1024x1024) plus Logo holograms
(1024x1024, transparent). Built locally and deterministically from shapes, gradients and set type, plus cropped
picture areas of the canon poster cuts (ASSET-042, art/levels/megacity/canon/kit/cuts/); never the cuts' drawn
lettering. Slogans from lore/propaganda.md and SignWords.cs (proposed; Chinese lines unchecked by a native reader).

  python3 tools/sailout-ads/make_ads.py                 # drafts to art/drafts/ASSET-107/r1/, contact sheet
  python3 tools/sailout-ads/make_ads.py --unity         # also copy to unity/Assets/SailOut/Ads/<Shape>/ + ads.json
  python3 tools/sailout-ads/make_ads.py --only v-state-unity

Rules (lore/propaganda.md): State and megacorp never on one image; megacorp magenta #d23cff stays 20+ degrees
off Krew pink #ff4f9a; no real brands; Nutrient+ is the one product name; Chinglish (EN + ZH) on every slogan.
"""
import argparse, json, math, os, shutil, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
CUTS = os.path.join(ROOT, 'art/levels/megacity/canon/kit/cuts')
OUT = os.path.join(ROOT, 'art/drafts/ASSET-107/r1')
OUT_R2 = os.path.join(ROOT, 'art/drafts/ASSET-107/r2')
OUT_R3 = os.path.join(ROOT, 'art/drafts/ASSET-107/r3')
UNITY = os.path.join(ROOT, 'unity/Assets/SailOut/Ads')

F_NARROW = '/usr/share/fonts/opentype/urw-base35/NimbusSansNarrow-Bold.otf'   # State: condensed constructivist
F_GOTHIC = '/usr/share/fonts/opentype/urw-base35/URWGothic-Demi.otf'          # megacorp: round geometric gloss
F_MONO = '/usr/share/fonts/opentype/urw-base35/NimbusMonoPS-Bold.otf'          # Krew: terminal small print
F_KREW = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'                # Krew: heavy paint letters
F_CJK = '/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc'                   # index 3 = Traditional Chinese
CJK_TC = 3

SIZES = {'Vertical': (768, 1536), 'Wide': (1536, 768), 'UltraWide': (2048, 512), 'Square': (1024, 1024), 'Logo': (1024, 1024)}

# palette (art/bible.md, lore/propaganda.md)
RED = (224, 40, 60)        # State red #e0283c
RED_D = (120, 14, 26)
CREAM = (238, 222, 192)
CREAM_D = (200, 178, 140)
GUN = (59, 64, 72)         # gunmetal #3b4048
INK = (14, 17, 24)         # night ink #0e1118
CYAN = (56, 225, 255)      # megacorp gloss / Krew hacker light #38e1ff
MAG = (210, 60, 255)       # megacorp magenta #d23cff (hue 287, Krew pink is 332)
NAVY = (10, 14, 40)
PINK = (255, 79, 154)      # Krew pink #ff4f9a
SKIN = [(241, 214, 180), (222, 176, 128), (176, 120, 80), (122, 80, 52), (92, 58, 40)]


def hexc(c):
    return '#%02x%02x%02x' % c


# ---------- low-level helpers ----------

def font(path, size, index=0):
    return ImageFont.truetype(path, int(size), index=index)


def fit_font(text, path, w, h, index=0, hi=600):
    lo, best = 8, 8
    while lo <= hi:
        mid = (lo + hi) // 2
        f = font(path, mid, index)
        b = f.getbbox(text)
        if b[2] - b[0] <= w and b[3] - b[1] <= h:
            best, lo = mid, mid + 1
        else:
            hi = mid - 1
    return font(path, best, index)


def text_layer(size, text, path, box, fill, index=0, anchor='mm', stroke=0, stroke_fill=None, maxsize=600, align='center'):
    """Text fitted into box (x0, y0, x1, y1) on a transparent layer."""
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    x0, y0, x1, y1 = box
    f = fit_font(text, path, x1 - x0 - 2 * stroke, y1 - y0 - 2 * stroke, index, maxsize)
    if align == 'left':
        d.text((x0 + stroke, (y0 + y1) / 2), text, font=f, fill=fill, anchor='lm', stroke_width=stroke, stroke_fill=stroke_fill)
    else:
        d.text(((x0 + x1) / 2, (y0 + y1) / 2), text, font=f, fill=fill, anchor=anchor, stroke_width=stroke, stroke_fill=stroke_fill)
    return lay


def over(base, lay, xy=(0, 0)):
    base.alpha_composite(lay, xy)
    return base


def glow(base, lay, radius, strength=1.0, color=None):
    """Additive bloom of a layer's alpha (or its colour) onto base, then the layer itself."""
    a = np.asarray(lay, dtype=np.float32) / 255.0
    src = a[..., :3] if color is None else np.ones_like(a[..., :3]) * (np.array(color, np.float32) / 255.0)
    g = Image.fromarray(np.uint8(np.clip(np.dstack([src * a[..., 3:4]]) * 255, 0, 255)))
    g = g.filter(ImageFilter.GaussianBlur(radius))
    b = np.asarray(base, dtype=np.float32)
    b[..., :3] = np.clip(b[..., :3] + np.asarray(g, np.float32) * strength, 0, 255)
    out = Image.fromarray(np.uint8(b), 'RGBA')
    out.alpha_composite(lay)
    return out


def vgrad(size, top, bottom):
    w, h = size
    t = np.linspace(0, 1, h, dtype=np.float32)[:, None, None]
    arr = np.array(top, np.float32) * (1 - t) + np.array(bottom, np.float32) * t
    arr = np.broadcast_to(arr, (h, w, 3))
    return Image.fromarray(np.uint8(arr)).convert('RGBA')


def rgrad(size, center, inner, outer, radius):
    w, h = size
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.clip(np.hypot(x - center[0], y - center[1]) / radius, 0, 1)[..., None]
    arr = np.array(inner, np.float32) * (1 - d) + np.array(outer, np.float32) * d
    return Image.fromarray(np.uint8(arr)).convert('RGBA')


def rays(size, center, n, color, alpha=255, phase=0.0, duty=0.5):
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    R = 4 * max(size)
    step = 2 * math.pi / n
    for i in range(n):
        a0 = phase + i * step
        a1 = a0 + step * duty
        d.polygon([center, (center[0] + R * math.cos(a0), center[1] + R * math.sin(a0)),
                   (center[0] + R * math.cos(a1), center[1] + R * math.sin(a1))], fill=color + (alpha,))
    return lay


def gear_poly(cx, cy, r_out, r_in, teeth, phase=0.0):
    pts = []
    for i in range(teeth):
        a = phase + i * 2 * math.pi / teeth
        s = 2 * math.pi / teeth
        for frac, r in ((0.0, r_in), (0.12, r_out), (0.45, r_out), (0.57, r_in)):
            ang = a + s * frac
            pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
    return pts


def gear(d, cx, cy, r, teeth, fill, hole=None, phase=0.0):
    d.polygon(gear_poly(cx, cy, r, r * 0.8, teeth, phase), fill=fill)
    if hole is not None:
        d.ellipse([cx - r * 0.32, cy - r * 0.32, cx + r * 0.32, cy + r * 0.32], fill=hole)


def eye(d, cx, cy, w, h, white, line, iris, pupil, lw):
    top, bot = [], []
    for i in range(61):
        t = -1 + 2 * i / 60
        x = cx + t * w / 2
        k = (1 - t * t) ** 0.9
        top.append((x, cy - k * h / 2))
        bot.append((x, cy + k * h / 2))
    poly = top + bot[::-1]
    d.polygon(poly, fill=white)
    r = h * 0.42
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=iris)
    r2 = r * 0.45
    d.ellipse([cx - r2, cy - r2, cx + r2, cy + r2], fill=pupil)
    r3 = r * 0.16
    d.ellipse([cx - r * 0.38 - r3, cy - r * 0.38 - r3, cx - r * 0.38 + r3, cy - r * 0.38 + r3], fill=white)
    d.line(top, fill=line, width=lw, joint='curve')
    d.line(bot, fill=line, width=lw, joint='curve')


def worker(d, x, y, s, fill, tool='hammer', phase=0.0):
    """A marching worker silhouette, feet at (x, y), height about 10*s, striding right."""
    st = math.sin(phase) * 0.6
    hip = (x, y - 4.6 * s)
    sh = (x + 0.6 * s, y - 7.6 * s)
    d.ellipse([sh[0] - 0.75 * s + 0.4 * s, sh[1] - 2.3 * s, sh[0] + 0.75 * s + 0.4 * s, sh[1] - 0.8 * s], fill=fill)  # head
    d.polygon([(sh[0] - 1.2 * s, sh[1]), (sh[0] + 1.2 * s, sh[1] - 0.1 * s), (hip[0] + 0.9 * s, hip[1]), (hip[0] - 0.9 * s, hip[1])], fill=fill)
    lw = int(max(2, 0.9 * s))
    d.line([hip, (x + (2.2 + st) * s, y - 2.2 * s), (x + (2.9 + st) * s, y)], fill=fill, width=lw, joint='curve')
    d.line([hip, (x - (1.2 - st) * s, y - 2.3 * s), (x - (2.4 - st) * s, y)], fill=fill, width=lw, joint='curve')
    d.line([(sh[0] - 0.8 * s, sh[1] + 0.3 * s), (x - 1.6 * s, y - 5.2 * s)], fill=fill, width=int(lw * 0.8))
    hand = (sh[0] + 2.4 * s, sh[1] - 2.6 * s)
    d.line([(sh[0] + 0.9 * s, sh[1] + 0.2 * s), hand], fill=fill, width=int(lw * 0.8))
    if tool == 'hammer':
        d.line([hand, (hand[0] - 0.6 * s, hand[1] + 2.6 * s)], fill=fill, width=int(lw * 0.6))
        d.polygon([(hand[0] - 1.1 * s, hand[1] - 0.5 * s), (hand[0] + 1.0 * s, hand[1] - 0.1 * s),
                   (hand[0] + 0.9 * s, hand[1] + 0.5 * s), (hand[0] - 1.2 * s, hand[1] + 0.1 * s)], fill=fill)
    elif tool == 'flag':
        top = (hand[0] + 0.4 * s, hand[1] - 4.5 * s)
        d.line([(hand[0] - 0.2 * s, hand[1] + 2 * s), top], fill=fill, width=int(lw * 0.5))
        d.polygon([top, (top[0] + 3.2 * s, top[1] + 0.6 * s), (top[0] + 2.6 * s, top[1] + 1.4 * s), (top[0] + 3.0 * s, top[1] + 2.2 * s), (top[0] + 0.2 * s, top[1] + 2.0 * s)], fill=fill)
    elif tool == 'wrench':
        d.line([hand, (hand[0] + 0.5 * s, hand[1] - 1.6 * s)], fill=fill, width=int(lw * 0.6))
        d.ellipse([hand[0] - 0.2 * s, hand[1] - 2.4 * s, hand[0] + 1.2 * s, hand[1] - 1.2 * s], outline=fill, width=int(lw * 0.5))


def bust(d, cx, cy, s, skin, cloth, smile=True, line=(40, 20, 20), hair=None):
    """A head-and-shoulders citizen, head centre at (cx, cy), head radius s."""
    d.ellipse([cx - 2.1 * s, cy + 1.0 * s, cx + 2.1 * s, cy + 4.6 * s], fill=cloth)
    d.rectangle([cx - 2.1 * s, cy + 2.8 * s, cx + 2.1 * s, cy + 6 * s], fill=cloth)
    d.rectangle([cx - 0.35 * s, cy + 0.6 * s, cx + 0.35 * s, cy + 1.4 * s], fill=skin)
    if hair:
        d.ellipse([cx - 1.08 * s, cy - 1.15 * s, cx + 1.08 * s, cy + 0.7 * s], fill=hair)
    d.ellipse([cx - s, cy - s, cx + s, cy + s * 1.05], fill=skin)
    if hair:
        d.chord([cx - 1.05 * s, cy - 1.12 * s, cx + 1.05 * s, cy + 0.5 * s], 180, 360, fill=hair)
    e = max(1, s * 0.13)
    d.ellipse([cx - 0.42 * s - e, cy - 0.05 * s - e, cx - 0.42 * s + e, cy - 0.05 * s + e], fill=line)
    d.ellipse([cx + 0.42 * s - e, cy - 0.05 * s - e, cx + 0.42 * s + e, cy - 0.05 * s + e], fill=line)
    if smile:
        d.arc([cx - 0.55 * s, cy - 0.2 * s, cx + 0.55 * s, cy + 0.62 * s], 15, 165, fill=line, width=int(max(2, s * 0.12)))


def drone(d, cx, cy, s, body, eye_c):
    d.rounded_rectangle([cx - 1.6 * s, cy - 0.5 * s, cx + 1.6 * s, cy + 0.6 * s], radius=0.4 * s, fill=body)
    for sx in (-1, 1):
        d.line([(cx + sx * 1.2 * s, cy - 0.2 * s), (cx + sx * 2.8 * s, cy - 0.8 * s)], fill=body, width=int(max(2, 0.3 * s)))
        d.ellipse([cx + sx * 2.8 * s - 1.3 * s, cy - 1.05 * s, cx + sx * 2.8 * s + 1.3 * s, cy - 0.6 * s], fill=body)
    d.ellipse([cx - 0.35 * s, cy - 0.15 * s, cx + 0.35 * s, cy + 0.45 * s], fill=eye_c)


def tower(d, cx, base, w, h, fill, win=None):
    tiers = [(1.0, 0.0, 0.55), (0.74, 0.55, 0.78), (0.5, 0.78, 0.9), (0.26, 0.9, 0.96)]
    for k, a, b in tiers:
        d.rectangle([cx - w * k / 2, base - h * b, cx + w * k / 2, base - h * a], fill=fill)
    d.polygon([(cx - w * 0.06, base - h * 0.96), (cx + w * 0.06, base - h * 0.96), (cx, base - h * 1.12)], fill=fill)
    if win:
        for k, a, b in tiers[:3]:
            cols = max(2, int(6 * k))
            for i in range(cols):
                x = cx - w * k / 2 + (i + 0.5) * w * k / cols
                d.line([(x, base - h * b + 8), (x, base - h * a - 8)], fill=win, width=max(2, int(w * 0.018)))


def skull(d, cx, cy, s, fill, hole):
    d.ellipse([cx - 1.6 * s, cy - 1.8 * s, cx + 1.6 * s, cy + 1.1 * s], fill=fill)
    d.rounded_rectangle([cx - 1.0 * s, cy + 0.4 * s, cx + 1.0 * s, cy + 1.9 * s], radius=0.3 * s, fill=fill)
    for sx in (-1, 1):
        d.ellipse([cx + sx * 0.72 * s - 0.5 * s, cy - 0.45 * s, cx + sx * 0.72 * s + 0.5 * s, cy + 0.5 * s], fill=hole)
    d.polygon([(cx, cy + 0.55 * s), (cx - 0.25 * s, cy + 1.0 * s), (cx + 0.25 * s, cy + 1.0 * s)], fill=hole)
    for i in range(-2, 3):
        d.line([(cx + i * 0.32 * s, cy + 1.3 * s), (cx + i * 0.32 * s, cy + 1.9 * s)], fill=hole, width=max(2, int(0.1 * s)))


def crossbones(d, cx, cy, s, fill):
    for a in (35, -35):
        r = math.radians(a)
        dx, dy = 2.8 * s * math.cos(r), 2.8 * s * math.sin(r)
        d.line([(cx - dx, cy - dy), (cx + dx, cy + dy)], fill=fill, width=int(0.55 * s))
        for ex, ey in ((cx - dx, cy - dy), (cx + dx, cy + dy)):
            d.ellipse([ex - 0.45 * s, ey - 0.45 * s, ex + 0.45 * s, ey + 0.45 * s], fill=fill)


def pill(size, cx, cy, L, r, angle, c1, c2):
    """A glossy two-tone capsule on its own layer."""
    w, h = size
    lay = Image.new('RGBA', (int(L + 2 * r + 8), int(2 * r + 8)), (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    W, H = lay.size
    d.rounded_rectangle([4, 4, W - 4, H - 4], radius=r, fill=c1 + (255,))
    d.rounded_rectangle([W / 2, 4, W - 4, H - 4], radius=r, fill=c2 + (255,))
    d.rectangle([W / 2, 4, W / 2 + r, H - 4], fill=c2 + (255,))
    d.rounded_rectangle([int(r * 0.6), int(4 + r * 0.3), int(W - r * 0.6), int(4 + r * 0.8)], radius=max(1, int(r * 0.2)), fill=(255, 255, 255, 150))
    lay = lay.rotate(angle, resample=Image.BICUBIC, expand=True)
    full = Image.new('RGBA', size, (0, 0, 0, 0))
    full.alpha_composite(lay, (int(cx - lay.width / 2), int(cy - lay.height / 2)))
    return full


def bokeh(size, rng, n, colors, rmin, rmax, alpha=60):
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    for _ in range(n):
        x, y = rng.uniform(0, size[0]), rng.uniform(0, size[1])
        r = rng.uniform(rmin, rmax)
        c = colors[rng.integers(len(colors))]
        d.ellipse([x - r, y - r, x + r, y + r], fill=c + (int(alpha * rng.uniform(0.4, 1)),))
    return lay.filter(ImageFilter.GaussianBlur(rmin * 0.4))


def cut(name, box, size, duo=None, sharpen=True):
    """Picture-only crop of a canon poster cut (fractions of its size), scaled to cover `size`. duo = (dark, light)
    remaps luminance onto two colours (screen-print look; also hides the upscale)."""
    im = Image.open(os.path.join(CUTS, name + '.png')).convert('RGBA')
    W, H = im.size
    im = im.crop((int(box[0] * W), int(box[1] * H), int(box[2] * W), int(box[3] * H)))
    tw, th = size
    k = max(tw / im.width, th / im.height)
    im = im.resize((max(tw, int(im.width * k + 0.5)), max(th, int(im.height * k + 0.5))), Image.LANCZOS)
    x, y = (im.width - tw) // 2, (im.height - th) // 2
    im = im.crop((x, y, x + tw, y + th))
    if sharpen:
        im = im.filter(ImageFilter.UnsharpMask(radius=3, percent=90, threshold=2))
    if duo:
        a = np.asarray(im, np.float32)
        lum = (a[..., 0] * 0.3 + a[..., 1] * 0.55 + a[..., 2] * 0.15) / 255.0
        lum = np.clip((lum - 0.12) / 0.8, 0, 1)[..., None]
        if len(duo) == 3:
            m = np.clip(lum * 2, 0, 1); n = np.clip(lum * 2 - 1, 0, 1)
            rgb = np.array(duo[0], np.float32) * (1 - m) + np.array(duo[1], np.float32) * m
            rgb = rgb * (1 - n) + np.array(duo[2], np.float32) * n
        else:
            rgb = np.array(duo[0], np.float32) * (1 - lum) + np.array(duo[1], np.float32) * lum
        im = Image.fromarray(np.uint8(np.dstack([rgb, a[..., 3:4]])), 'RGBA')
    return im


def screen_finish(im, scan=3, scan_dark=0.16, vignette=0.35, bloom=0.35, transparent=False):
    """LED-screen finish: soft bloom of the brights, scanlines, vignette. Keeps alpha for holograms."""
    a = np.asarray(im, np.float32)
    rgb = a[..., :3]
    h, w = rgb.shape[:2]
    if bloom:
        lum = rgb.mean(axis=2, keepdims=True)
        bright = np.clip((lum - 150) / 105, 0, 1) * rgb
        b = Image.fromarray(np.uint8(bright)).filter(ImageFilter.GaussianBlur(max(w, h) / 90))
        rgb = np.clip(rgb + np.asarray(b, np.float32) * bloom, 0, 255)
    if scan:
        rows = (np.arange(h) % scan == 0).astype(np.float32)[:, None, None]
        rgb = rgb * (1 - scan_dark * rows)
    if vignette and not transparent:
        y, x = np.mgrid[0:h, 0:w].astype(np.float32)
        r = np.hypot((x - w / 2) / (w / 2), (y - h / 2) / (h / 2)) / math.sqrt(2)
        rgb = rgb * (1 - vignette * r[..., None] ** 2)
    out = np.dstack([np.clip(rgb, 0, 255), a[..., 3:4]])
    return Image.fromarray(np.uint8(out), 'RGBA')


def frame_band(d, size, color, w):
    W, H = size
    d.rectangle([0, 0, W - 1, H - 1], outline=color, width=w)


# ---------- State family: red constructivist, cream, rays, labour, the eye ----------

def state_text(img, en, zh, box_en, box_zh, en_fill=RED, zh_fill=RED, band=None, stroke=0, stroke_fill=None):
    size = img.size
    if band:
        d = ImageDraw.Draw(img)
        d.rectangle(band[0], fill=band[1])
    img = over(img, text_layer(size, en, F_NARROW, box_en, en_fill, stroke=stroke, stroke_fill=stroke_fill))
    img = over(img, text_layer(size, zh, F_CJK, box_zh, zh_fill, index=CJK_TC, stroke=stroke, stroke_fill=stroke_fill))
    return img


def v_state_unity(size, rng):
    W, H = size
    img = Image.new('RGBA', size, CREAM + (255,))
    img = over(img, rays(size, (W / 2, H * 0.27), 28, RED, 70, phase=0.05))
    pic = cut('a-eye-crowd', (0.02, 0.02, 0.98, 0.72), (W - 60, int(H * 0.6)), duo=(RED_D, RED, CREAM))
    img.alpha_composite(pic, (30, 40))
    d = ImageDraw.Draw(img)
    d.rectangle([30, 40, W - 31, 40 + pic.height], outline=RED_D, width=8)
    img = state_text(img, 'UNITY IS', '團結是義務', (40, H * 0.665, W - 40, H * 0.77), (60, H * 0.865, W - 60, H * 0.955),
                     band=([0, H * 0.84, W, H], RED), zh_fill=CREAM)
    img = over(img, text_layer(size, 'MANDATORY', F_NARROW, (40, H * 0.765, W - 40, H * 0.835), RED))
    return img, RED


def v_state_labor(size, rng):
    W, H = size
    img = vgrad(size, (150, 20, 34), (60, 8, 16))
    img = over(img, rays(size, (W / 2, H * 0.3), 22, (255, 180, 150), 60, phase=-0.02))
    pic = cut('a-labor-tower', (0.03, 0.02, 0.97, 0.72), (W - 60, int(H * 0.78)), duo=(RED_D, RED, CREAM))
    img.alpha_composite(pic, (30, 30))
    d = ImageDraw.Draw(img)
    d.rectangle([30, 30, W - 31, 30 + pic.height], outline=CREAM, width=8)
    d.rectangle([0, H * 0.83, W, H], fill=CREAM)
    img = over(img, text_layer(size, 'LABOR IS GLORY', F_NARROW, (30, H * 0.84, W - 30, H * 0.915), RED))
    img = over(img, text_layer(size, '勞動是光榮的', F_CJK, (80, H * 0.918, W - 80, H * 0.985), RED_D, index=CJK_TC))
    return img, RED


def v_state_loves(size, rng):
    W, H = size
    img = Image.new('RGBA', size, RED + (255,))
    img = over(img, rays(size, (W / 2, H * 0.42), 32, (255, 120, 120), 55))
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    cx, cy = W / 2, H * 0.42
    # a heart made of gears: gears placed on a heart curve plus a filled core
    pts = []
    for i in range(180):
        t = 2 * math.pi * i / 180
        x = 16 * math.sin(t) ** 3
        y = -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))
        pts.append((cx + x * 19, cy + y * 19))
    d.polygon(pts, fill=CREAM)
    spots = [(-150, -110, 95, 14), (150, -110, 95, 14), (0, -10, 120, 16), (-120, 80, 70, 11), (120, 80, 70, 11), (0, 170, 60, 10),
             (-235, -30, 48, 9), (235, -30, 48, 9), (-60, 110, 40, 8), (60, 110, 40, 8)]
    for i, (dx, dy, r, t) in enumerate(spots):
        gear(d, cx + dx, cy + dy, r, t, RED_D if i % 2 else (170, 24, 40), hole=CREAM, phase=i * 0.4)
    img.alpha_composite(lay)
    d = ImageDraw.Draw(img)
    d.rectangle([0, H * 0.7, W, H], fill=CREAM)
    img = over(img, text_layer(size, 'THE STATE', F_NARROW, (40, H * 0.715, W - 40, H * 0.8), RED))
    img = over(img, text_layer(size, 'LOVES YOU', F_NARROW, (40, H * 0.8, W - 40, H * 0.885), RED))
    img = over(img, text_layer(size, '國家愛你', F_CJK, (150, H * 0.895, W - 150, H * 0.975), RED_D, index=CJK_TC))
    return img, RED


def v_state_queue(size, rng):
    W, H = size
    img = vgrad(size, CREAM, CREAM_D)
    img = over(img, rays(size, (W / 2, H * 0.17), 18, RED, 40))
    d = ImageDraw.Draw(img)
    eye(d, W / 2, H * 0.17, 540, 250, CREAM, RED_D, RED, INK, 14)
    # a calm queue snaking back under the eye: identical smiles, many faces; drawn far to near
    pts = []
    for k in range(11):
        t = k / 10
        s = 22 + 50 * t
        x = W * 0.5 + math.sin(t * 5.2 + 0.6) * W * 0.3 * (0.35 + 0.65 * t)
        y = H * 0.36 + (t ** 1.3) * H * 0.4
        pts.append((x, y, s))
    for k, (x, y, s) in enumerate(pts):
        bust(d, x, y, s, SKIN[(k * 3) % len(SKIN)], RED if k % 2 else RED_D, line=INK,
             hair=[INK, (90, 50, 30), None, (40, 30, 30)][k % 4])
    d.rectangle([0, H * 0.82, W, H], fill=RED)
    img = over(img, text_layer(size, 'QUEUE CALMLY,', F_NARROW, (40, H * 0.83, W - 40, H * 0.885), CREAM))
    img = over(img, text_layer(size, 'LIVE LONGER', F_NARROW, (40, H * 0.885, W - 40, H * 0.94), CREAM))
    img = over(img, text_layer(size, '排隊冷靜，活得更久', F_CJK, (60, H * 0.945, W - 60, H * 0.99), CREAM, index=CJK_TC))
    return img, RED


def w_state_hands(size, rng):
    W, H = size
    img = Image.new('RGBA', size, RED + (255,))
    pic = cut('a-many-hands', (0.04, 0.03, 0.96, 0.66), (int(W * 0.5), H - 60), duo=(RED_D, RED, CREAM))
    img = over(img, rays(size, (W * 0.27, H / 2), 24, (255, 150, 140), 60))
    img.alpha_composite(pic, (30, 30))
    d = ImageDraw.Draw(img)
    d.rectangle([30, 30, 30 + pic.width, 30 + pic.height], outline=CREAM, width=10)
    d.rectangle([W * 0.54, 0, W, H], fill=CREAM)
    img = over(img, text_layer(size, 'MANY HANDS,', F_NARROW, (W * 0.56, H * 0.1, W - 40, H * 0.36), RED))
    img = over(img, text_layer(size, 'ONE BUILD', F_NARROW, (W * 0.56, H * 0.36, W - 40, H * 0.62), RED))
    img = over(img, text_layer(size, '眾手共建', F_CJK, (W * 0.6, H * 0.66, W - 80, H * 0.9), RED_D, index=CJK_TC))
    return img, RED


def w_state_smile(size, rng):
    W, H = size
    img = vgrad(size, (40, 8, 14), (110, 16, 28))
    img = over(img, rays(size, (W * 0.25, H * 1.1), 30, RED, 70))
    d = ImageDraw.Draw(img)
    # a huge smile and two eyes, the cheerful face of the street; drones above it
    cx, cy = W * 0.27, H * 0.52
    d.ellipse([cx - 300, cy - 300, cx + 300, cy + 300], fill=CREAM)
    d.ellipse([cx - 120, cy - 120, cx - 60, cy - 30], fill=INK)
    d.ellipse([cx + 60, cy - 120, cx + 120, cy - 30], fill=INK)
    d.arc([cx - 190, cy - 140, cx + 190, cy + 200], 20, 160, fill=RED, width=38)
    dl = Image.new('RGBA', size, (0, 0, 0, 0))
    dd = ImageDraw.Draw(dl)
    for i, (x, y, s) in enumerate([(W * 0.07, H * 0.14, 34), (W * 0.47, H * 0.13, 30), (W * 0.5, H * 0.8, 26)]):
        drone(dd, x, y, s, (150, 158, 170, 255), (255, 50, 60, 255))
    img = glow(img, dl, 6, 0.5, (255, 40, 50))
    img = over(img, text_layer(size, 'SMILE,', F_NARROW, (W * 0.58, H * 0.08, W - 50, H * 0.34), CREAM))
    img = over(img, text_layer(size, 'YOU ARE SAFE', F_NARROW, (W * 0.58, H * 0.34, W - 50, H * 0.6), CREAM))
    d = ImageDraw.Draw(img)
    d.rectangle([W * 0.58, H * 0.66, W - 50, H * 0.9], fill=RED)
    img = over(img, text_layer(size, '微笑，你很安全', F_CJK, (W * 0.6, H * 0.68, W - 70, H * 0.88), CREAM, index=CJK_TC))
    return img, RED


def w_state_report(size, rng):
    W, H = size
    img = Image.new('RGBA', size, CREAM + (255,))
    img = over(img, rays(size, (W * 0.25, H * 0.35), 26, RED, 55))
    d = ImageDraw.Draw(img)
    eye(d, W * 0.25, H * 0.2, 360, 150, CREAM, RED_D, RED, INK, 10)
    # two citizens hug; a third points
    bust(d, W * 0.17, H * 0.6, 62, SKIN[1], RED, line=INK, hair=INK)
    bust(d, W * 0.31, H * 0.6, 62, SKIN[3], RED_D, line=INK, hair=(60, 30, 20))
    d.line([(W * 0.2, H * 0.78), (W * 0.29, H * 0.72)], fill=SKIN[1], width=24)
    d.line([(W * 0.28, H * 0.78), (W * 0.2, H * 0.72)], fill=SKIN[3], width=24)
    d.polygon([(W * 0.24, H * 0.47), (W * 0.21, H * 0.43), (W * 0.24, H * 0.45), (W * 0.27, H * 0.43)], fill=RED)  # small heart
    d.ellipse([W * 0.215, H * 0.405, W * 0.245, H * 0.455], fill=RED); d.ellipse([W * 0.235, H * 0.405, W * 0.265, H * 0.455], fill=RED)
    d.rectangle([0, H * 0.86, W * 0.5, H], fill=RED)
    d.rectangle([W * 0.5, 0, W, H], fill=RED)
    img = over(img, text_layer(size, 'REPORT A NEIGHBOUR,', F_NARROW, (W * 0.53, H * 0.1, W - 40, H * 0.34), CREAM))
    img = over(img, text_layer(size, 'EARN A HUG', F_NARROW, (W * 0.53, H * 0.34, W - 40, H * 0.62), CREAM))
    img = over(img, text_layer(size, '舉報鄰居，獲得擁抱', F_CJK, (W * 0.55, H * 0.68, W - 60, H * 0.88), CREAM, index=CJK_TC))
    return img, RED


def u_state_faces(size, rng):
    W, H = size
    img = Image.new('RGBA', size, RED + (255,))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, W * 0.3, H], fill=CREAM)
    img = over(img, text_layer(size, 'MANY FACES,', F_NARROW, (30, H * 0.08, W * 0.3 - 30, H * 0.36), RED))
    img = over(img, text_layer(size, 'ONE STATE', F_NARROW, (30, H * 0.36, W * 0.3 - 30, H * 0.66), RED))
    img = over(img, text_layer(size, '萬人一心', F_CJK, (60, H * 0.68, W * 0.3 - 60, H * 0.93), RED_D, index=CJK_TC))
    d = ImageDraw.Draw(img)
    n = 9
    for i in range(n):
        x = W * 0.3 + (i + 0.5) * (W * 0.7) / n
        bust(d, x, H * 0.42, 58, SKIN[(i * 2) % len(SKIN)], CREAM if i % 2 else (250, 200, 180), line=INK,
             hair=[INK, (70, 40, 25), None, (40, 30, 30), (120, 70, 40)][i % 5])
    return img, RED


def u_state_safety(size, rng):
    W, H = size
    img = Image.new('RGBA', size, INK + (255,))
    img = over(img, rays(size, (W / 2, H / 2), 40, RED, 90))
    d = ImageDraw.Draw(img)
    d.rectangle([W / 2 - 300, 0, W / 2 + 300, H], fill=CREAM)
    eye(d, W / 2, H / 2, 520, 260, CREAM, RED_D, RED, INK, 14)
    img = over(img, text_layer(size, 'SAFETY IS', F_NARROW, (40, H * 0.12, W / 2 - 340, H * 0.52), CREAM))
    img = over(img, text_layer(size, "EVERYONE'S DUTY", F_NARROW, (W / 2 + 340, H * 0.12, W - 40, H * 0.52), CREAM))
    d = ImageDraw.Draw(img)
    d.rectangle([60, H * 0.6, W / 2 - 360, H * 0.9], fill=RED)
    d.rectangle([W / 2 + 360, H * 0.6, W - 60, H * 0.9], fill=RED)
    img = over(img, text_layer(size, '安全人人有責', F_CJK, (80, H * 0.62, W / 2 - 380, H * 0.88), CREAM, index=CJK_TC))
    img = over(img, text_layer(size, '安全人人有責', F_CJK, (W / 2 + 380, H * 0.62, W - 80, H * 0.88), CREAM, index=CJK_TC))
    return img, RED


def s_state_tidy(size, rng):
    W, H = size
    img = Image.new('RGBA', size, CREAM + (255,))
    img = over(img, rays(size, (W / 2, H * 0.36), 24, RED, 50))
    pic = cut('a-brick-hands', (0.03, 0.03, 0.97, 0.6), (W - 120, int(H * 0.56)), duo=(RED_D, RED, CREAM))
    img.alpha_composite(pic, (60, 50))
    d = ImageDraw.Draw(img)
    d.rectangle([60, 50, W - 61, 50 + pic.height], outline=RED_D, width=10)
    d.rectangle([0, H * 0.66, W, H], fill=RED)
    img = over(img, text_layer(size, 'A TIDY STREET IS', F_NARROW, (50, H * 0.68, W - 50, H * 0.77), CREAM))
    img = over(img, text_layer(size, 'A HAPPY STREET', F_NARROW, (50, H * 0.77, W - 50, H * 0.86), CREAM))
    img = over(img, text_layer(size, '整潔街道，快樂街道', F_CJK, (80, H * 0.875, W - 80, H * 0.96), CREAM, index=CJK_TC))
    return img, RED


def s_state_heart(size, rng):
    W, H = size
    img = Image.new('RGBA', size, RED + (255,))
    img = over(img, rays(size, (W / 2, H * 0.4), 30, (255, 130, 130), 60))
    pic = cut('a-gear-heart', (0.05, 0.04, 0.95, 0.68), (int(W * 0.72), int(H * 0.58)), duo=(RED_D, (190, 30, 48), CREAM))
    img.alpha_composite(pic, ((W - pic.width) // 2, 50))
    d = ImageDraw.Draw(img)
    d.rectangle([(W - pic.width) // 2, 50, (W + pic.width) // 2, 50 + pic.height], outline=CREAM, width=12)
    d.rectangle([0, H * 0.68, W, H], fill=CREAM)
    img = over(img, text_layer(size, 'ONE HEART, ONE MECHANISM', F_NARROW, (40, H * 0.7, W - 40, H * 0.82), RED))
    img = over(img, text_layer(size, '一心一德', F_CJK, (220, H * 0.83, W - 220, H * 0.97), RED_D, index=CJK_TC))
    return img, RED


def l_state_eye(size, rng):
    """Hologram emblem: the State eye in a ray-gear, red light only, transparent ground."""
    W, H = size
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    cx, cy = W / 2, H * 0.44
    gear(d, cx, cy, 380, 24, RED + (230,), hole=None)
    d.ellipse([cx - 300, cy - 300, cx + 300, cy + 300], fill=(0, 0, 0, 0))
    r2 = rays(size, (cx, cy), 24, RED, 150)
    m = Image.new('L', size, 0)
    ImageDraw.Draw(m).ellipse([cx - 300, cy - 300, cx + 300, cy + 300], fill=255)
    ImageDraw.Draw(m).ellipse([cx - 220, cy - 220, cx + 220, cy + 220], fill=0)
    lay.paste(r2, (0, 0), Image.fromarray(np.minimum(np.asarray(m), np.asarray(r2)[..., 3])))
    eye(d, cx, cy, 400, 190, (255, 220, 210, 255), RED + (255,), RED + (255,), (60, 0, 10, 255), 12)
    lay = over(lay, text_layer(size, '國家', F_CJK, (W * 0.3, H * 0.84, W * 0.7, H * 0.97), RED + (255,), index=CJK_TC))
    out = glow(Image.new('RGBA', size, (0, 0, 0, 0)), lay, 18, 0.9)
    return out, RED


# ---------- megacorp family: glossy cyan and magenta, pills, chrome helpers, holograms ----------

def mega_bg(size, rng, tilt=0.0):
    W, H = size
    img = rgrad(size, (W * 0.5, H * 0.45), (30, 30, 90), NAVY, max(W, H) * 0.75)
    img = over(img, bokeh(size, rng, 26, [CYAN, MAG, (255, 255, 255)], max(W, H) * 0.01, max(W, H) * 0.05, 70))
    return img


def mega_text(img, en, zh, box_en, box_zh, color=CYAN, zh_color=MAG, glow_r=14):
    size = img.size
    t = text_layer(size, en, F_GOTHIC, box_en, (255, 255, 255, 255))
    img = glow(img, t, glow_r, 1.2, color)
    z = text_layer(size, zh, F_CJK, box_zh, zh_color + (255,), index=CJK_TC)
    img = glow(img, z, glow_r * 0.7, 0.8, zh_color)
    return img


def nutrient_pack(size, cx, cy, w, h, angle=0):
    lay = Image.new('RGBA', (int(w), int(h)), (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    g = vgrad((int(w), int(h)), (235, 250, 255), (150, 190, 230))
    m = Image.new('L', lay.size, 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, w - 1, h - 1], radius=w * 0.08, fill=255)
    lay.paste(g, (0, 0), m)
    d.rounded_rectangle([w * 0.06, h * 0.08, w * 0.94, h * 0.36], radius=w * 0.05, fill=MAG + (255,))
    d.rounded_rectangle([w * 0.06, h * 0.4, w * 0.94, h * 0.9], radius=w * 0.05, fill=(20, 60, 120, 255))
    for k in range(5):
        y = h * (0.46 + k * 0.085)
        d.rounded_rectangle([w * 0.14, y, w * 0.86, y + h * 0.05], radius=h * 0.02, fill=CYAN + (255,))
    t = text_layer(lay.size, 'NUTRIENT+', F_GOTHIC, (w * 0.12, h * 0.12, w * 0.88, h * 0.32), (255, 255, 255, 255))
    d.polygon([(w * 0.03, h * 0.38), (w * 0.2, h * 0.38), (w * 0.03, h * 0.7)], fill=(255, 255, 255, 60))
    lay.alpha_composite(t)
    lay = lay.rotate(angle, resample=Image.BICUBIC, expand=True)
    full = Image.new('RGBA', size, (0, 0, 0, 0))
    full.alpha_composite(lay, (int(cx - lay.width / 2), int(cy - lay.height / 2)))
    return full


def v_mega_nutrient(size, rng):
    W, H = size
    img = mega_bg(size, rng)
    img = over(img, rays(size, (W / 2, H * 0.4), 36, CYAN, 25))
    halo = Image.new('RGBA', size, (0, 0, 0, 0))
    ImageDraw.Draw(halo).ellipse([W / 2 - 300, H * 0.4 - 300, W / 2 + 300, H * 0.4 + 300], outline=MAG + (255,), width=16)
    img = glow(img, halo, 24, 1.2)
    img = over(img, nutrient_pack(size, W / 2, H * 0.4, 380, 560, angle=-8))
    for (x, y, a, c1, c2) in [(W * 0.15, H * 0.15, 30, CYAN, MAG), (W * 0.86, H * 0.25, -40, MAG, (255, 255, 255)), (W * 0.18, H * 0.66, -20, (255, 255, 255), CYAN), (W * 0.84, H * 0.62, 50, CYAN, (255, 255, 255))]:
        img = over(img, pill(size, x, y, 90, 30, a, c1, c2))
    img = mega_text(img, 'PURE NUTRITION.', '純淨營養，全面活力', (40, H * 0.72, W - 40, H * 0.8), (100, H * 0.89, W - 100, H * 0.95))
    img = glow(img, text_layer(size, 'TOTAL VITALITY.', F_GOTHIC, (40, H * 0.8, W - 40, H * 0.875), (255, 255, 255, 255)), 14, 1.2, MAG)
    return img, CYAN


def v_mega_doctor(size, rng):
    W, H = size
    img = mega_bg(size, rng)
    pic = cut('b-holo-doctor', (0.06, 0.04, 0.94, 0.72), (int(W * 0.8), int(H * 0.62)), duo=(NAVY, (40, 140, 220), (210, 255, 255)))
    a = np.asarray(pic, np.float32)
    lum = a[..., :3].mean(axis=2) / 255.0
    a[..., 3] = np.clip(lum * 1.6, 0, 1) * a[..., 3]
    pic = Image.fromarray(np.uint8(a), 'RGBA')
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    lay.alpha_composite(pic, ((W - pic.width) // 2, int(H * 0.05)))
    d = ImageDraw.Draw(lay)
    for y in range(int(H * 0.05), int(H * 0.67), 6):
        d.line([(W * 0.1, y), (W * 0.9, y)], fill=(0, 0, 0, 40), width=2)
    img = glow(img, lay, 20, 0.6, CYAN)
    d = ImageDraw.Draw(img)
    d.polygon([(W * 0.3, H * 0.7), (W * 0.7, H * 0.7), (W * 0.62, H * 0.66), (W * 0.38, H * 0.66)], fill=(40, 60, 110, 255))
    cross = Image.new('RGBA', size, (0, 0, 0, 0))
    cd = ImageDraw.Draw(cross)
    cx, cy, s = W * 0.82, H * 0.1, 50
    cd.rectangle([cx - s * 0.35, cy - s, cx + s * 0.35, cy + s], fill=MAG + (255,))
    cd.rectangle([cx - s, cy - s * 0.35, cx + s, cy + s * 0.35], fill=MAG + (255,))
    img = glow(img, cross, 16, 1.0)
    img = mega_text(img, 'CERTIFIED CARE.', '認證關懷', (40, H * 0.74, W - 40, H * 0.84), (180, H * 0.86, W - 180, H * 0.95))
    return img, CYAN


def helper_bot(d, cx, cy, s, rng):
    chrome = (200, 215, 230)
    dark = (70, 85, 110)
    d.rounded_rectangle([cx - 1.6 * s, cy - 3.6 * s, cx + 1.6 * s, cy - 1.2 * s], radius=1.0 * s, fill=chrome)
    d.rounded_rectangle([cx - 1.25 * s, cy - 3.0 * s, cx + 1.25 * s, cy - 1.9 * s], radius=0.5 * s, fill=INK)
    for sx in (-0.55, 0.55):
        d.arc([cx + sx * s - 0.35 * s, cy - 2.8 * s, cx + sx * s + 0.35 * s, cy - 2.1 * s], 200, 340, fill=CYAN, width=int(0.16 * s))
    d.arc([cx - 0.5 * s, cy - 2.55 * s, cx + 0.5 * s, cy - 1.95 * s], 20, 160, fill=CYAN, width=int(0.12 * s))
    d.rectangle([cx - 0.3 * s, cy - 1.25 * s, cx + 0.3 * s, cy - 0.9 * s], fill=dark)
    d.rounded_rectangle([cx - 1.4 * s, cy - 0.95 * s, cx + 1.4 * s, cy + 1.9 * s], radius=0.7 * s, fill=chrome)
    d.ellipse([cx - 0.45 * s, cy - 0.2 * s, cx + 0.45 * s, cy + 0.7 * s], fill=MAG)
    for sx in (-1, 1):
        d.line([(cx + sx * 1.4 * s, cy - 0.5 * s), (cx + sx * 2.3 * s, cy + 0.6 * s), (cx + sx * 2.1 * s, cy + 1.6 * s)], fill=chrome, width=int(0.42 * s), joint='curve')
        d.ellipse([cx + sx * 2.1 * s - 0.35 * s, cy + 1.45 * s, cx + sx * 2.1 * s + 0.35 * s, cy + 1.95 * s], fill=dark)
    d.rounded_rectangle([cx - 1.0 * s, cy + 1.9 * s, cx + 1.0 * s, cy + 2.4 * s], radius=0.2 * s, fill=dark)
    d.ellipse([cx - 1.3 * s, cy + 2.3 * s, cx + 1.3 * s, cy + 2.9 * s], fill=chrome)
    d.ellipse([cx - 1.1 * s, cy - 3.45 * s, cx - 0.2 * s, cy - 3.1 * s], fill=(255, 255, 255))


def v_mega_helper(size, rng):
    W, H = size
    img = mega_bg(size, rng)
    halo = Image.new('RGBA', size, (0, 0, 0, 0))
    hd = ImageDraw.Draw(halo)
    hd.ellipse([W / 2 - 320, H * 0.38 - 320, W / 2 + 320, H * 0.38 + 320], outline=CYAN + (255,), width=12)
    hd.ellipse([W / 2 - 250, H * 0.38 - 250, W / 2 + 250, H * 0.38 + 250], outline=MAG + (200,), width=6)
    img = glow(img, halo, 22, 1.0)
    d = ImageDraw.Draw(img)
    helper_bot(d, W / 2, H * 0.43, 95, rng)
    img = mega_text(img, 'EFFICIENT.', '高效。安靜。忠誠。', (60, H * 0.7, W - 60, H * 0.765), (90, H * 0.905, W - 90, H * 0.96))
    for k, word in enumerate(['SILENT.', 'LOYAL.']):
        img = glow(img, text_layer(size, word, F_GOTHIC, (60, H * (0.765 + k * 0.067), W - 60, H * (0.83 + k * 0.067)), (255, 255, 255, 255)), 14, 1.2, MAG if k == 1 else CYAN)
    return img, CYAN


def w_mega_family(size, rng):
    W, H = size
    img = mega_bg(size, rng)
    pic = cut('b-umbrella-family', (0.1, 0.08, 0.9, 0.78), (int(W * 0.46), H - 80), duo=(NAVY, (60, 150, 230), (235, 250, 255)))
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    m = Image.new('L', pic.size, 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, pic.width - 1, pic.height - 1], radius=50, fill=255)
    lay.paste(pic, (40, 40), m)
    img.alpha_composite(lay)
    rim = Image.new('RGBA', size, (0, 0, 0, 0))
    ImageDraw.Draw(rim).rounded_rectangle([40, 40, 40 + pic.width, 40 + pic.height], radius=50, outline=CYAN + (255,), width=10)
    img = glow(img, rim, 18, 1.0)
    img = mega_text(img, "YOUR FAMILY'S", '家人的未來有保障', (W * 0.52, H * 0.12, W - 50, H * 0.34), (W * 0.56, H * 0.74, W - 80, H * 0.9))
    img = glow(img, text_layer(size, 'FUTURE SECURED.', F_GOTHIC, (W * 0.52, H * 0.36, W - 50, H * 0.6), (255, 255, 255, 255)), 14, 1.2, MAG)
    return img, CYAN


def w_mega_pills(size, rng):
    W, H = size
    img = mega_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    ImageDraw.Draw(lay).rounded_rectangle([60, 60, W * 0.5, H - 60], radius=60, fill=(170, 190, 215, 255))
    img = glow(img, lay, 20, 0.5, CYAN)
    d = ImageDraw.Draw(img)
    pal = [(CYAN, MAG), ((160, 255, 230), (255, 255, 255)), (MAG, (190, 210, 255)), ((255, 255, 255), CYAN)]
    for r in range(3):
        for c in range(4):
            x, y = 130 + c * (W * 0.5 - 200) / 3, 160 + r * (H - 320) / 2
            d.rounded_rectangle([x - 70, y - 48, x + 70, y + 48], radius=44, fill=(120, 140, 170, 255))
            c1, c2 = pal[(r + c) % 4]
            img = over(img, pill(size, x, y, 70, 34, 0, c1, c2))
            dd = ImageDraw.Draw(img)
            dd.ellipse([x - 20, y - 8, x - 12, y], fill=INK); dd.ellipse([x + 12, y - 8, x + 20, y], fill=INK)
            dd.arc([x - 20, y - 12, x + 20, y + 16], 20, 160, fill=INK, width=4)
            d = dd
    img = mega_text(img, 'EMOTION', '情緒控制', (W * 0.55, H * 0.1, W - 50, H * 0.36), (W * 0.62, H * 0.7, W - 110, H * 0.9))
    img = glow(img, text_layer(size, 'CONTROL.', F_GOTHIC, (W * 0.55, H * 0.36, W - 50, H * 0.62), (255, 255, 255, 255)), 14, 1.2, MAG)
    return img, MAG


def u_mega_nutrient(size, rng):
    W, H = size
    img = vgrad(size, (20, 26, 70), NAVY)
    img = over(img, bokeh(size, rng, 30, [CYAN, MAG], 8, 40, 70))
    stripe = Image.new('RGBA', size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(stripe)
    sd.polygon([(0, H * 0.78), (W, H * 0.6), (W, H * 0.7), (0, H * 0.88)], fill=MAG + (200,))
    sd.polygon([(0, H * 0.9), (W, H * 0.72), (W, H * 0.76), (0, H * 0.94)], fill=CYAN + (200,))
    img = glow(img, stripe, 12, 0.6)
    for i in range(3):
        img = over(img, nutrient_pack(size, W * 0.08 + i * 130, H * 0.5, 150, 220, angle=-10 + i * 10))
    img = glow(img, text_layer(size, 'NUTRIENT+', F_GOTHIC, (W * 0.26, H * 0.12, W * 0.62, H * 0.62), (255, 255, 255, 255)), 16, 1.3, CYAN)
    img = glow(img, text_layer(size, 'ALL YOU NEED', F_GOTHIC, (W * 0.64, H * 0.12, W - 40, H * 0.4), (255, 255, 255, 255)), 12, 1.2, MAG)
    img = glow(img, text_layer(size, '你需要的一切', F_CJK, (W * 0.67, H * 0.42, W - 70, H * 0.66), MAG + (255,), index=CJK_TC), 10, 0.8, MAG)
    return img, CYAN


def u_mega_camera(size, rng):
    W, H = size
    img = vgrad(size, NAVY, (25, 20, 60))
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    for i in range(7):
        x = W * 0.06 + i * W * 0.05
        d.ellipse([x - 70 + i * 2, H / 2 - 70, x + 70, H / 2 + 70], outline=CYAN + (int(240 - i * 28),), width=8)
    cx, cy = W * 0.13, H / 2
    d.ellipse([cx - 160, cy - 160, cx + 160, cy + 160], fill=(200, 215, 230, 255))
    d.ellipse([cx - 115, cy - 115, cx + 115, cy + 115], fill=INK + (255,))
    d.ellipse([cx - 70, cy - 70, cx + 70, cy + 70], fill=MAG + (255,))
    d.ellipse([cx - 30, cy - 30, cx + 30, cy + 30], fill=INK + (255,))
    d.ellipse([cx - 80, cy - 90, cx - 40, cy - 50], fill=(255, 255, 255, 230))
    img = glow(img, lay, 16, 0.9)
    d = ImageDraw.Draw(img)
    d.ellipse([W * 0.47 - 12, H * 0.2 - 12, W * 0.47 + 12, H * 0.2 + 12], fill=(255, 60, 90))  # rec light, not pink: red
    img = glow(img, text_layer(size, 'TOTAL VIGILANCE.', F_GOTHIC, (W * 0.5, H * 0.08, W - 40, H * 0.36), (255, 255, 255, 255)), 12, 1.2, CYAN)
    img = glow(img, text_layer(size, 'ALWAYS HOME.', F_GOTHIC, (W * 0.5, H * 0.38, W - 40, H * 0.64), (255, 255, 255, 255)), 12, 1.2, MAG)
    img = glow(img, text_layer(size, '全面警戒。永遠在家。', F_CJK, (W * 0.55, H * 0.7, W - 80, H * 0.92), CYAN + (255,), index=CJK_TC), 10, 0.8, CYAN)
    img = glow(img, text_layer(size, 'REC  24/7', F_GOTHIC, (W * 0.3, H * 0.1, W * 0.46, H * 0.3), (255, 255, 255, 255)), 8, 0.8, CYAN)
    return img, CYAN


def s_mega_grin(size, rng):
    W, H = size
    img = mega_bg(size, rng)
    pic = cut('b-grin', (0.1, 0.07, 0.9, 0.62), (W - 140, int(H * 0.6)), duo=(NAVY, (80, 120, 230), (230, 250, 255)))
    m = Image.new('L', pic.size, 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, pic.width - 1, pic.height - 1], radius=60, fill=255)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    lay.paste(pic, (70, 60), m)
    img.alpha_composite(lay)
    rim = Image.new('RGBA', size, (0, 0, 0, 0))
    ImageDraw.Draw(rim).rounded_rectangle([70, 60, 70 + pic.width, 60 + pic.height], radius=60, outline=MAG + (255,), width=10)
    img = glow(img, rim, 18, 1.0)
    img = mega_text(img, 'CERTIFIED HAPPY.', '認證快樂', (60, H * 0.72, W - 60, H * 0.84), (260, H * 0.86, W - 260, H * 0.96), color=MAG, zh_color=CYAN)
    return img, MAG


def l_mega_nutrient(size, rng):
    W, H = size
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    cx, cy = W / 2, H * 0.4
    d.ellipse([cx - 300, cy - 300, cx + 300, cy + 300], outline=CYAN + (255,), width=18)
    d.ellipse([cx - 255, cy - 255, cx + 255, cy + 255], outline=MAG + (220,), width=8)
    # a leaf-and-plus mark
    d.rounded_rectangle([cx - 45, cy - 190, cx + 45, cy + 190], radius=30, fill=CYAN + (235,))
    d.rounded_rectangle([cx - 190, cy - 45, cx + 190, cy + 45], radius=30, fill=CYAN + (235,))
    d.ellipse([cx + 70, cy - 210, cx + 210, cy - 90], fill=MAG + (235,))
    lay = over(lay, text_layer(size, 'NUTRIENT+', F_GOTHIC, (W * 0.12, H * 0.76, W * 0.88, H * 0.9), (230, 255, 255, 255)))
    lay = over(lay, text_layer(size, '營養', F_CJK, (W * 0.4, H * 0.9, W * 0.6, H * 0.985), MAG + (255,), index=CJK_TC))
    a = np.asarray(lay, np.float32)
    rows = (np.arange(H) % 4 < 1).astype(np.float32)[:, None]
    a[..., 3] *= (1 - 0.35 * rows)
    lay = Image.fromarray(np.uint8(a), 'RGBA')
    out = glow(Image.new('RGBA', size, (0, 0, 0, 0)), lay, 18, 0.9)
    return out, CYAN


# ---------- Krew family: pirate broadcast takeovers, pink and cyan, glitch ----------

def glitch(img, rng, bands=14, maxshift=60):
    a = np.asarray(img).copy()
    H, W = a.shape[:2]
    for _ in range(bands):
        y = int(rng.integers(0, H - 10)); h = int(rng.integers(4, max(6, H // 18)))
        s = int(rng.integers(-maxshift, maxshift))
        a[y:y + h] = np.roll(a[y:y + h], s, axis=1)
    # chromatic split
    r = np.roll(a[..., 0], 3, axis=1); b = np.roll(a[..., 2], -3, axis=1)
    a[..., 0] = np.maximum(a[..., 0], r); a[..., 2] = np.maximum(a[..., 2], b)
    return Image.fromarray(a, 'RGBA')


def static(size, rng, alpha=40):
    W, H = size
    n = rng.integers(0, 255, (H // 4, W // 4), dtype=np.uint8)
    im = Image.fromarray(n).resize(size, Image.NEAREST).convert('RGBA')
    im.putalpha(alpha)
    return im


def spray(size, text, path, box, color, rng, index=0, drips=True, ndrips=7):
    """Krew paint: clean letters (they must read at 60 m), a few drips from the letter bottoms, a cyan/pink offset ghost."""
    lay = text_layer(size, text, path, box, color + (255,), index=index)
    if drips:
        a = np.asarray(lay)[..., 3] > 200
        cols = np.nonzero(a.any(axis=0))[0]
        d = ImageDraw.Draw(lay)
        if len(cols):
            for x in rng.choice(cols, size=min(ndrips, len(cols)), replace=False):
                y = int(np.nonzero(a[:, x])[0].max())
                L = rng.uniform(25, 110)
                wdt = int(rng.integers(5, 10))
                d.line([(x, y - 4), (x, y + L)], fill=color + (255,), width=wdt)
                d.ellipse([x - wdt * 0.8, y + L - 4, x + wdt * 0.8, y + L + wdt * 1.4], fill=color + (255,))
    ghost_c = CYAN if color == PINK else PINK
    g = text_layer(size, text, path, box, ghost_c + (110,), index=index)
    base = Image.new('RGBA', size, (0, 0, 0, 0))
    base.alpha_composite(g, (5, 2))
    base.alpha_composite(lay)
    return base.filter(ImageFilter.GaussianBlur(0.8))


def krew_bg(size, rng):
    img = Image.new('RGBA', size, (6, 6, 10, 255))
    img = over(img, static(size, rng, 34))
    W, H = size
    d = ImageDraw.Draw(img)
    for y in range(0, H, 6):
        d.line([(0, y), (W, y)], fill=(0, 0, 0, 255), width=2)
    return img


def v_krew_notok(size, rng):
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    skull(d, W / 2, H * 0.3, 120, PINK + (255,), (6, 6, 10, 255))
    crossbones(d, W / 2, H * 0.3 + 60, 95, PINK + (255,))
    skull(d, W / 2, H * 0.3, 120, PINK + (255,), (6, 6, 10, 255))
    img = glow(img, lay, 20, 1.0)
    img = glow(img, text_layer(size, 'SIGNAL CUT IN', F_MONO, (60, H * 0.06, W - 60, H * 0.1), CYAN + (255,)), 8, 1.0)
    img = glow(img, spray(size, 'THINGS', F_KREW, (40, H * 0.55, W - 40, H * 0.65), CYAN, rng), 12, 1.0)
    img = glow(img, spray(size, 'ARE NOT', F_KREW, (40, H * 0.65, W - 40, H * 0.75), CYAN, rng), 12, 1.0)
    img = glow(img, spray(size, 'OK', F_KREW, (40, H * 0.75, W - 40, H * 0.87), PINK, rng), 16, 1.2)
    img = glow(img, spray(size, '一切都不好', F_CJK, (80, H * 0.88, W - 80, H * 0.96), PINK, rng, index=CJK_TC, drips=False), 10, 1.0)
    img = glitch(img, rng, 4, 18)
    return img, PINK


def w_krew_uplink(size, rng):
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    # an Uplink mast with broadcast rings
    cx, base = W * 0.2, H * 0.92
    d.polygon([(cx - 70, base), (cx + 70, base), (cx + 10, H * 0.25), (cx - 10, H * 0.25)], outline=CYAN + (255,), width=8)
    for k in range(6):
        y = base - k * (base - H * 0.25) / 6
        hw = 70 - k * 10
        d.line([(cx - hw, y), (cx + hw - 10, y - (base - H * 0.25) / 6)], fill=CYAN + (255,), width=5)
    d.ellipse([cx - 22, H * 0.25 - 44, cx + 22, H * 0.25], fill=PINK + (255,))
    for r in (90, 160, 230, 300):
        d.arc([cx - r, H * 0.23 - r, cx + r, H * 0.23 + r], 200, 340, fill=PINK + (255,), width=10)
    img = glow(img, lay, 18, 1.0)
    img = glow(img, spray(size, 'UPLINK', F_KREW, (W * 0.4, H * 0.08, W - 60, H * 0.36), PINK, rng), 16, 1.1)
    img = glow(img, spray(size, 'HACKED', F_KREW, (W * 0.4, H * 0.38, W - 60, H * 0.66), CYAN, rng), 16, 1.1)
    img = glow(img, spray(size, '上行鏈路已破解', F_CJK, (W * 0.44, H * 0.72, W - 90, H * 0.9), PINK, rng, index=CJK_TC, drips=False), 10, 1.0)
    img = glitch(img, rng, 4, 22)
    return img, PINK


def s_krew_free(size, rng):
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    # a broken chain link pair
    for sx, col in ((-1, CYAN), (1, PINK)):
        cx, cy = W / 2 + sx * 150, H * 0.33
        d.rounded_rectangle([cx - 130, cy - 80, cx + 130, cy + 80], radius=80, outline=col + (255,), width=34)
    d.rectangle([W / 2 - 26, H * 0.33 - 120, W / 2 + 26, H * 0.33 + 120], fill=(0, 0, 0, 0))
    for k in range(5):
        a = -0.9 + k * 0.45
        d.line([(W / 2 + 40 * math.cos(a), H * 0.33 + 40 * math.sin(a)), (W / 2 + 110 * math.cos(a), H * 0.33 + 110 * math.sin(a))], fill=(255, 255, 255, 255), width=8)
    img = glow(img, lay, 20, 1.0)
    img = glow(img, spray(size, 'BE FREE', F_KREW, (60, H * 0.6, W - 60, H * 0.8), PINK, rng), 18, 1.2)
    img = glow(img, spray(size, '要自由', F_CJK, (260, H * 0.82, W - 260, H * 0.96), CYAN, rng, index=CJK_TC, drips=False), 12, 1.0)
    img = glitch(img, rng, 3, 16)
    return img, PINK


# ---------- r2 (Undercity ads takeover slice 1, 2026-12-06): two faces the takeover plays; drafts, not canon ----------

def v_krew_food(size, rng):
    """EAT REAL FOOD over a defaced Nutrient+ pack: the Krew's pirate broadcast (LORE-D15)."""
    W, H = size
    img = krew_bg(size, rng)
    pack = nutrient_pack(size, W / 2, H * 0.34, 330, 480, angle=-8)
    # the pack is a megacorp thing: grey it to ink, then slash it in Krew pink
    a = np.asarray(pack, np.float32).copy()
    lum = a[..., :3].mean(axis=2, keepdims=True)
    a[..., :3] = lum * 0.55
    pack = Image.fromarray(np.uint8(a), 'RGBA')
    img = over(img, pack)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    d.line([(W * 0.2, H * 0.16), (W * 0.8, H * 0.52)], fill=PINK + (255,), width=34)
    d.line([(W * 0.8, H * 0.16), (W * 0.2, H * 0.52)], fill=PINK + (255,), width=34)
    img = glow(img, lay, 18, 1.0)
    img = glow(img, spray(size, 'EAT REAL', F_KREW, (40, H * 0.6, W - 40, H * 0.72), PINK, rng), 14, 1.1)
    img = glow(img, spray(size, 'FOOD', F_KREW, (40, H * 0.72, W - 40, H * 0.85), CYAN, rng), 16, 1.2)
    img = glow(img, spray(size, '吃真正的食物', F_CJK, (60, H * 0.87, W - 60, H * 0.96), PINK, rng, index=CJK_TC, drips=False), 10, 1.0)
    img = glitch(img, rng, 4, 18)
    return img, PINK


def w_state_restored(size, rng):
    """SIGNAL RESTORED: the State's calm card when it wins a screen back (red on cream, no cyan, no pink)."""
    W, H = size
    img = Image.new('RGBA', size, CREAM + (255,))
    img = over(img, rays(size, (W * 0.25, H * 0.5), 26, RED, 55))
    d = ImageDraw.Draw(img)
    eye(d, W * 0.25, H * 0.5, 380, 160, CREAM, RED_D, RED, INK, 10)
    d.rectangle([W * 0.5, H * 0.14, W - 50, H * 0.86], fill=RED)
    img = over(img, text_layer(size, 'SIGNAL', F_NARROW, (W * 0.52, H * 0.18, W - 70, H * 0.46), CREAM))
    img = over(img, text_layer(size, 'RESTORED', F_NARROW, (W * 0.52, H * 0.46, W - 70, H * 0.7), CREAM))
    img = over(img, text_layer(size, '訊號已恢復', F_CJK, (W * 0.54, H * 0.72, W - 80, H * 0.84), CREAM, index=CJK_TC))
    return img, RED


def v_state_restored(size, rng):
    """SIGNAL RESTORED, Vertical: the same State card stacked, full bleed so the glass is filled (GF-3)."""
    W, H = size
    img = Image.new('RGBA', size, CREAM + (255,))
    img = over(img, rays(size, (W * 0.5, H * 0.26), 26, RED, 55))
    d = ImageDraw.Draw(img)
    eye(d, W * 0.5, H * 0.26, W * 0.78, W * 0.34, CREAM, RED_D, RED, INK, 10)
    d.rectangle([40, H * 0.5, W - 40, H * 0.97], fill=RED)
    img = over(img, text_layer(size, 'SIGNAL', F_NARROW, (W * 0.1, H * 0.52, W * 0.9, H * 0.68), CREAM))
    img = over(img, text_layer(size, 'RESTORED', F_NARROW, (W * 0.08, H * 0.68, W * 0.92, H * 0.83), CREAM))
    img = over(img, text_layer(size, '訊號已恢復', F_CJK, (W * 0.12, H * 0.85, W * 0.88, H * 0.94), CREAM, index=CJK_TC))
    return img, RED


def s_state_restored(size, rng):
    """SIGNAL RESTORED, Square (GF-3)."""
    W, H = size
    img = Image.new('RGBA', size, CREAM + (255,))
    img = over(img, rays(size, (W * 0.5, H * 0.28), 26, RED, 55))
    d = ImageDraw.Draw(img)
    eye(d, W * 0.5, H * 0.26, W * 0.62, W * 0.26, CREAM, RED_D, RED, INK, 10)
    d.rectangle([40, H * 0.47, W - 40, H * 0.97], fill=RED)
    img = over(img, text_layer(size, 'SIGNAL', F_NARROW, (W * 0.1, H * 0.49, W * 0.9, H * 0.67), CREAM))
    img = over(img, text_layer(size, 'RESTORED', F_NARROW, (W * 0.08, H * 0.67, W * 0.92, H * 0.84), CREAM))
    img = over(img, text_layer(size, '訊號已恢復', F_CJK, (W * 0.12, H * 0.86, W * 0.88, H * 0.95), CREAM, index=CJK_TC))
    return img, RED


def v_krew_uplink(size, rng):
    """UPLINK HACKED, Vertical: the Wide face's mast and rings stacked over the two words (GF-7)."""
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    cx, base, top = W * 0.5, H * 0.46, H * 0.1
    d.polygon([(cx - 80, base), (cx + 80, base), (cx + 12, top), (cx - 12, top)], outline=CYAN + (255,), width=8)
    for k in range(6):
        y = base - k * (base - top) / 6
        hw = 80 - k * 11
        d.line([(cx - hw, y), (cx + hw - 10, y - (base - top) / 6)], fill=CYAN + (255,), width=5)
    d.ellipse([cx - 24, top - 46, cx + 24, top + 2], fill=PINK + (255,))
    for r in (110, 190, 270):
        d.arc([cx - r, top - r, cx + r, top + r], 200, 340, fill=PINK + (255,), width=10)
    img = glow(img, lay, 18, 1.0)
    img = glow(img, spray(size, 'UPLINK', F_KREW, (40, H * 0.5, W - 40, H * 0.67), PINK, rng), 16, 1.1)
    img = glow(img, spray(size, 'HACKED', F_KREW, (40, H * 0.68, W - 40, H * 0.85), CYAN, rng), 16, 1.1)
    img = glow(img, spray(size, '上行鏈路已破解', F_CJK, (60, H * 0.87, W - 60, H * 0.96), PINK, rng, index=CJK_TC, drips=False), 10, 1.0)
    img = glitch(img, rng, 4, 22)
    return img, PINK


ADS_R2 = [
    ('v-krew-food', 'Vertical', 'krew', v_krew_food, 'EAT REAL FOOD', '吃真正的食物'),
    ('w-state-restored', 'Wide', 'state', w_state_restored, 'SIGNAL RESTORED', '訊號已恢復'),
    ('v-state-restored', 'Vertical', 'state', v_state_restored, 'SIGNAL RESTORED', '訊號已恢復'),
    ('s-state-restored', 'Square', 'state', s_state_restored, 'SIGNAL RESTORED', '訊號已恢復'),
    ('v-krew-uplink', 'Vertical', 'krew', v_krew_uplink, 'UPLINK HACKED', '上行鏈路已破解'),
]


# ---------- r3 (2026-12-07): six more EAT REAL FOOD Krew faces; kr0 kept the r2 face and asked for more variety about eating real food ----------

def _path(d, pts, width, color):
    """A thick round-jointed line through pts."""
    d.line(pts, fill=color, width=width, joint='curve')
    r = width / 2
    for x, y in (pts[0], pts[-1]):
        d.ellipse([x - r, y - r, x + r, y + r], fill=color)


def w_krew_chew(size, rng):
    """CHEW SOMETHING THAT GREW, Wide: one whole apple (not a bite inside a plate), a leaf on a stem."""
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    cx, cy, r = W * 0.26, H * 0.56, 235
    d.ellipse([cx - r * 1.02, cy - r * 0.78, cx + r * 0.1, cy + r * 0.82], fill=CYAN + (255,))
    d.ellipse([cx - r * 0.1, cy - r * 0.78, cx + r * 1.02, cy + r * 0.82], fill=CYAN + (255,))
    d.ellipse([cx - r * 0.7, cy - r * 0.1, cx + r * 0.7, cy + r * 0.98], fill=CYAN + (255,))
    d.ellipse([cx - r * 0.2, cy - r * 0.85, cx + r * 0.2, cy - r * 0.5], fill=(6, 6, 10, 255))   # the top dip
    _path(d, [(cx, cy - r * 0.62), (cx + 18, cy - r * 1.05), (cx + 40, cy - r * 1.22)], 24, PINK + (255,))
    d.polygon([(cx + 36, cy - r * 1.14), (cx + 90, cy - r * 1.4), (cx + 190, cy - r * 1.4), (cx + 250, cy - r * 1.22), (cx + 190, cy - r * 1.02), (cx + 100, cy - r * 0.98)], fill=PINK + (255,))
    d.arc([cx - r * 0.8, cy - r * 0.45, cx - r * 0.35, cy + r * 0.3], 110, 200, fill=(255, 255, 255, 255), width=18)   # gloss
    img = glow(img, lay, 20, 1.0)
    img = glow(img, spray(size, 'CHEW SOMETHING', F_KREW, (W * 0.5, H * 0.14, W - 50, H * 0.36), PINK, rng), 14, 1.1)
    img = glow(img, spray(size, 'THAT GREW', F_KREW, (W * 0.5, H * 0.38, W - 50, H * 0.64), CYAN, rng), 16, 1.2)
    img = glow(img, spray(size, '嚼點長出來的東西', F_CJK, (W * 0.5, H * 0.72, W - 70, H * 0.88), PINK, rng, index=CJK_TC, drips=False), 10, 1.0)
    img = glitch(img, rng, 4, 18)
    return img, PINK


def v_krew_place(size, rng):
    """SET ONE MORE PLACE, Vertical: a steaming bowl and chopsticks at an empty chair."""
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    ty = H * 0.5
    d.rectangle([20, ty, W * 0.66, ty + 30], fill=CYAN + (255,))                      # the table edge
    d.rectangle([W * 0.1, ty + 30, W * 0.1 + 28, ty + 230], fill=CYAN + (255,))      # table leg
    # the empty chair, right
    cx = W * 0.84
    d.rectangle([cx - 60, ty - 330, cx - 32, ty + 230], fill=PINK + (255,))          # chair back post
    d.rectangle([cx - 60, ty - 330, cx + 30, ty - 302], fill=PINK + (255,))
    d.rectangle([cx - 60, ty - 130, cx + 30, ty - 102], fill=PINK + (255,))
    d.rectangle([cx - 60, ty + 20, cx + 50, ty + 48], fill=PINK + (255,))            # seat
    d.rectangle([cx + 22, ty + 48, cx + 50, ty + 230], fill=PINK + (255,))
    # the bowl on the table
    bx, by = W * 0.36, ty
    d.pieslice([bx - 200, by - 200, bx + 200, by + 200], 0, 180, fill=PINK + (255,))
    d.rectangle([bx - 200, by - 14, bx + 200, by], fill=PINK + (255,))
    d.rectangle([bx - 80, by + 18, bx + 80, by + 30], fill=PINK + (255,))
    for k in range(3):                                                                # steam
        x0 = bx - 100 + k * 100
        pts = [(x0 + 24 * math.sin(t / 26 + k), by - 50 - t) for t in range(0, 360, 6)]
        _path(d, pts, 20, CYAN + (255,))
    _path(d, [(bx + 30, by - 190), (bx + 190, by - 290)], 14, CYAN + (255,))          # chopsticks
    _path(d, [(bx + 66, by - 198), (bx + 224, by - 284)], 14, CYAN + (255,))
    img = glow(img, lay, 18, 1.0)
    img = glow(img, spray(size, 'SET ONE', F_KREW, (40, H * 0.66, W - 40, H * 0.78), PINK, rng), 14, 1.1)
    img = glow(img, spray(size, 'MORE PLACE', F_KREW, (40, H * 0.78, W - 40, H * 0.88), CYAN, rng), 16, 1.2)
    img = glow(img, spray(size, '多擺一副碗筷', F_CJK, (60, H * 0.9, W - 60, H * 0.97), PINK, rng, index=CJK_TC, drips=False), 10, 1.0)
    img = glitch(img, rng, 4, 18)
    return img, PINK


def w_krew_slurp(size, rng):
    """SLURP LOUD. STAY FREE., Wide: one long noodle across the whole screen, lifted by chopsticks."""
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    pts = []
    for i in range(0, 121):
        t = i / 120.0
        x = -20 + t * (W + 40)
        y = H * 0.27 + math.sin(t * 9.0) * H * 0.1 * (0.55 + 0.45 * t) + (1 - t) * H * 0.04
        pts.append((x, y))
    _path(d, pts, 34, CYAN + (255,))
    # pink chopsticks pinching it near the left
    _path(d, [(W * 0.11, H * 0.02), (W * 0.2, H * 0.4)], 20, PINK + (255,))
    _path(d, [(W * 0.15, H * 0.0), (W * 0.22, H * 0.4)], 20, PINK + (255,))
    img = glow(img, lay, 18, 1.0)
    img = glow(img, spray(size, 'SLURP LOUD.', F_KREW, (60, H * 0.48, W - 60, H * 0.68), PINK, rng), 14, 1.1)
    img = glow(img, spray(size, 'STAY FREE.', F_KREW, (60, H * 0.68, W - 60, H * 0.86), CYAN, rng), 16, 1.2)
    img = glow(img, spray(size, '大聲吸麵，保持自由', F_CJK, (W * 0.2, H * 0.88, W * 0.8, H * 0.98), PINK, rng, index=CJK_TC, drips=False), 10, 1.0)
    img = glitch(img, rng, 4, 20)
    return img, PINK


def w_krew_carrot(size, rng):
    """CARROTS ARE NOT A RUMOUR, Wide: one fat carrot laid across the screen, cyan leaves."""
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    y0, tip = H * 0.27, W * 0.94
    top = W * 0.3
    d.polygon([(top, y0 - 120), (tip, y0), (top, y0 + 120)], fill=PINK + (255,))
    d.ellipse([top - 40, y0 - 120, top + 40, y0 + 120], fill=PINK + (255,))
    for k, x in enumerate((0.4, 0.52, 0.64, 0.76)):
        xx = W * x; hh = 100 * (1 - (xx - top) / (tip - top))
        d.line([(xx, y0 - hh * 0.8), (xx + 26, y0 - hh * 0.8)], fill=(6, 6, 10, 255), width=9)
        d.line([(xx + 24, y0 + hh * 0.6), (xx + 50, y0 + hh * 0.6)], fill=(6, 6, 10, 255), width=9)
    for ang, ln in ((-28, 300), (0, 340), (28, 300), (-14, 280), (14, 280)):
        a = math.radians(180 + ang)
        ex, ey = top - 10 + math.cos(a) * ln, y0 + math.sin(a) * ln * 0.62
        d.polygon([(top, y0 - 26), (ex, ey - 24), (ex - 30, ey + 30), (top, y0 + 26)], fill=CYAN + (255,))
    img = glow(img, lay, 18, 1.0)
    img = glow(img, spray(size, 'CARROTS ARE', F_KREW, (60, H * 0.5, W - 60, H * 0.68), PINK, rng), 14, 1.1)
    img = glow(img, spray(size, 'NOT A RUMOUR', F_KREW, (60, H * 0.68, W - 60, H * 0.86), CYAN, rng), 16, 1.2)
    img = glow(img, spray(size, '紅蘿蔔不是謠言', F_CJK, (W * 0.2, H * 0.88, W * 0.8, H * 0.98), PINK, rng, index=CJK_TC, drips=False), 10, 1.0)
    img = glitch(img, rng, 4, 18)
    return img, PINK


def s_krew_water(size, rng):
    """WATER IT. HIDE IT. EAT IT., Square: a watering can over one sprout."""
    W, H = size
    img = krew_bg(size, rng)
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    # the can, upper left, tilted spout to the right
    bx, by = W * 0.14, H * 0.08
    d.rounded_rectangle([bx, by + 60, bx + 300, by + 280], radius=36, fill=PINK + (255,))
    _path(d, [(bx + 300, by + 230), (bx + 400, by + 200), (bx + 470, by + 150)], 30, PINK + (255,))
    d.polygon([(bx + 450, by + 110), (bx + 520, by + 170), (bx + 480, by + 200), (bx + 430, by + 150)], fill=PINK + (255,))   # the rose
    d.arc([bx - 40, by - 30, bx + 200, by + 160], 180, 360, fill=PINK + (255,), width=22)                                       # handle
    for k in range(7):                                                                                                           # the drops
        x = bx + 500 + k * 12 + (k % 3) * 8; y = by + 215 + k * 38
        d.ellipse([x - 9, y - 14, x + 9, y + 14], fill=CYAN + (255,))
    # the sprout in a small pot
    px, py = W * 0.74, H * 0.52
    d.polygon([(px - 100, py), (px + 100, py), (px + 70, py + 120), (px - 70, py + 120)], fill=CYAN + (255,))
    _path(d, [(px, py), (px + 6, py - 70), (px, py - 130)], 14, CYAN + (255,))
    d.ellipse([px - 90, py - 190, px - 4, py - 110], fill=PINK + (255,))
    d.ellipse([px + 4, py - 160, px + 96, py - 90], fill=PINK + (255,))
    img = glow(img, lay, 18, 1.0)
    img = glow(img, spray(size, 'WATER IT. HIDE IT.', F_KREW, (50, H * 0.7, W - 50, H * 0.83), PINK, rng), 14, 1.1)
    img = glow(img, spray(size, 'EAT IT.', F_KREW, (200, H * 0.82, W - 200, H * 0.92), CYAN, rng), 16, 1.2)
    img = glow(img, spray(size, '澆水，藏好，吃掉', F_CJK, (W * 0.2, H * 0.925, W * 0.8, H * 0.98), PINK, rng, index=CJK_TC, drips=False), 8, 1.0)
    img = glitch(img, rng, 3, 16)
    return img, PINK


def s_krew_smash(size, rng):
    """SMASH THE RATION PACK, Square: a pink fist cracking the defaced pack (the one on the EAT REAL FOOD face)."""
    W, H = size
    img = krew_bg(size, rng)
    pack = nutrient_pack(size, W / 2, H * 0.5, 400, 580, angle=8)
    a = np.asarray(pack, np.float32).copy()
    a[..., :3] = a[..., :3].mean(axis=2, keepdims=True) * 0.55
    img = over(img, Image.fromarray(np.uint8(a), 'RGBA'))
    lay = Image.new('RGBA', size, (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    # the fist, coming down from the top: a block with four knuckle bumps and a thumb
    fx, fy = W * 0.5, H * 0.04
    d.rounded_rectangle([fx - 170, fy, fx + 170, fy + 250], radius=50, fill=PINK + (255,))
    for k in range(4):
        x = fx - 130 + k * 87
        d.ellipse([x - 44, fy + 190, x + 44, fy + 290], fill=PINK + (255,))
    d.rounded_rectangle([fx - 210, fy + 60, fx - 120, fy + 200], radius=40, fill=PINK + (255,))
    for k in range(3):
        y = fy + 60 + k * 60
        d.line([(fx - 100, y), (fx + 150, y)], fill=(6, 6, 10, 255), width=7)
    # the cracks and shards
    for ang in (-80, -55, -30, 5, 30, 60, 85):
        a2 = math.radians(ang + 90)
        pts = [(fx, H * 0.46)]
        for j in range(1, 5):
            pts.append((fx + math.cos(a2) * 85 * j + rng.uniform(-18, 18), H * 0.46 + math.sin(a2) * 85 * j * 0.8 + rng.uniform(-18, 18)))
        d.line(pts, fill=CYAN + (255,), width=10)
    for k in range(10):
        x = fx + rng.uniform(-300, 300); y = H * 0.45 + rng.uniform(-120, 200); s = rng.uniform(14, 34)
        d.polygon([(x, y - s), (x + s, y + s * 0.6), (x - s * 0.8, y + s)], fill=CYAN + (255,))
    img = glow(img, lay, 18, 1.0)
    img = glow(img, spray(size, 'SMASH THE', F_KREW, (50, H * 0.74, W - 50, H * 0.86), PINK, rng), 14, 1.1)
    img = glow(img, spray(size, 'RATION PACK', F_KREW, (50, H * 0.86, W - 50, H * 0.96), CYAN, rng), 16, 1.2)
    img = glitch(img, rng, 3, 16)
    return img, PINK


ADS_R3 = [
    ('w-krew-chew', 'Wide', 'krew', w_krew_chew, 'CHEW SOMETHING THAT GREW', '嚼點長出來的東西'),
    ('v-krew-place', 'Vertical', 'krew', v_krew_place, 'SET ONE MORE PLACE', '多擺一副碗筷'),
    ('w-krew-slurp', 'Wide', 'krew', w_krew_slurp, 'SLURP LOUD. STAY FREE.', '大聲吸麵，保持自由'),
    ('w-krew-carrot', 'Wide', 'krew', w_krew_carrot, 'CARROTS ARE NOT A RUMOUR', '紅蘿蔔不是謠言'),
    ('s-krew-water', 'Square', 'krew', s_krew_water, 'WATER IT. HIDE IT. EAT IT.', '澆水，藏好，吃掉'),
    ('s-krew-smash', 'Square', 'krew', s_krew_smash, 'SMASH THE RATION PACK', '砸爛口糧包'),
]


# ---------- the set ----------

ADS = [
    # id, shape, family, fn, en, zh
    ('v-state-unity', 'Vertical', 'state', v_state_unity, 'UNITY IS MANDATORY', '團結是義務'),
    ('v-state-labor', 'Vertical', 'state', v_state_labor, 'LABOR IS GLORY', '勞動是光榮的'),
    ('v-state-loves', 'Vertical', 'state', v_state_loves, 'THE STATE LOVES YOU', '國家愛你'),
    ('v-state-queue', 'Vertical', 'state', v_state_queue, 'QUEUE CALMLY, LIVE LONGER', '排隊冷靜，活得更久'),
    ('v-mega-nutrient', 'Vertical', 'megacorp', v_mega_nutrient, 'NUTRIENT+ PURE NUTRITION. TOTAL VITALITY.', '純淨營養，全面活力'),
    ('v-mega-doctor', 'Vertical', 'megacorp', v_mega_doctor, 'CERTIFIED CARE.', '認證關懷'),
    ('v-mega-helper', 'Vertical', 'megacorp', v_mega_helper, 'EFFICIENT. SILENT. LOYAL.', '高效。安靜。忠誠。'),
    ('v-krew-notok', 'Vertical', 'krew', v_krew_notok, 'THINGS ARE NOT OK', '一切都不好'),
    ('w-state-hands', 'Wide', 'state', w_state_hands, 'MANY HANDS, ONE BUILD', '眾手共建'),
    ('w-state-smile', 'Wide', 'state', w_state_smile, 'SMILE, YOU ARE SAFE', '微笑，你很安全'),
    ('w-state-report', 'Wide', 'state', w_state_report, 'REPORT A NEIGHBOUR, EARN A HUG', '舉報鄰居，獲得擁抱'),
    ('w-mega-family', 'Wide', 'megacorp', w_mega_family, "YOUR FAMILY'S FUTURE SECURED.", '家人的未來有保障'),
    ('w-mega-pills', 'Wide', 'megacorp', w_mega_pills, 'EMOTION CONTROL.', '情緒控制'),
    ('w-krew-uplink', 'Wide', 'krew', w_krew_uplink, 'UPLINK HACKED', '上行鏈路已破解'),
    ('u-state-faces', 'UltraWide', 'state', u_state_faces, 'MANY FACES, ONE STATE', '萬人一心'),
    ('u-state-safety', 'UltraWide', 'state', u_state_safety, "SAFETY IS EVERYONE'S DUTY", '安全人人有責'),
    ('u-mega-nutrient', 'UltraWide', 'megacorp', u_mega_nutrient, 'NUTRIENT+ ALL YOU NEED', '你需要的一切'),
    ('u-mega-camera', 'UltraWide', 'megacorp', u_mega_camera, 'TOTAL VIGILANCE. ALWAYS HOME.', '全面警戒。永遠在家。'),
    ('s-state-tidy', 'Square', 'state', s_state_tidy, 'A TIDY STREET IS A HAPPY STREET', '整潔街道，快樂街道'),
    ('s-state-heart', 'Square', 'state', s_state_heart, 'ONE HEART, ONE MECHANISM', '一心一德'),
    ('s-mega-grin', 'Square', 'megacorp', s_mega_grin, 'CERTIFIED HAPPY.', '認證快樂'),
    ('s-krew-free', 'Square', 'krew', s_krew_free, 'BE FREE', '要自由'),
    ('l-state-eye', 'Logo', 'state', l_state_eye, '', '國家'),
    ('l-mega-nutrient', 'Logo', 'megacorp', l_mega_nutrient, 'NUTRIENT+', '營養'),
]


def build(only=None, ads=None, out=OUT, base=1070):
    os.makedirs(out, exist_ok=True)
    made = []
    for i, (aid, shape, fam, fn, en, zh) in enumerate(ads or ADS):
        if only and aid not in only:
            continue
        size = SIZES[shape]
        rng = np.random.default_rng(base + i)
        img, glow_c = fn(size, rng)
        holo = shape == 'Logo'
        img = screen_finish(img, scan=0 if holo else 3, vignette=0 if holo else 0.35, bloom=0 if holo else 0.3, transparent=holo)
        if not holo:
            img = img.convert('RGB')
        name = f'ASSET-107-{aid}.png'
        img.save(os.path.join(out, name), optimize=True)
        made.append(dict(file=name, shape=shape, family=fam, slogan_en=en, slogan_zh=zh, glow_color=hexc(glow_c), size=list(size)))
        print(name, size)
    return made


def contact(entries):
    """One contact sheet per run, grouped by shape, on night ink (holograms on a checker)."""
    rows = [['Vertical'], ['Wide'], ['UltraWide'], ['Square', 'Logo']]
    scale = 0.25
    pad = 16
    thumbs = {}
    for e in entries:
        im = Image.open(os.path.join(OUT, e['file'])).convert('RGBA')
        t = im.resize((int(im.width * scale), int(im.height * scale)), Image.LANCZOS)
        if e['shape'] == 'Logo':
            bg = Image.new('RGBA', t.size, (24, 26, 34, 255))
            cd = ImageDraw.Draw(bg)
            for y in range(0, t.height, 16):
                for x in range(0, t.width, 16):
                    if (x // 16 + y // 16) % 2:
                        cd.rectangle([x, y, x + 15, y + 15], fill=(34, 36, 46, 255))
            bg.alpha_composite(t)
            t = bg
        thumbs[e['file']] = t
    lines = []
    for shapes in rows:
        ts = [thumbs[e['file']] for e in entries if e['shape'] in shapes]
        if ts:
            lines.append(ts)
    width = max(sum(t.width for t in ts) + pad * (len(ts) + 1) for ts in lines)
    height = sum(max(t.height for t in ts) + pad for ts in lines) + pad
    sheet = Image.new('RGB', (width, height), INK)
    y = pad
    for ts in lines:
        x = pad
        for t in ts:
            sheet.paste(t.convert('RGB'), (x, y))
            x += t.width + pad
        y += max(t.height for t in ts) + pad
    p = os.path.join(OUT, 'ASSET-107-r1-contact.jpg')
    sheet.save(p, quality=88)
    return p


def to_unity(entries):
    for shape in SIZES:
        os.makedirs(os.path.join(UNITY, shape), exist_ok=True)
    out = []
    for e in entries:
        dst = os.path.join(UNITY, e['shape'], e['file'])
        shutil.copyfile(os.path.join(OUT, e['file']), dst)
        out.append(dict(file=f"{e['shape']}/{e['file']}", shape=e['shape'], family=e['family'], slogan_en=e['slogan_en'],
                        slogan_zh=e['slogan_zh'], glow_color=e['glow_color'], width=e['size'][0], height=e['size'][1],
                        transparent=e['shape'] == 'Logo'))
    meta = dict(asset='ASSET-107', status='review', spec='art/specs/ASSET-107-sailout-lore-ads.md',
                note='Drafts until kr0 marks them on the Review Desk. Slogans proposed (lore/propaganda.md); Chinese lines unchecked by a native reader. '
                     'Rebuild with python3 tools/sailout-ads/make_ads.py --unity.', ads=out)
    with open(os.path.join(UNITY, 'ads.json'), 'w', encoding='utf-8') as f:
        json.dump(meta, f, ensure_ascii=False, indent=2)
        f.write('\n')


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--unity', action='store_true')
    ap.add_argument('--only', nargs='*')
    ap.add_argument('--r2', action='store_true', help='build only the two r2 takeover faces to art/drafts/ASSET-107/r2/ (drafts, not canon)')
    ap.add_argument('--r3', action='store_true', help='build only the six r3 EAT REAL FOOD Krew faces to art/drafts/ASSET-107/r3/ (drafts, not canon), plus a contact sheet')
    a = ap.parse_args()
    if a.r3:
        made = build(None, ADS_R3, OUT_R3, 1270)
        sheet = Image.new('RGB', (1500, 830), INK)
        x = y = 12
        for e in made:
            t = Image.open(os.path.join(OUT_R3, e['file'])).convert('RGB'); t = t.resize((int(t.width * 0.3), int(t.height * 0.3)), Image.LANCZOS)
            if x + t.width > 1500 - 12: x = 12; y += 480
            sheet.paste(t, (x, y)); x += t.width + 12
        sheet.save(os.path.join(OUT_R3, 'ASSET-107-r3-contact.jpg'), quality=88)
        return
    if a.r2:
        build(None, ADS_R2, OUT_R2, 1170)
        return
    made = build(set(a.only) if a.only else None)
    if not a.only:
        print(contact(made))
        if a.unity:
            to_unity(made)
            print('unity:', UNITY)


if __name__ == '__main__':
    main()
