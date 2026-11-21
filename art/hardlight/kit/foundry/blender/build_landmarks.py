"""Build the Foundry Belt landmarks (ASSET-085, kit slice 3) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/build_landmarks.py [-- --only smelter-stack]

Landmarks are replace-mode meshes (design/plans/2026-11-20-foundry-city-kit.md section 1): the landmark's voxels are left out
while the mesh is mounted. Each mesh is sized to the voxel landmark it replaces (FoundryGen.cs, DistrictProfile.Foundry; the
numbers are in LANDMARKS below and in the ASSET-085 spec).

Frame (the roof and ground frame of kit_common): metres, +X = world +x (east), +Z = world +z, +Y up; origin at the
footprint's lower-left corner (min x, min z) on the ground the landmark stands on (spire-top: on the spire roof, y 48;
conveyor-bridge: on the bridge's underside). Same roles (COLOR_0) and atlas strips as the wall pieces; no new strip.
Three authored LODs (segment counts and detail, not decimation) inside 8000 / 3000 / 800 triangles.

Writes
  unity/Assets/Hardlight/Art/Meshes/FoundryKit/Landmarks/kit-f-<id>-lod<n>.glb
  art/drafts/ASSET-085/meshes/kit-f-<id>-lod<n>.glb (same bytes)
  rows of kind 'landmark' in art/hardlight/kit/foundry/pieces.json (merged; the wall rows are left alone)
"""
import json, math, os, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit_common as K
from kit_common import Piece

BUDGET = (8000, 3000, 800)
LANDMARKS = {}
_G = [0]


def landmark(pid, **meta):
    def reg(fn):
        LANDMARKS[pid] = (fn, meta)
        return fn
    return reg


def _grp():
    _G[0] += 1
    return 'lm%d' % _G[0]


# ---------------------------------------------------------------- shapes in landmark space
def band(p, cx, cz, r0, y0, r1, y1, sides, role, strip, smooth=False, inner=False, vf=(0.0, 1.0), a0=0.0, n0=None, n1=None):
    """A ring of quads between radius r0 at y0 and r1 at y1 round (cx, cz). The profile runs bottom to top along the outer
    silhouette (inward over a top, outward under a soffit); inner=True turns it to face the axis. smooth: shared verts and
    radial normals round the ring (hard against the next band); n0, n1: (nr, ny) vertex normals at the two ends (a smooth
    profile, the cooling tower's shell)."""
    dr, dy = r1 - r0, y1 - y0
    nr, ny = dy, -dr
    if inner: nr, ny = -nr, -ny
    L = math.hypot(nr, ny) or 1.0; nr /= L; ny /= L
    n0 = n0 or (nr, ny); n1 = n1 or (nr, ny)
    v0, v1 = K.strip_v(strip); va = v0 + (v1 - v0) * vf[0]; vb = v0 + (v1 - v0) * vf[1]
    rm = max(r0, r1)
    g = _grp() if smooth else None
    for i in range(sides):
        t0 = a0 + 2 * math.pi * i / sides; t1 = a0 + 2 * math.pi * (i + 1) / sides; tm = (t0 + t1) / 2
        P = lambda r, y, t: (cx + r * math.cos(t), y, cz + r * math.sin(t))
        pts = [P(r0, y0, t0), P(r0, y0, t1), P(r1, y1, t1), P(r1, y1, t0)]
        u0 = rm * (t0 - a0) / K.U_M; u1 = rm * (t1 - a0) / K.U_M
        uvs = [(u0, va), (u1, va), (u1, vb), (u0, vb)]
        hint = (nr * math.cos(tm), ny, nr * math.sin(tm))
        nn = None
        if smooth:
            N = lambda n, t: (n[0] * math.cos(t), n[1], n[0] * math.sin(t))
            nn = [N(n0, t0), N(n0, t1), N(n1, t1), N(n1, t0)]
        p.face(pts, role, strip, hint=hint, uvs=uvs, group=g, normals=nn)


def revolve(p, cx, cz, prof, sides, role, strip, smooth=False, inner=False, roles=None, a0=0.0):
    """Bands along a profile [(r, y), ...]; roles: {segment index: (role, strip)}. Smooth: normals averaged at the joints."""
    segn = []
    for (ra, ya), (rb, yb) in zip(prof, prof[1:]):
        nr, ny = yb - ya, -(rb - ra)
        if inner: nr, ny = -nr, -ny
        L = math.hypot(nr, ny) or 1.0; segn.append((nr / L, ny / L))
    for i, ((ra, ya), (rb, yb)) in enumerate(zip(prof, prof[1:])):
        role_i, strip_i = (roles or {}).get(i, (role, strip))
        n0 = n1 = None
        if smooth:
            def avg(a, b):
                x, y = a[0] + b[0], a[1] + b[1]; L = math.hypot(x, y) or 1.0; return (x / L, y / L)
            n0 = avg(segn[i], segn[i - 1]) if i > 0 else segn[i]
            n1 = avg(segn[i], segn[i + 1]) if i + 1 < len(segn) else segn[i]
        band(p, cx, cz, ra, ya, rb, yb, sides, role_i, strip_i, smooth=smooth, inner=inner, a0=a0, n0=n0, n1=n1)


def disc(p, cx, cz, r, y, sides, up, role, strip, a0=0.0):
    pts = [(cx + r * math.cos(a0 + 2 * math.pi * i / sides), y, cz + r * math.sin(a0 + 2 * math.pi * i / sides)) for i in range(sides)]
    p.face(pts, role, strip, hint=(0, 1 if up else -1, 0), axes=(0, 2))


def prism(p, poly, y0, y1, role, strip, top=True, bottom=False, top_role=None, top_strip=None, side=None):
    """A vertical prism over a convex polygon [(x, z), ...]; side: {edge index: (role, strip)}."""
    cx = sum(q[0] for q in poly) / len(poly); cz = sum(q[1] for q in poly) / len(poly)
    for i in range(len(poly)):
        (xa, za), (xb, zb) = poly[i], poly[(i + 1) % len(poly)]
        hint = ((xa + xb) / 2 - cx, 0.0, (za + zb) / 2 - cz)
        r, s = (side or {}).get(i, (role, strip))
        p.face([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], r, s, hint=hint)
    if top: p.face([(x, y1, z) for x, z in poly], top_role or role, top_strip or strip, hint=(0, 1, 0), axes=(0, 2))
    if bottom: p.face([(x, y0, z) for x, z in poly], role, strip, hint=(0, -1, 0), axes=(0, 2))


def crect(x0, x1, z0, z1, c):
    """A rectangle with its corners chamfered by c (c = 0: the plain rectangle)."""
    if c <= 0: return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
    return [(x0 + c, z0), (x1 - c, z0), (x1, z0 + c), (x1, z1 - c), (x1 - c, z1), (x0 + c, z1), (x0, z1 - c), (x0, z0 + c)]


def cbox(p, x0, x1, y0, y1, z0, z1, c, role, strip, **kw):
    """A box with chamfered vertical edges (c >= 0.15 where an ink line is wanted)."""
    prism(p, crect(x0, x1, z0, z1, c), y0, y1, role, strip, **kw)


def ngon(cx, cz, r, n, a0=0.0):
    return [(cx + r * math.cos(a0 + 2 * math.pi * i / n), cz + r * math.sin(a0 + 2 * math.pi * i / n)) for i in range(n)]


def beam(p, a, b, t, role, strip, caps=(False, False), tw=None):
    """A square bar (t x tw) from a to b."""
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


def tub(p, cx, cz, y0, y1, rb, rt, sides, rim=0.18, rim_h=0.45, glow=True, bottom=False):
    """A ladle or vat: tapered steel tub (mass, plated), a rolled rim (trim) and a slag surface (glow)."""
    if bottom: disc(p, cx, cz, rb, y0, sides, False, 'mass', 'plated')
    band(p, cx, cz, rb, y0, rt, y1, sides, 'mass', 'plated', smooth=True)
    R = rt + rim
    band(p, cx, cz, rt, y1, R, y1, sides, 'trim', 'trim')                                   # soffit under the rim
    band(p, cx, cz, R, y1, R, y1 + rim_h, sides, 'trim', 'trim', smooth=True)
    band(p, cx, cz, R, y1 + rim_h, rt - 0.12, y1 + rim_h, sides, 'trim', 'trim')            # rim top
    band(p, cx, cz, rt - 0.12, y1 + rim_h - 0.3, rt - 0.12, y1 + rim_h, sides, 'mass', 'plated', inner=True)
    disc(p, cx, cz, rt - 0.12, y1 + rim_h - 0.3, sides, True, 'glow' if glow else 'glass', 'glow')


# ---------------------------------------------------------------- smelter-stack
@landmark('smelter-stack', footprint=(8, 8), height=60, world='Stack (132, 368)-(140, 376), ChimneyH 60, beside the smelter (92-132, 352-392, 28 high)',
          pivot='world (132, 0, 368)', scale='none (one stack)', recipe='Smelter: Rust mass, Ochre trim (bands and cap)')
def smelter_stack(lod):
    p = Piece('smelter-stack', 8, 60, 0.0, 'landmark', roof=True, depth=8)
    sides = (20, 12, 8)[lod]; cx = cz = 4.0
    c = (0.4, 0.4, 0.0)[lod]
    cbox(p, 0, 8, 0, 3.4, 0, 8, c, 'mass', 'plinth', top=False)                              # square brick plinth
    cbox(p, 0.1, 7.9, 3.4, 4.0, 0.1, 7.9, c, 'trim', 'trim')                                  # its cap, an ink line at 4 m
    r = lambda y: 3.7 - 0.8 * (y - 4.0) / 52.0                                              # the shaft tapers 3.7 to 2.9
    bands = (12, 24, 36, 48)                                                                # FoundryGen's Ochre courses, 1 m each
    edges = [4.0] + [y for b in bands for y in (b, b + 1)] + [56.0]
    for ya, yb in zip(edges[::2], edges[1::2]):                                             # shaft runs between the bands
        if lod == 0:                                                                        # 2 m sheet courses, the plated strip 1:1
            ys = [ya + 2 * k for k in range(int((yb - ya) // 2) + 1)]
            if ys[-1] < yb - 1e-6: ys.append(yb)
            for y0, y1 in zip(ys, ys[1:]):
                band(p, cx, cz, r(y0), y0, r(y1), y1, sides, 'mass', 'plated', smooth=True, vf=(0.0, (y1 - y0) / 2.0))
        else:
            band(p, cx, cz, r(ya), ya, r(yb), yb, sides, 'mass', 'plated' if lod == 1 else 'panel', smooth=True)
    for b in bands:
        if lod < 2:                                                                         # a band 0.2 proud: two ink lines
            R = r(b) + 0.2
            band(p, cx, cz, r(b), b, R, b, sides, 'trim', 'trim')
            band(p, cx, cz, R, b, R, b + 1, sides, 'trim', 'trim', smooth=True)
            band(p, cx, cz, R, b + 1, r(b + 1), b + 1, sides, 'trim', 'trim')
        else:
            band(p, cx, cz, r(b), b, r(b + 1), b + 1, sides, 'trim', 'trim', smooth=True)
    r56 = r(56.0)
    if lod < 2:                                                                             # flared cap, open dark throat
        prof = [(r56, 56.0), (r56 + 0.55, 57.0), (r56 + 0.55, 59.6), (r56 + 0.25, 60.0), (r56 - 0.35, 60.0)]
        revolve(p, cx, cz, prof, sides, 'trim', 'trim')
        band(p, cx, cz, r56 - 0.35, 58.2, r56 - 0.35, 60.0, sides, 'glass', 'trim', inner=True)
        disc(p, cx, cz, r56 - 0.35, 58.2, sides, True, 'glass', 'trim')
    else:
        band(p, cx, cz, r56, 56.0, r56 + 0.4, 60.0, sides, 'trim', 'trim')
        disc(p, cx, cz, r56 + 0.4, 60.0, sides, True, 'glass', 'trim')
    return p


# ---------------------------------------------------------------- cooling-tower
TOWER_D, TOWER_H = 34.0, 50.0


@landmark('cooling-tower', footprint=(34, 34), height=50,
          world='4 towers centred (218 | 322, 350 | 440); drawn diameter 32-34 (r 16-17), height 40-55, waist at 60 % narrows by 2',
          voxel_fit='mesh radius 16.9 at the foot (voxel 17), 13.2 at the waist (voxel 15 above 0.6 h): up to 2.5 m inside the voxel wall from about 20 m up, so a shot there stops short of the drawn shell',
          pivot='footprint lower-left (cx - r, 0, cz - r); the mesh is centred at (17, 17)',
          scale='X and Z by 2r / 34, Y by h / 50 (per tower, from the same draws FoundryGen makes)', recipe='Cooling tower: Stone mass, Slate trim rings, dark core')
def cooling_tower(lod):
    p = Piece('cooling-tower', TOWER_D, TOWER_H, 0.0, 'landmark', roof=True, depth=TOWER_D)
    R = TOWER_D / 2; cx = cz = R
    sides = (40, 24, 12)[lod]; rows = (12, 6, 3)[lod]; legs = (24, 12, 0)[lod]
    a, yw, b = 13.2, 37.0, 39.7                                                              # hyperboloid: r(5.2) 16.9, waist 13.2 at 37, top 13.9
    r = lambda y: a * math.sqrt(1 + ((y - yw) / b) ** 2)
    ys0, H = 5.2, TOWER_H
    shell = [(r(ys0 + (H - 1.2 - ys0) * k / rows), ys0 + (H - 1.2 - ys0) * k / rows) for k in range(rows + 1)]
    revolve(p, cx, cz, shell, sides, 'mass', 'panel', smooth=True)
    rt = r(H - 1.2)
    if lod < 2:
        for yr in (22.5, 40.0):                                                              # the recipe's two ink rings
            rr = r(yr); RR = rr + 0.18
            band(p, cx, cz, rr, yr, RR, yr, sides, 'trim', 'trim')
            band(p, cx, cz, RR, yr, RR, yr + 0.7, sides, 'trim', 'trim', smooth=True)
            band(p, cx, cz, RR, yr + 0.7, r(yr + 0.7), yr + 0.7, sides, 'trim', 'trim')
        RL = rt + 0.3                                                                        # rolled lip at the rim
        band(p, cx, cz, rt, H - 1.2, RL, H - 1.2, sides, 'trim', 'trim')
        band(p, cx, cz, RL, H - 1.2, RL, H, sides, 'trim', 'trim', smooth=True)
        band(p, cx, cz, RL, H, rt - 0.45, H, sides, 'trim', 'trim')
    else:
        band(p, cx, cz, rt, H - 1.2, rt, H, sides, 'trim', 'trim', smooth=True)
        band(p, cx, cz, rt, H, rt - 0.45, H, sides, 'trim', 'trim')
    # the inside seen from above: concrete down to the dark core
    floor = (36.0, 40.0, 46.0)[lod]
    inner = [(r(y) - 0.45, y) for y in ([H, (H + floor) / 2, floor] if lod < 2 else [H, floor])]
    revolve(p, cx, cz, inner[::-1], sides, 'mass', 'panel', smooth=True, inner=True)
    disc(p, cx, cz, r(floor) - 0.45, floor, sides, True, 'glass', 'panel')
    # the foot: ring beam, the open gap (dark core), the lattice of legs, the curb
    if lod < 2:
        band(p, cx, cz, 15.3, 4.4, 16.95, 4.4, sides, 'trim', 'trim')                       # soffit
        band(p, cx, cz, 16.95, 4.4, 16.95, ys0, sides, 'trim', 'trim', smooth=True)
        band(p, cx, cz, 16.95, ys0, r(ys0), ys0, sides, 'trim', 'trim')
        band(p, cx, cz, 15.3, 0.5, 15.3, 4.4, sides, 'glass', 'panel', smooth=True)        # dark core behind the legs
        band(p, cx, cz, 16.95, 0.0, 16.95, 0.5, sides, 'mass', 'plinth', smooth=True)       # curb
        band(p, cx, cz, 16.95, 0.5, 15.3, 0.5, sides, 'mass', 'plinth')
        rl = 16.2
        for k in range(legs):                                                               # a zig-zag of raking legs
            t0 = 2 * math.pi * k / legs; th = 2 * math.pi * (k + 0.5) / legs; t1 = 2 * math.pi * (k + 1) / legs
            g = (cx + rl * math.cos(th), 0.5, cz + rl * math.sin(th))
            for t in (t0, t1):
                beam(p, g, (cx + rl * math.cos(t), 4.4, cz + rl * math.sin(t)), 0.45, 'trim', 'trim')
    else:
        band(p, cx, cz, 16.8, 0.0, r(ys0), ys0, sides, 'glass', 'panel')                    # the foot as one dark band
    return p


# ---------------------------------------------------------------- ladle-gantry
@landmark('ladle-gantry', footprint=(60, 12), height=33.6,
          world='Strike site 1: Gallery (170, 82)-(230, 94), deck 12-14 (GalleryThick 2, DeckY 14); legs 2 x 2 at x 172, 214, 226, z 92, 0-12; vats 4 x 4 x 4 at x 172, 180, 216, 224, z 86, on the deck',
          pivot='world (170, 0, 82)', scale='none',
          recipe='Gantry: Rust mass, Ochre trim (deck, rails, rims); slag glow in the vats and the ladle',
          view_only_above_deck='portal posts at the deck ends (x 0.2-1.2 and 58.8-59.8), girders, trolley and the hanging ladle (underside 23.6, 9.6 m over the deck)')
def ladle_gantry(lod):
    p = Piece('ladle-gantry', 60, 33.6, 0.0, 'landmark', roof=True, depth=12)
    vs = (12, 8, 6)[lod]
    # deck (FoundryGen: 12 to 14): a slab over girders at LOD0, one box further out
    if lod == 0:
        p.box(0, 60, 13.2, 14, 0, 12, 'mass', 'trim', faces='FKLRB')
        p.face([(0, 14, 0), (60, 14, 0), (60, 14, 12), (0, 14, 12)], 'trim', 'plated', hint=(0, 1, 0))
        for z in (0.0, 5.6, 11.3):
            p.box(0, 60, 12.0, 13.2, z, z + 0.7, 'mass', 'trim', faces='FKBLR')
        for x in range(3, 60, 6):
            for z0, z1 in ((0.7, 5.6), (6.3, 11.3)):
                p.box(x, x + 0.5, 12.4, 13.2, z0, z1, 'mass', 'trim', faces='LRB')
    else:
        p.box(0, 60, 12, 14, 0, 12, 'mass', 'trim', faces='FKLRB')
        p.face([(0, 14, 0), (60, 14, 0), (60, 14, 12), (0, 14, 12)], 'trim', 'plated', hint=(0, 1, 0))
    # rails, 1 m (the gantry recipe)
    if lod < 2:
        for z0 in (0.05, 11.8):
            for x in [i * (3 if lod == 0 else 6) for i in range(int(60 / (3 if lod == 0 else 6)) + 1)]:
                x = min(max(x, 0.05), 59.8)
                p.box(x, x + 0.15, 14, 14.95, z0, z0 + 0.15, 'trim', 'trim', faces='FKLR')
            p.box(0, 60, 14.95, 15.1, z0, z0 + 0.15, 'trim', 'trim', faces='FKTB')
            if lod == 0: p.box(0, 60, 14.45, 14.55, z0 + 0.02, z0 + 0.13, 'trim', 'trim', faces='FKTB')
    # legs (Strike supports): chamfered columns on a foot, knee braces along the deck
    for lx in (2, 44, 56):
        cb = 0.25 if lod < 2 else 0.0
        cbox(p, lx - 0.15, lx + 2.15, 0, 1.0, 9.85, 12, cb, 'mass', 'plinth')
        cbox(p, lx, lx + 2, 1.0, 12, 10, 12, cb, 'mass', 'panel', top=False)
        if lod < 2:
            for sgn in (-1, 1):
                x0 = lx + 1 + sgn * 1.0; x1 = lx + 1 + sgn * 4.0
                if 0.3 <= x1 <= 59.7:
                    beam(p, (x0, 9.0, 11.0), (x1, 12.0, 11.0), 0.4, 'mass', 'trim')
    # vats on the deck: ladle tubs in their 4 x 4 cells
    for vx in (2, 10, 46, 54):
        cxv, czv = vx + 2.0, 6.0
        p.box(vx + 0.4, vx + 3.6, 14, 14.35, 4.4, 7.6, 'trim', 'trim', faces='FKLRT')
        tub(p, cxv, czv, 14.35, 17.55, 1.5, 1.82, vs)
        if lod == 0:
            for sgn in (-1, 1):
                p.box(cxv + sgn * 1.72 - 0.14, cxv + sgn * 1.72 + 0.14, 16.4, 16.9, czv - 0.3, czv + 0.3, 'trim', 'trim', faces='FKTBLR')
    # portal: posts at the deck ends, braced, cap beams, two crane girders, a trolley, the hanging ladle
    cp = 0.15 if lod < 2 else 0.0
    for x0 in (0.2, 58.8):
        for z0 in (0.4, 10.6):
            cbox(p, x0, x0 + 1.0, 14, 30, z0, z0 + 1.0, cp, 'mass', 'panel', top=False)
        if lod < 2:
            beam(p, (x0 + 0.5, 15.0, 1.4), (x0 + 0.5, 29.0, 10.6), 0.35, 'mass', 'trim')
            beam(p, (x0 + 0.5, 15.0, 10.6), (x0 + 0.5, 29.0, 1.4), 0.35, 'mass', 'trim')
        p.box(x0 - 0.2, x0 + 1.2, 30, 32, 0, 12, 'mass', 'trim', faces='FKLRTB')
    for z0, z1 in ((2.4, 3.4), (8.6, 9.6)):
        if lod == 0:                                                                        # truss girder (concept B)
            p.box(1.4, 58.6, 30, 30.4, z0, z1, 'mass', 'trim', faces='FKTB')
            p.box(1.4, 58.6, 31.6, 32, z0, z1, 'mass', 'trim', faces='FKTB')
            n = 16; step = (58.6 - 1.4) / n
            for i in range(n):
                xa = 1.4 + i * step; xb = xa + step
                beam(p, (xa + 0.1, 30.4, (z0 + z1) / 2), (xa + 0.1, 31.6, (z0 + z1) / 2), 0.25, 'mass', 'trim', tw=0.7)
                ya, yb = (30.4, 31.6) if i % 2 == 0 else (31.6, 30.4)
                beam(p, (xa + 0.2, ya, (z0 + z1) / 2), (xb, yb, (z0 + z1) / 2), 0.2, 'mass', 'trim', tw=0.6)
        else:
            p.box(1.4, 58.6, 30, 32, z0, z1, 'mass', 'trim', faces='FKTB')
    p.box(27.5, 32.5, 32, 33.6, 1.8, 10.2, 'trim', 'plated', faces='FKLRT')                 # trolley
    if lod == 0:
        p.box(28.0, 29.6, 30.6, 32.0, 4.6, 7.4, 'mass', 'trim', faces='FKLRB')              # hoist block between the girders
    cxl, czl = 30.0, 6.0
    if lod < 2:
        for dx in (-0.6, 0.6):
            beam(p, (cxl + dx, 32.0 if lod else 30.6, czl), (cxl + dx, 29.6, czl), 0.12, 'glass', 'trim')
        p.box(cxl - 2.6, cxl + 2.6, 29.2, 29.6, czl - 0.3, czl + 0.3, 'trim', 'trim', faces='FKLRTB')   # bail cross bar
        for sgn in (-1, 1):
            p.box(cxl + sgn * 2.45 - 0.15, cxl + sgn * 2.45 + 0.15, 26.6, 29.2, czl - 0.25, czl + 0.25, 'trim', 'trim', faces='FKLR')
    else:
        beam(p, (cxl, 32.0, czl), (cxl, 28.0, czl), 0.3, 'glass', 'trim')
    tub(p, cxl, czl, 23.6, 27.3, 1.85, 2.2, vs, rim=0.2, rim_h=0.5, bottom=True)
    return p


# ---------------------------------------------------------------- state-booth
@landmark('state-booth', footprint=(4, 4), height=4,
          world='a gate fixture section 12 names (scale house 168-184 x 40-50, quay gate, lane barrier); section 13: 4 x 4 x 4, set St',
          pivot='footprint lower-left on the ground; front (windows, counter, the barrier housing) faces +Z, the housing on the +X side',
          scale='none', recipe='State: Slate mass, GovRed trim (the band and the barrier housing only), gunmetal glass role (roof slab, glass), GovRed lamp (glow)')
def state_booth(lod):
    p = Piece('state-booth', 4, 4, 0.0, 'landmark', roof=True, depth=4)
    c = (0.15, 0.15, 0.0)[lod]
    cbox(p, 0.15, 3.85, 0, 0.2, 0.15, 3.85, 0.1 if lod < 2 else 0, 'mass', 'plinth')       # concrete pad
    cbox(p, 0.4, 3.1, 0.2, 1.05, 0.4, 3.6, c, 'mass', 'plated', top=False)                  # lower body
    cbox(p, 0.35, 3.15, 1.05, 1.3, 0.35, 3.65, c, 'trim', 'trim')                           # the GovRed band (sill)
    # glazed cab: front, left and right glass, back solid
    side = {0: ('mass', 'panel'), 1: ('glass', 'glazing'), 2: ('glass', 'glazing'), 3: ('glass', 'glazing')}
    prism(p, [(0.45, 0.45), (3.05, 0.45), (3.05, 3.55), (0.45, 3.55)], 1.3, 2.6, 'mass', 'panel', top=False, side=side)
    if lod < 2:
        for x, z in ((0.4, 0.4), (2.88, 0.4), (2.88, 3.42), (0.4, 3.42)):                   # corner posts, proud of the glass
            p.box(x, x + 0.22, 1.3, 2.6, z, z + 0.18, 'mass', 'trim', faces='FKLR')
    cbox(p, 0.4, 3.1, 2.6, 2.85, 0.4, 3.6, c, 'mass', 'trim', top=False)                   # head
    cbox(p, 0.1, 3.9, 2.85, 3.15, 0.1, 3.9, c, 'glass', 'trim', bottom=True)               # roof slab, gunmetal
    # the barrier arm housing (the arm itself is state-barrier)
    cbox(p, 3.3, 3.9, 0, 1.15, 2.9, 3.8, 0.08 if lod < 2 else 0, 'trim', 'trim')
    if lod < 2:
        p.box(3.45, 3.75, 0.8, 1.05, 3.8, 3.95, 'glass', 'trim', faces='FLRTB')              # arm hub
        p.box(0.8, 2.7, 1.25, 1.35, 3.65, 3.85, 'mass', 'trim', faces='FTBLR')               # counter
        p.face([(1.2, 0.2, 0.39), (2.2, 0.2, 0.39), (2.2, 2.5, 0.39), (1.2, 2.5, 0.39)], 'mass', 'door', hint=(0, 0, -1), u=('fit', 0.0, 2.0))
        p.box(1.0, 2.2, 3.15, 3.55, 0.8, 1.8, 'mass', 'plated', faces='FKLRT')               # roof unit
        prism(p, ngon(2.9, 3.0, 0.16, 6 if lod == 0 else 4), 3.15, 3.5, 'glow', 'glow')     # GovRed beacon
        if lod == 0:
            beam(p, (0.6, 3.15, 0.6), (0.6, 4.0, 0.6), 0.06, 'glass', 'trim')                 # whip antenna
            p.box(3.0, 3.6, 2.25, 2.5, 3.65, 3.95, 'glass', 'trim', faces='FLRTB')            # camera over the window
    return p


# ---------------------------------------------------------------- spire-top
@landmark('spire-top', footprint=(10, 10), height=48,
          world='Control spire (492, 417)-(532, 457), 48 high; uplink tower 8 x 8 at (508, 433), 48 to 94 (UplinkW 8, UplinkTop 94), its GovRed ring 10 x 10 at y 90',
          pivot='world (507, 48, 432): the uplink ring\'s 10 x 10 footprint, on the spire roof', scale='none; tops out at 96 (section 13: tower to 96)',
          recipe='Control spire: Slate mass, gunmetal glass role (ledges, dish back, masts), GovRed trim (the light ring band only), GovRed lamps (glow)')
def spire_top(lod):
    p = Piece('spire-top', 10, 48, 0.0, 'landmark', roof=True, depth=10)
    c = (0.6, 0.6, 0.0)[lod]
    cbox(p, 0.8, 9.2, 0, 1.2, 0.8, 9.2, c, 'mass', 'plinth', top=False)
    cbox(p, 1, 9, 1.2, 20, 1, 9, c, 'mass', 'panel', top=False)
    cbox(p, 0.9, 9.1, 20, 20.6, 0.9, 9.1, c, 'glass', 'trim')                               # setback ledge
    cbox(p, 1.5, 8.5, 20.6, 40, 1.5, 8.5, c * 0.8, 'mass', 'panel', top=False)
    cbox(p, 1.4, 8.6, 40, 40.6, 1.4, 8.6, c * 0.8, 'glass', 'trim')
    cbox(p, 2, 8, 40.6, 42, 2, 8, c * 0.6, 'mass', 'panel', top=False)
    if lod == 0:                                                                            # slit windows, a hair proud
        for (lo, hi, y0, y1, zf) in ((1, 9, 3, 18, 0.04), (1.5, 8.5, 22, 38, 0.04)):
            for xa in ((lo + 2.2, lo + 2.8), (hi - 2.8, hi - 2.2)) if lo == 1 else ((4.7, 5.3),):
                a, b = xa
                p.face([(a, y0, hi + zf), (b, y0, hi + zf), (b, y1, hi + zf), (a, y1, hi + zf)], 'glass', 'glazing', hint=(0, 0, 1))
                p.face([(a, y0, lo - zf), (b, y0, lo - zf), (b, y1, lo - zf), (a, y1, lo - zf)], 'glass', 'glazing', hint=(0, 0, -1))
                p.face([(hi + zf, y0, a), (hi + zf, y0, b), (hi + zf, y1, b), (hi + zf, y1, a)], 'glass', 'glazing', hint=(1, 0, 0))
                p.face([(lo - zf, y0, a), (lo - zf, y0, b), (lo - zf, y1, b), (lo - zf, y1, a)], 'glass', 'glazing', hint=(-1, 0, 0))
    # the light ring (FoundryGen's GovRed ring at y 90): a band with lamps
    n = (16, 12, 8)[lod]; RR = 4.95 if lod < 2 else 4.6; a0 = math.pi / n
    band(p, 5, 5, 3.2, 42, RR, 42, n, 'trim', 'trim', a0=a0)
    band(p, 5, 5, RR, 42, RR, 43, n, 'trim', 'trim', a0=a0)
    band(p, 5, 5, RR, 43, 3.6, 43, n, 'trim', 'trim', a0=a0)
    ap = RR * math.cos(math.pi / n)
    if lod < 2:
        for i in range(n):
            t = a0 + 2 * math.pi * (i + 0.5) / n
            beam(p, (5 + (ap - 0.05) * math.cos(t), 42.5, 5 + (ap - 0.05) * math.sin(t)),
                 (5 + (ap + 0.04) * math.cos(t), 42.5, 5 + (ap + 0.04) * math.sin(t)), 0.5, 'glow', 'glow', caps=(False, True), tw=0.9)
    prism(p, ngon(5, 5, 3.6, 8, math.pi / 8), 43, 44.2, 'mass', 'panel')                   # equipment drum
    # the dish: a paraboloid looking 40 degrees above the horizon toward +X
    el = math.radians(40); nrm = (math.cos(el), math.sin(el), 0.0)
    e1 = (0.0, 0.0, 1.0); e2 = K._cross(nrm, e1)
    C = (5.0, 45.65, 5.0); k = 0.12
    radii = ((0.5, 1.2, 1.9, 2.4), (1.2, 2.4), (2.4,))[lod]; ds = (16, 12, 8)[lod]
    def D(rr, t, back=0.0):
        h = k * rr * rr - back
        return tuple(C[m] + e1[m] * rr * math.cos(t) + e2[m] * rr * math.sin(t) + nrm[m] * h for m in range(3))
    for back, role, sgn in ((0.0, 'mass', 1), (0.08, 'glass', -1)):
        hint = tuple(sgn * c for c in nrm)
        prev = 0.0
        for rr in radii:
            for i in range(ds):
                t0 = 2 * math.pi * i / ds; t1 = 2 * math.pi * (i + 1) / ds
                if prev == 0.0:
                    p.face([D(0, 0, back), D(rr, t0, back), D(rr, t1, back)], role, 'panel', hint=hint)
                else:
                    p.face([D(prev, t0, back), D(rr, t0, back), D(rr, t1, back), D(prev, t1, back)], role, 'panel', hint=hint)
            prev = rr
    if lod < 2:                                                                             # rim edge, so the dish has a thickness
        R2 = radii[-1]
        for i in range(ds):
            t0 = 2 * math.pi * i / ds; t1 = 2 * math.pi * (i + 1) / ds; tm = (t0 + t1) / 2
            out = tuple(e1[m] * math.cos(tm) + e2[m] * math.sin(tm) for m in range(3))
            p.face([D(R2, t0), D(R2, t1), D(R2, t1, 0.08), D(R2, t0, 0.08)], 'glass', 'trim', hint=out)
    base = tuple(C[m] - nrm[m] * 0.3 for m in range(3))
    beam(p, (5.0, 44.2, 5.0), base, 0.6, 'glass', 'trim')                                    # mount
    if lod < 2:
        beam(p, C, tuple(C[m] + nrm[m] * 1.8 for m in range(3)), 0.12, 'glass', 'trim')      # feed arm
        beam(p, tuple(C[m] + nrm[m] * 1.8 for m in range(3)), tuple(C[m] + nrm[m] * 2.1 for m in range(3)), 0.35, 'glass', 'trim', caps=(True, True))
        beam(p, (8.0, 44.2, 2.2), (8.0, 47.6, 2.2), 0.15, 'glass', 'trim')                   # antenna
        beam(p, (8.0, 47.6, 2.2), (8.0, 48.0, 2.2), 0.3, 'glow', 'glow', caps=(False, True))  # its red tip lamp
    return p


# ---------------------------------------------------------------- conveyor-bridge
@landmark('conveyor-bridge', footprint=(4, 4), height=4,
          world='section 13: 4 wide x up to 25 span x 4, underside 14 or more, hall wall to hall wall across the hall-row canyon (Gen builds its voxels in slice 4)',
          pivot='the module\'s lower-left on the bridge underside; +X along the span, Z across (0 to 4), Y up; the flat top at y 4 is the standable walk',
          scale='a 4 m module: lay n = round(span / 4) end to end and scale X by span / (4 n)',
          recipe='Foundry: Rust mass (cladding, slab), Ochre trim (truss, roof deck as the hall roof texture)')
def conveyor_bridge(lod):
    p = Piece('conveyor-bridge', 4, 4, 0.0, 'landmark', roof=True, depth=4)
    if lod == 2:
        p.box(0, 4, 0, 4, 0, 4, 'mass', 'plated', faces='FKB')
        p.face([(0, 4, 0), (4, 4, 0), (4, 4, 4), (0, 4, 4)], 'trim', 'roof', hint=(0, 1, 0))
        end_caps(p)
        return p
    if lod == 1:
        for zf, hz in ((0.0, -1), (4.0, 1)):
            q = lambda y0, y1, role, strip: p.face([(0, y0, zf), (4, y0, zf), (4, y1, zf), (0, y1, zf)], role, strip, hint=(0, 0, hz))
            q(0, 0.85, 'trim', 'trim'); q(0.85, 2.0, 'mass', 'plated'); q(2.0, 2.8, 'glass', 'glazing'); q(2.8, 3.45, 'mass', 'plated'); q(3.45, 4.0, 'trim', 'trim')
        p.face([(0, 0, 0), (4, 0, 0), (4, 0, 4), (0, 0, 4)], 'mass', 'plated', hint=(0, -1, 0))
        p.face([(0, 4, 0), (4, 4, 0), (4, 4, 4), (0, 4, 4)], 'trim', 'roof', hint=(0, 1, 0))
        end_caps(p)
        return p
    p.box(0, 4, 0, 0.5, 0.3, 3.7, 'mass', 'plated', faces='B')                              # slab underside
    for side in (0, 1):
        z0, z1 = (0.0, 0.3) if side == 0 else (3.7, 4.0)
        out = 'K' if side == 0 else 'F'; inn = 'F' if side == 0 else 'K'
        p.box(0, 4, 0, 0.85, z0, z1, 'trim', 'trim', faces=out + 'TB')                      # bottom chord
        p.box(0, 4, 3.45, 4.0, z0, z1, 'trim', 'trim', faces=out + 'B')                     # top chord (its top is the roof)
        for x in (0.0, 3.7):
            p.box(x, x + 0.3, 0.85, 3.45, z0, z1, 'trim', 'trim', faces=out + inn + 'LR')   # posts
        zc = (z0 + z1) / 2
        beam(p, (0.3, 0.85, zc), (3.7, 3.45, zc), 0.22, 'trim', 'trim')                      # diagonal
        # cladding set back behind the truss, a band of small windows
        zc2, hz = (0.3, -1) if side == 0 else (3.7, 1)
        q = lambda y0, y1, role, strip: p.face([(0.3, y0, zc2), (3.7, y0, zc2), (3.7, y1, zc2), (0.3, y1, zc2)], role, strip, hint=(0, 0, hz))
        q(0.85, 2.0, 'mass', 'plated'); q(2.0, 2.8, 'glass', 'glazing'); q(2.8, 3.45, 'mass', 'plated')
    p.face([(0, 4, 0), (4, 4, 0), (4, 4, 4), (0, 4, 4)], 'trim', 'roof', hint=(0, 1, 0))     # the walk: hall roof texture
    p.box(0, 4, 3.45, 4.0, 0.3, 3.7, 'mass', 'trim', faces='B')                              # soffit inside, under the roof
    end_caps(p)
    return p


def end_caps(p):
    """Dark end faces at x 0 and x 4 (the tube's inside seen end on); between two modules they face away from each
    other and are culled, at a run's end they close the tube against the hall wall."""
    p.face([(0, 0, 0), (0, 0, 4), (0, 4, 4), (0, 4, 0)], 'glass', 'panel', hint=(-1, 0, 0))
    p.face([(4, 0, 0), (4, 0, 4), (4, 4, 4), (4, 4, 0)], 'glass', 'panel', hint=(1, 0, 0))


# ---------------------------------------------------------------- run
def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    only = argv[argv.index('--only') + 1] if '--only' in argv else None
    out_art = os.path.join(K.REPO, 'art', 'drafts', 'ASSET-085', 'meshes')
    out_unity = os.path.join(K.REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'FoundryKit', 'Landmarks')
    os.makedirs(out_unity, exist_ok=True)
    table_path = os.path.join(K.REPO, 'art', 'hardlight', 'kit', 'foundry', 'pieces.json')
    table = json.load(open(table_path))
    errors = []
    K.clear_scene()
    for pid, (fn, meta) in LANDMARKS.items():
        if only and pid != only: continue
        row = {'w': None, 'h': None, 'depth': None, 'kind': 'landmark', 'roof': True, 'dir': 'FoundryKit/Landmarks'}
        for lod in (0, 1, 2):
            p = fn(lod)
            errs = p.check()
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            name = 'kit-f-%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out_art, name + '.glb')
            K.export_glb(ob, path)
            shutil.copyfile(path, os.path.join(out_unity, name + '.glb'))
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > BUDGET[lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, st['tris'], BUDGET[lod]))
            row.update({'w': p.w, 'h': p.h, 'depth': p.depth})
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = BUDGET[lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
        row.update({k: v for k, v in meta.items()})
        if pid == 'spire-top': row['pending_id'] = True                                     # section 13 has control-spire, not its top
        table[pid] = row
        print('%-16s tri %5d / %4d / %3d  %g x %g, %g high' % (pid, row['tri0'], row['tri1'], row['tri2'], row['w'], row['depth'], row['h']))
    json.dump(table, open(table_path, 'w'), indent=1)
    print('merged landmark rows into', os.path.relpath(table_path, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
