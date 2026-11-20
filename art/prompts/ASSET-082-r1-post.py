"""ASSET-082 r1 post: paint out stray or garbled text, redraw labels in Bangers, upscale to 1920x1080.
Usage: python3 post.py <raw_dir> <out_dir> <font_dir>"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

RAW, OUT, FONTS = sys.argv[1:4]
S = 1920 / 1376
INK = (22, 20, 28); CREAM = (244, 236, 220); PINK = (255, 79, 154); CYAN = (56, 225, 255)

def font(px): return ImageFont.truetype(f"{FONTS}/Bangers-Regular.ttf", int(px))

def inpaint(im, box, iters=400):
    """Diffusion fill of a box from its border (no OpenCV here)."""
    a = np.asarray(im).astype(np.float32).copy()
    x0, y0, x1, y1 = box; p = 3
    X0, Y0, X1, Y1 = max(x0-p, 0), max(y0-p, 0), min(x1+p, a.shape[1]), min(y1+p, a.shape[0])
    reg = a[Y0:Y1, X0:X1].copy()
    m = np.zeros(reg.shape[:2], bool); m[y0-Y0:y1-Y0, x0-X0:x1-X0] = True
    reg[m] = reg[~m].mean(axis=0)
    for _ in range(iters):
        s = (np.roll(reg, 1, 0) + np.roll(reg, -1, 0) + np.roll(reg, 1, 1) + np.roll(reg, -1, 1)) / 4
        reg[m] = s[m]
    rng = np.random.default_rng(1)
    reg[m] += rng.normal(0, 2.5, reg[m].shape)
    a[Y0:Y1, X0:X1] = reg
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))

def flat(im, box):
    """Fill a box on a flat panel with the box's median colour."""
    a = np.asarray(im).copy(); x0, y0, x1, y1 = box
    a[y0:y1, x0:x1] = np.median(a[y0:y1, x0:x1].reshape(-1, 3), axis=0)
    return Image.fromarray(a)

def red_to_pink(im, box):
    a = np.asarray(im).astype(np.int32).copy(); x0, y0, x1, y1 = box
    r = a[y0:y1, x0:x1]
    m = (r[..., 0] > 150) & (r[..., 1] < 110) & (r[..., 2] < 120) & (r[..., 0] - r[..., 2] > 70)
    k = (r[..., 0] / 255.0)[..., None]
    r[m] = (np.array(PINK)[None, :] * k[m]).astype(np.int32)
    a[y0:y1, x0:x1] = r
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))

def text(d, xy, s, px, fill=INK, anchor="lm", stroke=0, sfill=INK):
    d.text((xy[0]*S, xy[1]*S), s, font=font(px), fill=fill, anchor=anchor, stroke_width=stroke, stroke_fill=sfill)

def up(im): return im.resize((1920, 1080), Image.LANCZOS)

def save(im, name): im.convert("RGB").save(f"{OUT}/ASSET-082-r1-{name}.jpg", quality=92)

def load(n): return Image.open(f"{RAW}/{n}.png").convert("RGB")

# ---------- A1 ----------
im = load("A1")
for b in [(522, 160, 576, 183), (535, 16, 564, 31)]: im = inpaint(im, b)
im = inpaint(im, (0, 752, 210, 768), 200)
im = flat(im, (515, 668, 600, 688)); im = flat(im, (640, 651, 735, 663)); im = flat(im, (780, 667, 858, 679))
im = flat(im, (503, 697, 556, 716)); im = flat(im, (758, 690, 818, 712))
im = up(im); d = ImageDraw.Draw(im)
text(d, (506, 707), "MINIGUN", 30)
text(d, (762, 701), "RAIL RIFLE", 28, fill=CREAM)
save(im, "A1")

# ---------- A2 ----------
im = load("A2")
im = flat(im, (66, 28, 202, 58))
im = inpaint(im, (264, 438, 354, 494), 500)
for b in [(470, 590, 521, 604), (472, 672, 590, 686), (625, 669, 750, 684), (785, 672, 905, 686),
          (467, 701, 516, 717), (620, 700, 674, 716), (780, 700, 840, 717), (792, 590, 826, 604)]:
    im = flat(im, b)
im = up(im); d = ImageDraw.Draw(im)
text(d, (308, 452), "ARM L", 34, fill=CREAM, anchor="mm", stroke=3)
text(d, (468, 709), "MINIGUN", 30); text(d, (621, 709), "SHOTGUN", 30); text(d, (782, 709), "RAIL RIFLE", 30)
text(d, (809, 597), "EPIC", 22, fill=CREAM, anchor="mm")
save(im, "A2")

# ---------- B1 ----------
im = load("B1")
for b in [(593, 213, 642, 262), (890, 158, 931, 205), (931, 158, 953, 179), (1026, 176, 1100, 197), (538, 287, 642, 318), (538, 348, 588, 388), (583, 389, 632, 407)]:
    im = inpaint(im, b, 500)
def b1_labels(big):
    dd = ImageDraw.Draw(big)
    text(dd, (1063, 187), "BREAKER", 27, fill=(150, 236, 240), anchor="mm")
    return big
b1 = im.copy()
save(b1_labels(up(im)), "B1")

# ---------- B2: B1 plus the two polaroid insets from the B2 generation (its mech was off-model) ----------
src = load("B2")
src = flat(src, (1236, 559, 1276, 576)); src = flat(src, (1288, 213, 1334, 234))                     # scrawl on Dao's poster
p1 = src.crop((1150, 70, 1335, 228)); p2 = src.crop((1198, 525, 1376, 712))
im = b1_labels(up(b1)); d = ImageDraw.Draw(im)
def inset(img, x, y, h, cap):
    w = int(img.width * h / img.height); img = img.resize((w, h), Image.LANCZOS)
    d.rectangle((x-6, y-6, x+w+6, y+h+40), fill=INK)
    im.paste(img, (x, y))
    d.text((x + w/2, y + h + 18), cap, font=font(26), fill=CREAM, anchor="mm")
inset(p1, 24, 20, 170, "POWERS · DZ33")
inset(p2, 24 + int(185*170/158) + 26, 20, 170, "NEXT RAID · DAO")
save(im, "B2")

# ---------- C1 ----------
im = load("C1")
im = red_to_pink(im, (1080, 180, 1320, 612))
im = inpaint(im, (1143, 2, 1342, 33), 500)
im = up(im); d = ImageDraw.Draw(im)
d.rounded_rectangle((1081*S, 325*S, 1317*S, 464*S), radius=10, outline=PINK, width=6)
save(im, "C1")

# ---------- C2 ----------
im = load("C2")
im = inpaint(im, (0, 58, 64, 234), 700); im = inpaint(im, (0, 522, 64, 642), 700)
for b in [(1074, 134, 1170, 161), (1074, 161, 1127, 179), (1074, 258, 1217, 281), (1074, 306, 1232, 347)]:
    im = flat(im, b)
im = red_to_pink(im, (1160, 215, 1295, 632))
im = up(im); d = ImageDraw.Draw(im)
text(d, (1076, 148), "MINIGUN", 34)
text(d, (1216, 270), "HEAT", 22, anchor="rm")
text(d, (1076, 322), "SHOTGUN", 34)
save(im, "C2")
print("done")
