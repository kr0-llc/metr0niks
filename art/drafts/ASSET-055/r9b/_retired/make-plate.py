# ASSET-055 r9b: the empty underpass plate, built without AI from three pixel-aligned paintings of the same scene:
#   the canon panel (art/ui/canon/drop-splash-underpass-v1.jpeg) and the two ASSET-053 r5 pose variants (brace, stride),
#   which are edits of the canon with the Breaker in other places and no landing dust (phase correlation: 0 px shift).
# Inside the canon Breaker + dust region each pixel comes from brace where brace's Breaker is not, else from stride,
# else (the small hole where all three Breakers overlap) a harmonic fill from the real paint around it.
# Hand-drawn polygons (source px) mark the r5 Breakers, their foot splashes and their extra barriers (never copied:
# the canon's barrier count stays). usage: python3 make-plate.py -> plate-src.png (2752x1536) + plate-mask.png + game/underpass/plate.jpg
import json, numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
ROOT = '../../../../'
R = lambda p: np.asarray(Image.open(ROOT + p).convert('RGB')).astype(np.float32)
C = R('art/ui/canon/drop-splash-underpass-v1.jpeg'); B = R('art/drafts/ASSET-053/r5/ASSET-053-r5-underpass-brace.jpeg'); T = R('art/drafts/ASSET-053/r5/ASSET-053-r5-underpass-stride.jpeg')
H, W = C.shape[:2]
P = json.load(open('../r9/plate.json'))['underpass']; sx, sy, sw, sh = P['sourceRect']; k = sw / 1920
def poly(pts, grow=0):
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).polygon([tuple(p) for p in pts], fill=255)
    a = np.asarray(m) > 0
    return nd.binary_dilation(a, iterations=grow) if grow else a
BRACE = [(690,620),(760,600),(1000,610),(1130,580),(1180,535),(1290,500),(1300,465),(1360,460),(1380,490),(1500,490),(1510,460),(1580,460),(1600,500),(1700,540),(1770,600),(1760,650),(1990,720),(2190,1020),(2170,1050),(1960,900),(1800,860),(1760,900),(1790,980),(1810,1120),(1880,1220),(1900,1290),(1690,1300),(1690,1150),(1650,1030),(1570,1020),(1450,1030),(1340,1010),(1300,1060),(1290,1150),(1260,1300),(1030,1300),(1060,1220),(1110,1180),(1140,1040),(1160,990),(1200,930),(1230,880),(1170,820),(1130,790),(1000,810),(760,820),(690,790)]
BRACE_FX = [[(990,1130),(1100,1130),(1100,1280),(990,1280)], [(1830,1080),(1960,1080),(1960,1270),(1830,1270)], [(2200,1110),(2310,1110),(2310,1245),(2200,1245)]]   # foot splashes, extra barrier
STRIDE = [(1380,610),(1420,580),(1460,600),(1510,560),(1590,560),(1640,600),(1720,620),(1780,660),(1790,700),(1880,750),(2100,990),(2080,1015),(1900,900),(1830,880),(1840,1010),(1830,1070),(1800,1110),(1800,1190),(1700,1220),(1640,1150),(1600,1060),(1560,1100),(1560,1220),(1640,1290),(1640,1310),(1330,1310),(1330,1230),(1400,1180),(1410,1100),(1420,1040),(1380,1000),(1300,960),(1290,1100),(1230,1180),(1190,1160),(1200,1060),(1230,940),(1260,880),(1290,800),(1310,700),(1350,650)]
STRIDE_FX = [[(1300,1150),(1660,1150),(1660,1300),(1300,1300)], [(2030,1110),(2185,1110),(2185,1240),(2030,1240)]]
mB = poly(BRACE, 14); [mB.__ior__(poly(p, 6)) for p in BRACE_FX]
mT = poly(STRIDE, 14); [mT.__ior__(poly(p, 6)) for p in STRIDE_FX]
# canon region to replace: the r8 Breaker cutout and the r9 dust layer (both cut from this canon), grown, plus chips/jets that differ from both r5 images
A = np.zeros((H, W), np.float32)
def put(alpha, x, y):
    a = np.asarray(alpha.resize((round(alpha.width * k), round(alpha.height * k)), Image.BILINEAR)) / 255.
    X, Y = round(sx + x * k), round(sy + y * k); A[Y:Y + a.shape[0], X:X + a.shape[1]] = np.maximum(A[Y:Y + a.shape[0], X:X + a.shape[1]], a[:H - Y, :W - X])
put(Image.open('../r8/game/underpass/breaker.png').split()[3], 897, 390)
dj = json.load(open('../r9/game/underpass/dust.json')); da = Image.open('../r9/game/underpass/dust.png').split()[3]
A[round(sy + dj['y'] * k):round(sy + dj['y'] * k) + da.height, round(sx + dj['x'] * k):round(sx + dj['x'] * k) + da.width] = np.maximum(A[round(sy + dj['y'] * k):round(sy + dj['y'] * k) + da.height, round(sx + dj['x'] * k):round(sx + dj['x'] * k) + da.width], np.asarray(da) / 255.)
core = nd.binary_dilation(A > 0.08, iterations=6)
dd = lambda a, b: nd.uniform_filter(np.abs(a - b).mean(2), 9)
diff3 = (dd(C, B) > 24) & (dd(C, T) > 24) & nd.binary_dilation(core, iterations=60)
Rc = nd.binary_dilation(nd.binary_fill_holes(nd.binary_closing(core | diff3, iterations=4)), iterations=6)
Rc[int(sy + 950 * k):] = False      # never touch the dark band under the picture
useB = Rc & ~mB; useT = Rc & ~useB & ~mT; hole = Rc & ~useB & ~useT
# soft weights: brace / stride / canon, feathered 5 px at every seam
f = lambda m: nd.gaussian_filter(m.astype(np.float32), 3)
wB, wT = f(useB), f(useT)
wB = np.where(useB | (wB > 0) & ~mB, wB, 0); wT = np.where(useT | (wT > 0) & ~mT, wT, 0)
out = C.copy()
for X, w in ((B, wB), (T, wT)):
    w = w[..., None]; out = out * (1 - w) + X * w
# hole: harmonic fill (Jacobi) from the paint around it, then the canon's paper grain back on top
h = nd.binary_dilation(hole, iterations=2)
if h.any():
    ys, xs = np.nonzero(h); y0, y1, x0, x1 = ys.min() - 2, ys.max() + 3, xs.min() - 2, xs.max() + 3
    sub = out[y0:y1, x0:x1].copy(); m = h[y0:y1, x0:x1]
    sub[m] = sub[~m].mean(0)
    for it in range(4000):
        av = (np.roll(sub, 1, 0) + np.roll(sub, -1, 0) + np.roll(sub, 1, 1) + np.roll(sub, -1, 1)) / 4
        sub[m] = av[m]
    grain = B[y0:y1, x0:x1] - nd.gaussian_filter(B[y0:y1, x0:x1], (6, 6, 0))
    sub[m] += 0.6 * grain[m]
    out[y0:y1, x0:x1] = sub
Image.fromarray(out.clip(0, 255).astype(np.uint8)).save('plate-src.png', optimize=True)
v = (np.stack([useB, useT, hole], -1) * 255).astype(np.uint8); Image.fromarray(v).save('plate-mask.png', optimize=True)
Image.fromarray(out.clip(0, 255).astype(np.uint8)).resize((1920, 1080), Image.LANCZOS, box=(sx, sy, sx + sw, sy + sh)).save('game/underpass/plate.jpg', quality=95)
print('replaced', Rc.sum(), 'brace', useB.sum(), 'stride', useT.sum(), 'hole', hole.sum())
