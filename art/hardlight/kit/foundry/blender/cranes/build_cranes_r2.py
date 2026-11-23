"""Build the ASSET-097 r2 pieces (the plate store gantry fitted to s12's boxes, its bridge parked) in Blender, headless.

  blender -b -P art/hardlight/kit/foundry/blender/cranes/build_cranes_r2.py [-- --out DIR]

Ask: design/plans/2026-11-22-foundry-industry-e.md section 5 (art-director r2 asks) and section 2 row K1: a replace-mode
skin over the voxels Gen already writes at Stop 5 (no Gen change), the bridge parked at the north end, the hook held at
12 m or more.

  yard-gantry-parked         S  the runway skin fitted to FoundryGen's boxes: four 2 x 2 legs to 12 (DistrictProfile
                                GantryLegs, GantryLeg 2) and the full 30 x 40 deck slab 12 to 14 (GantryDeckT 2, deck top
                                DeckY 14). Unlike r1's ring (runways and end girders only), the slab is closed: Gen writes
                                it solid, so the skin shows it solid (a grated infill on cross beams between the runways).
                                No knee braces or festoon under 12 (K10: the plaza stays clear to 12 m).
  yard-gantry-bridge-parked  D  r1's bridge with the trolley centred and the hook beam hoisted between the girders (its
                                lowest point 0.1 m over the rails, world 14.3), parked against the north end stops.

Frame (cranes_common, metr0niks-blender section 2): metres, +X = world +x, +Z = world +z, +Y up, origin at the footprint
centre on y = 0; the bridge's origin is on the rails' top at x 0 (mount in the table). Roles in COLOR_0, F atlas strips
only, no new strip, hard normals, no material. Three authored LODs. Reuses cranes_common and build_cranes.py (imported;
both unchanged). Deterministic: no random.

Exits 1 on a vertex outside its box, a GLB without COLOR_0, TEXCOORD_0 or NORMAL, a GLB triangle count that differs from
the built one, a count over budget, voxels that differ from the boxes FoundryGen writes, a skin vertex under 12 over the
plaza (outside the leg cells), a bridge vertex under the deck top or its end trucks past the north stops.

Writes art/drafts/ASSET-097/r2/meshes/kit-f-<id>-lod<n>.glb and the r2 rows of cranes-pieces.json (round r2, review).
"""
import json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from cranes_common import (K, Piece, bx, railing, ladder, hook, lamp, check_box, hazard_side, hz_box, cbox, beam)
import build_cranes as B

TABLE = os.path.join(HERE, 'cranes-pieces.json')
SHEET = 'cranes-r2-sheet.png'
TITLE = 'ASSET-097 r2: plate store gantry fitted to s12, bridge parked (Blender, review)'
RUST = ('#a8674a', '#d6a75c', '#ffa940', '#3e4258')
# FoundryGen's plate store crane (unity/Assets/Hardlight/Gen/DistrictProfile.cs, Foundry profile; FoundryGen.cs Convoy fixtures)
GEN = {'legs': [[246, 285], [274, 285], [246, 323], [274, 323]], 'leg': 2, 'deck_t': 2, 'deck_y': 14}
CX, CZ = 261, 305                     # the gantry's centre (the legs' outer box 246-276 x 285-325)
DECK, UNDER = 14.0, 12.0
PARK_Z, RAIL_Y, STOP_Z = 16.6, 14.2, 19.1   # the bridge's parked z, its origin (rail top), the north stops' inner face
R2 = {}


def r2(pid, **meta):
    def reg(fn):
        R2[pid] = dict(fn=fn, **meta)
        return fn
    return reg


def gen_boxes():
    """The voxel boxes FoundryGen writes for the gantry, in the piece frame: [x0, y0, z0, x1, y1, z1]."""
    l, t, y = GEN['leg'], GEN['deck_t'], GEN['deck_y']
    out = [[a - CX, 0, b - CZ, a + l - CX, y - t, b + l - CZ] for a, b in GEN['legs']]
    xs = [a for a, _ in GEN['legs']]; zs = [b for _, b in GEN['legs']]
    out.append([min(xs) - CX, y - t, min(zs) - CZ, max(xs) + l - CX, y, max(zs) + l - CZ])
    return out


LEGS = [(-14, -19), (14, -19), (-14, 19), (14, 19)]


@r2('yard-gantry-parked', budget=(2000, 700, 200), box=((-15, 0, -20), (15, 15.2, 20)), lods=[0, 1, 2], pal=RUST, truth='S',
    size='30 x 40, legs to 12, deck 12-14 solid',
    meta=dict(truth='S', recipe='Runway: Rust mass (legs, runway and end girders, cross beams), Ochre trim (deck top on the roof strip, rails, stops, railings, ladder, hazard), plinth concrete at the feet, glass gunmetal (girder and infill undersides), kit amber glow (floods on the runways\' inner faces)',
              voxels=gen_boxes(),
              walkable=[{'rect': [-15, -20, 15, 20], 'y': 14, 'note': 'the whole deck (rails 0.2 proud on the runway centrelines, end stops and railings are D)'}],
              world={'stop': 5, 'centre': [CX, CZ], 'legs': GEN['legs'], 'leg': GEN['leg'], 'deck_t': GEN['deck_t'], 'deck_y': GEN['deck_y'],
                     'note': 'skin over FoundryGen\'s own boxes (replace mode, no Gen change): legs 2 x 2 from those corners, y 0-12; deck x 246-276, z 285-325, y 12-14'},
              parent_of='yard-gantry-bridge-parked',
              notes='The r1 yard-gantry voxels are a ring; Gen writes a closed 30 x 40 slab, so this skin closes it: runways and end girders '
                    '12-14, a grated infill 13-14 on nine cross beams 12-13 between them. Nothing under 12 but the legs (K10).'))
def gantry(lod):
    p = B.P('yard-gantry-parked', ((-15, 0, -20), (15, 15.2, 20)))
    if lod == 2:
        for x, z in LEGS:
            bx(p, x - 0.8, x + 0.8, 0, UNDER, z - 0.8, z + 0.8, 'mass', 'plated', faces='FKLR')
        bx(p, -15, 15, UNDER, DECK, -20, 20, 'mass', 'plated', faces='FKLR', side={})
        p.face([(-15, UNDER, -20), (15, UNDER, -20), (15, UNDER, 20), (-15, UNDER, 20)], 'glass', 'panel', hint=(0, -1, 0))
        p.face([(-15, DECK, -20), (15, DECK, -20), (15, DECK, 20), (-15, DECK, 20)], 'trim', 'roof', hint=(0, 1, 0))
        return p
    c = 0.2 if lod == 0 else 0.0
    for x, z in LEGS:
        bx(p, x - 1, x + 1, 0, 0.8, z - 1, z + 1, 'mass', 'plinth', faces='FKLRT')
        if lod == 0:
            hz_box(p, x - 0.8, x + 0.8, 0.8, 2.4, z - 0.8, z + 0.8, 'FKLR', '', 'mass', 'plated', w=0.5)
            cbox(p, x - 0.8, x + 0.8, 2.4, UNDER, z - 0.8, z + 0.8, c, 'mass', 'plated', top=False)
        else:
            cbox(p, x - 0.8, x + 0.8, 0.8, UNDER, z - 0.8, z + 0.8, c, 'mass', 'plated', top=False)
    if lod == 1:
        bx(p, -15, 15, UNDER, DECK, -20, 20, 'mass', 'plated', faces='FKLR')
        p.face([(-15, UNDER, -20), (15, UNDER, -20), (15, UNDER, 20), (-15, UNDER, 20)], 'glass', 'panel', hint=(0, -1, 0))
    else:
        for x in (-14, 14):                                                       # runways: outer and inner faces, underside
            out = 'R' if x > 0 else 'L'; inn = 'L' if x > 0 else 'R'
            bx(p, x - 1, x + 1, UNDER, DECK, -20, 20, 'mass', 'plated', faces=out + 'FK')
            bx(p, x - 1, x + 1, UNDER, 13.0, -18, 18, 'mass', 'plated', faces=inn)
            p.face([(x - 1, UNDER, -20), (x + 1, UNDER, -20), (x + 1, UNDER, 20), (x - 1, UNDER, 20)], 'glass', 'panel', hint=(0, -1, 0))
            xi = x - 1.0 if x > 0 else x + 1.0; sg = -1 if x > 0 else 1
            for z in (-9.0, 0.0, 9.0):                                              # floods on the inner faces, over the plaza at 12.2
                p.face([(xi + sg * 0.05, 12.2, z - 0.7), (xi + sg * 0.05, 12.2, z + 0.7), (xi + sg * 0.05, 12.8, z + 0.7), (xi + sg * 0.05, 12.8, z - 0.7)],
                       'glow', 'glow', hint=(sg, 0, 0))
        for z in (-19, 19):                                                       # end girders: hazard band out, plain in
            out = 'F' if z > 0 else 'K'; inn = 'K' if z > 0 else 'F'
            hz_box(p, -13, 13, 12.5, 13.1, z - 1, z + 1, out, '', 'mass', 'plated', w=1.0)
            bx(p, -13, 13, UNDER, 12.5, z - 1, z + 1, 'mass', 'plated', faces=out)
            bx(p, -13, 13, 13.1, DECK, z - 1, z + 1, 'mass', 'plated', faces=out)
            bx(p, -13, 13, UNDER, 13.0, z - 1, z + 1, 'mass', 'plated', faces=inn + 'B', side={'B': ('glass', 'panel')})
        for k in range(9):                                                        # cross beams under the infill
            z = -16.0 + 4.0 * k
            bx(p, -13, 13, UNDER, 13.0, z - 0.3, z + 0.3, 'mass', 'plated', faces='FKB')
        p.face([(-13, 13.0, -18), (13, 13.0, -18), (13, 13.0, 18), (-13, 13.0, 18)], 'glass', 'panel', hint=(0, -1, 0))   # grated infill
    p.face([(-15, DECK, -20), (15, DECK, -20), (15, DECK, 20), (-15, DECK, 20)], 'trim', 'roof', hint=(0, 1, 0))
    for x in (-14, 14):
        bx(p, x - 0.2, x + 0.2, DECK, RAIL_Y, -20, 20, 'trim', 'trim', faces='LRT' + ('FK' if lod == 0 else ''))   # crane rails
        for z in (-19.4, 19.4):
            bx(p, x - 0.5, x + 0.5, DECK, 14.8, z - 0.3, z + 0.3, 'trim', 'trim', faces='FKLRT')                    # end stops
    if lod == 0:
        ladder(p, 14.0, -18.12, 0.8, UNDER, along='x')                                                           # up the leg's inner face to a hatch
        railing(p, [(14.9, -19.9), (14.9, 19.9)], DECK, spacing=4.0)
        railing(p, [(-14.9, -19.9), (-14.9, 19.9)], DECK, spacing=4.0)
        for x in (-14, 14):
            lamp(p, x, DECK + 0.95, -19.75, face='K', s=0.5)                                                         # deck-edge lamps, south end
    return p


@r2('yard-gantry-bridge-parked', budget=(1000, 300, 100), box=((-15, 0.0, -2.6), (15, 4.8, 2.6)), lods=[0, 1, 2], pal=RUST, truth='D',
    size='30 x 5.2, on the rails, hook hoisted',
    meta=dict(truth='D', mount={'parent': 'yard-gantry-parked', 'at': [0, RAIL_Y, PARK_Z], 'parked': True,
                                'note': 'origin on the crane rails\' top at x 0, parked at z 16.6 (end trucks to z 19.0, the north stops\' inner face 19.1)'},
              recipe='Bridge: Rust mass (girders), Ochre trim (end trucks, trolley, hook beam, hazard), glass gunmetal (wheels, ropes), kit amber glow',
              voxels=[], walkable=[],
              notes='Parked: trolley centred (x 0), hook beam hoisted into the slot between the girders, its hooks\' lowest point 0.1 m '
                    'over the rails (world 14.3, over the 14 m deck: nothing under 12). D: hides when its holder chunk falls.'))
def bridge(lod):
    p = B.P('yard-gantry-bridge-parked', ((-15, 0.0, -2.6), (15, 4.8, 2.6)))
    tx = 0.0
    if lod == 2:
        for x in (-14, 14):
            bx(p, x - 0.9, x + 0.9, 0.0, 1.4, -2.4, 2.4, 'trim', 'plated', faces='FKLRT')
        bx(p, -13.1, 13.1, 0.4, 2.8, -1.9, 1.9, 'mass', 'plated', faces='FKBTLR')
        bx(p, tx - 1.6, tx + 1.6, 2.8, 4.4, -2.0, 2.0, 'trim', 'plated', faces='FKLRT')
        return p
    for x in (-14, 14):
        if lod == 0:
            hz_box(p, x - 0.9, x + 0.9, 0.3, 1.6, -2.4, 2.4, 'FK', 'LRTB', 'trim', 'plated', w=0.45)
        else:
            bx(p, x - 0.9, x + 0.9, 0.3, 1.6, -2.4, 2.4, 'trim', 'plated', faces='FKLRT')
        bx(p, x - 0.4, x + 0.4, 0.0, 0.3, -1.8, 1.8, 'glass', 'panel', faces='FKLR')
    zs = ((-1.9, -0.7), (0.7, 1.9)) if lod == 0 else ((-1.9, 1.9),)
    for z0, z1 in zs:
        bx(p, -13.1, 13.1, 0.6, 2.8, z0, z1, 'mass', 'plated', faces='FKBLR')
        p.face([(-13.1, 2.8, z0), (13.1, 2.8, z0), (13.1, 2.8, z1), (-13.1, 2.8, z1)], 'trim', 'roof', hint=(0, 1, 0))
    bx(p, tx - 1.6, tx + 1.6, 2.8, 4.4, -2.0, 2.0, 'trim', 'plated', faces='FKLRT')
    if lod == 0:
        bx(p, tx - 1.0, tx + 0.6, 4.4, 4.8, -1.2, 0.8, 'mass', 'plated', faces='FKLRT')
        lamp(p, -6.0, 0.45, 0.0, face='B', s=0.6)
        lamp(p, 6.0, 0.45, 0.0, face='B', s=0.6)
        for x, z in ((-0.35, -0.3), (0.35, -0.3), (-0.35, 0.3), (0.35, 0.3)):
            beam(p, (tx + x, 2.8, z), (tx + x, 1.7, z), 0.16, 'glass', 'panel')                    # short ropes: hoisted
    bx(p, tx - 0.7, tx + 0.7, 1.0, 1.7, -0.5, 0.5, 'trim', 'plated', faces='FKLRTB')                   # hook block in the slot
    bx(p, tx - 3.0, tx + 3.0, 0.6, 1.0, -0.4, 0.4, 'trim', 'trim', faces='KLRTB')                      # hook beam
    if lod == 0:
        hazard_side(p, tx - 3.0, tx + 3.0, 0.6, 1.0, -0.4, 0.4, 'F', w=0.5)
        for s in (-1, 1):
            hook(p, tx + 2.6 * s, 0.6, 0.0, opens=-s, seg=3, shank=0.1, r=0.3, t=0.25)
    else:
        bx(p, tx - 3.0, tx + 3.0, 0.6, 1.0, -0.4, 0.4, 'trim', 'trim', faces='F')
    return p


def build(pid, lod):
    if pid in R2: return R2[pid]['fn'](lod)
    return B.PIECES[pid][0](lod)


def scene(S):
    """Stop 5: the plaza under the gantry, the Convoy truck parked under the deck, the mech coming in from the south."""
    S.cube(-60, 60, -0.05, 0.0, -80, 50, '#23263a' if S.dark else '#6b7083')
    S.cube(-32, 32, -0.04, 0.01, -20, 20, '#2b2f45' if S.dark else '#555a6c')     # the plaza
    S.cube(-40, 40, -0.04, 0.01, 22, 46, '#2b2f45' if S.dark else '#555a6c')      # the north street (24 m)
    S.put('yard-gantry-parked', 0, 0, 0, 0)
    S.put('yard-gantry-bridge-parked', 0, 0, RAIL_Y, PARK_Z)
    S.cube(-1.6, 1.6, 0.4, 3.6, -6, 3, '#8d7f6a' if S.dark else '#c9b58a')           # the truck: box, cab, cyan lamp
    S.cube(-1.5, 1.5, 0.4, 3.2, 3.2, 6.0, '#5a5f73' if S.dark else '#7a8094')
    S.cube(-0.3, 0.3, 3.2, 3.6, 4.5, 5.1, '#5ef0ff')
    for z in (-14, -10):                                                            # plate stacks on the plaza
        S.cube(-10, -4, 0, 1.2, z - 1.5, z + 1.5, '#4a4f63' if S.dark else '#8a8f9f')
    S.mech(8, -40, face=1)
    S.person(4, -12)
    return {'game': ((8, 6.0, -40), 180), '34': ((0, 8, 0), 80, 40, 25)}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out = os.path.abspath(argv[argv.index('--out') + 1]) if '--out' in argv else os.path.join(K.REPO, 'art', 'drafts', 'ASSET-097', 'r2', 'meshes')
    table = json.load(open(TABLE))
    errors = []
    K.clear_scene()
    for pid, m in R2.items():
        budget = m['budget']
        row = {'kind': 'crane', 'set': 'f', 'asset': 'ASSET-097', 'dir': 'FoundryKit/Cranes', 'pending_id': True, 'round': 'r2', 'status': 'review'}
        files = []
        for lod in m['lods']:
            p = m['fn'](lod)
            errs = check_box(p, m['box'])
            if errs: errors.append('%s lod%d: %s' % (pid, lod, errs))
            pts = [v for f in p.faces for v in f['pts']]
            if pid == 'yard-gantry-parked':
                for x, y, z in pts:      # under 12 only inside a leg cell
                    if y < UNDER - 1e-4 and not any(a[0] - 1e-4 <= x <= a[3] + 1e-4 and a[2] - 1e-4 <= z <= a[5] + 1e-4 for a in gen_boxes()[:4]):
                        errors.append('%s lod%d: vertex %s under 12 outside the leg cells' % (pid, lod, (x, y, z))); break
            else:
                lo = RAIL_Y + min(v[1] for v in pts)
                if lo < DECK - 1e-4: errors.append('%s lod%d: lowest point world %.2f, under the deck top %g' % (pid, lod, lo, DECK))
                tz = max(v[2] for v in pts if abs(v[0]) > 13.1 + 1e-4) + PARK_Z
                if tz > STOP_Z + 1e-4: errors.append('%s lod%d: end trucks reach z %.2f, past the stops at %g' % (pid, lod, tz, STOP_Z))
                if PARK_Z + m['box'][1][2] > 20 + 1e-4: errors.append('%s: parked past the runway end' % pid)
            name = 'kit-f-%s-lod%d' % (pid, lod)
            ob = p.to_object(name)
            path = os.path.join(out, name + '.glb')
            K.export_glb(ob, path)
            st = K.glb_stats(path)
            for a in ('COLOR_0', 'TEXCOORD_0', 'NORMAL'):
                if a not in st['attrs']: errors.append('%s lod%d: no %s' % (pid, lod, a))
            if st['tris'] != p.tris(): errors.append('%s lod%d: GLB %d tris, built %d' % (pid, lod, st['tris'], p.tris()))
            if st['tris'] > budget[lod]: errors.append('%s lod%d: %d tris over %d' % (pid, lod, st['tris'], budget[lod]))
            row['tri%d' % lod] = st['tris']; row['budget%d' % lod] = budget[lod]
            row['bounds%d' % lod] = [[round(c, 3) for c in st['min']], [round(c, 3) for c in st['max']]]
            files.append(os.path.relpath(path, K.REPO))
            for ob in list(K.bpy.data.objects): K.bpy.data.objects.remove(ob, do_unlink=True)
        if pid == 'yard-gantry-parked' and m['meta']['voxels'] != gen_boxes():
            errors.append('%s: voxels differ from FoundryGen\'s boxes' % pid)
        (x0, y0, z0), (x1, y1, z1) = m['box']
        row.update({'w': x1 - x0, 'h': y1 - y0, 'depth': z1 - z0, 'box': [list(m['box'][0]), list(m['box'][1])], 'budget': list(budget),
                    'pivot': 'footprint centre on y 0' if 'mount' not in m['meta'] else 'see mount', 'files': files})
        row.update(m['meta'])
        table[pid] = row
        print('%-26s tri %5d / %4d / %3d   %s' % (pid, row['tri0'], row['tri1'], row['tri2'], m['size']))
    with open(TABLE, 'w') as f:
        json.dump(table, f, indent=1, sort_keys=True); f.write('\n')
    print('wrote', os.path.relpath(TABLE, K.REPO))
    for e in errors: print('ERROR', e)
    if errors: sys.exit(1)


if __name__ == '__main__':
    main()
