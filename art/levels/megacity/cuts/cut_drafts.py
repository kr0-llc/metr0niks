"""ASSET-042 draft cutter: crops the canon megacity sheets per kit-cuts.json.

Run from the repo root:  python -I art/levels/megacity/cuts/cut_drafts.py
Writes art/drafts/ASSET-042/r1/cuts/<id>.png, contact sheets per kind,
and a draft atlas (cards only) with its rect JSON. Pillow only, no numpy.
No tint: colours stay as drawn (kr0). Drafts until kr0 marks ASSET-042;
tools/metrolab/cut_kit.py (implementer) ports the same keying for the
Unity atlas once the cuts are marked keep.
"""
import json
import os
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.getcwd()
SPEC = os.path.join(ROOT, 'art/levels/megacity/cuts/kit-cuts.json')
OUT = os.path.join(ROOT, 'art/drafts/ASSET-042/r1')
KEY_T = 60          # summed |dRGB| from the sheet's paper colour that still counts as paper
HOLE_T = 48         # tighter: paper seen through grilles, rails and stairs ('key-holes')
ATLAS_W = 4096
ATLAS_MAX = 512     # longest side of a cut in the atlas


def paper_of(img):
    w, h = img.size
    pts = [(8, 8), (w - 9, 8), (8, h - 9), (w - 9, h - 9), (w // 2, 6), (w // 2, h - 7), (6, h // 2), (w - 7, h // 2)]
    cols = sorted(img.getpixel(p) for p in pts)
    return cols[len(cols) // 2]


def sample(img, x, y, r=3):
    px = [img.getpixel((min(max(x + dx, 0), img.width - 1), min(max(y + dy, 0), img.height - 1)))
          for dx in range(-r, r + 1) for dy in range(-r, r + 1)]
    return tuple(sorted(c[i] for c in px)[len(px) // 2] for i in range(3))


def region_median(img, box):
    # the panel colour under a block of glyphs: the panel is most of the block
    out = []
    for h in img.crop(box).split():
        hist, half, acc = h.histogram(), h.width * h.height / 2, 0
        for v, n in enumerate(hist):
            acc += n
            if acc >= half:
                out.append(v)
                break
    return tuple(out)


def _edge(img, pts):
    # colour just outside the rect along one side, smoothed so no streaks
    raw = []
    for x, y in pts:
        x = min(max(x, 0), img.width - 1)
        y = min(max(y, 0), img.height - 1)
        raw.append(img.getpixel((x, y)))
    n, r, out = len(raw), 5, []
    for i in range(n):
        win = raw[max(0, i - r):i + r + 1]
        out.append(tuple(sorted(c[k] for c in win)[len(win) // 2] for k in range(3)))
    return out


def edge_blend(img, work, box):
    # clean a block of model glyphs off a panel: blend the four edges inward,
    # weighted by distance, so the panel's glow carries across with no seam
    x0, y0, x1, y1 = box
    w, h = x1 - x0 + 1, y1 - y0 + 1
    top = _edge(img, [(x, y0 - 2) for x in range(x0, x1 + 1)])
    bot = _edge(img, [(x, y1 + 2) for x in range(x0, x1 + 1)])
    lef = _edge(img, [(x0 - 2, y) for y in range(y0, y1 + 1)])
    rig = _edge(img, [(x1 + 2, y) for y in range(y0, y1 + 1)])
    px = work.load()
    for j in range(h):
        for i in range(w):
            dt, db, dl, dr = j + 1, h - j, i + 1, w - i
            wt, wb, wl, wr = 1 / dt ** 2, 1 / db ** 2, 1 / dl ** 2, 1 / dr ** 2
            s = wt + wb + wl + wr
            px[x0 + i, y0 + j] = tuple(int((top[i][k] * wt + bot[i][k] * wb + lef[j][k] * wl + rig[j][k] * wr) / s) for k in range(3))


def key_alpha(crop, paper, holes=False):
    diff = ImageChops.difference(crop, Image.new('RGB', crop.size, paper))
    r, g, b = diff.split()
    s = ImageChops.add(ImageChops.add(r, g), b)
    mask = s.point(lambda v: 255 if v < KEY_T else 0)
    if holes:
        hole = s.point(lambda v: 255 if v < HOLE_T else 0)
    w, h = mask.size
    border = [(x, 0) for x in range(w)] + [(x, h - 1) for x in range(w)] + \
             [(0, y) for y in range(h)] + [(w - 1, y) for y in range(h)]
    for p in border:
        if mask.getpixel(p) == 255:
            ImageDraw.floodfill(mask, p, 128)
    alpha = mask.point(lambda v: 0 if v == 128 else 255)
    if holes:
        alpha = ImageChops.subtract(alpha, hole)
    # close pinholes, then a soft 1 px edge so the alpha cut has no stair steps
    alpha = alpha.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    return alpha.filter(ImageFilter.GaussianBlur(0.6))


def cut(c, sheets, cache):
    path = sheets[c['sheet']]
    if path not in cache:
        img = Image.open(os.path.join(ROOT, path)).convert('RGB')
        cache[path] = (img, paper_of(img))
    img, paper = cache[path]
    work = img.copy()
    d = ImageDraw.Draw(work)
    for f in c.get('fill', []):
        x0, y0, x1, y1 = f[:4]
        if len(f) == 6:
            d.rectangle([x0, y0, x1, y1], fill=sample(img, f[4], f[5]))
        else:
            edge_blend(img, work, (x0, y0, x1, y1))
    x0, y0, x1, y1 = c['rect']
    crop = work.crop((x0, y0, x1, y1))
    if c['alpha'] in ('key', 'key-holes'):
        alpha = key_alpha(crop, paper, c['alpha'] == 'key-holes')
    else:
        alpha = Image.new('L', crop.size, 255)
    keep = c.get('keep', [])
    if keep:
        km = Image.new('L', crop.size, 0)
        kd = ImageDraw.Draw(km)
        for kx0, ky0, kx1, ky1 in keep:
            kd.rectangle([kx0 - x0, ky0 - y0, kx1 - x0, ky1 - y0], fill=255)
        alpha = ImageChops.multiply(alpha, km)
    ad = ImageDraw.Draw(alpha)
    for ex0, ey0, ex1, ey1 in c.get('erase', []):
        ad.rectangle([ex0 - x0, ey0 - y0, ex1 - x0, ey1 - y0], fill=0)
    out = crop.convert('RGBA')
    out.putalpha(alpha)
    bbox = alpha.point(lambda v: 255 if v > 8 else 0).getbbox()
    if bbox:
        out = out.crop(bbox)
    return out


def size_m(c, im, ppm):
    if c['sheet'] == 'trim':
        return round(im.width / ppm, 1), round(im.height / ppm, 1)
    w = c['width_m']
    return w, round(w * im.height / im.width, 1)


def checker(size, n=16):
    bg = Image.new('RGB', size, (90, 95, 138))   # night wash, so cream leftovers show
    d = ImageDraw.Draw(bg)
    for y in range(0, size[1], n):
        for x in range(0, size[0], n):
            if (x // n + y // n) % 2:
                d.rectangle([x, y, x + n - 1, y + n - 1], fill=(78, 83, 122))
    return bg


def contact(items, title, path):
    cell, pad, lab = 300, 16, 40
    cols = 5
    rows = (len(items) + cols - 1) // cols
    W, H = cols * (cell + pad) + pad, rows * (cell + pad + lab) + pad + 50
    sheet = Image.new('RGB', (W, H), (244, 236, 220))
    d = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype('arial.ttf', 18)
        big = ImageFont.truetype('arial.ttf', 26)
    except OSError:
        font = big = ImageFont.load_default()
    d.text((pad, 12), title, fill=(30, 30, 40), font=big)
    for i, (c, im, sz) in enumerate(items):
        x = pad + (i % cols) * (cell + pad)
        y = 50 + pad + (i // cols) * (cell + pad + lab)
        bg = checker((cell, cell))
        t = im.copy()
        t.thumbnail((cell - 8, cell - 8), Image.LANCZOS)
        bg.paste(t, ((cell - t.width) // 2, (cell - t.height) // 2), t)
        sheet.paste(bg, (x, y))
        d.text((x, y + cell + 4), c['id'], fill=(30, 30, 40), font=font)
        d.text((x, y + cell + 22), f"{sz[0]} x {sz[1]} m", fill=(90, 90, 100), font=font)
    sheet.save(path)


def pack(cards):
    # shelf pack, tallest first; deterministic
    placed, x, y, shelf = [], 2, 2, 0
    order = sorted(cards, key=lambda t: (-t[1].height, t[0]['id']))
    for c, im, sz in order:
        if x + im.width + 2 > ATLAS_W:
            x, y, shelf = 2, y + shelf + 4, 0
        placed.append((c, im, sz, x, y))
        x += im.width + 4
        shelf = max(shelf, im.height)
    h = 1
    while h < y + shelf + 2:
        h *= 2
    return placed, h


def main():
    spec = json.load(open(SPEC, encoding='utf-8'))
    ppm = spec['trim_px_per_m']
    sheets = spec['sheets']
    os.makedirs(os.path.join(OUT, 'cuts'), exist_ok=True)
    cache, done = {}, []
    for c in spec['cuts']:
        if c.get('words'):
            sys.exit(f"{c['id']}: words is true; picture-only cuts only")
        im = cut(c, sheets, cache)
        im.save(os.path.join(OUT, 'cuts', c['id'] + '.png'))
        done.append((c, im, size_m(c, im, ppm)))
    groups = [
        ('01-signs-E-U', 'ASSET-042 r1 draft: shop signs E (shop-signs-v1) and underbelly U (underbelly-signs-v1)', lambda c: c['code'] in ('E', 'U')),
        ('02-boards-a', 'ASSET-042 r1 draft: State posters a (state-propaganda-v1)', lambda c: c['code'] == 'a'),
        ('03-boards-b-f-tag', 'ASSET-042 r1 draft: megacorp ads b, frames f, crew tag (megacorp-ads-v1, billboards-v1, street-dressing-v1)', lambda c: c['code'] in ('b', 'f', 'tag')),
        ('04-trim-cards', 'ASSET-042 r1 draft: trim cards (trim-kit-v1)', lambda c: c['kind'] == 'card' and c['sheet'] == 'trim'),
        ('05-roof-mesh-guides', 'ASSET-042 r1 draft: roof mesh guides, not in the atlas (trim-kit-v1)', lambda c: c['kind'] == 'mesh-guide'),
    ]
    for name, title, f in groups:
        contact([t for t in done if f(t[0])], title, os.path.join(OUT, name + '.png'))
    cards = []
    for c, im, sz in done:
        if c['kind'] != 'card':
            continue
        t = im.copy()
        if max(t.size) > ATLAS_MAX:
            t.thumbnail((ATLAS_MAX, ATLAS_MAX), Image.LANCZOS)
        cards.append((c, t, sz))
    placed, h = pack(cards)
    atlas = Image.new('RGBA', (ATLAS_W, h), (0, 0, 0, 0))
    rects = []
    for c, im, sz, x, y in placed:
        atlas.paste(im, (x, y))
        rects.append({'id': c['id'], 'code': c['code'], 'x': x, 'y': y, 'w': im.width, 'h': im.height,
                      'u0': round(x / ATLAS_W, 6), 'v0': round(1 - (y + im.height) / h, 6),
                      'u1': round((x + im.width) / ATLAS_W, 6), 'v1': round(1 - y / h, 6),
                      'size_m': list(sz), 'words': False})
    os.makedirs(os.path.join(OUT, 'atlas'), exist_ok=True)
    atlas.save(os.path.join(OUT, 'atlas', 'kit-atlas.png'))
    json.dump({'asset': 'ASSET-042', 'status': 'draft until kr0 marks it',
               'atlas': 'kit-atlas.png', 'width': ATLAS_W, 'height': h,
               'note': 'v is Unity UV (0 at the bottom). size_m is the card in metres at the 6.5 m mech.',
               'rects': sorted(rects, key=lambda r: r['id'])},
              open(os.path.join(OUT, 'atlas', 'kit-atlas.json'), 'w', encoding='utf-8', newline='\n'), indent=1)
    sizes = {c['id']: sz for c, im, sz in done}
    json.dump(sizes, open(os.path.join(OUT, 'atlas', 'sizes.json'), 'w', encoding='utf-8', newline='\n'), indent=0)
    print(f"{len(done)} cuts, {len(cards)} cards in a {ATLAS_W}x{h} atlas")


if __name__ == '__main__':
    main()
