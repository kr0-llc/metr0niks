# ASSET-055 r9b: the region of the canon underpass panel the empty plate replaces, and the Breaker cut at full resolution.
# Writes (all 2752x1536 source px of art/ui/canon/drop-splash-underpass-v1.jpeg):
#   plate-erase-mask.png   white = Breaker, its jets, the landing dust, splash and chips (grown 24 px): repaint this; black = keep the canon pixel for pixel
#   game/underpass/breaker.png  the Breaker cut from the canon at full res (RGB canon, alpha from the r8 cutout, upscaled and re-edged); rect in breaker.json (plate px)
import json, numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as nd
ROOT = '../../../../'
C = Image.open(ROOT + 'art/ui/canon/drop-splash-underpass-v1.jpeg').convert('RGB'); W, H = C.size
R = lambda im: np.asarray(im.convert('RGB')).astype(np.float32)
P = json.load(open('../r9/plate.json'))['underpass']; sx, sy, sw, sh = P['sourceRect']; k = sw / 1920
def place(alpha, x, y):
    A = np.zeros((H, W), np.float32)
    a = np.asarray(alpha.resize((round(alpha.width * k), round(alpha.height * k)), Image.BICUBIC)).astype(np.float32) / 255.
    X, Y = round(sx + x * k), round(sy + y * k); A[Y:Y + a.shape[0], X:X + a.shape[1]] = a[:H - Y, :W - X]
    return A, (X, Y, a.shape[1], a.shape[0])
bp = Image.open('../r8/game/underpass/breaker.png'); BA, (bx, by, bw, bh) = place(bp.split()[3], 897, 390)
dj = json.load(open('../r9/game/underpass/dust.json')); da = Image.open('../r9/game/underpass/dust.png').split()[3]
DA = np.zeros((H, W), np.float32); X, Y = round(sx + dj['x'] * k), round(sy + dj['y'] * k); DA[Y:Y + da.height, X:X + da.width] = np.asarray(da) / 255.
# chips, jets and splash that the dust layer missed: canon differs from both ASSET-053 r5 variants near the impact
Cc = R(C); dd = lambda b: nd.uniform_filter(np.abs(Cc - R(Image.open(ROOT + b))).mean(2), 9)
core = (BA > 0.08) | (DA > 0.08)
near = nd.binary_dilation(core, iterations=80)
extra = (dd('art/drafts/ASSET-053/r5/ASSET-053-r5-underpass-brace.jpeg') > 24) & (dd('art/drafts/ASSET-053/r5/ASSET-053-r5-underpass-stride.jpeg') > 24) & near
M = nd.binary_fill_holes(nd.binary_closing(core | extra, iterations=6))
M = nd.binary_dilation(M, iterations=24)
M[int(sy + 950 * k):] = False                        # the dark band under the picture stays canon
M[1060:, 2425:] = False                              # the right red barrier stays canon (the canon has three barriers; none may be added or lost)
Image.fromarray((M * 255).astype(np.uint8)).save('plate-erase-mask.png', optimize=True)
ys, xs = np.nonzero(M); print('mask', round(M.mean() * 100, 1), '% of the panel, bbox x', xs.min(), xs.max(), 'y', ys.min(), ys.max())
# full-res Breaker cutout
a = (BA * 255).astype(np.uint8)
spr = np.dstack([R(C).astype(np.uint8), a])[by:by + bh, bx:bx + bw]
Image.fromarray(spr, 'RGBA').save('game/underpass/breaker.png', optimize=True)
json.dump({'plate': {'x': (bx - sx) / k, 'y': (by - sy) / k, 'w': bw / k, 'h': bh / k}, 'source': {'x': bx, 'y': by, 'w': bw, 'h': bh}, 'footPoint': P['foot'], 'lensPoint': P['lens']}, open('game/underpass/breaker.json', 'w'), indent=1)
print('breaker', bw, bh)
