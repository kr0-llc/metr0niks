# ASSET-055 r7: cut the Breaker out of the canon r4 plate with the loop mask (shrunk 2 px, feathered 1.5 px) -> plates/<scene>-breaker.png + bbox json
import json, re, sys
from PIL import Image, ImageDraw, ImageFilter
html = open('../r4/loop.html').read()
out = {}
for scene in ['underpass', 'smelter-row', 'freight-yard']:
    m = re.search(r"'?%s'?: \{.*?mask: (\[\[.*?\]\]),\s*\n" % scene, html, re.S)
    pts = json.loads(m.group(1))
    src = Image.open(f'../r4/plates/{scene}.jpg').convert('RGB'); W, H = src.size
    mk = Image.new('L', (W, H), 0); ImageDraw.Draw(mk).polygon([tuple(p) for p in pts], fill=255)
    mk = mk.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(1.5))
    rgba = src.copy(); rgba.putalpha(mk)
    bb = mk.point(lambda v: 255 if v > 8 else 0).getbbox(); spr = rgba.crop(bb); spr.save(f'plates/{scene}-breaker.png')
    low = [p for p in pts if p[1] > bb[3] - 60]; fx = sum(p[0] for p in low) / len(low)
    out[scene] = {'x': bb[0], 'y': bb[1], 'w': spr.size[0], 'h': spr.size[1], 'footX': round(fx), 'footY': bb[3]}
json.dump(out, open('plates/breaker.json', 'w'), indent=1); print(out)
