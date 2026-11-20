"""Foundry kit set f, round 3: clutter imported from the Quaternius Downtown City MegaKit (CC0), retextured onto our roles and atlas.

Imported by build_kit.py (and so by preview.py); each function registers one piece id in build_kit.PIECES with subdir 'pack', so its
GLBs land in unity/Assets/Hardlight/Art/Meshes/FoundryKit/Pack/ and art/drafts/ASSET-081/meshes/f/pack/.

Source copies (as used, never edited): art/hardlight/kit/packs/quaternius-downtown/_source/<Name>.gltf + .bin. The pack textures are
not copied and never load (the importer warns about them; that is expected). What happens to every source:
  1. glTF import, world transforms applied, every primitive in one bmesh, each face keeping its pack material.
  2. Bevels under 0.15 m go: vertices closer than MERGE (0.09 m, under the pack's thinnest member, the 0.1 m door jamb) weld, which
     folds the pack's 0.02 to 0.08 m round-overs into sharp corners; degenerate faces go; coplanar faces dissolve into n-gons.
  3. Pack material to role: MI_Trim*, MI_Ornaments (metal props) to trim; MI_Glass and interiors to glass; brick and concrete to mass.
  4. Our frame: piece (x, y, z) = glTF (x, y, z); each piece moves, scales and trims it as its function says. Faces turned into the wall
     (z = 0, facing -z) are dropped on wall pieces; faces under the ground on ground pieces.
  5. UVs box-mapped by the face's main axis onto a strip of our atlas, 128 px per metre along U, V fitted to the facet; hard normals.
"""
import math, os
import bpy, bmesh
import kit_common as K
from kit_common import Piece

SRC = os.path.join(K.REPO, 'art', 'hardlight', 'kit', 'packs', 'quaternius-downtown', '_source')
MERGE = 0.09


def role_of(mat):
    m = (mat or '').lower()
    if 'glass' in m or 'interior' in m: return 'glass'
    if 'trim' in m or 'metal' in m or 'ornament' in m: return 'trim'
    return 'mass'


def load(name, merge=MERGE):
    """The pack mesh as [(pts in piece space, role, normal)], bevels folded, coplanar faces merged."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, name + '.gltf'))
    new = [o for o in bpy.data.objects if o not in before]
    bm = bmesh.new(); mats = []
    for o in new:
        if o.type != 'MESH': continue
        me = o.data
        for poly in me.polygons:
            mname = me.materials[poly.material_index].name if me.materials and poly.material_index < len(me.materials) and me.materials[poly.material_index] else ''
            mname = mname.split('.')[0]
            if mname not in mats: mats.append(mname)
            vs = [bm.verts.new(o.matrix_world @ me.vertices[i].co) for i in poly.vertices]
            try:
                f = bm.faces.new(vs); f.material_index = mats.index(mname)
            except ValueError:
                pass
    for o in new: bpy.data.objects.remove(o, do_unlink=True)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=merge)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-4)
    for f in [f for f in bm.faces if f.calc_area() < 1e-6]: bm.faces.remove(f)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(2.0), verts=bm.verts, edges=bm.edges, delimit={'MATERIAL', 'NORMAL'})
    out = []
    for f in bm.faces:
        pts = [(v.co.x, v.co.z, -v.co.y) for v in f.verts]      # Blender (x, y, z) -> piece (x, z, -y): glTF's frame again
        n = f.normal; out.append((pts, role_of(mats[f.material_index]), (n.x, n.z, -n.y)))
    bm.free()
    return out


def xform(faces, s=(1, 1, 1), t=(0, 0, 0)):
    return [([(x * s[0] + t[0], y * s[1] + t[1], z * s[2] + t[2]) for x, y, z in pts], r, n) for pts, r, n in faces]


def bounds(faces):
    ps = [p for f in faces for p in f[0]]
    return [min(p[i] for p in ps) for i in range(3)], [max(p[i] for p in ps) for i in range(3)]


def add(p, faces, strip_of, wall=True, ground=False):
    """Faces into the piece: drop the ones nobody sees, pick a strip per face, box-map the UVs (Piece.face, axes by the normal)."""
    for pts, role, n in faces:
        if wall and n[2] < -0.9 and max(abs(q[2]) for q in pts) < 1e-3: continue   # against the wall
        if ground and n[1] < -0.9: continue                                        # under the piece, on the ground
        p.face(pts, role, strip_of(role, n, pts), hint=n)


# ---------------------------------------------------------------- pieces
def register(PIECES):
    def piece(pid):
        def reg(fn):
            PIECES[pid] = fn
            return fn
        return reg

    @piece('wall-ac')
    def wall_ac(lod):
        """Prop_ACUnit (136 tris) on a 1 m slot, real size (0.9 x 0.6 x 0.35 m), raised 0.15 m on two angle brackets.
        Body trim on the trim strip; the front face on the roller strip, fitted, so its slats read as a louvred grille."""
        if lod: return None
        p = Piece('wall-ac', 1, 0.75, 0.35, 'clutter'); p.subdir = 'pack'
        f = load('Prop_ACUnit')
        lo, hi = bounds(f)
        f = xform(f, t=(0.5 - (lo[0] + hi[0]) / 2, 0.15 - lo[1], -lo[2]))
        front = max(q[2] for pts, _, _ in f for q in pts)
        add(p, f, lambda r, n, pts: 'roller' if n[2] > 0.9 and min(q[2] for q in pts) > front - 0.02 else 'trim')
        for x in (0.2, 0.74):                                                       # angle brackets under it, back to the wall
            p.box(x, x + 0.06, 0, 0.15, 0, 0.3, 'trim', 'trim', faces='FBLR')
        return p

    @piece('pipe-stack')
    def pipe_stack(lod):
        """Metal_Column_Small_Bottom: a 0.28 m square duct riser with its sleeve joint, stretched from 3 m to one 4 m floor, back on the
        wall; centre 0.5 m from the pivot like pipe-run, so floors stack end to end on a bay line. Pipe strip (a collar every 2 m)."""
        if lod: return None
        p = Piece('pipe-stack', 1, 4, 0.3, 'clutter'); p.subdir = 'pack'
        f = load('Metal_Column_Small_Bottom')
        lo, hi = bounds(f)
        f = xform(f, s=(1, 4.0 / (hi[1] - lo[1]), 1), t=(0.5 - (lo[0] + hi[0]) / 2, 0, -lo[2]))
        f = [(pts, r, n) for pts, r, n in f]
        add(p, f, lambda r, n, pts: 'pipe' if abs(n[1]) < 0.5 else 'trim')
        lo, hi = bounds(f)                                                           # the pack column is open at the top: a cap
        p.face([(lo[0], 4, 0), (hi[0], 4, 0), (hi[0], 4, hi[2]), (lo[0], 4, hi[2])], 'trim', 'trim', hint=(0, 1, 0))
        return p

    @piece('canopy-post')
    def canopy_post(lod):
        """Metal_Column_Small_Top: a 0.32 m post with its cap, authored in the canopy's own frame (centre 0.5 m along x, under the
        canopy's fascia at z 1.76), 3 m nominal: stretch Y to the canopy deck. Free standing, so every side stays."""
        if lod: return None
        p = Piece('canopy-post', 1, 3, 2.0, 'clutter'); p.subdir = 'pack'
        f = load('Metal_Column_Small_Top')
        lo, hi = bounds(f)
        f = xform(f, s=(1, 3.0 / (hi[1] - lo[1]), 1), t=(0.5 - (lo[0] + hi[0]) / 2, -lo[1], 1.76 - (lo[2] + hi[2]) / 2))
        add(p, f, lambda r, n, pts: 'pipe' if abs(n[1]) < 0.5 else 'trim', wall=False, ground=True)
        return p

    @piece('door-metal-side')
    def door_metal_side(lod):
        """A shed side door as a 4 x 8 base bay, inside the bay budget (80 / 16): the pack's frame and leaf are 425 tris and their
        mouldings are 0.02 to 0.1 m, all under the 0.15 m bevel rule (folding them by welding mangled the 0.1 m jambs into slants),
        so the frame is rebuilt chunky from the pack's measured layout: DoorFrame_Metal_Single's 2 x 3 m outline, its header from
        the transom glass top (2.7 m), its sidelights either side of one Door_2 leaf (1.0 x 2.2 m, door strip), a transom bar and
        transom glass. Set 0.2 proud of the wall; plinths either side, pilasters, the base top belt as bay-loading-door-4."""
        import build_kit as B
        p = Piece('door-metal-side', 4, 8, 0.45, 'bay'); p.subdir = 'pack'
        fr = load('DoorFrame_Metal_Single'); flo, fhi = bounds(fr)
        gl = [f for f in fr if f[1] == 'glass']; glo, ghi = bounds(gl)
        lf = load('Door_2'); llo, lhi = bounds(lf)
        fw, fh = fhi[0] - flo[0], fhi[1] - flo[1]                                   # 2.0 x 3.0
        x0 = 2.0 - fw / 2; x1 = x0 + fw; head = ghi[1] - flo[1]                      # header from 2.7 m
        lw, lh = lhi[0] - llo[0], lhi[1] - llo[1]                                   # leaf 1.0 x 2.2
        if lod:
            for a, b in ((0, x0), (x1, 4)):
                p.rect(a, b, 0, 1.1, 0, 'trim', 'plinth'); p.rect(a, b, 1.1, 7.4, 0, 'mass', 'mass', v=B.BASE_V)
            p.rect(x0, x1, fh, 7.4, 0, 'mass', 'mass', v=B.BASE_V)
            p.rect(x0, x1, 0, lh, 0, 'trim', 'door', u=('fit', 0.0, 4.0))
            p.rect(x0, x1, lh, fh, 0, 'glass', 'glazing', u=('fit', 4.0, 8.0))
            p.rect(0, 4, 7.4, 8, 0, 'trim', 'trim')
            return p
        zf, jw, zi, zp = 0.2, 0.12, 0.12, 0.04                                      # frame face, jamb width, mullion face, pane plane
        X0, X1 = x0 + jw, x1 - jw
        p.rect(x0, X0, 0, head, zf, 'trim', 'trim'); p.rect(X1, x1, 0, head, zf, 'trim', 'trim'); p.rect(x0, x1, head, fh, zf, 'trim', 'trim')
        p.face([(X0, 0, 0), (X0, head, 0), (X0, head, zf), (X0, 0, zf)], 'trim', 'trim', hint=(1, 0, 0))           # reveals
        p.face([(X1, 0, 0), (X1, head, 0), (X1, head, zf), (X1, 0, zf)], 'trim', 'trim', hint=(-1, 0, 0))
        p.face([(X0, head, 0), (X1, head, 0), (X1, head, zf), (X0, head, zf)], 'trim', 'trim', hint=(0, -1, 0))
        p.face([(x0, 0, 0), (x0, fh, 0), (x0, fh, zf), (x0, 0, zf)], 'trim', 'trim', hint=(-1, 0, 0))              # outer sides
        p.face([(x1, 0, 0), (x1, fh, 0), (x1, fh, zf), (x1, 0, zf)], 'trim', 'trim', hint=(1, 0, 0))
        lx0, lx1, mw = 2.0 - lw / 2, 2.0 + lw / 2, 0.08
        p.box(X0, X1, lh, lh + 0.1, 0, zi, 'trim', 'trim', faces='FB')                                           # transom bar
        for a in (lx0 - mw, lx1):                                                                                  # mullions
            p.box(a, a + mw, 0, lh, 0, zi, 'trim', 'trim', faces='FLR')
        p.rect(lx0, lx1, 0, lh, zp, 'trim', 'door', u=('fit', 0.0, 2.0))                                          # Door_2's leaf
        p.rect(X0, lx0 - mw, 0, lh, zp, 'glass', 'glazing', u=('fit', 4.0, 5.0))                                   # sidelights
        p.rect(lx1 + mw, X1, 0, lh, zp, 'glass', 'glazing', u=('fit', 7.0, 8.0))
        p.rect(X0, X1, lh + 0.1, head, zp, 'glass', 'glazing', u=('fit', 4.0, 8.0))                                # transom glass
        B.plinth(p, 0, x0, caps=(False, True)); B.plinth(p, x1, 4, caps=(True, False))
        p.panel_holes(0.25, 3.75, 1.1, 7.4, 0, [(x0, x1, 0, fh)], 'mass', 'mass', u=('phys', 12.0), v=B.BASE_V)
        B.pilasters(p, 4, 1.1, 7.4, depth=0.3, width=0.25)
        p.extrude_x(B.TOPBELT, 0, 4, 'trim', 'trim')
        return p

    @piece('drain')
    def drain(lod):
        """Prop_Drain: the 0.59 m grate as its top face, 0.02 m over the ground (its 0.04 m rim is under the bevel rule). Ground frame:
        x along, z across, y up, centred in a 1 x 1 footprint. Trim role on the roller strip, fitted, so the slats read as bars."""
        if lod: return None
        p = Piece('drain', 1, 0.02, 0.0, 'clutter', roof=True, depth=1.0); p.subdir = 'pack'
        f = load('Prop_Drain'); lo, hi = bounds(f)
        p.face([(0.5 + lo[0] - (lo[0] + hi[0]) / 2, 0.02, 0.5 + hi[2] - (lo[2] + hi[2]) / 2), (0.5 + hi[0] - (lo[0] + hi[0]) / 2, 0.02, 0.5 + hi[2] - (lo[2] + hi[2]) / 2),
                (0.5 + hi[0] - (lo[0] + hi[0]) / 2, 0.02, 0.5 + lo[2] - (lo[2] + hi[2]) / 2), (0.5 + lo[0] - (lo[0] + hi[0]) / 2, 0.02, 0.5 + lo[2] - (lo[2] + hi[2]) / 2)],
               'trim', 'roller', hint=(0, 1, 0), u=('fit', 0.0, 2.0), axes=(0, 2))
        return p

    @piece('manhole')
    def manhole(lod):
        """Prop_ManholeCover: its rim outline (the pack's top ring) cut to 16 sides, 0.02 m over the ground, centred in 1 x 1; trim role,
        plated strip fitted (a riveted plate edge and rust)."""
        if lod: return None
        p = Piece('manhole', 1, 0.02, 0.0, 'clutter', roof=True, depth=1.0); p.subdir = 'pack'
        f = load('Prop_ManholeCover', merge=0.005)
        lo, hi = bounds(f); cx, cz = (lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2
        r = max(math.hypot(q[0] - cx, q[2] - cz) for pts, _, _ in f for q in pts)
        ring = [(0.5 + r * math.cos(2 * math.pi * k / 16), 0.02, 0.5 - r * math.sin(2 * math.pi * k / 16)) for k in range(16)]
        p.face(ring, 'trim', 'plated', hint=(0, 1, 0), u=('fit', 4.0, 8.0), axes=(0, 2))
        return p
