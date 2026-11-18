# ASSET-068 runbook steps 8 and 9: seat every ball in its cup and write warden.rig.json plus the assembled GLB.
#   python assemble.py [params.json]
# Frame: the hull's (hull widths W = 1, +Y up, face toward +Z, hull base at y = 0, x = 0 centreline).
# Each child: rotate so its axis (ball -> far end) points along the stance direction and its roll reference
# (spikes, elbow, lamp, hook bulge) faces the stance side; scale by the plan nudge; put the ball centre on the
# parent's seat = cup mouth moved SEAT ball radii in along the cup's own axis (seat_hip and seat_wrist for those joints, a1). Right side parts are placed, the
# left side is the mirror image (x -> -x) of the right. Rear legs are placed on their own cups.
import sys, json, numpy as np, trimesh
D = __file__.rsplit('/', 2)[0] + '/'
P = json.load(open(D + 'fit/parts.json'))
prm = dict(ul_k=1.12, ll_k=0.90, arm_k=0.89, palm_k=1.0, pin_k=1.0, seat=0.9, seat_hip=1.3, seat_wrist=1.3,
           leg_front=[0.744, -0.248, 0.595], leg_rear=[0.744, -0.248, -0.595], blade_lean=12.0,
           arm_dir=[0.10, -0.80, 0.45], palm_dir=[0.0, -1.0, 0.2], pincer_open=8.0)
if len(sys.argv) > 1: prm.update(json.load(open(sys.argv[1])))
def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
MX = np.diag([-1.0, 1, 1])
# hull cups (fit/cupview.py on warden-hull.glb), raw, then symmetrised: right = mean(right, mirrored left)
CR = {'hip_fl': ([-0.25409, 0.04075, 0.15082], [-0.2864, -0.6236, 0.7274], 0.03457), 'hip_fr': ([0.25384, 0.04153, 0.15121], [0.3045, -0.6757, 0.6713], 0.03405),
      'hip_rl': ([-0.25663, 0.04118, -0.15657], [-0.303, -0.7333, -0.6086], 0.02969), 'hip_rr': ([0.25925, 0.0415, -0.15497], [0.3205, -0.649, -0.6899], 0.03175),
      'shoulder_l': ([-0.11568, 0.02828, 0.22143], [-0.001, -0.6001, 0.7999], 0.01429), 'shoulder_r': ([0.11204, 0.02734, 0.22024], [0.2221, -0.5394, 0.8123], 0.01391)}
def sym(r, l):
    (mr, ar, rr), (ml, al, rl) = CR[r], CR[l]
    return dict(mouth=((np.array(mr) + MX @ ml) / 2), axis=unit(np.array(ar) + MX @ al), r=(rr + rl) / 2)
CUP = {'hip_f': sym('hip_fr', 'hip_fl'), 'hip_r': sym('hip_rr', 'hip_rl'), 'shoulder': sym('shoulder_r', 'shoulder_l')}
def frame(u, s):
    u = unit(u); s = np.asarray(s, float) - u * (u @ s); s = unit(s); return np.stack([u, s, np.cross(u, s)], 1)
def place(part, u_loc, s_loc, U, Sw, k, seat_mouth, seat_axis, mirror=False, seat=None):
    """returns 4x4 world matrix; local vectors are given for the unmirrored mesh"""
    Mi = MX if mirror else np.eye(3)
    R = frame(U, Sw) @ frame(Mi @ u_loc, Mi @ s_loc).T
    rb = P[part]['ball']['r'] * k
    pos = np.asarray(seat_mouth) - unit(seat_axis) * (prm['seat'] if seat is None else seat) * rb
    M = np.eye(4); M[:3, :3] = R @ (k * Mi); M[:3, 3] = pos
    return M, R, rb
def apply(M, p): return M[:3, :3] @ np.asarray(p) + M[:3, 3]
def adir(M, v): return unit(M[:3, :3] @ np.asarray(v))
inst = []; joints = []
def add(name, part, parent, M, R, k, mirror, side):
    inst.append(dict(name=name, part=part, parent=parent, M=M, R=R, k=k, mirror=mirror, side=side))
def joint(name, a, b, ball_r, cup_r, pos):
    joints.append(dict(joint=name, parent=a, child=b, ball_r=round(ball_r, 5), cup_r=round(cup_r, 5), ratio=round(ball_r / cup_r, 3), at=np.round(pos, 4).tolist()))
# ---- legs (right side), front and rear
for tag, cup, d in [('front', CUP['hip_f'], prm['leg_front']), ('rear', CUP['hip_r'], prm['leg_rear'])]:
    d = unit(d); out = unit([d[0], 0, d[2]])
    k = prm['ul_k']; ul = P['upper-leg']
    M, R, rb = place('upper-leg', [-1, 0, 0], [0, 0, 1], d, [0, 1, 0], k, cup['mouth'], cup['axis'], seat=prm['seat_hip'])
    add('upper_leg_%s_r' % tag, 'upper-leg', 'hull', M, R, k, False, 'r')
    joint('hip_%s' % tag, 'hull', 'upper_leg_%s_r' % tag, rb, cup['r'], apply(M, [0, 0, 0]))
    kc = ul['knee_cup']; km, ka, kr = apply(M, kc['mouth']), adir(M, kc['axis']), kc['r'] * k
    lean = np.radians(prm['blade_lean']); U = unit(np.array([0, -1.0, 0]) * np.cos(lean) + out * np.sin(lean))
    k2 = prm['ll_k']; ll = P['lower-leg']
    M2, R2, rb2 = place('lower-leg', ll['tip'], ll['spike_side'], U, out, k2, km, ka)
    add('lower_leg_%s_r' % tag, 'lower-leg', 'upper_leg_%s_r' % tag, M2, R2, k2, False, 'r')
    joint('knee_%s' % tag, 'upper_leg_%s_r' % tag, 'lower_leg_%s_r' % tag, rb2, kr, apply(M2, [0, 0, 0]))
# ---- claw arm (right), palm, pincers
cup = CUP['shoulder']; ca = P['claw-arm']; k = prm['arm_k']
M, R, rb = place('claw-arm', ca['wrist_cup']['mouth'], ca['elbow_side'], unit(prm['arm_dir']), [1, 0, 0], k, cup['mouth'], cup['axis'])
add('claw_arm_r', 'claw-arm', 'hull', M, R, k, False, 'r'); joint('shoulder', 'hull', 'claw_arm_r', rb, cup['r'], apply(M, [0, 0, 0]))
wc = ca['wrist_cup']; wm, wa, wr = apply(M, wc['mouth']), adir(M, wc['axis']), wc['r'] * k
pa = P['claw-palm']; kp = prm['palm_k']
PD = unit(prm['palm_dir']) if prm.get('palm_dir') else wa   # the palm hangs near upright (canon), the ball turns in the wrist cup
print('palm off wrist axis deg', round(float(np.degrees(np.arccos(PD @ wa))), 1))
M2, R2, rb2 = place('claw-palm', [0, -1, 0], pa['lamp_side'], PD, [0, 0, 1], kp, wm, wa, seat=prm['seat_wrist'])
add('claw_palm_r', 'claw-palm', 'claw_arm_r', M2, R2, kp, False, 'r'); joint('wrist', 'claw_arm_r', 'claw_palm_r', rb2, wr, apply(M2, [0, 0, 0]))
side_x = adir(M2, [1, 0, 0])  # the palm's +x in the world (cup b side)
pc = P['pincer']; kq = prm['pin_k']; op = np.radians(prm['pincer_open'])
for cupname, mirror, sgn in [('pincer_cup_b', False, 1), ('pincer_cup_a', True, -1)]:
    c = pa[cupname]; m_, a_ = apply(M2, c['mouth']), adir(M2, c['axis'])
    U = unit(a_ * np.cos(op) + sgn * side_x * np.sin(op))       # open the pair a little
    M3, R3, rb3 = place('pincer', [0, -1, 0], pc['bulge_side'], U, sgn * side_x, kq, m_, a_, mirror=mirror)
    nm = 'pincer_%s_r' % cupname[-1]
    add(nm, 'pincer', 'claw_palm_r', M3, R3, kq, mirror, 'r'); joint('pincer_%s' % cupname[-1], 'claw_palm_r', nm, rb3, c['r'] * kp, apply(M3, [0, 0, 0]))
# ---- mirror the right side to the left
for e in list(inst):
    ML = np.eye(4); ML[:3, :3] = MX @ e['M'][:3, :3]; ML[:3, 3] = MX @ e['M'][:3, 3]
    add(e['name'][:-2] + '_l', e['part'], e['parent'] if e['parent'] == 'hull' else e['parent'][:-2] + '_l', ML, MX @ e['R'] @ MX, e['k'], not e['mirror'], 'l')
# ---- ground, sockets
meshes = {n: trimesh.load(D + 'warden-%s.glb' % n, force='scene').to_geometry() for n in ['hull', 'upper-leg', 'lower-leg', 'claw-arm', 'claw-palm', 'pincer']}
def world(e):
    g = meshes[e['part']].copy(); g.apply_transform(e['M'])
    if np.linalg.det(e['M'][:3, :3]) < 0: g.invert()
    return g
W = {e['name']: world(e) for e in inst}
ground = min(W[n].vertices[:, 1].min() for n in W if n.startswith('lower_leg'))
low_claw = min(W[n].vertices[:, 1].min() for n in W if n.startswith('pincer'))
from scipy.spatial import cKDTree
hullV = meshes['hull'].vertices; ht = cKDTree(meshes['hull'].sample(60000))
clear = {}   # crossings: fit/clipcheck.py (a1)
for n, g in W.items():
    if n.startswith(('upper_leg', 'claw_arm')):   # parts that hang from the hull: closest approach away from their own ball
        b = apply([e for e in inst if e['name'] == n][0]['M'], [0, 0, 0]); v = g.vertices[np.linalg.norm(g.vertices - b, axis=1) > 0.06]
        clear[n] = round(float(ht.query(v)[0].min()), 4)
sockets = {'rider_platform_r': dict(position=[0.40, 0.235, -0.01], up=[0, 1, 0], forward=[0, 0, 1]),
           'rider_platform_l': dict(position=[-0.40, 0.235, -0.01], up=[0, 1, 0], forward=[0, 0, 1])}
# ---- write
def quat(R):
    from scipy.spatial.transform import Rotation as Rot
    return Rot.from_matrix(R).as_quat().round(5).tolist()
rig = dict(_how=("ASSET-068 Warden (2026-11-17). Units: hull widths (W = 1.0; the view sets metres). Frame: the hull's, +Y up, face toward +Z, "
                 "hull base at y = 0; stance.ground_y is where the foot tips stand. Each part GLB has its pivot at its ball centre (the hull: base centre). "
                 "Per instance: mesh, parent, mirror_x (mirror the mesh's local X first), scale (the plan nudge; the GLB is at plan length), "
                 "rotation (quaternion xyzw, applied about the pivot after the mirror), position (the ball centre, world, hull frame). "
                 "world = T(position) * R(rotation) * S(scale) * Mirror. Cups: mouth, outward axis and radius in the hull frame, symmetrised L/R; "
                 "the ball sits 'seat' ball radii in from the mouth along the cup axis. Joints: ball and cup radii after scaling and their ratio."),
           params=prm, stance=dict(ground_y=round(float(ground), 4), lowest_claw_y=round(float(low_claw), 4), height_ground_to_stacks=round(0.509 - float(ground), 4),
                                    clearance_to_hull=clear),
           hull=dict(mesh='warden-hull.glb', pivot='base centre', cups={k: dict(mouth=np.round(v['mouth'], 4).tolist(), axis=np.round(v['axis'], 4).tolist(), r=round(v['r'], 5)) for k, v in CUP.items()},
                     cups_raw={k: dict(mouth=v[0], axis=v[1], r=v[2]) for k, v in CR.items()}, sockets=sockets),
           parts={k: v for k, v in P.items() if k != 'claw-palm.raw'},
           instances=[dict(name=e['name'], mesh='warden-%s.glb' % e['part'], parent=e['parent'], side=e['side'], mirror_x=bool(e['mirror']), scale=e['k'],
                           rotation=quat(e['R']), position=np.round(e['M'][:3, 3], 5).tolist()) for e in inst],
           joints=joints)
json.dump(rig, open(D + 'warden.rig.json', 'w'), indent=1)
sc = trimesh.Scene()
off = np.eye(4); off[1, 3] = -ground
h = meshes['hull'].copy(); h.apply_transform(off); sc.add_geometry(h, node_name='hull', geom_name='hull')
for n, g in W.items(): g = g.copy(); g.apply_transform(off); sc.add_geometry(g, node_name=n, geom_name=n)
sc.export(D + 'warden-assembled.glb')
print(json.dumps(rig['stance'])); [print(j['joint'], j['ball_r'], j['cup_r'], j['ratio']) for j in joints]
print('instances', len(inst), 'faces', sum(len(g.faces) for g in W.values()) + len(meshes['hull'].faces))
