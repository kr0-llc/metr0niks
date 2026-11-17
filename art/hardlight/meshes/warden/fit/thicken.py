# ASSET-068 fix round a1 (critic 2026-11-17, actions 4 to 6): local 0 CU cross-section edits on the part GLBs.
# Vertices move, faces, UVs and textures stay (except the knee collar, which adds a ring). Each part keeps its pivot
# (ball centre at the origin), its ball and its cup: scale ramps to 1 near the ball, and cup interiors never move.
#   python thicken.py upper-leg IN OUT [S=1.4]   tube walls x S across (perpendicular to local X), plus a knee collar
#   python thicken.py lower-leg IN OUT [S=1.5]   blade body x S across (local Z, anchored at the inner edge; spikes ride out unchanged)
#   python thicken.py claw-arm  IN OUT [S=1.3]   arm x S across its bent centre line (ball and wrist bore kept)
import sys, json, numpy as np, trimesh
mode, src, dst = sys.argv[1:4]; S = float(sys.argv[4]) if len(sys.argv) > 4 else dict(**{'upper-leg': 1.4, 'lower-leg': 1.5, 'claw-arm': 1.3})[mode]
D = __file__.rsplit('/', 2)[0] + '/'; P = json.load(open(D + 'fit/parts.json'))
m = trimesh.load(src, force='scene').to_geometry(); V = np.asarray(m.vertices).copy()
def ramp(x, a, b):  # 0 at a, 1 at b, smoothstep
    u = np.clip((x - a) / (b - a), 0, 1); return u * u * (3 - 2 * u)
if mode == 'upper-leg':
    # local X: ball at 0, tube from x -0.05 to the knee mouth at -0.20. The radial histogram is bimodal: the knee bore
    # wall and floor sit at rho < 0.0255, the outer skin at rho 0.026 to 0.029 (fit/ a1 notes). Outer skin scales.
    x = V[:, 0]; rho = np.hypot(V[:, 1], V[:, 2])
    # candidates by radius, then a ray straight out from each: a bore vertex hits the tube wall, a recess in the
    # outer skin (engraved panels) hits nothing and so scales with the skin
    inner = (rho < 0.0255) & (x < -0.049); ci = np.nonzero(inner)[0]
    dirs = np.c_[np.zeros(len(ci)), V[ci, 1], V[ci, 2]]; dirs /= np.linalg.norm(dirs, axis=1, keepdims=True) + 1e-12
    hit = trimesh.ray.ray_triangle.RayMeshIntersector(m).intersects_any(V[ci] + dirs * 2e-4, dirs)
    inner[ci[~hit & (rho[ci] > 0.015)]] = False
    s = 1 + (S - 1) * ramp(-x, 0.042, 0.060) * (1 - 0.6 * ramp(-x, 0.182, 0.198))   # tapers to x1.16 at the knee mouth, so the bent lower-leg stem clears the lip
    s[inner] = 1.0
    # the pin neck between ball and tube (rho 0.008) read as a strut on a pin beside the hip stub: thicken it to a
    # stem (x2.2, still well inside the hip and knee bores); the ball's own vertices (x > -0.029) stay
    neck = (x < -0.029) & (x > -0.049) & (rho < 0.012)
    s[neck] = 1 + 1.2 * ramp(-x[neck], 0.029, 0.034)
    V[:, 1:] *= s[:, None]
    m.vertices = V
    # knee collar: a short ring round the tube end, outside the thickened skin, set just back from the knee mouth (it never
    # reaches into the bore, so the lower leg's ball and stem cannot touch it). UVs: a gunmetal patch of the skin.
    x0 = P['upper-leg']['knee_cup']['mouth'][0]; ro = 0.0287 * S * 1.06; ri = 0.0287 * S * 0.97; L = 0.026
    ring = trimesh.creation.annulus(r_min=ri, r_max=ro, height=L, sections=40)
    ring.apply_transform(trimesh.transformations.rotation_matrix(np.pi / 2, [0, 1, 0]))   # axis Z -> X
    ring.apply_translation([x0 + L / 2 + 0.016, 0, 0])                                   # set back 0.016 from the mouth (clears the lower leg's stem)
    fc = m.vertices[m.faces].mean(1); skin = np.nonzero((fc[:, 0] < -0.10) & (fc[:, 0] > -0.14) & (np.hypot(fc[:, 1], fc[:, 2]) > 0.033))[0]
    tex = np.asarray(m.visual.material.baseColorTexture.convert('RGB')).astype(int); th, tw = tex.shape[:2]
    def texel(uv): return tex[int((1 - uv[1]) * (th - 1)), int(uv[0] * (tw - 1))]
    cand = [np.asarray(m.visual.uv)[m.faces[f]].mean(0) for f in skin]
    grey = [u for u in cand if np.ptp(texel(u)) < 20 and 80 < texel(u).mean() < 140]   # plain skin metal, not the red band
    uv0 = grey[len(grey) // 2]
    ang = np.arctan2(ring.vertices[:, 2], ring.vertices[:, 1]); uvr = uv0 + np.c_[np.cos(ang), np.sin(ang)] * 0.004
    V2 = np.vstack([m.vertices, ring.vertices]); F2 = np.vstack([m.faces, ring.faces + len(m.vertices)]); UV2 = np.vstack([m.visual.uv, uvr])
    out = trimesh.Trimesh(V2, F2, process=False); out.visual = trimesh.visual.TextureVisuals(uv=UV2, material=m.visual.material); m = out
    print('upper leg: outer skin x%.2f, kept %d bore vertices; collar r %.4f..%.4f at x %.3f' % (S, int(inner.sum()), ri, ro, x0))
elif mode == 'lower-leg':
    # local: ball at 0, blade hangs along -Y, broad face normal X, spikes on the +Z edge. Per 0.03 slab the body runs
    # from zi (3% quantile) to zo (97% quantile, median of three slabs so a spike row does not count as body).
    y = V[:, 1]; edges = np.arange(0.06, -0.47, -0.03); cy, zi, zo = [], [], []
    for a in edges:
        sl = (y <= a) & (y > a - 0.03)
        if sl.sum() < 20: continue
        cy.append(a - 0.015); zi.append(np.quantile(V[sl, 2], 0.03)); zo.append(np.quantile(V[sl, 2], 0.97))
    cy, zi, zo = np.array(cy)[::-1], np.array(zi)[::-1], np.array(zo)[::-1]
    zo = np.array([np.median(zo[max(0, i - 1):i + 2]) for i in range(len(zo))])
    Zi, Zo = np.interp(y, cy, zi), np.interp(y, cy, zo); hw = np.maximum(Zo - Zi, 1e-4)
    w = ramp(np.linalg.norm(V, axis=1), 0.045, 0.085)     # ball and neck stay
    k = 1 + (S - 1) * w; t = V[:, 2] - Zi
    body = t <= hw
    tn = np.where(body, t * k, hw * k + (t - hw))         # beyond the body edge (spikes): shift, do not stretch
    tn = np.where(t < 0, t, tn)                            # inner side of the anchor stays
    V[:, 2] = Zi + tn; m.vertices = V
    print('lower leg: body x%.2f across (local Z), max shift %.4f' % (S, float(np.abs(tn - t).max())))
elif mode == 'claw-arm':
    ca = P['claw-arm']; wm = np.array(ca['wrist_cup']['mouth']); wa = np.array(ca['wrist_cup']['axis']); wr = ca['wrist_cup']['r']
    # bent centre line, from the profile: ball -> elbow -> wrist mouth (arm is planar in local XY)
    pts = np.array([[0, -0.015, 0], [-0.052, -0.085, 0], wm - wa * 0.012])
    def proj(V, a, b):
        ab = b - a; t = np.clip(((V - a) @ ab) / (ab @ ab), 0, 1); return a + t[:, None] * ab
    Q = [proj(V, pts[i], pts[i + 1]) for i in range(2)]; d = [np.linalg.norm(V - q, axis=1) for q in Q]
    wgt = np.stack([1 / (dd + 1e-4) ** 6 for dd in d]); wgt /= wgt.sum(0)
    C = sum(wgt[i][:, None] * Q[i] for i in range(2))
    s = 1 + (S - 1) * ramp(np.linalg.norm(V, axis=1), 0.022, 0.038)
    rel = V - wm; ta = rel @ wa; rr = np.linalg.norm(rel - np.outer(ta, wa), axis=1)
    bore = (rr < wr * 1.05) & (ta > -0.035) & (ta < 0.004)
    s[bore] = 1.0
    V = C + s[:, None] * (V - C); m.vertices = V
    print('claw arm: x%.2f across the centre line, kept %d bore vertices' % (S, int(bore.sum())))
m.export(dst)
