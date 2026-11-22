"""ASSET-102: kr0's district kitbash, re-signed and recoloured for Metr0niks (headless Blender 5.3).

    blender -b art/hardlight/kit/kitbash/blend/<pack>.blend --python art/hardlight/kit/kitbash/blender/resign.py -- [--mark DIR]

kr0 (2026-11-22, project thread): "the pieces were inspired by bigmediumsmall but are originals. we do need to change the signage. use
them and update them as required." and "make edits directly in blender as you need." The handoff's source blends are copied unchanged
into art/hardlight/kit/kitbash/blend/ (this script never saves them); everything this script changes is listed here and in the spec
(art/specs/ASSET-102-undercity-kitbash-import.md). One run per blend; same blend, same bytes out (no random).

What a run does, in order:
  1. Drops the UCX_ collision hulls (our collision truth is the voxel grid, TDD-D52).
  2. Renames every object whose name carries a BigMediumSmall sign word (RENAME, then WORDS); no exported name keeps one.
  3. Signage (SIGNS): on each listed piece, the lettering and emblem geometry goes (connected islands of the listed materials that are
     small against the sign face, inside the listed region), and our sign face goes on the same plane: an optional dark backing plate,
     a word from the Undercity sign list in the shop's colour role (ASSET-101 r2, kr0 2026-11-22: real English and traditional Chinese
     words; unity/Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json, baked by sign_font.py: the same outlines the game draws)
     and an optional pictogram (wrench, bowl, chip, eye, cog, the bar mug) as thin tubes. Chinese runs top to bottom on a tall face,
     English (or Chinese) across a wide one, Chinese over English on a squarish one; the State boards keep their pictogram and no words
     (the list has no State slogans). The words are flat faces added after the coplanar merge and the decimation, so neither touches
     them. No BigMediumSmall word remains; "kr0" (pink, slashed 0) only on the crew board.
  4. The three pieces built to match a reference render (pack_01 hero megablock, pack_02 Mega_01 and Mega_02, cyberpunk_tower): our
     signage plus a changed sign layout and roof dressing (REFS).
  5. Coplanar faces merge (limited dissolve, 1 degree, by material): same shapes, fewer triangles (the web budget).
  6. Colour: each face takes our palette by its kit material (SWATCH), written as a linear COLOR_0 per corner, and the ~40 kit materials
     collapse to three: KB_Lit, KB_Glow (neon, lit windows), KB_Glass. Unity maps them onto HlInkLit (vertex colour; glow from vertex).
  7. Exports the pack GLB to unity/Assets/Hardlight/Art/Kitbash/<pack>/<pack>.glb (normals and COLOR_0, no UVs) and, from the packs
     that hold them, the Undercity kit meshes (KIT) to unity/Assets/Hardlight/Art/Meshes/UndercityKit/uc-kit-<Shape>-<n>.glb: one
     mesh each, centred on its box, +Z out of the wall (Blender -Y), one material, glow faces as dark tubes, at most KIT_TRIS triangles
     (counters 300, roof clutter 600: measured at the play camera, see the spec).
  8. Writes art/hardlight/kit/kitbash/report/<pack>.json: triangles before and after per piece, renames, signs replaced, REFS changes,
     and lettering_left: the same sign rules run again on each edited piece (the lettering they still find; HardlightKitbashTests pins 0).
"""
import bpy, bmesh, sys, os, json, math, re, hashlib
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
BLEND_DIR = os.path.join(REPO, 'art', 'hardlight', 'kit', 'kitbash', 'blend')
OUT_DIR = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Kitbash')
KIT_DIR = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Art', 'Meshes', 'UndercityKit')
REPORT_DIR = os.path.join(REPO, 'art', 'hardlight', 'kit', 'kitbash', 'report')
SIGN = json.load(open(os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Runtime', 'Resources', 'Undercity', 'sign-words.json'), encoding='utf-8'))
GLYPH = {g['c']: g for g in SIGN['glyphs']}
KINDS_OF = {'food': ['food', 'market'], 'repair': ['repair', 'clinic'], 'salvage': ['repair', 'pawn'], 'bar': ['bar', 'hotel'], 'barwhite': ['bar', 'hotel'],
            'crew': ['crew'], 'warm': ['food', 'hotel'], 'sodium': ['market']}
PENDING = {}    # mesh name -> [(verts, tris, material name)]: the words, added after dissolve and decimate

# ---- names

WORDS = ['UTGL', 'JTGL', 'IMPLANT', '22 STAR', 'MARKET 24', 'TEK', 'S1B', 'XEKDO', 'BSTN', 'LPSN', 'ONNEET', 'DWNTN', 'MOMETRO', 'BURNER', 'MARTINI']
SUBST = [('UTGL', 'Stack'), ('JTGL', 'Stack'), ('IMPLANT', 'Clinic'), ('22_STAR', 'Bar'), ('MARKET_24', 'Market'), ('TEK', 'Cog'), ('S1B', 'Square'),
         ('XEKDO', 'Beacon'), ('BSTN', 'Way'), ('LPSN', 'Sign'), ('ONNEET', 'Sign'), ('DWNTN', 'Sign'), ('MOMETRO', 'Sign'), ('BURNER', 'Sign'), ('Martini', 'Bar')]
RENAME = {
    'Hero_UTGL_Megablock': 'Hero_Stack_Megablock',
    'Sign_22_STAR_Vertical': 'Sign_Bar_Stack_Vertical', 'Sign_IMPLANT_Clinic': 'Sign_Repair_Clinic', 'Sign_MARKET_24_Horizontal': 'Sign_Food_Market_Wide',
    'Sign_Martini_Lounge': 'Sign_Bar_Lounge', 'Sign_S1B_Square': 'Sign_Salvage_Square', 'Sign_TEK_Circle': 'Sign_Repair_Cog', 'Sign_UTGL_Wide': 'Sign_Bar_Wide',
    'Drone_BSTN_Turnpike': 'Drone_Ad_Band_A', 'Drone_XEKDO_Beacon': 'Drone_Ad_Band_B',
}


def banned(name):
    u = re.sub(r'[\s_\-.]+', ' ', name.upper())
    for w in WORDS:
        if re.search(r'(^|[^A-Z0-9])' + re.escape(w) + r'($|[^A-Z0-9])', u): return w
    return None


def new_name(name):
    base, dot, suf = name.partition('.')
    n = RENAME.get(base)
    if n is None:
        n = base
        for a, b in SUBST: n = re.sub(r'(?<![A-Za-z0-9])' + a + r'(?![A-Za-z0-9])', b, n, flags=re.I)
        n = re.sub(r'UTGL', 'Stack', n)       # City_Dumpster_UTGLAlley
    return n + (('.' + suf) if dot else '')


def base_of(ob):
    """The pack piece a (master city) object is a copy of: its mesh name without _Mesh and a .NNN suffix."""
    m = ob.data.name.split('.')[0]
    return m[:-5] if m.endswith('_Mesh') else m

# ---- palette (sRGB hex; written linear). Roles: lit, glow, glass.

H = {'cream': 'efe6d2', 'food': 'ffb03a', 'repair': '38e1ff', 'salvage': 'b6f23a', 'bar': 'a46bff', 'barwhite': 'f2eeff', 'crew': 'ff4f9a', 'state': 'e0283c', 'warm': 'ffd08a', 'sodium': 'ff9a2e'}
SWATCH = {
    'Concrete_Main': ('lit', '6a6a80'), 'Concrete_Panel_Light': ('lit', '8d90a8'), 'Concrete_Curb': ('lit', '7a7f9c'), 'Concrete_Dark': ('lit', '3b4048'),
    'Asphalt_Road': ('lit', '2c2d42'), 'Asphalt_Crosswalk': ('lit', 'cfc4ad'), 'Steel_Dark': ('lit', '2c2d42'), 'Steel_Galvanized': ('lit', '8d90a8'),
    'Keg_Galvanized': ('lit', '8d90a8'), 'Cable_Rubber': ('lit', '15121e'), 'Trash_Bag_Black': ('lit', '1d1b2c'), 'Pipe_Rust': ('lit', '7a5a48'),
    'Fence_RustOrange': ('lit', '7a5a48'), 'Tokyo_Tank_Copper': ('lit', 'a8786f'), 'Valve_Brass': ('lit', 'c8a878'), 'Cardboard_Brown': ('lit', '8a6a58'),
    'Door_Tan': ('lit', '8a6a58'), 'HVAC_Tan': ('lit', 'c8a878'), 'HVAC_Beige': ('lit', 'cfc4ad'), 'WheelStop_Tan': ('lit', 'c8a878'), 'Tokyo_Wood_Warm': ('lit', '8a6a58'),
    'Olive_Ribbed': ('lit', '4f6a64'), 'Olive_Dark': ('lit', '3e5450'), 'Dumpster_Green': ('lit', '4f6a64'), 'Guardrail_Green': ('lit', '5f8c76'),
    'Tokyo_Awning_Green': ('lit', '5f8c76'), 'Hospital_Teal': ('lit', '4f6a64'), 'Hazard_Yellow': ('lit', 'c8a878'), 'Pipe_Yellow': ('lit', 'c8a878'),
    'Drum_OliveYellow': ('lit', 'c8a878'), 'Tokyo_Weathered_Yellow': ('lit', 'c8a878'), 'Hazard_Red': ('lit', 'a8786f'), 'Plastic_Orange': ('lit', 'b07a52'),
    'Cylinder_Orange': ('lit', 'b07a52'), 'Drum_HazardRed': ('lit', 'a8786f'), 'Drum_Crimson': ('lit', '8a4a50'), 'Safety_Orange': ('lit', 'b07a52'),
    'Plastic_Blue': ('lit', '6f7da0'), 'Trash_Bag_Blue': ('lit', '5f6688'), 'Cylinder_Blue': ('lit', '6f7da0'), 'Tokyo_Shop_Blue': ('lit', '6f7da0'),
    'Tokyo_Wing_Blue': ('lit', '6f7da0'), 'Drum_SlateGrey': ('lit', '5f6688'), 'Tokyo_Noren_Indigo': ('lit', '4b4e6c'), 'Tokyo_Corrugated_Grey': ('lit', '6a6a80'),
    'Guardrail_White': ('lit', 'cfc4ad'), 'Tokyo_Off_White': ('lit', 'cfc4ad'), 'State_Cream': ('lit', 'cfc4ad'), 'Dish_White': ('lit', 'cfc4ad'),
    'Tokyo_Shanty_Purple': ('lit', '9a8fb0'), 'Awning_Fabric': ('lit', '6f5a4a'), 'State_Gunmetal': ('lit', '3b4048'), 'State_GovRed': ('lit', 'e0283c'),
    'Glass_Blue_Tint': ('glass', '4b4e6c'), 'Glass_Dark': ('glass', '2c2d42'), 'Window_Glass': ('glass', '4b4e6c'),
    'Glass_Green_Glow': ('glow', H['warm']), 'Tokyo_Warm_Window': ('glow', H['warm']), 'Neon_Warm': ('glow', H['warm']),
    'Neon_Amber': ('glow', H['food']), 'Neon_Cyan': ('glow', H['repair']), 'Neon_Blue': ('glow', H['repair']), 'Neon_Lime': ('glow', H['salvage']),
    'Neon_Green': ('glow', H['salvage']), 'Neon_Purple': ('glow', H['bar']), 'Neon_White': ('glow', H['barwhite']),
    'Neon_Pink': ('glow', H['bar']),             # crew pink stays rare: only Krew pieces (Mat_Krew_BrandPink) keep it
    'Krew_BrandPink': ('glow', H['crew']), 'Neon_State_Red': ('glow', H['state']), 'Sodium_Orange': ('glow', H['sodium']),
    'Corp_Magenta': ('glow', H['bar']),          # the kit's Megacorp magenta e23dd0 is a proposal for kr0 (spec); our violet until then
}
DARK_TUBE = '3b4048'        # glow faces on the Undercity kit meshes (merged into the lit dressing mesh, so not light): an unlit tube


def lin(hexs):
    def c(v):
        v = v / 255.0
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return (c(int(hexs[0:2], 16)), c(int(hexs[2:4], 16)), c(int(hexs[4:6], 16)), 1.0)


def swatch(mat_name, unknown):
    m = (mat_name or '').split('.')[0]
    g = re.match(r'Mat_KB(Glow|Lit|Glass)_([0-9a-f]{6})$', m)
    if g: return (g.group(1).lower(), g.group(2))
    k = m[4:] if m.startswith('Mat_') else m
    if k in SWATCH: return SWATCH[k]
    unknown.add(m)
    return ('lit', '6a6a80')

# ---- our sign faces

PICTO = {   # polylines on a unit square, y up (ASSET-100 pictograms wrench, bowl, chip, eye, cog; the bar mug is ours: no stemmed glass)
    'wrench': [[(0.18, 0.18), (0.6, 0.6)], [(0.52, 0.72), (0.6, 0.9), (0.76, 0.92)], [(0.72, 0.52), (0.9, 0.6), (0.92, 0.76)], [(0.52, 0.72), (0.72, 0.52)]],
    'bowl': [[(0.08, 0.48), (0.92, 0.48)], [(0.08, 0.48), (0.18, 0.28), (0.34, 0.18), (0.66, 0.18), (0.82, 0.28), (0.92, 0.48)], [(0.38, 0.1), (0.62, 0.1)],
             [(0.56, 0.54), (0.84, 0.92)], [(0.66, 0.54), (0.94, 0.86)], [(0.3, 0.58), (0.3, 0.8)], [(0.42, 0.58), (0.42, 0.84)]],
    'chip': [[(0.28, 0.28), (0.72, 0.28), (0.72, 0.72), (0.28, 0.72), (0.28, 0.28)], [(0.42, 0.42), (0.58, 0.42), (0.58, 0.58), (0.42, 0.58), (0.42, 0.42)]]
            + [[(x, 0.72), (x, 0.88)] for x in (0.36, 0.5, 0.64)] + [[(x, 0.12), (x, 0.28)] for x in (0.36, 0.5, 0.64)]
            + [[(0.12, y), (0.28, y)] for y in (0.36, 0.5, 0.64)] + [[(0.72, y), (0.88, y)] for y in (0.36, 0.5, 0.64)],
    'eye': [[(0.04, 0.5), (0.28, 0.74), (0.72, 0.74), (0.96, 0.5), (0.72, 0.26), (0.28, 0.26), (0.04, 0.5)]]
           + [[(0.5 + 0.14 * math.cos(a * math.pi / 4), 0.5 + 0.14 * math.sin(a * math.pi / 4)), (0.5 + 0.14 * math.cos((a + 1) * math.pi / 4), 0.5 + 0.14 * math.sin((a + 1) * math.pi / 4))] for a in range(8)],
    'cog': [[(0.5 + 0.26 * math.cos(a * math.pi / 6), 0.5 + 0.26 * math.sin(a * math.pi / 6)), (0.5 + 0.26 * math.cos((a + 1) * math.pi / 6), 0.5 + 0.26 * math.sin((a + 1) * math.pi / 6))] for a in range(12)]
           + [[(0.5 + 0.3 * math.cos(a * math.pi / 4), 0.5 + 0.3 * math.sin(a * math.pi / 4)), (0.5 + 0.44 * math.cos(a * math.pi / 4), 0.5 + 0.44 * math.sin(a * math.pi / 4))] for a in range(8)]
           + [[(0.5, 0.5), (0.5, 0.5)]],
    'bar': [[(0.2, 0.86), (0.2, 0.12), (0.64, 0.12), (0.64, 0.86)], [(0.64, 0.66), (0.86, 0.66), (0.86, 0.3), (0.64, 0.3)], [(0.3, 0.86), (0.3, 0.86)], [(0.44, 0.92), (0.44, 0.92)], [(0.56, 0.86), (0.56, 0.86)]],
}

# A sign rule: mats = the materials its lettering and emblems are made of; rel = an island is lettering when its extent is under rel of
# the sign face's smaller side; region = (u0, v0, u1, v1) of the face (0..1, u to the viewer's right, v up) the rule may touch; role, picto,
# glyphs (count, or None for as many as fit), plate (a dark backing behind the new face), vertical (None = by aspect). A piece may list
# several rules (one face each). 'keep' True = only the deletion, no face.
SIGNS = {
    # pack_05 (14 of 20 signs carried letters, BMS words or a script)
    'Sign_22_STAR_Vertical': [dict(mats=['Glass_Blue_Tint', 'Neon_Blue'], rel=1.01, region=(0, 0.3, 1, 1), role='bar', picto='bar', plate=False)],
    'Sign_IMPLANT_Clinic': [dict(mats=['Neon_White'], rel=99, region=(0, 0, 1, 0.3), role='repair', picto='chip', plate=True, gap=9)],
    'Sign_MARKET_24_Horizontal': [dict(mats=['Neon_Amber', 'Neon_Lime', 'Neon_Cyan'], rel=0.7, region=(0.03, 0.12, 0.97, 0.88), role='food', picto='bowl', plate=False)],
    'Sign_Martini_Lounge': [dict(mats=['Neon_Cyan', 'Neon_Lime'], rel=1.01, region=(0, 0, 1, 1), role='bar', picto='bar', plate=False, glyphs=0)],
    'Sign_S1B_Square': [dict(mats=['Hazard_Yellow', 'Neon_Amber'], rel=99, region=(0.1, 0.1, 0.9, 0.9), gap=9, role='salvage', picto='wrench', plate=False, glyphs=0)],
    'Sign_TEK_Circle': [dict(mats=['Hazard_Yellow', 'Neon_Amber'], rel=1.01, region=(0, 0.45, 0.6, 1), role='repair', picto='cog', plate=False, glyphs=0)],
    'Sign_UTGL_Wide': [dict(mats=['Neon_Lime', 'Steel_Dark'], rel=0.9, region=(0.02, 0.05, 0.98, 0.95), role='barwhite', picto=None, plate=True)],
    'Sign_OMNI_Bar': [dict(mats=['Neon_Cyan'], rel=0.8, region=(0.03, 0.1, 0.97, 0.9), role='bar', picto='eye', plate=False)],
    'Sign_Pawn_Shield': [dict(mats=['Neon_Amber'], rel=0.8, region=(0, 0.55, 1, 1), role='salvage', picto='eye', plate=False, glyphs=0),
                         dict(mats=['Neon_Amber'], rel=0.8, region=(0, 0, 1, 0.5), role='salvage', picto=None, plate=False, glyphs=1)],
    'Sign_Pill_Orange_Blue': [dict(mats=['Neon_Cyan', 'Neon_Amber'], rel=0.6, region=(0.1, 0.15, 0.9, 0.85), role='food', picto=None, plate=False)],
    'Sign_Cyber_Kanji_Vertical_Green': [dict(mats=['Neon_Lime'], rel=0.5, region=(0, 0.03, 1, 0.97), role='salvage', picto=None, plate=True, vertical=True)],
    'Sign_Blue_Chevron_Stack': [dict(mats=['Neon_Blue'], rel=0.9, region=(0, 0, 1, 0.22), role='repair', picto=None, plate=False)],
    'Sign_Vertical_Marquee_Blue': [dict(mats=['Neon_White', 'Neon_Blue', 'Neon_Cyan'], rel=0.5, region=(0, 0.2, 1, 0.85), role='repair', picto=None, plate=False, vertical=True)],
    'Sign_Vertical_Tube_Green': [dict(mats=['Neon_Lime'], rel=2.5, gap=9, region=(0.05, 0.03, 0.95, 0.97), role='salvage', picto=None, plate=False, vertical=True)],
    # pack_02 drones: the BSTN and XEKDO ad bands
    'Drone_BSTN_Turnpike': [dict(mats=['Neon_White', 'Neon_Amber', 'Glass_Blue_Tint'], rel=99, region=(0, 0.55, 1, 0.78), role='food', picto=None, plate=True, gap=40, normal=(0, -1, 0))],
    'Drone_XEKDO_Beacon': [dict(mats=['Neon_White', 'Neon_Amber', 'Glass_Blue_Tint'], rel=99, region=(0, 0.5, 1, 0.78), role='repair', picto=None, plate=True, gap=40, normal=(0, -1, 0))],
    # pack_11: the hanging kanji boards
    'Kowloon_Illegal_Sign_Cluster': [dict(mats=['Neon_Cyan', 'Neon_Pink', 'Neon_Lime', 'Neon_Amber'], rel=0.3, region=(0, 0, 1, 1), role='auto', picto=None, plate=False, gap=0.2, normal=(0, -1, 0))],
    'Kowloon_Shack_Tarp_Stall': [dict(mats=['Neon_Pink'], rel=0.4, region=(0.6, 0, 1, 1), role='food', picto=None, plate=False, gap=0.3)],
    'Kowloon_Hero_Walled_Block': [dict(mats=['Neon_Cyan', 'Neon_Pink', 'Neon_Lime', 'Neon_Amber', 'Neon_White'], rel=0.025, region=(0, 0, 1, 1), role='auto', picto=None, plate=False, gap=0.3, min_islands=3)],
    # pack_01 hero megablock: the UTGL lettering (its other changes are in ref_hero_megablock)
    'Hero_UTGL_Megablock': [dict(mats=['Neon_Lime', 'Steel_Dark'], rel=0.35, region=(0.55, 0.4, 0.95, 0.7), role='repair', picto='chip', plate=True, gap=2)],
    'Tokyo_01_Bicycle_Shop': [dict(mats=['Neon_White', 'Neon_Cyan', 'Neon_Amber', 'Neon_Lime', 'Neon_Purple', 'Neon_Blue', 'Hazard_Red'], rel=0.1, region=(0, 0.3, 0.9, 0.5), role='repair', picto=None, plate=False, gap=0.6, min_islands=3),
                              dict(mats=['Hazard_Yellow'], rel=0.3, region=(0.85, 0.35, 1, 0.7), role='repair', picto=None, plate=False, gap=0.6, min_islands=2, vertical=True)],
    'Tokyo_02_Yellow_Arch_Tower': [dict(mats=['Neon_White', 'Neon_Cyan', 'Neon_Amber', 'Neon_Pink', 'Neon_Lime', 'Neon_Purple', 'Neon_Blue', 'Hazard_Red'], rel=0.1, region=(0, 0.15, 1, 1), role='repair', picto=None, plate=False, gap=0.6, min_islands=3)],
    'Tokyo_03_Purple_Corner_Shop': [dict(mats=['Neon_White', 'Neon_Cyan', 'Neon_Amber', 'Neon_Pink', 'Neon_Lime', 'Neon_Purple', 'Neon_Blue', 'Hazard_Red'], rel=0.1, region=(0, 0.15, 1, 1), role='food', picto=None, plate=False, gap=0.6, min_islands=3)],
    'Tokyo_04_Twin_Tank_Diner': [dict(mats=['Neon_White', 'Neon_Cyan', 'Neon_Amber', 'Neon_Pink', 'Neon_Lime', 'Neon_Purple', 'Neon_Blue', 'Hazard_Red'], rel=0.1, region=(0, 0.15, 1, 1), role='food', picto=None, plate=False, gap=0.6, min_islands=3)],
    'Tokyo_05_Stairway_Alley_Block': [dict(mats=['Neon_White', 'Neon_Cyan', 'Neon_Amber', 'Neon_Pink', 'Neon_Lime', 'Neon_Purple', 'Neon_Blue', 'Hazard_Red'], rel=0.1, region=(0, 0.15, 1, 1), role='bar', picto=None, plate=False, gap=0.6, min_islands=3)],
    'Tokyo_06_Curved_Izakaya': [dict(mats=['Neon_White', 'Neon_Cyan', 'Neon_Amber', 'Neon_Pink', 'Neon_Lime', 'Neon_Purple', 'Neon_Blue', 'Hazard_Red'], rel=0.1, region=(0, 0.15, 1, 1), role='bar', picto=None, plate=False, gap=0.6, min_islands=3)],
    'Tokyo_07_Tall_Olive_Tenement': [dict(mats=['Neon_White', 'Neon_Cyan', 'Neon_Amber', 'Neon_Pink', 'Neon_Lime', 'Neon_Purple', 'Neon_Blue', 'Hazard_Red'], rel=0.1, region=(0, 0.15, 1, 1), role='salvage', picto=None, plate=False, gap=0.6, min_islands=3)],
    'Tokyo_08_Narrow_Ramen_Shop': [dict(mats=['Neon_White', 'Neon_Cyan', 'Neon_Amber', 'Neon_Pink', 'Neon_Lime', 'Neon_Purple', 'Neon_Blue', 'Hazard_Red'], rel=0.1, region=(0, 0.15, 1, 1), role='food', picto=None, plate=False, gap=0.6, min_islands=3)],
    # pack_12: the State boards' faces go to glyph runs (the game has its own propaganda kit, Billboards*); the kr0 sign stays
    'Prop_State_Eye_Unity': [dict(mats=['State_Cream', 'Neon_State_Red'], rel=0.9, region=(0.04, 0.05, 0.96, 0.95), role='cream', picto='eye', plate=False)],
    'Prop_State_Feeds_All': [dict(mats=['State_Cream', 'Neon_State_Red'], rel=0.9, region=(0.04, 0.05, 0.96, 0.95), role='cream', picto='bowl', plate=False)],
    'Prop_State_Gear_Heart': [dict(mats=['State_Cream', 'Neon_State_Red'], rel=0.9, region=(0.04, 0.05, 0.96, 0.95), role='cream', picto='cog', plate=False)],
    'Prop_State_Labor_Glory': [dict(mats=['State_Cream', 'Neon_State_Red'], rel=0.9, region=(0.04, 0.05, 0.96, 0.95), role='cream', picto='wrench', plate=False)],
    'Prop_State_Officer_Drones': [dict(mats=['State_Cream', 'Neon_State_Red'], rel=0.9, region=(0.04, 0.05, 0.96, 0.95), role='cream', picto='eye', plate=False)],
    'Prop_State_ReEducation_Hacked': [dict(mats=['State_Cream', 'Neon_State_Red', 'Krew_BrandPink'], rel=0.9, region=(0.04, 0.05, 0.96, 0.95), role='crew', picto=None, plate=False)],
}

# ---- the Undercity kit (UndercityDressing.Kit): shape -> [(pack, [(piece, offset metres in Blender x, y, z, yaw degrees)])]; index = variant
KIT = {
    'WaterTank': [('pack_06_set_dressing_garbage', [('Machinery_Tank_Skid_A', 0, 0, 0, 0)]), ('pack_11_kowloon_favela', [('Kowloon_WaterTank_Rust_Barrel', 0, 0, 0, 0)]),
                  ('pack_11_kowloon_favela', [('Kowloon_WaterTank_Blue_Twin', 0, 0, 0, 0)]), ('pack_06_set_dressing_garbage', [('Machinery_Tank_Skid_B', 0, 0, 0, 0)])],
    'RoofShack': [('pack_11_kowloon_favela', [('Kowloon_Shack_Roof_Penthouse', 0, 0, 0, 0)]), ('pack_11_kowloon_favela', [('Kowloon_Shack_Corrugated_2x4', 0, 0, 0, 0)]),
                  ('pack_11_kowloon_favela', [('Kowloon_Shack_Corner_Bay', 0, 0, 0, 0)])],
    'Antenna': [('pack_06_set_dressing_garbage', [('Machinery_Comms_Tower_A', 0, 0, 0, 0)]), ('pack_06_set_dressing_garbage', [('Machinery_Comms_Tower_B', 0, 0, 0, 0)])],
    'Dish': [('pack_11_kowloon_favela', [('Kowloon_Dish_Cluster', 0, 0, 0, 0)]),
             ('pack_09_hvac_piping_arrays', [('AC_Condenser_Twin_Stacked_E', 0, -0.45, 0, 0), ('AC_Condenser_Monolith_Service_G', 0, 0.48, 0, 180)]),
             ('pack_06_set_dressing_garbage', [('Machinery_Chiller_Louver_A', 0, 0, 0, 0)]), ('pack_11_kowloon_favela', [('Kowloon_Solar_Patch_Rack', 0, 0, 0, 0)])],
    'Counter': [('pack_06_set_dressing_garbage', [('Cardboard_Cluster_Stacked', -1.2, 0, 0, 0), ('Cardboard_Cluster_MixedPallet', 0.05, 0, 0, 0), ('Cardboard_Cluster_Crushed', 1.25, 0, 0, 0)]),
                ('pack_06_set_dressing_garbage', [('Barrel_Pair_RustHazard', -0.75, 0, 0, 0), ('Cardboard_Cluster_Stacked', 0.75, 0, 0, 0)])],
}
KIT_TRIS = {'Counter': 300}     # per shape (the play camera sees ~130 stalls a district); the rest at KIT_TRIS_DEFAULT
KIT_TRIS_DEFAULT = 600
# Web budget (collapse decimation after the coplanar merge): small props are dense cylinders and grilles the play camera never reads.
# Largest side under 3 m: at most 700 triangles; under 6 m: 1500; HEAVY names their own cap.
HEAVY = {'Kowloon_Hero_Walled_Block': 30000, 'Hazard_Drum_': 1400}   # the drums' chevrons and checks need their faces


def budget(me, base):
    for k, v in HEAVY.items():
        if base.startswith(k): return v
    lo, hi = bounds(me); m = max(hi - lo)
    return 700 if m < 3.0 else 1500 if m < 6.0 else None


def decimate(ob, cap):
    t = tris_of(ob.data)
    if cap is None or t <= cap: return
    mod = ob.modifiers.new('dec', 'DECIMATE'); mod.decimate_type = 'COLLAPSE'; mod.ratio = cap / t; mod.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = ob
    with bpy.context.temp_override(object=ob, active_object=ob): bpy.ops.object.modifier_apply(modifier=mod.name)

# ---- helpers


def tris_of(me):
    return sum(len(p.vertices) - 2 for p in me.polygons)


def mat_index(me, name, unknown_ok=True):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    for i, s in enumerate(me.materials):
        if s and s.name == name: return i
    me.materials.append(m)
    return len(me.materials) - 1


def face_frame(n):
    up = Vector((0, 0, 1)); n = Vector(n)
    r = up.cross(n)
    if r.length < 1e-4: r = Vector((1, 0, 0))
    return r.normalized(), up


def dominant_axis(v):
    a = max(range(3), key=lambda i: abs(v[i]))
    out = [0.0, 0.0, 0.0]; out[a] = 1.0 if v[a] >= 0 else -1.0
    return Vector(out)


def islands(bm, faces):
    fs = set(faces); seen = set(); out = []
    for f in faces:
        if f in seen: continue
        stack = [f]; seen.add(f); isl = []
        while stack:
            g = stack.pop(); isl.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h in fs and h not in seen: seen.add(h); stack.append(h)
            for v in g.verts:          # touching corners join too (a stroke built of boxes that share a vertex)
                for h in v.link_faces:
                    if h in fs and h not in seen: seen.add(h); stack.append(h)
        out.append(isl)
    return out


def add_box(bm, c, ax, ay, az, mi):
    """A box centred c with half-axis vectors ax, ay, az (az = depth, along the face normal)."""
    vs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                vs.append(bm.verts.new(c + ax * sx + ay * sy + az * sz))
    idx = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    for q in idx:
        try:
            f = bm.faces.new([vs[i] for i in q]); f.material_index = mi
        except ValueError:
            pass


def tube(bm, a, b, n, w, depth, mi):
    d = b - a; L = d.length
    if L < 1e-5:
        r, up = face_frame(n)
        add_box(bm, a + n * depth * 0.5, r * w * 0.65, up * w * 0.65, n * depth * 0.5, mi); return
    d = d / L; side = n.cross(d).normalized()
    add_box(bm, (a + b) * 0.5 + n * depth * 0.5, d * (L * 0.5 + w * 0.5), side * w * 0.5, n * depth * 0.5, mi)


def pick_word(key, role, vertical, max_en=10):
    """A word for a face of this colour role, by a hash of key: unflagged words of the role's kinds (Chinese not in Latin letters when
    vertical); the crew role says kr0 when it lies across."""
    hx = hashlib.sha1(key.encode()).digest()
    kinds = KINDS_OF.get(role) or ['food']
    if role == 'crew' and not vertical: return next(w for w in SIGN['words'] if w['en'] == 'kr0')
    kind = kinds[hx[0] % len(kinds)]
    cand = [w for w in SIGN['words'] if w['kind'] == kind and not w['flagged'] and not (vertical and all(ord(c) < 0x2E80 for c in w['zh']))]
    return cand[hx[1] % len(cand)]


def text(me, s, c, r, up, n, w, h, vertical, col, kr0=False):
    """A line of the word s (sign-words.json outlines) as large as fits a w x h field centred at c on the face (r right, up, n out): the
    flat triangles go to PENDING (added after the merge and decimation). Mirrors SignGlyphs.Text in the game. Returns characters drawn."""
    gs = [GLYPH[ch] for ch in s if ch in GLYPH]
    ink = [g for g in gs if g['t']]
    if not ink or w <= 0 or h <= 0: return 0
    out = PENDING.setdefault(me.name, [])
    mat = 'Mat_KBGlow_' + col

    def emit(g, o, sc, m):
        vs = g['v']; pts = [o + r * (vs[2 * i] / 1000.0 * sc) + up * (vs[2 * i + 1] / 1000.0 * sc) for i in range(len(vs) // 2)]
        out.append((pts, [tuple(g['t'][i:i + 3]) for i in range(0, len(g['t']), 3)], m))

    def zero(g, o, sc):
        emit(g, o, sc, 'Mat_KBGlow_' + H['crew'])
        x0, y0, x1, y1 = [v / 1000.0 for v in g['box']]; bw, bh = x1 - x0, y1 - y0
        a = o + r * ((x0 + bw * 0.2) * sc) + up * ((y0 + bh * 0.14) * sc) + n * 0.002
        b = o + r * ((x1 - bw * 0.2) * sc) + up * ((y1 - bh * 0.14) * sc) + n * 0.002
        d = (b - a); L = d.length; d = d / L; side = n.cross(d).normalized(); t = bw * 0.12 * sc * 0.5
        e = d * (t)
        out.append(([a - e - side * t, b + e - side * t, b + e + side * t, a - e + side * t], [(0, 1, 2), (0, 2, 3)], 'Mat_KBGlow_' + H['crew']))

    if vertical:
        colw = max((g['box'][2] - g['box'][0]) / 1000.0 for g in ink)
        sc = min(w / max(0.5, colw), h / (len(ink) * 1.02))
        for i, g in enumerate(ink):
            cell = c + up * (((len(ink) - 1) * 0.5 - i) * 1.02 * sc)
            cx = (g['box'][0] + g['box'][2]) / 2000.0; cy = (g['box'][1] + g['box'][3]) / 2000.0
            o = cell - r * (cx * sc) - up * (cy * sc) + n * 0.0
            zero(g, o, sc) if (kr0 and g['c'] == '0') else emit(g, o, sc, mat)
        return len(ink)
    pen = 0.0; x0 = y0 = 1e9; x1 = y1 = -1e9; pens = []
    for g in gs:
        pens.append(pen)
        if g['t']:
            x0 = min(x0, pen + g['box'][0] / 1000.0); x1 = max(x1, pen + g['box'][2] / 1000.0)
            y0 = min(y0, g['box'][1] / 1000.0); y1 = max(y1, g['box'][3] / 1000.0)
        pen += g['adv'] / 1000.0
    sc = min(w / (x1 - x0), h / (y1 - y0))
    start = c - r * ((x0 + x1) * 0.5 * sc) - up * ((y0 + y1) * 0.5 * sc)
    for g, p0 in zip(gs, pens):
        if not g['t']: continue
        o = start + r * (p0 * sc)
        zero(g, o, sc) if (kr0 and g['c'] == '0') else emit(g, o, sc, mat)
    return len(ink)


def add_pending(ob):
    """The words drawn on ob's mesh, added as their own flat faces (after the coplanar merge and the decimation)."""
    items = PENDING.pop(ob.data.name, None)
    if not items: return 0
    me = ob.data; bm = bmesh.new(); bm.from_mesh(me); n = 0
    for pts, tris, mat in items:
        mi = mat_index(me, mat)
        vs = [bm.verts.new(p) for p in pts]
        for t in tris:
            try:
                f = bm.faces.new([vs[i] for i in t]); f.material_index = mi; n += 1
            except ValueError:
                pass
    bm.to_mesh(me); bm.free(); me.update()
    return n


def draw_face(bm, me, centre, n, w, h, rule, key, report):
    """Our sign face on the plane through centre (n out), w x h (along the viewer's right and up): plate, pictogram and a word (the
    word's faces wait in PENDING; see text)."""
    r, up = face_frame(n)
    col = rule.get('colour') or H[rule['role']]
    gi = mat_index(me, 'Mat_KBGlow_' + col)
    depth = 0.035
    if rule.get('plate'):
        add_box(bm, centre - n * 0.012, r * (w * 0.5), up * (h * 0.5), n * 0.012, mat_index(me, 'Mat_KBLit_1d1b2c'))
    mw, mh = w * 0.88, h * 0.82
    picto = rule.get('picto'); k = rule.get('glyphs')
    role = rule['role'] if rule['role'] != 'auto' else next((nm for nm, hx in H.items() if hx == col and nm in KINDS_OF), 'food')
    if rule['role'] == 'cream': k = 0                  # the State boards: their pictogram, no words (the list has no State slogans)
    vertical = rule.get('vertical')
    if vertical is None: vertical = mh > 1.6 * mw
    horizontal = (not vertical) and mw > 1.6 * mh
    front = n * (depth + 0.004)
    said = []

    def say(c, fw, fh, vert, salt='', script=None):
        wd = pick_word(key + salt, role, vert)
        kr0 = wd['en'] == 'kr0'
        if kr0: script = 'en'
        if script is None:
            script = 'zh' if vert else ('en' if kr0 or (len(wd['en']) <= 8 and hashlib.sha1((key + salt + 's').encode()).digest()[0] % 2 == 0) else 'zh')
        if script == 'both':
            text(me, wd['zh'], c + up * (fh * 0.5 - fh * 0.29), r, up, n, fw, fh * 0.58, False, col, kr0)
            text(me, wd['en'], c - up * (fh * 0.5 - fh * 0.15), r, up, n, fw * 0.8, fh * 0.3, False, col, kr0)
        else:
            text(me, wd[script], c, r, up, n, fw, fh, vert, col, kr0)
        said.append(dict(en=wd['en'], zh=wd['zh'], script=script))

    if k == 0:
        if picto: draw_picto(bm, picto, centre, r, up, n, min(mw, mh), gi, depth)
    elif vertical:
        ps = mw if picto else 0.0
        if picto: draw_picto(bm, picto, centre + up * (mh * 0.5 - ps * 0.5), r, up, n, ps, gi, depth)
        span = mh - ps - (0.1 * mw if picto else 0.0)
        if span > 0.05: say(centre + front + up * (mh * 0.5 - ps - (0.1 * mw if picto else 0.0) - span * 0.5), mw * 0.9, span, True)
    elif horizontal:
        ps = mh if picto else 0.0
        if picto: draw_picto(bm, picto, centre - r * (mw * 0.5 - ps * 0.5), r, up, n, ps, gi, depth)
        span = mw - ps - (0.1 * mh if picto else 0.0)
        if span > 0.05: say(centre + front + r * (mw * 0.5 - span * 0.5), span, mh * 0.62, False)
    else:
        # a squarish face: the pictogram over a Chinese word, or the Chinese over the English
        if picto:
            ps = min(mw, mh * 0.6)
            draw_picto(bm, picto, centre + up * (mh * 0.5 - ps * 0.5), r, up, n, ps, gi, depth)
            say(centre + front - up * (mh * 0.5 - mh * 0.15), mw, mh * 0.28, False, script='zh')
        else:
            say(centre + front, mw, mh * 0.8, False, script='both')
    report.append(dict(role=rule['role'] if rule['role'] != 'auto' else 'kept colour', colour='#' + col, picto=picto, words=said, size=[round(w, 2), round(h, 2)]))


def draw_picto(bm, name, c, r, up, n, s, mi, depth):
    w = s * 0.08
    P = lambda x, y: c + r * ((x - 0.5) * s * 0.9) + up * ((y - 0.5) * s * 0.9)
    for line in PICTO[name]:
        if len(line) == 2 and line[0] == line[1]: tube(bm, P(*line[0]), P(*line[0]), n, w * 1.6, depth, mi); continue
        for a, b in zip(line, line[1:]): tube(bm, P(*a), P(*b), n, w, depth, mi)

# ---- signage


def resign(ob, rules, mark, report, dry=False):
    me = ob.data
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
    names = [(m.name.split('.')[0] if m else '') for m in me.materials]
    lo = Vector((min(v.co.x for v in bm.verts), min(v.co.y for v in bm.verts), min(v.co.z for v in bm.verts)))
    hi = Vector((max(v.co.x for v in bm.verts), max(v.co.y for v in bm.verts), max(v.co.z for v in bm.verts)))
    out = []; kill_all = set()
    for ri, rule in enumerate(rules):
        want = set('Mat_' + m for m in rule['mats'])
        cand = [f for f in bm.faces if f.material_index < len(names) and names[f.material_index] in want and f not in kill_all]
        if not cand: continue
        ru0, rv0, ru1, rv1 = rule['region']
        gap = rule.get('gap', 1.0)
        ctr = (lo + hi) * 0.5

        def facing(ps, faces):
            """Where a lettering island or cluster faces: its area-weighted normal if its faces do not cancel (open tubes), else its thinner
            horizontal axis, pointing away from the piece's centre (closed letter boxes; signs in the master city may be turned)."""
            ex = max(p.x for p in ps) - min(p.x for p in ps); ey = max(p.y for p in ps) - min(p.y for p in ps)
            c = sum(ps, Vector()) / len(ps)
            if min(ex, ey) < 0.3 * max(ex, ey):          # clearly flat: it faces across its thin side
                if ey <= ex: return Vector((0, 1 if c.y > ctr.y else -1, 0))
                return Vector((1 if c.x > ctr.x else -1, 0, 0))
            ns = Vector()
            for f in faces: ns += f.normal * f.calc_area()
            ns.z = 0.0
            area = sum(f.calc_area() for f in faces) or 1.0
            if ns.length > 0.2 * area: return dominant_axis(ns)
            if ey <= ex: return Vector((0, 1 if c.y > ctr.y else -1, 0))
            return Vector((1 if c.x > ctr.x else -1, 0, 0))

        def frame_box(n):
            r, up = face_frame(n)
            us_all = [(Vector(c) - lo).dot(r) for c in (lo, hi, Vector((lo.x, hi.y, lo.z)), Vector((hi.x, lo.y, lo.z)))]
            return r, up, min(us_all), max(us_all)

        found = []                                  # [min corner, max corner, faces] per lettering island
        for isl in islands(bm, cand):
            ps = [v.co.copy() for f in isl for v in f.verts]
            n = facing(ps, isl); r, up, u0, u1 = frame_box(n)
            W, Hh = max(u1 - u0, 1e-3), max(hi.z - lo.z, 1e-3)
            us = [(p - lo).dot(r) for p in ps]; vs = [(p - lo).dot(up) for p in ps]
            cu = ((min(us) + max(us)) * 0.5 - u0) / W; cv = (min(vs) + max(vs)) * 0.5 / Hh
            if not (ru0 <= cu <= ru1 and rv0 <= cv <= rv1): continue
            if max(max(us) - min(us), max(vs) - min(vs)) >= rule['rel'] * min(W, Hh): continue
            found.append([Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps))),
                          Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps))), list(isl)])
        # islands within gap of each other (3D boxes) make one sign face
        clusters = []
        for it in found:
            merged = None
            for c in clusters:
                if all(it[0][i] <= c[1][i] + gap and c[0][i] <= it[1][i] + gap for i in range(3)):
                    tgt = merged if merged is not None else c
                    src = c if merged is not None else it
                    tgt[0] = Vector(tuple(min(tgt[0][i], src[0][i]) for i in range(3))); tgt[1] = Vector(tuple(max(tgt[1][i], src[1][i]) for i in range(3)))
                    tgt[2] = tgt[2] + src[2]
                    if merged is not None: c[2] = None
                    merged = tgt
            clusters = [c for c in clusters if c[2] is not None]
            if merged is None: clusters.append([it[0].copy(), it[1].copy(), list(it[2])])
        clusters = [c for c in clusters if len(islands(bm, c[2])) >= rule.get('min_islands', 1)]   # a script is several strokes; a lamp is one
        for k, c in enumerate(sorted(clusters, key=lambda c: (round(c[0].z, 2), round(c[0].x, 2), round(c[0].y, 2)))):
            ps = [v.co.copy() for f in c[2] for v in f.verts]
            n = Vector(rule['normal']) if 'normal' in rule else facing(ps, c[2]); r, up = face_frame(n)
            kill_all.update(c[2])
            us = [p.dot(r) for p in ps]; vs = [p.dot(up) for p in ps]; ds = [p.dot(n) for p in ps]
            centre = r * ((min(us) + max(us)) * 0.5) + up * ((min(vs) + max(vs)) * 0.5) + n * (max(ds) - min(0.04, (max(ds) - min(ds)) * 0.5))   # on the letters' front, so nothing of the old sign stands in front of it
            rr = rule
            if rule.get('role') == 'auto':      # keep the lettering's own neon colour (on our roles: SWATCH)
                from collections import Counter
                top = Counter(names[f.material_index] for f in c[2]).most_common(1)[0][0]
                rr = dict(rule, colour=swatch(top, set())[1])
            out.append((rr, centre, n, max(us) - min(us), max(vs) - min(vs), len(c[2]), '%d.%d' % (ri, k)))
    if dry:                                         # count only: the lettering a rule still finds (0 after the real pass)
        bm.free(); return out
    if mark:
        mi = mat_index(me, 'Mat_KBGlow_ff0000')
        for f in kill_all: f.material_index = mi
    else:
        bmesh.ops.delete(bm, geom=list(kill_all), context='FACES')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    face_reports = []
    for rule, centre, n, w, h, nk, ri in out:
        if 'roles' in rule: rule = dict(rule, role=rule['roles'][int(ri.split('.')[1]) % len(rule['roles'])])
        if rule.get('keep') and not mark:
            face_reports.append(dict(removed_faces=nk, face=None)); continue
        fr = []
        if not rule.get('keep'): draw_face(bm, me, centre, n, max(w, 0.3), max(h, 0.3), rule, ob.name + str(ri), fr)
        face_reports.append(dict(removed_faces=nk, face=fr[0] if fr else None))
    bm.to_mesh(me); bm.free(); me.update()
    report.append(dict(rules=face_reports))
    return out


# ---- the three reference-matched buildings: a changed sign layout and roof dressing (and our signage)

def append_piece(pack, name):
    """A copy of a kit piece from another of our blend copies, moved so its footprint centre sits at the origin on z = 0."""
    path = os.path.join(BLEND_DIR, pack + '.blend')
    have = bpy.data.objects.get(name)
    if have is not None and have.type == 'MESH':
        me = have.data.copy()
    else:
        with bpy.data.libraries.load(path, link=False) as (src, dst):
            dst.meshes = [m for m in src.meshes if m == name + '_Mesh']
        me = dst.meshes[0]
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    me.transform(Matrix.Translation(Vector((-(min(xs) + max(xs)) * 0.5, -(min(ys) + max(ys)) * 0.5, -min(zs)))))
    return me


def merge_into(ob, me, at, yaw=0.0, scale=1.0):
    """Adds mesh me (its materials by name) into object ob at a point (in ob's mesh space), turned by yaw degrees."""
    m = Matrix.Translation(at) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Scale(scale, 4)
    me = me.copy(); me.transform(m)
    bm = bmesh.new(); bm.from_mesh(ob.data)
    remap = [mat_index(ob.data, (s.name.split('.')[0] if s else 'Mat_Concrete_Main')) for s in me.materials] or [0]
    off = len(bm.verts)
    tmp = bmesh.new(); tmp.from_mesh(me)
    vmap = [bm.verts.new(v.co) for v in tmp.verts]
    for f in tmp.faces:
        try:
            nf = bm.faces.new([vmap[v.index] for v in f.verts]); nf.material_index = remap[min(f.material_index, len(remap) - 1)]
        except ValueError:
            pass
    tmp.free(); bm.to_mesh(ob.data); bm.free(); bpy.data.meshes.remove(me)


def bounds(me):
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    return Vector((min(xs), min(ys), min(zs))), Vector((max(xs), max(ys), max(zs)))


def cut(ob, test):
    """Deletes the faces whose test(material name, centre) is true; returns how many."""
    me = ob.data; names = [(m.name.split('.')[0] if m else '') for m in me.materials]
    bm = bmesh.new(); bm.from_mesh(me)
    kill = [f for f in bm.faces if test(names[f.material_index] if f.material_index < len(names) else '', f.calc_center_median())]
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(me); bm.free()
    return len(kill)


def sign_at(ob, centre, n, w, h, role, picto, key, plate=True, vertical=None, glyphs=None):
    me = ob.data; bm = bmesh.new(); bm.from_mesh(me); fr = []
    draw_face(bm, me, centre, Vector(n), w, h, dict(role=role, picto=picto, plate=plate, vertical=vertical, glyphs=glyphs), key, fr)
    bm.to_mesh(me); bm.free()
    return fr[0]


def roof_frame(ob, at, n, w, h, legs, role, key):
    """A roof frame (ASSET-100 sign kit frame 8): legs from the roof to a panel facing n, its face our glyph run."""
    me = ob.data; bm = bmesh.new(); bm.from_mesh(me)
    n = Vector(n); r, up = face_frame(n); li = mat_index(me, 'Mat_KBLit_8d90a8'); di = mat_index(me, 'Mat_KBLit_1d1b2c')
    for s in (-0.42, 0.0, 0.42):
        add_box(bm, at + r * (w * s) + up * (legs * 0.5) - n * 0.2, r * 0.11, up * (legs * 0.5), n * 0.11, li)
    add_box(bm, at + up * (legs * 0.55) - n * 0.2, r * (w * 0.45), up * 0.08, n * 0.08, li)
    add_box(bm, at + up * (legs + h * 0.5) - n * 0.12, r * (w * 0.5), up * (h * 0.5), n * 0.1, di)
    fr = []
    draw_face(bm, me, at + up * (legs + h * 0.5) - n * 0.02 + n * 0.01, n, w * 0.96, h * 0.9, dict(role=role, picto=None, plate=False), key, fr)
    bm.to_mesh(me); bm.free()
    return fr[0]


def _tree(ob):
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(ob.data); t = BVHTree.FromBMesh(bm); bm.free()
    return t


def down(t, x, y, top):
    """The surface z under (x, y) from above top, or None."""
    h = t.ray_cast(Vector((x, y, top + 5.0)), Vector((0, 0, -1)), top + 500.0)
    return h[0].z if h[0] is not None else None


def front(t, x, z, y0):
    """The front face's y at (x, z), cast from y0 towards +y (the pieces face -Y), or None."""
    h = t.ray_cast(Vector((x, y0, z)), Vector((0, 1, 0)), 1000.0)
    return h[0].y if h[0] is not None else None


def roof_spots(ob, n=24):
    """Sample the top: (x, y, z) hits on a n x n grid, highest first."""
    lo, hi = bounds(ob.data); t = _tree(ob); out = []
    for i in range(n):
        for j in range(n):
            x = lo.x + (i + 0.5) / n * (hi.x - lo.x); y = lo.y + (j + 0.5) / n * (hi.y - lo.y)
            z = down(t, x, y, hi.z)
            if z is not None: out.append((x, y, z))
    return sorted(out, key=lambda p: (-round(p[2], 1), p[1], p[0]))


def ref_hero_megablock(ob, rep):
    lo, hi = bounds(ob.data); W = hi.x - lo.x
    roof = 16.05 + lo.z
    c = []
    c.append('removed the roof antennas and masts (Steel_Dark above the roof): %d faces' % cut(ob, lambda m, p: m == 'Mat_Steel_Dark' and p.z > roof + 0.4))
    c.append('removed the round pink emblem and the cocktail glass in it from the front (Neon_Pink, and Neon_Cyan inside its ring): %d faces'
             % cut(ob, lambda m, p: m == 'Mat_Neon_Pink' or (m == 'Mat_Neon_Cyan' and lo.x + W * 0.58 < p.x < lo.x + W * 0.82 and lo.z + 4.5 < p.z < lo.z + 8.6 and p.y < lo.y + 1.2)))
    c.append('the UTGL lettering went; our repair-cyan chip plate and glyph run stand on its panel')
    t = _tree(ob); st = []
    for i, (role, pic) in enumerate((('food', 'bowl'), ('repair', 'wrench'), ('crew', 'cog'))):
        z = lo.z + 12.4 - i * 2.6; x = lo.x + 1.6
        y = front(t, x, z, lo.y - 5.0) or lo.y
        st.append(sign_at(ob, Vector((x, y - 0.15, z)), (0, -1, 0), 2.2, 2.2, role, pic, ob.name + 'stack%d' % i, plate=True, glyphs=0))
    c.append('new sign stack: three 2.2 m plates (bowl food, wrench repair, cog crew) down the left corner of the front, where the reference has none')
    fx, fy = lo.x + W * 0.7, lo.y + 2.0
    st.append(roof_frame(ob, Vector((fx, fy, down(t, fx, fy, hi.z) or roof)), (0, -1, 0), 9.0, 2.4, 2.2, 'bar', ob.name + 'frame'))
    c.append('new roof frame: a 9 x 2.4 m bar-violet glyph panel on legs over the right half of the roof front')
    for pk, nm, fx, fy, yaw in (('pack_11_kowloon_favela', 'Kowloon_WaterTank_Rust_Barrel', 0.22, 9.0, 0), ('pack_11_kowloon_favela', 'Kowloon_Dish_Cluster', 0.36, 6.5, 180),
                                ('pack_06_set_dressing_garbage', 'Machinery_Comms_Tower_A', 0.88, 10.5, 0)):
        x, y = lo.x + W * fx, lo.y + fy
        merge_into(ob, append_piece(pk, nm), Vector((x, y, down(t, x, y, hi.z) or roof)), yaw)
    c.append('new roof dressing: our water tank and dish cluster (pack 11) on the left roof, a comms mast (pack 06) at the back right')
    rep['ref'] = c; rep['faces'] = st


def ref_mega(ob, rep, which):
    lo, hi = bounds(ob.data); W = hi.x - lo.x
    c = []
    c.append('removed the red roof beacons (Hazard_Red: red is the State colour only): %d faces' % cut(ob, lambda m, p: m == 'Mat_Hazard_Red'))
    top = hi.z - 4.0
    c.append('removed the roof masts (Steel_Dark above %.1f m): %d faces' % (top - lo.z, cut(ob, lambda m, p: m == 'Mat_Steel_Dark' and p.z > top)))
    spots = roof_spots(ob); zmax = spots[0][2]
    topset = [p for p in spots if p[2] > zmax - 1.0]
    fr = min(topset, key=lambda p: (p[1], p[0]))                       # the front-most point of the top roof
    back = sorted(topset, key=lambda p: (-p[1], p[0]))                 # back of the top roof, for clutter
    t = _tree(ob); st = []
    role, picto, wf, wb = (('repair', 'eye', 14.0, 'bar'), ('food', 'wrench', 12.0, 'salvage'))[which - 1]
    st.append(roof_frame(ob, Vector((fr[0], fr[1] + 2.0, fr[2])), (0, -1, 0), wf, 3.0, 2.8, role, ob.name + 'frame'))
    # the blade: down the front where it stands furthest forward at 30 m
    bz = lo.z + 30.0
    xs = [lo.x + (i + 0.5) / 16 * W for i in range(16)]
    fronts = [(front(t, x, bz, lo.y - 5.0), x) for x in xs]
    fy, fxb = min((f, x) for f, x in fronts if f is not None)
    st.append(sign_at(ob, Vector((fxb, fy - 0.2, bz)), (0, -1, 0), 2.8, 13.0, wb, picto, ob.name + 'blade', plate=True, vertical=True))
    pieces = (('pack_11_kowloon_favela', 'Kowloon_WaterTank_Blue_Twin', 90), ('pack_06_set_dressing_garbage', 'Machinery_Comms_Tower_B', 0)) if which == 1 else \
             (('pack_11_kowloon_favela', 'Kowloon_Shack_Roof_Penthouse', 0), ('pack_06_set_dressing_garbage', 'Machinery_Tank_Skid_A', 0))
    for i, (pk, nm, yaw) in enumerate(pieces):
        p = back[min(len(back) - 1, i * max(1, len(back) // 3))]
        merge_into(ob, append_piece(pk, nm), Vector(p), yaw)
    c.append('new: a %.0f m %s roof frame on the front of the top roof, a 13 m %s blade with the %s down the front at 30 m, %s and %s on the back of the roof'
             % (wf, role, wb, picto, pieces[0][1], pieces[1][1]))
    rep['ref'] = c; rep['faces'] = st


PENTHOUSE_MIN, PENTHOUSE_SIZE = Vector((-2.29, -2.89, 21.6)), Vector((2.68, 5.88, 4.27))   # cyberpunk_tower's penthouse, in its own blend


def ref_tower(objs, reps):
    """cyberpunk_tower (and its copy in the master city, CornerTower_*): separate objects, found by their pack names. Roof scaffold, crane and
    antennas go; our clutter, a roof frame and new signs come. The master's copy is the same pieces moved (checked: same penthouse size)."""
    c = []
    host = objs.get('Rooftop_Olive_Penthouse')
    if host is None: return c
    hlo, hhi = bounds(host.data)
    if (hhi - hlo - PENTHOUSE_SIZE).length > 0.05: return ['tower copy turned or changed: left as it is']
    D = hlo - PENTHOUSE_MIN
    for nm in ('Rooftop_Crane_Pipe_And_Antennas', 'Rooftop_Steel_Scaffolding_Cage'):
        o = objs.get(nm)
        if o: bpy.data.objects.remove(o); c.append('removed ' + nm)
    signs = objs.get('Cyberpunk_Neon_Signage')
    if signs is None: return c
    bm = bmesh.new(); bm.from_mesh(signs.data); bmesh.ops.delete(bm, geom=list(bm.faces), context='FACES'); bm.to_mesh(signs.data); bm.free()
    c.append('Cyberpunk_Neon_Signage: the four small shop panels went; in their place a 1.2 x 4.4 m food blade high on the right of the front and a 3 x 1 m repair stall box over the left shop')
    st = [sign_at(signs, D + Vector((3.0, -4.3, 7.4)), (0, -1, 0), 1.2, 4.4, 'food', 'bowl', 'towerblade', plate=True, vertical=True),
          sign_at(signs, D + Vector((-2.2, -4.25, 3.1)), (0, -1, 0), 3.0, 1.0, 'repair', 'wrench', 'towerstall', plate=True)]
    roof = 21.6
    merge_into(host, append_piece('pack_11_kowloon_favela', 'Kowloon_WaterTank_Blue_Twin'), D + Vector((1.3, 1.0, roof)), 90, 0.7)
    merge_into(host, append_piece('pack_06_set_dressing_garbage', 'Machinery_Comms_Tower_B'), D + Vector((1.3, -1.8, roof)), 0)
    st.append(roof_frame(host, D + Vector((-0.9, -2.0, 25.87)), (0, -1, 0), 3.2, 1.4, 1.2, 'bar', 'towerframe'))
    c.append('new roof: our twin water tank (0.7 scale) and a comms mast where the scaffold cage and crane stood, a 3.2 m bar-violet roof frame on the penthouse front')
    reps['__tower__'] = dict(ref=c, faces=st)
    return c


# ---- colour, materials, merge


def dissolve(ob):
    me = ob.data; bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(1.0), verts=bm.verts, edges=bm.edges, delimit={'MATERIAL', 'NORMAL'})
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5)
    bm.to_mesh(me); bm.free()


def colourise(ob, mats3, unknown, game=False):
    me = ob.data
    roles = [swatch(m.name if m else '', unknown) for m in me.materials] or [('lit', '6a6a80')]
    col = me.color_attributes.get('Color') or me.color_attributes.new(name='Color', type='FLOAT_COLOR', domain='CORNER')
    me.color_attributes.active_color = col; me.color_attributes.render_color_index = me.color_attributes.find('Color')
    cls = {'lit': 0, 'glow': 1, 'glass': 2}
    for p in me.polygons:
        role, hx = roles[min(p.material_index, len(roles) - 1)]
        if game and role == 'glow': hx = DARK_TUBE if hx != H['warm'] else 'c8a878'
        c = lin(hx)
        for li in p.loop_indices: col.data[li].color = c
        p.material_index = 0 if game else cls[role]
        p.use_smooth = False
    me.materials.clear()
    if game: me.materials.append(mats3[0])
    else:
        for m in mats3: me.materials.append(m)


def kb_materials():
    out = []
    for name, rgb, em in (('KB_Lit', (1, 1, 1), 0.0), ('KB_Glow', (1, 1, 1), 2.0), ('KB_Glass', (0.3, 0.3, 0.35), 0.0)):
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True; b = m.node_tree.nodes.get('Principled BSDF')
        if b:
            b.inputs['Base Color'].default_value = (*rgb, 1)
            if em: b.inputs['Emission Strength'].default_value = em; b.inputs['Emission Color'].default_value = (1, 1, 1, 1)
        out.append(m)
    return out


def export(objs, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True, export_texcoords=False,
                              export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_materials='EXPORT',
                              export_normals=True, export_tangents=False, export_apply=True, export_extras=False, export_cameras=False, export_lights=False)


def build_kit(pack, mats3, unknown, rep):
    done = []
    for shape, entries in KIT.items():
        for i, (pk, parts) in enumerate(entries):
            if pk != pack: continue
            me = bpy.data.meshes.new('uc-kit-%s-%d' % (shape, i)); bm = bmesh.new(); names = []
            tris0 = 0
            for (piece, dx, dy, dz, yaw) in parts:
                src = append_piece(pack, piece); tris0 += tris_of(src)
                src.transform(Matrix.Translation(Vector((dx, dy, dz))) @ Matrix.Rotation(math.radians(yaw), 4, 'Z'))
                rm = []
                for s in src.materials:
                    nm = s.name.split('.')[0] if s else 'Mat_Concrete_Main'
                    if nm not in names: names.append(nm)
                    rm.append(names.index(nm))
                tmp = bmesh.new(); tmp.from_mesh(src); vm = [bm.verts.new(v.co) for v in tmp.verts]
                for f in tmp.faces:
                    try:
                        nf = bm.faces.new([vm[v.index] for v in f.verts]); nf.material_index = rm[min(f.material_index, len(rm) - 1)] if rm else 0
                    except ValueError:
                        pass
                tmp.free(); bpy.data.meshes.remove(src)
            bm.to_mesh(me); bm.free()
            for nm in names: me.materials.append(bpy.data.materials.get(nm) or bpy.data.materials.new(nm))
            lo, hi = bounds(me); me.transform(Matrix.Translation(-(lo + hi) * 0.5))
            ob = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob)
            dissolve(ob)
            decimate(ob, KIT_TRIS.get(shape, KIT_TRIS_DEFAULT))
            colourise(ob, mats3, unknown, game=True)
            path = os.path.join(KIT_DIR, me.name + '.glb')
            export([ob], path)
            lo, hi = bounds(me)
            rep.append(dict(name=me.name, shape=shape, variant=i, parts=[p[0] for p in parts], tris_before=tris0, tris_after=tris_of(me),
                            size=[round(hi.x - lo.x, 2), round(hi.z - lo.z, 2), round(hi.y - lo.y, 2)], bytes=os.path.getsize(path)))
            done.append(ob)
    for ob in done: bpy.data.objects.remove(ob)


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    mark = argv[argv.index('--mark') + 1] if '--mark' in argv else None
    pack = os.path.splitext(os.path.basename(bpy.data.filepath))[0]
    report = dict(pack=pack, pieces=[], kit=[], unknown_materials=[])
    for o in list(bpy.data.objects):
        if o.type == 'MESH' and (o.name.startswith('UCX_') or any(c.name == 'Collision' for c in o.users_collection)): bpy.data.objects.remove(o)
    for o in list(bpy.data.objects):
        if o.type != 'MESH': bpy.data.objects.remove(o)
    for o in bpy.data.objects:                 # make every mesh single-user so edits stay on their own piece
        if o.data.users > 1: o.data = o.data.copy()
    mats3 = kb_materials(); unknown = set()
    reps = {}
    for o in sorted(bpy.data.objects, key=lambda o: o.name):
        reps[o.name] = dict(old=o.name, base=base_of(o), tris_before=tris_of(o.data), signs=[], signs_detail=[])
    if mark:
        for o in sorted(bpy.data.objects, key=lambda o: o.name):
            rules = SIGNS.get(base_of(o))
            if rules: resign(o, [dict(r, keep=True) for r in rules], True, reps[o.name]['signs_detail'])
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(mark, pack + '-mark.blend'), copy=True)
        return
    for o in sorted(list(bpy.data.objects), key=lambda o: o.name):
        b = base_of(o); rp = reps[o.name]
        if b in SIGNS:
            resign(o, SIGNS[b], False, rp['signs_detail'])
            # the check: run the same rules again on the edited piece; any cluster they still find is lettering left behind
            rp['lettering_left'] = len(resign(o, SIGNS[b], False, [], dry=True))
        if b == 'Hero_UTGL_Megablock': ref_hero_megablock(o, rp)
        if b == 'Mega_01_Cantilever_Arcology': ref_mega(o, rp, 1)
        if b == 'Mega_02_Split_Monolith': ref_mega(o, rp, 2)
    tower = {base_of(o): o for o in bpy.data.objects if o.type == 'MESH' and base_of(o) in ('Rooftop_Olive_Penthouse', 'Cyberpunk_Neon_Signage', 'Rooftop_Crane_Pipe_And_Antennas', 'Rooftop_Steel_Scaffolding_Cage')}
    if len(tower) == 4: ref_tower(tower, reps)
    build_kit(pack, mats3, unknown, report['kit'])
    live = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in live:
        dissolve(o); decimate(o, budget(o.data, base_of(o))); add_pending(o); colourise(o, mats3, unknown)
        nn = new_name(o.name); o.name = nn; o.data.name = nn + '_Mesh'
    for k, rp in reps.items():
        if k.startswith('__'): continue
        o = next((x for x in live if x.name == new_name(k)), None)
        rp['new'] = o.name if o else None; rp['tris_after'] = tris_of(o.data) if o else 0
        rp['renamed'] = rp['new'] != rp['old']
        report['pieces'].append(rp)
    if '__tower__' in reps: report['tower'] = reps['__tower__']
    for o in live:
        w = banned(o.name) or banned(o.data.name)
        if w: raise SystemExit('ASSET-102: a name still carries ' + w + ': ' + o.name)
    out = os.path.join(OUT_DIR, pack, pack + '.glb')
    export(live, out)
    if PENDING: raise SystemExit('ASSET-102: words drawn on meshes that did not export: ' + ', '.join(PENDING))
    report['unknown_materials'] = sorted(unknown)
    report['lettering_left'] = sum(p.get('lettering_left', 0) for p in report['pieces'])
    report['glb_bytes'] = os.path.getsize(out)
    report['tris_before'] = sum(p['tris_before'] for p in report['pieces'] if isinstance(p, dict) and 'tris_before' in p)
    report['tris_after'] = sum(p['tris_after'] for p in report['pieces'] if isinstance(p, dict) and 'tris_after' in p)
    os.makedirs(REPORT_DIR, exist_ok=True)
    json.dump(report, open(os.path.join(REPORT_DIR, pack + '.json'), 'w'), indent=1, sort_keys=True, default=str)
    print('ASSET-102 %s: %d pieces, tris %d -> %d, %d bytes, kit %d, unknown %s' % (pack, len(live), report['tris_before'], report['tris_after'], report['glb_bytes'], len(report['kit']), sorted(unknown)))


main()
