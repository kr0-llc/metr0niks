# V3: floating props and boxes (2026-11-22)

kr0's web report `20261118202128-ef6d39ef` (build 0bbfc012, level 1 Undercity, raid seed 92776168, district seed 4, mech at x 60.3 z 156): "the map is full of these props and boxes that are sort of floating in the air". Triage: `feedback/human/web/2026-11-22-triage.md` row V3.

All captures from today's main (f15cb55e) in one Editor: look shader FLAT, audio muted, `seed 92776168; restart`, `freeze on; tp 60.3 156; cam chase`, gameplay camera with the HUD at 1280 x 720. The yaw is set by hand (north = yaw 0, west = yaw 270), pitch -8.

| File | What it shows |
| --- | --- |
| `before-report-view-north.jpg` | Before: AC units hang in the sky over the red and teal roofs (top left) |
| `after-report-view-north.jpg` | After: the same units sit on their walls under the roofline |
| `before-report-view-west.jpg` | Before: four AC units float over the cream building and the red tower |
| `after-report-view-west.jpg` | After: the same units sit just under the cream building's cornice |
| `after-undercity-roofs-a.jpg`, `-b.jpg` | Sweep of the Undercity roofs, after the fix. Rendered by a second camera, so no ink or flat post pass, no fog. The grey blocks in the sky are the outskirts skyline cards, which fog hides in game |
| `after-foundry-4242-roofs-a.jpg`, `-b.jpg` | Foundry op 2 check (`convoy 4242`): roofs and hall walls, after. Same camera note |

What was wrong: `HlDressing.Place` hangs an AC unit 12 to 19.7 m up on any wall of 13 m or more, and a trim band at 9.5 m on any wall of 7 m or more. On a lower wall the piece hung over the roof. On the report's raid, 116 of 439 AC units and 36 trim bands floated; on Foundry 4242, 94 pieces. Undercity roof clutter, roof props, street props and the pole and rooftop boards all stood on solid ground.

Fix (view only): `HlDressing.Seat.cs`. After the boards are placed, `Build` seats every wall piece. A hanging piece comes down so its top sits 0.4 m under the lowest wall top across its width. It is not drawn when its wall is too low to keep it above the mech's 11 m headroom, or when the lowered piece would land on a board (it stays in the list, so nothing keyed on the list moves). `Place` is unchanged, so the boards' order (the sim's propaganda ids) and every pin stay as they were. The test is `HardlightFloatingPropsTests`.
