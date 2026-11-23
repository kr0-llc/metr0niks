"""Helpers for the State war-machine works (ASSET-098, package P5): a design frame with a transform, so one part list
can stand up, lie down or lie along X, and the shapes the works need (chamfered prisms, balls, bars, hazard runs).

Design space: metres (the machine's parts are in its 56 m design units, scaled by the transform), a across, f forward
(toward the front), h up. A transform Xf maps a design point to piece space (kit_common: +x, +y up, +z) and a design
normal to a piece hint; kit_common.Piece.face turns each face to its hint, so a mirroring transform is fine.

kit_common is read-only (plan section 3); this file only adds to it.
"""
import math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
import kit_common as K  # noqa: E402


class Xf:
    """piece = o + s * R . design; R rows give piece x, y, z from design (a, f, h)."""

    def __init__(self, R, s=1.0, o=(0.0, 0.0, 0.0)):
        self.R, self.s, self.o = R, s, o

    def p(self, a, f, h):
        d = (a, f, h)
        return tuple(self.o[i] + self.s * sum(self.R[i][j] * d[j] for j in range(3)) for i in range(3))

    def n(self, a, f, h):
        d = (a, f, h)
        return tuple(sum(self.R[i][j] * d[j] for j in range(3)) for i in range(3))


STAND = ((1, 0, 0), (0, 0, 1), (0, 1, 0))       # x = a, y = h, z = f: upright, the front looking +Z
LIE_X = ((0, 0, 1), (0, 1, 0), (1, 0, 0))       # x = h, y = f, z = a: on its back, length along +X, the front up
ALONG_X = ((0, 0, 1), (1, 0, 0), (0, 1, 0))     # x = h, y = a, z = f: a limb lying along +X (a up, f toward +Z)


def crect(a0, a1, f0, f1, c):
    if c <= 0: return [(a0, f0), (a1, f0), (a1, f1), (a0, f1)]
    c = min(c, (a1 - a0) / 2 - 1e-3, (f1 - f0) / 2 - 1e-3)
    return [(a0 + c, f0), (a1 - c, f0), (a1, f0 + c), (a1, f1 - c), (a1 - c, f1), (a0 + c, f1), (a0, f1 - c), (a0, f0 + c)]


class D:
    """Draws design-space shapes into a kit Piece through a transform."""

    def __init__(self, piece, xf, close=True):
        self.P, self.X, self.close = piece, xf, close   # close: every prism gets its bottom and every bar its ends (no holes from any side)

    def face(self, pts, hint, role, strip):
        self.P.face([self.X.p(*q) for q in pts], role, strip, hint=self.X.n(*hint))

    def prism(self, poly, h0, h1, role, strip, top=True, bottom=None, top_role=None, top_strip=None):
        """A prism along h over a convex polygon [(a, f), ...]."""
        if bottom is None: bottom = self.close
        ca = sum(q[0] for q in poly) / len(poly); cf = sum(q[1] for q in poly) / len(poly)
        for i in range(len(poly)):
            (a0, f0), (a1, f1) = poly[i], poly[(i + 1) % len(poly)]
            self.face([(a0, f0, h0), (a1, f1, h0), (a1, f1, h1), (a0, f0, h1)], ((a0 + a1) / 2 - ca, (f0 + f1) / 2 - cf, 0), role, strip)
        if top: self.face([(a, f, h1) for a, f in poly], (0, 0, 1), top_role or role, top_strip or strip)
        if bottom: self.face([(a, f, h0) for a, f in poly], (0, 0, -1), role, strip)

    def box(self, a0, a1, f0, f1, h0, h1, role, strip, c=0.0, top=True, bottom=None, top_role=None, top_strip=None):
        self.prism(crect(a0, a1, f0, f1, c), h0, h1, role, strip, top, bottom, top_role, top_strip)

    def ball(self, a, f, h, r, sides=8, rings=4, role='mass', strip='plated', flat_base=False):
        """A faceted ball (smooth normals) round (a, f, h): rings bands from pole to pole."""
        g = 'ball%.3f_%.3f_%.3f' % (a, f, h)
        for j in range(rings):
            t0 = math.pi * j / rings; t1 = math.pi * (j + 1) / rings
            if flat_base and j == rings - 1: continue
            for i in range(sides):
                p0 = 2 * math.pi * i / sides; p1 = 2 * math.pi * (i + 1) / sides
                def N(t, ph): return (math.sin(t) * math.cos(ph), math.sin(t) * math.sin(ph), math.cos(t))
                ns = [N(t0, p0), N(t1, p0), N(t1, p1), N(t0, p1)]
                pts = [(a + r * n[0], f + r * n[1], h + r * n[2]) for n in ns]
                if j == 0: pts, ns = [pts[0], pts[1], pts[2]], [ns[0], ns[1], ns[2]]
                elif j == rings - 1: pts, ns = [pts[0], pts[1], pts[3]], [ns[0], ns[1], ns[3]]
                hint = N((t0 + t1) / 2, (p0 + p1) / 2)
                self.P.face([self.X.p(*q) for q in pts], role, strip, hint=self.X.n(*hint), group=g,
                            normals=[self.X.n(*n) for n in ns])
        if flat_base:
            t = math.pi * (rings - 1) / rings
            ring = [(a + r * math.sin(t) * math.cos(2 * math.pi * i / sides), f + r * math.sin(t) * math.sin(2 * math.pi * i / sides),
                     h + r * math.cos(t)) for i in range(sides)]
            self.face(ring, (0, 0, -1), role, strip)

    def bar(self, a, b, t, role, strip, caps=None, tw=None):
        """A square bar t x tw between design points a and b (no ends unless caps)."""
        A, B = self.X.p(*a), self.X.p(*b)
        if caps is None: caps = (self.close, self.close)
        bar_piece(self.P, A, B, t * self.X.s, role, strip, caps, (tw or t) * self.X.s)

    def hazard(self, a0, a1, f0, f1, h0, h1, seg, axis='a', c=0.0, top=True):
        """A run of boxes alternating trim and mass every seg metres along axis 'a', 'f' or 'h' (hazard bands are geometry)."""
        lo, hi = {'a': (a0, a1), 'f': (f0, f1), 'h': (h0, h1)}[axis]
        n = max(1, int(round((hi - lo) / seg)))
        for k in range(n):
            u0 = lo + (hi - lo) * k / n; u1 = lo + (hi - lo) * (k + 1) / n
            role = 'trim' if k % 2 == 0 else 'mass'
            strip = 'trim' if role == 'trim' else 'plated'
            if axis == 'a': self.box(u0, u1, f0, f1, h0, h1, role, strip, c, top=top)
            elif axis == 'f': self.box(a0, a1, u0, u1, h0, h1, role, strip, c, top=top)
            else: self.box(a0, a1, f0, f1, u0, u1, role, strip, c, top=top)


def bar_piece(p, a, b, t, role, strip, caps=(False, False), tw=None):
    """A square bar from a to b in piece space (as build_landmarks.beam)."""
    tw = tw or t
    d = K._norm(K._sub(b, a))
    up = (0.0, 1.0, 0.0) if abs(d[1]) < 0.95 else (1.0, 0.0, 0.0)
    s = K._norm(K._cross(d, up)); w = K._cross(s, d)
    def off(p0, i, j): return tuple(p0[k] + s[k] * i * t / 2 + w[k] * j * tw / 2 for k in range(3))
    corners = [(1, 1), (-1, 1), (-1, -1), (1, -1)]
    for k in range(4):
        (i0, j0), (i1, j1) = corners[k], corners[(k + 1) % 4]
        hint = tuple(s[m] * (i0 + i1) + w[m] * (j0 + j1) for m in range(3))
        p.face([off(a, i0, j0), off(a, i1, j1), off(b, i1, j1), off(b, i0, j0)], role, strip, hint=hint)
    if caps[0]: p.face([off(a, i, j) for i, j in corners], role, strip, hint=tuple(-c for c in d))
    if caps[1]: p.face([off(b, i, j) for i, j in corners], role, strip, hint=d)


def sag(p0, p1, drop, n):
    """Points of a hanging line (a parabola) from p0 to p1, dropping drop at the middle."""
    out = []
    for i in range(n + 1):
        t = i / n
        out.append(tuple(p0[k] + (p1[k] - p0[k]) * t for k in range(3)))
        out[-1] = (out[-1][0], out[-1][1] - 4 * drop * t * (1 - t), out[-1][2])
    return out


def inside_boxes(pt, boxes, eps=1e-4):
    x, y, z = pt
    return any(b[0] - eps <= x <= b[3] + eps and b[1] - eps <= y <= b[4] + eps and b[2] - eps <= z <= b[5] + eps for b in boxes)
