# Software renderer for the assembled Warden (numpy z-buffer, textured, Lambert, orthographic; no GL in this container).
# render(meshes, yaw, pitch, px, center, half, bg) -> RGBA uint8. meshes: list of (V, F, UV or None, texture array or None, flat RGB).
# yaw 0 = looking at the front (+Z toward the camera), +90 = from the Warden's right side (+X); pitch > 0 = camera above.
import numpy as np, trimesh
def load_scene(path, only=None):
    s = trimesh.load(path, force='scene'); out = []
    for node in s.graph.nodes_geometry:
        if only and not any(node == o or node.startswith(o) for o in only): continue
        T, gname = s.graph[node]; g = s.geometry[gname].copy(); g.apply_transform(T)
        mat = getattr(g.visual, 'material', None); img = getattr(mat, 'baseColorTexture', None) if mat is not None else None
        uv = getattr(g.visual, 'uv', None)
        out.append((np.asarray(g.vertices), np.asarray(g.faces), None if uv is None else np.asarray(uv),
                    None if img is None else np.asarray(img.convert('RGB')).astype(float), (150, 150, 160), node))
    return out
def rot(yaw, pitch):
    y, p = np.radians(yaw), np.radians(pitch)
    Ry = np.array([[np.cos(y), 0, -np.sin(y)], [0, 1, 0], [np.sin(y), 0, np.cos(y)]])
    Rx = np.array([[1, 0, 0], [0, np.cos(p), -np.sin(p)], [0, np.sin(p), np.cos(p)]])
    return Rx @ Ry
def render(meshes, yaw, pitch, px, center, half, bg=(255, 255, 255, 255), pxh=None, light=(0.4, 0.7, 0.6)):
    pxh = pxh or px; R = rot(yaw, pitch); s = px / (2 * half)
    zb = np.full((pxh, px), -np.inf); out = np.zeros((pxh, px, 4)); out[:] = bg
    L = np.asarray(light, float); L /= np.linalg.norm(L)
    for V, F, uv, tex, flat, *_ in meshes:
        P = (V - center) @ R.T; X = P[:, 0] * s + px / 2; Y = pxh / 2 - P[:, 1] * s; Z = P[:, 2]
        tri = P[F]; n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
        shade = 0.5 + 0.5 * np.abs(n @ L)
        x0s = np.floor(X[F].min(1)).astype(int); x1s = np.ceil(X[F].max(1)).astype(int); y0s = np.floor(Y[F].min(1)).astype(int); y1s = np.ceil(Y[F].max(1)).astype(int)
        vis = (x1s >= 0) & (x0s < px) & (y1s >= 0) & (y0s < pxh)
        for f in np.nonzero(vis)[0]:
            ia, ib, ic = F[f]; xa, xb, xc = X[ia], X[ib], X[ic]; ya, yb, yc = Y[ia], Y[ib], Y[ic]
            x0, x1 = max(x0s[f], 0), min(x1s[f], px - 1); y0, y1 = max(y0s[f], 0), min(y1s[f], pxh - 1)
            d = (yb - yc) * (xa - xc) + (xc - xb) * (ya - yc)
            if abs(d) < 1e-12: continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            l1 = ((yb - yc) * (gx - xc) + (xc - xb) * (gy - yc)) / d; l2 = ((yc - ya) * (gx - xc) + (xa - xc) * (gy - yc)) / d; l3 = 1 - l1 - l2
            ok = (l1 >= -1e-6) & (l2 >= -1e-6) & (l3 >= -1e-6)
            if not ok.any(): continue
            z = (l1 * Z[ia] + l2 * Z[ib] + l3 * Z[ic])[ok]; iy, ix = (gy[ok] - 0.5).astype(int), (gx[ok] - 0.5).astype(int)
            c = z > zb[iy, ix]
            if not c.any(): continue
            iy, ix = iy[c], ix[c]; zb[iy, ix] = z[c]
            if tex is not None and uv is not None:
                w1, w2, w3 = l1[ok][c], l2[ok][c], l3[ok][c]
                u = w1 * uv[ia, 0] + w2 * uv[ib, 0] + w3 * uv[ic, 0]; v = w1 * uv[ia, 1] + w2 * uv[ib, 1] + w3 * uv[ic, 1]
                th, tw = tex.shape[:2]
                col = tex[np.clip(((1 - v % 1.0) * th).astype(int), 0, th - 1), np.clip(((u % 1.0) * tw).astype(int), 0, tw - 1)]
            else: col = np.array([flat], float)
            out[iy, ix, :3] = col * shade[f]; out[iy, ix, 3] = 255
    return out.clip(0, 255).astype(np.uint8), zb
def box(c, size, rgb):
    b = trimesh.creation.box(extents=size); b.apply_translation(c)
    return (np.asarray(b.vertices), np.asarray(b.faces), None, None, rgb, 'box')
def rider(base, h=0.10, rgb=(200, 30, 45)):
    """placeholder rider (preview only): legs, body, head as boxes, standing on base"""
    x, y, z = base; parts = []
    parts.append(box([x, y + 0.22 * h, z], [0.30 * h, 0.44 * h, 0.18 * h], (60, 20, 25)))
    parts.append(box([x, y + 0.63 * h, z], [0.42 * h, 0.38 * h, 0.24 * h], rgb))
    parts.append(box([x, y + 0.90 * h, z], [0.22 * h, 0.20 * h, 0.22 * h], rgb))
    return parts
def sphere(c, r, rgb):
    s = trimesh.creation.icosphere(2, r); s.apply_translation(c)
    return (np.asarray(s.vertices), np.asarray(s.faces), None, None, rgb, 'marker')
