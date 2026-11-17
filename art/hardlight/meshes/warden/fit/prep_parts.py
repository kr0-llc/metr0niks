# ASSET-068 m2: turn the decimated Trellis parts into game parts: pivot at the fitted ball centre, scaled to the plan
# length in hull widths (W = 1). Joint numbers are the fits measured on the decimated meshes (wj.sphere, cupview.fit,
# carve.py, palmball.py); this script only moves and scales them. Writes the GLBs and fit/parts.json (each part's
# ball, cups and tip in its own frame, plan scale).
#   python prep_parts.py SCRATCH_DIR   (holds upper-leg-dec.glb, claw-arm-carved.glb, claw-palm-dec.glb, claw-palm-edit.glb)
import sys, json, numpy as np, trimesh
R = sys.argv[1].rstrip('/') + '/'; OUT = __file__.rsplit('/', 2)[0] + '/'
def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def save(src, dst, ball, k):
    m = trimesh.load(src, force='scene').to_geometry()
    T = np.eye(4); T[:3, :3] *= k; T[:3, 3] = -k * np.asarray(ball); m.apply_transform(T); m.export(OUT + dst)
    return m
def tr(p, ball, k): return (k * (np.asarray(p) - np.asarray(ball))).round(5).tolist()
parts = {}
# upper leg: ball at +X, knee cup open along -X
b = [0.38601, 8e-05, -3e-05]; mo = [-0.49628, -0.00024, 0.00039]; k = 0.20 / np.linalg.norm(np.subtract(mo, b))
m = save(R + 'upper-leg-dec.glb', 'warden-upper-leg.glb', b, k)
parts['upper-leg'] = dict(scale_from_trellis=round(k, 5), faces=len(m.faces), ball=dict(center=[0, 0, 0], r=round(0.12663 * k, 5)),
    knee_cup=dict(mouth=tr(mo, b, k), axis=[-1, 0, 0], r=round(0.10291 * k, 5)), length=0.20,
    note='axis ball->knee cup is local -X; the r3 image leaned 16 degrees, Trellis laid the strut along X')
# claw arm (wrist cup carved, carve.py); ball = mean of three RANSAC seeds (r 0.0786 to 0.0819): ball at top, elbow bend toward -X, wrist cup opens along a
b = [0.1220, 0.4190, 0.0032]; a = unit([0.639, -0.769, 0.03]); c = np.array([0.179, -0.477, 0.005]); mo = c + a * -0.0256
k = 0.18 / np.linalg.norm(mo - b)
m = save(R + 'claw-arm-carved.glb', 'warden-claw-arm.glb', b, k)
parts['claw-arm'] = dict(scale_from_trellis=round(k, 5), faces=len(m.faces), ball=dict(center=[0, 0, 0], r=round(0.0802 * k, 5)),
    wrist_cup=dict(mouth=tr(mo, b, k), axis=a.round(4).tolist(), r=round(0.1055 * k, 5)), length=0.18, elbow_side=[-1, 0, 0],
    note='plan length 0.18; the rig scales it by 0.89 (critic r3 nudge). Wrist cup carved locally (the Trellis wrist bore came out filled)')
# claw palm (ball scaled by palmball.py) and the untouched original
k = 0.1058
for src, dst, b, rb in [('claw-palm-edit.glb', 'warden-claw-palm.glb', [-0.0004, 0.40655, -0.00727], 0.17707),
                        ('claw-palm-dec.glb', 'warden-claw-palm.raw.glb', [-0.00036, 0.3641, -0.0072], 0.13441)]:
    m = save(R + src, dst, b, k)
    e = dict(scale_from_trellis=k, faces=len(m.faces), ball=dict(center=[0, 0, 0], r=round(rb * k, 5)),
        pincer_cup_a=dict(mouth=tr([-0.16364, -0.49656, -0.00879], b, k), axis=[0, -1, 0], r=round(0.10381 * k, 5)),
        pincer_cup_b=dict(mouth=tr([0.16361, -0.49643, -0.00903], b, k), axis=[0, -1, 0], r=round(0.10441 * k, 5)),
        lamp_side=[0, 0, 1], block_width=round(0.658 * k, 4))
    parts['claw-palm' if 'edit' in src else 'claw-palm.raw'] = e
# m1 parts already pivoted at the ball in W units
parts['lower-leg'] = dict(scale_from_trellis=None, faces=6999, ball=dict(center=[0, 0, 0], r=0.0305), tip=[0.0033, -0.4293, 0.0635],
    spike_side=[0, 0, 1], stem_dir=[0.019, -0.823, 0.567], length=0.46)
parts['pincer'] = dict(scale_from_trellis=None, faces=6000, ball=dict(center=[0, 0, 0], r=0.0106), tip=[0.0305, -0.0874, 0.0],
    bulge_side=[1, 0, 0], length=0.10, note='a ")" finger: bulges +X, hook tip curls back toward -X')
json.dump(parts, open(OUT + 'fit/parts.json', 'w'), indent=1)
for n, p in parts.items(): print(n, p['faces'], p.get('scale_from_trellis'), p['ball']['r'])
