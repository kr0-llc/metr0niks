"""Sheet for ASSET-101 r1: the 24 rule-built glyphs and three example signs. python3 sheet.py"""
from PIL import Image, ImageDraw, ImageFilter
import glyphs
G = glyphs.make()
W, H = 1920, 1080; BG = (22, 20, 48)
im = Image.new('RGB', (W, H), BG); glow = Image.new('RGB', (W, H), (0, 0, 0))
d, dg = ImageDraw.Draw(im), ImageDraw.Draw(glow)
def put(g, ox, oy, u, w, col):
    glyphs.pil_glyph(dg, g, ox, oy, u, w + 6, col); glyphs.pil_glyph(d, g, ox, oy, u, w, col)
AMB, VIO, CYA, PNK = (255, 176, 46), (178, 120, 255), (56, 225, 255), (255, 79, 154)
cell, u, w = 150, 40, 14; x0 = (W - 8*cell)//2
for i, g in enumerate(G):
    put(g, x0 + (i % 8)*cell + (cell - 2*u)/2, 50 + (i//8)*cell + (cell - 2*u)/2, u, w, AMB)
def frame(x, y, fw, fh, col, r):
    d.rounded_rectangle([x-10, y-10, x+fw+10, y+fh+10], r+8, fill=(58, 62, 74), outline=(12, 12, 18), width=5)
    d.rounded_rectangle([x, y, x+fw, y+fh], r, fill=(16, 14, 30), outline=col, width=5)
    dg.rounded_rectangle([x, y, x+fw, y+fh], r, outline=col, width=9)
# blade (vertical, 4 glyphs), box (horizontal, 5), pill (3), crew shop (2, pink)
su, sw = 30, 11; step = 2*su + 34
frame(150, 560, 110, 4*step + 16, AMB, 10)
for k, i in enumerate([0, 7, 13, 18]): put(G[i], 150 + 25, 560 + 25 + k*step, su, sw, AMB)
frame(420, 640, 5*step + 20, 110, VIO, 10)
for k, i in enumerate([5, 2, 16, 9, 21]): put(G[i], 420 + 28 + k*step, 640 + 25, su, sw, VIO)
frame(420, 830, 3*step + 60, 110, CYA, 55)
for k, i in enumerate([3, 14, 23]): put(G[i], 420 + 48 + k*step, 830 + 25, su, sw, CYA)
frame(1010, 640, 2*step + 24, 110, PNK, 10)
for k, i in enumerate([10, 6]): put(G[i], 1010 + 30 + k*step, 640 + 25, su, sw, PNK)
# small sizes: the same word at stall-plate size, to check it reads at distance
for n, (uu, ww) in enumerate([(18, 7), (11, 4), (7, 3)]):
    for k, i in enumerate([5, 2, 16, 9, 21]): put(G[i], 1330 + k*(2*uu + uu), 640 + n*110, uu, ww, AMB)
out = Image.composite(im, Image.blend(im, glow.filter(ImageFilter.GaussianBlur(9)), 0.0), Image.new('L', (W, H), 255))
g2 = glow.filter(ImageFilter.GaussianBlur(10))
from PIL import ImageChops
out = ImageChops.screen(ImageChops.multiply(g2, Image.new('RGB', (W, H), (110, 110, 110))), im)
out.save('ASSET-101-r1-sign-script-sheet.png', optimize=True)
