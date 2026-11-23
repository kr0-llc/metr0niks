"""Build the ASSET-099 r2 pieces (the modular height gate for slice E's G1, G2) in headless Blender 5.3.

  blender -b -P art/hardlight/kit/foundry/blender/props/build_props_r2.py [-- --out DIR]

Ask: design/plans/2026-11-22-foundry-industry-e.md section 5 (art-director r2 asks) and section 2 rows G1, G2: a height
gate from 1 x 1 m posts and beam modules, for 24 and 32 m streets, posts outside the street, beam underside 14. View only
(D: posts 1 x 1 are thin under rule 2), so no voxels and no walk.

  height-gate-post      D  1 x 1, 14 high: plinth, hazard foot, belts, a head plate the beam sits on, two reflectors
  height-gate-beam-4    D  a 4 m beam module, 14 to 16: hazard band (1 m stripes) and soffit under a plain upper beam
  height-gate-beam-end  D  the 1 m beam end over a post, 14 to 16: closed outer face (-x), amber warning lamps both faces
  height-gate-24 / -32  assembly rows (no mesh): post, end, 6 or 8 beam modules, end (turned 180), post

Frame (the props package's, README free-standing): metres, origin at the footprint centre on y = 0, +X along the beam
(across the street), +Z along the street; the beam modules are authored at their working height (y 14 to 16). Roles in
COLOR_0, F atlas strips only (plinth, plated, panel, trim, glow), no new strip, no material, hard normals. Three authored
LODs (LOD2 feeds the slice's industry far mesh). Reuses props_common (imported; unchanged). Deterministic: no random.

Exits 1 on a piece outside its box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that differs from
the built one, a count over budget, or an assembly with a vertex under 14 inside the street or a gap in its beam.

Writes art/drafts/ASSET-099/r2/meshes/<id>-lod<n>.glb and the r2 rows of props-pieces.json (round r2, review).
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import props_common as C
import kit_common as K
from kit_common import Piece
from props_common import rect_n

TABLE = os.path.join(HERE, 'props-pieces.json')
SHEET = 'props-r2-sheet.png'
TITLE = 'ASSET-099 r2: modular height gate, 24 and 32 m (Blender, review)'
SLATE, OCHRE, AMBER, GLASS = '#7d8496', '#d6a75c', '#ffa940', '#3e4258'
PAL = (SLATE, OCHRE, AMBER, GLASS)
Y0, YM, Y1, BZ = 14.0, 15.0, 16.0, 0.4          # beam underside, band top, beam top, beam half depth
R2 = {}


def r2(pid, w, h, d, budget, **meta):
    def reg(fn):
        R2[pid] = dict(fn=fn, w=w, h=h, d=d, budget=budget, box=(-w / 2, w / 2, 0, h, -d / 2, d / 2), lods=[0, 1, 2], pal=PAL, truth='D', **meta)
        return fn
    return reg


def new(pid, w, h, d): return Piece(pid, w, h, 0.0, 'prop', roof=True, depth=d)


def stripe(k): return ('trim', 'trim') if k % 2 == 0 else ('mass', 'panel')


@r2('height-gate-post', 1, 14, 1, (200, 60, 12), size='1 x 1, 14 high', cls='large', hide_cover=False, voxel_boxes=[], walkable_tops=[],
    note='1 x 1 post, head plate at 14 (the beam end sits on it); stands just outside the street edge. D: no voxels (rule 2, thin)')
def post(lod):
    p = new('height-gate-post', 1, 14, 1)
    if lod == 2:
        p.box(-0.45, 0.45, 0, Y0, -0.45, 0.45, 'mass', 'plated', faces='FKLRT')
        return p
    if lod == 1:
        p.box(-0.45, 0.45, 0, 2.5, -0.45, 0.45, 'trim', 'trim', faces='FKLR')
        p.box(-0.4, 0.4, 2.5, 13.6, -0.4, 0.4, 'mass', 'plated', faces='FKLR')
        p.box(-0.5, 0.5, 13.6, Y0, -0.5, 0.5, 'trim', 'trim', faces='FKLRTB')
        return p
    p.box(-0.5, 0.5, 0, 0.5, -0.5, 0.5, 'mass', 'plinth', faces='FKLRT')
    for k in range(4):                                                         # hazard foot: 0.5 m bands, Ochre and Slate
        y = 0.5 + 0.5 * k
        p.box(-0.42, 0.42, y, y + 0.5, -0.42, 0.42, *stripe(k), faces='FKLR')
    p.box(-0.4, 0.4, 2.5, 13.6, -0.4, 0.4, 'mass', 'plated', faces='FKLR')
    for y in (6.0, 10.0):                                                      # belts
        p.box(-0.48, 0.48, y, y + 0.3, -0.48, 0.48, 'trim', 'trim', faces='FKLRTB')
    p.box(-0.5, 0.5, 13.6, Y0, -0.5, 0.5, 'trim', 'trim', faces='FKLRTB')     # head plate
    for sz in (-1, 1):                                                         # reflectors on the street faces
        rect_n(p, 'z', sz, sz * 0.42, -0.2, 0.2, 12.6, 13.2, 'glow', 'glow')
    return p


def band(p, x0, x1, faces, lod, k0=0):
    """The hazard band (14 to 15) on F and K in 1 m stripes, the soffit striped too (LOD0); LOD1 one quad a face."""
    n = int(round(x1 - x0))
    for sz in (-1, 1):
        if lod == 0:
            for k in range(n):
                rect_n(p, 'z', sz, sz * BZ, x0 + k, x0 + k + 1, Y0, YM, *stripe(k0 + k))
        else:
            rect_n(p, 'z', sz, sz * BZ, x0, x1, Y0, YM, 'trim', 'trim')
    if 'B' in faces:
        if lod == 0:
            for k in range(n):
                r, s = stripe(k0 + k)
                p.face([(x0 + k, Y0, -BZ), (x0 + k + 1, Y0, -BZ), (x0 + k + 1, Y0, BZ), (x0 + k, Y0, BZ)], r, s, hint=(0, -1, 0))
        else:
            p.face([(x0, Y0, -BZ), (x1, Y0, -BZ), (x1, Y0, BZ), (x0, Y0, BZ)], 'trim', 'trim', hint=(0, -1, 0))


@r2('height-gate-beam-4', 4, 16, 1, (80, 24, 12), size='4 x 0.8, 14 to 16', cls='large', hide_cover=False, voxel_boxes=[], walkable_tops=[],
    note='a 4 m beam module at its working height; lay them end to end between two beam ends (stripes stay in step: 4 per module)')
def beam4(lod):
    p = new('height-gate-beam-4', 4, 16, 1)
    if lod == 2:
        p.box(-2, 2, Y0, Y1, -BZ, BZ, 'trim', 'trim', faces='FKTB')
        return p
    band(p, -2.0, 2.0, 'B', lod)
    p.box(-2, 2, YM, Y1, -BZ, BZ, 'mass', 'panel', faces='FKT')
    if lod == 0:
        for sz in (-1, 1):                                                     # a stiffener at mid-module, proud 0.1
            z0, z1 = sorted((sz * BZ, sz * (BZ + 0.1)))
            p.box(-0.1, 0.1, YM, Y1, z0, z1, 'trim', 'trim', faces=('F' if sz > 0 else 'K') + 'LRT')
    return p


@r2('height-gate-beam-end', 1, 16, 1, (100, 30, 12), size='1 x 0.8, 14 to 16, over a post', cls='large', hide_cover=False, voxel_boxes=[], walkable_tops=[],
    note='the beam end over a post, closed on -x; turn it 180 degrees for the other end. Amber lamps on both street faces')
def beam_end(lod):
    p = new('height-gate-beam-end', 1, 16, 1)
    if lod == 2:
        p.box(-0.5, 0.5, Y0, Y1, -BZ, BZ, 'trim', 'trim', faces='FKTL')
        return p
    band(p, -0.5, 0.5, '', lod, k0=1)
    p.box(-0.5, 0.5, YM, Y1, -BZ, BZ, 'mass', 'panel', faces='FKTL')
    p.face([(-0.5, Y0, -BZ), (-0.5, YM, -BZ), (-0.5, YM, BZ), (-0.5, Y0, BZ)], 'trim', 'trim', hint=(-1, 0, 0))
    for sz in (-1, 1):                                                         # warning lamps, proud 0.1
        z0, z1 = sorted((sz * BZ, sz * (BZ + 0.1)))
        p.box(-0.3, 0.3, 15.2, 15.8, z0, z1, 'glow', 'glow', faces=('F' if sz > 0 else 'K') + ('LRTB' if lod == 0 else ''))
    return p


def assembly(W):
    """Parts of a gate over a W m street: x positions, quarter-turn yaw."""
    e = W / 2 + 0.5
    parts = [{'id': 'height-gate-post', 'x': -e, 'yaw': 0}, {'id': 'height-gate-post', 'x': e, 'yaw': 0},
             {'id': 'height-gate-beam-end', 'x': -e, 'yaw': 0}, {'id': 'height-gate-beam-end', 'x': e, 'yaw': 2}]
    parts += [{'id': 'height-gate-beam-4', 'x': -W / 2 + 2 + 4 * k, 'yaw': 0} for k in range(int(W // 4))]
    return parts


ASSEMBLY = {'height-gate-%d' % W: {'assembly': True, 'round': 'r2', 'status': 'review', 'street': W, 'w': W + 2, 'h': 16, 'd': 1,
                                   'parts': assembly(W), 'street_clear': {'width': W, 'height': Y0, 'note': 'nothing with |x| < %d below y 14: the posts stand outside the street' % (W // 2)},
                                   'frame': 'footprint centre on y = 0, +X across the street, +Z along it',
                                   'note': 'D: view only. Posts 1 x 1 just outside the %d m street, beam underside 14, top 16' % W}
            for W in (24, 32)}


def build(pid, lod):
    return R2[pid]['fn'](lod)


def scene(S):
    """A 24 m street (x -34 to -10) with its gate, a 32 m street (x 8 to 40) with its gate, the mech on the 24 m street
    heading -z to its gate, a person at a post."""
    S.cube(-70, 70, -0.05, 0.0, -50, 90, '#23263a' if S.dark else '#6b7083')
    for (a, b), W, gz, cx in (((-34, -10), 24, 0, -22), ((8, 40), 32, 10, 24)):
        S.cube(a, b, -0.04, 0.01, -50, 90, '#2b2f45' if S.dark else '#555a6c')
        for part in ASSEMBLY['height-gate-%d' % W]['parts']:
            S.put(part['id'], 0, cx + part['x'], 0, gz, yaw=90 * part['yaw'])
    S.mech(-20, 34, face=-1)
    S.person(-8.2, 1.5)
    return {'game': ((-20, 6.0, 34), 0), '34': ((2, 8, 4), 85, 28, 22)}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-099', 'r2', 'meshes')
    table = json.load(open(TABLE))
    errors, built = [], {}
    K.clear_scene()
    for pid, m in R2.items():
        row = {k: m[k] for k in ('w', 'h', 'd', 'cls', 'hide_cover', 'voxel_boxes', 'walkable_tops', 'note')}
        row.update({'frame': 'footprint centre on y = 0, +X along, +Z forward', 'round': 'r2', 'status': 'review', 'truth': 'D', 'files': []})
        for lod in m['lods']:
            p = m['fn'](lod)
            for e in C.check_box(p, m['w'], m['h'], m['d']): errors.append('%s lod%d: %s' % (pid, lod, e))
            if lod == 0: built[pid] = [v for f in p.faces for v in f['pts']]
            name = '%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out, name + '.glb')
            K.export_glb(ob, path)
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > m['budget'][lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, st['tris'], m['budget'][lod]))
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = m['budget'][lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            row['files'].append(os.path.relpath(path, K.REPO))
            K.clear_scene()
        table[pid] = row
        print('%-22s tri %4d / %3d / %3d  %s' % (pid, row['tri0'], row['tri1'], row['tri2'], m['size']))
    for key, a in ASSEMBLY.items():          # the street stays clear under 14; the beam is unbroken post to post
        W = a['street']; spans = []
        for part in a['parts']:
            c = -1.0 if part['yaw'] == 2 else 1.0
            pts = [(part['x'] + c * x, y, c * z) for x, y, z in built[part['id']]]
            if any(abs(x) < W / 2 - 1e-6 and y < Y0 - 1e-6 for x, y, z in pts):
                errors.append('%s: %s at x %g reaches under 14 inside the street' % (key, part['id'], part['x']))
            if part['id'] != 'height-gate-post':
                xs = [x for x, y, z in pts if y >= Y0 - 1e-6]; spans.append((min(xs), max(xs)))
        spans.sort(); reach = spans[0][1]
        for s0, s1 in spans[1:]:
            if s0 > reach + 1e-6: errors.append('%s: a gap in the beam at x %.2f' % (key, reach))
            reach = max(reach, s1)
        if spans[0][0] > -W / 2 - 1 + 1e-6 or reach < W / 2 + 1 - 1e-6: errors.append('%s: the beam does not reach both posts' % key)
        table[key] = a
    json.dump(table, open(TABLE, 'w'), indent=1, sort_keys=True)
    print('wrote', os.path.relpath(TABLE, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
