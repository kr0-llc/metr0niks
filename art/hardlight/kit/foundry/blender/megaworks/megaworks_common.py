"""Helpers for the megaworks package (ASSET-106 PF / ASSET-105 WP-D exterior), built on the r1 pipe helpers.

kit_common.py and build_pipes.py are imported and never edited. Everything here writes pieces in the free-standing frame:
metres, +X along, +Y up, +Z across, origin at the footprint centre on y 0.
"""
import math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)
sys.path.insert(0, KIT); sys.path.insert(0, os.path.join(KIT, 'pipes'))
import kit_common as K
from kit_common import Piece
import build_pipes as B
from build_pipes import box, cbox, beam, tube, prism, station, sweep, cap, line_stations, voxelise, walk_tops

UP, X_, Z_ = (0.0, 1.0, 0.0), (1.0, 0.0, 0.0), (0.0, 0.0, 1.0)
BARREL = ('mass', 'plated', True, 'along', 2)
ANN = ('trim', 'trim', False, 'around', 1)
BAND = ('trim', 'trim', True, 'around', 1)
PIECES = {}


def piece(pid, **meta):
    def reg(fn):
        PIECES[pid] = dict(fn=fn, **meta)
        return fn
    return reg


def dist(a, b): return math.sqrt(sum((x - y) ** 2 for x, y in zip(a, b)))


def path_stations(fn, th0, th1, n, r, ref, s0=0.0):
    """Stations along fn(theta) -> (position, tangent), n segments; s is the running length (UVs run along it)."""
    st, s, prev = [], s0, None
    for i in range(n + 1):
        th = th0 + (th1 - th0) * i / n
        c, T = fn(th)
        if prev is not None: s += dist(c, prev)
        st.append(station(c, T, ref, r, s)); prev = c
    return st


def barrel(p, st, sides, closed=(False, False)):
    """A smooth plated barrel over stations (corners shared per band)."""
    sweep(p, st, sides, [BARREL] * (len(st) - 1))
    if closed[0]: cap(p, st[0], sides, -1)
    if closed[1]: cap(p, st[-1], sides, 1)


def collar(p, c, T, ref, r, sides, w=0.2, dr=0.25, inward=True, outer_face=False):
    """A half flange: band r+dr wide w, starting at c and running along T (inward) or against it. Inner annulus always;
    the outer annulus only when outer_face (a run end nobody joins)."""
    T = K._norm(T)
    # stations always run along +T (so every band faces outward); a run-end collar sits just before c
    c0 = (c[0], c[1], c[2]) if inward else (c[0] - T[0] * w, c[1] - T[1] * w, c[2] - T[2] * w)
    prof = [(0.0, r), (0.0, r + dr), (w, r + dr), (w, r)]
    st = line_stations(c0, T, ref, prof)
    segs = [ANN if outer_face else None, BAND, ANN] if inward else [ANN, BAND, ANN if outer_face else None]
    sweep(p, st, sides, segs)


def strap(p, c, T, ref, r, sides, t0, t1, dr=0.12):
    T = K._norm(T)
    st = line_stations(c, T, ref, [(t0, r + dr), (t1, r + dr)])
    sweep(p, st, sides, [BAND])


def rect_poly(cx, cz, ang, a, b):
    """Corners of a rectangle (half a along the heading ang, half b across) about (cx, cz); ang from +x toward +z."""
    ca, sa = math.cos(ang), math.sin(ang)
    return [(cx + ca * u - sa * v, cz + sa * u + ca * v) for u, v in ((-a, -b), (a, -b), (a, b), (-a, b))]


def ring_poly(r, n, a0=0.0):
    return [(r * math.cos(a0 + 2 * math.pi * i / n), r * math.sin(a0 + 2 * math.pi * i / n)) for i in range(n)]


def ladder(p, x, z, y0, y1, face=1, rung=1.2, w=0.7, lod=0):
    """A fixed ladder on the +z (face 1) or -z side: two rails and rungs every `rung` m (a 1.8 m person cue)."""
    for sx in (-1, 1):
        box(p, x + sx * w / 2 - 0.05, x + sx * w / 2 + 0.05, y0, y1, z - 0.04, z + 0.04, 'trim', 'trim', faces='FKL' if sx < 0 else 'FKR')
    if lod == 0:
        n = int((y1 - y0) / rung)
        for k in range(1, n + 1):
            y = y0 + k * rung
            box(p, x - w / 2, x + w / 2, y - 0.04, y + 0.04, z - 0.04, z + 0.04, 'trim', 'trim', faces='FT')


def disc_up(p, r, y, sides, role='trim', strip='trim', up=True, cx=0.0, cz=0.0, a0=0.0):
    pts = [(cx + r * math.cos(a0 + 2 * math.pi * i / sides), y, cz + r * math.sin(a0 + 2 * math.pi * i / sides)) for i in range(sides)]
    p.face(pts, role, strip, hint=(0, 1 if up else -1, 0), axes=(0, 2))


def platform_ring(p, r_in, r_out, y, th, sides, lod=0, rail=True, posts=8, a0=0.0):
    """A ring catwalk: a flat annulus (top and rim; underside at LOD0), a rail ring 1.1 m up with posts."""
    prof = [(y - th, r_in), (y - th, r_out), (y, r_out), (y, r_in)]
    st = line_stations((0, 0, 0), UP, X_, [(t, r) for t, r in prof])
    segs = [ANN if lod == 0 else None, ('trim', 'trim', False, 'around', 1), ('trim', 'plated', False, 'around', 1)]
    sweep(p, st, sides, segs, a0=a0)
    if rail and lod < 2:
        st = line_stations((0, 0, 0), UP, X_, [(y + 1.0, r_out - 0.08), (y + 1.14, r_out - 0.08)])
        sweep(p, st, sides, [('trim', 'trim', False, 'around', 1)], a0=a0)
        st = line_stations((0, 0, 0), UP, X_, [(y + 1.14, r_out - 0.08), (y + 1.14, r_out - 0.2)])
        sweep(p, st, sides, [('trim', 'trim', False, 'around', 1)], a0=a0)
        if lod == 0:
            for i in range(posts):
                a = a0 + 2 * math.pi * (i + 0.5) / posts
                cx, cz = (r_out - 0.14) * math.cos(a), (r_out - 0.14) * math.sin(a)
                box(p, cx - 0.06, cx + 0.06, y, y + 1.0, cz - 0.06, cz + 0.06, 'trim', 'trim', faces='FKLR')


def check_box(p, bx):
    x0, x1, y0, y1, z0, z1 = bx
    for f in p.faces:
        for x, y, z in f['pts']:
            if not (x0 - 1e-4 <= x <= x1 + 1e-4 and y0 - 1e-4 <= y <= y1 + 1e-4 and z0 - 1e-4 <= z <= z1 + 1e-4):
                return ['vertex %s outside box %s' % (tuple(round(c, 3) for c in (x, y, z)), bx)]
    return []
