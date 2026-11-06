# Hardlight ink meshes (ASSET-017)

2026-11-02 · for the Hardlight prototype, drafts for kr0's marks; **canon since 2026-11-06** (kr0 keep on the Review Desk): the six `.glb` files and their `-ref.jpg` renders. Spec: [`art/specs/ASSET-017-hardlight-meshes.md`](../../specs/ASSET-017-hardlight-meshes.md). Review page: [`review.html`](review.html).

Method (the ink proof of concept, `art/ink-poc/README.md`): an ink reference image on white from Scenario's Gemini 3.1 (13 CU each), then Tripo P2 image-to-3d (240 CU each). Tripo settings: pbr off, texture on, texture quality detailed, texture alignment original image, delight off, orientation align image, face limit 14,000, auto size on. The ink shading is baked into the texture, so the Unity outline pass supplies the lines. No Blender, no hand edits.

**Spend: 1,570 CU** of the 1,600 allowance: 6 Tripo runs (1,440) and 10 Gemini reference images (130: six first tries plus four redraws). Scenario team `team_pG6MaimfJd9b9PTLYKkYR7fQ`, project `proj_Qey5XfhNQ5eSm5cbRWQvUR9D` ("Metr0nik").

## Files

| File | What | Model | CU | Asset ids (ref image, mesh) | Triangles | Verts |
| --- | --- | --- | --- | --- | --- | --- |
| `breaker-torso.glb` | Breaker torso and cockpit, bare shoulder sockets, flat pelvis plate | Gemini 3.1, then Tripo P2 | 13 + 13 + 240 (first ref retired) | `asset_rSrT7KSLETHUY5Qyn4LnCrv2`, `asset_s1B4eQXERU4Z76oPPTA6ZXZ5` | 14,009 | 15,082 |
| `breaker-arm-minigun.glb` | Breaker left arm, shoulder to six-barrel minigun | Gemini 3.1, then Tripo P2 | 13 + 13 + 240 (first ref retired) | `asset_CGbBmrLfJQ1aFKs2DpFjVNvh`, `asset_eFShfhR3kzGcaB17j2W7rT2L` | 13,640 | 14,465 |
| `breaker-arm-bunker.glb` | Breaker right arm, shoulder to pile-bunker spike | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_tzSsP3NtzvnjBU9yEDfsmXMn`, `asset_HLzXCvDQgUiBgNBJAiNhgHU5` | 13,266 | 14,584 |
| `breaker-leg.glb` | One Breaker leg, hip to foot | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_Z2Wm55Uy43KBPBsY5aHpFh52`, `asset_fWpMqdrd2ZYbQRGShKA5zEe8` | 13,092 | 16,952 |
| `police-walker.glb` | Turret-less red quadruped with plow | Gemini 3.1 (3 refs), then Tripo P2 | 13 + 13 + 13 + 240 (two refs retired) | `asset_yj9fGH7SPckrCfnPtpWjzwGW`, `asset_4ixPQEuw964Xv4GnVTNojXfV` | 14,675 | 18,154 |
| `riot-drone.glb` | Red pod, one lamp eye, four hazard-banded rotors | Gemini 3.1, then Tripo P2 | 13 + 240 | `asset_E5WNoBufVSCDb8uLMtWfsKze`, `asset_wpMiMdrkoHQH597RdAQ2hzW7` | 13,477 | 16,181 |
| `<name>-ref.jpg` | The 1024 px ink reference each mesh was made from | | | | | |
| `<name>-thumb.jpg` | Scenario's render of the mesh (480x320, grey studio light, so the baked ink looks soft) | | | | | |
| `_retired/` | Rejected refs: `breaker-torso-ref-r1-whole-mech.jpg`, `breaker-arm-minigun-ref-r1-whole-mech.jpg` (both drew the whole mech) `police-walker-ref-r1-biped.jpg` (a humanoid, not a quadruped) and `police-walker-ref-r2a-render-look.jpg` (right shape, grey render look; it was the shape reference for the kept ref) | | | | | |

Total 82,159 triangles for the six, all under the 15,000 target. Each GLB is about 4.1 to 4.4 MB with one 4096x4096 JPEG texture and one material (31 MB for the folder). The Scenario inputs that were uploaded: `asset_Jz1M73y4Lm4YyKb78pfawm7b` (turnaround-v2), `asset_umgerEcmnPPcGd2ecnf63fYg` (ink-enemies board), and three crops `asset_HTYZ2xkxJhA5VKYTRddgeUB9` (walker side and three-quarter), `asset_LDMdPVBzECK1pou4XQF5zwLi` (torso), `asset_ojhEi2PeztHEL9BxTB7HfWtd` (minigun arm). Existing `asset_XQNsW5qHa5erV8ZB9HBViExg` (`breaker-ref.jpg`) was the style and colour reference for every Breaker part. Prompts: `art/prompts/ASSET-017-*-r1.txt` and the `-r2.txt` redraws.

How the first tries failed: a full-mech reference pulls Gemini to draw the full mech. The torso and minigun refs only came out as single parts once the reference was a crop of just that part. The walker came out as a biped with the Breaker as a second reference; a crop of the canon walker gave the right shape but a grey render look, so step B redrew it in the ink look with the Breaker as the style reference.

## Frames and pivots (for the rigger)

**Scale.** Every mesh is normalised so its longest side is 1.0 (`autoSize` did not give metres), so the parts are not to scale with each other. Rough relative scale from `art/ink-poc/breaker-ref.jpg`, torso mesh = 1.00: leg 0.85, minigun arm 0.70, bunker arm 0.80. This is an estimate, check it against the procedural rig in the Editor.

**Axes.** Each GLB is a mesh node (raw frame, Y up) under a `scene` node that Tripo rotates -90 degrees about Y, so raw (x, y, z) becomes (-z, y, x) in the scene. The raw forward axis differs per mesh, so each needs its own yaw to face +Z (glTF front):

| Mesh | Raw bounds (x, y, z) | Raw forward | Lateral axis | Yaw about Y to face scene +Z |
| --- | --- | --- | --- | --- |
| torso | 0.744, 0.899, 1.000 | +X (lens and chest) | Z | 0 degrees |
| minigun arm | 1.000, 0.797, 0.599 | +X (muzzle) | Z | 0 degrees |
| bunker arm | 0.336, 0.784, 1.000 | -Z (spike tip) | X | -90 degrees |
| leg | 0.433, 1.000, 0.287 | +X (knee plate, toes) | Z | 0 degrees |
| police walker | 0.824, 0.869, 1.000 | +Z (plow) | X | +90 degrees |
| riot drone | 0.645, 0.575, 1.000 | +X (lamp eye) | Z | 0 degrees |

Unity's glTF import flips handedness, so check the yaw on import. **Pivots** below are fractions of each mesh's bounds: **u** across the lateral axis (0.5 is centre), **v** up from the bottom (0 bottom, 1 top), **w** along forward (0 back, 1 front). They were read off vertex plots and textured side views, so treat them as plus or minus 0.05 to 0.07 and drop the real pivot in by eye.

| Mesh | Pivot | u | v | w |
| --- | --- | --- | --- | --- |
| torso | shoulder sockets (left, right) | 0.08, 0.92 | 0.58 | 0.55 |
| torso | hip attach points (pelvis plate underside, left, right) | 0.30, 0.70 | 0.03 | 0.45 |
| torso | cockpit lens | 0.50 | 0.75 | 1.00 |
| minigun arm | shoulder (the round cap at the top) | 0.75 | 0.85 | 0.14 |
| minigun arm | elbow bend | 0.50 | 0.50 | 0.22 |
| minigun arm | muzzle tip | 0.35 | 0.24 | 1.00 |
| bunker arm | shoulder (centre of the dome) | 0.50 | 0.85 | 0.38 |
| bunker arm | elbow (sleeve meets bunker housing) | 0.50 | 0.47 | 0.35 |
| bunker arm | spike tip | 0.50 | 0.21 | 1.00 |
| leg | hip (top ring) | 0.50 | 0.87 | 0.40 |
| leg | knee (middle ring, plate sits further forward at w 0.64) | 0.50 | 0.52 | 0.50 |
| leg | ankle | 0.50 | 0.19 | 0.45 |
| leg | sole | 0.50 | 0.00 | 0.50 |
| police walker | front hips (left, right) | 0.22, 0.78 | 0.58 | 0.62 |
| police walker | rear hips (left, right) | 0.22, 0.78 | 0.58 | 0.23 |
| police walker | front knees | 0.22, 0.78 | 0.41 | 0.56 |
| police walker | rear knees | 0.22, 0.78 | 0.37 | 0.15 |
| police walker | ankles (front, rear) | 0.22, 0.78 | 0.10 | 0.62, 0.12 |
| police walker | plow front edge | 0.50 | 0.35 | 1.00 |
| riot drone | rotor hubs, upper pair (rear) | 0.15, 0.85 | 0.82 | 0.27 |
| riot drone | rotor hubs, lower pair (front) | 0.15, 0.85 | 0.33 | 0.74 |
| riot drone | lamp eye | 0.50 | 0.70 | 1.00 |

The six parts have no skeleton; they are rigid pieces for the procedural rig's pivots. The Breaker bunker arm came out in an L shape (vertical sleeve, level housing) rather than hanging straight, and the minigun arm has a bent elbow, so both keep the elbow as a real joint; a straight pose would need a re-run.

## Self-check against the bible

Crew parts are pink and slate with cyan lights and graffiti; the government walker and drone are red on gunmetal with no pink or cyan. The walker's reference has black and yellow hazard bands on one front leg only; the drone has them on every rotor. The torso has one big pauldron and one half-seen one, as in the three-quarter reference, so left and right are not mirror twins. Image text from the references (CO-OP, graffiti glyphs) is baked into the textures and is not canon.

## Tripo meshes in game

2026-11-02 · juicer look pass, views only (`unity/Assets/Hardlight/Runtime/TripoKit.cs`, `TripoRig.cs`, `EnemyView.Tripo.cs`, `HlInkLit` shader). Captures: [`tripo-street.png`](../tripo-street.png), [`tripo-combat.png`](../tripo-combat.png), [`tripo-closeup.png`](../tripo-closeup.png), and the same frames with and without the meshes in [`tripo-vs-primitive.png`](../tripo-vs-primitive.png). **F1 flips Tripo meshes and the old primitives**, default Tripo, for the raid, the garage and every live enemy.

**How it is wired.** The six GLBs are copied to `unity/Assets/Hardlight/Resources/Meshes/` (glTFast imports them as prefabs, as InkPoc loads `breaker.glb`; this adds about 25 MB beside the originals here). `TripoKit` takes the mesh and the baked texture, shrinks the 4096 px texture to 2048 DXT5 (4 MB instead of 64 MB each) and mounts each mesh on a pivot given as the README's u, v, w fractions. Shading is `Hardlight/InkLit` with the texture as albedo, so the outline, hatch, wash and night grade apply as to the set dressing; new shader knobs `_MapSaturation` (1.35) and `_MapGamma` (1.45) deepen the pale baked ink, and `_SeeThrough` 0 keeps actors out of the camera stipple. The primitive rig stays underneath, hidden. Total yaw to face +Z in Unity: torso 90, minigun 90, bunker 180, leg 90, walker 0, drone 90 (the README table plus the GLB's 90 degree scene node; glTF yaw reads with the opposite sign after glTFast's handedness flip).

**Breaker.** Torso on the torso pitch pivot (2.24 rig units per mesh unit, legs 1.9, minigun 1.55, bunker 1.7, so the whole mech stands about 3.6 of the rig's 3.7 units), arms on pivots at the torso's shoulder sockets that copy the procedural arm pose (recoil, wind-back, pile strike; the bunker mesh also slides forward with the lance), legs under the pelvis, the right one mirrored. A rigid leg takes the hip swing plus half the knee bend, so the foot stays near level. Sizes were checked against the primitive rig side by side: height, width and reach match within about 15 percent.

**Police walker and riot drone.** Same pivot and footprint as the primitive build (walker length equals the sim's `H`, so Elite walkers are 1.3 times larger; drone span is four times the sim radius). The walker bobs and rolls with its speed and leans on Tell, Charge and stagger as before; the drone hovers and tilts. An Elite walker is tinted warmer (the amber trim cannot be a separate part on a rigid mesh). Hit flash, mark ring and the Tell glow all still work.

**What reads well.** The ink look is the biggest gain: the baked lines and washes survive the outline pass, so close up the Breaker looks like the boards, with graffiti, skulls and the pink eye. The pink and slate crew colours and the red government colours hold at game distance; the hazard-banded rotors make drones readable at range, and the quadruped walker reads as a different animal from the Breaker, which the primitive biped did not. The torso silhouette (big pauldron, two vents) is a clear shape from behind.

**What does not.** (1) Rigid parts: the minigun barrels cannot spin (the arm shudders instead while firing), walker legs and drone rotors do not move, and the leg is one piece, so the knee does not fold; a skinned re-run or split parts would fix it. (2) The primitive reactor pack and jet nozzles are gone from the back: the Tripo torso has vents, not a pack, so jets are only the particle burst now. (3) The bunker arm is chunkier than the primitive lance and its spike stops near the torso's front plane at rest, so the pile reads shorter until the strike drives it out. (4) The baked light is pale: without the gamma the Breaker reads lavender instead of pink at night, and even with it the mech is darker and cooler than the primitive in moon shadow. (5) The over-the-shoulder camera keeps the mech small in the lower left and the see-through stipple often covers it, so the new detail is mostly seen in the garage and in the closeup. (6) Image text baked into the textures (CO-OP, glyphs) still reads at close range and is not canon.

**Cost.** Editor, 1280x720, wave 5 with 4 to 7 enemies on screen: about 210 fps with the meshes and about 195 with the primitives (no measurable cost: the meshes are shared and every walker and drone is its own SRP-batched draw with a per-unit material copy for the hit flash). Triangles: the Breaker is 67k (torso, two arms, two legs), a walker 14.7k, a drone 13.5k. Load: the six assets take about 2.7 s once at raid start (`TripoKit.Prewarm`), mostly texture shrinking; a build would want pre-shrunk textures (2048 JPEGs in the GLBs) to cut it. Texture memory is about 32 MB for all six.
