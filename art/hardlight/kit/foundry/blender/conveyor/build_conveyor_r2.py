"""Build the ASSET-096 r2 piece (the four-way transfer tower for slice E's T2) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/conveyor/build_conveyor_r2.py [-- --out DIR]

Ask: design/plans/2026-11-22-foundry-industry-e.md section 5 (art-director r2 asks) and section 2 rows T1, T2: a transfer
tower that docks a gallery on all four faces, so T2 turns the ore line (in on the west face at z 3-7, out on the south
face at x 3-7, both at y 16 to 20).

  transfer-tower-4way  S  10 x 10 x 24: the r1 transfer-tower with a gallery opening (y 16-20, 4 m wide, centred,
                          0.5 m dark recess, trim reveals) on each of its four faces. Legs, lattice, chute, stairs,
                          house, voxels and walk top as r1.

Frame (the r1 conveyor set's, the ASSET-085 landmark frame): metres, +X = world +x, +Z = world +z, +Y up; origin at the
footprint's lower-left (min x, min z) on the ground. Roles in COLOR_0, F atlas strips only, no new strip, hard normals.
Reuses the helpers of build_conveyor.py (imported; that file is unchanged). Deterministic: no random.

Exits 1 on a vertex outside the piece box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that
differs from the built one, a count over budget, or an opening that is not dark (glass role) on each of the four faces.

Writes art/drafts/ASSET-096/r2/meshes/kit-f-<id>-lod<n>.glb and the r2 row of conveyor-pieces.json (round r2, review).
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE)); sys.path.insert(0, HERE)
import kit_common as K
from kit_common import Piece
import build_conveyor as C
from build_conveyor import beam, cbox, vrect, hrect, frustum, lattice_panel, stair_flight, landing, lamp

TABLE = os.path.join(HERE, 'conveyor-pieces.json')
SHEET = 'conveyor-r2-sheet.png'
TITLE = 'ASSET-096 r2: four-way transfer tower (Blender, review)'
RUST, OCHRE, AMBER, GLASS = '#a8674a', '#d6a75c', '#ffa940', '#3e4258'
PAL = (RUST, OCHRE, AMBER, GLASS)
HB, HT, O0, O1, OY0, OY1 = 14.0, 24.0, 3.0, 7.0, 16.0, 20.0    # house base and top; the opening (across, y)
R2 = {}


def r2(pid, **meta):
    def reg(fn):
        R2[pid] = dict(fn=fn, **meta)
        return fn
    return reg


@r2('transfer-tower-4way', lods=[0, 1, 2], budget=(4000, 1500, 400), truth='S', pal=PAL, box=(0, 10, 0, 24, 0, 10),
    size='10 x 10 x 24, openings y 16-20 on 4 faces',
    meta=dict(in_play=True,
              pivot='the footprint lower-left on the ground; +X = world +x, Z = world +z, Y up',
              scale='none (one size); galleries dock on all four faces at y 16 to 20: x faces at z 3 to 7, z faces at x 3 to 7',
              recipe='Foundry: Rust mass (legs, house sheets, chute), Ochre trim (lattice, belts, cornice, stairs, roof deck, opening reveals), glow the control-room band (z faces), glass the four gallery openings and the x-face window band',
              voxel_boxes=[[[1, 0, 1], [2, 14, 2]], [[8, 0, 1], [9, 14, 2]], [[1, 0, 8], [2, 14, 9]], [[8, 0, 8], [9, 14, 9]], [[0, 14, 0], [10, 24, 10]]],
              walk_tops=[{'y': 24, 'x': [0, 10], 'z': [0, 10], 'note': 'the house roof'}],
              note='the r1 transfer-tower with a gallery opening on every face, so one tower turns the line (T2: in on x 0, out on z 0). '
                   'Unused openings read as dark hatches. Stairs, chute and landings view only, inside the leg frame, as r1'))
def tower4(lod):
    p = Piece('transfer-tower-4way', 10, 24, 0.0, 'conveyor', roof=True, depth=10)
    legs = [(1.0, 1.0), (8.0, 1.0), (8.0, 8.0), (1.0, 8.0)]
    if lod == 2:
        for x, z in legs: p.box(x, x + 1, 0, HB, z, z + 1, 'mass', 'plated', faces='FKLR')
        frustum(p, 5, 5, 2.5, HB, 0.6, 9.0, 'mass', 'plated')
        p.box(0, 10, HB, HT, 0, 10, 'mass', 'plated', faces='B')
        for side, c in (('z-', 0.0), ('z+', 10.0), ('x-', 0.0), ('x+', 10.0)):     # one dark opening quad a face (the far ring reads the turn)
            band = ('glow', 'glow') if side[0] == 'z' else ('mass', 'plated')
            vrect(p, side, c, 0, 10, HB, OY0, 'mass', 'plated')
            vrect(p, side, c, 0, O0, OY0, OY1, 'mass', 'plated'); vrect(p, side, c, O1, 10, OY0, OY1, 'mass', 'plated')
            vrect(p, side, c, O0, O1, OY0, OY1, 'glass', 'panel')
            vrect(p, side, c, 0, 10, OY1, 20.6, 'mass', 'plated'); vrect(p, side, c, 0, 10, 20.6, 21.8, *band)
            vrect(p, side, c, 0, 10, 21.8, HT, 'mass', 'plated')
        hrect(p, 0, 10, 0, 10, HT, True, 'trim', 'roof')
        return p
    for x, z in legs:
        if lod == 0:
            cbox(p, x, x + 1, 0.8, HB, z, z + 1, 0.15, 'mass', 'plated', top=False)
            cbox(p, x - 0.3, x + 1.3, 0, 0.8, z - 0.3, z + 1.3, 0.15, 'mass', 'plinth', top_role='trim', top_strip='plinth')
        else:
            p.box(x, x + 1, 0, HB, z, z + 1, 'mass', 'plated', faces='FKLR')
    faces = [((1.5, 1.0), (8.5, 1.0)), ((9.0, 1.5), (9.0, 8.5)), ((8.5, 9.0), (1.5, 9.0)), ((1.0, 8.5), (1.0, 1.5))]
    levels = [0.8, 5.2, 9.6, HB] if lod == 0 else [0.8, 7.4, HB]
    for a, b in faces:
        for i, (ya, yb) in enumerate(zip(levels, levels[1:])):
            if lod == 0:
                lattice_panel(p, a, b, ya, yb, 0.28, 'trim', 'trim')
            else:
                beam(p, (a[0], ya, a[1]), (b[0], ya, b[1]), 0.28, 'trim', 'trim')
                beam(p, (a[0], ya, a[1]), (b[0], yb, b[1]), 0.24, 'trim', 'trim')
    frustum(p, 5, 5, 2.6, HB, 0.7, 10.0, 'mass', 'plated')
    if lod == 0:
        p.box(4.3, 5.7, 6.4, 10.0, 4.3, 5.7, 'mass', 'plated', faces='FKLR')
        p.box(4.15, 5.85, 9.4, 10.0, 4.15, 5.85, 'trim', 'trim', faces='FKLRB')
        p.box(4.15, 5.85, 6.0, 6.4, 4.15, 5.85, 'trim', 'trim', faces='FKLRB')
    else:
        p.box(4.3, 5.7, 6.0, 10.0, 4.3, 5.7, 'mass', 'plated', faces='FKLRB')
    za, zb, zc = 6.6, 7.55, 8.5
    ys = [0.0, 3.5, 7.0, 10.5, HB]
    for k in range(4):
        y0, y1 = ys[k], ys[k + 1]
        if k % 2 == 0: stair_flight(p, 2.5, 6.5, y0, y1, za, zb, 14, lod, rails=(True, False))
        else: stair_flight(p, 6.5, 2.5, y0, y1, zb, zc, 14, lod, rails=(False, True))
        if lod == 0 and k < 3:
            xl = (6.5, 7.6) if k % 2 == 0 else (1.4, 2.5)
            landing(p, xl[0], xl[1], za, zc, y1, rails='x+' if k % 2 == 0 else 'x-')
    if lod == 0:
        p.box(1.6, 2.5, HB - 0.02, HB, za, zc, 'glass', 'panel', faces='B')
    I0, I1 = 0.3, 9.7
    p.box(0, 10, HB, HB + 0.6, 0, 10, 'trim', 'trim', faces='FKLRB')
    if lod == 0:
        hrect(p, 0, 10, 0, 10, HB + 0.6, True, 'trim', 'trim')
    p.box(0, 10, HT - 0.6, HT, 0, 10, 'trim', 'trim', faces='FKLRB')
    hrect(p, 0, 10, 0, 10, HT, True, 'trim', 'roof')
    bands = [(HB + 0.6, 17.6, 'mass', 'plated'), (17.6, 20.6, 'mass', 'plated'), (20.6, 21.8, None, None), (21.8, HT - 0.6, 'mass', 'plated')]
    for side, c in (('z-', I0), ('z+', I1), ('x-', I0), ('x+', I1)):            # every face holed at the opening
        for y0, y1, role, strip in bands:
            if role is None:
                role, strip = ('glow', 'glow') if side[0] == 'z' else ('glass', 'glazing')
            a = I0
            if y0 < OY1 and y1 > OY0:
                vrect(p, side, c, a, O0, y0, y1, role, strip)
                yb0, yb1 = max(y0, OY0), min(y1, OY1)
                if yb0 > y0: vrect(p, side, c, O0, O1, y0, yb0, role, strip)
                if yb1 < y1: vrect(p, side, c, O0, O1, yb1, y1, role, strip)
                a = O1
            vrect(p, side, c, a, I1, y0, y1, role, strip)
    if lod == 0:
        for x, z in ((0, 0), (9.6, 0), (9.6, 9.6), (0, 9.6)):
            p.box(x, x + 0.4, HB + 0.6, HT - 0.6, z, z + 0.4, 'trim', 'trim', faces='FKLR')
        for side, c in (('z-', I0 - 0.12), ('z+', I1 + 0.12)):                  # the batten, split round the opening
            vrect(p, side, c, I0 + 0.1, O0 - 0.25, 17.45, 17.75, 'trim', 'trim')
            vrect(p, side, c, O1 + 0.25, I1 - 0.1, 17.45, 17.75, 'trim', 'trim')
    for side, c, d in (('x-', I0, 0.5), ('x+', I1, -0.5), ('z-', I0, 0.5), ('z+', I1, -0.5)):
        vrect(p, side, c + (d if lod == 0 else 0.0), O0, O1, OY0, OY1, 'glass', 'panel')
        if lod == 0:
            n0, n1 = sorted((c, c + d))
            if side[0] == 'x':
                hrect(p, n0, n1, O0, O1, OY0, True, 'trim', 'trim'); hrect(p, n0, n1, O0, O1, OY1, False, 'trim', 'trim')
                for z, sd in ((O0, 'z+'), (O1, 'z-')):
                    vrect(p, sd, z, n0, n1, OY0, OY1, 'trim', 'trim')
            else:
                hrect(p, O0, O1, n0, n1, OY0, True, 'trim', 'trim'); hrect(p, O0, O1, n0, n1, OY1, False, 'trim', 'trim')
                for x, sd in ((O0, 'x+'), (O1, 'x-')):
                    vrect(p, sd, x, n0, n1, OY0, OY1, 'trim', 'trim')
    if lod == 0:
        lamp(p, 5.0, HB - 0.3, 8.0)
        lamp(p, 5.0, HT - 0.6, 9.8, 0.3)                                      # door lamp under the cornice, as r1
    return p


def build(pid, lod):
    if pid in R2: return R2[pid]['fn'](lod)
    return C.PIECES[pid][0](lod)


EXTRA = {k: {'pal': PAL} for k in ('conveyor-gallery', 'conveyor-trestle', 'hopper', 'transfer-tower')}


def scene(S):
    """T2 turning the ore line: a gallery in on the west face (one trestle), out on the south face (one trestle), the mech
    in the smelter yard south-east of the tower looking north-west, a person at the tower's foot."""
    S.cube(-60, 60, -0.05, 0.0, -70, 40, '#23263a' if S.dark else '#6b7083')
    S.put('transfer-tower-4way', 0, 0, 0, 0)
    for x in range(-28, 0, 4):
        S.put('conveyor-gallery', 0, x, 16, 3)
    S.put('conveyor-trestle', 0, -15, 0, 2)
    for z in range(0, -36, -4):
        S.put('conveyor-gallery', 0, 3, 16, z, yaw=90)
    S.put('conveyor-trestle', 0, 2, 0, -16, yaw=90)
    S.cube(-52, -28, 0, 26, -10, 18, '#1b2236' if S.dark else '#3b4f7a')        # stock shed the west run leaves
    S.cube(-12, 22, 0, 28, -66, -36, '#1b2236' if S.dark else '#3b4f7a')        # the smelter's north wall
    S.put('hopper', 0, -24, 0, 22)
    S.mech(-22, -22, face=1)
    S.person(12, 2)
    return {'game': ((-22, 6.0, -22), 225), '34': ((4, 12, 2), 70, 40, 22)}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-096', 'r2', 'meshes')
    table = json.load(open(TABLE))
    errors = []
    K.clear_scene()
    for pid, m in R2.items():
        row = {'set': 'f', 'kind': 'conveyor', 'asset': 'ASSET-096', 'roof': True, 'dir': 'FoundryKit/Conveyor', 'round': 'r2', 'status': 'review'}
        for lod in m['lods']:
            p = m['fn'](lod)
            errs = p.check()
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            for axis, c, sgn in ((0, 0.0, -1), (0, 10.0, 1), (2, 0.0, -1), (2, 10.0, 1)):    # a dark opening on each face
                ok = False
                for f in p.faces:
                    if f['role'] != 'glass': continue
                    xs = [v[axis] for v in f['pts']]; ys = [v[1] for v in f['pts']]; a = [v[2 - axis] for v in f['pts']]
                    if abs(max(xs) - min(xs)) < 1e-6 and abs(xs[0] - c) <= 0.85 and min(ys) == OY0 and max(ys) == OY1 and min(a) == O0 and max(a) == O1:
                        ok = True
                if not ok: errors.append('%s lod%d: no dark opening on the %s%s face' % (pid, lod, 'xz'[axis // 2], '-+'[sgn > 0]))
            name = 'kit-f-%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out, name + '.glb')
            K.export_glb(ob, path)
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > m['budget'][lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, st['tris'], m['budget'][lod]))
            for k in range(3):
                lo, hi = st['min'][k], st['max'][k]
                lim = (p.w, p.h, p.depth)[k]
                if lo < -1e-3 or hi > lim + 1e-3: errors.append('%s lod%d: GLB bounds %s..%s outside 0..%g on axis %d' % (pid, lod, lo, hi, lim, k))
            row.update({'w': p.w, 'depth': p.depth, 'h': p.h})
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = m['budget'][lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            row['file%d' % lod] = os.path.relpath(path, K.REPO)
        row.update(m['meta'])
        table[pid] = row
        print('%-20s tri %5d / %4d / %3d  %s' % (pid, row['tri0'], row['tri1'], row['tri2'], m['size']))
    json.dump(table, open(TABLE, 'w'), indent=1, sort_keys=True)
    print('wrote', os.path.relpath(TABLE, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
