# ASSET-068 claw palm, local 0 CU edit: the image model drew the wrist ball at 0.39 of the block width (plan 0.62)
# and would not draw it bigger, so the ball is scaled up on the mesh instead of redrawn.
#   python palmball.py in.glb out.glb cx,cy,cz r_old SCALE CUT_Y
# Vertices above the cut plane y = CUT_Y (on the stem, just above the block's top collar) are scaled about the fitted
# ball centre c by s(y), and lifted by (SCALE-1)*r_old so the ball's underside stays where it was (the stem keeps its
# length). s(y) ramps with a smoothstep from 1 at the cut to SCALE at the ball's underside (c_y - r_old), so the stem
# flares into the bigger ball and no triangle tears. Faces, UVs and texture are unchanged. Prints the new centre.
import sys, numpy as np, trimesh
src, dst = sys.argv[1], sys.argv[2]
c = np.array([float(t) for t in sys.argv[3].split(',')]); r0, S, cut = float(sys.argv[4]), float(sys.argv[5]), float(sys.argv[6])
sc = trimesh.load(src, force='scene'); m = sc.to_geometry()
V = np.asarray(m.vertices).copy(); y0 = c[1] - r0
u = np.clip((V[:, 1] - cut) / (y0 - cut), 0, 1); w = u * u * (3 - 2 * u)
s = 1 + (S - 1) * w
lift = np.array([0, (S - 1) * r0, 0])
sel = V[:, 1] > cut
V[sel] = c + lift * w[sel, None] + s[sel, None] * (V[sel] - c)
m.vertices = V
m.export(dst)
print('new ball centre', (c + lift).round(5).tolist(), 'new r', round(r0 * S, 5), 'moved', int(sel.sum()))
