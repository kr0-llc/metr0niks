"""Helpers for the ASSET-106 hall package (shell, crane runway, mezzanines, ladle crane). kit_common.py, the atlases and
cranes_common.py are read-only; their shapes are imported here and the hall-only shapes (cylinders on any axis, the H
section, a sideways festoon) live in this file.

Hall frame (free-standing pieces, metr0niks-blender section 2): metres, +Y up, origin at the footprint centre on y = 0 (or
at the named mount for hung and running parts), +Z forward. The nave runs along Z and the trusses span along X, so the
columns, trusses, runways, monitor, bridge and crab all share one frame and need no rotation when a hall is assembled
(a column row on +x is the same column turned 180 degrees about Y). The portal is a wall piece (kit frame, +Z out).
"""
import math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.dirname(HERE)
sys.path.insert(0, os.path.join(KIT, 'cranes'))
sys.path.insert(0, KIT)
from cranes_common import (K, Piece, bx, cprism, hazard, hazard_side, hz_box, railing, ladder, stair, hook, check_box,   # noqa: E402,F401
                           band, revolve, disc, prism, crect, cbox, ngon, beam)


def P(pid, box):
    """A free-standing piece: its declared box ((x0, y0, z0), (x1, y1, z1)) in its own frame."""
    (x0, y0, z0), (x1, y1, z1) = box
    p = Piece(pid, x1 - x0, y1 - y0, 0.0, 'hall', roof=True, depth=z1 - z0)
    p.box_ = box
    return p


def cyl(p, axis, a, b, r, t0, t1, role, strip, sides=8, caps=(True, True), cap_role=None):
    """A prism on a round section: axis 'x' (a, b = y, z), 'y' (a, b = x, z) or 'z' (a, b = x, y); from t0 to t1 along it.
    Hard normals (every face owns its vertices), the 8-gon that reads as a wheel or a drum at the chase camera."""
    def pt(t, ang, rr=r):
        ca, sa = math.cos(ang) * rr, math.sin(ang) * rr
        return {'x': (t, a + ca, b + sa), 'y': (a + ca, t, b + sa), 'z': (a + ca, b + sa, t)}[axis]

    def nrm(ang):
        ca, sa = math.cos(ang), math.sin(ang)
        return {'x': (0.0, ca, sa), 'y': (ca, 0.0, sa), 'z': (ca, sa, 0.0)}[axis]
    for i in range(sides):
        a0 = 2 * math.pi * (i + 0.5) / sides; a1 = 2 * math.pi * (i + 1.5) / sides
        p.face([pt(t0, a0), pt(t1, a0), pt(t1, a1), pt(t0, a1)], role, strip, hint=nrm((a0 + a1) / 2))
    ax = {'x': (1, 0, 0), 'y': (0, 1, 0), 'z': (0, 0, 1)}[axis]
    for k, t, sg in ((0, t0, -1), (1, t1, 1)):
        if caps[k]:
            p.face([pt(t, 2 * math.pi * (i + 0.5) / sides) for i in range(sides)], cap_role or role, strip,
                   hint=tuple(sg * c for c in ax))


def h_section(hw=1.0, hd=1.0, fl=0.3, web=0.2):
    """The H section of a hall column in plan (x, z): the web runs along x, the flanges stand across z at the two x ends."""
    return [(-hw, -hd), (-hw + fl, -hd), (-hw + fl, -web), (hw - fl, -web), (hw - fl, -hd), (hw, -hd), (hw, hd), (hw - fl, hd),
            (hw - fl, web), (-hw + fl, web), (-hw + fl, hd), (-hw, hd)]


def festoon_x(p, z, y, x0, x1, n, sag, t=0.22):
    """A festoon cable along x on the face at z: n loops, each a flat-bottomed sag (black, glass role) with a carrier block."""
    L = (x1 - x0) / n
    for i in range(n):
        xa = x0 + i * L
        pts = [(xa, y, z), (xa + 0.2 * L, y - sag * 0.8, z), (xa + 0.5 * L, y - sag, z), (xa + 0.8 * L, y - sag * 0.8, z), (xa + L, y, z)]
        for A, B in zip(pts, pts[1:]):
            beam(p, A, B, t, 'glass', 'panel')
        bx(p, xa - 0.2, xa + 0.2, y - 0.1, y + 0.25, z - 0.2, z + 0.2, 'trim', 'trim', faces='FKBLR')
