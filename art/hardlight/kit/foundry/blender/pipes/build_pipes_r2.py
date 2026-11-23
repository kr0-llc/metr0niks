"""Build the ASSET-095 r2 pieces (the long pipe bridge for slice E's C1) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/pipes/build_pipes_r2.py [-- --out DIR]

Ask: design/plans/2026-11-22-foundry-industry-e.md section 5 (art-director r2 asks) and section 2 row C1: a 32 to 40 m
span from 8 m truss modules plus two towers, underside 14 m clear over the street, towers solid to the deck top (15),
the span view only (D: it hides when either tower's chunk falls).

  pipe-bridge-tower      S  4 x 6, deck top 15: four lattice legs, a deck cap, rails, a ladder, the two lines
  pipe-bridge-truss-8    D  one 8 m through-truss module: girders 14.0 to 14.4 (the 14 m underside), deck 14.4 to 15,
                            Warren sides to 18.5, two lines and a walk on the deck; tiles end to end along x
  pipe-bridge-long       an assembly row (no mesh): tower, 4 or 5 modules, tower (32 or 40 m clear between the towers)

Frame (free-standing, the r1 pipe set's): metres, +X along the span, +Y up, +Z across; origin at the footprint's centre
on y = 0 (the truss module too, so a module placed at y 0 hangs at its working height). Roles in COLOR_0, F atlas strips
only (plated, panel, plinth, trim, pipe, glow), no new strip, no material, hard normals but the line barrels. Reuses the
r1 helpers of build_pipes.py (imported; that file is unchanged). Deterministic: no random.

Exits 1 when a piece leaves its box, a GLB lacks COLOR_0, TEXCOORD_0 or NORMAL, the GLB's triangle count differs from the
built one, a count is over budget, a truss vertex sits under 14.0, the tower's deck top differs from the truss deck top,
or the tower's mesh is not covered by its voxel cells (within 1 m).

Writes art/drafts/ASSET-095/r2/meshes/kit-f-<id>-lod<n>.glb and the r2 rows of pipes-pieces.json (round r2, review).
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE)); sys.path.insert(0, HERE)
import kit_common as K
from kit_common import Piece
import build_pipes as B
from build_pipes import box, cbox, beam, tube

TABLE = os.path.join(HERE, 'pipes-pieces.json')
SHEET = 'pipes-r2-sheet.png'
TITLE = 'ASSET-095 r2: long pipe bridge (Blender, review)'
SLATE, RUST, OCHRE, STONE, GLASS, AMBER = '#7d8496', '#a8674a', '#d6a75c', '#cfcac2', '#3e4258', '#ffa940'
PAL = (SLATE, RUST, AMBER, GLASS)

UNDER, DECK = 14.0, 15.0          # the span's underside and the walk (tower deck top = truss deck top)
TOP = 18.5                        # top chord's top
R2 = {}


def r2(pid, **meta):
    def reg(fn):
        R2[pid] = dict(fn=fn, **meta)
        return fn
    return reg


def lines(p, x0, x1, caps=False):
    """The two lines riding the deck on the -z side (as the r1 bridge): 1.0 and 0.7 m bores on sleepers."""
    for z, r in ((-1.9, 0.5), (-0.7, 0.35)):
        tube(p, (x0, DECK + 0.25 + r, z), (x1, DECK + 0.25 + r, z), r, 8, 'trim', 'pipe', caps=(caps, caps))


# ---------------------------------------------------------------- tower (S)
@r2('pipe-bridge-tower', w=4, depth=6, h=16.4, truth='S', budget=(900, 300, 80), lods=[0, 1, 2], pal=PAL,
    box=(-2, 2, 0, 16.4, -3, 3), size='4 x 6, deck 15',
    recipe='mass Slate (legs, deck cap, braces), trim Rust (lines on the pipe strip, rails, ladder), plinth footings, glow two amber lamps under the cap',
    notes='Four 0.8 m legs at x +-1.5, z +-2.5 on concrete footings, X-braced on the +-x faces (thin, D), a deck cap 14 to 15 '
          '(walkable top 15, flush with the truss deck), rails on the +-z edges, a ladder on the -x face, the two lines across '
          'the cap (capped at both ends, so one tower serves both ends unturned). The span joins the +x face; the -x face takes a pipe-rack-3 feeder (deck 12) '
          'or lands on a pipe. Over a street only with the span: the towers stand 4 m or more off the street edges.')
def tower(lod):
    p = Piece('pipe-bridge-tower', 4, 16.4, 0, 'bridge', roof=True, depth=6)
    legs = [(sx * 1.5, sz * 2.5) for sx in (-1, 1) for sz in (-1, 1)]
    if lod == 2:
        for x, z in legs:
            box(p, x - 0.4, x + 0.4, 0, UNDER, z - 0.4, z + 0.4, 'mass', 'panel', faces='FKLR')
        box(p, -2, 2, UNDER, DECK, -3, 3, 'mass', 'plated', faces='FKTBLR')
        return p
    for x, z in legs:
        if lod == 0:
            cbox(p, x - 0.5, x + 0.5, 0, 0.6, z - 0.5, z + 0.5, 0.15, 'mass', 'plinth')
        box(p, x - 0.4, x + 0.4, 0.6 if lod == 0 else 0.0, UNDER, z - 0.4, z + 0.4, 'mass', 'panel', faces='FKLR')
    levels = (0.6, 5.0, 9.5, UNDER) if lod == 0 else (0.6, UNDER)
    for sx in (-1, 1):                                       # the +-x faces: struts and X braces across z
        x = sx * 1.5
        for i, (ya, yb) in enumerate(zip(levels, levels[1:])):
            if i > 0: box(p, x - 0.15, x + 0.15, ya - 0.15, ya + 0.15, -2.1, 2.1, 'mass', 'panel', faces='TBLR')
            beam(p, (x, ya + 0.2, -2.1), (x, yb - 0.2, 2.1), 0.28, 'mass', 'panel')
            if lod == 0: beam(p, (x, ya + 0.2, 2.1), (x, yb - 0.2, -2.1), 0.28, 'mass', 'panel')
    if lod == 0:                                             # the +-z faces: one diagonal a panel (2.2 m wide)
        for sz in (-1, 1):
            z = sz * 2.5
            for i, (ya, yb) in enumerate(zip(levels, levels[1:])):
                a, b = (-1.1, 1.1) if i % 2 == 0 else (1.1, -1.1)
                beam(p, (a, ya + 0.2, z), (b, yb - 0.2, z), 0.24, 'mass', 'panel')
    box(p, -2, 2, UNDER, DECK, -3, 3, 'mass', 'plated', faces='FKTBLR')          # the cap: the walk at 15
    if lod == 0:
        for sz in (-1, 1):                                   # rails along the +-z edges (posts at the ends and the middle)
            z = sz * 2.85
            beam(p, (-1.95, DECK + 1.0, z), (1.95, DECK + 1.0, z), 0.14, 'trim', 'trim')
            for x in (-1.9, 0.0, 1.9):
                beam(p, (x, DECK, z), (x, DECK + 1.0, z), 0.14, 'trim', 'trim')
        for z in (-0.3, 0.3):                                # ladder up the -x face, between the brace planes and the box
            beam(p, (-1.85, 0.6, z), (-1.85, DECK, z), 0.12, 'trim', 'trim')
        y = 1.0
        while y < DECK - 0.2:
            beam(p, (-1.85, y, -0.3), (-1.85, y, 0.3), 0.1, 'trim', 'trim'); y += 0.7
        for x in (-1.0, 1.0):                                # sleepers under the lines
            box(p, x - 0.2, x + 0.2, DECK, DECK + 0.25, -2.5, 0.0, 'mass', 'plinth', faces='FKTLR')
        lines(p, -2.0, 2.0, caps=True)
        for sz in (-1, 1):                                   # amber lamps under the cap, on the +-z faces
            z0, z1 = (2.85, 3.0) if sz > 0 else (-3.0, -2.85)
            box(p, -0.3, 0.3, UNDER - 0.45, UNDER, z0, z1, 'glow', 'glow', faces='FKLRB')
    else:
        box(p, -2, 2, DECK, DECK + 1.0, -2.4, -0.35, 'trim', 'pipe', faces='FKTLR')
    return p


# ---------------------------------------------------------------- truss module (D)
@r2('pipe-bridge-truss-8', w=8, depth=6, h=TOP, truth='D', budget=(700, 200, 60), lods=[0, 1, 2], pal=PAL,
    box=(-4, 4, 0, TOP, -3, 3), size='8 x 6, under 14, deck 15, top 18.5',
    recipe='mass Slate (deck, girders), trim Rust (chords, posts, diagonals, lines, handrail), glow amber lamps on the bottom chords',
    notes='One 8 m bay of the span. Girders hang 14.0 to 14.4 (nothing lower: 14 m clear), the deck plate 14.4 to 15.0 '
          '(top 15, flush with the tower caps), Warren sides at z +-2.7 (bottom chord 15 to 15.5, top chord 18 to 18.5, '
          'a post at x 0, half posts at the ends that join with the next module), a top strut and X bracing, the two lines '
          'on the -z side, a walk with a handrail on +z. D: view only, no voxels, no walk; tied to both towers.')
def truss(lod):
    p = Piece('pipe-bridge-truss-8', 8, TOP, 0, 'bridge', roof=True, depth=6)
    C = 2.7
    if lod == 2:
        box(p, -4, 4, UNDER, DECK, -3, 3, 'mass', 'plated', faces='FKTBLR')
        for sz in (-1, 1):
            box(p, -4, 4, DECK, TOP, sz * C - 0.1, sz * C + 0.1, 'trim', 'trim', faces='FKTLR')
        return p
    if lod == 0:
        for x0, x1 in ((-4.0, -3.8), (-0.2, 0.2), (3.8, 4.0)):             # cross girders: the 14 m underside
            box(p, x0, x1, UNDER, 14.4, -2.9, 2.9, 'mass', 'panel', faces='FKBLR')
        box(p, -4, 4, 14.4, DECK, -3, 3, 'mass', 'plated', faces='FKTBLR')
    else:
        box(p, -4, 4, UNDER, DECK, -3, 3, 'mass', 'plated', faces='FKTBLR')
    for sz in (-1, 1):
        z0, z1 = sz * C - 0.2, sz * C + 0.2
        box(p, -4, 4, DECK, 15.5, z0, z1, 'trim', 'trim', faces='FKTLR')       # bottom chord
        box(p, -4, 4, 18.0, TOP, z0, z1, 'trim', 'trim', faces='FKTBLR')       # top chord
        posts = ((-4.0, -3.8), (-0.2, 0.2), (3.8, 4.0)) if lod == 0 else ((-0.2, 0.2),)
        for x0, x1 in posts:
            box(p, x0, x1, 15.5, 18.0, z0, z1, 'trim', 'trim', faces='FKLR')
        zc = sz * C
        beam(p, (-3.7, 15.6, zc), (-0.3, 17.9, zc), 0.3, 'trim', 'trim')        # the Warren V
        beam(p, (0.3, 17.9, zc), (3.7, 15.6, zc), 0.3, 'trim', 'trim')
    if lod == 0:
        box(p, -0.2, 0.2, 18.05, 18.4, -C + 0.2, C - 0.2, 'trim', 'trim', faces='TBLR')       # top strut
        beam(p, (-3.7, 18.2, -C + 0.25), (-0.3, 18.2, C - 0.25), 0.2, 'trim', 'trim')         # top X bracing
        beam(p, (0.3, 18.2, C - 0.25), (3.7, 18.2, -C + 0.25), 0.2, 'trim', 'trim')
        for x in (-2.0, 2.0):
            box(p, x - 0.2, x + 0.2, DECK, DECK + 0.25, -2.4, 0.0, 'mass', 'plinth', faces='FKTLR')
        lines(p, -4.0, 4.0)
        beam(p, (-4.0, DECK + 1.1, C - 0.3), (4.0, DECK + 1.1, C - 0.3), 0.14, 'trim', 'trim')   # walk handrail
        for sz in (-1, 1):                                                     # lamps on the outer chord faces
            z0, z1 = (C + 0.2, 3.0) if sz > 0 else (-3.0, -C - 0.2)
            box(p, -0.3, 0.3, 15.05, 15.4, z0, z1, 'glow', 'glow', faces=('F' if sz > 0 else 'K') + 'LRTB')
    else:
        box(p, -4, 4, DECK, DECK + 1.0, -2.4, -0.35, 'trim', 'pipe', faces='FKTLR')
    return p


ASSEMBLY = {
    'pipe-bridge-long': {
        'asset': 'ASSET-095', 'kind': 'pipes', 'truth': 'S towers, D span', 'round': 'r2', 'status': 'review', 'assembly': True,
        'frame': 'free-standing: +x along the span, +y up, +z across; origin at the span centre on y 0',
        'spans': {
            '32': {'clear': 32, 'length': 40, 'parts': [{'id': 'pipe-bridge-tower', 'x': -18}] +
                   [{'id': 'pipe-bridge-truss-8', 'x': -12 + 8 * k} for k in range(4)] + [{'id': 'pipe-bridge-tower', 'x': 18}]},
            '40': {'clear': 40, 'length': 48, 'parts': [{'id': 'pipe-bridge-tower', 'x': -22}] +
                   [{'id': 'pipe-bridge-truss-8', 'x': -16 + 8 * k} for k in range(5)] + [{'id': 'pipe-bridge-tower', 'x': 22}]},
        },
        'notes': 'A 32 or 40 m clear span (4 or 5 truss modules) between two towers; every part at y 0, rotated as one. '
                 'Underside 14 m over the street and pavements, the walk 15 on the towers. The span is D and hides when '
                 'either tower\'s holder chunk falls (slice E section 1). For a 36 m street gap use 40 and set the towers 2 m further out.',
    },
}


def build(pid, lod):
    if pid in R2: return R2[pid]['fn'](lod)
    return B.PIECES[pid][0](lod)


EXTRA = {'pipe-rack-3': {'pal': PAL}, 'giant-pipe': {'pal': (RUST, OCHRE, AMBER, GLASS)}, 'pipe-cradle': {'pal': (STONE, SLATE, AMBER, GLASS)}}


def scene(S):
    """C1 in small: a 24 m street running along z, the 32 m bridge across it, a rack feeder on the -x side, the mech on
    the street heading -z toward the span, a person by the +x tower."""
    S.cube(-70, 70, -0.05, 0.0, -60, 110, '#23263a' if S.dark else '#6b7083')
    S.cube(-12, 12, -0.04, 0.01, -60, 110, '#2b2f45' if S.dark else '#555a6c')    # the street (24 m)
    for x in (-12.2, 11.8):
        S.cube(x, x + 0.4, 0.0, 0.2, -60, 110, '#3a3f57' if S.dark else '#8d92a3')  # kerbs
    for part in ASSEMBLY['pipe-bridge-long']['spans']['32']['parts']:
        S.put(part['id'], 0, part['x'], 0, 0)
    for x in (-24.0, -32.0, -40.0):
        S.put('pipe-rack-3', 0, x, 0, 0)
    S.cube(-58, -44, 0, 24, -14, 14, '#1b2236' if S.dark else '#3b4f7a')           # a hall the feeder leaves
    S.mech(4, 40, face=-1)
    S.person(21, 4); S.person(-17, 30)
    return {'game': ((4, 6.0, 40), 0), '34': ((0, 9, 0), 78, 38, 24)}


def check_box(p, bx):
    x0, x1, y0, y1, z0, z1 = bx
    for f in p.faces:
        for x, y, z in f['pts']:
            if not (x0 - 1e-4 <= x <= x1 + 1e-4 and y0 - 1e-4 <= y <= y1 + 1e-4 and z0 - 1e-4 <= z <= z1 + 1e-4):
                return ['vertex %s outside box %s' % (tuple(round(c, 3) for c in (x, y, z)), bx)]
    return []


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-095', 'r2', 'meshes')
    table = json.load(open(TABLE))
    errors = []
    K.clear_scene()
    for pid, m in R2.items():
        row = {'asset': 'ASSET-095', 'kind': 'pipes', 'truth': m['truth'], 'w': m['w'], 'depth': m['depth'], 'h': m['h'],
               'frame': 'free-standing: +x along, +y up, +z across; origin at the footprint centre on y 0',
               'atlas': 'foundry-kit-f-trim.jpg', 'dir': 'FoundryKit/Pipes', 'round': 'r2', 'status': 'review'}
        files = []
        for lod in m['lods']:
            B._G[0] = 0
            p = m['fn'](lod)
            errs = check_box(p, m['box'])
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            ys = [v[1] for f in p.faces for v in f['pts']]
            if pid == 'pipe-bridge-truss-8' and min(ys) < UNDER - 1e-4:
                errors.append('%s lod%d: a vertex at y %.3f, under the 14 m underside' % (pid, lod, min(ys)))
            if pid == 'pipe-bridge-tower':
                tops = [f for f in p.faces if f['role'] == 'mass' and all(abs(v[1] - DECK) < 1e-6 for v in f['pts']) and K.newell(f['pts'])[1] > 0.9]
                if not tops: errors.append('%s lod%d: no deck top at %g' % (pid, lod, DECK))
            name = 'kit-f-%s-lod%d' % (pid, lod)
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
            files.append(os.path.relpath(path, K.REPO))
            if pid == 'pipe-bridge-tower' and lod == 0:
                mn = [min(v[i] for f in p.faces for v in f['pts']) for i in range(3)]
                mx = [max(v[i] for f in p.faces for v in f['pts'] if v[1] <= DECK + 1e-4) for i in range(3)]
        row['files'] = files
        for k in ('recipe', 'notes'):
            row[k] = m[k]
        if m['truth'] == 'S':
            lo, hi = (-2, 0, -3), (2, 15, 3)
            shapes = [('box', x0, x0 + 1, 0, UNDER, z0, z0 + 1) for x0 in (-2, 1) for z0 in (-3, 2)] + [('box', -2, 2, UNDER, DECK, -3, 3)]
            size, layers = B.voxelise(shapes, lo, hi)
            n = sum(r.count('#') for rows in layers.values() for r in rows)
            if n == 0: errors.append('%s: no voxels' % pid)
            for i in range(3):          # the S mesh at or under the deck stays inside its voxel box (within 1 m)
                if lo[i] - mn[i] > 1.0 or mx[i] - hi[i] > 1.0:
                    errors.append('%s: voxels do not cover the mesh on axis %d' % (pid, i))
            row['voxels'] = {'origin': list(lo), 'size': list(size), 'cells': n,
                             'layers_note': 'layers[y] = rows over z (from origin z), chars over x (from origin x); # solid',
                             'layers': layers}
            row['walkable'] = B.walk_tops(size, layers, lo)
            if [w['y'] for w in row['walkable']] != [DECK]: errors.append('%s: walk tops %s, want one at %g' % (pid, row['walkable'], DECK))
        table[pid] = row
        print('%-20s %s tri %4s / %4s / %4s  %s' % (pid, m['truth'], row.get('tri0'), row.get('tri1'), row.get('tri2'), m['size']))
    table.update(ASSEMBLY)
    json.dump(table, open(TABLE, 'w'), indent=1, sort_keys=False)
    print('wrote', os.path.relpath(TABLE, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
