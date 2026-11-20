# ASSET-080 previews: the assembled Enforcer from six views (python preview.py assembled.glb out.jpg [canon.jpg])
import sys, numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, __import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)), '../../warden/fit') ); import scene_render as sr
Mx = sr.load_scene(sys.argv[1]); allv = np.vstack([m[0] for m in Mx]); c = (allv.min(0) + allv.max(0)) / 2; half = (allv.max(0) - allv.min(0)).max() * 0.56
views = [(0, 8, 'front'), (-90, 8, 'side'), (180, 8, 'back'), (-35, 12, '3/4 front'), (145, 12, '3/4 back'), (30, 35, 'above')]
tiles = []
for yaw, pitch, lab in views:
    im, _ = sr.render(Mx, yaw, pitch, 420, c, half); t = Image.fromarray(im).convert('RGB'); ImageDraw.Draw(t).text((8, 6), lab, fill=(30, 30, 30)); tiles.append(t)
W = Image.new('RGB', (420 * 6, 420), 'white')
for i, t in enumerate(tiles): W.paste(t, (420 * i, 0))
if len(sys.argv) > 3:
    cn = Image.open(sys.argv[3]).convert('RGB'); cn = cn.resize((W.width, int(cn.height * W.width / cn.width)))
    out = Image.new('RGB', (W.width, W.height + cn.height), 'white'); out.paste(cn, (0, 0)); out.paste(W, (0, cn.height)); W = out
W.save(sys.argv[2], quality=88)
