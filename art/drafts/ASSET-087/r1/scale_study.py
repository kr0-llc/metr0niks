# Foundry industrial zone scale study (ASSET-087..092 r1), 0 CU.
# blender -b -P scale_study.py -- <out_dir> [view ...]
# Builds the hero structures as flat-colour block-outs at the spec sizes, an 8 m crew mech
# beside each, and renders with Cycles CPU + Freestyle ink lines at night. Scale reference,
# not concept painting: the generated ink sheets come in a later round.
import bpy, bmesh, math, sys, os
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[0] if argv else '/tmp'
VIEWS = argv[1:] or ['key', 'nuclear', 'cooling', 'chimney', 'pipes', 'assembly']

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

def hexc(h, a=1.0):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x ** 2.2 for x in c] + [a]

MATS = {}
def mat(name, hx, glow=0.0, amb=0.22):
    if name in MATS: return MATS[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    d = nt.nodes.new('ShaderNodeBsdfDiffuse'); d.inputs['Color'].default_value = hexc(hx)
    e = nt.nodes.new('ShaderNodeEmission'); e.inputs['Color'].default_value = hexc(hx)
    e.inputs['Strength'].default_value = glow if glow else amb
    add = nt.nodes.new('ShaderNodeAddShader')
    nt.links.new(d.outputs[0], add.inputs[0]); nt.links.new(e.outputs[0], add.inputs[1])
    nt.links.new(add.outputs[0], out.inputs[0])
    MATS[name] = m; return m

CONCRETE = lambda: mat('concrete', '#b9b4ad')
STONE = lambda: mat('stone', '#8f8a86')
GUN = lambda: mat('gunmetal', '#3b4048')
SLATE = lambda: mat('slate', '#565c66')
RUST = lambda: mat('rust', '#7a4a36')
OCHRE = lambda: mat('ochre', '#a8772f')
BRICK = lambda: mat('brick', '#7d3f30')
RED = lambda: mat('govred', '#e0283c')
REDLAMP = lambda: mat('redlamp', '#ff2a40', glow=12)
SODIUM = lambda: mat('sodium', '#ff9a2e', glow=10)
SLAG = lambda: mat('slag', '#ff7a1a', glow=6)
WHITE = lambda: mat('statewhite', '#d9dcdf')
SALMON = lambda: mat('salmon', '#e8a07e', amb=0.3)
SAGE = lambda: mat('sage', '#a9c7a0', amb=0.3)
CYAN = lambda: mat('cyan', '#38e1ff', glow=8)
PINK = lambda: mat('pink', '#ff4f9a', glow=3)
GROUND = lambda: mat('ground', '#23252c', amb=0.15)
SMOKE = lambda: mat('smoke', '#9aa0b4', amb=0.5)

COLS = {}
def col(name):
    if name not in COLS:
        c = bpy.data.collections.new(name); sc.collection.children.link(c); COLS[name] = c
    return COLS[name]

def put(o, group, m):
    for c in o.users_collection: c.objects.unlink(o)
    col(group).objects.link(o)
    if m is not None:
        o.data.materials.clear(); o.data.materials.append(m)
    return o

from mathutils import Matrix, Euler

def obj(g, m, bm, loc, rot=(0, 0, 0), smooth=False):
    me = bpy.data.meshes.new('m'); bm.to_mesh(me); bm.free()
    if smooth:
        for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.new('o', me); sc.collection.objects.link(o)
    o.location = loc; o.rotation_euler = rot
    return put(o, g, m)

def box(g, m, loc, size, rot=(0, 0, 0), bevel=0.0):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    o = obj(g, m, bm, loc, rot)
    if bevel:
        bv = o.modifiers.new('b', 'BEVEL'); bv.width = bevel; bv.segments = 3
    return o

def cyl(g, m, loc, r, h, r2=None, seg=40, rot=(0, 0, 0), smooth=True):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    o = obj(g, m, bm, loc, rot, smooth)
    if smooth:
        es = o.modifiers.new('e', 'EDGE_SPLIT'); es.split_angle = math.radians(50)
    return o

def sphere(g, m, loc, r, half=False, scale=(1, 1, 1)):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=48, v_segments=24, radius=r)
    if half: bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -1e-4], context='VERTS')
    bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    return obj(g, m, bm, loc, (0, 0, 0), True)

def lattice(g, m, loc, size, thick=0.35, cuts=4):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    o = obj(g, m, bm, loc)
    w = o.modifiers.new('w', 'WIREFRAME'); w.thickness = thick
    return o

def beam(g, m, p0, p1, w):
    d = (p1 - p0).normalized(); u = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))).normalized() * (w / 2)
    v = d.cross(u).normalized() * (w / 2)
    me = bpy.data.meshes.new('beam'); bm = bmesh.new()
    vs = [bm.verts.new(p + a * u + b * v) for p in (p0, p1) for (a, b) in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for i in range(4):
        j = (i + 1) % 4; bm.faces.new((vs[i], vs[j], vs[4 + j], vs[4 + i]))
    bm.faces.new(vs[3::-1]); bm.faces.new(vs[4:])
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('beam', me); sc.collection.objects.link(o)
    return put(o, g, m)

def lathe(g, m, prof, loc=(0, 0, 0), seg=64):
    me = bpy.data.meshes.new('lathe'); bm = bmesh.new(); rings = []
    for (r, z) in prof:
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * i / seg), r * math.sin(2 * math.pi * i / seg), z)) for i in range(seg)])
    for a, b in zip(rings, rings[1:]):
        for i in range(seg):
            bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('lathe', me); o.location = loc
    sc.collection.objects.link(o)
    for p in me.polygons: p.use_smooth = True
    return put(o, g, m)

def tube(g, m, pts, r):
    cu = bpy.data.curves.new('tube', 'CURVE'); cu.dimensions = '3D'
    cu.bevel_depth = r; cu.bevel_resolution = 6; cu.use_fill_caps = True
    sp = cu.splines.new('BEZIER'); sp.bezier_points.add(len(pts) - 1)
    for bp, p in zip(sp.bezier_points, pts):
        bp.co = p; bp.handle_left_type = bp.handle_right_type = 'AUTO'
    o = bpy.data.objects.new('tube', cu); sc.collection.objects.link(o)
    o.data.materials.append(m)
    return put(o, g, None)

def lamp(g, loc, colr, energy, radius=0.3):
    l = bpy.data.lights.new('l', 'POINT'); l.color = colr; l.energy = energy; l.shadow_soft_size = radius
    o = bpy.data.objects.new('l', l); o.location = loc; sc.collection.objects.link(o)
    return put(o, g, None)

def beacon(g, loc):
    sphere(g, REDLAMP(), loc, 0.7)

def plume(g, base, n=7, r=8, drift=(1.0, 0.3)):
    for i in range(n):
        sphere(g, SMOKE(), (base[0] + drift[0] * i * i * 1.4, base[1] + drift[1] * i * 3, base[2] + i * r * 1.1), r * (1 + 0.18 * i))

# ---------- the 8 m crew mech (Tim-o family stand-in) ----------
def mech(g, x, y, yaw=0.0, s=1.0):
    parts = []
    def P(o): parts.append(o); return o
    for side in (-1, 1):
        P(cyl(g, SALMON(), (x + side * 1.3 * s, y, 1.6 * s), 0.55 * s, 3.2 * s))
        P(box(g, SAGE(), (x + side * 1.3 * s, y + 0.3 * s, 0.35 * s), (1.2 * s, 2.0 * s, 0.7 * s), bevel=0.15))
        P(sphere(g, SAGE(), (x + side * 1.3 * s, y, 3.3 * s), 0.7 * s))
        P(cyl(g, SALMON(), (x + side * 3.0 * s, y, 5.0 * s), 0.5 * s, 2.6 * s))
    P(sphere(g, SALMON(), (x, y, 5.4 * s), 2.4 * s, scale=(1.0, 0.9, 1.05)))
    P(cyl(g, SAGE(), (x + 3.0 * s, y - 1.0 * s, 4.0 * s), 0.6 * s, 3.0 * s, rot=(math.pi / 2, 0, 0)))
    P(sphere(g, CYAN(), (x, y - 2.05 * s, 6.0 * s), 0.55 * s))
    P(box(g, PINK(), (x - 1.2 * s, y - 1.9 * s, 4.6 * s), (0.9 * s, 0.2 * s, 0.9 * s)))
    P(cyl(g, SAGE(), (x - 0.9 * s, y + 0.6 * s, 8.0 * s), 0.25 * s, 1.6 * s))
    P(cyl(g, SAGE(), (x + 0.9 * s, y + 0.6 * s, 8.0 * s), 0.25 * s, 1.6 * s))
    if yaw:
        piv = Vector((x, y, 0))
        for o in parts:
            v = o.location - piv; v.rotate(__import__('mathutils').Euler((0, 0, yaw)))
            o.location = piv + v; o.rotation_euler.z += yaw
    return parts

# ---------- ASSET-088 nuclear plant ----------
def nuclear(g, ox, oy):
    cyl(g, CONCRETE(), (ox, oy, 23), 24, 46, seg=64)
    sphere(g, CONCRETE(), (ox, oy, 46), 24, half=True, scale=(1, 1, 1.0))
    cyl(g, RED(), (ox, oy, 40), 24.25, 1.6, seg=64)
    for a in range(0, 360, 45):
        beacon(g, (ox + 24.6 * math.cos(math.radians(a)), oy + 24.6 * math.sin(math.radians(a)), 41))
    beacon(g, (ox, oy, 70.6))
    box(g, SLATE(), (ox - 34, oy, 7), (14, 12, 14))  # aux / airlock block
    # turbine hall
    box(g, STONE(), (ox + 78, oy, 16), (96, 34, 32), bevel=0.3)
    box(g, GUN(), (ox + 78, oy, 32.6), (96, 34, 1.2))
    for i in range(6):
        cyl(g, GUN(), (ox + 38 + i * 16, oy, 35.5), 2.2, 5)
    box(g, GUN(), (ox + 32, oy - 17.5, 8), (8, 1, 14))  # rail door
    for i in range(12):
        box(g, SODIUM(), (ox + 34 + i * 7.6, oy - 17.1, 26), (5, 0.3, 1.2))
    # switchyard
    for i in range(4):
        for j in range(3):
            bx, by = ox + 140 + i * 14, oy - 22 + j * 22
            box(g, GUN(), (bx, by, 3), (7, 5, 6), bevel=0.2)
            for k in (-2, 0, 2): cyl(g, WHITE(), (bx + k, by, 7.5), 0.35, 3)
    for i in range(3):
        px = ox + 145 + i * 22
        lattice(g, GUN(), (px, oy + 40, 16), (3, 3, 32), thick=0.25, cuts=6)
        box(g, GUN(), (px, oy + 40, 30), (2, 16, 0.8))
        beacon(g, (px, oy + 40, 32.5))

# ---------- ASSET-089 cooling tower ----------
def cooling(g, ox, oy, h=115, waist=26, base=40, zw=85, smoke=True):
    c = zw / math.sqrt((base / waist) ** 2 - 1)
    r = lambda z: waist * math.sqrt(1 + ((z - zw) / c) ** 2)
    prof = [(r(z), z) for z in [9 + i * (h - 9) / 40 for i in range(41)]]
    prof += [(prof[-1][0] - 1.2, h)]
    lathe(g, CONCRETE(), prof, (ox, oy, 0))
    for z in (h * 0.42, h * 0.78):
        lathe(g, GUN(), [(r(z) + 0.15, z - 0.5), (r(z) + 0.15, z + 0.5)], (ox, oy, 0))
    for i in range(40):
        a = 2 * math.pi * i / 40; a2 = a + 2 * math.pi / 40
        p0 = Vector((r(9) * math.cos(a), r(9) * math.sin(a), 9)); p1 = Vector((r(9) * 1.04 * math.cos(a2), r(9) * 1.04 * math.sin(a2), 0))
        beam(g, CONCRETE(), Vector((ox, oy, 0)) + p0, Vector((ox, oy, 0)) + p1, 0.9)
    cyl(g, GROUND(), (ox, oy, 0.3), r(9) * 0.97, 0.6, seg=64)
    for i in range(8):
        a = 2 * math.pi * i / 8
        beacon(g, (ox + (r(h) + 0.3) * math.cos(a), oy + (r(h) + 0.3) * math.sin(a), h + 0.8))
    # ladder and pipe rack
    box(g, GUN(), (ox, oy - r(40) - 0.6, 40), (1.2, 0.4, 2))
    tube(g, RUST(), [(ox - 70, oy - 30, 6), (ox - 45, oy - 30, 6), (ox - r(5) - 2, oy - 8, 4)], 1.6)
    for i in range(5):
        box(g, RUST(), (ox - 66 + i * 6, oy - 30, 2.5), (0.6, 4, 5))
    if smoke: plume(g, (ox, oy, h + 12), n=6, r=14, drift=(0.8, 0.2))

# ---------- ASSET-090 blast furnace, chimney, stove halls ----------
def chimney(g, ox, oy):
    cyl(g, BRICK(), (ox, oy, 50), 5.0, 100, r2=3.2, seg=40)
    for z in range(15, 100, 15):
        rr = 5.0 - 1.8 * z / 100
        cyl(g, OCHRE(), (ox, oy, z), rr + 0.25, 1.0)
    cyl(g, GUN(), (ox, oy, 100.5), 3.8, 1.5)
    for a in (0, 120, 240): beacon(g, (ox + 3.9 * math.cos(math.radians(a)), oy + 3.9 * math.sin(math.radians(a)), 101.5))
    # furnace
    fx, fy = ox - 18, oy + 4
    cyl(g, RUST(), (fx, fy, 14), 12, 28, r2=8, seg=40)
    cyl(g, GUN(), (fx, fy, 30), 7, 6, seg=32)
    cyl(g, RUST(), (fx, fy, 40), 5, 14, r2=3.5, seg=32)
    lattice(g, GUN(), (fx, fy, 56), (7, 7, 18), thick=0.3, cuts=3)
    cyl(g, OCHRE(), (fx, fy, 29), 10.5, 1.2)
    cyl(g, SLAG(), (fx, fy - 11, 2), 3, 4, rot=(math.pi / 2, 0, 0))
    tube(g, RUST(), [(fx + 2, fy - 2, 50), (fx + 10, fy - 2, 58), (ox, oy, 36)], 1.6)
    # stove halls with curved flues
    for i in range(3):
        sx, sy = ox + 40 + i * 0, oy - 30 + i * 22
        box(g, CONCRETE(), (ox + 50, sy, 3), (44, 16, 6))
        box(g, SLATE(), (ox + 50, sy, 12), (40, 11, 12), bevel=2.0)
        for k in range(4):
            box(g, GUN(), (ox + 36 + k * 9.5, sy, 18.4), (2.5, 2.5, 1.2))
        tube(g, RUST(), [(ox + 72, sy, 10), (ox + 84, sy, 12), (ox + 92, sy, 4), (ox + 104, sy, 1.8)], 1.9)
    tube(g, RUST(), [(ox + 30, oy - 30, 2.2), (ox + 30, oy + 20, 2.2), (fx + 12, fy, 8)], 2.0)
    tube(g, RUST(), [(ox + 104, oy - 34, 1.8), (ox + 104, oy + 20, 1.8)], 1.6)

# ---------- ASSET-091 pipe run and filter box ----------
def pipes(g, ox, oy, length=220):
    z = 12.0
    for dy, rr in ((0, 2.0), (7, 2.0)):
        tube(g, RUST(), [(ox - 18, oy + dy, 1.8), (ox - 8, oy + dy, 2.5), (ox, oy + dy, z - 2), (ox + 10, oy + dy, z), (ox + length, oy + dy, z)], rr)
        for x in range(10, length, 12):
            cyl(g, OCHRE(), (ox + x, oy + dy, z), rr + 0.3, 0.8, rot=(0, math.pi / 2, 0))
    tube(g, GUN(), [(ox - 10, oy - 4, 1.0), (ox + 6, oy - 4, z - 3), (ox + length, oy - 4, z - 3)], 0.6)
    for x in range(14, length - 10, 24):
        for dy in (-4.5, 11.5):
            box(g, RUST(), (ox + x, oy + dy, (z - 2.5) / 2), (1.0, 1.0, z - 2.5))
            box(g, CONCRETE(), (ox + x, oy + dy, 0.3), (2.4, 2.4, 0.6))
        box(g, RUST(), (ox + x, oy + 3.5, z - 2.3), (1.0, 17, 0.9))
        box(g, RUST(), (ox + x, oy + 3.5, z - 7), (0.6, 16, 0.6))
    fx = ox + length + 18
    lattice(g, GUN(), (fx, oy + 3.5, 6), (40, 22, 12), thick=0.5, cuts=4)
    box(g, SLATE(), (fx, oy + 3.5, 22), (38, 20, 20))
    for k in range(6):
        box(g, GUN(), (fx - 15 + k * 6, oy + 3.5, 33), (4, 18, 2.5), bevel=0.5)
    tube(g, RUST(), [(fx - 16, oy + 3.5, 30), (fx - 16, oy + 3.5, 38), (fx + 16, oy + 3.5, 38), (fx + 20, oy + 3.5, 40)], 1.4)
    box(g, RED(), (fx, oy - 6.6, 13), (38.2, 0.2, 1.0))
    for k in range(4): beacon(g, (fx - 19 + k * 12.6, oy - 6.8, 32.5))

# ---------- ASSET-092 war-machine assembly bay ----------
def assembly(g, ox, oy):
    W, D, H = 130, 64, 52
    box(g, STONE(), (ox, oy + D / 2, H / 2), (W, 2, H))
    for sx in (-1, 1): box(g, STONE(), (ox + sx * W / 2, oy, H / 2), (2, D, H))
    box(g, GUN(), (ox, oy, H + 1), (W + 4, D + 4, 2))
    for i in range(7):
        x = ox - W / 2 + 6 + i * (W - 12) / 6
        box(g, GUN(), (x, oy - D / 2, H / 2), (2.5, 2.5, H))
        box(g, GUN(), (x, oy + D / 2 - 2, H / 2), (2.5, 2.5, H))
    box(g, GUN(), (ox, oy - D / 2, H - 3), (W, 3, 6))
    box(g, RED(), (ox, oy - D / 2 - 1.6, H - 3), (W, 0.2, 1.4))
    for sy in (-1, 1): box(g, OCHRE(), (ox, oy + sy * (D / 2 - 2), 42), (W, 1.6, 1.6))
    # gantry crane
    cx = ox - 12
    lattice(g, OCHRE(), (cx, oy, 44.5), (6, D - 4, 4), thick=0.35, cuts=6)
    box(g, GUN(), (cx, oy - 4, 41), (7, 7, 3.5))
    for dx in (-1.2, 1.2): cyl(g, GUN(), (cx + dx, oy - 4, 34.5), 0.15, 10)
    box(g, OCHRE(), (cx, oy - 4, 29), (4, 1.2, 1.2))
    for k in range(3): box(g, OCHRE(), (cx, oy - 4, 26 - k * 0.0), (1, 1, 6))
    # half-built State war machine, 36 m
    mx, my = ox + 18, oy + 4
    for sx in (-1, 1):
        box(g, GUN(), (mx + sx * 6, my, 5), (6, 8, 10), bevel=0.6)
        box(g, RED(), (mx + sx * 6, my - 4.1, 7), (6.2, 0.2, 1.2))
        box(g, GUN(), (mx + sx * 6, my, 14), (4.6, 5, 10), bevel=0.4)
        sphere(g, SLATE(), (mx + sx * 6, my, 19.5), 2.8)
    box(g, GUN(), (mx, my, 21), (16, 9, 3), bevel=0.5)
    lattice(g, SLATE(), (mx, my, 28.5), (14, 9, 12), thick=0.45, cuts=3)
    box(g, GUN(), (mx, my - 3.8, 30), (14, 1.2, 8), bevel=0.4)
    box(g, GUN(), (mx + 10.5, my, 31), (5, 5, 5), bevel=0.5)
    box(g, GUN(), (mx + 11, my, 24), (3.6, 3.6, 10), bevel=0.4)
    for k in range(5): beacon(g, (mx - 5 + k * 2.5, my - 4.6, 33))
    for sx in (-1, 1): lattice(g, OCHRE(), (mx + sx * 12, my, 18), (5, 12, 36), thick=0.22, cuts=6)
    for p in ((mx - 3, my - 4.6, 26), (mx + 4, my - 4.6, 22), (mx + 9, my - 3, 31)):
        sphere(g, SLAG(), p, 0.5)
        lamp(g, p, (1.0, 0.6, 0.25), 3000, 0.5)
    # rail spur and parts on flatcars
    box(g, GUN(), (ox, oy - D / 2 - 14, 0.4), (W + 60, 4, 0.8))
    for i in range(3):
        box(g, RUST(), (ox - 40 + i * 24, oy - D / 2 - 14, 2.2), (20, 4.2, 1.6))
        box(g, GUN(), (ox - 40 + i * 24, oy - D / 2 - 14, 5.5), (12, 4, 5), bevel=0.6)
    for i in range(10):
        lamp(g, (ox - 60 + i * 13, oy, H - 6), (1.0, 0.65, 0.3), 9000, 2)

# ---------- ground, lights, world ----------
def ground():
    bpy.ops.mesh.primitive_plane_add(size=20000, location=(0, 0, 0)); put(bpy.context.object, 'ground', GROUND())

def streetlamp(g, x, y, yaw=0):
    cyl(g, GUN(), (x, y, 3), 0.15, 6, smooth=False)
    box(g, GUN(), (x + 0.9 * math.cos(yaw), y + 0.9 * math.sin(yaw), 6), (2.0, 0.3, 0.3), rot=(0, 0, yaw))
    box(g, SODIUM(), (x + 1.6 * math.cos(yaw), y + 1.6 * math.sin(yaw), 5.8), (0.6, 0.4, 0.15))
    lamp(g, (x + 1.6 * math.cos(yaw), y + 1.6 * math.sin(yaw), 5.4), (1.0, 0.6, 0.2), 1500, 0.4)

world = bpy.data.worlds.new('night'); sc.world = world; world.use_nodes = True
bg = world.node_tree.nodes['Background']; bg.inputs['Color'].default_value = hexc('#262a4a'); bg.inputs['Strength'].default_value = 0.9
sun = bpy.data.lights.new('moon', 'SUN'); sun.energy = 0.9; sun.color = (0.62, 0.68, 1.0); sun.angle = 0.2
so = bpy.data.objects.new('moon', sun); so.rotation_euler = (math.radians(50), 0, math.radians(-35)); sc.collection.objects.link(so)
fill = bpy.data.lights.new('rim', 'SUN'); fill.energy = 0.35; fill.color = (1.0, 0.55, 0.3)
fo = bpy.data.objects.new('rim', fill); fo.rotation_euler = (math.radians(70), 0, math.radians(150)); sc.collection.objects.link(fo)

ground()

r = sc.render
r.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = int(os.environ.get('SS_SAMPLES', 24)); sc.cycles.use_denoising = True
r.use_freestyle = True; r.line_thickness_mode = 'ABSOLUTE'; r.line_thickness = 1.8
vl = sc.view_layers[0]; vl.use_freestyle = True; vl.freestyle_settings.crease_angle = math.radians(135)
ls = vl.freestyle_settings.linesets[0] if vl.freestyle_settings.linesets else vl.freestyle_settings.linesets.new('ink')
if ls.linestyle is None: ls.linestyle = bpy.data.linestyles.new('ink')
ls.linestyle.color = (0.0, 0.0, 0.0)
sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'

def camera(loc, target, lens=35, ortho=None):
    c = bpy.data.cameras.new('cam'); c.lens = lens; c.clip_end = 5000
    if ortho: c.type = 'ORTHO'; c.ortho_scale = ortho
    o = bpy.data.objects.new('cam', c); sc.collection.objects.link(o)
    o.location = loc; d = Vector(target) - Vector(loc)
    o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    sc.camera = o; return o

def only(groups):
    for n, c in COLS.items():
        c.hide_render = n not in groups and n != 'ground'

def render(name, w=1920, h=1080):
    r.resolution_x, r.resolution_y = w, h; r.resolution_percentage = int(os.environ.get('SS_PCT', 100))
    r.filepath = os.path.join(OUT, name); bpy.ops.render.render(write_still=True)
    print('wrote', r.filepath)

# Layout: the key-art street runs along +y from the mech (x = 0); the pipe run crosses it overhead.
nuclear('nuclear', 70, 330)
cooling('cooling', -80, 260); cooling('cooling2', 150, 430, h=105, waist=24, base=37, zw=78)
chimney('chimney', -150, 170)
pipes('pipes', -90, 80, length=200)
assembly('assembly', 150, 190)
mech('mech_key', -8, 20, yaw=math.pi * 0.85)
for i in range(6): streetlamp('street', -14, 10 + i * 30, 0); streetlamp('street', 14, 25 + i * 30, math.pi)

# per-structure mechs (own collections so they show only in their sheet)
mech('mech_nuc', 40, 290); mech('mech_cool', -45, 212); mech('mech_chim', -150, 138)
mech('mech_pipe', -20, 72); mech('mech_asm', 135, 142)

SHOTS = {
    'key': (['nuclear', 'cooling', 'cooling2', 'chimney', 'pipes', 'assembly', 'mech_key', 'street'], [((6, -4, 1.7), (2, 200, 95), 16)]),
    'nuclear': (['nuclear', 'cooling2', 'mech_nuc'], [((-5, 225, 2), (95, 330, 32), 20), ((165, 0, 45), (165, 330, 45), None, 330)]),
    'cooling': (['cooling', 'mech_cool'], [((-5, 155, 2), (-80, 260, 62), 18), ((-80, 0, 66), (-80, 260, 66), None, 250)]),
    'chimney': (['chimney', 'mech_chim'], [((-75, 45, 2), (-135, 170, 50), 20), ((-113, 0, 52), (-113, 170, 52), None, 240)]),
    'pipes': (['pipes', 'mech_pipe'], [((-45, 58, 1.6), (40, 88, 13), 18), ((40, -100, 22), (40, 80, 22), None, 280)]),
    'assembly': (['assembly', 'mech_asm'], [((150, 100, 2), (160, 200, 26), 18), ((150, 0, 30), (150, 190, 30), None, 170)]),
}
for v in VIEWS:
    groups, cams = SHOTS[v]; only(groups)
    for k, c in enumerate(cams):
        if len(c) == 4: camera(c[0], c[1], ortho=c[3])
        else: camera(c[0], c[1], lens=c[2])
        render(f'{v}-{"persp" if k == 0 else "elev"}.png')
