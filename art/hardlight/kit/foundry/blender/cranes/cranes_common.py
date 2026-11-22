"""Helpers for the P4 cranes package (ASSET-097). kit_common.py and build_landmarks.py are read-only; their shapes are
reused here and the crane-only shapes (concave prisms, lattices, stairs, railings, ladders, hazard bands, festoon cable,
hooks) live in this file.

Crane frame (free-standing structures, metres-blender skill section 2): +X and +Z in world axes, +Y up, origin at the
footprint's centre on y = 0, +Z forward (the jib's rest heading). A turning part (jib, bridge, lifting frame) has its own
origin at its pivot (slew axis on the bearing plane, trolley on the rail plane), named with its mount in the piece table.
"""
import math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)
sys.path.insert(0, KIT)
import kit_common as K                                                   # noqa: E402
from kit_common import Piece                                            # noqa: E402
from build_landmarks import band, revolve, disc, prism, crect, cbox, ngon, beam   # noqa: E402,F401


def area2(poly):
    return sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly)))


def cprism(p, poly, y0, y1, role, strip, top=True, bottom=False, top_role=None, top_strip=None, side=None, skip=()):
    """A vertical prism over any simple polygon [(x, z), ...] (concave allowed: each side's outward normal comes from the
    winding, not the centroid). side: {edge index: (role, strip)}; skip: edge indices with no face (hidden)."""
    s = 1.0 if area2(poly) > 0 else -1.0
    for i in range(len(poly)):
        if i in skip: continue
        (xa, za), (xb, zb) = poly[i], poly[(i + 1) % len(poly)]
        dx, dz = xb - xa, zb - za
        hint = (dz * s, 0.0, -dx * s)
        r, st = (side or {}).get(i, (role, strip))
        p.face([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], r, st, hint=hint)
    if top: p.face([(x, y1, z) for x, z in poly], top_role or role, top_strip or strip, hint=(0, 1, 0), axes=(0, 2))
    if bottom: p.face([(x, y0, z) for x, z in poly], role, strip, hint=(0, -1, 0), axes=(0, 2))


def bx(p, x0, x1, y0, y1, z0, z1, role, strip, faces='FKTBLR', top_role=None, top_strip=None, side=None):
    """A free box in world axes: F +z, K -z, T top, B bottom, L -x, R +x. side: {letter: (role, strip)}."""
    side = side or {}
    def f(k, pts, hint, rr=None, ss=None):
        if k not in faces: return
        r2, s2 = side.get(k, (rr or role, ss or strip))
        p.face(pts, r2, s2, hint=hint)
    f('F', [(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], (0, 0, 1))
    f('K', [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)], (0, 0, -1))
    f('T', [(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], (0, 1, 0), top_role, top_strip)
    f('B', [(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], (0, -1, 0))
    f('L', [(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)], (-1, 0, 0))
    f('R', [(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], (1, 0, 0))


def _clip(poly, a, b, c):
    """Keep the part of a 2D polygon where a*u + b*v <= c."""
    out = []
    for i in range(len(poly)):
        P, Q = poly[i], poly[(i + 1) % len(poly)]
        fp, fq = a * P[0] + b * P[1] - c, a * Q[0] + b * Q[1] - c
        if fp <= 1e-9: out.append(P)
        if (fp < -1e-9 and fq > 1e-9) or (fp > 1e-9 and fq < -1e-9):
            t = fp / (fp - fq); out.append((P[0] + t * (Q[0] - P[0]), P[1] + t * (Q[1] - P[1])))
    return out


def hazard(p, O, U, V, hint, w=0.7, lean=1.0):
    """Ochre and black hazard stripes on the rectangle O, O+U, O+U+V, O+V (3D): stripes of w metres leaning 45 degrees,
    trim role (Ochre) and glass role (black), as geometry (plan section 2: hazard bands are faces, not paint).
    Stripe k is fixed by k = floor((a - lean*b) / w), so it is deterministic and the two roles alternate."""
    Lu = math.sqrt(K._dot(U, U)); Lv = math.sqrt(K._dot(V, V))
    uh = tuple(c / Lu for c in U); vh = tuple(c / Lv for c in V)
    rect = [(0.0, 0.0), (Lu, 0.0), (Lu, Lv), (0.0, Lv)]
    k0 = math.floor((0 - lean * Lv) / w) - 1; k1 = math.ceil(Lu / w) + 1
    for k in range(k0, k1):
        poly = _clip(rect, 1.0, -lean, (k + 1) * w)            # a - lean b <= (k+1) w
        poly = _clip(poly, -1.0, lean, -k * w)                # a - lean b >= k w
        if len(poly) < 3: continue
        ar = abs(area2(poly)) / 2
        if ar < 1e-4: continue
        pts = [tuple(O[i] + a * uh[i] + b * vh[i] for i in range(3)) for a, b in poly]
        p.face(pts, 'trim' if k % 2 == 0 else 'glass', 'trim' if k % 2 == 0 else 'panel', hint=hint)


def stair(p, x0, x1, za, zb, ya, yb, n, role='trim', strip='trim', stringers=0.0):
    """n steps from (za, ya) up to (zb, yb), width x0..x1: a riser (facing down the flight) and a tread per step.
    stringers > 0: two sloped stringer bars of that size under the outer edges (an open steel flight)."""
    sz = 1.0 if za > zb else -1.0
    for k in range(n):
        zk = za + (zb - za) * k / n; zk1 = za + (zb - za) * (k + 1) / n
        yk = ya + (yb - ya) * k / n; yk1 = ya + (yb - ya) * (k + 1) / n
        p.face([(x0, yk, zk), (x1, yk, zk), (x1, yk1, zk), (x0, yk1, zk)], role, strip, hint=(0, 0, sz))
        p.face([(x0, yk1, zk), (x1, yk1, zk), (x1, yk1, zk1), (x0, yk1, zk1)], role, strip, hint=(0, 1, 0))
    if stringers:
        for x in (x0, x1):
            beam(p, (x, ya - stringers, za), (x, yb - stringers, zb), stringers, role, strip)


def stair_x(p, z0, z1, xa, xb, ya, yb, n, role='trim', strip='trim', stringers=0.0):
    """As stair(), with the flight running along x."""
    sx = 1.0 if xa > xb else -1.0
    for k in range(n):
        xk = xa + (xb - xa) * k / n; xk1 = xa + (xb - xa) * (k + 1) / n
        yk = ya + (yb - ya) * k / n; yk1 = ya + (yb - ya) * (k + 1) / n
        p.face([(xk, yk, z0), (xk, yk, z1), (xk, yk1, z1), (xk, yk1, z0)], role, strip, hint=(sx, 0, 0))
        p.face([(xk, yk1, z0), (xk, yk1, z1), (xk1, yk1, z1), (xk1, yk1, z0)], role, strip, hint=(0, 1, 0))
    if stringers:
        for z in (z0, z1):
            beam(p, (xa, ya - stringers, z), (xb, yb - stringers, z), stringers, role, strip)


def railing(p, pts, y, h=1.1, spacing=2.5, closed=False, t=0.15, mid=True, role='trim', strip='trim'):
    """A guard rail (Ochre trim): posts at each corner and about every `spacing` metres, a top rail, a mid rail."""
    seq = list(pts) + ([pts[0]] if closed else [])
    posts = []
    for (xa, za), (xb, zb) in zip(seq, seq[1:]):
        L = math.hypot(xb - xa, zb - za); n = max(1, int(round(L / spacing)))
        for i in range(n):
            posts.append((xa + (xb - xa) * i / n, za + (zb - za) * i / n))
        beam(p, (xa, y + h, za), (xb, y + h, zb), t, role, strip)
        if mid: beam(p, (xa, y + h * 0.5, za), (xb, y + h * 0.5, zb), t * 0.8, role, strip)
    if not closed: posts.append(seq[-1])
    for x, z in posts:
        beam(p, (x, y, z), (x, y + h, z), t, role, strip)


def ladder(p, x, z, y0, y1, along='x', w=0.6, pitch=0.6, t=0.15, role='trim', strip='trim'):
    """Two rails and rungs; the rungs run along `along` ('x' or 'z')."""
    dx, dz = (w / 2, 0.0) if along == 'x' else (0.0, w / 2)
    for s in (-1, 1):
        beam(p, (x + s * dx, y0, z + s * dz), (x + s * dx, y1, z + s * dz), t, role, strip)
    n = int((y1 - y0 - 0.3) / pitch)
    for i in range(n):
        y = y0 + 0.3 + i * pitch
        beam(p, (x - dx, y, z - dz), (x + dx, y, z + dz), t, role, strip)


def lattice(p, sec, n, chord=0.45, member=0.28, sides=True, bottom=True, top=True, verticals=True, role='mass', strip='trim'):
    """A box truss. sec(t) gives the four chord points (BL, BR, TR, TL) at t in 0..1 along its length; n panels.
    Chords run root to tip; each panel gets verticals and alternating diagonals on the braced faces."""
    S0, S1 = sec(0.0), sec(1.0)
    for i in range(4):
        beam(p, S0[i], S1[i], chord, role, strip)
    faces = []
    if sides: faces += [(0, 3), (1, 2)]
    if bottom: faces += [(0, 1)]
    if top: faces += [(3, 2)]
    for k in range(n):
        a, b = sec(k / n), sec((k + 1) / n)
        for i, j in faces:
            if verticals or (i, j) in ((0, 1), (3, 2)):
                beam(p, a[i], a[j], member, role, strip)
            if k % 2 == 0: beam(p, a[i], b[j], member, role, strip)
            else: beam(p, a[j], b[i], member, role, strip)
    if verticals:
        for i, j in faces: beam(p, S1[i], S1[j], member, role, strip)


def festoon(p, x, y, z0, z1, n, sag, t=0.22, carriers=True):
    """A festoon cable under a rail: n loops between z0 and z1, each a flat-bottomed sag of `sag` metres (black, the
    glass role), with a carrier block (trim) at each loop's head."""
    L = (z1 - z0) / n
    for i in range(n):
        za = z0 + i * L
        P = [(x, y, za), (x, y - sag * 0.8, za + 0.2 * L), (x, y - sag, za + 0.5 * L), (x, y - sag * 0.8, za + 0.8 * L), (x, y, za + L)]
        for A, B in zip(P, P[1:]):
            beam(p, A, B, t, 'glass', 'panel')
        if carriers:
            bx(p, x - 0.2, x + 0.2, y - 0.1, y + 0.25, za - 0.2, za + 0.2, 'trim', 'trim', faces='FKBLR')


def hook(p, x, y, z, opens=1.0, t=0.35, seg=4, shank=1.0, r=0.55):
    """A C hook in the x-y plane at z: shank down from (x, y), a half-round of radius r, a short tip; trim (Ochre)."""
    pts = [(x, y), (x, y - shank)]
    cx, cy = x + opens * r, y - shank
    for i in range(1, seg + 1):
        pts.append((cx - opens * math.cos(math.pi * i / seg) * r, cy - math.sin(math.pi * i / seg) * r))
    pts.append((pts[-1][0], pts[-1][1] + r * 0.9))
    for i, ((xa, ya), (xb, yb)) in enumerate(zip(pts, pts[1:])):
        beam(p, (xa, ya, z), (xb, yb, z), t, 'trim', 'trim', caps=(i == 0, i == len(pts) - 2))


def lamp(p, x, y, z, face='B', s=0.6):
    """A flood lamp: a dark housing (glass) with its lit face in the glow role, facing `face` (B down, F +z, K -z, L, R)."""
    h = s * 0.5
    x0, x1, y0, y1, z0, z1 = x - s / 2, x + s / 2, y - h / 2, y + h / 2, z - s / 2, z + s / 2
    bx(p, x0, x1, y0, y1, z0, z1, 'glass', 'panel', faces=''.join(k for k in 'FKTBLR' if k not in face))
    bx(p, x0, x1, y0, y1, z0, z1, 'glow', 'glow', faces=face)


def check_box(p, box):
    """Every vertex inside the piece's declared box ((x0, y0, z0), (x1, y1, z1)) in its own frame."""
    (x0, y0, z0), (x1, y1, z1) = box
    errs = []
    for f in p.faces:
        for x, y, z in f['pts']:
            if not (x0 - 1e-4 <= x <= x1 + 1e-4 and y0 - 1e-4 <= y <= y1 + 1e-4 and z0 - 1e-4 <= z <= z1 + 1e-4):
                errs.append('outside box %s: %s' % (box, (round(x, 3), round(y, 3), round(z, 3))))
                break
        if len(errs) >= 3: break
    for f in p.faces:
        if f['role'] not in K.ROLE: errs.append('bad role %s' % f['role'])
    return errs


def hazard_side(p, x0, x1, y0, y1, z0, z1, k, w=0.7):
    """Hazard stripes exactly on one side (F, K, L, R) of the box x0..x1, y0..y1, z0..z1 (the box draws no face there)."""
    O, U, n = {'F': ((x0, y0, z1), (x1 - x0, 0, 0), (0, 0, 1)), 'K': ((x1, y0, z0), (x0 - x1, 0, 0), (0, 0, -1)),
               'L': ((x0, y0, z0), (0, 0, z1 - z0), (-1, 0, 0)), 'R': ((x1, y0, z1), (0, 0, z0 - z1), (1, 0, 0))}[k]
    hazard(p, O, U, (0, y1 - y0, 0), n, w=w)


def hz_box(p, x0, x1, y0, y1, z0, z1, hz, plain, role, strip, w=0.7):
    """A box band: hazard stripes on the sides in `hz`, plain faces (role, strip) on the letters in `plain`."""
    bx(p, x0, x1, y0, y1, z0, z1, role, strip, faces=plain)
    for k in hz: hazard_side(p, x0, x1, y0, y1, z0, z1, k, w)
