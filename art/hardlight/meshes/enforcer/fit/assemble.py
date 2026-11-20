# ASSET-080 Enforcer (the Interceptor) assembly, runbook steps 8-9: seat each part's ball in its parent's cup.
#   python assemble.py SRC_DIR OUT_DIR ['{"arm_out":10,"leg_out":3,"yaw":{"thigh":0}}']
# Frame: glTF, +Y up, the body faces +Z, units = metres, feet on y = 0, about 8 m tall.
# Joint numbers were measured on the decimated parts (fit with warden/fit/wj.py; balls after elite/fit/ballscale.py):
# torso waist ball x2.2, upper-arm shoulder ball x1.5, forearm elbow ball x0.55. Hip cups are not modelled by Trellis
# (the hips image hid them under the tabard), so the hip seats sit under the pelvis block at x = +-0.2.
# Writes enforcer-<part>.glb (pivot = ball centre at the origin; torso: waist ball; wing: root plate; lance: grip),
# enforcer.rig.json (per instance: parent, mirror, scale, rest transform in the parent's pivot frame, world pivot) and
# enforcer-assembled.glb.
import sys, json, numpy as np, trimesh
from scipy.spatial.transform import Rotation as Rot
SRC, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2].rstrip('/') + '/'
tw = json.loads(sys.argv[3]) if len(sys.argv) > 3 else {}
H = 8.0
K = {'torso': 0.36 * H / (0.499 + 0.517), 'pelvis': 0.28 * H / (0.358 + 0.48), 'upper-arm': 0.21 * H / (0.327 + 0.363),
     'forearm': 0.24 * H / (0.226 + 0.5), 'thigh': 0.24 * H / (0.435 + 0.372), 'shin': 0.32 * H / (0.441 + 0.5),
     'wing': 0.32 * H, 'lance': 0.5 * H}
for p, v in tw.get('k', {}).items(): K[p] *= v
BALL = {'torso': ([-0.00049, -0.51697, 0.01577], 0.14419), 'upper-arm': ([0.2018, 0.32684, 0.00025], 0.08265),
        'forearm': ([-0.00184, 0.22639, -0.00601], 0.05742), 'thigh': ([-0.00024, 0.43527, -0.00013], 0.0659),
        'shin': ([-0.04574, 0.44085, 0.00064], 0.06053), 'pelvis': ([-0.00226, 0.35844, 0.00184], 0.0),
        'wing': ([-0.33, -0.45, 0.0], 0.0), 'lance': ([0.0, -0.40, 0.0], 0.0)}
CUP = {'torso.shoulder': ([0.292, 0.087, 0.004], 0.0744, [1, 0, 0]), 'pelvis.waist': ([-0.00226, 0.35844, 0.00184], 0.26244, [0, 1, 0]),
       'pelvis.hip': ([0.2, 0.0, 0.0], 0.07, [0, -1, 0]), 'upper-arm.elbow': ([-0.0085, -0.36285, 0.0002], 0.05067, [0, -1, 0]),
       'thigh.knee': ([-0.00087, -0.372, -0.01268], 0.08373, [0, -1, 0])}
WING_ROOT = [0.17, 0.30, -0.22]     # back mounting plate on the torso (mesh units), mirrored for the left wing
HAND = [0.0, -0.40, 0.0]            # grip centre in the forearm mesh
def Rz(d): return Rot.from_euler('z', d, degrees=True).as_matrix()
def Ry(d): return Rot.from_euler('y', d, degrees=True).as_matrix()
def Rx(d): return Rot.from_euler('x', d, degrees=True).as_matrix()
def T(R=np.eye(3), t=(0, 0, 0), s=1.0, mirror=False):
    M = np.eye(4); M[:3, :3] = R @ np.diag([-s if mirror else s, s, s]); M[:3, 3] = t; return M
def P(M, p): return (M @ np.r_[p, 1])[:3]
W, L, joints = {}, [], []
def place(name, glb, parent, R, mirror, anchor_world, pivot_local):
    A = T(R, (0, 0, 0), K[glb], mirror); A[:3, 3] = anchor_world - P(A, np.array(pivot_local)); W[name] = A
    L.append(dict(name=name, glb=glb, parent=parent, mirror=mirror, pivot=pivot_local))
def seat(cup_key, parent, side):
    c, r, ax = CUP[cup_key]; c = np.array(c, float)
    if side < 0 and cup_key.startswith(('torso.shoulder', 'pelvis.hip')): c[0] = -c[0]
    return P(W[parent], c), r * np.linalg.norm(W[parent][:3, 1])
sink = tw.get('sink', 0.3)
place('torso', 'torso', None, np.eye(3), False, np.zeros(3), BALL['torso'][0])
pc = np.array(CUP['pelvis.waist'][0]); place('pelvis', 'pelvis', 'torso', np.eye(3), False, np.array([0, tw.get('waist_up', 0.35), 0]), pc)
joints.append(dict(joint='waist', ball_r=round(BALL['torso'][1] * K['torso'], 3), cup_r=round(CUP['pelvis.waist'][1] * K['pelvis'], 3)))
ya = tw.get('yaw', {})
for sd, nm in ((1, 'l'), (-1, 'r')):     # +X is the body's left (it faces +Z)
    m = sd > 0                            # the arm mesh's ball points +X: mirror it on the +X side so the ball points in
    s_w, cr = seat('torso.shoulder', 'torso', sd)
    R = Rz(sd * tw.get('arm_out', 10)) @ Ry(ya.get('arm', 0) * sd)
    place('upper_arm_' + nm, 'upper-arm', 'torso', R, m, s_w - np.array([sd, 0, 0]) * sink * BALL['upper-arm'][1] * K['upper-arm'], BALL['upper-arm'][0])
    joints.append(dict(joint='shoulder_' + nm, ball_r=round(BALL['upper-arm'][1] * K['upper-arm'], 3), cup_r=round(cr, 3)))
    e_w, cr = seat('upper-arm.elbow', 'upper_arm_' + nm, sd)
    R2 = Rz(sd * tw.get('arm_out', 10)) @ Ry(ya.get('forearm', 0) * sd)
    place('forearm_' + nm, 'forearm', 'upper_arm_' + nm, R2, False, e_w + R2 @ np.array([0, 1, 0]) * sink * BALL['forearm'][1] * K['forearm'] * 0, BALL['forearm'][0])
    joints.append(dict(joint='elbow_' + nm, ball_r=round(BALL['forearm'][1] * K['forearm'], 3), cup_r=round(cr, 3)))
    h_w, cr = seat('pelvis.hip', 'pelvis', sd)
    R3 = Rz(sd * tw.get('leg_out', 3)) @ Ry(ya.get('thigh', 0))
    place('thigh_' + nm, 'thigh', 'pelvis', R3, False, h_w, BALL['thigh'][0])
    joints.append(dict(joint='hip_' + nm, ball_r=round(BALL['thigh'][1] * K['thigh'], 3), cup_r=round(cr, 3)))
    k_w, cr = seat('thigh.knee', 'thigh_' + nm, sd)
    R4 = Rz(sd * tw.get('leg_out', 3)) @ Ry(ya.get('shin', 0))
    place('shin_' + nm, 'shin', 'thigh_' + nm, R4, False, k_w + np.array([0, tw.get('knee_up', 0.0), 0]), BALL['shin'][0])
    joints.append(dict(joint='knee_' + nm, ball_r=round(BALL['shin'][1] * K['shin'], 3), cup_r=round(cr, 3)))
    root = np.array(WING_ROOT); root[0] *= sd
    Rw = Rx(tw.get('wing_back', -15)) @ Rz(sd * tw.get('wing_tilt', -5))
    place('wing_' + nm, 'wing', 'torso', Rw, sd < 0, P(W['torso'], root), BALL['wing'][0])
hand = P(W['forearm_r'], np.array(HAND))
place('lance', 'lance', 'forearm_r', Rx(180), False, hand, BALL['lance'][0])
meshes = {g: trimesh.load(SRC + g + '.glb', force='scene').to_geometry() for g in K}
low = min(trimesh.transform_points(meshes[it['glb']].vertices, W[it['name']])[:, 1].min() for it in L if it['glb'] not in ('lance',))
top = max(trimesh.transform_points(meshes[it['glb']].vertices, W[it['name']])[:, 1].max() for it in L)
for k in W: W[k][1, 3] -= low
rig = dict(units='metres (glTF frame, +Y up, faces +Z, feet on y = 0)', height=round(float(top - low), 3), parts={}, instances=[], joints=joints)
for g in K:
    piv = np.array(BALL[g][0]); mm = meshes[g].copy(); mm.apply_translation(-piv); mm.export(OUT + f'enforcer-{g}.glb')
    rig['parts'][g] = dict(glb=f'enforcer-{g}', pivot_in_raw=np.round(piv, 5).tolist(), ball_r=BALL[g][1] or None, tris=int(len(mm.faces)))
def frame(name):
    it = next(q for q in L if q['name'] == name); Wm = W[name]; s = np.linalg.norm(Wm[:3, 1]); R = Wm[:3, :3] / s
    if it['mirror']: R = R @ np.diag([-1, 1, 1])
    F = np.eye(4); F[:3, :3] = R; F[:3, 3] = P(Wm, np.array(it['pivot'])); return F
for it in L:
    F = frame(it['name']); loc = F if it['parent'] is None else np.linalg.inv(frame(it['parent'])) @ F
    rig['instances'].append(dict(name=it['name'], glb=f"enforcer-{it['glb']}", parent=it['parent'], mirror=bool(it['mirror']), scale=round(float(K[it['glb']]), 5),
        position=np.round(loc[:3, 3], 5).tolist(), rotation=np.round(Rot.from_matrix(loc[:3, :3]).as_quat(), 5).tolist(), world_pivot=np.round(F[:3, 3], 4).tolist()))
json.dump(rig, open(OUT + 'enforcer.rig.json', 'w'), indent=1)
sc = trimesh.Scene()
for it in L: sc.add_geometry(meshes[it['glb']].copy(), node_name=it['name'], transform=W[it['name']])
sc.export(OUT + 'enforcer-assembled.glb')
print(json.dumps(dict(height=rig['height'], joints=joints)))
