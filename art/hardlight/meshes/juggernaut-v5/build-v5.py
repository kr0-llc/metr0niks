# Robot V5 -> one GLB: one skinned mesh, 21 clips (the modeler's 20 and our generated Gallop, gallop-v5.py). Each rigid part gets its own root bone PART_<name>; every clip is baked
# per frame from the clip file's evaluated scene (part world matrices; the original bones for the skinned hands).
import bpy, sys, os, glob, re, hashlib
from mathutils import Matrix, Vector
args = sys.argv[sys.argv.index('--')+1:]
src, out = args[0], args[1]
extra = args[2:]   # later clip files from another Maya export (the 2026-12-04 Idle): clean names, no namespace, own bind
NS = 'Juggernaut_V3_Gorilla_Rig_v009_ElbowHinges:'
def ns_name(n):    # the name our rig has: namespaced, cut to Blender's 63 characters the way the importer cuts (55 + _ + sha1[:7])
    f = NS + re.sub(r'\.\d{3}$', '', n)
    return f if len(f) <= 63 else f[:55] + '_' + hashlib.sha1(f.encode()).hexdigest()[:7]
FOLLOW = {'JUG_L_HipBall_GEO': 'JUG_L_Thigh_GEO', 'JUG_R_HipBall_GEO': 'JUG_R_Thigh_GEO'}   # parts a clip lacks ride on these
bpy.ops.wm.read_factory_settings(use_empty=True)
def short(n): return re.sub(r'\.\d{3}$', '', n.split(':')[-1])
bpy.ops.import_scene.gltf(filepath=os.path.join(src, 'Juggernaut_V3.glb'))
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
for o in bpy.data.objects: o.animation_data_clear()
arm.data.pose_position = 'REST'; bpy.context.view_layer.update()
mw = arm.matrix_world.copy(); arm.parent = None; arm.matrix_world = mw; bpy.context.view_layer.update()
AW = arm.matrix_world.copy(); AWi = AW.inverted()
meshes = [o for o in bpy.data.objects if o.type == 'MESH' and short(o.name) != 'Icosphere']
# The master's armature rest and its two skinned hands do not match the clips' bind (the hands tear under every clip). Use a clip
# file's armature and hands (the bind the clips were made on) with the master's rigid parts, which the bake moves by world matrix.
_before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=os.path.join(src, 'clips', 'Juggernaut_V3_Block_Maya.glb'))
_new = [o for o in bpy.data.objects if o not in _before]
for o in _new: o.animation_data_clear()
_carm = [o for o in _new if o.type == 'ARMATURE'][0]
_carm.data.pose_position = 'REST'; bpy.context.view_layer.update()
_w = _carm.matrix_world.copy(); _carm.parent = None; _carm.matrix_world = _w; bpy.context.view_layer.update()
_hands = [o for o in _new if o.type == 'MESH' and 'Hand_GEO' in o.name]
for o in [o for o in meshes if 'Hand_GEO' in o.name]: bpy.data.objects.remove(o, do_unlink=True)
for h in _hands:
    w = h.matrix_world.copy(); h.parent = _carm; h.matrix_world = w
    for m in h.modifiers:
        if m.type == 'ARMATURE': m.object = _carm
_rigid = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent is arm and o.parent_type == 'BONE']
_rw = {o.name: o.matrix_world.copy() for o in _rigid}
for o in _rigid:
    bn = o.parent_bone; o.parent = _carm; o.parent_type = 'BONE'; o.parent_bone = bn; o.matrix_world = _rw[o.name]
for o in _new:
    if o is not _carm and o not in _hands: bpy.data.objects.remove(o, do_unlink=True)
bpy.data.objects.remove(arm, do_unlink=True)
arm = _carm
for a_ in list(bpy.data.actions): bpy.data.actions.remove(a_)
bpy.context.view_layer.update()
AW = arm.matrix_world.copy(); AWi = AW.inverted()
meshes = [o for o in bpy.data.objects if o.type == 'MESH' and short(o.name) != 'Icosphere']
rigid = [o for o in meshes if o.parent_type == 'BONE' and o.parent_bone]
skinned = [o for o in meshes if o not in rigid]
rest_world = {short(o.name): o.matrix_world.copy() for o in rigid}
# part bones
bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
for o in rigid:
    eb = arm.data.edit_bones.new('PART_' + short(o.name))
    t = (AWi @ o.matrix_world).to_translation()
    eb.head = t; eb.tail = t + Vector((0, 10, 0)); eb.roll = 0; eb.use_deform = True
bpy.ops.object.mode_set(mode='OBJECT')
for o in rigid:
    w = o.matrix_world.copy(); bn = 'PART_' + short(o.name)
    o.parent = arm; o.parent_type = 'OBJECT'; o.matrix_world = w
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    o.vertex_groups.new(name=bn).add(range(len(o.data.vertices)), 1.0, 'REPLACE')
    m = o.modifiers.new('Armature', 'ARMATURE'); m.object = arm
for o in skinned:
    w = o.matrix_world.copy(); o.parent = arm; o.matrix_world = w
    for m in o.modifiers:
        if m.type == 'ARMATURE': m.object = arm
for o in list(bpy.data.objects):
    if o.type == 'EMPTY' or short(o.name) == 'Icosphere': bpy.data.objects.remove(o, do_unlink=True)
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT')
for o in meshes: o.select_set(True)
body = [o for o in meshes if 'CoreMoun' in o.name][0]
bpy.context.view_layer.objects.active = body; bpy.ops.object.join()
body.name = body.data.name = 'JuggernautV5_Body'
for m in [m for m in body.modifiers if m.type == 'ARMATURE'][1:]: body.modifiers.remove(m)
arm.name = 'JuggernautV5'
rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
parent = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
mine_before = set(bpy.data.objects)
def bake(clipfile, clip, foreign=False):
    b_obj = set(bpy.data.objects); b_act = set(bpy.data.actions); b_mesh = set(bpy.data.meshes); b_mat = set(bpy.data.materials); b_img = set(bpy.data.images)
    fbx = clipfile.lower().endswith('.fbx')
    if fbx: bpy.ops.import_scene.fbx(filepath=clipfile)
    else: bpy.ops.import_scene.gltf(filepath=clipfile)
    new = [o for o in bpy.data.objects if o not in b_obj]
    carm = [o for o in new if o.type == 'ARMATURE'][0]
    pname = (lambda n: short(ns_name(n))) if (foreign and not fbx) else short
    bname = ns_name if (foreign and not fbx) else (lambda n: n)
    parts = {pname(o.name): o for o in new if o.type == 'MESH' and pname(o.name) in rest_world and not (fbx and pname(o.name) in FOLLOW)}
    act0 = [a for a in bpy.data.actions if a not in b_act][0]
    f0, f1 = int(round(act0.frame_range[0])), int(round(act0.frame_range[1]))
    frames = list(range(f0, f1 + 1))
    if fbx and LOOP.get(clip): frames.append(f0)   # a loop: close it on its first frame (the FBX holds its last key past the end)
    data = {n: [] for n in rest}   # bone -> list of basis matrices
    sc = bpy.context.scene
    for f in frames:
        sc.frame_set(f)
        target = {}
        for pb in carm.pose.bones:
            n = bname(pb.name)
            if n not in rest: continue
            if fbx:   # an FBX (cm, its own bone orientations): the world skin transform (pose x bind^-1) on our bind
                W = carm.matrix_world @ pb.matrix @ pb.bone.matrix_local.inverted() @ carm.matrix_world.inverted()
                target[n] = AWi @ W @ AW @ rest[n]
            elif foreign:   # its bind differs on 20 joints: keep the skin transform (pose @ bind^-1), put it on our bind
                target[n] = AWi @ carm.matrix_world @ pb.matrix @ pb.bone.matrix_local.inverted() @ rest[n]
            else: target[n] = AWi @ carm.matrix_world @ pb.matrix
        for n, o in parts.items():
            bn = 'PART_' + n
            if fbx:
                M = o.matrix_world; Rw = rest_world[n]
                M = Matrix.LocRotScale(M.to_translation(), M.to_quaternion(), None); Rw = Matrix.LocRotScale(Rw.to_translation(), Rw.to_quaternion(), None)
                target[bn] = AWi @ M @ Rw.inverted() @ AW @ rest[bn]; continue
            target[bn] = AWi @ o.matrix_world @ rest_world[n].inverted() @ AW @ rest[bn]
        for n, f_ in FOLLOW.items():
            if n in rest_world and n not in parts and f_ in parts:
                target['PART_' + n] = target['PART_' + f_] @ rest['PART_' + f_].inverted() @ rest['PART_' + n]
        for bn, R in rest.items():
            T = target.get(bn)
            if T is None: data[bn].append(Matrix.Identity(4)); continue
            p = parent[bn]
            if p is None or p not in target: basis = R.inverted() @ T
            else: basis = (rest[p].inverted() @ R).inverted() @ (target[p].inverted() @ T)
            data[bn].append(basis)
    missing = [n for n in rest_world if n not in parts and n not in FOLLOW]
    for o in new: bpy.data.objects.remove(o, do_unlink=True)
    for d, b in ((bpy.data.actions, b_act), (bpy.data.meshes, b_mesh), (bpy.data.materials, b_mat), (bpy.data.images, b_img)):
        for x in [x for x in d if x not in b]: d.remove(x)
    act = bpy.data.actions.new(clip); act.use_fake_user = True
    slot = act.slots.new('OBJECT', arm.name)
    arm.animation_data_create(); arm.animation_data.action = act; arm.animation_data.action_slot = slot
    for bn, mats in data.items():
        locs = [m.to_translation() for m in mats]; rots = []
        prev = None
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
    print('BAKED', clip, len(frames), 'missing parts', missing)
    return act
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
acts = []
for f in sorted(glob.glob(os.path.join(src, 'clips', 'Juggernaut_V3_*_Maya.glb'))):
    acts.append(bake(f, os.path.basename(f)[len('Juggernaut_V3_'):-len('_Maya.glb')]))
LOOP = {}
for f in extra:
    if '=' in f:
        name, f = f.split('=', 1); LOOP[name] = name.endswith('Loop') or name.startswith('Run')
        acts.append(bake(f, name, foreign=True))
    else: acts.append(bake(f, os.path.basename(f)[len('Juggernaut_V3_'):-len('_Maya.glb')], foreign=True))
# Gallop: ours, generated (the modeler delivered none; kr0 report e726febb): measured on the modeler's own clips, not the Idle (its own bind)
import importlib.util
_spec = importlib.util.spec_from_file_location('gallop_v5', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gallop-v5.py'))
_gallop = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(_gallop)
acts.append(_gallop.make_gallop(arm, body, AW, [a for a in acts if a.name != 'Idle']))
acts.sort(key=lambda a: a.name)
arm.animation_data.action = None
for a in acts:
    t = arm.animation_data.nla_tracks.new(); t.name = a.name
    s = t.strips.new(a.name, int(a.frame_range[0]), a); s.action_slot = a.slots[0]; t.mute = True
for pb in arm.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
arm.data.pose_position = 'POSE'
for img in bpy.data.images:
    if img.size[0] > 1024: img.scale(1024, 1024)
bpy.context.scene.render.fps = 24
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, 'juggernaut-v5.blend'))
bpy.ops.export_scene.gltf(filepath=os.path.join(out, 'juggernaut-v5.glb'), export_format='GLB',
    export_animations=True, export_animation_mode='ACTIONS', export_force_sampling=True, export_frame_step=1,
    export_apply=False, export_yup=True, export_skins=True, export_def_bones=False)
print('DONE', len(arm.data.bones), 'bones')
