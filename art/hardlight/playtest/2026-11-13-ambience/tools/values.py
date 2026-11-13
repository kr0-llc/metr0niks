# Three values of a night frame, by region: sky = median luma of the top 10% of rows; skyline/haze = median of the pixels in rows
# 12-40% lighter than the sky median + 30 (the hazed towers, not the gaps); facades = median of rows 45-85% in the left 35% and
# right 30% (the near building faces). Separation = the smaller of the two gaps.
import sys
from PIL import Image
def L(p): return 0.299 * p[0] + 0.587 * p[1] + 0.114 * p[2]
for path in sys.argv[1:]:
    im = Image.open(path).convert('RGB')
    if im.size[0] > 1280: im = im.resize((1280, round(1280 * im.size[1] / im.size[0])))
    w, h = im.size; px = im.load()
    def med(v): v = sorted(v); return v[len(v) // 2] if v else -1
    sky = med([L(px[x, y]) for y in range(0, int(0.10 * h), 2) for x in range(0, w, 2)])
    sl = med([l for l in (L(px[x, y]) for y in range(int(0.12 * h), int(0.40 * h), 2) for x in range(0, w, 2)) if l > sky + 30])
    fac = med([L(px[x, y]) for y in range(int(0.45 * h), int(0.85 * h), 2) for x in list(range(0, int(0.35 * w), 2)) + list(range(int(0.70 * w), w, 2))])
    vals = sorted([sky, sl, fac])
    print(f"{path.split('/')[-1]:22s} sky {sky:5.0f}  skyline/haze {sl:5.0f}  facades {fac:5.0f}  min gap {min(vals[1]-vals[0], vals[2]-vals[1]):4.0f}")
