# Visual critic r2: SailOut Uplink, end to end (2026-12-02, after C-1..C-9)

Method: Play Mode under the shared lock, Play stopped after every run, scene never saved. Route = SoRoute.WalkSpine (A* with Bell-E's controller): all 10 legs pass, 891 m, so the run is walkable end to end. 41 route poses every 22 m at 3.5 m eye height (`route-*.jpg`, `probe-*.txt`), 64 hand poses (gates, vault doors, 7 high, 6 edges, relay roofs), 10 chase-camera shots with the mech teleported onto the beats. Captured in **LIT (what Play starts in)** and **Toon "Current bright"** (L key), 10 poses also in Current and Night neon.

**What the "default look" is:** Play still starts with `SoLook.Toon = false` (LIT, the packs' own look, kr0 2026-11-30). "Current bright" is only the profile the toon look opens on (`SoLookPresets.Default`; the pause-menu LOOK cycle goes LIT, then Current, then Current bright...). So kr0 sees LIT first, not Current bright, unless he presses L.

## Light and readability numbers (gray 0-255, 41 route poses)

| Look | Route mean | Pixels <20 | Lower half | r1 route (lit) |
| --- | --- | --- | --- | --- |
| LIT (Play start) | 47 | 28% | 52 | 23 / 58% / 19 |
| Toon Current bright | 96 | 7% | 110 | Toon Neon dusk was 66 / 14% |

On the 10 comparison poses (`looks-compare-lit-cb-current-night.jpg`): Current is as dark as LIT (mean 11-111, 20-84% crushed, H3 overview 11 with 84% black); Night neon 46-160; Current bright 44-146. The brightness win is in toon Current bright, not in LIT. LIT is better than r1 (light pass: 14-43 lights within 35 m everywhere vs 0-9 in the east before; sum intensity 500-2000 vs 5-250) but still 28% crushed.

Per stage (route poses, lit mean / lit crushed % | Current bright mean): insertion 43/30 | 110; slum relay base p03 37/30 | 97; slum 110 m p05 **23/52** | 68; slum gate p09 47/24 | 104; avenue p10-p12 35-38/19-30 | 83-90; overpass 154-176 m 34-40 | 85-90; north street p25 28/46 | 85; corp gate p13-p15 36-45/27-35 | 85-90; megablock p16-p17 48-51/22-35 | 89-98; plaza approach p18 **26/62** | 100; plaza p19-p20 44-65 | 108-132; forecourt p21-p22 56-79 | 107-115; deck p39-p40 84-95/9-13 | 141-144. Full table: `luma-route.txt`, `luma-poses.txt`.

## (a) Fixed or not, vs r1

| id | r1 finding | r2 | Evidence |
| --- | --- | --- | --- |
| B1 dark default | lit mean 23, 58% under 20 | **partly** | LIT 47 / 28% (`route-lit-*.jpg`); toon Current bright 96 / 7% (`route-cb-*.jpg`). Still starts LIT, which is the dim one; p05 (slum 110 m) 23 / 52%, p18 26 / 62%, E4 17 / 51% |
| B2 city floor black past the kit edges | | **fixed in toon, still broken in LIT at the south edge** | `edge-south-cb.jpg` tiled floor; `edge-south-lit-black.jpg` E4 (150,-88) floor is black, 51% pixels crushed, cam sees the floor stop in a black bar |
| B3 `Water 1` flat mint | | **fixed** | s03/s07 floors read as slum tile in both looks (`route-cb-0.jpg`) |
| B4 CYBERBR0 / sign text through blocks | | **fixed** | `SoSignText.shader` now `ZTest LEqual`, `Cull Back`; gate-1 sign legible from both sides (`gate1-west-cb.jpg`, `gate1-east-blank-screen-cb.jpg`), no text bleeding through the block at (-25,5,-17) |
| B5 link road low slab | 3.05 m headroom | **fixed** | upward rays x 64-98, z 0-14 from 0.6 m: no hit within 8 m. Route clearance scan: nothing on the centre line under 4.7 m (see below for side items) |
| B6 outline black band | | **partly** | far ground is now a smooth dark-blue fog band at the horizon, not black outline ink (`edge-south-cb.jpg`); in LIT it is still a hard black bar (E4) |
| B7 placeholder beacons and lock cubes | | **still broken** | 3 relay beacons + terminal beacon are 2 m x 120 m `Sprites/Default` flat cylinders (alpha 0.55 cyan, 0.22 pink) with a flat disc; lock Targets are still primitive red Cylinder+Sphere pills on the route (`targets-red-pills-cb.jpg`). New: 12 maintenance droids each carry a 0.9 x 28 m flat beam (blue repair, orange overdrive) |
| B8 primitive vault cameras | | **still primitives, but small** | scan: `V1_Lens` spheres 8, `V1_Steel` cubes 14, cylinders 3. They read as a black box with a red LED on a wall (`vault-mb-cb.jpg` area); not noticeable from the street |
| U1 empty seams | x 64-98 z 10; x 218-240 z 50 | **fixed** | Gate 1 at x 76 and Gate 2 row start x 224..312 dressed (`gate1-west-cb.jpg`, `gate2-west-cb.jpg`) |
| U2 empty climax | podium 4 lights, bare plain | **partly** | 38-43 lights within 35 m, mean lit 56-98; forecourt with bollards, planters, white searchlights, terrace. The deck itself (p39-p40, `deck-end-cb.jpg`) is still a bare hex floor in a box with the red beam |
| U3 edges stop dead | | **partly** | floor textured to the edge now, but every edge still ends in a flat dark band and nothing beyond it (E2/E4/E5/E6) |
| U4 three kits at three light levels | slums 51, avenue 43, east 5 | **mostly fixed** | lit mean by district 38-48 slums / 34-45 avenue / 36-55 row / 56-98 east; district tints visible in toon |
| U5 unused packs | Ads 0/1093, Neon City builder 676/1818 | **not re-measured** | not checked this round |
| U6 four identical vault doors | | **partly** | four different compounds (avenue: building facade with fire escape; row: concrete block; podium: red-lit CityWalls) but the door, the "5" and the amber ring are identical (`vault-*-cb.jpg`) |

## (b) New broken visuals, ranked

| # | class | sev | world position / pose | capture | cause | smallest fix |
| --- | --- | --- | --- | --- | --- | --- |
| N1 | light | major | start look is LIT: route p05 (about 110 m along, slum alley) lit 23, 52% crushed; p18 (396 m route, near (405,2.5,55)) 62% crushed; E4 (150,2.5,-88) black floor | `slum-dark-lit.jpg`, `edge-south-lit-black.jpg` | Play starts in LIT; LIT has no sun; `SoCityFloor` stays near black in LIT | start in toon Current bright (set `SoLook.Toon = true` in the scene) or lift LIT ambient and the city floor |
| N2 | other | major | flat 2.2 m beams wash the screen when the camera enters one: relay roof (-31,12.5,-1), overpass deck (160,9.5,41), plaza (426,2.5,62), terminal (485,8.5,62) and any of 12 droid beams (e.g. (112,2.5,-48), (205,2.5,-55), (290,2.5,50), (340,2.5,-65)). Chase cam sits 10 m behind the mech so it only happens when the player turns the camera or the mech stands in the beam: the relay centre where the mech must stand (beam 2.2 m, camera 10 m back, normally outside) | `proof-beam-wash-overpass-lit.jpg`, `proof-droid-beam-wash-cb.jpg`, `proof-terminal-beam-wash-cb.jpg` | `Sprites/Default` cylinders, no soft edge, no camera fade | fade alpha by camera distance (0 inside 3 m) or use a soft-edge beam shader |
| N3 | other | minor | red training Targets (Cylinder+Sphere pills) stand on the slum leg, e.g. (-26.6,2.9,-19.7) and (-36,-1,-2); each blocks the chase camera's line to Bell-E's head (probe: BLOCKED by Target/Sphere, Target/Cylinder) | `targets-red-pills-cb.jpg` | primitives, URP Lit, no collider exclusion for the camera | put the Targets on the camera's ignore layer, or a prop mesh |
| N4 | other | minor | Gate 1 east face: the State screen under the sign is a plain black rectangle (92-98, 2.5, 5) looking west | `gate1-east-blank-screen-cb.jpg` | screens built one-sided with content on the west face only | give the back face the same screen or the sign colour |
| N5 | texture | minor | back of the podium vault compound, (560,2.5,62) looking west: a large concrete wall with big blotchy blue-white speckle (texture at about 10x the scale of the kit concrete) and a hard black slab overhead | `edge-east-cb.jpg` | CityWalls base texture scale on the vault compound; the slab is the compound roof or Slim-merged cap | scale the UVs or swap to the kit concrete |
| N6 | other | minor | north street (190,2.5,62) and route p25: a 2x2 stack of windowless dark panel blocks fills the view straight ahead and to the right; reads as a placeholder wall (frontage fill) | `north-street-blank-blocks-cb.jpg`, `north-street-route-cb.jpg` | lot-grid filler blocks with the panel texture only | window or sign decals on the street faces |
| N7 | other | minor | searchlights at the forecourt: four hard-edged white 3 x 92 m `LightFocus00` bars, not cones, vertical, no glow | `gate3-searchlights-cb.jpg` | Unlit white mesh at q 3000 | taper and fade by height |
| N8 | scale | minor | side clearances on the route: bus stop roof 2.1 m over the lane edge at (375,49), sunshade 3.5 m at (-37,1.6), ramp underside 3.4 m at (155,23) (1.6 m off the centre line, inside the 4 m mech's arm span but not on its path) | `probe-cb.txt` rows, probe in report text | kit props | none needed |
| N9 | float / sunk / hole / zfight / pink | none found | no pink or error shader and no null material on every renderer (renderers=13583 disabled=127) (scan: ERR empty); no sky hole under any pose (voidBelow 0 except the two overview poses 6 px); no object in the 3.0-4.7 m band on the centre line; gates clear the mech (Gate 1 sign at 14 m, gate 2 and 3 frames above 6 m) | | | |

Not reproduced as broken: the black ceiling at s14/s17 (inside a kit block: my pose, the route does not enter it).

## (c) Weakest five stretches

1. **Slum alley, route p03-p06, (-30,-16) to (-45,10), 66-132 m**: lit mean 23-37, 52% crushed; slabs of angled kit walls fill the lens (`route-lit-0.jpg`, `route-cb-0.jpg`).
2. **North street and avenue north frontage, route p24-p25, (175-200, 62)**: the blank panel stack ahead; dark in LIT (28 / 46%) (`north-street-blank-blocks-cb.jpg`).
3. **Plaza approach, route p18 (396 m) about (405,2.5,55)**: a long smooth wall on the left and 62% crushed pixels in LIT (`route-lit-2.jpg`).
4. **Uplink deck, route p39-p40 and s45-s47 (476-500, 8.7, 62)**: the goal is a plain hex floor in a bare room under a pink beam; no hero object, nothing says "Uplink" (`deck-end-cb.jpg`, `deck-end-lit.jpg`).
5. **Edges, E2/E4/E5/E6 (-70,10), (150,-88), (340,138), (400,-80)**: floor to a dark fog bar to flat sky; the south edge is black in LIT (`edge-south-lit-black.jpg`).

## (d) Readability (chase camera, teleported mech, 8 beats; `chase-bellE-cb.jpg`, `chase-bellE-lit.jpg`)

- **Bell-E**: in view at every beat in toon (outlined, clearly separated). In LIT he is dark grey on dark pavement (mean around 40) and reads weakly at b06 (north street) and b08 (megablock): in LIT lighten the rim or the mech colour. At b01 the camera is 3.8 m from him at spawn (no pull-back), the chassis fills the frame bottom.
- **Drones**: 5 at start (3 at relay beacons (-31,17,-1), (160,15,41), (426,7,62), 2 near the slum (1,17,-2), (-3,9,-1)), 6 in the Uplink phase. In view at 5 of 8 beats, at 20-100 m, as white-hot silhouettes with outline in toon; in LIT they are mid-grey and hard to pick out at beat 3-4 beyond 40 m.
- **Next goal**: the relay and terminal beams are visible as tall cyan or pink columns from 76-440 m at most beats (probe: terminal beacon inside the frustum at b03 through b11, plaza beacon at b03 through b09, overpass beacon from b03). The red State beacons and targets also pull the eye. Weak spots: from the insertion the first goal (slum roof relay) is only visible behind a block (b01/b02), and at b04 (116,4.1,35) the chase camera sits against a kit block and the view is a wall (lit: black slab, cb: wall panels, `chase-bellE-lit.jpg` bottom left).

## Patterns that one fix clears

- Start in toon (Current bright) or lift LIT: clears N1, B1, most of the weakest-stretch darkness.
- One soft beam shader with camera fade: clears N2, B7 beams, N7 searchlights and the droid beams.
- A real Target prop on the camera ignore layer: clears N3 and the red-pill look.

## Files

Report and captures: `/home/kr0/Developer/Metr0niks/.claude/worktrees/dazzling-mclaren-c8f927/feedback/synthetic/visual-critic/2026-12-02-sailout-uplink-r2/`. Raw captures (1280 x 720) and poses: `/tmp/claude-1000/visual-critic/2026-12-02-r2/` (`poses.txt`, `route.txt`, `path.txt`, `cap.cs`).
