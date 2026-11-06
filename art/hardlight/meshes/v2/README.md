# Hardlight meshes v2, tranche A (ASSET-033)

2026-11-02 · drafts for kr0's marks; **canon since 2026-11-06** (kr0 keep on the Review Desk): the seven `.glb` files and their `-ref.jpg` renders. Spec: [`art/specs/ASSET-033-hardlight-meshes-v2.md`](../../../specs/ASSET-033-hardlight-meshes-v2.md). Review: [`../review.html`](../review.html#v2). Same pipeline as v1 (`../README.md`): Gemini 3.1 ink reference on white (13 CU), Tripo P2 image-to-3d (240 CU). Tripo: pbr off, texture detailed, original-image alignment, delight off, align image, auto size, face limits below. Scenario project `proj_Qey5XfhNQ5eSm5cbRWQvUR9D`.

**Spend: 1,784 CU of the 2,000 cap**: 7 Tripo runs (1,680) and 8 Gemini images (104: seven first tries and one redraw). This is the style review's Tier 1 (7 models). Tier 2 (upper arm, AC unit, skybridge, tank, facade, lamp, pole) is not made: one more model costs 253 CU and 216 remain. No reactor pack was listed in Tier 1.

## Files

| File | What | Model | CU | Asset ids (ref, mesh) | Tris | Mounts on |
| --- | --- | --- | --- | --- | --- | --- |
| `breaker-thigh.glb` | Hip cap, thigh block, pink-lens knee cap, bare knee socket | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_7b1YZbo9ioo7PdRQYdXXtkGY`, `asset_tXq4KPQNwADPqQZR1GxkJwhx` | 5,853 | Torso hip attach points (pelvis plate underside), the rig's hip pivot |
| `breaker-shin.glb` | Knee joint, shin armour with crew mark, three-toe foot | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_Vxo55EBszgabx9Ht2gsKruhV`, `asset_HRmPjb4WA21finx7YpCnA5Ka` | 6,081 | Thigh's knee socket, the rig's `Shin` pivot (full knee angle) |
| `breaker-minigun-housing.glb` | Shoulder cap, upper arm, elbow, boxy gun housing with empty muzzle ring and carry handle | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_wajd3toGoi9x72utbsN5Bore`, `asset_XxtUA4AR9ptppJLh6JBP5An1` | 5,586 | Torso left shoulder socket (torso u 0.08, v 0.58, w 0.55) |
| `breaker-barrels.glb` | Six-barrel cluster, two tan clamps, pink-lit drum | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_2QgqoLnzDJYQVKJY4Bxv9jus`, `asset_TgpiXyXuFZ5ht4eW3efVriR2` | 2,781 | Housing muzzle ring; spins about its long axis |
| `walker-body.glb` | Police walker hull and plow, no legs, four bare hip sockets | Gemini 3.1 (2 refs), then Tripo P2 | 13 + 13 + 240 (first ref retired) | `asset_DGphrV3iSi479LoGnFoUhy4D`, `asset_UHRQYX5xbJbhh5E6BYoMF9EC` | 8,567 | Root of the walker in `EnemyView.Tripo` |
| `walker-leg.glb` | One walker leg, hip drum to foot pad, hazard knee band | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_7sjGe4xnJgUy4DDQKtYNdcUi`, `asset_gdGdAtum91QhwpC125LgCUA3` | 5,104 | The body's four hip sockets (mirror for the other side) |
| `rubble-pile.glb` | Concrete slabs, bricks, rust rebar, about 3 m wide | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_FezX9c7NrBuWa3DXwNtZFy4h`, `asset_9oFj3F2T4dpVnEhgedBUZFCn` | 2,969 | Ground prop, base centre at the ground point |
| `<name>-ref.jpg`, `<name>-thumb.jpg` | The 1024 px ink reference; Scenario's render of the mesh (480x320) | | | | | |
| `_retired/` | `walker-body-ref-r1-has-legs.jpg`: the first walker body ref still drew four legs | | | | | |

Total 36,941 triangles for the seven. Each GLB is 3.0 to 4.1 MB with one material and one 4096 px texture. All are under their face limit.

## Frames and pivots (for the rigger)

Same frame as v1: each GLB is a mesh node (raw frame, Y up) under a `scene` node rotated -90 degrees about Y, so raw (x, y, z) becomes (-z, y, x). Every mesh is normalised so its longest side is 1.0. Forward axes were read off vertex profiles (the plow, foot and muzzle ends) and the references. Pivots are fractions of the bounds: **u** across (0.5 centre), **v** up from the bottom, **w** along forward (0 back, 1 front). Treat each as plus or minus 0.07 and set the real pivot by eye.

| Mesh | Raw bounds (x, y, z) | Raw forward | Yaw about Y to face scene +Z | Pivots (u, v, w) |
| --- | --- | --- | --- | --- |
| thigh | 0.594, 1.000, 0.411 | +X (knee lens) | 0 | hip (0.50, 0.92, 0.45); knee socket (0.50, 0.08, 0.40); knee lens (0.50, 0.12, 0.85) |
| shin | 0.586, 1.000, 0.327 | +X (toes) | 0 | knee (0.50, 0.93, 0.45); ankle (0.50, 0.17, 0.45); sole (0.50, 0.00, 0.50) |
| minigun housing | 0.506, 0.891, 1.000 | +Z (muzzle ring) | +90 | shoulder (0.50, 0.70, 0.10); elbow (0.50, 0.25, 0.25); muzzle ring (0.50, 0.50, 1.00) |
| barrels | 0.451, 0.464, 1.000 | -Z (barrel tips); drum at +Z | -90 | spin axis through the centre (0.50, 0.50, w); drum back plate w 1.00; tips w 0.00 |
| walker body | 0.664, 0.706, 1.000 | +Z (plow) | +90 | front hips (0.20, 0.30, 0.65) and (0.80, 0.30, 0.65); rear hips (0.20, 0.30, 0.15) and (0.80, 0.30, 0.15); plow edge (0.50, 0.03, 1.00) |
| walker leg | 0.567, 1.000, 0.506 | bent in the x-z diagonal, foot at +x and +z of the hip | check on import | hip drum raw (x, y, z) fractions (0.28, 0.92, 0.19); knee (0.55, 0.52, 0.40); foot pad centre (0.72, 0.00, 0.59) |
| rubble | 1.000, 0.629, 0.987 | none | 0 | base centre (0.50, 0.00, 0.50) |

**Relative scale** (estimate, torso mesh = 1.00, from `art/ink-poc/breaker-ref.jpg`): thigh 0.45 and shin 0.45 together make v1's leg (0.85); minigun housing 0.70 to the muzzle ring, barrels add about 0.45 beyond it. Walker leg is about 0.75 of the walker body's length (reference silhouette). Rubble is prompted at 3 m wide; scale it to the street by eye. Check all against the procedural rig in the Editor.

## Self-check against the bible

The walker body and leg have no pink; the body keeps its cyan visor slit from the canon walker, the leg has none. Crew parts are tan, rust and gunmetal with pink lights, which differs from v1's pink and slate plates (the art-director brief asked for tan and rust); the v1 torso, bunker arm and drone are not recoloured, so a mixed mech needs kr0's call. The thigh and shin carry a small pink graffiti mark, and image text is not canon. The walker body's four sockets read as wheels in Scenario's render; the walker leg is drawn bent at the knee, so it is not a straight pose.
