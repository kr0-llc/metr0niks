# ASSET-055 r7 fallback (Gemini credits were depleted, HTTP 402): local patch-copy inpaint that removes the Breaker and its dust from an r4 plate.
# python3 clean-plate.py <scene>  ->  plates/<scene>-empty.jpg ; swap for a Gemini edit (edit-plate.mjs) when credits return.
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops
scene = sys.argv[1]
src = Image.open(f'../r4/plates/{scene}.jpg').convert('RGB'); W, H = src.size
MECH = {
 'underpass': [[1058,420],[1062,398],[1090,390],[1120,392],[1118,418],[1160,418],[1215,428],[1238,452],[1330,500],[1400,570],[1480,665],[1492,695],[1470,708],[1395,660],[1345,600],[1310,590],[1285,625],[1252,640],[1262,668],[1300,700],[1292,780],[1330,835],[1342,880],[1215,893],[1195,860],[1160,850],[1110,845],[1090,890],[1000,892],[985,860],[920,790],[900,720],[900,660],[878,640],[872,595],[895,590],[905,560],[920,505],[960,470],[990,430],[1030,420]],
 'smelter-row': [[1060,405],[1115,435],[1200,350],[1225,350],[1250,395],[1300,395],[1350,415],[1400,450],[1440,490],[1500,510],[1560,550],[1620,620],[1645,690],[1645,720],[1610,745],[1550,700],[1510,655],[1480,640],[1470,700],[1490,760],[1500,870],[1490,900],[1400,900],[1390,850],[1365,800],[1340,790],[1310,785],[1285,840],[1280,870],[1230,900],[1125,900],[1080,840],[1060,790],[1050,700],[1045,570],[1065,520]],
 'freight-yard': [[1035,510],[1075,555],[1150,535],[1162,482],[1190,500],[1200,540],[1290,545],[1340,575],[1390,610],[1430,640],[1490,720],[1492,745],[1455,755],[1415,720],[1380,680],[1352,670],[1322,720],[1330,790],[1345,840],[1348,888],[1260,888],[1200,890],[1100,890],[1040,890],[1005,800],[1005,670],[1005,640],[1025,595],[1060,575]],
}[scene]
# dust / debris blobs painted into the plate (generous)
DUST = {
 'underpass': [[[590,935],[600,600],[760,560],[900,560],[1000,700],[1000,935]], [[1290,935],[1300,600],[1450,560],[1620,640],[1710,760],[1710,935]]],
 'smelter-row': [[[680,935],[740,760],[850,560],[1060,520],[1060,935]], [[1480,935],[1500,640],[1560,560],[1700,560],[1760,760],[1760,935]], [[900,520],[1060,520],[1060,650],[900,650]], [[880,900],[1340,900],[1340,985],[880,985]]],
 'freight-yard': [[[740,885],[800,780],[900,690],[1000,700],[1020,885]], [[1290,885],[1330,700],[1420,650],[1560,620],[1680,680],[1700,885]], [[860,640],[1040,640],[1040,700],[860,700]]],
}[scene]
def poly(pts, grow=0):
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).polygon([tuple(p) for p in pts], fill=255)
    if grow: m = m.filter(ImageFilter.MaxFilter(grow))
    return m
erase = poly(MECH, 41)
for d in DUST: erase = ImageChops.lighter(erase, poly(d, 9))
# fill plan: (x0, x1, kind, param). kind 'shift' dx | 'mirror' axis | 'shifty' dx,dy ; applied left to right on the progressively cleaned image
PLAN = {
 'underpass': [(560, 960, 'shift', (-340, 0)), (960, 1480, 'shift', (-590, 0)), (1480, 1760, 'shift', (-860, 0))],
 'smelter-row': [(660, 1060, 'shift', (-380, 0)), (1060, 1500, 'shift', (-440, 0)), (1500, 1800, 'shift', (-700, 0))],
 'freight-yard': [(720, 1030, 'shift', (-330, 0)), (1030, 1400, 'shift', (-760, 0)), (1400, 1760, 'shift', (-900, 0))],
}[scene]
cur = src.copy()
for x0, x1, kind, p in PLAN:
    band = Image.new('L', (W, H), 0); ImageDraw.Draw(band).rectangle([x0, 0, x1, H], fill=255)
    m = ImageChops.multiply(erase, band).filter(ImageFilter.GaussianBlur(10))
    if kind == 'shift': s = ImageChops.offset(cur, -p[0], -p[1])
    else: s = ImageChops.offset(cur.transpose(Image.FLIP_LEFT_RIGHT), p - W, 0)
    cur = Image.composite(s, cur, m)
if scene == 'underpass':  # depth haze over the patched vista so copies read as distance
    bl = cur.filter(ImageFilter.GaussianBlur(5)); fog = Image.new('RGB', (W, H), (92, 108, 150))
    hz = erase.filter(ImageFilter.GaussianBlur(30)).point(lambda v: int(v * 0.55))
    cur = Image.composite(Image.blend(bl, fog, 0.4), cur, hz)
# grain so the patch reads as the same print
a = np.asarray(cur).astype(np.float32); rng = np.random.default_rng(3)
mm = np.asarray(erase.filter(ImageFilter.GaussianBlur(10))).astype(np.float32)[..., None] / 255
a = a + rng.normal(0, 2.5, a.shape[:2])[..., None] * mm
Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(f'plates/{scene}-empty.jpg', quality=95)
