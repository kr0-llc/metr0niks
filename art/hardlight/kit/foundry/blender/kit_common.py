"""Shared helpers for the Foundry city kit (set f): grid, bevelled trims, strip UVs, role vertex colours, LODs, glTF export.

Piece space (what every build function writes): metres, origin at the piece's lower-left corner on the wall plane,
+x along the face, +y up, +z out of the wall. Roof pieces: +x along the ridge run, +z across the roof, +y up, on y = 0.
Blender is Z-up, so a piece point (x, y, z) is stored as Blender (x, -z, y); the glTF exporter (Y-up) writes it back
as glTF (x, y, z), which is the contract's frame.

Every face carries exactly one role (COLOR_0, linear RGB): mass (1,0,0), trim (0,1,0), glow (0,0,1), glass (0,0,0),
and one atlas strip (trim_layout.json). Faces own their vertices (hard normals, the ink pass draws on the breaks),
except faces in a smooth group (pipes), which share them.
"""
import json, math, os
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
LAYOUT = json.load(open(os.path.join(HERE, 'trim_layout.json')))
ATLAS_PX = LAYOUT['size_px']; PPM = LAYOUT['px_per_m']; U_M = ATLAS_PX / PPM; PAD = LAYOUT['pad_px']
STRIPS = {s['name']: s for s in LAYOUT['strips']}
ROLE = {'mass': (1.0, 0.0, 0.0), 'trim': (0.0, 1.0, 0.0), 'glow': (0.0, 0.0, 1.0), 'glass': (0.0, 0.0, 0.0)}

# Grid (design/city-planning.md section 13)
BAY, FLOOR, BASE, TOP_BAND = 4.0, 4.0, 8.0, 4.0
# Budgets (design/plans/2026-11-20-foundry-city-kit.md section 2): LOD0, LOD1
BUDGET = {'bay': (80, 16), 'pier': (120, 24), 'roof': (40, 12), 'clutter': (150, 0)}


def strip_v(name):
    """(v0, v1) of a strip in UV space (v up from the bottom), inset by the pad."""
    s = STRIPS[name]
    top = 1.0 - (s['y_px'] + PAD) / ATLAS_PX
    bot = 1.0 - (s['y_px'] + s['h_px'] - PAD) / ATLAS_PX
    return bot, top


def _sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def _cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def _dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def _norm(a):
    l = math.sqrt(_dot(a, a)) or 1.0
    return (a[0] / l, a[1] / l, a[2] / l)


def newell(pts):
    n = [0.0, 0.0, 0.0]
    for i, p in enumerate(pts):
        q = pts[(i + 1) % len(pts)]
        n[0] += (p[1] - q[1]) * (p[2] + q[2]); n[1] += (p[2] - q[2]) * (p[0] + q[0]); n[2] += (p[0] - q[0]) * (p[1] + q[1])
    return _norm(n)


class Piece:
    """Collects faces in piece space, then becomes one Blender mesh object."""

    def __init__(self, pid, w, h, relief, kind, nominal_h=None, roof=False, depth=None):
        self.id, self.w, self.h, self.relief, self.kind = pid, w, h, relief, kind
        self.nominal_h = nominal_h if nominal_h is not None else h
        self.roof, self.depth = roof, depth
        self.faces = []  # dicts: pts, role, uvs, group, normals

    # -- the one primitive
    def face(self, pts, role, strip, hint=None, u=('phys', 0.0), v=('fit',), axes=None, uvs=None, group=None, normals=None):
        pts = [tuple(float(c) for c in p) for p in pts]
        if hint is not None and _dot(newell(pts), hint) < 0:
            pts = pts[::-1]
            if uvs: uvs = uvs[::-1]
            if normals: normals = normals[::-1]
        if uvs is None:
            uvs = self._uvs(pts, strip, u, v, axes)
        self.faces.append({'pts': pts, 'role': role, 'uvs': uvs, 'group': group, 'normals': normals})

    def _uvs(self, pts, strip, u, v, axes):
        n = newell(pts)
        if axes is None:
            ax = max(range(3), key=lambda i: abs(n[i]))
            axes = {2: (0, 1), 0: (2, 1), 1: (0, 2)}[ax]
        a = [p[axes[0]] for p in pts]; b = [p[axes[1]] for p in pts]
        v0, v1 = strip_v(strip); sm = STRIPS[strip]['m']
        if strip in ('trim', 'pipe') and v[0] == 'fit' and u[0] == 'phys' and (max(b) - min(b)) > (max(a) - min(a)) + 1e-6:
            a, b = b, a   # a trim facet taller than wide: run the strip along its length, so the ink lines stay at its edges
        amin, amax = min(a), max(a); bmin, bmax = min(b), max(b)
        out = []
        for ai, bi in zip(a, b):
            if u[0] == 'fit':
                t = (ai - amin) / ((amax - amin) or 1.0); uu = (u[1] + t * (u[2] - u[1])) / U_M
            else:
                uu = (ai + u[1]) / U_M
            if v[0] == 'range':   # V pinned to a y range of the piece (y0 at the strip foot, y1 at its head), shared by every face
                t = min(1.0, max(0.0, (bi - v[1]) / ((v[2] - v[1]) or 1.0)))
            elif v[0] == 'phys' and (bmax - v[1]) <= sm + 1e-6 and bmin >= v[1] - 1e-6:
                t = (bi - v[1]) / sm
            else:
                t = (bi - bmin) / ((bmax - bmin) or 1.0)
            out.append((uu, v0 + t * (v1 - v0)))
        return out

    def tris(self):
        return sum(len(f['pts']) - 2 for f in self.faces)

    # -- shapes
    def rect(self, x0, x1, y0, y1, z, role, strip, **kw):
        """A flat quad facing +z."""
        self.face([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], role, strip, hint=(0, 0, 1), **kw)

    def panel_holes(self, x0, x1, y0, y1, z, holes, role, strip, **kw):
        """A +z panel with rectangular holes, cut into row-wise rectangles."""
        ys = sorted({y0, y1} | {h[2] for h in holes} | {h[3] for h in holes})
        ys = [y for y in ys if y0 <= y <= y1]
        for ya, yb in zip(ys, ys[1:]):
            ym = (ya + yb) / 2
            cuts = sorted((h[0], h[1]) for h in holes if h[2] < ym < h[3])
            xa = x0
            for c0, c1 in cuts:
                if c0 > xa + 1e-6: self.rect(xa, c0, ya, yb, z, role, strip, **kw)
                xa = max(xa, c1)
            if x1 > xa + 1e-6: self.rect(xa, x1, ya, yb, z, role, strip, **kw)

    def extrude_x(self, prof, x0, x1, role, strip, caps=(False, False), skip=(), u=('phys', 0.0), cap_role=None, cap_strip=None,
                  edge_roles=None):
        """Extrude a (z, y) profile along x. prof runs from the wall (z = 0) out and back to the wall; the wall edge
        closes it. skip: edge indices with no face (hidden). caps: n-gons at x0 and x1. edge_roles: per-edge (role, strip)."""
        area = sum(prof[i][0] * prof[(i + 1) % len(prof)][1] - prof[(i + 1) % len(prof)][0] * prof[i][1] for i in range(len(prof)))
        s = 1.0 if area > 0 else -1.0
        for i in range(len(prof) - 1):
            if i in skip: continue
            (za, ya), (zb, yb) = prof[i], prof[i + 1]
            dz, dy = zb - za, yb - ya
            hint = (0.0, -dz * s, dy * s)   # outward (in y, z) of a CCW (z, y) polygon is (dy, -dz)
            hint = (0.0, hint[1], hint[2])
            er, es = (edge_roles or {}).get(i, (role, strip))   # edge_roles: {edge index: (role, strip)} overrides
            self.face([(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb)], er, es, hint=_outward_x(dz, dy, s), u=u)
        for k, x, sign in ((0, x0, -1), (1, x1, 1)):
            if caps[k]:
                self.face([(x, y, z) for z, y in prof], cap_role or role, cap_strip or strip, hint=(sign, 0, 0), axes=(2, 1))

    def extrude_y(self, prof, y0, y1, role, strip, caps=(False, False), skip=(), v=('fit',), cap_role=None, cap_strip=None):
        """Extrude an (x, z) profile along y (pilasters, jambs, piers)."""
        area = sum(prof[i][0] * prof[(i + 1) % len(prof)][1] - prof[(i + 1) % len(prof)][0] * prof[i][1] for i in range(len(prof)))
        s = 1.0 if area > 0 else -1.0
        for i in range(len(prof) - 1):
            if i in skip: continue
            (xa, za), (xb, zb) = prof[i], prof[i + 1]
            dx, dz = xb - xa, zb - za
            hint = (dz * s, 0.0, -dx * s)
            # trims along y: U runs up the piece (128 px/m), V across the facet, so the strip's long ink lines run vertical
            self.face([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], role, strip, hint=hint,
                      axes=(1, 0) if abs(hint[2]) > abs(hint[0]) else (1, 2))
        for k, y, sign in ((0, y0, -1), (1, y1, 1)):
            if caps[k]:
                self.face([(x, y, z) for x, z in prof], cap_role or role, cap_strip or strip, hint=(0, sign, 0), axes=(0, 2))

    def box(self, x0, x1, y0, y1, z0, z1, role, strip, faces='FTBLR', u=('phys', 0.0), v=('fit',), front_strip=None, front_role=None):
        """An axis box against the wall; faces: F front (+z), T top, B bottom, L (-x), R (+x), K back."""
        if 'F' in faces: self.rect(x0, x1, y0, y1, z1, front_role or role, front_strip or strip, u=u, v=v)
        if 'K' in faces: self.face([(x0, y0, z0), (x0, y1, z0), (x1, y1, z0), (x1, y0, z0)], role, strip, hint=(0, 0, -1))
        if 'T' in faces: self.face([(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], role, strip, hint=(0, 1, 0), u=u)
        if 'B' in faces: self.face([(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], role, strip, hint=(0, -1, 0), u=u)
        if 'L' in faces: self.face([(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)], role, strip, hint=(-1, 0, 0))
        if 'R' in faces: self.face([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], role, strip, hint=(1, 0, 0))

    def frame(self, x0, x1, y0, y1, w, zf, role, strip, outer='LRTB', reveals='LRTB'):
        """A window or door surround: mitred front ring at zf, inner reveals back to the wall, outer sides."""
        X0, X1, Y0, Y1 = x0 + w, x1 - w, y0 + w, y1 - w
        ring = {'B': [(x0, y0), (x1, y0), (X1, Y0), (X0, Y0)], 'R': [(x1, y0), (x1, y1), (X1, Y1), (X1, Y0)],
                'T': [(x1, y1), (x0, y1), (X0, Y1), (X1, Y1)], 'L': [(x0, y1), (x0, y0), (X0, Y0), (X0, Y1)]}
        for k, q in ring.items():
            if k == 'B' and y0 == Y0: continue
            self.face([(x, y, zf) for x, y in q], role, strip, hint=(0, 0, 1),
                      axes=(0, 1) if k in 'TB' else (1, 0))
        rv = {'L': ([(X0, Y0), (X0, Y1)], (1, 0, 0)), 'R': ([(X1, Y0), (X1, Y1)], (-1, 0, 0)),
              'B': ([(X0, Y0), (X1, Y0)], (0, 1, 0)), 'T': ([(X0, Y1), (X1, Y1)], (0, -1, 0))}
        for k in reveals:
            (a, b), hint = rv[k]
            self.face([(a[0], a[1], 0), (b[0], b[1], 0), (b[0], b[1], zf), (a[0], a[1], zf)], role, strip, hint=hint)
        ov = {'L': ([(x0, y0), (x0, y1)], (-1, 0, 0)), 'R': ([(x1, y0), (x1, y1)], (1, 0, 0)),
              'B': ([(x0, y0), (x1, y0)], (0, -1, 0)), 'T': ([(x0, y1), (x1, y1)], (0, 1, 0))}
        for k in outer:
            (a, b), hint = ov[k]
            self.face([(a[0], a[1], 0), (b[0], b[1], 0), (b[0], b[1], zf), (a[0], a[1], zf)], role, strip, hint=hint)
        return X0, X1, Y0, Y1

    def pipe(self, axis, c0, c1, t0, t1, r, role='trim', strip='pipe', sides=8, min_nz=-0.5, group='pipe', caps=False):
        """A smooth octagonal pipe along axis 'x' or 'y' centred at (c0, c1) = (y, z) or (x, z), from t0 to t1.
        Faces turned to the wall (nz < min_nz) are dropped: nobody sees them."""
        v0, v1 = strip_v(strip)
        for i in range(sides):
            a0 = 2 * math.pi * i / sides; a1 = 2 * math.pi * (i + 1) / sides; am = (a0 + a1) / 2
            nz = math.sin(am)
            if nz < min_nz: continue
            def P(t, a, rr=r):
                ca, sa = math.cos(a) * rr, math.sin(a) * rr
                return (t, c0 + ca, c1 + sa) if axis == 'x' else (c0 + ca, t, c1 + sa)
            def Nn(a):
                ca, sa = math.cos(a), math.sin(a)
                return (0.0, ca, sa) if axis == 'x' else (ca, 0.0, sa)
            pts = [P(t0, a0), P(t1, a0), P(t1, a1), P(t0, a1)]
            uvs = [(t0 / U_M, v0 + (v1 - v0) * i / sides), (t1 / U_M, v0 + (v1 - v0) * i / sides),
                   (t1 / U_M, v0 + (v1 - v0) * (i + 1) / sides), (t0 / U_M, v0 + (v1 - v0) * (i + 1) / sides)]
            outward = Nn(am)
            self.face(pts, role, strip, hint=outward, uvs=uvs, group=group, normals=[Nn(a0), Nn(a0), Nn(a1), Nn(a1)])

    def ring(self, axis, c0, c1, t0, t1, r, dr, role='trim', strip='trim', sides=8, min_nz=-0.5):
        """A collar or strap round a pipe: outer band (smooth) plus flat end annuli (hard), front half only."""
        self.pipe(axis, c0, c1, t0, t1, r + dr, role, strip, sides, min_nz, group='ring%.3f%.3f' % (t0, c0))
        for t, sgn in ((t0, -1), (t1, 1)):
            for i in range(sides):
                a0 = 2 * math.pi * i / sides; a1 = 2 * math.pi * (i + 1) / sides
                if math.sin((a0 + a1) / 2) < min_nz: continue
                def P(a, rr):
                    ca, sa = math.cos(a) * rr, math.sin(a) * rr
                    return (t, c0 + ca, c1 + sa) if axis == 'x' else (c0 + ca, t, c1 + sa)
                hint = (sgn, 0, 0) if axis == 'x' else (0, sgn, 0)
                self.face([P(a0, r), P(a0, r + dr), P(a1, r + dr), P(a1, r)], role, strip, hint=hint)

    # -- to Blender
    def to_object(self, name, collection=None):
        verts, faces, loops_uv, loops_col, loops_n = [], [], [], [], []
        shared = {}
        for f in self.faces:
            idx = []
            for k, p in enumerate(f['pts']):
                bp = (p[0], -p[2], p[1])
                if f['group'] is not None:
                    key = (f['group'], round(p[0], 5), round(p[1], 5), round(p[2], 5))
                    if key not in shared:
                        shared[key] = len(verts); verts.append(bp)
                    idx.append(shared[key])
                else:
                    idx.append(len(verts)); verts.append(bp)
                loops_uv.append(f['uvs'][k]); loops_col.append(ROLE[f['role']] + (1.0,))
                n = f['normals'][k] if f['normals'] else newell(f['pts'])
                loops_n.append((n[0], -n[2], n[1]))
            faces.append(idx)
        me = bpy.data.meshes.new(name)
        me.from_pydata(verts, [], faces)
        me.update()
        uv = me.uv_layers.new(name='UVMap')
        for i, l in enumerate(me.loops): uv.data[i].uv = loops_uv[i]
        col = me.color_attributes.new(name='Color', type='FLOAT_COLOR', domain='CORNER')
        for i in range(len(me.loops)): col.data[i].color = loops_col[i]
        me.color_attributes.active_color = col
        me.color_attributes.render_color_index = 0
        for p in me.polygons: p.use_smooth = True
        me.normals_split_custom_set(loops_n)
        ob = bpy.data.objects.new(name, me)
        (collection or bpy.context.scene.collection).objects.link(ob)
        return ob

    def check(self):
        """Contract checks in piece space: no vertex behind the wall, none past the relief, inside w x h."""
        errs = []
        for f in self.faces:
            for x, y, z in f['pts']:
                if self.roof:
                    if y < -1e-4 or y > self.h + 1e-4 or x < -1e-4 or x > self.w + 1e-4 or z < -1e-4 or z > self.depth + 1e-4:
                        errs.append('out of footprint %s' % ((x, y, z),))
                else:
                    if z < -1e-4: errs.append('behind wall %s' % ((x, y, z),))
                    if z > self.relief + 1e-4: errs.append('past relief %s' % ((x, y, z),))
                    if x < -1e-4 or x > self.w + 1e-4 or y < -1e-4 or y > self.h + 1e-4: errs.append('outside w x h %s' % ((x, y, z),))
        return errs[:5]


def _outward_x(dz, dy, s):
    # extrude_x face normal from a profile edge (dz, dy): outward of a CCW (z, y) polygon is (z: dy, y: -dz)
    return (0.0, -dz * s, dy * s)


def clear_scene():
    for ob in list(bpy.data.objects): bpy.data.objects.remove(ob, do_unlink=True)
    for me in list(bpy.data.meshes): bpy.data.meshes.remove(me)


def export_glb(ob, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True,
                              export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_materials='NONE',
                              export_normals=True, export_tangents=False, export_apply=True, export_extras=False)


def glb_stats(path):
    """Read a GLB back: triangle count, POSITION min/max, and whether COLOR_0, TEXCOORD_0 and NORMAL are present."""
    import struct
    data = open(path, 'rb').read()
    jlen = struct.unpack_from('<I', data, 12)[0]
    js = json.loads(data[20:20 + jlen])
    tris, mn, mx, attrs = 0, [1e9] * 3, [-1e9] * 3, set()
    for m in js['meshes']:
        for p in m['primitives']:
            attrs |= set(p['attributes'])
            tris += js['accessors'][p['indices']]['count'] // 3
            a = js['accessors'][p['attributes']['POSITION']]
            mn = [min(u, w) for u, w in zip(mn, a['min'])]; mx = [max(u, w) for u, w in zip(mx, a['max'])]
    return {'tris': tris, 'min': mn, 'max': mx, 'attrs': sorted(attrs)}
