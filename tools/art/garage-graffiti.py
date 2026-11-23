"""Draws the kr0 graffiti decal for the garage bay plate (feedback I2, 2026-11-22): 'kr' in cream spray letters with an ink
outline, the 0 brand pink (#ff4f9a) with its slash behind it, overspray and a few drips. Deterministic (seeded).
Usage: python3 tools/art/garage-graffiti.py <out.png> [preview-plate.jpg preview-out.png]"""
import sys, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

W, H = 640, 320
FONT = "unity/Assets/Hardlight/Resources/Fonts/Bangers-Regular.ttf"
CREAM, PINK, INK = (236, 226, 214), (255, 79, 154), (14, 12, 22)

def layer():
    return Image.new("L", (W, H), 0)

def draw():
    rnd = random.Random(7)
    f = ImageFont.truetype(FONT, 230)
    kr, zero = layer(), layer()
    ImageDraw.Draw(kr).text((70, 40), "kr", font=f, fill=255)
    kw = ImageDraw.Draw(kr).textbbox((70, 40), "kr", font=f)[2]
    zx = kw + 6
    ImageDraw.Draw(zero).text((zx, 40), "0", font=f, fill=255)
    zb = ImageDraw.Draw(zero).textbbox((zx, 40), "0", font=f)
    slash = layer()   # the slash sits behind the 0: it shows through the counter and sticks out past the ring
    ImageDraw.Draw(slash).line([(zb[0] - 10, zb[3] + 8), (zb[2] + 10, zb[1] - 6)], fill=255, width=20)
    slash = ImageChops.subtract(slash, zero)
    # drips under a few letter feet
    drips = layer(); d = ImageDraw.Draw(drips)
    for x, y, n in [(110, 255, 34), (205, 258, 22), (zx + 40, 262, 40), (zx + 95, 256, 18)]:
        d.line([(x, y - 10), (x, y + n)], fill=255, width=7); d.ellipse([x - 6, y + n - 6, x + 6, y + n + 6], fill=255)
    letters = ImageChops.lighter(ImageChops.lighter(kr, zero), slash)
    left = Image.new("L", (W, H), 0); ImageDraw.Draw(left).rectangle([0, 0, zx - 4, H], fill=255)   # a drip takes its letter's paint
    cream = ImageChops.lighter(kr, ImageChops.multiply(drips, left))
    pink = ImageChops.lighter(ImageChops.lighter(zero, slash), ImageChops.subtract(drips, left))
    outline = letters.filter(ImageFilter.MaxFilter(11))
    spray = ImageChops.lighter(letters, drips).filter(ImageFilter.MaxFilter(25)).filter(ImageFilter.GaussianBlur(14))
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    # overspray: a soft pink haze round the 0, a cream one round kr, then the ink outline, then the fills
    haze = Image.new("RGBA", (W, H), PINK + (0,)); haze.putalpha(Image.eval(spray, lambda v: int(v * 0.35)))
    out = Image.alpha_composite(out, haze)
    ink = Image.new("RGBA", (W, H), INK + (0,)); ink.putalpha(ImageChops.lighter(outline, drips.filter(ImageFilter.MaxFilter(9))))
    out = Image.alpha_composite(out, ink)
    for col, m in [(CREAM, cream), (PINK, pink)]:
        lay = Image.new("RGBA", (W, H), col + (0,)); lay.putalpha(m.filter(ImageFilter.GaussianBlur(1.2))); out = Image.alpha_composite(out, lay)
    # wear: a soft noise takes paint off in patches, so the shutter's slats read through
    noise = Image.effect_noise((W // 8, H // 8), 60).resize((W, H), Image.BICUBIC)
    a = out.getchannel("A"); out.putalpha(ImageChops.multiply(a, Image.eval(noise, lambda v: max(185, min(255, v + 110)))))
    # speckle: a few dots of overspray and paint wear (the wall shows through)
    px = out.load()
    for _ in range(2600):
        x, y = rnd.randrange(W), rnd.randrange(H)
        r, g, b, a = px[x, y]
        if a > 200 and rnd.random() < 0.12: px[x, y] = (r, g, b, int(a * 0.55))
        elif a == 0 and spray.getpixel((x, y)) > 40: px[x, y] = PINK + (90,)
    return out.rotate(7, resample=Image.BICUBIC, expand=False)

if __name__ == "__main__":
    img = draw(); img.save(sys.argv[1], optimize=True)
    if len(sys.argv) > 3:
        plate = Image.open(sys.argv[2]).convert("RGBA")
        U, V, SW = float(sys.argv[4]), float(sys.argv[5]), float(sys.argv[6])   # centre u, v (from the foot) and width share
        w = int(plate.width * SW); h = int(w * H / W); dec = img.resize((w, h), Image.LANCZOS)
        dec.putalpha(Image.eval(dec.getchannel("A"), lambda v: int(v * 0.82)))
        plate.alpha_composite(dec, (int(U * plate.width - w / 2), int((1 - V) * plate.height - h / 2)))
        plate.convert("RGB").save(sys.argv[3])
