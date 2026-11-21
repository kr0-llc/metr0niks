"""ASSET-082 r1 critic fixes on A1, B1, C1 (PIL, 0 CU).
Usage: python3 fix.py <repo>"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps, ImageFilter

REPO = sys.argv[1]
R = f"{REPO}/art/drafts/ASSET-082/r1"
FONT = f"{REPO}/unity/Assets/Hardlight/Resources/Fonts/Bangers-Regular.ttf"
INK = (22, 20, 28); CREAM = (244, 236, 220); PINK = (255, 79, 154)
RED = (224, 40, 60); GUN = (59, 64, 72); HAZ = (246, 200, 40)
def font(px): return ImageFont.truetype(FONT, int(px))

def inpaint(im, box, iters=900):
    a = np.asarray(im).astype(np.float32).copy()
    x0, y0, x1, y1 = box; p = 3
    X0, Y0, X1, Y1 = x0-p, y0-p, x1+p, y1+p
    reg = a[Y0:Y1, X0:X1].copy()
    m = np.zeros(reg.shape[:2], bool); m[p:-p, p:-p] = True
    reg[m] = reg[~m].mean(axis=0)
    for _ in range(iters):
        s = (np.roll(reg, 1, 0) + np.roll(reg, -1, 0) + np.roll(reg, 1, 1) + np.roll(reg, -1, 1)) / 4
        reg[m] = s[m]
    reg[m] += np.random.default_rng(2).normal(0, 2.5, reg[m].shape)
    a[Y0:Y1, X0:X1] = reg
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))

def median(im, box):
    a = np.asarray(im.crop(box)).reshape(-1, 3)
    return tuple(int(v) for v in np.median(a, axis=0))

def hatch(d, box, col, step=9, w=2):
    """Diagonal hatching clipped to box (draws on d's image)."""
    x0, y0, x1, y1 = box; W, H = x1-x0, y1-y0
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ld = ImageDraw.Draw(lay)
    c = col if len(col) == 4 else col + (255,)
    for k in range(-H, W, step): ld.line([(k, H), (k+H, 0)], fill=c, width=w)
    d._image.paste(lay, (x0, y0), lay)

# ---- canon Longshot, front pose, with a filled mask ----
src = Image.open(f"{REPO}/art/characters/longshot/canon/turnaround-v1.jpg").convert("RGB").crop((72, 60, 690, 950))
a = np.asarray(src).astype(int)
d = np.abs(a - np.array([244, 236, 220])).sum(2); sat = a.max(2) - a.min(2)
m = (d > 70) & ~((sat < 40) & (a.max(2) > 120))
m[:330, 525:] = False; m[:, 605:] = False
mi = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5))
mi = ImageOps.expand(mi, 2, 0); ImageDraw.floodfill(mi, (0, 0), 128)
mm = np.asarray(mi)[2:-2, 2:-2] != 128
MASK = Image.fromarray((mm * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))
bb = MASK.getbbox(); LS = src.crop(bb); MASK = MASK.crop(bb)

def longshot(h, mode):
    w = int(LS.width * h / LS.height)
    art = LS.resize((w, h), Image.LANCZOS); mk = MASK.resize((w, h), Image.LANCZOS)
    if mode == "grey":      # greyed drawing for a not-yet-available card
        g = ImageOps.grayscale(art).point(lambda v: int(40 + v * 0.42))
        return Image.merge("RGB", (g, g, g)), mk
    col = Image.new("RGB", (w, h), mode)  # flat stencil colour
    return col, mk

# ================= A1 =================
im = Image.open(f"{R}/prefix/ASSET-082-r1-A1.jpg").convert("RGB"); dr = ImageDraw.Draw(im)
box = (260, 99, 431, 277)                       # art window of the LONGSHOT card
dr.rectangle(box, fill=(176, 176, 182)); hatch(dr, box, (150, 150, 158), 10, 2)
art, mk = longshot(box[3] - box[1] - 8, "grey")
im.paste(art, ((box[0] + box[2] - art.width) // 2, box[1] + 4), mk)
stamp = Image.new("RGBA", (190, 46), (0, 0, 0, 0)); sd = ImageDraw.Draw(stamp)
sd.rounded_rectangle((2, 2, 187, 43), 18, fill=CREAM, outline=INK, width=4)
sd.text((95, 23), "NOT YET AVAILABLE", font=font(24), fill=INK, anchor="mm")
stamp = stamp.rotate(14, expand=True, resample=Image.BICUBIC)
im.paste(stamp, (box[0] + (box[2]-box[0]-stamp.width)//2, 160), stamp)
im.save(f"{R}/ASSET-082-r1-A1.jpg", quality=92)

# ================= B1 =================
im = Image.open(f"{R}/prefix/ASSET-082-r1-B1.jpg").convert("RGB")
im = inpaint(im, (1274, 292, 1396, 450))                       # extra unlabelled frame silhouette
pbox = (1648, 268, 1808, 452)                                   # Longshot poster under its label
im = inpaint(im, pbox)
art, mk = longshot(pbox[3] - pbox[1] - 10, (150, 128, 104))     # muted sand stencil, canon shape
mk = mk.point(lambda v: int(v * 0.85))
im.paste(art, ((pbox[0] + pbox[2] - art.width) // 2, pbox[1] + 6), mk)
def tape(cx, cy, L, ang):
    t = Image.new("RGBA", (L, 26), (0, 0, 0, 0)); td = ImageDraw.Draw(t)
    td.rectangle((0, 0, L-1, 25), fill=HAZ, outline=INK, width=2)
    for x in range(-26, L, 26): td.polygon([(x, 25), (x+13, 25), (x+26, 0), (x+13, 0)], fill=INK)
    t = t.rotate(ang, expand=True, resample=Image.BICUBIC)
    im.paste(t, (cx - t.width//2, cy - t.height//2), t)
cx, cy = (pbox[0]+pbox[2])//2, (pbox[1]+pbox[3])//2 - 6
tape(cx, cy, 230, 42); tape(cx, cy, 230, -42)
st = Image.new("RGBA", (112, 62), (0, 0, 0, 0)); sd = ImageDraw.Draw(st)
sd.rectangle((1, 1, 110, 60), fill=CREAM, outline=INK, width=3)
sd.text((56, 19), "NOT YET", font=font(23), fill=INK, anchor="mm"); sd.text((56, 43), "AVAILABLE", font=font(23), fill=INK, anchor="mm")
st = st.rotate(-14, expand=True, resample=Image.BICUBIC)
im.paste(st, (cx - st.width//2 + 40, cy + 40), st)
im.save(f"{R}/ASSET-082-r1-B1.jpg", quality=92)

# ================= C1 =================
im = Image.open(f"{R}/prefix/ASSET-082-r1-C1.jpg").convert("RGB")
ebox = (905, 4, 1016, 76)
im = inpaint(im, ebox)
dr = ImageDraw.Draw(im); cx, cy = 960, 40
dr.ellipse((cx-30, cy-30, cx+30, cy+30), fill=GUN, outline=INK, width=3)
dr.ellipse((cx-22, cy-22, cx+22, cy+22), outline=RED, width=5)       # State lens mark
dr.ellipse((cx-8, cy-8, cx+8, cy+8), fill=RED)
dr.line([(cx-30, cy), (cx-22, cy)], fill=RED, width=4); dr.line([(cx+22, cy), (cx+30, cy)], fill=RED, width=4)
spray = Image.new("RGBA", im.size, (0, 0, 0, 0)); sp = ImageDraw.Draw(spray)
rng = np.random.default_rng(5)
for _ in range(260):                                              # crew pink spray over the State mark
    x, y = rng.normal(cx, 22), rng.normal(cy + 2, 14)
    r = rng.uniform(0.8, 2.4); sp.ellipse((x-r, y-r, x+r, y+r), fill=PINK + (int(rng.uniform(50, 120)),))
sp.line([(cx-34, cy+18), (cx+34, cy-16)], fill=PINK + (200,), width=4)
im = Image.alpha_composite(im.convert("RGBA"), spray).convert("RGB")
# LONGSHOT row: grey it and hatch it, keep the red State padlock
row = (152, 382, 420, 470)
a = np.asarray(im).astype(np.float32).copy(); x0, y0, x1, y1 = row
g = a[y0:y1, x0:x1].mean(2, keepdims=True); a[y0:y1, x0:x1] = g * 0.75 + 20
im = Image.fromarray(a.astype(np.uint8))
ov = Image.new("RGBA", im.size, (0, 0, 0, 0)); od = ImageDraw.Draw(ov)
hatch(od, (62, 378, 422, 474), (150, 150, 160, 110), 10, 2)
od.rectangle((62, 378, 150, 474), fill=(0, 0, 0, 0))
im = Image.alpha_composite(im.convert("RGBA"), ov).convert("RGB")
im.save(f"{R}/ASSET-082-r1-C1.jpg", quality=92)
print("fixed")
