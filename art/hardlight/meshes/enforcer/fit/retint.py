# ASSET-080 local 0 CU texture fix: pull a part's red armour back to the canon State red.
#   python retint.py IN.glb OUT.glb [VMIN=0.42]
# Trellis baked the forearm armour orange-brown and blotched the shin with near-black patches. Every saturated
# warm texel (hue 0-24 or 330-360 deg, saturation > 0.35) gets hue 356 deg and value at least VMIN; gunmetal,
# off-white and the sodium orange lamps and hazard yellow (hue 24-60 deg) are left alone. Mesh and UVs unchanged.
import sys, numpy as np, trimesh
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]; vmin = float(sys.argv[3]) if len(sys.argv) > 3 else 0.42
m = trimesh.load(src, force='scene').to_geometry()
img = m.visual.material.baseColorTexture.convert('RGB')
hsv = np.asarray(img.convert('HSV')).astype(float) / 255.0
h, s, v = hsv[..., 0] * 360, hsv[..., 1], hsv[..., 2]
warm = ((h < 24) | (h > 330)) & (s > 0.35) & (v > 0.06)
hsv[..., 0] = np.where(warm, 356 / 360, hsv[..., 0])
hsv[..., 1] = np.where(warm, np.clip(s, 0.7, 0.85), s)
hsv[..., 2] = np.where(warm, np.clip(v, vmin, 0.8), v)
out = Image.fromarray((hsv * 255).astype(np.uint8), 'HSV').convert('RGB')
m.visual.material.baseColorTexture = out
m.export(dst)
print('retinted', int(warm.sum()), 'of', warm.size, 'texels')
