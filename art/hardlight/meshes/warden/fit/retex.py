# ASSET-068 fix round a1 (critic 2026-11-17, actions 2, 3 and 6): local 0 CU texture edits. Meshes and UVs stay.
#   python retex.py hull IN OUT        paint out the invented back vent (dark toothed hole with red glyphs) to the plain
#                                      red of the back panel, and darken plus soften the grey belly and stubs
#   python retex.py metal PART IN OUT  remap the part's non-red metal to canon's warm gunmetal (red kept)
# Canon colours (turnaround-v1, sampled 13 px windows): leg struts lit (125,116,102), shade (69,64,59); claw arm
# (96,89,81); pincers pale (165,152,130); belly (61,50,44). The tint is their mean hue, warm brown-grey.
import sys, numpy as np, trimesh
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, __file__.rsplit('/', 1)[0])
TINT = np.array([1.07, 1.00, 0.90])            # warm gunmetal, luminance ~1
TARGET = {'upper-leg': 92, 'lower-leg': 98, 'claw-arm': 82, 'claw-palm': 88, 'pincer': 148}   # mean luminance
def lum(a): return a @ np.array([0.299, 0.587, 0.114])
def redness(a): return a[..., 0] - np.maximum(a[..., 1], a[..., 2])
def keep_w(a):  # 1 = keep (red paint, hazard yellow), 0 = metal
    r = np.clip((redness(a) - 25) / 40, 0, 1)
    y = np.clip((np.minimum(a[..., 0], a[..., 1]) - a[..., 2] - 40) / 30, 0, 1)
    return np.maximum(r, y)
def to_metal(a, mask, target, tint=TINT):
    L = lum(a); mean = L[mask & (keep_w(a) < 0.5)].mean()
    out = np.clip((L * target / mean)[..., None] * tint / lum(tint), 0, 255)
    w = keep_w(a)[..., None]; res = w * a + (1 - w) * out
    return np.where(mask[..., None], res, a)
def load(p):
    m = trimesh.load(p, force='scene').to_geometry(); return m, np.asarray(m.visual.material.baseColorTexture.convert('RGB')).astype(float)
def save(m, a, p):
    m.visual.material.baseColorTexture = Image.fromarray(a.clip(0, 255).astype(np.uint8)); m.export(p)
def uvmask(m, faces, shape, grow=2):
    H, W = shape[:2]; im = Image.new('L', (W, H), 0); d = ImageDraw.Draw(im); UV = np.asarray(m.visual.uv)
    for f in faces: d.polygon([(u * W, (1 - v) * H) for u, v in UV[m.faces[f]]], fill=255)
    if grow: im = im.filter(ImageFilter.MaxFilter(2 * grow + 1))
    return np.asarray(im) > 0
if sys.argv[1] == 'hull':
    import scene_render as sr
    from faceid import faceid
    from scipy.spatial import ConvexHull
    m, a = load(sys.argv[2]); V, F = np.asarray(m.vertices), np.asarray(m.faces); c = V[F].mean(1)
    # 1. back vent: look at the back (yaw 180, level), take the dark hole's convex outline, keep the faces inside it
    #    (seen, or with their centre inside it and behind z -0.12: the hole's hidden walls). Faces further forward are
    #    the front mouth seen through the hole and stay.
    px, C, half = 800, np.array([0, 0.25, 0]), 0.3
    im, _ = sr.render(sr.load_scene(sys.argv[2]), 180, 0, px, C, half); fid = faceid(V, F, 180, 0, px, C, half)
    L = im[..., :3].astype(float).mean(2); ys, xs = np.mgrid[0:px, 0:px]
    dark = (L < 80) & (xs > 270) & (xs < 535) & (ys > 420) & (ys < 600)
    pts = np.c_[xs[dark], ys[dark]]; poly = pts[ConvexHull(pts).vertices]
    mk = Image.new('L', (px, px), 0); ImageDraw.Draw(mk).polygon([tuple(map(int, p)) for p in poly], fill=255)
    mg = np.asarray(mk.filter(ImageFilter.MaxFilter(9))) > 0; me = np.asarray(mk.filter(ImageFilter.MinFilter(7))) > 0
    s = px / (2 * half); X = np.clip(((-c[:, 0]) * s + px / 2).astype(int), 0, px - 1); Y = np.clip((px / 2 - (c[:, 1] - C[1]) * s).astype(int), 0, px - 1)
    cin = np.bincount(fid[mg & (fid >= 0)], minlength=len(F)); call = np.bincount(fid[fid >= 0], minlength=len(F))
    vent = ((me[Y, X]) | ((call > 0) & (cin / np.maximum(call, 1) > 0.6))) & (c[:, 2] < -0.12)
    # panel red = median texel of the red back-panel faces around it
    UV = np.asarray(m.visual.uv); H, W = a.shape[:2]
    def tx(f): u, v = UV[F[f]].mean(0); return a[int((1 - v) * (H - 1)), int(u * (W - 1))]
    near = (c[:, 2] < -0.2) & (np.abs(c[:, 0]) < 0.2) & (c[:, 1] > 0.08) & (c[:, 1] < 0.32) & ~vent
    cols = np.array([tx(f) for f in np.nonzero(near)[0]]); red = np.median(cols[redness(cols) > 60], 0)
    vm = uvmask(m, np.nonzero(vent)[0], a.shape, grow=2)
    rng = np.random.default_rng(68); noise = np.asarray(Image.fromarray((rng.random((H, W)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3))).astype(float) / 255
    recess = red * 0.86 * (0.94 + 0.12 * noise)[..., None]          # plain red, a shade darker in the recess
    a = np.where(vm[..., None], recess, a)
    print('vent faces', int(vent.sum()), 'panel red', red.round(0).tolist(), 'texels', int(vm.sum()))
    # 2. belly and stubs (critic item 8): faces below the hazard band, minus the front mouth (teeth) and the vent
    belly = (c[:, 1] < 0.14) & ~vent
    bm = uvmask(m, np.nonzero(belly)[0], a.shape, grow=1) & ~vm
    front = uvmask(m, np.nonzero(belly & (c[:, 2] > 0.18) & (c[:, 1] > 0.05))[0], a.shape, grow=1)
    bm &= ~(front & (lum(a) > 165))                                  # the front teeth stay white
    dk = to_metal(a, bm, 62, np.array([1.14, 0.98, 0.84]))
    soft = np.asarray(Image.fromarray(dk.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.6))).astype(float)
    a = np.where(bm[..., None], soft, a)
    print('belly faces', int(belly.sum()), 'texels', int(bm.sum()))
    save(m, a, sys.argv[3])
elif sys.argv[1] == 'metal':
    part, src, dst = sys.argv[2:5]; m, a = load(src)
    used = uvmask(m, range(len(m.faces)), a.shape, grow=2)
    a2 = to_metal(a, used, TARGET[part]); save(m, a2, dst)
    print(part, 'metal mean luminance', round(float(lum(a[used & (keep_w(a) < .5)]).mean()), 1), '->', TARGET[part])
