# ASSET-055 r11 (r9b generalised to a scene: python3 make-mask.py <smelter-row|freight-yard>): the region of the canon underpass panel the empty plate replaces, and the Breaker cut at full resolution.
# Writes (all 2752x1536 source px of art/ui/canon/drop-splash-{S}-v1.jpeg):
#   plate-erase-mask.png   white = Breaker, its jets, the landing dust, splash and chips (grown 24 px): repaint this; black = keep the canon pixel for pixel
#   game/underpass/breaker.png  the Breaker cut from the canon at full res (RGB canon, alpha from the r8 cutout, upscaled and re-edged); rect in breaker.json (plate px)
import sys, json, numpy as np
S = sys.argv[1]; import os; os.makedirs(f'game/{S}', exist_ok=True)
from PIL import Image, ImageFilter
from scipy import ndimage as nd
ROOT = '../../../../'
C = Image.open(ROOT + f'art/ui/canon/drop-splash-{S}-v1.jpeg').convert('RGB'); W, H = C.size
R = lambda im: np.asarray(im.convert('RGB')).astype(np.float32)
P = json.load(open('plate.json'))[S]; sx, sy, sw, sh = P['sourceRect']; k = sw / 1920
def place(alpha, x, y):
    A = np.zeros((H, W), np.float32)
    a = np.asarray(alpha.resize((round(alpha.width * k), round(alpha.height * k)), Image.BICUBIC)).astype(np.float32) / 255.
    X, Y = round(sx + x * k), round(sy + y * k); A[Y:Y + a.shape[0], X:X + a.shape[1]] = a[:H - Y, :W - X]
    return A, (X, Y, a.shape[1], a.shape[0])
bp = Image.open(f'../r8/game/{S}/breaker.png'); BA, (bx, by, bw, bh) = place(bp.split()[3], P['breakerPng']['x'], P['breakerPng']['y'])
dj = json.load(open(f'../r8/game/{S}/dust.json')); da = Image.open(f'../r8/game/{S}/dust.png').split()[3]
DA = np.zeros((H, W), np.float32); X, Y = round(sx + dj['x'] * k), round(sy + dj['y'] * k); DA[Y:Y + da.height, X:X + da.width] = np.asarray(da) / 255.
# chips, jets and splash that the dust layer missed: canon differs from both ASSET-053 r5 variants near the impact
VAR = {'smelter-row': ['smelter-row-brace', 'smelter-row-stride'], 'freight-yard': ['freight-yard-raise', 'freight-yard-stride']}[S]
Cc = R(C); dd = lambda b: nd.uniform_filter(np.abs(Cc - R(Image.open(ROOT + b))).mean(2), 9)
EXCL = {'smelter-row': [(0, 0, 1180, 1160)], 'freight-yard': [(0, 0, 1330, 1120)]}[S]   # building and street furniture the r8 plate patch also changed; they stay canon
for x0, y0, x1, y1 in EXCL: DA[y0:y1, x0:x1] = 0
core = (BA > 0.08) | (DA > 0.08)
near = nd.binary_dilation(core, iterations=25)
extra = (dd(f'art/drafts/ASSET-053/r5/ASSET-053-r5-{VAR[0]}.jpeg') > 24) & (dd(f'art/drafts/ASSET-053/r5/ASSET-053-r5-{VAR[1]}.jpeg') > 24) & near
for x0, y0, x1, y1 in EXCL: extra[y0:y1, x0:x1] = False
BOXES = {'smelter-row': [(1300, 860, 1500, 1080), (980, 1180, 1620, 1320), (2150, 1030, 2420, 1260), (1790, 1240, 2000, 1320), (1300, 720, 1400, 790), (1100, 1040, 1180, 1110)],
         'freight-yard': [(1220, 860, 1440, 1000), (1060, 1180, 1480, 1290), (2100, 860, 2400, 1250), (1950, 1190, 2400, 1290), (1180, 1000, 1340, 1110)]}[S]   # dust, chips and splash the r8 dust layer did not reach
core2 = np.zeros_like(core)
for x0, y0, x1, y1 in BOXES: core2[y0:y1, x0:x1] = True
M = nd.binary_fill_holes(nd.binary_closing(core | extra | core2, iterations=6))
M = nd.binary_dilation(M, iterations=24)
M[int(sy + P['pictureBottom'] * k):] = False                        # the dark band under the picture stays canon
Image.fromarray((M * 255).astype(np.uint8)).save(f'game/{S}/plate-erase-mask.png', optimize=True)
ys, xs = np.nonzero(M); print('mask', round(M.mean() * 100, 1), '% of the panel, bbox x', xs.min(), xs.max(), 'y', ys.min(), ys.max())
# full-res Breaker cutout
a = (BA * 255).astype(np.uint8)
spr = np.dstack([R(C).astype(np.uint8), a])[by:by + bh, bx:bx + bw]
Image.fromarray(spr, 'RGBA').save(f'game/{S}/breaker.png', optimize=True)
json.dump({'plate': {'x': (bx - sx) / k, 'y': (by - sy) / k, 'w': bw / k, 'h': bh / k}, 'source': {'x': bx, 'y': by, 'w': bw, 'h': bh}, 'footPoint': P['foot'], 'lensPoint': P['lens']}, open(f'game/{S}/breaker.json', 'w'), indent=1)
print('breaker', bw, bh)
