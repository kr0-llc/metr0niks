# ASSET-075, local 0 CU edit (the Warden's palmball.py along any axis): grow a part's joint ball so it is 0.8-0.9 of its mating cup.
#   python ballscale.py in.glb out.glb cx,cy,cz r_old SCALE ax,ay,az CUT
# a = the stem direction (from the part's body out to the ball). Vertices whose projection t = (v - c).a is above CUT (a
# negative number, on the stem below the ball) are scaled about c by s(t), ramping with a smoothstep from 1 at CUT to SCALE at
# the ball's inner side (t = -r_old), and pushed out along a by (SCALE-1) r_old, so the ball grows away from the body and
# the stem flares into it. Faces, UVs and texture unchanged. Prints the new centre and radius.
import sys, numpy as np, trimesh
src, dst = sys.argv[1], sys.argv[2]
c = np.array([float(t) for t in sys.argv[3].split(',')]); r0, S = float(sys.argv[4]), float(sys.argv[5])
a = np.array([float(t) for t in sys.argv[6].split(',')]); a /= np.linalg.norm(a); cut = float(sys.argv[7])
sc = trimesh.load(src, force='scene'); m = sc.to_geometry()
V = np.asarray(m.vertices).copy(); t = (V - c) @ a
u = np.clip((t - cut) / (-r0 - cut), 0, 1); w = u * u * (3 - 2 * u)
s = 1 + (S - 1) * w; lift = a * (S - 1) * r0
sel = t > cut
V[sel] = c + lift * w[sel, None] + s[sel, None] * (V[sel] - c)
m.vertices = V; m.export(dst)
print('new centre', (c + lift).round(5).tolist(), 'new r', round(r0 * S, 5), 'moved', int(sel.sum()))
