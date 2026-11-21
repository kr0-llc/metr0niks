# ASSET-055 r9: cut the canon's own painted impact (dust cloud, water splash, chips, jet glow) as an RGBA layer at the painting's full resolution.
# Alpha = the r8b dust mask (canon vs the r8 plate, Breaker excluded) limited to an ellipse round the feet, so no barrier or shack is in the layer.
# usage: python3 make-dust.py underpass   ->  game/<scene>/dust.png (source resolution) + dust.json (its rect in plate px)
import sys, json, numpy as np
from PIL import Image, ImageFilter
s = sys.argv[1]
P = json.load(open('plate.json'))[s]
sx, sy, sw, sh = P['sourceRect']; k = sw / 1920.0                     # source px per plate px
src = Image.open('../../../../' + P['canon']).convert('RGB')
D = json.load(open(f'../r8/game/{s}/dust.json')); a8 = Image.open(f'../r8/game/{s}/dust.png').split()[3]
fx, fy = P['foot']
x0, y0, x1, y1 = D['x'], D['y'], D['x'] + D['w'], min(D['y'] + D['h'], P['pictureBottom'])
W, H = round((x1 - x0) * k), round((y1 - y0) * k)
rgb = src.resize((W, H), Image.LANCZOS, box=(sx + x0 * k, sy + y0 * k, sx + x1 * k, sy + y1 * k))
a = np.asarray(a8.crop((0, 0, x1 - x0, y1 - y0)).resize((W, H), Image.BICUBIC)).astype(float) / 255
yy, xx = np.mgrid[0:H, 0:W] / k; xx += x0; yy += y0
e = ((xx - fx) / 600.0) ** 2 + ((yy - (fy - 70)) / 300.0) ** 2
a *= np.clip((1.0 - e) / 0.25, 0, 1)
a = np.asarray(Image.fromarray((a * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(0.8))).astype('uint8')
Image.fromarray(np.dstack([np.asarray(rgb), a]), 'RGBA').save(f'game/{s}/dust.png', optimize=True)
json.dump({'x': x0, 'y': y0, 'w': x1 - x0, 'h': y1 - y0, 'pxPerPlatePx': round(k, 4)}, open(f'game/{s}/dust.json', 'w'))
print(s, 'dust', W, H, 'coverage', round(a.mean() / 2.55, 1), '%')
