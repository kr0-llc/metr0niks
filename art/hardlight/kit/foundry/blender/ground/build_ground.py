"""Build the Foundry ground pieces (ASSET-094, package P1): raised ground pieces of the look paper's option (c) and the
loading-ramp skin for the F2 voxel slice. Everything flat (slabs, joints, trenches, hatches, drains, chequer, rails,
stains, paint) lives on the G ground atlas instead (paint_atlas_g.py); these meshes map onto the F atlas strips.

  blender -b -P art/hardlight/kit/foundry/blender/ground/build_ground.py -- --out art/drafts/ASSET-094/meshes/ground

Frame (ground pieces, kit_common roof frame): metres, +X along, +Z across, +Y up, origin at the footprint's lower-left
corner on y = 0. COLOR_0 roles, TEXCOORD_0 on the F atlas strips at 128 px/m, hard normals but pipe barrels, no
material. Deterministic: no random. Exits 1 on a piece outside its box, a missing attribute, a GLB triangle count that
differs from the built one, or a count over budget.
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
import kit_common as K

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[argv.index('--out') + 1] if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-094', 'meshes', 'ground')

# Budgets (LOD0, LOD1): ground dressing under 1.2 m has no LOD1 (kit rule); the 4 m and 8 m pieces get one
BUDGET = {'plinth': (240, 24), 'plate': (60, 0), 'clutter': (150, 0), 'ramp': (160, 32)}


def G(pid, w, h, depth, kind):
    return K.Piece(pid, w, h, 0.0, kind, roof=True, depth=depth)


def box(p, x0, x1, y0, y1, z0, z1, role, strip, faces='TLRFK', top_role=None, top_strip=None):
    """A ground box (no bottom). F = +z, K = -z."""
    if 'T' in faces:
        p.face([(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)], top_role or role, top_strip or strip, hint=(0, 1, 0))
    if 'F' in faces: p.face([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], role, strip, hint=(0, 0, 1))
    if 'K' in faces: p.face([(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)], role, strip, hint=(0, 0, -1))
    if 'L' in faces: p.face([(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)], role, strip, hint=(-1, 0, 0))
    if 'R' in faces: p.face([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], role, strip, hint=(1, 0, 0))


def bolt_plate(p, x, z, y, size=1.0, t=0.04, bolt=0.16, bh=0.06):
    """A 1 x 1 m bolt plate (trim) with four bolt heads (mass) at 0.2 m from its corners."""
    box(p, x, x + size, y, y + t, z, z + size, 'trim', 'plated')
    for bx in (0.2, size - 0.2):
        for bz in (0.2, size - 0.2):
            box(p, x + bx - bolt / 2, x + bx + bolt / 2, y + t, y + t + bh, z + bz - bolt / 2, z + bz + bolt / 2, 'mass', 'plinth')


def plinth(w, d):
    def build(lod):
        p = G('plinth-%dx%d' % (w, d), w, 0.3, d, 'plinth')
        box(p, 0, w, 0, 0.15, 0, d, 'mass', 'plinth')                    # the stepped plinth (ref-8 kind): a low pour
        box(p, 0.3, w - 0.3, 0.15, 0.22, 0.3, d - 0.3, 'mass', 'plinth')  # and the machine bed
        if lod == 0:
            for x in (0.3, w - 1.3):
                for z in (0.3, d - 1.3):
                    bolt_plate(p, x, z, 0.22, bh=0.04)
        return p
    return build


def bolt_plate_piece(lod):
    if lod: return None
    p = G('bolt-plate', 1, 0.1, 1, 'plate')
    bolt_plate(p, 0, 0, 0.0)
    return p


def bollard(lod):
    if lod: return None
    p = G('bollard', 0.6, 1.1, 0.6, 'clutter')
    box(p, 0.05, 0.55, 0, 0.06, 0.05, 0.55, 'trim', 'plated')            # base plate
    c = 0.3
    bands = [(0.06, 0.35, 'mass'), (0.35, 0.55, 'trim'), (0.55, 0.75, 'mass'), (0.75, 0.95, 'trim')]   # hazard bands as roles
    for y0, y1, role in bands:
        p.pipe('y', c, c, y0, y1, 0.2, role=role, strip='pipe', sides=8, min_nz=-2, group='b%.2f' % y0)
    # cap: a chamfer ring and a flat top
    r0, r1, y0, y1 = 0.2, 0.13, 0.95, 1.05
    for i in range(8):
        a0, a1 = 2 * math.pi * i / 8, 2 * math.pi * (i + 1) / 8
        P = lambda a, r, y: (c + math.cos(a) * r, y, c + math.sin(a) * r)
        p.face([P(a0, r0, y0), P(a1, r0, y0), P(a1, r1, y1), P(a0, r1, y1)], 'mass', 'trim',
               hint=(math.cos((a0 + a1) / 2), 0.6, math.sin((a0 + a1) / 2)))
    p.face([(c + math.cos(2 * math.pi * i / 8) * r1, y1, c + math.sin(2 * math.pi * i / 8) * r1) for i in range(8)], 'mass', 'trim',
           hint=(0, 1, 0))
    return p


def pump_stub(lod):
    if lod: return None
    p = G('pump-stub', 0.8, 1.1, 1.2, 'clutter')
    box(p, 0, 0.8, 0, 0.15, 0, 1.2, 'mass', 'plinth')                      # skid
    box(p, 0.1, 0.7, 0.15, 0.6, 0.7, 1.15, 'mass', 'plated', top_role='trim', top_strip='trim')   # motor block
    p.pipe('y', 0.4, 0.35, 0.15, 0.95, 0.12, role='trim', strip='pipe', sides=8, min_nz=-2, group='riser')
    p.ring('y', 0.4, 0.35, 0.55, 0.62, 0.12, 0.06, role='mass', strip='trim', sides=8, min_nz=-2)   # flange
    p.pipe('x', 0.95, 0.35, 0.0, 0.52, 0.1, role='trim', strip='pipe', sides=6, min_nz=-2, group='out')   # elbow out along -x
    p.face([(0.0, 0.95 + math.cos(2 * math.pi * i / 6) * 0.1, 0.35 + math.sin(2 * math.pi * i / 6) * 0.1) for i in range(6)],
           'mass', 'trim', hint=(-1, 0, 0))                                 # blind flange on the open end
    box(p, 0.25, 0.55, 0.95, 1.1, 0.2, 0.5, 'mass', 'trim')               # valve bonnet
    return p


def trench_end(lod):
    if lod: return None
    # the housing that closes a trench run (ref-5 kind): the trench runs off its +x face, 2 m wide, centred in z
    p = G('trench-end', 1.2, 0.95, 2.4, 'clutter')
    # sloped-top housing: back 0.9, front 0.6, as an extruded profile along z
    prof = [(0.0, 0.0), (1.2, 0.0), (1.2, 0.6), (0.0, 0.9)]   # (x, y)
    for i in range(len(prof)):
        (xa, ya), (xb, yb) = prof[i], prof[(i + 1) % len(prof)]
        if ya == 0 and yb == 0: continue
        n = (yb - ya, -(xb - xa))
        role, strip = ('trim', 'plated') if i == 2 else ('mass', 'plinth')
        p.face([(xa, ya, 0.0), (xb, yb, 0.0), (xb, yb, 2.4), (xa, ya, 2.4)], role, strip, hint=(n[0], n[1], 0))
    for z, s in ((0.0, -1), (2.4, 1)):
        p.face([(x, y, z) for x, y in prof], 'mass', 'plinth', hint=(0, 0, s))
    box(p, 0.0, 1.2, 0.55, 0.95, 1.0, 1.4, 'trim', 'trim', faces='TLRFK')   # a lifting lug bar across the slope
    for z in (0.75, 1.65):                                                  # pipe stubs into the trench
        p.ring('x', 0.32, z, 1.2 - 0.001, 1.2, 0.19, 0.06, role='mass', strip='trim', sides=8, min_nz=-2)
    return p


def buffer_stop(lod):
    if lod: return None
    # rail buffer block at a track end: the track runs off its +z face, rails at x 0.55 and 2.05 (gauge 1.5)
    p = G('buffer-stop', 2.6, 1.1, 1.2, 'clutter')
    box(p, 0, 2.6, 0, 0.2, 0, 1.2, 'mass', 'plinth')                       # footing
    box(p, 0.1, 2.5, 0.2, 0.95, 0.0, 0.85, 'mass', 'plinth', faces='TLRK')
    for i in range(6):                                                     # hazard stripes on the face as roles
        x0, x1 = 0.1 + 0.4 * i, 0.1 + 0.4 * (i + 1)
        p.face([(x0, 0.2, 0.85), (x1, 0.2, 0.85), (x1, 0.95, 0.85), (x0, 0.95, 0.85)], 'trim' if i % 2 == 0 else 'mass', 'plated', hint=(0, 0, 1))
    for x in (0.55, 2.05):                                                 # buffer heads
        box(p, x - 0.12, x + 0.12, 0.55, 0.79, 0.85, 1.05, 'trim', 'trim', faces='TLRF')
        box(p, x - 0.2, x + 0.2, 0.47, 0.87, 1.05, 1.15, 'mass', 'plated', faces='TLRFK')
    return p


def loading_ramp(lod):
    # 8 x 8, rising 1.5: the hall door threshold on z = 0 (the wall side), the foot on the street at z = 8.
    # Skin for F2's voxels: the sim owns the slope; this only dresses it.
    p = G('loading-ramp', 8, 1.65, 8, 'ramp')
    H, LAND, KERB, KH = 1.5, 0.5, 0.3, 0.15
    xs = (KERB, 8 - KERB)
    # threshold nosing plate (trim) and the plated slope (mass)
    p.face([(xs[0], H, 0), (xs[1], H, 0), (xs[1], H, LAND), (xs[0], H, LAND)], 'trim', 'plated', hint=(0, 1, 0))
    p.face([(xs[0], H, LAND), (xs[1], H, LAND), (xs[1], 0, 8), (xs[0], 0, 8)], 'mass', 'plated', hint=(0, 1, 0.2))
    # side kerbs: raised 0.15 over the slope, hazard bands as alternating roles along the kerb (1 m segments)
    segs = [(0.0, LAND)] + [(LAND + i * (8 - LAND) / 7, LAND + (i + 1) * (8 - LAND) / 7) for i in range(7)] if lod == 0 else [(0.0, LAND), (LAND, 8.0)]
    yat = lambda z: H if z <= LAND else H * (8 - z) / (8 - LAND)
    for side, (xa, xb) in enumerate(((0.0, KERB), (8 - KERB, 8.0))):
        xo = xa if side == 0 else xb; xi = xb if side == 0 else xa; so = -1 if side == 0 else 1
        for k, (z0, z1) in enumerate(segs):
            y0, y1 = yat(z0) + KH, yat(z1) + KH
            role = ('trim' if k % 2 == 0 else 'mass') if lod == 0 else 'trim'
            p.face([(xa, y0, z0), (xb, y0, z0), (xb, y1, z1), (xa, y1, z1)], role, 'trim', hint=(0, 1, 0.1))
            p.face([(xi, y0, z0), (xi, y1, z1), (xi, y1 - KH, z1), (xi, y0 - KH, z0)], 'mass', 'trim', hint=(-so, 0, 0))
        # the outer side wall: one n-gon from the threshold to the foot
        pts = [(xo, 0, 0), (xo, H + KH, 0), (xo, H + KH, LAND), (xo, KH, 8), (xo, 0, 8)]
        p.face(pts, 'mass', 'plinth', hint=(so, 0, 0), axes=(2, 1))
        # the kerb's nose at the foot
        p.face([(xa, 0, 8), (xb, 0, 8), (xb, KH, 8), (xa, KH, 8)], 'trim', 'trim', hint=(0, 0, 1))
    return p


PIECES = {
    'plinth-4x4': plinth(4, 4),
    'plinth-4x8': plinth(4, 8),
    'bolt-plate': bolt_plate_piece,
    'bollard': bollard,
    'pump-stub': pump_stub,
    'trench-end': trench_end,
    'buffer-stop': buffer_stop,
    'loading-ramp': loading_ramp,
}

NOTES = {
    'plinth-4x4': 'Empty machine plinth (State story: what was moved out), stepped pour 0.15 + machine bed to 0.22, four 1 x 1 m bolt plates with 4 bolts each; 0.3 relief. On the 4 m lattice, never in a street, lane or plaza (zones paper).',
    'plinth-4x8': 'As plinth-4x4, 4 x 8.',
    'bolt-plate': '1 x 1 m plate, 0.04 thick, 4 bolt heads: footing of pipe-rack and trestle legs, frame and test-stand rings (8 or more plates).',
    'bollard': 'Quay and apron bollard, 1.05 m (under the 1.2 m D cap), hazard bands as alternating mass and trim roles.',
    'pump-stub': 'Pump stub on a skid: riser with a flange, an elbow out, a valve bonnet, a motor block; 1.1 m.',
    'trench-end': 'Housing that closes a trench run: the 2 m trench (atlas tile trench-run) leaves its +x face centred in z; two pipe collars on that face; 0.9 m sloped top.',
    'buffer-stop': 'Rail buffer block at a track end: the track leaves its +z face, buffer heads on the rail lines (x 0.55 and 2.05, gauge 1.5); hazard stripes as roles.',
    'loading-ramp': 'Skin for the F2 voxel slice: hall door threshold on z = 0 (y 1.5, 0.5 m nosing plate), foot on the street at z = 8 (y 0); 0.3 m side kerbs 0.15 proud with hazard bands as roles. The sim owns the slope; F2 writes the voxels.',
}
VOXEL = {
    'loading-ramp': {'box_cells': [8, 2, 8], 'walkable': 'plane from (z 8, y 0) to (z 0.5, y 1.5), flat y 1.5 for z 0..0.5, width x 0.3..7.7; kerbs x 0..0.3 and 7.7..8 at +0.15',
                     'slope_deg': round(math.degrees(math.atan(1.5 / 7.5)), 1)},
}


def main():
    K.clear_scene()
    os.makedirs(OUT, exist_ok=True)
    table, errs = {}, []
    for pid, fn in PIECES.items():
        row = {}
        for lod in (0, 1):
            pc = fn(lod)
            if pc is None: continue
            e = pc.check()
            if e: errs.append('%s lod%d: %s' % (pid, lod, e))
            ob = pc.to_object('%s-lod%d' % (pid, lod))
            path = os.path.join(OUT, '%s-lod%d.glb' % (pid, lod))
            K.export_glb(ob, path)
            st = K.glb_stats(path)
            if st['tris'] != pc.tris(): errs.append('%s lod%d glb tris %d != built %d' % (pid, lod, st['tris'], pc.tris()))
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errs.append('%s lod%d lacks %s' % (pid, lod, a))
            b = BUDGET[pc.kind][lod]
            if st['tris'] > b: errs.append('%s lod%d %d tris over budget %d' % (pid, lod, st['tris'], b))
            row['tri%d' % lod] = st['tris']; row['bounds%d' % lod] = [[round(v, 3) for v in st['min']], [round(v, 3) for v in st['max']]]
            row.update({'w': pc.w, 'h': pc.h, 'depth': pc.depth, 'kind': pc.kind})
        row.setdefault('tri1', 0)
        row['budget'] = list(BUDGET[row['kind']])
        row['frame'] = 'ground: +x along, +z across, +y up, origin lower-left on y = 0'
        row['atlas'] = 'F (foundry-kit-f-trim.jpg) strips: plinth, plated, trim, pipe'
        row['glb'] = os.path.relpath(os.path.join(OUT, pid + '-lod0.glb'), K.REPO)
        row['note'] = NOTES[pid]
        if pid in VOXEL: row['voxel'] = VOXEL[pid]
        table[pid] = row
        print('%-14s %s' % (pid, {k: row[k] for k in ('tri0', 'tri1')}))
    json.dump(table, open(os.path.join(HERE, 'ground-pieces.json'), 'w'), indent=1)
    if errs:
        print('\n'.join(errs)); sys.exit(1)
    print('ok', len(table), 'pieces')


if __name__ == '__main__':
    main()
