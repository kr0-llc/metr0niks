# ASSET-055 r8b: cut the painted landing dust (and ground splash, debris) out of the canon panel as an RGBA layer, so the sequence can play it at impact.
# usage: python3 make-dust.py <scene>
import sys, json, numpy as np
from PIL import Image, ImageFilter
s = sys.argv[1]
B = json.load(open('plates/breaker.json'))[s]
orig = Image.open(f'../../../ui/canon/drop-splash-{s}-v1.jpeg').convert('RGB').resize((1920, 1080), Image.LANCZOS)
bg = Image.open(f'game/{s}/background.jpg').convert('RGB')
br = Image.open(f'game/{s}/breaker.png').convert('RGBA')
o = np.asarray(orig).astype(float); b = np.asarray(bg).astype(float)
d = np.abs(o - b).max(axis=2)
m = np.zeros((1080, 1920))
ba = np.zeros((1080, 1920)); ba[B['y']:B['y']+B['h'], B['x']:B['x']+B['w']] = np.asarray(br)[:, :, 3][:min(B['h'],1080-B['y']), :min(B['w'],1920-B['x'])] / 255.0
ba = np.asarray(Image.fromarray((ba*255).astype('uint8')).filter(ImageFilter.MaxFilter(5))) / 255.0
fx, fy = B['footX'], B['footY']
y0, y1, x0, x1 = fy - 330, min(fy + 40, 1080), max(0, fx - 800), min(1920, fx + 700)
reg = np.zeros_like(m); reg[y0:y1, x0:x1] = 1
feather = np.clip((np.arange(1080)[:, None] - y0) / 90.0, 0, 1) * np.ones((1, 1920))
a = np.clip((d - 32) / 45.0, 0, 1) * reg * feather * (1 - ba)
a = np.asarray(Image.fromarray((a*255).astype('uint8')).filter(ImageFilter.GaussianBlur(1.2))) / 255.0
out = np.dstack([o.astype('uint8'), (a*255).astype('uint8')])
Image.fromarray(out, 'RGBA').crop((x0, y0, x1, y1)).save(f'game/{s}/dust.png')
json.dump({'x': x0, 'y': y0, 'w': x1-x0, 'h': y1-y0}, open(f'game/{s}/dust.json', 'w'))
print(s, 'dust', x1-x0, y1-y0, 'coverage', round(a.mean()*100, 1), '%')

# r8c: "rest" layer = the canon panel's own pixels behind and between the Breaker's limbs (mech silhouette grown 41 px, minus the Breaker), so the landed frame is the concept again, not the patched fill
from PIL import ImageDraw, ImageChops
src = open('clean-plate.py').read(); i = src.index('MECH = {'); j = src.index('}[scene]', i)
exec('import sys\nscene = %r\n' % s + src[i:j] + '}[scene]', globals())
mk = Image.new('L', (1920, 1080), 0); ImageDraw.Draw(mk).polygon([tuple(p) for p in MECH], fill=255); mk = mk.filter(ImageFilter.MaxFilter(41)).filter(ImageFilter.GaussianBlur(3))
ra = np.asarray(mk) / 255.0 * (1 - ba)
ra = np.asarray(Image.fromarray((ra*255).astype('uint8')).filter(ImageFilter.GaussianBlur(1.0)))
ys, xs = np.where(ra > 0); X0, X1, Y0, Y1 = xs.min(), xs.max() + 1, ys.min(), min(ys.max() + 1, 1080)
Image.fromarray(np.dstack([o.astype('uint8'), ra]), 'RGBA').crop((X0, Y0, X1, Y1)).save(f'game/{s}/rest.png')
json.dump({'x': int(X0), 'y': int(Y0), 'w': int(X1 - X0), 'h': int(Y1 - Y0)}, open(f'game/{s}/rest.json', 'w'))
print(s, 'rest', X1 - X0, Y1 - Y0)
