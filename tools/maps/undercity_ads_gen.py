"""The Undercity's ad groups, shopfront neon, corner wraps and poles (slice 3b-2 density pass, kr0 2026-12-07 "place them so it looks good like in the neon bundle demo scenes").

AN AUTHORING AID, NOT PART OF THE PIPELINE (kr0: map edits only by hand through tools/maps/undercity_compose.py). It was run once and its output was written into the ADS rows of undercity_compose.py as literal, hand-editable rows;
the compose script imports nothing from here. Use it to draft a new batch of rows, review them, and paste them into the ADS table. Everything here is street and wall logic, never camera framing: a group stands on a tall wall facade of a canyon or a lit street, a neon band piece on
a shop frontage's low rows, a pole on a kerb footing, a corner wrap on a junction's outer building corner. The wall table (undercity_ad_walls.json, written by the explicit scan
HardlightUndercityAdWallScan from the real voxels) says which cells are solid face, where the floor in front is and how tall the unbroken wall is; `fits` repeats UndercityAdSites.WallBoard on
it, so a box accepted here is a box the sim-tier tests accept. Deterministic: no random, fixed sweeps.
"""
import json, math, os

HERE = os.path.dirname(os.path.abspath(__file__))
D = json.load(open(os.path.join(HERE, 'undercity_ad_walls.json')))
CELLS = {}
for w_ in D['walls']:
    m_ = CELLS.setdefault((w_['st'], w_['d'], w_['p']), {})
    for c0_, c1_, f_, low_, t_ in w_['s']:
        for c_ in range(c0_, c1_ + 1): m_[c_] = (f_, low_, t_)
WIDTH = dict(blade=3, blade_n=1.5, wall_v=4, wall_w=8, wall_u=12, wall_s=5, wall_t=8, wall_p=3, neon=4, corner_v=3, corner_w=6, mast_v=3, mast_s=4)
HEIGHT = dict(blade=8, blade_n=4, wall_v=8, wall_w=4, wall_u=3, wall_s=5, wall_t=16, wall_p=3, neon=1.5, corner_v=6, corner_w=3, mast_v=6, mast_s=4)
ALONGX = {'z87': True, 'z195': True, 'z301': True, 'z408': True, 'x440': False, 'avenue': False}
AXIS = {'z87': 97, 'z195': 205, 'z301': 311, 'z408': 418, 'x440': 450, 'avenue': 347}
DX, DZ = (1, -1, 0, 0), (0, 0, 1, -1)
RINGS = D['rings']; AVA, AVB = D['avenue']
# the streets the density pass works on (kr0 and the city-planner's classes): canyon = the megacorp downtown, lit = the secondary arterials, calm = left alone
CANYON = {'x440': (117, 301), 'z195': (185, 440)}
LIT = {'z301': [(20, 500)], 'z408': [(20, 500)], 'avenue': [(20, 500)], 'x440': [(20, 117), (301, 500)], 'z195': [(20, 185), (440, 500)]}
CANYON_SPACING, LIT_SPACING = 27, 66
PATCH_HALF = 7.5


def facing_planes(st, d):
    """The planes whose boards face the street: a +z or +x board on the side before its axis, a -z or -x board on the far side (and 9 m or more off the axis)."""
    ax = AXIS[st]
    return sorted(p for (s, dd, p) in CELLS if s == st and dd == d and ((d in (0, 2) and p <= ax - 9) or (d in (1, 3) and p >= ax + 9)))


ALONG = dict(blade=1, blade_n=1)   # a blade's footprint on its wall is one cell; WIDTH is its reach out over the street
BLADE_REACH = {'blade': 3, 'blade_n': 1.5}


LANE = {'avenue': 41}


def lane_half(st): return LANE.get(st, 8)


def blade_y(st, p, f):
    """A blade's bottom over the floor in front: 9 m when its whole 3 m reach stays outside the lane, 11 m when it reaches over it."""
    return f + (11 if abs(p - AXIS[st]) - 3 < lane_half(st) else 9)


def along_w(m): return ALONG.get(m, WIDTH[m])


def cell(key, c): return CELLS.get(key, {}).get(c)


def fits(key, c, w, y, h, neon=False):
    """UndercityAdSites.WallBoard (not a plate) on the wall table: solid face over the board, a cell of wall past each end, 1.5 m of wall over it, at most 70 percent of its run and of the height."""
    lo = math.floor(c - w * 0.5 + 1e-3); hi = math.ceil(c + w * 0.5 - 1e-3) - 1
    y1 = y + math.ceil(h - 1e-3)
    def solid(cc):
        e = cell(key, cc)
        if e is None: return False
        f, low, t = e
        if y >= f + 8: return t >= y1
        if neon: return y >= f + 3 and low == 1 and y1 <= f + 8
        return False
    if not all(solid(cc) for cc in range(lo - 1, hi + 2)): return False
    a, b = (lo + hi) // 2, (lo + hi) // 2
    while b - a < 80 and solid(a - 1): a -= 1
    while b - a < 80 and solid(b + 1): b += 1
    run = b - a + 1
    if w > run * 0.7 + 1e-3: return False
    if neon:
        return True
    top = min(cell(key, cc)[2] for cc in range(lo, hi + 1))
    if top < y1 + 1.5: return False
    if h > 0.7 * top + 1e-3: return False
    return True


def run_at(key, c, y0, y1):
    def solid(cc):
        e = cell(key, cc)
        return e is not None and e[2] >= y1 and y0 >= e[0] + 8
    if not solid(c): return 0
    a = b = c
    while b - a < 80 and solid(a - 1): a -= 1
    while b - a < 80 and solid(b + 1): b += 1
    return b - a + 1


def flat(st, d, p, c): return (c, p) if ALONGX[st] else (p, c)


def in_rings(x, z, pad=1.0):
    for rx, rz, r in RINGS:
        if math.hypot(x - rx, z - rz) < r + pad: return True
    return False


def lane_ok(st, p, c):
    """The sim-tier lane test on a board's centre: not in the avenue, not in an east-west street's lane (z within 8 m of an axis), not in the x 440 street's lane."""
    x, z = (c, p) if ALONGX[st] else (p, c)
    if AVA < x < AVB: return False
    if ALONGX[st] and any(ax - 8 < z < ax + 8 for ax in (97, 205, 311, 418)): return False
    if not ALONGX[st] and 442 < x < 458: return False
    return True


class Placed:
    """Every site on the map so far (singles kept, groups and neon added): the conflict test of the generator."""
    def __init__(self, ads):
        self.boxes = []
        for a in ads: self.add(a)

    @staticmethod
    def along_of(a):
        if a['mount'].startswith('mast'): return (a['x'] + 0.5) if ALONGX.get(a['street'], True) else (a['z'] + 0.5)
        if a['dir'] >= 4: return a['x'] if ALONGX.get(a['street'], True) else a['z']
        return a['x'] if DX[a['dir']] == 0 else a['z']

    def add(self, a): self.boxes.append(a)

    def rect(self, a):
        """(dir, plane, along0, along1, y0, y1) of a wall box, else None."""
        if a['mount'].startswith(('mast', 'corner', 'sign')): return None
        w, h = along_w(a['mount']), HEIGHT[a['mount']]
        al = a['x'] if DX[a['dir']] == 0 else a['z']; pl = a['z'] if DX[a['dir']] == 0 else a['x']
        return (a['dir'], pl, al - w / 2, al + w / 2, a['y'], a['y'] + h)

    def clash(self, n, canyon):
        """True when the new site n overlaps a site of the same facade, or faces another within 40 m (a canyon allows it with the centres 8 m or more apart along the street)."""
        rn = self.rect(n)
        nx, nz = centre(n)
        for a in self.boxes:
            ra = self.rect(a)
            if rn and ra and rn[0] == ra[0] and abs(rn[1] - ra[1]) <= 4 and rn[2] < ra[3] + 0.5 and ra[2] < rn[3] + 0.5 and rn[4] < ra[5] + 0.5 and ra[4] < rn[5] + 0.5: return True
            if n['mount'] in ('neon', 'blade', 'blade_n') or a['mount'] in ('neon', 'blade', 'blade_n') or a.get('mount') == 'sign': continue
            if n.get('group') and n.get('group') == a.get('group'): continue
            if n['dir'] < 4 and a['dir'] < 4 and DX[n['dir']] + DX[a['dir']] == 0 and DZ[n['dir']] + DZ[a['dir']] == 0 and (DX[n['dir']] or DZ[n['dir']]):
                ax_, az_ = centre(a)
                if math.hypot(nx - ax_, nz - az_) < 40:
                    along_n = nx if ALONGX.get(n['street'], True) else nz
                    along_a = ax_ if ALONGX.get(n['street'], True) else az_
                    if not (is_canyon(n) and is_canyon(a) and abs(along_n - along_a) >= 8): return True
            if a['mount'].startswith('corner') and n['mount'].startswith('mast') and math.hypot(nx - centre(a)[0], nz - centre(a)[1]) < 12: return True
            if n['mount'].startswith('corner') and a['mount'].startswith('mast') and math.hypot(nx - centre(a)[0], nz - centre(a)[1]) < 12: return True
            if n['mount'].startswith('mast') and a['mount'].startswith('mast') and a['street'] == n['street'] and a['dir'] == n['dir'] and abs(Placed.along_of(a) - Placed.along_of(n)) < 24: return True
        return False


def is_canyon(a):
    """The sim-tier InCanyon: x 440 from z 117 to 301, the z 195 street from x 185 to 440."""
    al = Placed.along_of(a)
    return (a['street'] == 'x440' and 117 <= al <= 301) or (a['street'] == 'z195' and 185 <= al <= 440)


def centre(a):
    if a['mount'].startswith('mast'): return a['x'] + 0.5, a['z'] + 0.5
    return a['x'], a['z']


# (mount, along offset m, height above the group's first bottom, depth dp in decimetres); the first row is the anchor on the first bottom
TOWER = [('wall_t', -1, 0, 0), ('wall_v', 5, 0, 8), ('wall_p', 5, 9, 15), ('wall_p', 5, 13, 8), ('wall_w', 0, 17, 0), ('wall_p', 6, 17, 15)]
MID = [('wall_w', -2, 0, 0), ('wall_v', 4, 0, 10), ('wall_p', -4, 5, 5), ('wall_p', 0, 5, 0), ('wall_s', -1, 9, 5), ('wall_p', 4, 9, 15)]
LOW = [('wall_w', -2, 0, 0), ('wall_p', 4, 0, 10), ('wall_p', -4, 5, 5), ('wall_p', 1, 5, 0)]
STACK4 = [('wall_v', 0, 0, 0), ('wall_v', 0, 9, 0), ('wall_v', 0, 18, 0), ('wall_v', 0, 27, 0)]
STACK3 = STACK4[:3]
STACK2 = STACK4[:2]
STACKP = [('wall_p', 0, 0, 0), ('wall_p', 0, 4, 0), ('wall_p', 0, 8, 0)]
TEMPLATES = dict(tower=TOWER, mid=MID, low=LOW, stack4=STACK4, stack3=STACK3, stack2=STACK2, stackp=STACKP)
ORDER = ['tower', 'mid', 'stack4', 'low', 'stack3', 'stack2', 'stackp']


CENTRES = {}


def groups_on(street, d, rng, canyon, placed, out, spacing):
    st = street; planes = facing_planes(st, d)
    centres = CENTRES.setdefault((st, d), [])   # the groups placed on this facade (a canyon run and the lit run beside it share them)
    n = 0
    lo, hi = rng
    for c in range(lo, hi):
        if any(abs(c - cc) < spacing for cc in centres): continue
        for p in planes:
            if cell((st, d, p), c) is None: continue
            f = cell((st, d, p), c)[0]
            if f > 3: continue   # the floor in front is the street's: a wall over a lower roof does not face the street
            done = False
            for off_i, name in enumerate(ORDER[(n % 3) if canyon else 0:] + ORDER[:(n % 3) if canyon else 0]):
                t = TEMPLATES[name]
                blade = name.startswith('stack') and name != 'stackp' and abs(p - AXIS[st]) >= 11
                if blade: t = [('blade', u, v, dp) for (m, u, v, dp) in t]   # a blade out over the pavement (3 m out); on a nearer facade a flush stack
                y0 = blade_y(st, p, f) if blade else f + (9 if name.startswith('stack') else 8 + (c % 3 == 0))
                boxes = []; ok = True
                for gi, (m, u, v, dp) in enumerate(t):
                    cc = c + u; y = y0 + v; key = (st, d, p)
                    e = cell(key, cc)
                    if e is None or not fits(key, cc, along_w(m), y, HEIGHT[m]): ok = False; break
                    if m == 'wall_p' and abs(p - AXIS[st]) > 14: ok = False; break   # posters only on the facades on the street's own line
                    if gi == 0 and not 8 <= y - e[0] <= 14: ok = False; break
                    x, z = flat(st, d, p, cc)
                    if in_rings(x, z) or not lane_ok(st, p, cc): ok = False; break
                    dpe = max(0, min(dp, int((abs(p - AXIS[st]) - 8.0 - 0.6 - 0.05) * 10)))   # no board's front ever stands in the 16 m lane
                    boxes.append(dict(id='', mount=m, x=(cc if ALONGX[st] else p), y=y, z=(p if ALONGX[st] else cc), dir=d, street=st, group='', gi=gi, **({'dp': dpe} if dpe else {})))
                if not ok: continue
                # the patch: at most 60 percent of the wall run and a wall of at least 20 m for a cluster
                al0 = min(c + u - along_w(m) / 2 for (m, u, v, dp) in t); al1 = max(c + u + along_w(m) / 2 for (m, u, v, dp) in t)
                run = run_at((st, d, p), c, y0, y0 + 2)
                if al1 - al0 > 0.6 * max(run, 1) + 1e-3: continue
                gid = f'g-{st}-{d}-{c}'
                for b in boxes: b['group'] = gid; b['id'] = f'{gid}-{b["gi"] + 1}'
                if any(placed.clash(b, canyon) for b in boxes): continue
                for b in boxes: placed.add(b)
                out.extend(boxes); centres.append(c); n += 1; done = True
                break
            if done: break
    return n


def neon_band(street, d, rng, placed, out, step=12):
    st = street; planes = facing_planes(st, d)
    last = -99; n = 0
    for c in range(rng[0], rng[1]):
        if c - last < step: continue
        for p in planes:
            e = cell((st, d, p), c)
            if e is None or e[1] != 1 or e[0] > 3: continue
            y = e[0] + 4
            if not fits((st, d, p), c, 4, y, 1.5, neon=True): continue
            x, z = flat(st, d, p, c)
            if in_rings(x, z) or not lane_ok(st, p, c): continue
            b = dict(id=f'n-{st}-{d}-{c}', mount='neon', x=(c if ALONGX[st] else p), y=y, z=(p if ALONGX[st] else c), dir=d, street=st)
            if placed.clash(b, True): continue
            placed.add(b); out.append(b); last = c; n += 1
            break
    return n


def poles(street, rng, spacing, placed, out, boards, per_side=False):
    n = 0; last = {}
    for m in D['masts']:
        st = m['st']
        if st != street: continue
        c = m['z'] if ALONGX[st] is False else m['x']
        if not rng[0] <= c < rng[1]: continue
        key = ((m['x'] if not ALONGX[st] else m['z']) < AXIS[st]) if per_side else 0   # one pole every `spacing` m on a street (a canyon: on each kerb)
        if key in last and abs(c - last[key]) < spacing: continue
        px_, pz_ = m['x'] + 0.5, m['z'] + 0.5
        if in_rings(px_, pz_, 3.0): continue
        if (AVA - 2 < px_ < AVB + 2 and st != 'avenue') or (not ALONGX[st] and False) or any(ax - 9 < pz_ < ax + 9 for ax in (97, 205, 311, 418)) and not ALONGX[st] or (ALONGX[st] and 440 < px_ < 460): continue
        gid = f'g-pole-{st}-{m["d"]}-{c}'
        bs = [dict(id=f'{gid}-{i + 1}', mount=mt, x=m['x'], y=1, z=m['z'], dir=m['d'], street=st, group=gid, gi=i, **({'lift': lf} if lf else {})) for i, (mt, lf) in enumerate(boards)]
        if any(placed.clash(b, True) for b in bs): continue
        for b in bs: placed.add(b)
        out.extend(bs); last[key] = c; n += 1
    return n


def corners(junction, want, existing_dirs, placed, out):
    """Up to `want` more corner wraps at an X junction, on corners not already wrapped (a different Dir)."""
    n = 0; used = set(existing_dirs); jx, jz = (int(v) for v in junction.split('-'))
    for c in sorted((c for c in D['corners'] if c['j'] == junction and abs(c['x'] - jx) <= 34 and abs(c['z'] - jz) <= 34), key=lambda c: (math.hypot(c['x'] - jx, c['z'] - jz), c['d'], c['m'])):
        if c['d'] in used: continue
        b = dict(id=f'g-corner-{junction}-{c["d"]}', mount=c['m'], x=c['x'], y=c['y'], z=c['z'], dir=c['d'], street='x440' if junction.startswith('450') else 'avenue')
        if in_rings(b['x'], b['z']) or placed.clash(b, True): continue
        placed.add(b); out.append(b); used.add(c['d']); n += 1
        if n >= want: break
    return n


def neon_blades(street, d, rng, placed, out, step=24):
    """Neon blades (1.5 m out, 4 m tall, glow on both faces) at shop frontage, 8 m up over the kerb strip (the whole reach outside every lane)."""
    st = street; planes = [p for p in facing_planes(st, d) if abs(p - AXIS[st]) >= 10]
    last = -99; n = 0
    for c in range(rng[0], rng[1]):
        if c - last < step: continue
        for p in planes:
            e = cell((st, d, p), c)
            if e is None or e[1] != 1 or e[0] > 3: continue
            y = e[0] + 8
            if not fits((st, d, p), c, 1, y, 4): continue
            x, z = flat(st, d, p, c)
            if in_rings(x, z) or not lane_ok(st, p, c): continue
            b = dict(id=f'nb-{st}-{d}-{c}', mount='blade_n', x=(c if ALONGX[st] else p), y=y, z=(p if ALONGX[st] else c), dir=d, street=st)
            if placed.clash(b, True): continue
            placed.add(b); out.append(b); last = c; n += 1
            break
    return n


def to_blade(a):
    """A hand-placed flush wall_v on an arterial's side wall as a blade (or None when the wall or the clearance does not take it)."""
    if a['mount'] != 'wall_v' or a['street'] not in AXIS or a['dir'] >= 4: return None
    st = a['street']; d = a['dir']; al = a['x'] if ALONGX[st] else a['z']; p = a['z'] if ALONGX[st] else a['x']
    if ALONGX[st] == (DX[d] != 0): return None   # an end wall facing along its street stays a flush board
    off = abs(p - AXIS[st])
    if off < 11: return None
    e = cell((st, d, p), al)
    if e is None or e[0] > 3: return None
    y = blade_y(st, p, e[0])
    if not fits((st, d, p), al, 1, y, 8): return None
    b = dict(a); b['mount'] = 'blade'; b['y'] = y
    return b
