#!/usr/bin/env python3
"""Compose the Foundry kit preview sheet from preview.py's renders.

  python3 art/hardlight/kit/foundry/blender/compose_sheet.py <render dir>

Writes art/hardlight/kit/foundry/preview/kit-f-sheet.png: the assembled hall (street and high) on top, then one tile per
piece (LOD0 left, LOD1 right) labelled with its id, size and measured triangles from pieces.json."""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
SRC = sys.argv[1] if len(sys.argv) > 1 else '/tmp/kitprev'
T = json.load(open(os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'pieces.json')))
ORDER = [k for k, v in T.items() if v.get('kind') != 'landmark' and v.get('set') != 'h']   # landmarks: preview_landmarks.py; set h: preview_housing.py
COLS, TILE, LABEL = 5, 360, 44
font = None
for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', '/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf'):
    if os.path.exists(f): font = ImageFont.truetype(f, 15); big = ImageFont.truetype(f, 20); break
if font is None: font = big = ImageFont.load_default()

street = Image.open(os.path.join(SRC, 'assembly-street.png')); high = Image.open(os.path.join(SRC, 'assembly-high.png'))
W = COLS * TILE
aw = W // 2
street = street.resize((aw, aw * street.height // street.width)); high = high.resize((aw, aw * high.height // high.width))
rows = (len(ORDER) + COLS - 1) // COLS
H = 40 + street.height + rows * (TILE + LABEL) + 10
sheet = Image.new('RGB', (W, H), (244, 236, 220))
d = ImageDraw.Draw(sheet)
d.text((12, 10), 'Foundry kit, set f r3 (ASSET-081, review): hall recipe slate mass, rust trim and roof, WinWarm glow; LOD0 left, LOD1 right; * pending id, P from Quaternius (CC0)', fill=(20, 20, 30), font=big)
sheet.paste(street, (0, 40)); sheet.paste(high, (aw, 40))
y0 = 40 + street.height
for i, pid in enumerate(ORDER):
    r, c = divmod(i, COLS)
    x, y = c * TILE, y0 + r * (TILE + LABEL)
    p = os.path.join(SRC, 'tile-%s.png' % pid)
    if os.path.exists(p): sheet.paste(Image.open(p).resize((TILE, TILE)), (x, y))
    t = T[pid]
    d.rectangle([x, y + TILE, x + TILE - 1, y + TILE + LABEL - 1], fill=(244, 236, 220))
    tag = (' *' if t.get('pending_id') else '') + (' P' if t.get('source') else '')
    d.text((x + 8, y + TILE + 3), pid + tag, fill=(20, 20, 30), font=font)
    size = '%g x %g' % (t['w'], t['h']) + (' x %g deep' % t['depth'] if t.get('roof') else ', relief %g' % t['relief'])
    d.text((x + 8, y + TILE + 22), '%s   tri %d / %s' % (size, t['tri0'], t['tri1'] if t['tri1'] else '-'), fill=(70, 70, 80), font=font)
out = os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'preview', 'kit-f-sheet.png')
os.makedirs(os.path.dirname(out), exist_ok=True)
sheet.save(out, optimize=True)
print('wrote', os.path.relpath(out, REPO), sheet.size)
