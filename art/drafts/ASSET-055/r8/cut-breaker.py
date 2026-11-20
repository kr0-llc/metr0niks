# ASSET-055 r8: cut the Breaker out of the canon r4 plate with a tight mask and decontaminated edges (the r7 cut kept the loose polygon, so a pale halo of
# sky, dust and jet glow rode along). Steps: loop-mask polygon -> background = everything reachable from outside the polygon without crossing the dark ink outline
# (outline grown 1 px to close pinholes) -> keep the largest piece -> 1 px feather -> edge colours replaced by the nearest core colours (normalised blur).
# python3 cut-breaker.py  ->  game/<scene>/breaker.png (RGBA, clean alpha) + plates/breaker.json
import json, re, os
import numpy as np
from collections import deque
from PIL import Image, ImageDraw, ImageFilter
html = open('../r4/loop.html').read()
out = {}
def flood(passable, seeds):
    H, W = passable.shape; seen = np.zeros_like(passable, bool); dq = deque()
    for s in seeds:
        if passable[s] and not seen[s]: seen[s] = True; dq.append(s)
    while dq:
        y, x = dq.popleft()
        for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
            ny, nx = y+dy, x+dx
            if 0 <= ny < H and 0 <= nx < W and passable[ny, nx] and not seen[ny, nx]: seen[ny, nx] = True; dq.append((ny, nx))
    return seen
def largest(mask):
    H, W = mask.shape; lab = np.zeros((H, W), np.int32); best = (0, 0); n = 0
    for y, x in zip(*np.nonzero(mask)):
        if lab[y, x]: continue
        n += 1; dq = deque([(y, x)]); lab[y, x] = n; c = 0
        while dq:
            cy, cx = dq.popleft(); c += 1
            for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
                ny, nx = cy+dy, cx+dx
                if 0 <= ny < H and 0 <= nx < W and mask[ny, nx] and not lab[ny, nx]: lab[ny, nx] = n; dq.append((ny, nx))
        if c > best[0]: best = (c, n)
    return lab == best[1]
for scene in ['underpass', 'smelter-row', 'freight-yard']:
    m = re.search(r"'?%s'?: \{.*?mask: (\[\[.*?\]\]),\s*\n" % scene, html, re.S)
    pts = json.loads(m.group(1))
    src = Image.open(f'../r4/plates/{scene}.jpg').convert('RGB'); W, H = src.size
    poly = Image.new('L', (W, H), 0); ImageDraw.Draw(poly).polygon([tuple(p) for p in pts], fill=255)
    bb0 = poly.getbbox(); pad = 6; box = (bb0[0]-pad, bb0[1]-pad, bb0[2]+pad, bb0[3]+pad)
    sub = src.crop(box); pm = np.asarray(poly.crop(box)) > 0
    a = np.asarray(sub).astype(np.float32); lum = a.max(axis=2)
    dark = lum < 90
    dark = np.asarray(Image.fromarray((dark * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5))) > 0
    pink = (a[..., 0] > a[..., 1] + 20) & (a[..., 0] > a[..., 2] + 5)   # the Breaker's pink armour never counts as background
    pink = np.asarray(Image.fromarray((pink * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3))) > 0
    passable = ((~dark) & (~pink)) | (~pm)
    bg = flood(passable, [(0, 0), (0, passable.shape[1]-1), (passable.shape[0]-1, 0), (passable.shape[0]-1, passable.shape[1]-1)])
    mech = ~bg
    # enclosed light-blue gaps (sky seen between arm and body) that the outline did not connect to the outside: drop big bluish ones
    rest = passable & ~bg & pm
    lab = np.zeros(rest.shape, bool)
    for y, x in zip(*np.nonzero(rest)):
        if lab[y, x]: continue
        comp = flood(rest & ~lab, [(y, x)]); lab |= comp
        if comp.sum() > 400:
            mc = a[comp].mean(axis=0)
            if mc[2] > mc[0] + 18 and mc.max() > 120: mech &= ~comp
    # pale dust / sky specks hugging the silhouette (within 10 px of its edge, light, not pink) go too
    edge = ~(np.asarray(Image.fromarray((mech * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(21))) > 0)
    pale = (a.min(axis=2) > 160) & ~pink
    pass  # (pale rule off: it ate light armour and the freight-yard gun)
    mech = np.asarray(Image.fromarray((mech * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(5))) > 0   # opening drops thin debris streaks
    mech = largest(mech)
    mk = Image.fromarray((mech * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.9))
    al = np.asarray(mk).astype(np.float32) / 255
    core = np.asarray(Image.fromarray((mech * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(7))).astype(np.float32) / 255
    k = lambda arr: np.asarray(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5))).astype(np.float32)
    num = np.stack([k(a[..., c] * core) for c in range(3)], axis=2); den = k(core * 255)[..., None] / 255 + 1e-3
    fill = num / den
    w = np.clip(core, 0, 1)[..., None]
    rgb = a * w + fill * (1 - w)
    rgba = np.dstack([np.clip(rgb, 0, 255), al * 255]).astype(np.uint8)
    img = Image.fromarray(rgba, 'RGBA'); bb = mk.point(lambda v: 255 if v > 8 else 0).getbbox(); spr = img.crop(bb)
    os.makedirs(f'game/{scene}', exist_ok=True); spr.save(f'game/{scene}/breaker.png', optimize=True)
    ys, xs = np.nonzero(np.asarray(mk.crop(bb)) > 128); low = ys > ys.max() - 60
    fx = xs[low].mean() + bb[0] + box[0]
    out[scene] = {'x': bb[0] + box[0], 'y': bb[1] + box[1], 'w': spr.size[0], 'h': spr.size[1], 'footX': round(float(fx)), 'footY': bb[3] + box[1]}
    bgc = Image.new('RGBA', spr.size, (255, 0, 255, 255)); bgc.alpha_composite(spr); bgc.save(f'/tmp/chk-{scene}.png')
json.dump(out, open('plates/breaker.json', 'w'), indent=1); print(out)
