# Elite arm pass (kr0 2026-12-07 "his arms seem a bit skinny"): phone-readable sheets of the assembled Elite (mesh parts only;
# the elbow drums and the minigun are added in Unity by EliteRig.cs and are not in these renders).
#   python render_sheet.py sheet   elite-assembled.glb out.jpg "LABEL"            front, side, 3/4 front, close 3/4 of the arms (2 x 2, 1600 px wide)
#   python render_sheet.py compare before-assembled.glb after-assembled.glb out.jpg   arms before (left) and after (right): front and 3/4 (1600 px wide)
# Software renderer: ../../warden/fit/scene_render.py (numpy z-buffer, textured, orthographic).
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'warden', 'fit')); import scene_render as sr
T = 800
try: FONT = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 30)
except Exception: FONT = ImageFont.load_default()
def frame(Mx):
    allv = np.vstack([m[0] for m in Mx]); return (allv.min(0) + allv.max(0)) / 2, (allv.max(0) - allv.min(0)).max() * 0.54, allv
def tile(Mx, yaw, pitch, c, half, lab, w=T, h=T):
    im, _ = sr.render(Mx, yaw, pitch, w, c, half, pxh=h, bg=(236, 236, 232, 255)); t = Image.fromarray(im).convert('RGB')
    ImageDraw.Draw(t).text((14, 10), lab, fill=(20, 20, 20), font=FONT); return t
def arms_frame(Mx):   # the arm band: shoulders to fists, full width
    c, half, allv = frame(Mx); lo, hi = allv.min(0), allv.max(0); H = hi[1] - lo[1]
    return np.array([c[0], lo[1] + H * 0.52, c[2]]), H * 0.42
mode = sys.argv[1]
if mode == 'sheet':
    Mx = sr.load_scene(sys.argv[2]); out, lab = sys.argv[3], sys.argv[4]; c, half, _ = frame(Mx); ca, ha = arms_frame(Mx)
    ts = [tile(Mx, 0, 6, c, half, lab + ' front'), tile(Mx, -90, 6, c, half, lab + ' side'),
          tile(Mx, -35, 12, c, half, lab + ' 3/4 front'), tile(Mx, -35, 12, ca, ha, lab + ' arms 3/4')]
    W = Image.new('RGB', (2 * T, 2 * T), 'white')
    for i, t in enumerate(ts): W.paste(t, (T * (i % 2), T * (i // 2)))
    W.save(out, quality=86)
else:
    A, B = sr.load_scene(sys.argv[2]), sr.load_scene(sys.argv[3]); out = sys.argv[4]; ca, ha = arms_frame(A)
    ts = [tile(A, 0, 6, ca, ha, 'BEFORE front'), tile(B, 0, 6, ca, ha, 'AFTER front'),
          tile(A, -35, 12, ca, ha, 'BEFORE 3/4'), tile(B, -35, 12, ca, ha, 'AFTER 3/4')]
    W = Image.new('RGB', (2 * T, 2 * T), 'white')
    for i, t in enumerate(ts): W.paste(t, (T * (i % 2), T * (i // 2)))
    W.save(out, quality=86)
