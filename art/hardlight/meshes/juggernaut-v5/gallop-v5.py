# The Juggernaut V5's Gallop: a generated looping clip (ours, not the modeler's: Robot V5 has no Gallop; kr0 report e726febb, 2026-12-06).
# A two-arm knuckle gallop (canon anim-lope-v1 read for the V5's two equal arms, GDD-D268): the torso pitched about 45 degrees, both
# arms reach and plant the knuckles, the body vaults over them while the legs gather and push, a short flight, the head up.
#
# build-v5.py calls make_gallop() after it bakes the modeler's clips. Standalone, on a built .blend (for iterating):
#   blender -b juggernaut-v5.blend -P gallop-v5.py -- <out.blend>
#
# How it poses the rig: the visible body is 37 rigid parts on their own PART_ bones; only the claws are skinned (wrist and fingers).
# Each part rides one joint, at an offset that is constant across the modeler's 19 clips (the Idle has its own bind and is left out),
# so the clip poses each part as a rigid delta of its T-pose geometry (two-bone IK on the arm and leg pivots, with the hinge axes the
# modeler's clips use) and derives every joint from its part through that offset. Fingers curl into a knuckle fist. A contact pass then
# reads the evaluated mesh and moves each planted limb so its lowest point sits on y = 0 (and lifts a swinging one clear of it).
# Pure functions of the phase: deterministic, and frame N equals frame 0.
import bpy, math
from mathutils import Matrix, Vector, Quaternion

N = 18                      # frames per loop at 24 fps (0.75 s); keys 0..N, the last equal to the first
RUN_REF = 8.4               # m/s the clip's ground speed matches (JuggernautV5View.RunRef)
BOSS_H, MODEL_H = 2.5 * 10 * 0.65, 1.423   # HlRoster.BossHeight (m) and the model's height (units)
V = RUN_REF / (BOSS_H / MODEL_H) * 100.0   # ground speed in armature units (cm of the model) per second
T = N / 24.0
STRIDE = V * T              # ground travel per loop, armature units

# gait: touchdown phase and duty (share of the loop on the ground) per limb; a transverse gallop, hands lead
GAIT = {'hL': (0.00, 0.42), 'hR': (0.07, 0.42), 'fL': (0.50, 0.34), 'fR': (0.57, 0.34)}
HAND_X, HAND_Z, HAND_LIFT = 40.0, 36.0, 7.0     # stance centre and swing clearance (armature units)
FOOT_X, FOOT_Z, FOOT_LIFT = 22.0, 6.0, 12.0
HEEL_LIFT = 28.0            # degrees the heel peels up over the toe by lift-off
PELVIS_Y, PELVIS_BOB = 55.5, 3.0
PELVIS_PITCH, PELVIS_ROCK = 22.0, 8.0
CHEST_PITCH, CHEST_ROCK = 26.0, 5.0
CHEST_ROLL, CHEST_YAW = 4.0, 3.0
HEAD_KEEP = 0.8             # the head counter-pitches this share of the torso's pitch (gaze forward)
ELBOW_OUT = 20.0            # degrees the elbows turn out from straight back
CURL = {'Ind': (80, 95, 55), 'Mid': (82, 95, 55), 'Ring': (84, 95, 55), 'Lit': (86, 95, 55), 'Thu': (0, 15, 25)}
THUMB_ALONG, THUMB_OUT, THUMB_UP = 0.5, 2.5, 3.0   # the thumb's aim: between the index's middle and base knuckles, this far out to its side and up (rest units)
WRIST_FOLLOW = 0.7         # the fist turns this share of the way from straight down to the shoulder-to-knuckle line (the wrist kept near straight, gorilla)

DEBUG = None
LOG_FLEX = {}
ARM_FLEX = 1               # the elbow's flex side about the measured hinge (positive: the way the modeler's clips bend it)

def short(n): return n.split(':')[-1]

def rot(axis, deg): return Matrix.Rotation(math.radians(deg), 4, Vector(axis).normalized())

def about(p, R):            # rotation R (4x4) about the point p
    return Matrix.Translation(p) @ R @ Matrix.Translation(-p)

def frame(a, b):
    x = a.normalized(); z = x.cross(b); z.normalize(); y = z.cross(x)
    return Matrix((x, y, z)).transposed()

def align(a0, b0, a1, b1):  # rotation taking a0 onto a1 exactly and b0 as near b1 as it can (4x4)
    return (frame(a1, b1) @ frame(a0, b0).transposed()).to_4x4()

def two_bone(A, C, A0, B0, C0, h0, h_des, tag, clamp, flex=0):
    """Deltas (4x4, armature space) for a two-segment limb: root pivot A0 moved to A, end pivot C0 put at C, the middle bending only
    about the hinge h0 (rest frame), the hinge turned as near h_des as it can. Returns (D1, D2)."""
    a, b = B0 - A0, C0 - B0
    reach = lambda th: (a + rot(h0, th).to_3x3() @ b).length
    ths = max(range(-180, 181), key=reach)                 # straightest
    s = flex or (1 if reach(10) < reach(-10) else -1)      # the flex side: given (the arms: their rest is too straight to tell, and the
    # wrong side bends the elbow forward, kr0 2026-12-09 "the arms look weird and sort of flip out"), else from the rest bend
    if LOG_FLEX is not None: LOG_FLEX[tag] = (1 if reach(10) < reach(-10) else -1, round(reach(10) - reach(-10), 3), ths)
    if reach(0) < reach(ths): pass
    L = (C - A).length
    lo, hi = float(ths), ths + s * 160.0
    if L >= reach(lo): th = lo; clamp.append((tag, L - reach(lo)))
    else:
        for _ in range(60):
            mid = 0.5 * (lo + hi)
            if reach(mid) > L: lo = mid
            else: hi = mid
        th = 0.5 * (lo + hi)
    Rt = rot(h0, th)
    w = a + Rt.to_3x3() @ b
    R1 = align(w, h0, C - A, h_des)
    B = A + R1.to_3x3() @ a
    return Matrix.Translation(A) @ R1 @ Matrix.Translation(-A0), Matrix.Translation(B) @ R1 @ Rt @ Matrix.Translation(-B0)

def smooth_cos(t, peak): return math.cos(2 * math.pi * (t - peak))

def limb_path(t, td, duty, zc, lift):
    """Anchor (y, z) offset for a limb at phase t: on the ground (y 0) sliding back at the ground speed over its duty, else a swing
    (Hermite in z with the ground speed at both ends, so no velocity pop, and a sine arc in y). Returns (z, y, stance share or -1)."""
    u = (t - td) % 1.0
    half = STRIDE * duty / 2
    if u < duty:
        k = u / duty
        return zc + half - STRIDE * u, 0.0, k
    k = (u - duty) / (1 - duty)
    p0, p1 = zc - half, zc + half
    m = -STRIDE * (1 - duty)                    # dz/dk at both ends: the ground speed
    h00, h10, h01, h11 = 2*k**3 - 3*k**2 + 1, k**3 - 2*k**2 + k, -2*k**3 + 3*k**2, k**3 - k**2
    z = h00 * p0 + h10 * m + h01 * p1 + h11 * m
    y = lift * math.sin(math.pi * k) ** 1.5   # a soft lift-off and touchdown (0.8 snapped the elbow in one frame)
    return z, y, -1.0

def make_gallop(arm, body, AW, sources, name='Gallop', log=print, lift_fix=None):
    """Adds the Gallop action to arm (115 bones: the 78 joints plus the 37 PART_ bones). sources: the modeler's own baked actions
    (not the Idle) to measure the part offsets and hinges from. Returns the action."""
    AWi = AW.inverted()
    bones = [b.name for b in arm.data.bones]
    S = {short(n): n for n in bones}
    R = {n: arm.data.bones[n].matrix_local.copy() for n in bones}
    parent = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
    def J(s): return S['JUG_V3_' + s]
    def P(s): return S['PART_JUG_' + s]
    side = {'L': {'sh': J('L_Arm_18c7f21'), 'el': J('L_Arm_b1cf34f'), 'wr': J('L_Arm_899610d'), 'hip': J('L_Leg_Hip_JNT'), 'kn': J('L_Leg_2f0ebc9'), 'an': J('L_Leg_8cb7022'),
                  'up': P('L_UpperArm_GEO'), 'fo': P('L_Forearm_GEO'), 'th': P('L_Thigh_GEO'), 'si': P('L_Shin_GEO'), 'ft': P('L_Foot_GEO'), 'ws': P('L_WaistS_c8f84c5')},
            'R': {'sh': J('R_Arm_5fa8687'), 'el': J('R_Arm_fabe11e'), 'wr': J('R_Arm_797316f'), 'hip': J('R_Leg_Hip_JNT'), 'kn': J('R_Leg_14c748b'), 'an': J('R_Leg_5f932aa'),
                  'up': P('R_UpperArm_GEO'), 'fo': P('R_Forearm_GEO'), 'th': P('R_Thigh_GEO'), 'si': P('R_Shin_GEO'), 'ft': P('R_Foot_GEO'), 'ws': P('R_WaistS_2374cb3')}}
    # every part's carrier joint (measured: constant offset across the 19 clips); the waist skirts hinge between pelvis and thigh
    carrier = {P('CoreMoun_9031467'): J('Chest_JNT'), P('PelvisShell_GEO'): J('Pelvis_JNT'), P('WaistAss_3ee8287'): J('Pelvis_JNT'),
               P('HeadShell_GEO'): J('Head_JNT'), P('L_EarModule_GEO'): J('Head_JNT'), P('R_EarModule_GEO'): J('Head_JNT'),
               P('L_EyeLens_GEO'): J('Head_JNT'), P('R_EyeLens_GEO'): J('Head_JNT'),
               P('NeckColl_193a3fc'): J('Neck_JNT'), P('L_NeckCo_6fe31ec'): J('Neck_JNT'), P('R_NeckCo_af296fc'): J('Neck_JNT')}
    for sd, k in (('L', 'L'), ('R', 'R')):
        g = side[sd]
        for part, j in ((k + '_Shoulder_GEO', 'sh'), (k + '_UpperArm_GEO', 'sh'), (k + '_Elbow_GEO', 'el'), (k + '_Forearm_GEO', 'el'),
                        (k + '_Thigh_GEO', 'hip'), (k + '_HipBall_GEO', 'hip'), (k + '_Knee_GEO', 'kn'), (k + '_Shin_GEO', 'kn'),
                        (k + '_Foot_GEO', 'an'), (k + '_Ankle_GEO', 'an'), (k + '_HeelDetail_GEO', 'an')):
            carrier[P(part)] = g[j]
        carrier[P(k + ('_AnkleH_bcb3a76' if k == 'L' else '_AnkleH_545c64e'))] = g['an']
    parts = [n for n in bones if short(n).startswith('PART_')]
    skirts = {side['L']['ws']: 'L', side['R']['ws']: 'R'}
    assert set(parts) == set(carrier) | set(skirts), sorted(set(parts) - set(carrier) - set(skirts))
    # ---- measure the offsets (joint^-1 @ part) on the modeler's clips: per-element median, made rigid again
    sc = bpy.context.scene
    keep_pos = arm.data.pose_position; arm.data.pose_position = 'POSE'   # the build keeps the armature at REST until it exports
    keep_act = arm.animation_data.action if arm.animation_data else None
    keep_slot = arm.animation_data.action_slot if arm.animation_data else None
    samples = []
    want = sorted(set(carrier.values())) + parts + [side[s][k] for s in 'LR' for k in ('el', 'wr')]
    for act in sorted(sources, key=lambda a: a.name):
        arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]
        for f in range(int(act.frame_range[0]), int(act.frame_range[1]) + 1, 3):
            sc.frame_set(f)
            samples.append({n: arm.pose.bones[n].matrix.copy() for n in want})
    def median_rigid(ms):
        import statistics
        m = Matrix([[statistics.median(x[i][j] for x in ms) for j in range(4)] for i in range(4)])
        return Matrix.Translation(m.to_translation()) @ m.to_quaternion().to_matrix().to_4x4()
    off, spread = {}, {}
    for p, j in carrier.items():
        rel = [s[j].inverted() @ s[p] for s in samples]
        off[p] = median_rigid(rel)
        spread[p] = max(max(abs((r - off[p])[i][k]) * (1 if k < 3 else 0.02) for i in range(3) for k in range(4)) for r in rel)
    log('GALLOP offsets: %d parts, worst spread %.4f (%s)' % (len(off), max(spread.values()), short(max(spread, key=spread.get))))
    # the pivots of each joint in the parts' T-pose geometry (where the joint sits on its part's rest geometry)
    piv = {}
    for p, j in carrier.items():
        piv.setdefault(j, (R[p] @ off[p].inverted()).to_translation())
    # the elbow's pivot seen from the upper arm, the knee's from the thigh, the ankle's from the shin (the next joint on the parent part)
    def child_piv(parent_part, child_joint):
        rel = [s[parent_part].inverted() @ s[child_joint] for s in samples]
        return (R[parent_part] @ median_rigid(rel)).to_translation()
    for sd in 'LR':
        g = side[sd]
        for pp, cj in ((g['up'], g['el']), (g['th'], g['kn']), (g['si'], g['an'])):
            log('GALLOP pivot %s seen from %s: %s vs own %s' % (short(cj), short(pp), tuple(round(x, 2) for x in child_piv(pp, cj)), tuple(round(x, 2) for x in piv[cj])))
        g['wrist0'] = R[g['wr']].to_translation()
        g['el_from_up'] = child_piv(g['up'], g['el'])
        g['kn_from_th'] = child_piv(g['th'], g['kn'])
        g['an_from_si'] = child_piv(g['si'], g['an'])
        g['wr_from_fo'] = child_piv(g['fo'], g['wr'])
    # hinge axes (rest geometry frame) from the parts' relative deltas: D_parent^-1 @ D_child
    def hinge(pa, pb):
        acc = Vector((0, 0, 0)); ref = None
        for s in samples:
            Da = s[pa] @ R[pa].inverted(); Db = s[pb] @ R[pb].inverted()
            q = (Da.inverted() @ Db).to_quaternion()
            if math.degrees(q.angle) < 8: continue
            ax = q.axis * (1 if q.angle < math.pi else -1)
            if ref is None: ref = ax
            acc += ax if ax.dot(ref) >= 0 else -ax
        return acc.normalized()
    for sd in 'LR':
        g = side[sd]
        g['elbow_h'] = hinge(g['up'], g['fo']); g['knee_h'] = hinge(g['th'], g['si'])
        log('GALLOP hinge %s elbow %s knee %s' % (sd, tuple(round(x, 3) for x in g['elbow_h']), tuple(round(x, 3) for x in g['knee_h'])))
    # ---- the knuckle fist (kr0 2026-12-09 "the fist is closed naturally"): each finger curls into the palm at the three knuckles; the
    # thumb is pointed at the curled index finger's middle joint (just outside it, so it lies along the fist's side like a gorilla's
    # and stays off the ground) and bends a little at its own two joints. Held relative to the wrist.
    fist = {}
    for sd in 'LR':
        wr = side[sd]['wr']
        chains = {}
        for root in arm.data.bones[wr].children:
            chain = [root]
            while chain[-1].children: chain.append(chain[-1].children[0])
            chains[short(root.name).split('_')[3]] = chain
        posed = {}
        for kind, chain in chains.items():
            if kind == 'Thu': continue
            d = (chain[1].head_local - chain[0].head_local).normalized()
            axis = d.cross(Vector((0, -1, 0))).normalized()
            D = Matrix.Identity(4)
            for b, ang in zip(chain, CURL[kind]):
                D = D @ about(b.head_local, rot(axis, ang))
                fist[b.name] = R[wr].inverted() @ D @ R[b.name]; posed[b.name] = D
        th = chains['Thu']; ind = chains['Ind']
        pip = posed[ind[1].name] @ ind[1].head_local
        mcp = posed[ind[0].name] @ ind[0].head_local
        side_out = Vector((0, 0, 1)) if ind[0].head_local.z > chains['Lit'][0].head_local.z else Vector((0, 0, -1))
        target = pip.lerp(mcp, THUMB_ALONG) + side_out * THUMB_OUT + Vector((0, THUMB_UP, 0))
        d0 = (th[2].head_local - th[0].head_local).normalized()
        q = d0.rotation_difference((target - th[0].head_local).normalized())
        D = about(th[0].head_local, q.to_matrix().to_4x4())
        fist[th[0].name] = R[wr].inverted() @ D @ R[th[0].name]
        dn = (q @ d0)
        axis = dn.cross(Vector((0, -1, 0))).normalized()
        for b, ang in zip(th[1:], CURL['Thu'][1:]):
            p0 = D @ b.head_local
            D = about(p0, rot(axis, ang)) @ D
            fist[b.name] = R[wr].inverted() @ D @ R[b.name]
    # ---- the pose at phase t (lift: per-limb extra height from the contact pass)
    chest0 = piv[J('Chest_JNT')]; pelvis0 = piv[J('Pelvis_JNT')]; neck0 = piv[J('Neck_JNT')]; head0 = piv[J('Head_JNT')]
    # each foot's toe pivot: the vertex the foot stands on at the full heel peel (lowest after turning HEEL_LIFT about x), so the peel
    # rolls about a point that stays on the ground
    vg = {g.index: g.name for g in body.vertex_groups}
    toe, toe_i = {}, {}
    BWi = AWi @ body.matrix_world
    sth, cth = math.sin(math.radians(HEEL_LIFT)), math.cos(math.radians(HEEL_LIFT))
    for sd in 'LR':
        names = {n for n in parts if any(short(n).startswith('PART_JUG_' + sd + k) for k in ('_Foot', '_Ankle', '_HeelDetail'))}
        pts = [(BWi @ v.co, v.index) for v in body.data.vertices if any(vg[gg.group] in names and gg.weight > 0.5 for gg in v.groups)]
        c, i = min(pts, key=lambda q: q[0].y * cth - q[0].z * sth)
        toe[sd], toe_i[sd] = c, i
        log('GALLOP %s sole y %.2f, toe pivot %s, heel z %.2f' % (sd, min(q[0].y for q in pts), tuple(round(x, 2) for x in c), min(q[0].z for q in pts)))
    lift_fix = lift_fix or {}
    clamps = []
    def pose(t):
        M = {}
        # torso: pelvis bob and pitch, chest pitch on top, a little roll and yaw toward the leading hand
        py = PELVIS_Y + PELVIS_BOB * smooth_cos(t, 0.25)
        pp = PELVIS_PITCH + PELVIS_ROCK * smooth_cos(t, 0.25)
        cp = CHEST_PITCH + CHEST_ROCK * smooth_cos(t, 0.15)
        Dp = Matrix.Translation(Vector((0, py, 0)) - pelvis0) @ about(pelvis0, rot((1, 0, 0), pp))
        Dc = Dp @ about(chest0, rot((1, 0, 0), cp) @ rot((0, 0, 1), CHEST_ROLL * math.sin(2 * math.pi * (t - 0.05))) @ rot((0, 1, 0), CHEST_YAW * math.sin(2 * math.pi * t)))
        tot = pp + cp
        hp = -HEAD_KEEP * tot + 3.0 * smooth_cos(t, 0.1)
        Dn = Dc @ about(neck0, rot((1, 0, 0), 0.4 * hp))
        Dh = Dn @ about(head0, rot((1, 0, 0), 0.6 * hp))
        Dpart = {}
        for p, j in carrier.items():
            if j == J('Pelvis_JNT'): Dpart[p] = Dp
            elif j == J('Chest_JNT'): Dpart[p] = Dc
            elif j == J('Neck_JNT'): Dpart[p] = Dn
            elif j == J('Head_JNT'): Dpart[p] = Dh
        for sd in 'LR':
            g = side[sd]; sx = 1 if sd == 'L' else -1
            # arm: shoulder rides the chest; the knuckle anchor on its path; the hand held knuckles-down, palm back
            hz, hy, hst = limb_path(t, *GAIT['h' + sd], HAND_Z, HAND_LIFT)
            hy += lift_fix.get(('h' + sd, round(t * N) % N), 0.0)
            S0 = piv[g['sh']]; Sp = (Dc @ S0)
            # the fist continues the forearm (a gorilla's wrist stays near straight): solve, read the forearm's line, turn the fist WRIST_FOLLOW
            # of the way from straight down to it, and solve again (three rounds settle it)
            anchor_local = g.setdefault('hand_anchor', Vector((sx * 30.0, -0.0, 0.0)))   # set by the contact pass
            h_des = Vector((-math.cos(math.radians(ELBOW_OUT)), 0, -math.sin(math.radians(ELBOW_OUT)) * sx))
            anchor = Vector((sx * HAND_X, hy, hz))
            line = (anchor - Sp).normalized()
            for _ in range(3):
                down = Vector((0, -1, 0)).lerp(line, WRIST_FOLLOW).normalized()
                Rh = align(Vector((sx, 0, 0)), Vector((0, -1, 0)), down, Vector((-0.3 * sx, 0, -1)))
                Wt = anchor - Rh.to_3x3() @ anchor_local
                D1, D2 = two_bone(Sp, Wt, S0, g['el_from_up'], g['wrist0'], g['elbow_h'], h_des, 'arm' + sd, [], ARM_FLEX)
                line = (Wt - D2 @ g['el_from_up']).normalized()
            D1, D2 = two_bone(Sp, Wt, S0, g['el_from_up'], g['wrist0'], g['elbow_h'], h_des, 'arm' + sd, clamps, ARM_FLEX)
            if DEBUG is not None:
                up = (D1 @ g['el_from_up'] - Sp).normalized()
                DEBUG.append((sd, round(t, 3), round(math.degrees(up.angle(line)), 1), tuple(round(x, 1) for x in (D1 @ g['el_from_up'])), tuple(round(x, 1) for x in Wt), tuple(round(x, 1) for x in Sp)))
            Dpart[g['up']] = D1; Dpart[side[sd]['fo']] = D2
            Dhand = Matrix.Translation(Wt) @ Rh @ Matrix.Translation(-g['wrist0'])
            g['_Dhand'] = Dhand
            # leg: hip rides the pelvis; the toe on its path, the heel peeling up over it late in the stance and toes down in the swing
            fz, fy, fst = limb_path(t, *GAIT['f' + sd], FOOT_Z, FOOT_LIFT)
            fy += lift_fix.get(('f' + sd, round(t * N) % N), 0.0)
            if fst >= 0: heel = HEEL_LIFT * max(0.0, (fst - 0.55) / 0.45) ** 1.5
            else:
                k = ((t - GAIT['f' + sd][0]) % 1.0 - GAIT['f' + sd][1]) / (1 - GAIT['f' + sd][1])
                heel = HEEL_LIFT * (1 - k) * 0.8 + 10.0 * math.sin(math.pi * k) * (1 - k)
            toe0 = toe[sd]
            Rf = rot((1, 0, 0), heel)
            toe_at = Vector((sx * FOOT_X, fy + toe0.y, fz))
            An0 = piv[g['an']]
            At = toe_at + Rf.to_3x3() @ (An0 - toe0)
            H0 = piv[g['hip']]; Hp = Dp @ H0
            D1, D2 = two_bone(Hp, At, H0, g['kn_from_th'], g['an_from_si'], g['knee_h'], g['knee_h'], 'leg' + sd, clamps)
            Dpart[g['th']] = D1; Dpart[g['si']] = D2
            Dpart[g['ft']] = Matrix.Translation(At) @ Rf @ Matrix.Translation(-An0)
            # the skirt plate: the pelvis plus a third of the thigh's swing about the hip
            qp = Dp.to_quaternion(); qt = D1.to_quaternion()
            Dpart[g['ws']] = Matrix.Translation(Dp @ H0 * (2 / 3) + D1 @ H0 * (1 / 3)) @ qp.slerp(qt, 1 / 3).to_matrix().to_4x4() @ Matrix.Translation(-H0)
        for p, j in carrier.items():
            if p not in Dpart:
                # same carrier as a posed part (shoulder dome, elbow, hip ball, knee, ankle details)
                twin = next(q for q, jj in carrier.items() if jj == j and q in Dpart)
                Dpart[p] = Dpart[twin]
        for p in parts: M[p] = Dpart[p] @ R[p]
        for p, j in carrier.items(): M.setdefault(j, M[p] @ off[p].inverted())
        for sd in 'LR':
            g = side[sd]
            M[g['wr']] = g['_Dhand'] @ R[g['wr']]
            for b in arm.data.bones[g['wr']].children_recursive: M[b.name] = M[g['wr']] @ fist[b.name]
        # the helper joints (IK and group nodes, nothing skinned to them): rigid on their nearest posed ancestor, at the rest relation
        for n in bones:
            if n in M: continue
            a = parent[n]
            while a is not None and a not in M: a = parent[a]
            base = a if a is not None else J('Pelvis_JNT')
            M[n] = M[base] @ R[base].inverted() @ R[n]
        return M
    def write(poses):
        act = bpy.data.actions.get(name)
        if act: bpy.data.actions.remove(act)
        act = bpy.data.actions.new(name); act.use_fake_user = True
        slot = act.slots.new('OBJECT', arm.name)
        arm.animation_data_create(); arm.animation_data.action = act; arm.animation_data.action_slot = slot
        for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
        frames = list(range(len(poses)))
        for bn in bones:
            Rb = R[bn]; pa = parent[bn]
            mats = [(Rb.inverted() @ M[bn]) if pa is None else ((R[pa].inverted() @ Rb).inverted() @ (M[pa].inverted() @ M[bn])) for M in poses]
            locs = [m.to_translation() for m in mats]; rots = []; prev = None
            for m in mats:
                q = m.to_quaternion()
                if prev is not None and prev.dot(q) < 0: q.negate()
                rots.append(q); prev = q
            for path, vals, n in (('location', locs, 3), ('rotation_quaternion', rots, 4)):
                for i in range(n):
                    fc = act.fcurve_ensure_for_datablock(arm, f'pose.bones["{bn}"].{path}', index=i)
                    fc.keyframe_points.add(len(frames))
                    co = []
                    for k, f in enumerate(frames): co += [f, vals[k][i]]
                    fc.keyframe_points.foreach_set('co', co)
                    for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
                    fc.update()
        return act
    # vertex sets for the contact pass: each claw (wrist and finger groups) and each foot (the foot parts)
    sets = {}
    for sd in 'LR':
        hand = {n for n in bones if short(n).startswith('JUG_V3_' + sd + '_') and not short(n).startswith('JUG_V3_' + sd + '_Leg') and not short(n).startswith('JUG_V3_' + sd + '_Arm') } | {side[sd]['wr']}
        foot = {n for n in parts if any(short(n).startswith('PART_JUG_' + sd + k) for k in ('_Foot', '_Ankle', '_HeelDetail'))}
        arm_parts = {side[sd]['up'], side[sd]['fo'], P(sd + '_Elbow_GEO'), P(sd + '_Shoulder_GEO')}
        leg_parts = {side[sd]['th'], side[sd]['si'], P(sd + '_Knee_GEO')}
        sets['h' + sd] = [v.index for v in body.data.vertices if any(vg[gg.group] in hand and gg.weight > 0.3 for gg in v.groups)]
        sets['f' + sd] = [v.index for v in body.data.vertices if any(vg[gg.group] in foot and gg.weight > 0.5 for gg in v.groups)]
        sets['a' + sd] = [v.index for v in body.data.vertices if any(vg[gg.group] in arm_parts and gg.weight > 0.5 for gg in v.groups)]
        sets['l' + sd] = [v.index for v in body.data.vertices if any(vg[gg.group] in leg_parts and gg.weight > 0.5 for gg in v.groups)]
    def measure(act):
        arm.animation_data.action = act; arm.animation_data.action_slot = act.slots[0]
        out = []
        dg = bpy.context.evaluated_depsgraph_get()
        for f in range(N):
            sc.frame_set(f)
            ev = body.evaluated_get(dg); me = ev.to_mesh()
            Mw = AWi @ ev.matrix_world
            ys = {}
            for k, idx in sets.items():
                pts = [(Mw @ me.vertices[i].co, i) for i in idx]
                lo = min(pts, key=lambda q: q[0].y)
                ys[k] = lo[0].y; ys[k + '_i'] = lo[1]
                ys[k + '_co'] = {i: c for c, i in pts} if k[0] in 'hf' else None
            out.append(ys)
            ev.to_mesh_clear()
        return out
    # pass 1: find each claw's knuckle anchor (its lowest point at the plant, in the hand's own rest frame), then pose with it
    for sd in 'LR':
        g = side[sd]; sx = 1 if sd == 'L' else -1
        pts = []
        # the fist, in the rest frame: skin the claw's vertices with the fist bones (linear blend, as the skin does)
        Mw0 = {b: R[g['wr']] @ fist[b] for b in fist if b in [c.name for c in arm.data.bones[g['wr']].children_recursive]}
        Mw0[g['wr']] = R[g['wr']]
        Rh = align(Vector((sx, 0, 0)), Vector((0, -1, 0)), Vector((0, -1, 0.0)), Vector((-0.3 * sx, 0, -1)))
        best = None
        for i in sets['h' + sd]:
            v = body.data.vertices[i]; co = BWi @ v.co
            acc = Vector((0, 0, 0)); wsum = 0
            for gg in v.groups:
                n = vg[gg.group]
                if n in Mw0 and gg.weight > 0: acc += gg.weight * (Mw0[n] @ R[n].inverted() @ co); wsum += gg.weight
            if wsum <= 0: continue
            p = acc / wsum - g['wrist0']
            y = (Rh.to_3x3() @ p).y
            if best is None or y < best[0]: best = (y, p)
        g['hand_anchor'] = best[1]
        log('GALLOP %s knuckle anchor (wrist frame, rest) %s' % (sd, tuple(round(x, 2) for x in best[1])))
    poses = [pose(f / N) for f in range(N + 1)]
    act = write(poses)
    ys = measure(act)
    # pass 2: each planted limb's lowest point onto y = 0; each swinging one at least its clearance above it
    fix = {}
    for f in range(N):
        t = f / N
        for limb in ('hL', 'hR', 'fL', 'fR'):
            td, duty = GAIT[limb]
            on = ((t - td) % 1.0) < duty
            if on: fix[(limb, f)] = -ys[f][limb]
    # a swinging limb eases out of its last planted correction and into its next one (a jump in the correction at lift-off or touchdown
    # snaps the elbow in one frame, kr0 2026-12-09 "the arms sort of flip out"), and still clears the ground
    for limb in ('hL', 'hR', 'fL', 'fR'):
        td, duty = GAIT[limb]
        st = [f for f in range(N) if ((f / N - td) % 1.0) < duty]
        first = min(st, key=lambda f: (f / N - td) % 1.0); last = max(st, key=lambda f: (f / N - td) % 1.0)
        for f in range(N):
            u = (f / N - td) % 1.0
            if u < duty: continue
            k = (u - duty) / (1 - duty)
            e = fix[(limb, last)] * (1 - k) ** 2 + fix[(limb, first)] * k ** 2
            fix[(limb, f)] = max(e, 1.0 - ys[f][limb])
    lift_fix.update(fix)
    # the fist turns with the forearm, so one correction leaves the planted knuckles a hair off the floor: seven more rounds on the
    # planted frames settle them (the swing keeps its eased correction and clearance)
    for _ in range(7):
        poses = [pose(f / N) for f in range(N + 1)]
        ys = measure(write(poses))
        for f in range(N):
            for limb in ('hL', 'hR', 'fL', 'fR'):
                td, duty = GAIT[limb]
                if ((f / N - td) % 1.0) < duty: lift_fix[(limb, f)] = lift_fix.get((limb, f), 0.0) - ys[f][limb]
                elif ys[f][limb] < 1.0: lift_fix[(limb, f)] = lift_fix.get((limb, f), 0.0) + 1.0 - ys[f][limb]
    clamps.clear()
    global DEBUG
    DEBUG = []
    poses = [pose(f / N) for f in range(N + 1)]
    log('GALLOP flex sides (auto, reach diff, straightest): %s' % LOG_FLEX)
    for d in DEBUG: log('GALLOP arm %s t %.3f bend %5.1f elbow %s wrist %s shoulder %s' % d)
    DEBUG = None
    act = write(poses)
    ys = measure(act)
    for f in range(N):
        log('GALLOP f%02d ' % f + ' '.join('%s %6.2f' % (k, ys[f][k]) for k in ('hL', 'hR', 'fL', 'fR', 'aL', 'aR', 'lL', 'lR')))
    # slide: the vertex a limb lands on, followed through the stance, against the ground's own travel (-V per second in z)
    for limb in ('hL', 'hR', 'fL', 'fR'):
        td, duty = GAIT[limb]
        f0 = next(f for f in range(N) if ((f / N - td) % 1.0) < 1e-6 or (((f / N - td) % 1.0) < duty and (((f - 1) / N - td) % 1.0) >= duty))
        co0 = ys[f0][limb + '_co']
        if limb[0] == 'f':   # a foot peels its heel up over the toe: follow the toe (the foremost of its lowest vertices)
            i = toe_i[limb[1]]
        else: i = ys[f0][limb + '_i']
        c0 = co0[i]; worst = 0.0; k = 0
        while (((f0 + k) / N - td) % 1.0) < duty and k < N:
            c = ys[(f0 + k) % N][limb + '_co'][i]
            exp = c0 + Vector((0, 0, -V * k / 24.0))
            worst = max(worst, (c - exp).length); k += 1
        log('GALLOP slide %s: %d stance frames from f%d, worst %.2f units off the ground track' % (limb, k, f0, worst))
    if clamps: log('GALLOP IK out of reach (limb, units short): %s' % sorted(set((c[0], round(c[1], 1)) for c in clamps)))
    if keep_act is not None: arm.animation_data.action = keep_act; arm.animation_data.action_slot = keep_slot
    else: arm.animation_data.action = None
    arm.data.pose_position = keep_pos
    log('GALLOP baked %d frames (%d keys), %.1f units of ground per loop' % (N, N + 1, STRIDE))
    return act

if __name__ == '__main__':
    import sys
    a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    arm = bpy.data.objects['JuggernautV5']; body = bpy.data.objects['JuggernautV5_Body']
    src = [x for x in bpy.data.actions if x.name not in ('Idle', 'Gallop')]
    make_gallop(arm, body, arm.matrix_world.copy(), src)
    if a: bpy.ops.wm.save_as_mainfile(filepath=a[0])
