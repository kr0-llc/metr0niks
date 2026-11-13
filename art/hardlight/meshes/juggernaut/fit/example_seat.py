"""Worked example for MESH-RUNBOOK steps 8 and 9: measure a ball and a cup on two
meshes, then seat the ball in the cup and save the pair as one GLB.

    pip install trimesh numpy scipy
    python3 example_seat.py ../juggernaut-torso.glb ../juggernaut-super-upper-arm.glb out.glb

Frame: +y up, +z front, the body's sides are +x and -x. Every Tripo part comes out
about 1 unit long; lengths below are shares of the torso height.
"""
import sys, json
import numpy as np, trimesh

rng = np.random.default_rng(1)


def load(path):
    mesh = trimesh.load(path, force="scene").to_geometry()  # bakes the GLB node transform
    return mesh, np.asarray(mesh.vertices), np.asarray(mesh.vertex_normals)


def sphere_fit(v, n, sign, mask, rmin, rmax, iters=4000):
    """RANSAC sphere from vertices + normals. sign=+1 finds a ball (normals point out),
    sign=-1 finds a cup (normals point in). Two points and their normals give a centre."""
    P, N = v[mask], n[mask] * sign
    best = None
    for _ in range(iters):
        i, j = rng.choice(len(P), 2, replace=False)
        d = N[j] - N[i]
        if d @ d < 1e-4:
            continue
        r = (P[j] - P[i]) @ d / (d @ d)          # c = a - r*na = b - r*nb
        if not rmin < r < rmax:                  # keeps it off big round pads
            continue
        c = P[i] - r * N[i]
        dist = np.linalg.norm(P - c, axis=1)
        dirs = (P - c) / np.maximum(dist[:, None], 1e-9)
        ok = (np.abs(dist - r) < 0.1 * r) & ((dirs * N).sum(1) > 0.8)
        if ok.sum() < 15:
            continue
        spread = np.linalg.norm(dirs[ok].mean(0))  # 0 = whole sphere, 1 = one patch
        score = ok.sum() * (1.2 - spread)
        if best is None or score > best[0]:
            best = (score, c, r, P[ok], N[ok])
    if best is None:
        raise SystemExit("no sphere found: widen rmin/rmax or the mask")
    return best[1:]


def cup_fit(v, n, mask, rmin, rmax, away_from):
    """Cup = concave fit, then a cylinder: the axis is the direction the inlier normals
    do not vary in, the seat is where the ball centre goes, the mouth is the opening."""
    c, r, Q, M = sphere_fit(v, n, -1, mask, rmin, rmax, iters=6000)
    w, U = np.linalg.eigh(np.cov(M.T))
    axis = U[:, 0]                                   # smallest variance of the normals
    if (c - away_from) @ axis < 0:                   # point it out of the socket
        axis = -axis
    rad = np.linalg.norm((Q - c) - np.outer((Q - c) @ axis, axis), axis=1)
    seat = c + axis * ((Q.mean(0) - c) @ axis)
    mouth = seat + axis * np.quantile((Q - seat) @ axis, 0.95)
    return dict(seat=seat, mouth=mouth, axis=axis, r=float(np.median(rad)))


def rot_between(a, b):
    """Rotation matrix taking unit vector a onto unit vector b."""
    a, b = a / np.linalg.norm(a), b / np.linalg.norm(b)
    v, c = np.cross(a, b), a @ b
    if c < -0.9999:
        return -np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K / (1 + c)


def main(torso_glb, arm_glb, out_glb):
    torso, tv, tn = load(torso_glb)
    arm, av, an = load(arm_glb)

    # Torso: scale to height 1, then find the right shoulder cup (upper half, -x side).
    torso.apply_scale(1 / np.ptp(tv[:, 1]))
    tv, tn = np.asarray(torso.vertices), np.asarray(torso.vertex_normals)
    lo, hi = tv.min(0), tv.max(0)
    u = (tv - lo) / (hi - lo)
    cup = cup_fit(tv, tn, (u[:, 1] > 0.45) & (u[:, 0] < 0.3), 0.02, 0.12,
                  away_from=tv.mean(0))

    # Arm: the ball is the convex sphere near the top; the far end is the elbow cup.
    size = np.linalg.norm(np.ptp(av, axis=0))
    top = av[:, 1] > np.quantile(av[:, 1], 0.6)
    ball_c, ball_r, _, _ = sphere_fit(av, an, +1, top, 0.02 * size, 0.1 * size)
    d = np.linalg.norm(av - ball_c, axis=1)
    far_end = av[d > np.quantile(d, 0.97)].mean(0)

    # Step 9: scale to the plan's length, point ball->far end down the A-pose limb
    # direction, put the ball centre on the cup seat.
    plan_len = 0.42                                   # upper arm, share of torso height
    limb_dir = np.array([-0.12, -1.0, 0.05])          # A-pose: down and a little out
    k = plan_len / np.linalg.norm(far_end - ball_c)
    R = rot_between(far_end - ball_c, limb_dir)
    T = np.eye(4)
    T[:3, :3] = R * k
    T[:3, 3] = cup["seat"] - (R * k) @ ball_c
    arm.apply_transform(T)

    ratio = ball_r * k / cup["r"]
    print(json.dumps(dict(cup_seat=cup["seat"].round(4).tolist(), cup_r=round(cup["r"], 4),
                          ball_r_scaled=round(ball_r * k, 4), ratio=round(ratio, 2),
                          scale=round(k, 4)), indent=1))
    if not 0.8 <= ratio <= 1.25:
        print("ratio outside 0.8-1.25: nudge the scale (at most ~25%) or move the seat")
    trimesh.Scene([torso, arm]).export(out_glb)       # look at it before trusting it


if __name__ == "__main__":
    main(*sys.argv[1:4])
