# ASSET-068 runbook step 11: canon turnaround views on top, the assembled mesh in the same five views below,
# each mesh figure scaled to its canon figure's height. Adapted from juggernaut/fit/cmp.py for the Warden sheet
# (eight figures in two rows; the five used: front, side, back, 3/4 back from the top row, 3/4 front from the bottom row).
#   python cmp.py TURN_DIR   (turn-0..4.png from previews.py turn, views in the order below)
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
D = __file__.rsplit('/', 2)[0] + '/'; T = sys.argv[1].rstrip('/') + '/'
c = Image.open(D + '../../../characters/warden/canon/turnaround-v1.jpg').convert('RGB'); A = np.asarray(c).astype(int)
# search boxes on the 2400 x 1018 sheet: (x0, y0, x1, y1), label
boxes = [((70, 60, 720, 560), 'front 0'), ((720, 60, 1180, 560), 'side 90'), ((1190, 60, 1790, 560), 'back 180'),
         ((1290, 540, 1800, 1000), '3/4 front 35'), ((1800, 60, 2380, 560), '3/4 back 145')]
def figure(box):
    x0, y0, x1, y1 = box; a = A[y0:y1, x0:x1]
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    ink = (a.max(2) < 120) | ((r > 140) & (g < 100) & (b < 100))
    cols = np.nonzero(ink.sum(0) > 4)[0]; rows = np.nonzero(ink.sum(1) > 4)[0]
    return (x0 + cols.min() - 6, y0 + rows.min() - 6, x0 + cols.max() + 6, y0 + rows.max() + 6)
paper = tuple(int(v) for v in A[5:40, 5:40].reshape(-1, 3).mean(0))
crops = [c.crop(figure(b)) for b, _ in boxes]
H = max(im.height for im in crops); pad = 30; colw = [max(im.width, 10) for im in crops]
mesh = []
for i, im in enumerate(crops):
    m = Image.open(T + 'turn-%d.png' % i).convert('RGBA'); m = m.crop(m.getbbox())
    s = im.height / m.height; m = m.resize((max(1, int(m.width * s)), im.height), Image.LANCZOS); mesh.append(m)
    colw[i] = max(colw[i], m.width)
Wd = sum(colw) + pad * (len(colw) + 1); top = 70
o = Image.new('RGB', (Wd, top + 2 * (H + 60) + 20), paper); d = ImageDraw.Draw(o)
f = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 26); g = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 18)
d.text((pad, 18), 'CANON: Warden turnaround-v1 (kr0, ASSET-010). Five views', fill=(30, 30, 30), font=f)
x = pad
for i, (im, m) in enumerate(zip(crops, mesh)):
    cx = x + colw[i] // 2
    o.paste(im, (cx - im.width // 2, top + H - im.height)); d.text((cx - 50, top + H + 6), boxes[i][1], fill=(80, 80, 80), font=g)
    y2 = top + H + 60 + 50
    o.paste(m, (cx - m.width // 2, y2 + H - m.height), m)
    x += colw[i] + pad
yl = top + H + 40
d.line((0, yl, Wd, yl), fill=(60, 60, 60), width=3)
d.text((pad, yl + 10), 'MESH: assembled ASSET-068 Trellis parts, same views, matched height; flat texture, no ink shader (Unity draws the lines); riders not shown', fill=(30, 30, 30), font=g)
o.save(D + 'warden-vs-canon.jpg', quality=88)
print('saved', o.size)
