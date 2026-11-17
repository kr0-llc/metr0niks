# Renders for ASSET-068 steps 10 and 11: assembled multi-view sheet, joints preview (each joint with only its two
# parts), and the five canon views for the comparison. python previews.py which [out_dir]
import sys, json, numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import scene_render as sr
D = __file__.rsplit('/', 2)[0] + '/'; which = sys.argv[1]; OUT = sys.argv[2] if len(sys.argv) > 2 else D
rig = json.load(open(D + 'warden.rig.json')); g = -rig['stance']['ground_y']
font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 20)
def riders():
    out = []
    for s in rig['hull']['sockets'].values():
        p = np.array(s['position']) + [0, g, 0]; out += sr.rider(p)
    return out
if which == 'assembled':
    M = sr.load_scene(D + 'warden-assembled.glb') + riders()
    views = [(0, 10, 'front 0'), (90, 10, 'side 90'), (180, 10, 'back 180'), (35, 15, '3/4 front 35'), (145, 15, '3/4 back 145'), (0, 70, 'top-front 70')]
    tiles = []
    for yaw, pitch, lab in views:
        im, _ = sr.render(M, yaw, pitch, 520, np.array([0, 0.45, 0]), 0.62); t = Image.fromarray(im).convert('RGB')
        ImageDraw.Draw(t).text((10, 8), lab, fill=(40, 40, 40), font=font); tiles.append(t)
    sheet = Image.new('RGB', (520 * 3, 520 * 2), 'white')
    for i, t in enumerate(tiles): sheet.paste(t, ((i % 3) * 520, (i // 3) * 520))
    d = ImageDraw.Draw(sheet); d.text((10, 1010), 'ASSET-068 Warden assembled (draft meshes, flat texture, no ink shader). Red box figures = placeholder riders, preview only.', fill=(90, 90, 90), font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 16))
    sheet.save(OUT + 'warden-assembled-preview.jpg', quality=88)
elif which == 'joints':
    J = {j['joint']: j for j in rig['joints']}
    rows = [('hip_front', ['hull', 'upper_leg_front_r'], 1), ('knee_front', ['upper_leg_front_r', 'lower_leg_front_r'], 1), ('hip_rear', ['hull', 'upper_leg_rear_r'], 1),
            ('knee_rear', ['upper_leg_rear_r', 'lower_leg_rear_r'], 1), ('shoulder', ['hull', 'claw_arm_r'], 1), ('wrist', ['claw_arm_r', 'claw_palm_r'], 1),
            ('pincer_a', ['claw_palm_r', 'pincer_a_r'], 1), ('pincer_b', ['claw_palm_r', 'pincer_b_r'], 1)]
    cells = [(0, 0, 'front'), (90, 0, 'outer side'), (180, 0, 'back'), (45, -40, '3/4 below')]
    T = 260; sheet = Image.new('RGB', (T * 4 + 230, T * len(rows)), 'white'); dr = ImageDraw.Draw(sheet)
    for r, (jn, names, _) in enumerate(rows):
        M = sr.load_scene(D + 'warden-assembled.glb', only=names)
        at = np.array(J[jn]['at']) + [0, g, 0]; half = max(0.06, 7 * J[jn]['cup_r'])
        for c, (yaw, pitch, lab) in enumerate(cells):
            im, _ = sr.render(M, yaw, pitch, T, at, half); t = Image.fromarray(im).convert('RGB'); sheet.paste(t, (230 + c * T, r * T))
            if r == 0: dr.text((230 + c * T + 6, 4), lab, fill=(90, 90, 90), font=font)
        j = J[jn]; dr.text((8, r * T + 90), '%s\nball r %.4f\ncup r %.4f\nratio %.2f' % (jn, j['ball_r'], j['cup_r'], j['ratio']), fill=(30, 30, 30), font=font)
        dr.line((0, r * T, sheet.width, r * T), fill=(220, 220, 220))
    sheet.save(OUT + 'warden-joints-preview.jpg', quality=88)
elif which == 'turn':
    M = sr.load_scene(D + 'warden-assembled.glb')
    for i, (yaw, pitch) in enumerate(json.loads(sys.argv[3])):
        im, _ = sr.render(M, yaw, pitch, 900, np.array([0, 0.45, 0]), 0.62, bg=(0, 0, 0, 0)); Image.fromarray(im).save(OUT + 'turn-%d.png' % i)
