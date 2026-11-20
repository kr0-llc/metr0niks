# Foundry kit slice 1: kit off vs on (verifier, 2026-11-20)

Editor play on kr0-linux (Unity 6000.6.5f1, Game view 1280x720, audio muted), `strike 4242` (the district reports Level.Seed 4), level 1,
`god on; freeze on; hud off; look night 0`, runner paused with `CameraFree`, camera placed by hand. Stats are `UnityEditor.UnityStats`
for the Game view frame (Editor, not a player build; no SRP batch counter there).

| View | Camera | Kit | Draw calls | SetPass | Triangles | Shadow casters | Kit renderers |
| --- | --- | --- | --- | --- | --- | --- | --- |
| street | (275.5, 6, 150), pitch 4, yaw 0 (the street between the first two halls, looking north) | off | 2940 | 87 | 1,285,629 | 242 | 0 |
| street | same | on | 2972 (+32) | 89 (+2) | 1,321,317 (+35,688) | 242 | 13 |
| high | (250, 90, 95), pitch 42, yaw 35 | off | 2621 | 75 | 865,481 | 7 | 0 |
| high | same | on | 2651 (+30) | 75 | 885,785 (+20,304) | 7 | 9 |

Kit mount (seed 4): 2970 instances placed, 2970 live, 14 kit chunks, 2 materials; layout and plan 24.9 ms, LOD1 merge of all chunks 11.7 ms;
LOD1 triangles 8,014 in all; LOD0 triangles 18,502 built at the street camera, 6,564 at the high one. Instances per chunk: max 367
(chunk 4,2), min 65. Console: 0 errors.

Look notes: the kit's mass and trim read much paler than the voxel face they cover (pale sky blue and beige over slate blue and rust),
so the halls change colour with `look kit on`; the voxel lit windows are covered by the skin at street level. No z-fighting, flipped
faces or missing bays seen at this resolution; halls past the LOD1 ring keep the voxel face as intended.

## Round 2 (feda86fd: linear vertex colours, release on destroy, lit window bays, cracks above skins)

Same setup and camera poses; captures in `round2/`, plus `round2/kit-on-street-night.png` (`look night 1`, kit on, street pose).

| View | Kit | Draw calls | SetPass | Triangles | Shadow casters | Kit renderers | Kit LOD0 / LOD1 triangles built |
| --- | --- | --- | --- | --- | --- | --- | --- |
| street | off | 2940 | 87 | 1,285,629 | 242 | 0 | - |
| street | on | 2976 (+36) | 89 (+2) | 1,349,769 (+64,140) | 242 | 13 | 34,014 / 10,456 |
| high | off | 2621 | 75 | 865,481 | 7 | 0 | - |
| high | on | 2653 (+32) | 75 | 897,833 (+32,352) | 7 | 9 | 11,444 / 10,456 |

Kit mesh memory (KitCatalog.MeshBytes, every chunk at both LODs): worst of seeds 1 to 60 is seed 17, 6,733,896 bytes (6.42 MB of the
12 MB row; 73,894 LOD0 + 12,438 LOD1 triangles). Seed 4 as built at the street camera: 3,468,660 bytes. Remount LOD1 merge 3.4 ms.
Console: 0 errors.

Look, round 2: the halls now keep the wall's slate blue and rust (the round 1 wash-out is gone, also at the LOD1 ring); lit window
bays show warm in day and night. Still reading as a grid on a box: every bay carries the same window, so long faces repeat; the tooth
caps are flat rust slabs, not angled saw teeth with glazing, so no sawtooth silhouette from the street; the furnace band does not read
as the concept's continuous glowing clerestory strip; the base band is hidden behind the existing shutter props, with no plinth or
personnel doors of its own; no downpipes, rust streaks or grime yet (the concept leans on them).

## Slice 2: the Foundry set (Blender pieces ASSET-081, recipes for every Foundry kind)

`slice2/` is slice 2 after the review round (art 0b69f45f, code b8c4cc64); `s2r1/` is its first build (a50a4d99 + 5a2e9d1d). Same
seed and setup; added a mid view (340, 22, 118), pitch 8, yaw -30, and a night pair (`look night 1`, street pose).

| View | Kit | Draw calls | SetPass | Triangles | Shadow casters | Kit renderers |
| --- | --- | --- | --- | --- | --- | --- |
| street | off | 2940 | 87 | 1,285,629 | 242 | 0 |
| street | on | 2975 (+35) | 85 (-2) | 1,333,185 (+47,556) | 243 | 14 |
| mid | off | 3306 | 95 | 1,347,843 | 114 | 0 |
| mid | on | 3342 (+36) | 95 | 1,374,375 (+26,532) | 114 | 13 |
| high | off | 2621 | 75 | 863,801 | 7 | 0 |
| high | on | 2653 (+32) | 75 | 892,213 (+28,412) | 7 | 10 |

Kit mount (seed 4): 3276 instances, 23 kit chunks, 2 materials, LOD1 merge 8.7 ms. Kit mesh memory: worst of seeds 1 to 60 is seed 19,
8,026,548 bytes (7.65 MB of 12) counted by the test; in the Editor at the street camera the 29 kit chunk meshes take 7,789,536 bytes
(Profiler). Trim atlas: 2048 x 2048 BC7, 11,185,848 bytes in the Editor (Profiler, mips and the Editor's copy included; the plan's
24 MB desktop row holds; WebGL is capped to 1024 by the meta). Console: 0 errors.

Look against kit-concept-a: the halls now read as tall plain sheds (flat slate masses, pilasters, a rust base top and cornice, one
continuous glowing furnace strip high on the long face) and from above as rows of slate sawtooth teeth. Still missing: the furnace
strip sits on the top floor (section 13), so the street camera does not see it; the middle floors are bare, so the voxel's lit and
coloured windows are gone and the street is darker and emptier at night than kit off; the north-light glazing barely reads by day;
voxel AC units and lamps float on blank walls; one shadow caster more with the kit on (dressing moved, not a skin).
