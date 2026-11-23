"""P6 helpers (yard props): prisms, frusta, horizontal drums, rails and ladders on kit_common's Piece. Origin of every prop:
the footprint centre on y = 0, +X along, +Z forward (README free-standing frame). Hard normals, one role a face."""
import math, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import kit_common as K

TAU = 2 * math.pi


def frustum(p, cx, cz, r0, y0, r1, y1, sides, role, strip, a0=0.0, top=None, bottom=None, inward=False, only=None, u0=0.0):
    """Facets round the y axis from radius r0 at y0 to r1 at y1. top / bottom: (role, strip) of a cap n-gon.
    inward: faces turned to the axis (a rail band's inside). only: facet indices to keep."""
    va, vb = K.strip_v(strip)
    rm = max(r0, r1); dr, dy = r1 - r0, y1 - y0
    P = lambda r, y, t: (cx + r * math.cos(t), y, cz + r * math.sin(t))
    for i in range(sides):
        if only is not None and i not in only: continue
        t0 = a0 + TAU * i / sides; t1 = a0 + TAU * (i + 1) / sides; tm = (t0 + t1) / 2
        ua, ub = u0 + rm * (t0 - a0) / K.U_M, u0 + rm * (t1 - a0) / K.U_M
        h = (dy * math.cos(tm), -dr, dy * math.sin(tm))
        if inward: h = (-h[0], -h[1], -h[2])
        p.face([P(r0, y0, t0), P(r0, y0, t1), P(r1, y1, t1), P(r1, y1, t0)], role, strip, hint=h,
               uvs=[(ua, va), (ub, va), (ub, vb), (ua, vb)])
    if top and r1 > 0:
        p.face([P(r1, y1, a0 + TAU * i / sides) for i in range(sides)], top[0], top[1], hint=(0, 1, 0))
    if bottom and r0 > 0:
        p.face([P(r0, y0, a0 + TAU * i / sides) for i in range(sides)], bottom[0], bottom[1], hint=(0, -1, 0))


def annulus(p, cx, cz, r0, r1, y, sides, role, strip, a0=0.0, up=True):
    P = lambda r, t: (cx + r * math.cos(t), y, cz + r * math.sin(t))
    for i in range(sides):
        t0 = a0 + TAU * i / sides; t1 = a0 + TAU * (i + 1) / sides
        p.face([P(r0, t0), P(r0, t1), P(r1, t1), P(r1, t0)], role, strip, hint=(0, 1 if up else -1, 0))


def drum_x(p, x0, x1, cy, cz, r, sides, role, strip, a0=0.0, caps=None, segs=1, cap_strip='panel'):
    """A drum along x (tank-car barrel): facets in `segs` runs; caps: roles for (x0 end, x1 end) or None."""
    va, vb = K.strip_v(strip)
    P = lambda x, t: (x, cy + r * math.cos(t), cz + r * math.sin(t))
    xs = [x0 + (x1 - x0) * k / segs for k in range(segs + 1)]
    for s in range(segs):
        for i in range(sides):
            t0 = a0 + TAU * i / sides; t1 = a0 + TAU * (i + 1) / sides; tm = (t0 + t1) / 2
            ua, ub = (xs[s] + 1e3) / K.U_M, (xs[s + 1] + 1e3) / K.U_M
            p.face([P(xs[s], t0), P(xs[s + 1], t0), P(xs[s + 1], t1), P(xs[s], t1)], role, strip,
                   hint=(0, math.cos(tm), math.sin(tm)), uvs=[(ua, va), (ub, va), (ub, vb), (ua, vb)])
    if caps:
        for k, x, sg in ((0, x0, -1), (1, x1, 1)):
            if caps[k]:
                p.face([P(x, a0 + TAU * i / sides) for i in range(sides)], caps[k], cap_strip, hint=(sg, 0, 0))


def disc_z(p, cx, cy, z, r, sides, role, strip, sg=1):
    p.face([(cx + r * math.cos(TAU * i / sides), cy + r * math.sin(TAU * i / sides), z) for i in range(sides)], role, strip, hint=(0, 0, sg))


def rect_n(p, axis, sign, n, a0, a1, y0, y1, role, strip, c=0.0):
    """A flat rect facing +/- axis ('z': across = x; 'x': across = z), plane at n."""
    if axis == 'z':
        pts = [(a0, y0, n), (a1, y0, n), (a1, y1, n), (a0, y1, n)]; h = (0, 0, sign)
    else:
        pts = [(n, y0, a0), (n, y0, a1), (n, y1, a1), (n, y1, a0)]; h = (sign, 0, 0)
    p.face(pts, role, strip, hint=h)


def abox(p, axis, a0, a1, y0, y1, n0, n1, role, strip, faces='FKLRT'):
    """A box in (across, y, normal) terms: axis 'z' = across x, normal z; axis 'x' = across z, normal x. Faces as Piece.box
    in the (x, z) frame."""
    if axis == 'z': p.box(a0, a1, y0, y1, min(n0, n1), max(n0, n1), role, strip, faces=faces)
    else: p.box(min(n0, n1), max(n0, n1), y0, y1, a0, a1, role, strip, faces=faces)


def ladder(p, axis, sign, c, f, y0, y1, rung=0.7, w=0.5):
    """A fixed ladder on a face: plane at f (axis 'z' or 'x'), centred across at c, rails 0.15 m, rungs every `rung`."""
    d = 0.16
    n0, n1 = (f, f + sign * d)
    for s in (-1, 1):
        a = c + s * w / 2
        abox(p, axis, a - 0.07, a + 0.07, y0, y1, n0, n1, 'trim', 'trim', faces='FKLRT')
    y = y0 + rung * 0.6
    while y + 0.1 < y1:
        rect_n(p, axis, sign, f + sign * d * 0.5, c - w / 2 + 0.07, c + w / 2 - 0.07, y, y + 0.1, 'trim', 'trim')
        y += rung


def rail_ring(p, cx, cz, r, y0, y1, sides, a0, gap=(), post_every=2, post_extra=()):
    """A guard rail round a deck: a top band (both sides) and posts; `gap`: segment indices left open."""
    only = [i for i in range(sides) if i not in gap]
    frustum(p, cx, cz, r, y1 - 0.15, r, y1, sides, 'trim', 'trim', a0=a0, only=only)
    frustum(p, cx, cz, r, y1 - 0.15, r, y1, sides, 'trim', 'trim', a0=a0, only=only, inward=True)
    for i in range(sides):
        if i % post_every and i not in post_extra: continue
        t = a0 + TAU * i / sides
        x, z = cx + r * math.cos(t), cz + r * math.sin(t)
        p.box(x - 0.07, x + 0.07, y0, y1, z - 0.07, z + 0.07, 'trim', 'trim', faces='FKLR')


def check_box(p, w, h, d, eps=1e-4):
    errs = []
    for f in p.faces:
        for x, y, z in f['pts']:
            if abs(x) > w / 2 + eps or abs(z) > d / 2 + eps or y < -eps or y > h + eps:
                errs.append('outside %g x %g x %g: %s' % (w, h, d, (round(x, 3), round(y, 3), round(z, 3))))
    return errs[:4]
