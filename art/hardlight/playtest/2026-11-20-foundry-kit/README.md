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
