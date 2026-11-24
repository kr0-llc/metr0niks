"""ASSET-104: the Undercity State kit (S8 of the look swarm, 2026-11-23), kitbashed from kr0's pack_01 and pack_08 pieces.

Headless Blender 5.3:  blender -b -P art/hardlight/kit/kitbash/blender/state/build_state.py -- --out unity/Assets/Hardlight/Art/Kitbash/state

Every piece starts from one or more pack pieces (imported from our own pack GLBs, ASSET-102), scaled and recoloured to the State palette
(gunmetal, concrete, white, State red, sodium orange; never pink or cyan), plus a few plain boxes and prisms for plinths, slots and lenses.
Two material slots: 0 KB_Lit (vertex colour is the final colour) and 1 KB_Glow (emission from the vertex colour: red slots, lens, dock lights).
Frame: metres, glTF +Y up, +Z out of the back face (Blender +Z up, -Y front). Free-standing pieces are centred on x and z at y = 0 with their
back plane at z = 0 where they have one (leg, screen). Deterministic: no random.
"""
import bpy, bmesh, sys, os, math, json
from mathutils import Vector, Matrix

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../../../../..'))
PACKS = os.path.join(REPO, 'unity/Assets/Hardlight/Art/Kitbash')

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(PACKS, 'state')
SHEET = argv[argv.index('--sheet') + 1] if '--sheet' in argv else None


def lin(h):
    """The corner colour to write for hex h: bmesh colour layers are BYTE_COLOR, so the value is the sRGB one (hex / 255) and the exported
    COLOR_0 is its linear (checked: a layer value of 0.105 comes out as 0.011)."""
    return (int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0, 1.0)


# the State palette (art/bible.md State family: red, gunmetal, white, grey, sodium orange)
GM, GMD, GML = '5b6272', '3e4350', '646c7c'          # gunmetal, deep gunmetal, lifted gunmetal
CON, CONL, COND = '9a9ea9', 'b9bcc5', '777b87'       # concrete
WHITE, RED, REDD, SOD = 'e8e5de', 'e5301e', '6a1018', 'ff9a2e'
LENS = 'f4f0e6'                                      # a cold white lens (the vault cameras have the red one; these are not them)


class Piece:
    def __init__(self, name):
        self.name = name; self.bm = bmesh.new(); self.lay = self.bm.loops.layers.color.new('Color'); self.tris_src = 0

    # -- primitives ------------------------------------------------------------------------------------------------
    def _face(self, vs, col, glow, flip=False):
        vs = [self.bm.verts.new(v) for v in (reversed(vs) if flip else vs)]
        f = self.bm.faces.new(vs); f.material_index = 1 if glow else 0; f.smooth = False
        c = lin(col)
        for l in f.loops: l[self.lay] = c
        return f

    def box(self, c, s, col, glow=False, skip=()):
        """Axis box centred on c (x, y_front, z_up) of size s; skip faces by name (+x -x +y -y +z -z)."""
        x, y, z = c; hx, hy, hz = s[0] / 2, s[1] / 2, s[2] / 2
        P = lambda a, b, d: (x + a * hx, y + b * hy, z + d * hz)
        faces = {'+x': [P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1)], '-x': [P(-1, 1, -1), P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1)],
                 '+y': [P(1, 1, -1), P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1)], '-y': [P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1)],
                 '+z': [P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1)], '-z': [P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), P(-1, -1, -1)]}
        for k, v in faces.items():
            if k not in skip: self._face(v, col, glow)

    def frustum(self, c, b, t, h, col, glow=False, skip=()):
        """Centred on c at its base: bottom b=(w, d), top t=(w, d), height h (z up). Top-biased offset via t=(w, d, dy)."""
        x, y, z = c; bw, bd = b[0] / 2, b[1] / 2; tw, td = t[0] / 2, t[1] / 2; dy = t[2] if len(t) > 2 else 0.0
        B = [(x - bw, y - bd, z), (x + bw, y - bd, z), (x + bw, y + bd, z), (x - bw, y + bd, z)]
        T = [(x - tw, y - td + dy, z + h), (x + tw, y - td + dy, z + h), (x + tw, y + td + dy, z + h), (x - tw, y + td + dy, z + h)]
        side = [(0, 1, 5, 4, '-y'), (1, 2, 6, 5, '+x'), (2, 3, 7, 6, '+y'), (3, 0, 4, 7, '-x')]
        for a, b2, c2, d, k in side:
            if k in skip: continue
            V = [B[a], B[b2], T[b2], T[a]]
            self._face(V, col, glow)
        if '+z' not in skip: self._face([T[0], T[1], T[2], T[3]], col, glow)
        if '-z' not in skip: self._face([B[3], B[2], B[1], B[0]], col, glow)

    def prism(self, c, r, h, n, col, glow=False, rt=None):
        """An n-sided prism (or cone frustum when rt is given) standing on c, radius r, height h."""
        x, y, z = c; rt = r if rt is None else rt
        ring = lambda rr, zz: [(x + math.cos(2 * math.pi * i / n) * rr, y + math.sin(2 * math.pi * i / n) * rr, zz) for i in range(n)]
        B, T = ring(r, z), ring(rt, z + h)
        for i in range(n):
            j = (i + 1) % n
            self._face([B[i], B[j], T[j], T[i]], col, glow, flip=False)
        self._face(T, col, glow)
        self._face(list(reversed(B)), col, glow)

    # -- pack pieces -----------------------------------------------------------------------------------------------
    def bash(self, src, at, scale, yaw=0.0, recolour=None, keep=None, decimate=None, min_area=0.0):
        """Append a pack piece (an object from pack_01 or pack_08): scaled (sx, sy, sz in its own axes), turned yaw degrees about Z, moved to
        `at` (the point its bounding-box floor centre lands on). recolour(face_normal_z, area, aspect, role) -> (hex, glow) or None to drop."""
        me = src.data
        b = bmesh.new(); b.from_mesh(me)
        lay = b.loops.layers.color.get('Color') or (b.loops.layers.color.active)
        mats = [m.name if m else '' for m in me.materials]
        vs = [v.co for v in b.verts]
        lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
        hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
        cx = (lo.x + hi.x) / 2; cy = (lo.y + hi.y) / 2
        M = Matrix.Translation(Vector(at)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0)) @ Matrix.Translation(Vector((-cx, -cy, -lo.z)))
        bmesh.ops.transform(b, matrix=M, verts=b.verts)
        if decimate:
            bmesh.ops.dissolve_limit(b, angle_limit=math.radians(1.0), verts=b.verts, edges=b.edges, use_dissolve_boundaries=False)
            bmesh.ops.triangulate(b, faces=b.faces)
        self.tris_src += len(b.faces)
        for f in b.faces:
            role = mats[f.material_index] if f.material_index < len(mats) else ''
            role = 'glow' if 'Glow' in role else ('glass' if 'Glass' in role else 'lit')
            n = f.normal; area = f.calc_area()
            if area < min_area and role != 'glow': continue   # S8 round 2: tiny detail faces go (the ink pass turns them into noise and the layer has a triangle budget)
            es = [e.calc_length() for e in f.edges] or [1.0]
            aspect = max(es) / max(0.01, min(es))
            r = recolour(n.z, area, aspect, role) if recolour else (GM, False)
            if r is None: continue
            col, glow = r
            nv = [self.bm.verts.new(v.co) for v in f.verts]
            try: nf = self.bm.faces.new(nv)
            except ValueError: continue
            nf.material_index = 1 if glow else 0; nf.smooth = False
            c = lin(col)
            for l in nf.loops: l[self.lay] = c
        b.free()


    def detail(self, min_area=9.0):
        """Scale for a big plain wall of the mass (round 4): large flat panel divisions (thin dark strips), one thin red slot and a row of narrow lit
        window slits per big axis-aligned vertical face. Boxes stand 0.12 to 0.25 m proud; slit and slot are emissive, steady, no pink or cyan."""
        SLIT = 'ffd9a0'
        self.bm.normal_update(); self.bm.faces.index_update(); self.bm.faces.ensure_lookup_table()
        seen = set(); islands = []
        for f0 in list(self.bm.faces):                                               # coplanar islands of triangles (the pack's faces were triangulated)
            if f0.index in seen or f0.material_index != 0 or abs(f0.normal.z) > 0.1: continue
            n0 = f0.normal
            if abs(n0.x) < 0.97 and abs(n0.y) < 0.97: continue
            plane0 = f0.verts[0].co.x if abs(n0.x) > 0.97 else f0.verts[0].co.y
            stack = [f0]; isl = []; seen.add(f0.index)
            while stack:
                f = stack.pop(); isl.append(f)
                for e in f.edges:
                    for g in e.link_faces:
                        if g.index in seen or g.material_index != 0: continue
                        if g.normal.dot(n0) < 0.99: continue
                        pl = g.verts[0].co.x if abs(n0.x) > 0.97 else g.verts[0].co.y
                        if abs(pl - plane0) > 0.05: continue
                        seen.add(g.index); stack.append(g)
            islands.append((isl, n0))
        print('DETAIL islands', len(islands), sorted((round(sum(f.calc_area() for f in i), 1) for i, n in islands), reverse=True)[:8])
        for isl, n in islands:
            if sum(f.calc_area() for f in isl) < min_area: continue
            if abs(n.x) > 0.97: ax = 'x'
            else: ax = 'y'
            vs = [v.co for f in isl for v in f.verts]
            z0, z1 = min(v.z for v in vs), max(v.z for v in vs)
            u = [v.y for v in vs] if ax == 'x' else [v.x for v in vs]
            u0, u1 = min(u), max(u)
            w, h = u1 - u0, z1 - z0
            if w < 3.5 or h < 3.5 or sum(f.calc_area() for f in isl) < 0.4 * w * h: continue      # a plain rectangle only
            print('DETAIL face', ax, round(w, 1), round(h, 1))
            sgn = 1 if (n.x if ax == 'x' else n.y) > 0 else -1
            p0 = vs[0].x if ax == 'x' else vs[0].y
            def B(uc, zc, wu, hz, d, col, glow=False):
                off = p0 + sgn * (d / 2 + 0.02)
                if ax == 'x': self.box((off, uc, zc), (d, wu, hz), col, glow=glow)
                else: self.box((uc, off, zc), (wu, d, hz), col, glow=glow)
            k = 1
            while u0 + k * 8.0 < u1 - 2.0:                                           # vertical panel divisions every 8 m
                B(u0 + k * 8.0, (z0 + z1) / 2, 0.35, h - 0.6, 0.25, GMD); k += 1
            k = 1
            while z0 + k * 9.0 < z1 - 2.0:                                           # horizontal belts every 9 m
                B((u0 + u1) / 2, z0 + k * 9.0, w - 0.6, 0.4, 0.22, GMD); k += 1
            B((u0 + u1) / 2, z0 + h * 0.62, w * 0.7, 0.3, 0.16, RED, True)           # the thin red slot
            n_s = int(w // 4.0)
            for i in range(n_s):                                                      # narrow lit window slits
                B(u0 + (i + 0.5) * w / max(1, n_s), z0 + h * 0.3, 0.45, min(2.4, h * 0.2), 0.14, SLIT, True)

    def finish(self, cap=None):
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=0.0005)
        me = bpy.data.meshes.new(self.name); self.bm.to_mesh(me); self.bm.free()
        for n in ('KB_Lit', 'KB_Glow'):
            m = bpy.data.materials.get(n) or bpy.data.materials.new(n)
            m.use_nodes = True
            bsdf = m.node_tree.nodes.get('Principled BSDF')
            if bsdf and n == 'KB_Glow': bsdf.inputs['Emission Strength'].default_value = 2.0; bsdf.inputs['Emission Color'].default_value = (1, 1, 1, 1)
            me.materials.append(m)
        me.color_attributes.active_color = me.color_attributes['Color']; me.color_attributes.render_color_index = me.color_attributes.find('Color')
        ob = bpy.data.objects.new(self.name, me); bpy.context.scene.collection.objects.link(ob)
        me.calc_loop_triangles()
        if cap and self.name == 'st-fortress' and len(me.loop_triangles) > cap:
            # The Decimate modifier drops the corner colours, so each face's colour travels as a material index through it and is written back after.
            lay = me.color_attributes['Color']; keys = {}; table = []
            for poly in me.polygons:
                c = tuple(round(v, 5) for v in lay.data[poly.loop_start].color); k = (c, poly.material_index)
                if k not in keys: keys[k] = len(table); table.append(k)
                poly.material_index = keys[k]
            while len(me.materials) < len(table): me.materials.append(me.materials[0])
            bpy.context.view_layer.objects.active = ob
            md = ob.modifiers.new('d', 'DECIMATE'); md.decimate_type = 'DISSOLVE'; md.angle_limit = math.radians(DISSOLVE_DEG); md.use_dissolve_boundaries = False; md.delimit = {'MATERIAL'}
            bpy.ops.object.modifier_apply(modifier='d')
            me = ob.data
            if 'Color' not in me.color_attributes: me.color_attributes.new(name='Color', type='FLOAT_COLOR', domain='CORNER')
            lay = me.color_attributes['Color']
            for poly in me.polygons:
                c, mi = table[min(poly.material_index, len(table) - 1)]
                poly.material_index = mi; poly.use_smooth = False
                for li in poly.loop_indices: lay.data[li].color = c
            while len(me.materials) > 2: me.materials.pop()
            me.color_attributes.active_color = lay; me.color_attributes.render_color_index = me.color_attributes.find('Color')
        return ob


# ---- the packs ------------------------------------------------------------------------------------------------------
def load_pack(name):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(PACKS, name, name + '.glb'))
    new = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    for o in new: o.hide_set(True); o.hide_render = True
    return {o.name.split('.')[0]: o for o in new}


def dark_state(nz, area, aspect, role):
    """Mass faces: gunmetal walls, concrete tops, windows blanked, thin elongated glow faces become State red slots."""
    if role == 'glass': return ('4f5666', False)
    if role == 'glow':
        if aspect >= 3.2 and area < 14: return (RED, True)
        return (GMD, False)
    if nz > 0.7: return (CON, False)
    if nz < -0.7: return (GMD, False)
    return (GM, False)


def pieces(P1, P8):
    out = []

    # 1. st-leg: the splayed plinth leg on the podium's west wall and the tower feet. Back face on z = 0 (against the wall), x centred.
    p = Piece('st-leg')
    p.bash(P1['KitA_Foundation_Island'], (0, -1.2, 0), (0.46, 0.1, 1.2), recolour=lambda nz, a, s, r: (CONL if nz > 0.7 else CON, False), min_area=0.3)
    p.frustum((0, -1.2, 1.8), (4.6, 2.4), (2.6, 0.9, 0.0), 16.6, CON, skip=('-y',))
    p.box((0, -0.05, 10.5), (0.5, 0.1, 11.0), RED, glow=True)         # the thin red slot, 0.5 m wide and 11 m tall, flush on the wall plane
    p.frustum((0, -0.8, 18.4), (3.4, 1.6), (3.0, 1.4, 0.0), 1.0, GM, skip=('-y',))
    p.bash(P1['KitA_Rooftop_BullnoseCap'], (0, -0.9, 19.4), (0.44, 0.64, 0.55), recolour=lambda nz, a, s, r: (GMD if nz < 0.2 else GM, False), min_area=0.3)
    out.append(p)

    # 2. st-fortress: the dark mass on four splayed legs (a command block over the slab). 36 x 30, top at 33 m.
    p = Piece('st-fortress')
    p.bash(P8['Retro_Night_Neon_Block_B'], (0, 0, 12.0), (0.68, 1.05, 0.45), recolour=dark_state, decimate=True, min_area=0.7)
    p.detail()
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.frustum((sx * 12.5, sy * 10.0, 0), (6.4, 6.4), (4.4, 4.4), 11.4, CON)
            p.box((sx * 12.5, sy * 10.0, 11.7), (7.0, 7.0, 0.6), GMD)
            p.box((sx * 12.5, sy * (10.0 + 2.72), 5.8), (0.45, 0.2, 7.0), RED, glow=True)    # a thin red slot up each leg's outer face (the legs taper: flush at mid height)
    for sx in (-1, 1):                                                # the slots between the legs, on the underside's deep shadow
        p.box((sx * 6.0, 0.0, 11.9), (0.5, 22.0, 0.2), RED, glow=True)
    p.bash(P1['KitA_Rooftop_ManifoldCap'], (6.0, 4.0, 12.0 + 14.0), (0.5, 0.5, 0.5), recolour=dark_state, decimate=True, min_area=1.0)
    out.append(p)

    # 3. st-mast: the camera mast, 10.4 m. Foot plate and cabinet, pole, arm; the head (st-camhead) turns on the pivot at (0, 0.7, 10.2).
    p = Piece('st-mast')
    p.box((0, 0, 0.2), (1.6, 1.6, 0.4), CON)
    p.bash(P1['KitB_Pod_05_EndCap'], (0, -0.5, 0.4), (0.17, 0.17, 0.2), recolour=lambda nz, a, s, r: (GM if r == 'lit' else GMD, False), min_area=0.1)
    p.prism((0, 0.3, 0.4), 0.2, 9.9, 8, GM, rt=0.14)
    p.box((0, 0.3, 5.0), (0.5, 0.5, 0.3), GMD)                            # a collar mid-pole
    p.box((0, 0.5, 10.15), (0.5, 1.0, 0.35), GMD)                          # the arm to the pivot
    p.box((0, 0.7, 10.0), (0.4, 0.4, 0.3), GML)
    out.append(p)

    # 4. st-camhead: the camera head, pivot at the origin, looking +Z (glTF), housing from an intake wing, a white lens.
    p = Piece('st-camhead')
    p.bash(P1['KitA_Pod_06_IntakeWing'], (0, 0.0, -0.45), (0.2, 0.18, 0.19), recolour=lambda nz, a, s, r: (GMD if nz < 0 else (GML if nz > 0.7 else GM), False), min_area=0.12)
    p.box((0, -1.05, 0.0), (0.7, 0.2, 0.7), LENS, glow=True)             # the lens
    p.box((0, -0.9, 0.0), (0.9, 0.2, 0.9), GMD)
    p.box((0, 0.2, 0.62), (1.0, 1.6, 0.12), GM)                           # a hood
    out.append(p)

    # 5. st-dock: a drone dock on a megablock roof, 10 x 10 pad, a hangar hood on one side, a docked drone, sodium edge lights.
    p = Piece('st-dock')
    p.bash(P1['KitA_Foundation_Island'], (0, 0, 0), (0.72, 0.4, 0.34), recolour=lambda nz, a, s, r: (CONL if nz > 0.7 else CON, False), min_area=1.0)
    ring = []
    for i in range(16):
        a0 = 2 * math.pi * i / 16; ring.append(a0)
        p.box((math.cos(a0) * 3.2, math.sin(a0) * 3.2 + 0.0, 0.56), (1.3, 0.35, 0.06), WHITE if i % 2 == 0 else CONL)
    for i in range(8):
        a0 = 2 * math.pi * i / 8 + math.pi / 8
        p.box((math.cos(a0) * 4.5, math.sin(a0) * 4.5, 0.6), (0.4, 0.4, 0.2), SOD, glow=True)
    p.bash(P1['KitA_Rooftop_Parapet_U'], (0, 3.6, 0.5), (1.0, 0.42, 1.0), yaw=0, recolour=lambda nz, a, s, r: (GMD if r != 'lit' else (CON if nz > 0.7 else GM), False), min_area=0.8)
    p.box((0, 0, 0.95), (1.5, 1.5, 0.4), GM)                              # the docked drone: body, four arms, four rotors
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.prism((sx * 1.0, sy * 1.0, 1.05), 0.55, 0.06, 8, CONL)
            p.box((sx * 0.55, sy * 0.55, 0.95), (0.7, 0.14, 0.12), GMD)
    p.box((0, -0.85, 0.95), (0.4, 0.1, 0.18), LENS, glow=True)
    out.append(p)

    # 6. st-screen: a State screen on a megablock face, 10 wide and 16 tall, back plane on z = 0. The words go on at runtime (SignGlyphs font).
    p = Piece('st-screen')
    W, H = 10.0, 16.0
    p.box((0, -0.45, H / 2), (W, 0.9, H), GMD, skip=('+y',))               # the case
    p.box((0, -0.92, H / 2), (W - 1.2, 0.1, H - 1.2), REDD, glow=True)     # the panel, a dim State red field
    for sx in (-1, 1): p.box((sx * (W / 2 - 0.3), -1.0, H / 2), (0.6, 0.35, H), GM)
    for z in (0.3, H - 0.3): p.box((0, -1.0, z), (W, 0.35, 0.6), GM)
    p.bash(P1['KitA_Rooftop_ConduitTrench'], (0, -0.7, H), (1.0, 0.25, 0.3), recolour=lambda nz, a, s, r: (GM if r == 'lit' else GMD, False), min_area=0.5)
    # the eye (State pictogram, ASSET-100): a white ring and a pupil, flat on the panel
    cz = H * 0.66
    for i in range(24):
        a0 = 2 * math.pi * i / 24
        p.box((math.cos(a0) * 3.2, -1.0, cz + math.sin(a0) * 2.0), (0.9, 0.08, 0.5), WHITE, glow=True)
    for i in range(12):
        a0 = 2 * math.pi * i / 12
        p.box((math.cos(a0) * 1.0, -1.0, cz + math.sin(a0) * 1.0), (0.7, 0.08, 0.7), WHITE, glow=True)
    out.append(p)

    # 7. st-banner: a big flat State red field with the white eye, 12 x 7 m, for a fortress face that looks toward the slums. The back slab (1.5 m)
    #    is buried in the mass, 0.1 m of red field and the white marks stand proud of the front. Back plane on z = 0 (the runtime sinks it).
    p = Piece('st-banner')
    W, H = 12.0, 7.0
    p.box((0, -0.75, H / 2), (W, 1.5, H), GMD, skip=('+y',))
    p.box((0, -1.55, H / 2), (W - 1.0, 0.1, H - 0.8), REDD, glow=True)
    for sx in (-1, 1): p.box((sx * (W / 2 - 0.25), -1.6, H / 2), (0.5, 0.2, H), GM)
    for z in (0.2, H - 0.2): p.box((0, -1.6, z), (W, 0.2, 0.4), GM)
    cz = H * 0.52
    for i in range(24):
        a0 = 2 * math.pi * i / 24
        p.box((math.cos(a0) * 3.0, -1.62, cz + math.sin(a0) * 1.55), (0.7, 0.08, 0.42), WHITE, glow=True)
    for i in range(12):
        a0 = 2 * math.pi * i / 12
        p.box((math.cos(a0) * 0.7, -1.62, cz + math.sin(a0) * 0.7), (0.5, 0.08, 0.5), WHITE, glow=True)
    out.append(p)
    return out


def tri_count(ob):
    me = ob.data
    me.calc_loop_triangles()
    return len(me.loop_triangles)


def bounds(ob):
    vs = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    return [(min(v[i] for v in vs), max(v[i] for v in vs)) for i in range(3)]


def export(ob, path):
    bpy.ops.object.select_all(action='DESELECT'); ob.hide_set(False); ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True, export_texcoords=False,
                              export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_materials='EXPORT',
                              export_normals=True, export_tangents=False, export_apply=True, export_extras=False, export_cameras=False, export_lights=False)
    ob.select_set(False)


DISSOLVE_DEG = 12.0
BUDGET = {'st-leg': 1400, 'st-fortress': 7000, 'st-mast': 400, 'st-camhead': 400, 'st-dock': 1800, 'st-screen': 800, 'st-banner': 600}


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    P1 = load_pack('pack_01_modular_buildings'); P8 = load_pack('pack_08_retro_megablocks')
    obs = [pc.finish(None) for pc in pieces(P1, P8)]   # no decimation: the Decimate modifier crumples the pack's flat faces (checked in game)
    report = {}
    bad = False
    for ob in obs:
        t = tri_count(ob); b = bounds(ob)
        path = os.path.join(OUT, ob.name + '.glb')
        export(ob, path)
        report[ob.name] = {'tris': t, 'bytes': os.path.getsize(path), 'bounds_m': [[round(lo, 2), round(hi, 2)] for lo, hi in b]}
        if t > BUDGET[ob.name]: print('OVER BUDGET', ob.name, t, BUDGET[ob.name]); bad = True
    print('ASSET-104', json.dumps(report))
    with open(os.path.join(REPO, 'art/hardlight/kit/kitbash/report/state/state.json'), 'w') as f: json.dump(report, f, indent=1, sort_keys=True)
    if SHEET: preview(obs, SHEET)
    if bad: sys.exit(1)


def preview(obs, path):
    """One contact sheet: each piece beside a 1.8 m pilot and an 8 m mech block, flat vertex colour with a dark ink-like outline."""
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'FLAT'; sc.display.shading.color_type = 'VERTEX'
    sc.display.shading.show_object_outline = True; sc.display.shading.object_outline_color = (0.02, 0.02, 0.05)
    sc.render.resolution_x = 1500; sc.render.resolution_y = 900
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = False; w.color = (0.80, 0.82, 0.88)
    x = 0.0
    cams = []
    gap = 6.0
    for ob in obs:
        ob.hide_set(False); ob.hide_render = False
        b = bounds(ob); width = b[0][1] - b[0][0]
        ob.location.x = x + width / 2 - (b[0][0] + b[0][1]) / 2
        x += width + gap
        pil = bpy.data.objects.new('pilot', bpy.data.meshes.new('pilot')); bpy.context.scene.collection.objects.link(pil)
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bmesh.ops.scale(bm, vec=(0.5, 0.4, 1.8), verts=bm.verts); bmesh.ops.translate(bm, vec=(0, 0, 0.9), verts=bm.verts); bm.to_mesh(pil.data); bm.free()
        pil.location = (x + width + 1.5, -2.5, 0)
    # one wide ortho shot of the whole row from the front, then one 3/4 per piece is skipped (kept short)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = x * 1.02
    cam.location = (x / 2 - gap / 2, -80, 18); cam.rotation_euler = (math.radians(90), 0, 0)
    mech = bpy.data.objects.new('mech', bpy.data.meshes.new('mech')); sc.collection.objects.link(mech)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bmesh.ops.scale(bm, vec=(4.0, 3.0, 8.0), verts=bm.verts); bmesh.ops.translate(bm, vec=(0, -4.0, 4.0), verts=bm.verts); bm.to_mesh(mech.data); bm.free()
    mech.location.x = -6
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


main()
