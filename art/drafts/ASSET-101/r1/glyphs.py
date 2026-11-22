"""Undercity sign script, built by rule (0 CU). Deterministic: python3 glyphs.py [seed]
Each glyph sits on a 3x3 node grid and is made of: one hook (two legs meeting at a
rounded corner), one detached slash (a 45 degree bar that touches nothing), and one or
two dots. Rules that keep it away from real scripts: no closed shapes, no stroke
crossings, never two parallel uprights (H, N, U, M), the slash is always diagonal and
always detached, at least one dot. Writes glyphs.svg, candidates.png."""
import random, sys, itertools
from PIL import Image, ImageDraw
seed = int(sys.argv[1]) if len(sys.argv) > 1 else 22
R = random.Random(seed)
N = [(x, y) for y in range(3) for x in range(3)]
def hooks():
    out = []
    for c in N:
        for dx, dy in [(1,0),(-1,0)]:
            for ex, ey in [(0,1),(0,-1)]:
                for la in (1, 2):
                    for lb in (1, 2):
                        a = (c[0]+dx*la, c[1]); b = (c[0], c[1]+ey*lb)
                        if a in N and b in N and la != lb: out.append((a, c, b))
    return out
def slashes():
    out = []
    for a in N:
        for d in [(1,1),(1,-1)]:
            b = (a[0]+d[0], a[1]+d[1])
            if b in N: out.append((a, b))
    return out
def pts_on(seg):
    (x0,y0),(x1,y1) = seg; n = max(abs(x1-x0), abs(y1-y0))
    return {(x0+(x1-x0)*i//n, y0+(y1-y0)*i//n) for i in range(n+1)}
def make():
    seen, out = set(), []
    H, S = hooks(), slashes()
    combos = [(h, s) for h in H for s in S]
    R.shuffle(combos)
    for h, s in combos:
        hp = pts_on((h[0], h[1])) | pts_on((h[1], h[2]))
        sp = pts_on(s)
        if hp & sp: continue
        # slash must not cross a hook leg between nodes
        mid = ((s[0][0]+s[1][0])/2, (s[0][1]+s[1][1])/2)
        if any(abs(mid[0]-(p[0]+q[0])/2) < .01 and abs(mid[1]-(p[1]+q[1])/2) < .01 for p, q in [(h[0],h[1]),(h[1],h[2])]): continue
        free = [n for n in N if n not in hp and n not in sp]
        if not free: continue
        k = R.choice([1, 1, 2]) if len(free) > 1 else 1
        dots = tuple(sorted(R.sample(free, k)))
        key = (h, s, dots)
        if key in seen: continue
        seen.add(key); out.append(key)
        if len(out) == 48: break
    return out
def svg_glyph(g, ox, oy, u, w, col):
    h, s, dots = g; P = lambda p: (ox + p[0]*u, oy + p[1]*u)
    a, c, b = map(P, h); r = u*0.45
    ua = ((a[0]-c[0])/max(abs(a[0]-c[0]),1e-9), 0); ub = (0, (b[1]-c[1])/max(abs(b[1]-c[1]),1e-9))
    p1 = (c[0]+ua[0]*r, c[1]); p2 = (c[0], c[1]+ub[1]*r)
    d = f'M{a[0]:.1f},{a[1]:.1f} L{p1[0]:.1f},{p1[1]:.1f} Q{c[0]:.1f},{c[1]:.1f} {p2[0]:.1f},{p2[1]:.1f} L{b[0]:.1f},{b[1]:.1f}'
    s0, s1 = P(s[0]), P(s[1])
    o = f'<path d="{d}" fill="none" stroke="{col}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'
    o += f'<line x1="{s0[0]:.1f}" y1="{s0[1]:.1f}" x2="{s1[0]:.1f}" y2="{s1[1]:.1f}" stroke="{col}" stroke-width="{w}" stroke-linecap="round"/>'
    for q in dots:
        x, y = P(q); o += f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{w*0.62:.1f}" fill="{col}"/>'
    return o
def pil_glyph(dr, g, ox, oy, u, w, col):
    h, s, dots = g; P = lambda p: (ox + p[0]*u, oy + p[1]*u)
    a, c, b = map(P, h)
    for p, q in [(a, c), (c, b), (P(s[0]), P(s[1]))]:
        dr.line([p, q], fill=col, width=w)
        for e in (p, q): dr.ellipse([e[0]-w/2, e[1]-w/2, e[0]+w/2, e[1]+w/2], fill=col)
    for q in dots:
        x, y = P(q); rr = w*0.62; dr.ellipse([x-rr, y-rr, x+rr, y+rr], fill=col)
if __name__ == '__main__':
    G = make(); cols, cell, u, w = 8, 150, 38, 13
    rows = (len(G)+cols-1)//cols
    im = Image.new('RGB', (cols*cell, rows*cell), (22, 20, 48)); dr = ImageDraw.Draw(im)
    svg = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {cols*cell} {rows*cell}"><rect width="100%" height="100%" fill="#161430"/>']
    for i, g in enumerate(G):
        ox = (i % cols)*cell + (cell-2*u)/2; oy = (i//cols)*cell + (cell-2*u)/2
        pil_glyph(dr, g, ox, oy, u, w, (255, 176, 46)); svg.append(svg_glyph(g, ox, oy, u, w, '#ffb02e'))
        dr.text(((i % cols)*cell+6, (i//cols)*cell+4), str(i), fill=(120, 120, 160))
    svg.append('</svg>'); open('candidates.svg', 'w').write('\n'.join(svg)); im.save('candidates.png')
    import json; json.dump([[list(map(list, g[0])), list(map(list, g[1])), list(map(list, g[2]))] for g in G], open('candidates.json', 'w'))
    print(len(G))
