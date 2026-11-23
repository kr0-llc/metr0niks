#!/usr/bin/env python3
"""Labelled top-down of the Undercity map (Undercity pass C; coordinator 2026-11-23).

    python3 tools/maps/undercity_topdown.py OUT.png [--under grid.ppm] [--level level.json]

Draws Resources/Maps/undercity.json with PIL: kit buildings coloured by role and shaded by height (scalePct applied), streets, alleys,
yards, the market and the walled block's gate street, the bands and a scale bar. --under is a top-down of the built voxel grid (ink colour
shaded by height, 1 px a metre) laid under the map for what RaidGen still draws (avenue, deck, podium, uplink area); --level is a JSON of
the built level's marks and landmarks (insertion, vaults, relays, terminal, hospital, metro): both come from a level build (the sim's
RaidLevel), so the labels sit where the game puts them. North (high z) is up.
"""
import json, os, re, sys
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
MAP = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Resources', 'Maps', 'undercity.json')
GCS = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Gen', 'Kit', 'UcKitShapes.g.cs')
S = 3   # pixels a metre: 768 x 512 m -> 2304 x 1536

args = sys.argv[1:]
out = args[0]
under = args[args.index('--under') + 1] if '--under' in args else None
level = json.load(open(args[args.index('--level') + 1])) if '--level' in args else None

SH = {}
for m in re.finditer(r'Key = "([^"]+)", Mesh = "[^"]*", Role = UcKitRole\.(\w+), W = (\d+), D = (\d+), H = (\d+)', open(GCS).read()):
    k, role, w, d, h = m.groups(); SH[k.split('/')[-1]] = (role, int(w), int(d), int(h))
M = json.load(open(MAP))
L, D = M['bounds']['L'], M['bounds']['D']
slumMid, avA, avB, podX = M['bands']

def sc(n, p): return n if p == 100 else (n * p + 50) // 100
def px(x, z): return (x * S, (D - z) * S)
def rect(dr, x, z, w, d, **kw): dr.rectangle([x * S, (D - z - d) * S, (x + w) * S - 1, (D - z) * S - 1], **kw)

img = Image.new('RGB', (L * S, D * S + 90), (34, 34, 40))
if under:
    u = Image.open(under).convert('RGB').resize((L * S, D * S), Image.NEAREST)
    u = Image.blend(u, Image.new('RGB', u.size, (34, 34, 40)), 0.45)
    img.paste(u, (0, 0))
dr = ImageDraw.Draw(img, 'RGBA')
try:
    F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 26)
    f = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 18)
except OSError:
    F = f = ImageFont.load_default()

# open ground on purpose
KIND = {'street': (70, 70, 84, 255), 'plaza': (120, 104, 70, 255), 'yard': (58, 66, 52, 255), 'alley': (52, 52, 62, 255)}
for r in M['streets']:
    if r['kind'] == 'street' and r['x'] == 0 and r['w'] == L: rect(dr, 0, r['z'], avA - 4, r['d'], fill=KIND['street'])
    elif r['kind'] == 'street' and r['d'] == D: rect(dr, r['x'], 0, r['w'], D, fill=KIND['street']) if r['x'] < avA else rect(dr, r['x'], 0, r['w'], D, fill=(70, 70, 84, 150))
    else: rect(dr, r['x'], r['z'], r['w'], r['d'], fill=KIND.get(r['kind'], KIND['yard']))
INKC = {'Ochre': (214, 167, 92), 'AwnTeal': (79, 143, 138), 'Indigo': (90, 95, 138), 'Cream': (241, 230, 208), 'Slate': (138, 147, 163), 'Stone': (217, 214, 208)}
for p in M.get('prims', []):
    if p['y'] == 12 and p['x'] < avA - 20: continue
    if p['x'] >= avB: rect(dr, p['x'], p['z'], p['w'], p['d'], fill=INKC.get(p['ink'], (150, 150, 150)) + (255,))   # containers and cars
    else: rect(dr, p['x'], p['z'], p['w'], p['d'], fill=(110, 120, 140, 255))   # the kerb lots (State)

ROLE = {'Shanty': (214, 167, 92), 'Tenement': (196, 120, 84), 'Tower': (90, 200, 190), 'Walled': (170, 110, 160), 'Megablock': (130, 145, 175)}
for l in M['lots']:
    piece = l['shape'].split('/')[-1]; role, w, d, h = SH[piece]; p = l.get('scalePct', 100)
    w, d, h = sc(w, p), sc(d, p), sc(h, p)
    if l['rot'] % 2: w, d = d, w
    c = ROLE[role]; k = 0.45 + 0.55 * min(1.0, h / 80.0)
    rect(dr, l['x'], l['z'], w, d, fill=tuple(int(v * k) for v in c) + (255,), outline=(20, 20, 24, 255))

for p in M.get('prims', []):
    if p['y'] == 12 and p['x'] < avA - 20: rect(dr, p['x'], p['z'], p['w'], p['d'], fill=(250, 240, 220, 200), outline=(255, 255, 255, 255), width=3)   # gateways
def label(x, z, text, col=(255, 255, 255), big=False, dx=6, dy=-14):
    X, Y = px(x, z); fnt = F if big else f
    dr.text((X + dx + 2, Y + dy + 2), text, font=fnt, fill=(0, 0, 0, 220)); dr.text((X + dx, Y + dy), text, font=fnt, fill=col)
def dot(x, z, col, r=9):
    X, Y = px(x, z); dr.ellipse([X - r, Y - r, X + r, Y + r], fill=col, outline=(0, 0, 0))

# landmarks from the map
mk = next(r for r in M['streets'] if r['kind'] == 'plaza' and r['w'] == 48)
label(mk['x'] + 2, mk['z'] + mk['d'] // 2, 'MARKET SQUARE', (255, 230, 160), True, 0, -12)
gate = [r for r in M['streets'] if r['kind'] == 'street' and r['x'] == 234]
if gate: label(gate[0]['x'] - 24, gate[0]['z'] + gate[0]['d'] // 2 + 6, 'WALLED BLOCK', (240, 190, 240), True, 0, -12)
label(avA + 16, D - 10, 'OVERPASS (deck 14 m)', (200, 210, 255), True, 0, 0)
for r in M.get('ramps', []): label(r['x'], r['z'] + 20, 'west ramp', (200, 210, 255), False, -8, 0)
label(20, D - 4, 'BAND 1  low slum', (230, 230, 230), False, 0, 0); label(slumMid + 4, D - 4, 'BAND 2  tall slum', (230, 230, 230), False, 0, 0)
label(avB + 4, D - 4, 'BAND 4  megablocks', (230, 230, 230), False, 0, 0); label(podX + 4, D - 4, 'BAND 5  podium', (230, 230, 230), False, 0, 0)
for x in (slumMid, avA, avB, podX): dr.line([px(x, 0), px(x, D)], fill=(255, 255, 255, 70), width=2)

if level:
    h = level['hospital']; rect(dr, h[0], h[1], h[2], h[3], outline=(120, 255, 240, 255), width=4); label(h[0], h[1] + h[3], 'HOSPITAL', (120, 255, 240), True, 0, -30)
    st = level['station']; rect(dr, st[0], 0, st[2], D, outline=(160, 220, 255, 255), width=4); label(st[0] - 60, 40, 'METRO', (160, 220, 255), True, 0, 0)
    e = level['extract']; R = level['extractR']; X, Y = px(e[0], e[2])
    dr.ellipse([X - R * S, Y - R * S, X + R * S, Y + R * S], outline=(255, 79, 154, 255), width=4)
    tiers = {}
    for m in level['marks']:
        if m['k'] == 'Insert': dot(m['x'] + 6, m['z'], (255, 79, 154)); label(m['x'] + 6, m['z'], 'INSERTION', (255, 140, 190), True)
        elif m['k'] == 'Extract': dot(m['x'], m['z'], (255, 79, 154), 12); label(m['x'], m['z'], 'UPLINK (terminal)', (255, 140, 190), True)
        elif m['k'] == 'Vault':
            b = m['h'] if m['h'] > 0 else 5; dot(m['x'], m['z'], (255, 50, 50)); label(m['x'], m['z'], f'VAULT b{b}' if b < 5 else 'VAULT uplink', (255, 120, 120), False)
        elif m['k'] == 'Relay' and not M.get('relays'):
            dot(m['x'], m['z'], (68, 224, 255), 7)

for r_ in M.get('relays', []):
    t_ = 'relay ' + r_.get('id', '?')
    dot(r_['x'], r_['z'], (68, 224, 255), 9); label(r_['x'], r_['z'], t_, (140, 235, 255), False, 10 if r_['x'] < 680 else -int(dr.textlength(t_, font=f)) - 14, 2)
gates = [p for p in M.get('prims', []) if p['y'] == 12 and p['x'] < avA - 20]
if gates: label(gates[0]['x'], gates[0]['z'], 'gateway', (255, 250, 235), False, 0, -22)
diag = [r for r in M['streets'] if r['kind'] == 'street' and r['d'] == 4]
if diag: d_ = diag[len(diag) // 4]; label(d_['x'] + 2, d_['z'], 'MARKET CUT', (230, 230, 255), True, 0, 0)
for r in M['streets']:
    if r['kind'] == 'plaza' and r['w'] == 20 and r['d'] == 18: label(r['x'] + 1, r['z'] + 13, 'plaza', (255, 230, 160), False, 0, 0)
fr = [r for r in M['streets'] if r['kind'] == 'yard' and r['x'] >= avB]
for r in fr[:1]: label(r['x'] + 4, r['z'] + r['d'] // 2, 'freight yard', (255, 230, 160), False, 0, 0)

# roof routes: each step outlined, its standing height, the route's number on its first and last step
steps = [l for l in M.get('landmarks', []) if l['kind'] == 'roofstep']
for i, st in enumerate(steps):
    rect(dr, st['x'], st['z'], st['w'], st['d'], outline=(120, 255, 120, 255), width=4)
    X, Y = px(st['x'] + st['w'] // 2, st['z'] + st['d'] // 2)
    dr.text((X - 10, Y - 10), str(st['y']), font=f, fill=(200, 255, 200))
    nxt = steps[i + 1] if i + 1 < len(steps) and steps[i + 1]['r'] == st['r'] else None
    if nxt: dr.line([px(st['x'] + st['w'] // 2, st['z'] + st['d'] // 2), px(nxt['x'] + nxt['w'] // 2, nxt['z'] + nxt['d'] // 2)], fill=(120, 255, 120, 200), width=3)
    if i == 0 or steps[i - 1]['r'] != st['r']: label(st['x'], st['z'], f"ROOF ROUTE {st['r']}", (150, 255, 150), True, 0, 8)
for r in M['streets']:
    if r['kind'] == 'alley' and r['w'] == 14: label(r['x'] - 2, r['z'] + r['d'] // 2, 'lane', (220, 220, 255), False, 0, 0)

# scale bar and legend
y0 = D * S + 20
dr.rectangle([30, y0, 30 + 100 * S, y0 + 14], fill=(240, 240, 240)); dr.rectangle([30 + 50 * S, y0, 30 + 100 * S, y0 + 14], fill=(90, 90, 90))
dr.text((30, y0 + 20), '0', font=f, fill=(240, 240, 240)); dr.text((30 + 50 * S - 10, y0 + 20), '50', font=f, fill=(240, 240, 240)); dr.text((30 + 100 * S - 30, y0 + 20), '100 m', font=f, fill=(240, 240, 240))
x = 30 + 100 * S + 60
for name, c in [('shop', ROLE['Shanty']), ('tenement', ROLE['Tenement']), ('tower', ROLE['Tower']), ('walled', ROLE['Walled']), ('megablock', ROLE['Megablock']),
                ('street', KIND['street'][:3]), ('plaza', KIND['plaza'][:3]), ('yard', KIND['yard'][:3]), ('alley', KIND['alley'][:3]), ('kerb lot', (110, 120, 140)), ('gateway', (250, 240, 220)), ('roof step (m)', (120, 255, 120))]:
    dr.rectangle([x, y0, x + 24, y0 + 24], fill=c, outline=(0, 0, 0)); dr.text((x + 30, y0 + 2), name, font=f, fill=(230, 230, 230)); x += 30 + int(dr.textlength(name, font=f)) + 24
dr.text((30, y0 + 46), f'Undercity, pass C: {L} x {D} m, {len(M["lots"])} kit buildings (brighter = taller; 372 at 1:1 before the 2x slum, streets and plazas), '
        f'{len(M.get("relays", []))} relays (all needed, GDD-D197), {len(set(l["r"] for l in M.get("landmarks", []) if l["kind"] == "roofstep"))} roof routes, '
        f'{len(gates)} gateways, {sum(1 for p in M.get("prims", []) if p["x"] >= avB)} containers and cars in band 4. North is up.', font=f, fill=(200, 200, 200))
img.save(out)
print(out, img.size)
