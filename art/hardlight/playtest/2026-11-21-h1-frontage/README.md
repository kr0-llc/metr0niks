# H1 street frontage preview (2026-11-21), view only

Seed 4242 (the H1 rect, its marks and every strip count are the same on every Foundry seed: H1 = x 64..108, z 196..244, one Ambush mark at 100,229, no K11 ray reaches it). Dev toggles on `KitPlan`: `FrontageOn` (default off), `FrontageRingM` (10), `FrontageFull` (C: ignore ring and K11), `FrontageOverlay` (yellow ring squares, red K11 rays).

Strips (4 m each) on seeds 1-60: ring 10 m = 1 (min 1, avg 1.00, max 1; seed 4242 1); 6 m = 6; 3 m = 6; C (full) = 6. K11 rays crossed by the full front: 0. Marks whose 10 m ring it enters: Ambush@100,229 only.

Camera poses (world m): street = (128, 4.5, 214) looking at (108, 5, 232); south = (120, 4.5, 196) looking at (108, 5, 236); top = (118, 60, 205) looking at (108, 0, 232); high = (122, 30, 170) looking at (110, 2, 232).

Configs: `off` = A (no frontage); `10m` = B (today's lone slab); `6m`, `3m` = looser ring; `full` = C (fully built, overlay on). Each has `-night`/`-day` (street pose, also saved as `-street-`), `-south-`, `-top-`.

- `h1-front-{off,10m,6m,3m,full}-{night,day}.png` and `-street-` copies: street level
- `h1-front-*-south-{night,day}.png`: oblique along the road from the south
- `h1-front-*-top-{night,day}.png`: 60 m above (day fog washes out above about 90 m)
- `h1-front-3m-high.png`: 30 m up looking north along the road, 3 m ring, night
- `h1-front-compare-night.png`: off / 10 / 6 / 3 stacked
- `h1-front-drive-A-off.mp4`, `h1-front-drive-C-full.mp4`: 25 s street-level drive south to north along x 124, 1280x720, 30 fps, night, god and freeze on
