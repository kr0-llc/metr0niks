#!/usr/bin/env python3
"""Draws five isometric (2:1 dimetric) voxel cityscape concept sketches as SVG.
Seeded, so output is reproducible. Run: python3 generate.py
Each concept is a list of boxes (x, y, z, w, d, h, colour) on a 40 x 26 cell grid,
1 cell = 1 world unit (the map is 216 x 48 m, so a sketch shows about a 5th of it)."""
import random, math, colorsys

PINK = "#ff4f9a"
TW, TH, ZH = 20, 10, 11  # half tile width/height in px, px per z unit

def shade(hexc, f):
    r, g, b = (int(hexc[i:i+2], 16) / 255 for i in (1, 3, 5))
    h, l, s = colorsys.rgb_to_hls(r, g, b)
    l = max(0, min(1, l * f))
    r, g, b = colorsys.hls_to_rgb(h, l, s)
    return "#%02x%02x%02x" % (round(r*255), round(g*255), round(b*255))

def proj(x, y, z, ox, oy):
    return ox + (x - y) * TW, oy + (x + y) * TH - z * ZH

def box(x, y, z, w, d, h, c):
    return dict(x=x, y=y, z=z, w=w, d=d, h=h, c=c)

def render(boxes, W, D, title, sub, bg, notes, out, glow=None):
    ox = D * TW + 40
    oy = 150
    width = (W + D) * TW + 80
    height = (W + D) * TH + 150 + 14 * ZH + 150
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}" width="{width}" height="{height}" font-family="monospace">',
         f'<rect width="{width}" height="{height}" fill="{bg[0]}"/>',
         f'<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{bg[0]}"/><stop offset="1" stop-color="{bg[1]}"/></linearGradient></defs>',
         f'<rect width="{width}" height="{height}" fill="url(#g)"/>']
    # ground plate
    pts = [proj(0, 0, 0, ox, oy), proj(W, 0, 0, ox, oy), proj(W, D, 0, ox, oy), proj(0, D, 0, ox, oy)]
    s.append('<polygon points="%s" fill="%s" opacity="0.5"/>' % (" ".join(f"{a:.1f},{b:.1f}" for a, b in pts), bg[2]))
    for b in sorted(boxes, key=lambda b: (-1 if b["w"] >= W else b["x"] + b["w"] / 2 + b["y"] + b["d"] / 2, b["z"])):
        x, y, z, w, d, h, c = (b[k] for k in "xyzwdhc")
        top = [proj(x, y, z+h, ox, oy), proj(x+w, y, z+h, ox, oy), proj(x+w, y+d, z+h, ox, oy), proj(x, y+d, z+h, ox, oy)]
        # visible faces: right face (x+w side... front-right), left face (y+d side... front-left)
        right = [proj(x+w, y, z+h, ox, oy), proj(x+w, y+d, z+h, ox, oy), proj(x+w, y+d, z, ox, oy), proj(x+w, y, z, ox, oy)]
        left = [proj(x, y+d, z+h, ox, oy), proj(x+w, y+d, z+h, ox, oy), proj(x+w, y+d, z, ox, oy), proj(x, y+d, z, ox, oy)]
        def P(p, col):
            s.append('<polygon points="%s" fill="%s" stroke="%s" stroke-width="0.6" stroke-linejoin="round"/>' % (
                " ".join(f"{a:.1f},{b:.1f}" for a, b in p), col, shade(col, 0.7)))
        P(left, shade(c, 0.78)); P(right, shade(c, 0.58)); P(top, c)
    if glow:
        for (gx, gy, gz, gc) in glow:
            px, py = proj(gx, gy, gz, ox, oy)
            s.append(f'<circle cx="{px:.1f}" cy="{py:.1f}" r="2.2" fill="{gc}"/>')
    # title block
    s.append(f'<text x="30" y="46" font-size="26" fill="#f2f2f2" font-weight="bold">{title}</text>')
    s.append(f'<text x="30" y="72" font-size="14" fill="#b8b8c8">{sub}</text>')
    for i, n in enumerate(notes):
        s.append(f'<text x="30" y="{height - 20 - (len(notes)-1-i)*20}" font-size="13" fill="#d0d0dc">{n}</text>')
    s.append(f'<text x="{width-30}" y="46" font-size="18" fill="#f2f2f2" text-anchor="end">Metr<tspan fill="{PINK}">0</tspan>niks</text>')
    s.append('</svg>')
    open(out, "w").write("\n".join(s))

def pal(*cs): return list(cs)

# A. Overpass Canyon: dense low shacks either side of a road deck on pillars (the current map, stylised)
def concept_a():
    r = random.Random(1); B = []; W, D = 40, 26
    B.append(box(0, 0, 0, W, D, 0.2, "#4a4650"))
    for x in range(0, W, 5):  # shacks
        for yy in list(range(1, 8, 4)) + list(range(18, 25, 4)):
            if r.random() < .8:
                h = r.choice([2, 3, 3, 4, 5]); c = r.choice(["#a65b3d", "#c99a4a", "#6d7480", "#8a4a3a"])
                B.append(box(x+0.5, yy, 0.2, 4, 3, h, c)); B.append(box(x+0.5, yy, 0.2+h, 4, 3, 0.3, "#3b8aa8"))
    B.append(box(0, 10, 4.6, W, 6, 0.4, "#3d3d46"))  # deck
    B.append(box(0, 12.9, 5.0, W, 0.2, 0.15, "#e8c43a"))
    for x in range(3, W, 10):
        for yy in (11, 14):
            B.append(box(x, yy, 0.2, 1.4, 1.4, 4.4, "#8f8f98"))
    B.append(box(16, 4, 0.2, 1, 1, 5, "#5a5a66")); B.append(box(22, 4, 0.2, 1, 1, 5, "#5a5a66"))
    B.append(box(15.5, 3.5, 5.2, 7.5, 2, 3, "#4f8fb0"))  # water tower tank
    return B, W, D, [(x, 3, 3, "#44e0ff") for x in range(2, 38, 6)]

# B. Hillside Terraces: noise heightfield stacked in terraces, houses clinging on
def concept_b():
    r = random.Random(2); B = []; W, D = 40, 26
    for x in range(W):
        for y in range(D):
            n = 3 + 3*math.sin(x*.25) + 2*math.cos(y*.3 + x*.1) + y*.18
            h = max(1, int(n)); c = "#7a6a58" if h < 5 else "#5d6f5a"
            B.append(box(x, y, 0, 1, 1, h, c))
            if r.random() < .22 and h > 2:
                B.append(box(x+.1, y+.1, h, .8, .8, r.choice([1, 2, 2, 3]), r.choice(["#d86b4a", "#e8b04a", "#4fa3a5", "#c94f7a"])))
    return B, W, D, []

# C. Glass Grid: tall towers on a street grid, neon windows
def concept_c():
    r = random.Random(3); B = []; W, D = 40, 26
    B.append(box(0, 0, 0, W, D, 0.2, "#2a2f45"))
    for bx in range(1, W-3, 6):
        for by in range(1, D-3, 6):
            h = r.choice([3, 5, 7, 9, 12, 14]); c = r.choice(["#3a5f9e", "#4a78c0", "#6a8fd0", "#55627f"])
            B.append(box(bx, by, 0.2, 4, 4, h, c))
            if h > 8: B.append(box(bx+1, by+1, 0.2+h, 2, 2, 2, shade(c, 1.2)))
            B.append(box(bx-.1, by-.1, 0.2+h, 4.2, 4.2, .25, PINK if r.random() < .4 else "#44e0ff"))
    B.append(box(18, 12, 0.2, 1, 1, 8, "#555566")); B.append(box(24, 12, 0.2, 1, 1, 8, "#555566"))
    B.append(box(17, 11.8, 8.2, 8, .5, 4, PINK))  # billboard
    return B, W, D, []

# D. Ring Ruins: open arena in the middle, collapsed rubble ring, intact city at the rim
def concept_d():
    r = random.Random(4); B = []; W, D = 40, 26; cx, cy = 20, 13
    B.append(box(0, 0, 0, W, D, 0.2, "#4b4a40"))
    for x in range(W):
        for y in range(D):
            d = math.hypot((x-cx)/1.5, y-cy)
            if d < 6: continue
            if d < 6.6 and abs(math.atan2(y-cy, (x-cx)/1.5)*3 % 2) < .3:
                B.append(box(x, y, .2, 1, 1, .15, "#e8c43a")); continue
            if d < 9: h = r.choice([0, 0, 1, 1, 2]); c = "#8a8070"
            elif d < 12: h = r.choice([1, 2, 3, 4, 6, 3]); c = r.choice(["#6d7480", "#a65b3d", "#8a8070"])
            else: h = r.choice([4, 6, 8, 10, 6]); c = r.choice(["#5a6070", "#7a5a50", "#6a7a8a"])
            if h: B.append(box(x, y, .2, 1, 1, h, c))
    for a in range(0, 360, 90):  # pylons
        px, py = cx + 7*math.cos(math.radians(a))*1.5, cy + 7*math.sin(math.radians(a))
        B.append(box(px, py, .2, 1.4, 1.4, 6, "#c99a4a"))
    return B, W, D, []

# E. Canal Districts: water channels, bridges, mid-rise blocks
def concept_e():
    r = random.Random(5); B = []; W, D = 40, 26
    B.append(box(0, 0, 0, W, D, 0.2, "#2f5d6e"))
    for bx in range(0, W, 10):
        for by in range(0, D, 9):
            w, d = 8, 6
            B.append(box(bx+1, by+1.5, .2, w, d, .6, "#7b7568"))
            for i in range(r.randint(2, 4)):
                x0, y0 = bx+1+r.randint(0, 5), by+1.5+r.randint(0, 3)
                h = r.choice([2, 3, 4, 5, 7]); c = r.choice(["#b86a4a", "#d8b86a", "#8a9aa6", "#a85a6a"])
                B.append(box(x0, y0, .8, 2.5, 2.5, h, c))
    for bx in range(9, W, 10):
        B.append(box(bx, 0, .5, 1, D, .35, "#bdb7a8"))  # bridges
    return B, W, D, [(x, 20, 1, "#ffd24a") for x in range(3, 38, 5)]

CONCEPTS = [
    ("01-overpass-canyon", "A. Overpass Canyon", "Shanty blocks on 3 m alleys either side of a road deck on pillars. Today's map, drawn as a skyline.",
     concept_a, ("#1f2330", "#2b2437", "#3a3646"),
     ["Generator: grid of lots, one deck spline, pillars every 12 m (the support rule)",
      "Why: it is the proven fight space. Cheapest to build, collapse hook is built in"]),
    ("02-hillside-terraces", "B. Hillside Terraces", "A noise heightfield cut into terraces, houses stacked on the slope. Verticality from the ground itself.",
     concept_b, ("#232a2a", "#1d2326", "#2a3330"),
     ["Generator: 2D noise heightfield, quantised to 1 m steps, houses placed by slope",
      "Why: heightfield chunks mesh fastest. Weak spot: little room under things to fall on"]),
    ("03-glass-grid", "C. Glass Grid", "Tall glass towers on a street grid, neon crowns, one billboard on legs. Perches on every corner.",
     concept_c, ("#141a2e", "#20183a", "#232a4a"),
     ["Generator: Manhattan block grid, tower height from a distance-to-centre falloff",
      "Why: strongest silhouette and neon look. Needs LOD: tall towers hide the mech"]),
    ("04-ring-ruins", "D. Ring Ruins", "A cleared ring in the middle, rubble belt around it, intact city at the rim. The boss arena as a city.",
     concept_d, ("#26231c", "#2d2a20", "#3a372a"),
     ["Generator: radial rings: clear, rubble, mid-rise, towers (height rises with radius)",
      "Why: the camera sees the whole fight and the city falls inward. Best for the finale"]),
    ("05-canal-districts", "E. Canal Districts", "Mid-rise blocks on islands, canals and bridges. Water makes lanes the player must choose.",
     concept_e, ("#1a2830", "#1c3038", "#244650"),
     ["Generator: Voronoi islands, canal graph, bridges at graph crossings",
      "Why: chokepoints without walls. Cost: water rendering and mech wading rules are new"]),
]

if __name__ == "__main__":
    for fn, title, sub, f, bg, notes in CONCEPTS:
        B, W, D, glow = f()
        render(B, W, D, title, sub, bg, notes, fn + ".svg", glow)
        print(fn, len(B), "boxes")
