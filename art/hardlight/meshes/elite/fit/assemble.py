# ASSET-075 Elite (Riot Captain) assembly, runbook steps 8-9: seat each part's ball in its parent's cup.
#   python assemble.py SRC_DIR OUT_DIR '{"torso":{"k":0.8}, ...}'
# Frame: glTF, +Y up, the base's face toward +Z, units = base lengths (L). Every part GLB is written with its pivot
# (ball centre; the base: its mesh centre) at the origin; elite.rig.json holds, per instance, its parent, mirror, scale
# and its rest transform in the parent's pivot frame. Joints: ball and cup radii at plan scale and their ratio.
import sys, json, numpy as np, trimesh
from scipy.spatial.transform import Rotation as Rot
SRC, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2].rstrip('/') + '/'
tw = json.loads(sys.argv[3]) if len(sys.argv) > 3 else {}
def kk(p, d): return tw.get(p, {}).get('k', d)
def sink(p, d): return tw.get(p, {}).get('sink', d)
# measured on the decimated parts (fit.py with warden/fit/wj.py; balls after ballscale.py), mesh units.
# 2026-12-07 arm pass (thicken.py): the forearm and gun-forearm balls, the elbow cup, FIST and MUZZLE are the values `thicken.py points` prints.
BALL = {'torso': ([-0.00041, -0.41986, 0.01614], 0.16662, [0, -1, 0]), 'upper-arm': ([-0.21359, 0.3407, 0.0], 0.12687, [-1, 0.15, 0]),
        'forearm': ([-0.00037, 0.4062, 0.00951], 0.13204, [0, 1, 0]), 'thigh': ([0.24734, 0.41998, -0.17222], 0.1768, [1, 0.2, 0]),
        'shin': ([-9e-05, 0.42449, -0.05331], 0.10641, [0, 1, 0]),
        'gun-forearm': ([-0.0056, 0.38567, -0.00763], 0.13129, [0, 1, 0]),   # ASSET-076: the right forearm's riot gun
        'spear': ([-0.005, -0.25, -0.0037], 0.0, [0, 1, 0])}                  # no ball: its pivot is the grip, held in the left fist
FIST = [0.0001, -0.359, -0.0271]        # the left fist's centre in the forearm mesh: where the spear's grip sits
MUZZLE = [-0.0007, -0.501, -0.0027]   # the gun's barrel mouths in the gun-forearm mesh
CUP = {'base.waist': ([0.00633, 0.20139, 0.09906], 0.16617, [0, 1, 0]),
       'base.hip_f': ([0.208, 0.068, 0.152], 0.0897, [1, 0, 0]), 'base.hip_r': ([0.19152, 0.04429, -0.24], 0.0897, [1, 0, 0]),
       'torso.shoulder': ([0.258, 0.078, 0.02], 0.106, [1, 0, 0]),
       'upper-arm.elbow': ([0.06809, -0.35629, 0.00714], 0.1483, [0, -1, 0]), 'thigh.knee': ([0.00483, -0.39371, 0.01322], 0.15509, [0, -1, 0])}
K = {'base': 1.0, 'torso': kk('torso', 0.8), 'upper-arm': kk('upper-arm', 0.55), 'forearm': kk('forearm', 0.45), 'thigh': kk('thigh', 0.38), 'shin': kk('shin', 0.5),
     'gun-forearm': kk('forearm', 0.45), 'spear': kk('spear', 1.45)}
R_ = lambda e: Rot.from_euler('xyz', e, degrees=True).as_matrix()
def M(R=np.eye(3), t=(0, 0, 0), s=1.0, mirror=False):
    T = np.eye(4); S = np.diag([-s if mirror else s, s, s]); T[:3, :3] = R @ S; T[:3, 3] = t; return T
def mirx(v): return np.array([-v[0], v[1], v[2]])
# instances: name, glb, parent, mirror, world-rest rotation (euler deg, before mirror), cup (on parent), side
L = []
def inst(name, glb, parent, mirror, rot, cup_key, side, extra=(0, 0, 0)):
    L.append(dict(name=name, glb=glb, parent=parent, mirror=mirror, rot=rot, cup=cup_key, side=side, extra=extra))
inst('base', 'base', None, False, (0, 0, 0), None, 0)
inst('torso', 'torso', 'base', False, tw.get('torso', {}).get('rot', (0, 0, 0)), 'base.waist', 0)
for sd, nm in ((1, 'r'), (-1, 'l')):
    m = sd < 0
    inst('upper_arm_' + nm, 'upper-arm', 'torso', m, tw.get('upper-arm', {}).get('rot', (0, 0, 8)), 'torso.shoulder', sd)
    inst('forearm_' + nm, 'gun-forearm' if sd > 0 else 'forearm', 'upper_arm_' + nm, m, tw.get('forearm', {}).get('rot', (-10, 0, 4)), 'upper-arm.elbow', sd)
    for fr in ('f', 'r'):
        inst(f'thigh_{fr}{nm}', 'thigh', 'base', m, tw.get('thigh', {}).get('rot', (0, 90, 0)), 'base.hip_' + fr, sd)
        inst(f'shin_{fr}{nm}', 'shin', f'thigh_{fr}{nm}', m, tw.get('shin', {}).get('rot', (0, 0, 0)), 'thigh.knee', sd)
inst('spear', 'spear', 'forearm_l', False, (0, 0, 0), None, -1)
W = {}; joints = []
def world_point(name, p):   # a point in instance `name`'s mesh frame -> body frame
    return (W[name] @ np.r_[p, 1])[:3]
for it in L:
    g = it['glb']; k = K[g]; sd = it['side']
    if it['parent'] is None: W[it['name']] = M(); it['pivot'] = [0, 0, 0]; continue
    if g == 'spear':   # upright in the body frame, its grip at the left fist
        fist = world_point(it['parent'], np.array(FIST)); A = M(R_(tw.get('spear', {}).get('rot', (0, 0, 0))), (0, 0, 0), k)
        T = A.copy(); T[:3, 3] = fist + np.array(tw.get('spear', {}).get('off', (-0.06, 0, 0.07))) - (A @ np.r_[BALL['spear'][0], 1])[:3]; W[it['name']] = T; continue   # a little out and forward of the fist, so the pauldron does not hide it
    par = next(q for q in L if q['name'] == it['name'] and True)
    pglb = next(q for q in L if q['name'] == it['parent'])['glb']
    cp, cr, cax = CUP[it['cup']]
    cp = np.array(cp); cax = np.array(cax, float)
    if sd < 0 and it['cup'].startswith(('base.hip', 'torso.shoulder')): cp = mirx(cp); cax = mirx(cax)
    # cup seat and axis in the body frame (a mirrored parent mirrors its own mesh, so its cup is already on the right side)
    seat = world_point(it['parent'], cp); axw = W[it['parent']][:3, :3] @ cax; axw /= np.linalg.norm(axw)
    bc, br, bax = BALL[g]; bc = np.array(bc)
    Rw = R_(it['rot'])
    if sd < 0: Rw = np.diag([-1, 1, 1]) @ Rw @ np.diag([-1, 1, 1])   # mirror the rest rotation
    A = M(Rw, (0, 0, 0), k, sd < 0)
    bw = (A @ np.r_[bc, 1])[:3]
    sk = sink(g, 0.35)   # the ball centre sits this many ball radii inside the cup, along the cup axis
    t = seat - axw * sk * br * k - bw
    T = A.copy(); T[:3, 3] = t; W[it['name']] = T
    pr = W[it['parent']][:3, :3]; ps = np.linalg.norm(pr[:, 1])
    joints.append(dict(joint=it['cup'] + ('_l' if sd < 0 else ('_r' if sd > 0 else '')), child=it['name'], ball_r=round(br * k, 4), cup_r=round(cr * ps, 4), ratio=round(br * k / (cr * ps), 2)))
# ground: lowest shin vertex
meshes = {g: trimesh.load(SRC + g + '.glb', force='scene').to_geometry() for g in K}
low = min((trimesh.transform_points(meshes[it['glb']].vertices, W[it['name']])[:, 1].min()) for it in L if it['glb'] != 'spear')   # the hooves stand on the ground; the spear's butt may hang lower and is lifted below
top = max((trimesh.transform_points(meshes[it['glb']].vertices, W[it['name']])[:, 1].max()) for it in L)
# write pivoted part GLBs (pivot = ball centre; base: unchanged) and the rig
rig = dict(units='base lengths (glTF frame, +Y up, face +Z)', ground_y=round(float(low), 5), height=round(float(top - low), 5), parts={}, instances=[], joints=joints)
for g in K:
    piv = np.zeros(3) if g == 'base' else np.array(BALL[g][0])
    mm = meshes[g].copy(); mm.apply_translation(-piv); mm.export(OUT + f'elite-{g}.glb')
    rig['parts'][g] = dict(glb=f'elite-{g}', pivot_in_raw=np.round(piv, 5).tolist(), ball_r=None if g in ('base', 'spear') else BALL[g][1], tris=int(len(mm.faces)))
rig['sockets'] = dict(gun_muzzle=dict(part='forearm_r', position=np.round(np.array(MUZZLE) - np.array(BALL['gun-forearm'][0]), 5).tolist(), note='in the gun-forearm pivot frame, mesh units (multiply by the part scale); fires along -Y'))
def pivot_of(name):
    it = next(q for q in L if q['name'] == name); g = it['glb']
    piv = np.zeros(3) if g == 'base' else np.array(BALL[g][0])
    Wm = W[name]; R = Wm[:3, :3] / np.linalg.norm(Wm[:3, 1]); R = R @ np.diag([-1, 1, 1]) if it['mirror'] else R
    F = np.eye(4); F[:3, :3] = R; F[:3, 3] = (Wm @ np.r_[piv, 1])[:3]; return F, it
for it in L:
    F, _ = pivot_of(it['name'])
    loc = F if it['parent'] is None else np.linalg.inv(pivot_of(it['parent'])[0]) @ F
    if it['parent'] is None: loc = loc.copy(); loc[1, 3] -= low      # the root stands its feet on y = 0
    rig['instances'].append(dict(name=it['name'], glb=f"elite-{it['glb']}", parent=it['parent'], mirror=bool(it['mirror']), scale=round(float(K[it['glb']]), 5),
        position=np.round(loc[:3, 3], 5).tolist(), rotation=np.round(Rot.from_matrix(loc[:3, :3]).as_quat(), 5).tolist(),
        world_pivot=np.round(F[:3, 3] - [0, low, 0], 5).tolist()))
json.dump(rig, open(OUT + 'elite.rig.json', 'w'), indent=1)
sc = trimesh.Scene()
for it in L:
    g = it['glb']; mm = meshes[g].copy(); T = W[it['name']].copy(); T[1, 3] -= low; sc.add_geometry(mm, node_name=it['name'], transform=T)
sc.export(OUT + 'elite-assembled.glb')
print(json.dumps(dict(ground=round(float(low), 3), height=round(float(top - low), 3), joints=joints)))
