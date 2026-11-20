"""Render the housing set preview (set h, ASSET-083): one tile per piece (LOD0 left, LOD1 right), a tenement and a workshop block.

  blender -b -P art/hardlight/kit/foundry/blender/preview_housing.py -- --out /tmp/hprev
  python3 art/hardlight/kit/foundry/blender/preview_housing.py --compose /tmp/hprev      # preview/housing-sheet.png

Same unlit role shader as preview.py (atlas value times the role colour, a fixed fake light, Freestyle ink, back faces magenta),
on the H atlas. Preview colourways only (the implementer maps the roles from section 13's palette words): tenement Rust mass with a
dark trim, a workshop block Ochre mass with Rust trim and AwnTeal shutters and awnings; glow the kit amber #ffb82a (working).
"""
import math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
COLOURS = {
    'tenement': dict(MASS='#9a5b43', TRIM='#4e3a33', GLOW='#ffb82a', GLASS='#1d2740'),
    'workshop': dict(MASS='#b58a4f', TRIM='#7a4632', GLOW='#ffb82a', GLASS='#1d2740'),
    'teal':     dict(MASS='#b58a4f', TRIM='#2f8f9c', GLOW='#ffb82a', GLASS='#1d2740'),
    'tealT':    dict(MASS='#9a5b43', TRIM='#2f8f9c', GLOW='#ffb82a', GLASS='#1d2740'),
}


def compose(src):
    import json
    from PIL import Image, ImageDraw, ImageFont
    T = {k: v for k, v in json.load(open(os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'pieces.json'))).items() if v.get('set') == 'h'}
    COLS, TILE, LABEL = 5, 360, 44
    font = big = None
    for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', '/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf'):
        if os.path.exists(f): font = ImageFont.truetype(f, 15); big = ImageFont.truetype(f, 20); break
    if font is None: font = big = ImageFont.load_default()
    street = Image.open(os.path.join(src, 'assembly-street.png')); high = Image.open(os.path.join(src, 'assembly-high.png'))
    W = COLS * TILE; aw = W // 2
    street = street.resize((aw, aw * street.height // street.width)); high = high.resize((aw, aw * high.height // high.width))
    rows = (len(T) + COLS - 1) // COLS
    sheet = Image.new('RGB', (W, 40 + street.height + rows * (TILE + LABEL) + 10), (244, 236, 220))
    d = ImageDraw.Draw(sheet)
    d.text((12, 10), 'Foundry kit, housing set h r1 (ASSET-083, review): tenement Rust, workshop Ochre with AwnTeal; LOD0 left, LOD1 right; from Quaternius (CC0), rebuilt', fill=(20, 20, 30), font=big)
    sheet.paste(street, (0, 40)); sheet.paste(high, (aw, 40))
    y0 = 40 + street.height
    for i, (key, t) in enumerate(T.items()):
        r, c = divmod(i, COLS); x, y = c * TILE, y0 + r * (TILE + LABEL)
        p = os.path.join(src, 'tile-%s.png' % t['id'])
        if os.path.exists(p): sheet.paste(Image.open(p).resize((TILE, TILE)), (x, y))
        tag = ' (variant of %s)' % t['variant_of'] if t.get('variant_of') else ''
        d.text((x + 8, y + TILE + 3), t['id'] + tag, fill=(20, 20, 30), font=font)
        size = '%g x %g' % (t['w'], t['h']) + (' x %g deep' % t['depth'] if t.get('roof') else ', relief %g' % t['relief'])
        d.text((x + 8, y + TILE + 22), '%s   tri %d / %s' % (size, t['tri0'], t['tri1'] if t['tri1'] else '-'), fill=(70, 70, 80), font=font)
    out = os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'preview', 'housing-sheet.png')
    os.makedirs(os.path.dirname(out), exist_ok=True)
    sheet.save(out, optimize=True)
    print('wrote', os.path.relpath(out, REPO), sheet.size)


if '--compose' in sys.argv:
    compose(sys.argv[sys.argv.index('--compose') + 1])
    sys.exit(0)

import bpy
sys.path.insert(0, HERE)
import build_housing as H          # sets the H strip table on kit_common
import kit_common as K
from preview import scene_setup, camera, srgb

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = argv[argv.index('--out') + 1] if '--out' in argv else '/tmp/hprev'
os.makedirs(OUT, exist_ok=True)
ATLAS = os.path.join(REPO, 'art', 'hardlight', 'kit', 'foundry', 'foundry-kit-h-trim.jpg')


def material(name, MASS, TRIM, GLOW, GLASS):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; Lk = nt.links.new
    out = N('ShaderNodeOutputMaterial'); em = N('ShaderNodeEmission')
    ca = N('ShaderNodeVertexColor'); ca.layer_name = 'Color'
    sep = N('ShaderNodeSeparateColor'); Lk(ca.outputs['Color'], sep.inputs['Color'])
    def rgb(h):
        n = N('ShaderNodeRGB'); n.outputs[0].default_value = srgb(h); return n.outputs[0]
    def mix(fac, a, b, blend='MIX'):
        n = N('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = blend
        if isinstance(fac, float): n.inputs['Factor'].default_value = fac
        else: Lk(fac, n.inputs['Factor'])
        Lk(a, n.inputs[6]); Lk(b, n.inputs[7]); return n.outputs[2]
    c = mix(sep.outputs['Red'], rgb(GLASS), rgb(MASS))
    c = mix(sep.outputs['Green'], c, rgb(TRIM))
    c = mix(sep.outputs['Blue'], c, rgb(GLOW))
    tex = N('ShaderNodeTexImage'); tex.image = bpy.data.images.load(ATLAS); tex.interpolation = 'Linear'
    uv = N('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; Lk(uv.outputs['UV'], tex.inputs['Vector'])
    c = mix(1.0, c, tex.outputs['Color'], 'MULTIPLY')
    geo = N('ShaderNodeNewGeometry'); dot = N('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
    Lk(geo.outputs['Normal'], dot.inputs[0]); dot.inputs[1].default_value = (-0.45, -0.6, 0.66)
    mr = N('ShaderNodeMapRange'); Lk(dot.outputs['Value'], mr.inputs['Value'])
    mr.inputs['From Min'].default_value = -1; mr.inputs['To Min'].default_value = 0.55; mr.inputs['To Max'].default_value = 1.08
    shade = N('ShaderNodeMix'); shade.data_type = 'RGBA'; Lk(sep.outputs['Blue'], shade.inputs['Factor'])
    sh = N('ShaderNodeCombineColor')
    for k in ('Red', 'Green', 'Blue'): Lk(mr.outputs['Result'], sh.inputs[k])
    Lk(sh.outputs['Color'], shade.inputs[6]); shade.inputs[7].default_value = (1.25, 1.25, 1.25, 1)
    c = mix(1.0, c, shade.outputs[2], 'MULTIPLY')
    c = mix(geo.outputs['Backfacing'], c, rgb('#ff00ff'))
    Lk(c, em.inputs['Color']); Lk(em.outputs['Emission'], out.inputs['Surface'])
    return m


def place(p, ox, oy, oz=0.0, sy=1.0, mat=None, rotz=0.0):
    """Piece space (x along, y up, z out) to Blender: x, -z, y. rotz turns the piece about its pivot (a side face)."""
    ob = p.to_object(p.id)
    ob.location = (ox, -oz, oy); ob.scale = (1, 1, sy); ob.rotation_euler = (0, 0, rotz)
    ob.data.materials.append(mat)
    return ob


def tiles(mats):
    sc = scene_setup((560, 560))
    for pid, fn in H.PIECES.items():
        K.clear_scene()
        p0 = fn(0); p1 = fn(1)
        mat = mats['teal'] if pid in ('bay-shutter', 'canopy') else mats['tenement']
        roof = p0.roof
        gap = 1.0 + 0.3 * p0.w
        place(p0, 0, 0, mat=mat)
        if p1: place(p1, p0.w + gap, 0, mat=mat)
        span = p0.w * (2 if p1 else 1) + (gap if p1 else 0)
        size = max(span, p0.h * (1.0 if not roof else 1.6), (p0.depth or 0) * 0.9, p0.relief * 1.4 if p0.relief > 1 else 0)
        tgt = (span / 2, -(p0.depth or p0.relief) / 2, p0.h / 2)
        camera(sc, tgt, 60, size * 1.1, yaw=-24 if not roof else -30, pitch=14 if not roof else 40)
        sc.render.filepath = os.path.join(OUT, 'tile-%s.png' % pid)
        bpy.ops.render.render(write_still=True)


def solid(name, loc, scale, hexc):
    import bmesh
    me = bpy.data.meshes.new(name); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    ob.location = loc; ob.scale = scale
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = srgb(hexc); b.inputs['Emission Color'].default_value = srgb(hexc); b.inputs['Emission Strength'].default_value = 1.0
    me.materials.append(m)


def assembly(mats):
    """A tenement (corner piers, a shop base under canopies, five 3 m floors of windows and a boarded course, a fire escape, the
    parapet, the roof deck) and, beside it, a two-floor workshop block with AwnTeal shutters."""
    sc = scene_setup((1600, 900))
    K.clear_scene()
    sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = srgb('#4a4f7e')
    P = H.PIECES
    T, Wm, Tl, TlT = mats['tenement'], mats['workshop'], mats['teal'], mats['tealT']
    # tenement: 3 m corners, 3 bays (18 m face), base 4 + 5 floors x 3 + top band 4 = 23, parapet to 24
    x0, nb, floors = 0.0, 3, 5
    Ht = 4 + 3 * floors + 4
    for x in (x0, x0 + 3 + 4 * nb):
        place(P['corner-pier-3'](0), x, 0, sy=Ht / 16.0, mat=T)
    base = ['bay-workshop-front', 'bay-shutter', 'bay-workshop-front']
    for i in range(nb):
        bx = x0 + 3 + 4 * i
        place(P[base[i]](0), bx, 0, mat=Tl if base[i] == 'bay-shutter' else T)
        if base[i] == 'bay-workshop-front': place(P['canopy'](0), bx, 2.55, mat=TlT)
        for f in range(floors):
            pid = 'bay-plated' if (f == 2 and i != 1) else 'bay-window'
            place(P[pid](0), bx, 4 + 3 * f, mat=T)
            if i == 2 and f >= 1: place(P['fire-escape'](0), bx, 4 + 3 * f, mat=T)
        place(P['bay-blank'](0), bx, 4 + 3 * floors, sy=4 / 3.0, mat=T)
    for k in range(int((6 + 4 * nb) / 4) + 1):
        place(P['parapet'](0), x0 + 4 * k, Ht, mat=T).scale = (min(1.0, (6 + 4 * nb - 4 * k) / 4.0), 1, 1)
    # roof deck behind the parapet
    for i in range(4):
        for j in range(4):
            place(P['parapet-deck'](0), x0 + 4 * i + 1, Ht + 0.01, oz=-(4 * j + 4.5), mat=T)
    solid('tenement', (x0 + (6 + 4 * nb) / 2, 9.03, Ht / 2), (6 + 4 * nb - 0.02, 18, Ht - 0.02), '#5a3a33')
    # workshop block: 2 m corners, 3 bays, base 4 + 2 floors + top band 4 = 14
    x1 = x0 + 6 + 4 * nb + 4
    Hw = 4 + 3 * 2 + 4
    for x in (x1, x1 + 2 + 4 * 3):
        place(P['corner-pier-2'](0), x, 0, sy=Hw / 16.0, mat=Wm)
    for i in range(3):
        bx = x1 + 2 + 4 * i
        place(P['bay-shutter' if i != 1 else 'bay-workshop-front'](0), bx, 0, mat=Tl if i != 1 else Wm)
        if i == 1: place(P['canopy'](0), bx, 2.55, mat=Tl)
        for f in range(2):
            place(P['bay-window' if (i + f) % 2 == 0 else 'bay-blank'](0), bx, 4 + 3 * f, mat=Wm)
        place(P['bay-blank'](0), bx, 10, sy=4 / 3.0, mat=Wm)
    for k in range(4):
        place(P['parapet'](0), x1 + 4 * k, Hw, mat=Wm)
    for i in range(4):
        for j in range(4):
            place(P['parapet-deck'](0), x1 + 4 * i, Hw + 0.01, oz=-(4 * j + 4.5), mat=Wm)
    solid('workshop', (x1 + 8, 9.03, Hw / 2), (15.98, 18, Hw - 0.02), '#6b5338')
    solid('street', (14, -10, -0.05), (80, 24, 0.1), '#3d3f5e')
    camera(sc, (17, 4, 9), 46, None, yaw=-28, pitch=8)
    sc.render.filepath = os.path.join(OUT, 'assembly-street.png'); bpy.ops.render.render(write_still=True)
    camera(sc, (17, 8, 14), 70, None, yaw=-36, pitch=34)
    sc.render.filepath = os.path.join(OUT, 'assembly-high.png'); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    mats = {k: material('h-' + k, **v) for k, v in COLOURS.items()}
    if '--no-tiles' not in argv: tiles(mats)
    if '--no-assembly' not in argv: assembly(mats)
