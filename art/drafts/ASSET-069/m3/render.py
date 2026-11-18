# ASSET-050 m3 preview: every fitted mesh in two views (front, three-quarter), flat unlit texture, with its size in metres.
#   python3 render.py -> street-kit-m3-preview.jpg
import os, sys, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../r3/derelict'))
from render import render  # same software rasteriser as the derelict preview
import trimesh
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
NAMES = ['mast', 'kiosk', 'vending', 'barricade', 'patrol-car', 'ambulance', 'metroliner-car-b', 'metroliner-car-c']
W, H = 300, 260
sheet = Image.new('RGB', (W * len(NAMES), H * 2 + 36), 'white'); dr = ImageDraw.Draw(sheet)
for k, n in enumerate(NAMES):
    p = os.path.join(HERE, f'street-{n}.glb')
    e = trimesh.load(p).extents
    sheet.paste(render(p, W, H, yaw=180, pitch=-12), (k * W, 36))
    sheet.paste(render(p, W, H, yaw=145, pitch=-28), (k * W, 36 + H))
    dr.text((k * W + 6, 4), n, fill='black'); dr.text((k * W + 6, 18), '%.1f x %.1f x %.1f m' % tuple(e), fill='black')
sheet.save(os.path.join(HERE, 'street-kit-m3-preview.jpg'), quality=88); print('ok')
