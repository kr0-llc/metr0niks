# ASSET-055 r9b: seam fix for the Scenario plate (coordinator's note: a faint lighter haze arch along the top of the edited area,
# left of the centre-right pillar). No repaint. The canon is kept pixel for pixel everywhere outside plate-erase-mask.png (the Breaker,
# jets, dust and chips grown 24 px), which pulls the seam in from the Scenario mask's wider edge. Inside, the fill's low-frequency tone
# is shifted by a membrane of (canon - fill) taken on that edge, so its brightness meets the canon's with no step; detail is the fill's own.
# Applied only inside the arch box (ARCH, feathered 48 px); everywhere else the Scenario plate is kept as delivered. Two canon debris chips
# left in mid-air right of the centre (CHIPS) are replaced by the same pixels of ASSET-053 r5 brace (a pixel-aligned edit of the canon, no chips there).
# usage: python3 tone-seam.py <scenario-plate.png> <out.png>
import sys, numpy as np
from PIL import Image
from scipy import ndimage as nd
C = np.asarray(Image.open('../../../ui/canon/drop-splash-underpass-v1.jpeg').convert('RGB')).astype(np.float32)
P = np.asarray(Image.open(sys.argv[1]).convert('RGB')).astype(np.float32)
M = np.asarray(Image.open('plate-erase-mask.png')) > 0
lp = lambda X, s=10: np.stack([nd.gaussian_filter(X[..., i], s) for i in range(3)], -1)
O = lp(C) - lp(P)                                    # tone offset; valid outside M (the canon is background there)
f = 8; Os = O[::f, ::f].copy(); Ms = nd.binary_erosion(M[::f, ::f], iterations=1)   # membrane on a 1/8 grid, fixed on the ring just outside M
Os[Ms] = 0
for _ in range(2500):
    av = (np.roll(Os, 1, 0) + np.roll(Os, -1, 0) + np.roll(Os, 1, 1) + np.roll(Os, -1, 1)) / 4; Os[Ms] = av[Ms]
Of = np.stack([nd.zoom(Os[..., i], f, order=1)[:C.shape[0], :C.shape[1]] for i in range(3)], -1)
d = nd.distance_transform_edt(M); fade = np.clip(1 - d / 220, 0, 1)[..., None]   # the shift dies out 220 px inside
inside = P + Of * fade
w = nd.gaussian_filter(M.astype(np.float32), 6); w = np.where(M, np.maximum(w, 0.5), w)[..., None]
w = np.clip((w - 0.0) / 1.0, 0, 1)
out = C * (1 - w) + inside * w
ARCH = (860, 500, 1340, 980); CHIPS = [(2078, 742, 2128, 812)]
def boxw(b, feather):
    m = np.zeros(C.shape[:2], np.float32); m[b[1]:b[3], b[0]:b[2]] = 1
    return nd.gaussian_filter(m, feather)[..., None]
wa = boxw((ARCH[0] + 48, ARCH[1] + 48, ARCH[2] - 48, ARCH[3] - 48), 24)
out = P * (1 - wa) + out * wa
Bimg = np.asarray(Image.open('../../ASSET-053/r5/ASSET-053-r5-underpass-brace.jpeg').convert('RGB')).astype(np.float32)
for b in CHIPS:
    wc = boxw(b, 6); out = out * (1 - wc) + Bimg * wc
Image.fromarray(out.clip(0, 255).astype(np.uint8)).save(sys.argv[2], optimize=True)
print('changed vs the Scenario plate: px', int((np.abs(out - P).max(2) > 2).sum()), 'max', int(np.abs(out - P).max()))
