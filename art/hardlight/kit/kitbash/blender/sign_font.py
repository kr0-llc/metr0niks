"""ASSET-101 r2: the Undercity sign words and their glyph shapes, baked from Noto Sans CJK HK Bold (OFL) by headless Blender 5.3.

    blender -b --python art/hardlight/kit/kitbash/blender/sign_font.py [-- --font PATH.ttc --face 4]

kr0 (Review Desk, 2026-11-22, ASSET-101 r1 fix): "This doesn't matter so much I rather have Chinese or English words." The words are the
lore-writer's list (content/text/_proposed/2026-11-22-undercity-sign-words.json: English at most 10 characters, traditional Chinese at
most 4, by shop kind). This script reads the list, takes every character it uses plus A-Z, 0-9 and a little punctuation, and writes

    unity/Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json

with the words (kind, en, zh, flagged) and each character's filled outline as flat triangles in 1/1000 em (pen origin, baseline y = 0),
its advance and its box. No font file ships: the game draws the triangles on the neon material (UndercityDressing, SignText) and
resign.py draws the same triangles on the kit signs, so the look is the same in both and nothing depends on an OS font (the web build
has none). The font's licence is beside the file it was baked from: unity/Assets/Hardlight/Runtime/Resources/Undercity/OFL-NotoSansCJK.txt.

Same list and font, same bytes out. The TTC face is cut out to a temp OTF (Blender loads a collection's first face only; face 4 is HK).
"""
import bpy, bmesh, sys, os, json, struct, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..', '..'))
WORDS = os.path.join(REPO, 'content', 'text', '_proposed', '2026-11-22-undercity-sign-words.json')
WAYS = os.path.join(REPO, 'content', 'text', '_proposed', '2026-12-06-undercity-wayfinding-words.json')   # the wayfinding signs under the transit deck (kind 'way': UcSignFont.Way, never a shop sign)
OUT = os.path.join(REPO, 'unity', 'Assets', 'Hardlight', 'Runtime', 'Resources', 'Undercity', 'sign-words.json')
FONT, FACE = '/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc', 4
KINDS = ['food', 'repair', 'bar', 'clinic', 'pawn', 'hotel', 'market', 'crew']
EXTRA = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 -\'.&'
RES, RES_LATIN = 2, 4   # curve steps per outline segment: CJK strokes are nearly all straight; Latin bowls (O, 0, R) need more


def ttc_face(src, idx, out):
    """Cuts face idx of a TrueType/OpenType collection out to a standalone font file (tables copied, offsets rewritten)."""
    d = open(src, 'rb').read()
    if d[:4] != b'ttcf': open(out, 'wb').write(d); return d
    off = struct.unpack('>I', d[12 + 4 * idx:16 + 4 * idx])[0]
    num = struct.unpack('>H', d[off + 4:off + 6])[0]
    recs = [struct.unpack('>4sIII', d[off + 12 + 16 * i:off + 28 + 16 * i]) for i in range(num)]
    dirs, body, pos = bytearray(), bytearray(), 12 + 16 * num
    for tag, cs, o, ln in recs:
        dirs += struct.pack('>4sIII', tag, cs, pos + len(body), ln)
        body += d[o:o + ln] + b'\0' * ((4 - ln % 4) % 4)
    b = bytes(d[off:off + 12]) + bytes(dirs) + bytes(body)
    open(out, 'wb').write(b)
    return b


def tables(f):
    num = struct.unpack('>H', f[4:6])[0]
    return {f[12 + 16 * i:16 + 16 * i].decode('latin-1'): struct.unpack('>II', f[20 + 16 * i:28 + 16 * i]) for i in range(num)}


def metrics(f):
    """units per em, cap height, the copyright string, and an advance(char) from cmap + hmtx."""
    t = tables(f)
    ho = t['head'][0]; upm = struct.unpack('>H', f[ho + 18:ho + 20])[0]
    oo = t['OS/2'][0]; cap = struct.unpack('>h', f[oo + 88:oo + 90])[0]
    hh = t['hhea'][0]; nhm = struct.unpack('>H', f[hh + 34:hh + 36])[0]
    hm = t['hmtx'][0]
    co = t['cmap'][0]; n = struct.unpack('>H', f[co + 2:co + 4])[0]
    sub = None
    for i in range(n):
        pid, eid, so = struct.unpack('>HHI', f[co + 4 + 8 * i:co + 12 + 8 * i])
        fmt = struct.unpack('>H', f[co + so:co + so + 2])[0]
        if fmt == 12 and pid in (0, 3): sub = co + so
    groups = []
    ng = struct.unpack('>I', f[sub + 12:sub + 16])[0]
    for i in range(ng): groups.append(struct.unpack('>III', f[sub + 16 + 12 * i:sub + 28 + 12 * i]))

    def gid(ch):
        c = ord(ch)
        for a, b, g in groups:
            if a <= c <= b: return g + c - a
        return 0

    def adv(ch):
        g = min(gid(ch), nhm - 1)
        return struct.unpack('>H', f[hm + 4 * g:hm + 4 * g + 2])[0]

    no = t['name'][0]; cnt, so = struct.unpack('>HH', f[no + 2:no + 6]); copy = ''
    for i in range(cnt):
        pid, eid, lid, nid, ln, o = struct.unpack('>HHHHHH', f[no + 6 + 12 * i:no + 18 + 12 * i])
        if nid == 0 and pid == 3 and lid == 0x409: copy = f[no + so + o:no + so + o + ln].decode('utf-16-be'); break
    return upm, cap, copy, adv, gid


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    font = argv[argv.index('--font') + 1] if '--font' in argv else FONT
    face = int(argv[argv.index('--face') + 1]) if '--face' in argv else FACE
    src = json.load(open(WORDS, encoding='utf-8'))
    words = []
    for k in KINDS:
        for e in src['kinds'][k]:
            words.append(dict(kind=k, en=e['en'], zh=e['zh'], flagged='flag' in e))
    if os.path.exists(WAYS):   # 2026-12-06: the ads takeover's wayfinding words, after every shop word (the shop list's order and count never move)
        for e in json.load(open(WAYS, encoding='utf-8'))['kinds']['way']:
            words.append(dict(kind='way', en=e['en'], zh=e['zh'], flagged='flag' in e))
    chars = sorted(set(EXTRA) | set(''.join(w['en'] + w['zh'] for w in words)))
    tmp = os.path.join(tempfile.mkdtemp(), 'face.otf')
    f = ttc_face(font, face, tmp)
    upm, cap, copy, adv, gid = metrics(f)
    missing = [c for c in chars if c != ' ' and gid(c) == 0]
    if missing: raise SystemExit('sign_font: the font has no glyph for ' + ''.join(missing))
    bf = bpy.data.fonts.load(tmp)
    # Blender's text size 1 is not 1 em: measure H's cap against the font's cap height to get the scale
    def outline(ch):
        cu = bpy.data.curves.new('t', 'FONT'); cu.body = ch; cu.font = bf; cu.size = 1.0; cu.resolution_u = RES if ord(ch) >= 0x2E80 else RES_LATIN; cu.fill_mode = 'BOTH'
        ob = bpy.data.objects.new('t', cu); bpy.context.scene.collection.objects.link(ob)
        dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg); me = ev.to_mesh()
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bm.verts.index_update()
        vs = [(v.co.x, v.co.y) for v in bm.verts]
        ts = []
        for fc in bm.faces:
            a, b, c = (v.index for v in fc.verts)
            # counter-clockwise seen from +z (the face's front)
            (ax, ay), (bx, by), (cx, cy) = vs[a], vs[b], vs[c]
            if (bx - ax) * (cy - ay) - (by - ay) * (cx - ax) < 0: b, c = c, b
            ts += [a, b, c]
        bm.free(); ev.to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.curves.remove(cu)
        return vs, ts
    hv, _ = outline('H')
    scale = (cap / upm) / max(y for x, y in hv)        # Blender units to em
    glyphs = []
    for ch in chars:
        g = dict(c=ch, adv=adv(ch), v=[], t=[], box=[0, 0, 0, 0])
        if ch != ' ':
            vs, ts = outline(ch)
            q = [(round(x * scale * 1000), round(y * scale * 1000)) for x, y in vs]
            g['v'] = [c for p in q for c in p]; g['t'] = ts
            g['box'] = [min(p[0] for p in q), min(p[1] for p in q), max(p[0] for p in q), max(p[1] for p in q)]
        glyphs.append(g)
    out = dict(source='ASSET-101 r2: baked by art/hardlight/kit/kitbash/blender/sign_font.py from the words in content/text/_proposed/2026-11-22-undercity-sign-words.json',
               font='Noto Sans CJK HK Bold (SIL Open Font License 1.1; ' + copy.strip() + ')', capHeight=cap, words=words, glyphs=glyphs)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, 'w', encoding='utf-8') as fo:
        fo.write(json.dumps(out, ensure_ascii=False, separators=(',', ':')))
    tris = sum(len(g['t']) // 3 for g in glyphs)
    print('ASSET-101 sign_font: %d words, %d glyphs, %d triangles, %d bytes -> %s' % (len(words), len(glyphs), tris, os.path.getsize(OUT), OUT))


main()
