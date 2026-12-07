# Elite arm pass (kr0 2026-12-07: "his arms seem a bit skinny ... improve his look and feel"). Local, 0 CU.
# Bulks the three arm parts across their long axis (-Y from the ball) so they read as heavy armoured mech arms. Only vertex
# positions (and normals, where the GLB has them) are rewritten in place inside the GLB: faces, UVs, texture, materials and the
# triangle count stay byte for byte. Each part keeps its pivot (the ball centre) at the origin and its length, so the elbow
# and the hand land where they did. It runs on the pivoted part GLBs (art/hardlight/meshes/elite/elite-<part>.glb and the
# decimated game copies in unity/Assets/Hardlight/Art/Meshes/Elite/), and refuses a part that is already thickened.
#
#   python thicken.py part upper-arm|forearm|gun-forearm IN.glb OUT.glb   thicken one part
#   python thicken.py points                                              print the BALL / CUP / FIST / MUZZLE rows assemble.py needs after it
#   python thicken.py unpivot ART_DIR SRC_DIR                             write assemble.py's SRC (raw frame) parts from the pivoted ones
#
# What moves (mesh units, pivot frame):
#   upper-arm    x GX (1.45) and z GZ (1.30) about the elbow cup's axis (x 0.2817, z 0.0071); the inner (torso) side of the top
#                half only GXI (1.15) so the plate does not sink into the chest; the pauldron top a further PAULD (1.10) outward.
#                The shoulder ball is untouched (scale ramps to 1 within 1.6 ball radii of the pivot and on the stem side, x < 0.02). The elbow end scales
#                uniformly GC (1.25) about the cup seat, so the cup stays round: cup_r 0.11864 -> 0.1483.
#   forearm      body x and z G (1.38); the ball end scales uniformly GB (1.06) about the pivot: ball_r 0.12457 -> 0.13204.
#   gun-forearm  body x and z G (1.35); ball GB (1.14): ball_r 0.11517 -> 0.13129.
# Elbow ratios at plan scale (upper-arm 0.64, forearm 0.62): left 0.86, right 0.86 (they were 1.02 and 0.94).
#
# The full rebuild, from the parts at git 9ccd6f39c (before this pass), in art/hardlight/meshes/elite:
#   for p in upper-arm forearm gun-forearm; do python fit/thicken.py part $p elite-$p.glb elite-$p.glb; \
#     U=../../../../unity/Assets/Hardlight/Art/Meshes/Elite/elite-$p.glb; python fit/thicken.py part $p $U $U; done
#   python fit/thicken.py unpivot . SRC
#   python fit/assemble.py SRC . "$(cat fit/tweaks.json)"      # tweaks.json: the scales and rest rotations elite.rig.json was built with
#   python fit/preview.py elite-assembled.glb elite-assembled-preview.jpg
#   python fit/gen_cs.py elite.rig.json ../../../../unity/Assets/Hardlight/Runtime/EnemyViews/EliteRigData.g.cs
import sys, json, struct, numpy as np
GX, GZ, GXI, PAULD, GC = 1.45, 1.30, 1.15, 1.10, 1.25
G = {'forearm': 1.38, 'gun-forearm': 1.35}; GB = {'forearm': 1.06, 'gun-forearm': 1.14}
R = {'upper-arm': 0.12687, 'forearm': 0.12457, 'gun-forearm': 0.11517}          # ball radii before this pass
PIV = {'upper-arm': [-0.21359, 0.3407, 0.0], 'forearm': [-0.00037, 0.4062, 0.00951], 'gun-forearm': [-0.0056, 0.38567, -0.00763]}
CUP_RAW, CUP_R = np.array([0.06809, -0.35629, 0.00714]), 0.11864                 # upper-arm.elbow seat (raw frame) and radius before
FIST_RAW, MUZZLE_RAW = np.array([0.0, -0.359, -0.017]), np.array([-0.002, -0.501, -0.004])
def ramp(x, a, b):   # 0 at a, 1 at b, smoothstep
    u = np.clip((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u)
def deform(part, P):
    P = np.asarray(P, float); x, y, z = P[:, 0], P[:, 1], P[:, 2]; Q = P.copy()
    if part == 'upper-arm':
        xc, yc, zc = CUP_RAW - np.array(PIV[part]); r = R[part]
        wb = ramp(np.linalg.norm(P, axis=1), 1.08 * r, 1.6 * r) * ramp(x, 0.02, 0.12)   # 0 on the shoulder ball and its stem side
        e = ramp(y, yc + 0.30, yc + 0.10)                                     # 1 at the elbow end
        top = ramp(y, -0.30, -0.05)                                           # 1 on the pauldron
        gout = GX * (1 + (PAULD - 1) * top); gin = GXI + (GX - GXI) * ramp(y, -0.25, -0.50)
        gx = np.where(x >= xc, gout, gin); gx = gx + (GC - gx) * e; gz = GZ + (GC - GZ) * e; sy = 1 + (GC - 1) * e
        T = np.c_[xc + (x - xc) * gx, yc + (y - yc) * sy, zc + (z - zc) * gz]
        Q = P + wb[:, None] * (T - P)
    else:
        r = R[part]; b = ramp(y, -2.4 * r, -1.2 * r)                          # 1 at the ball end, 0 on the body
        sxz = G[part] + (GB[part] - G[part]) * b; sy = 1 + (GB[part] - 1) * b
        Q = np.c_[x * sxz, y * sy, z * sxz]
    return Q
def glb_read(path):
    b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); o = 20 + n
    m = struct.unpack('<I', b[o:o + 4])[0]; return j, bytearray(b[o + 8:o + 8 + m])
def glb_write(path, j, bn):
    js = json.dumps(j, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4); bn = bytes(bn) + b'\0' * (-len(bn) % 4)
    open(path, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(bn)) + struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(bn), 0x004E4942) + bn)
def acc(j, bn, i):   # a float VEC3 accessor as an array, and a writer
    a = j['accessors'][i]; bv = j['bufferViews'][a['bufferView']]; assert a['componentType'] == 5126 and a['type'] == 'VEC3'
    off = bv.get('byteOffset', 0) + a.get('byteOffset', 0); st = bv.get('byteStride', 12); n = a['count']
    A = np.array([struct.unpack_from('<3f', bn, off + k * st) for k in range(n)], float)
    def put(B):
        for k in range(n): struct.pack_into('<3f', bn, off + k * st, *B[k])
    return A, put
mode = sys.argv[1]
if mode == 'part':
    part, src, dst = sys.argv[2:5]; j, bn = glb_read(src); tris = 0
    for mesh in j['meshes']:
        for pr in mesh['primitives']:
            P, putp = acc(j, bn, pr['attributes']['POSITION'])
            lim = 0.20 if part != 'upper-arm' else 0.47
            if (np.abs(P[:, 0]).max() if part != 'upper-arm' else P[:, 0].max()) > lim: sys.exit(f'{src}: already thickened, start from the parts before this pass')
            Q = deform(part, P)
            if 'NORMAL' in pr['attributes']:   # normals follow the inverse transpose of the deformation's Jacobian (finite differences)
                N, putn = acc(j, bn, pr['attributes']['NORMAL']); h = 1e-4
                J = np.stack([(deform(part, P + h * np.eye(3)[k]) - deform(part, P - h * np.eye(3)[k])) / (2 * h) for k in range(3)], axis=2)
                N2 = np.einsum('nij,nj->ni', np.linalg.inv(J).transpose(0, 2, 1), N); N2 /= np.linalg.norm(N2, axis=1, keepdims=True) + 1e-12; putn(N2.astype(np.float32))
            Q32 = Q.astype(np.float32); putp(Q32); a = j['accessors'][pr['attributes']['POSITION']]
            a['min'] = [float(v) for v in Q32.min(0)]; a['max'] = [float(v) for v in Q32.max(0)]; tris += j['accessors'][pr['indices']]['count'] // 3
    glb_write(dst, j, bn)
    print(part, 'tris', tris, 'bounds', Q.min(0).round(3).tolist(), Q.max(0).round(3).tolist())
elif mode == 'points':
    cupp = CUP_RAW - np.array(PIV['upper-arm'])
    print('CUP upper-arm.elbow seat', (deform('upper-arm', [cupp])[0] + PIV['upper-arm']).round(5).tolist(), 'r', round(CUP_R * GC, 5))
    for p in ('forearm', 'gun-forearm'): print('BALL', p, 'centre', PIV[p], 'r', round(R[p] * GB[p], 5), 'elbow ratio', round(R[p] * GB[p] * 0.62 / (CUP_R * GC * 0.64), 3))
    print('FIST', (deform('forearm', [FIST_RAW - np.array(PIV['forearm'])])[0] + PIV['forearm']).round(4).tolist())
    print('MUZZLE', (deform('gun-forearm', [MUZZLE_RAW - np.array(PIV['gun-forearm'])])[0] + PIV['gun-forearm']).round(4).tolist())
elif mode == 'unpivot':
    import trimesh
    art, out = sys.argv[2].rstrip('/') + '/', sys.argv[3].rstrip('/') + '/'; rig = json.load(open(art + 'elite.rig.json'))
    for g, p in rig['parts'].items():
        m = trimesh.load(art + f'elite-{g}.glb', force='scene').to_geometry(); m.apply_translation(p['pivot_in_raw']); m.export(out + g + '.glb')
