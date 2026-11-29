# S7 round 7 (2026-11-24): stations 05 and 02, street life

Frames (night, play camera, mech in frame, `-before` beside each; day versions `*-day-before/after.jpg`; hero pose too): `station-05.jpg` (mech at (150,205): camera inside the stall rows), `station-02.jpg` (mech (40,97)), `lane-x40.jpg`, `lane-x120.jpg`, `lane-x140.jpg` (re-shot, unchanged this round: lane x140 accepted as is). Draws in `stats-r7.txt`.

## What changed (view only, nothing new collides)
- The street at station 02 now gets the market treatment (second `MarketAt` seed (30, 97)): stall rows on both sides, 14 m clear aisle, bay outlines, floor marks, strings across.
- Both streets: street life in the aisles between stall blocks, on the kerb only: food carts with lit awnings, kiosks with a lit window and board, parked vehicles (warm head lamps, red tail lamps), barrels and crates (`UndercityDressing.StreetLife`).
- Overhead across both streets every 5 m: cables, light strings and laundry banners (cloth pieces) hanging at 11 m and up.
- Choice on the centre: the centre 14 m holds only flat marks (arrows, hatched boxes with cones, tyre lines, manholes) and the overhead strings, no standing pieces. Non-colliding stalls in the middle would read as walk-through ghosts when the mech crosses, so the life sits on the kerb sides and the side stalls stay at the edges.

## Honest read against the line
- station-05: lit stalls and a vehicle on both kerbs, a kiosk and carts in the gaps, three light strings and banners over the middle, hatched boxes and tyre lines under the mech; clear aisle. Meets "things in the centre (light strings, marks) with a clear aisle"; the cart/kiosk/vehicle sit at the sides (right kerb: a vehicle with red tail lamp visible), not in the middle.
- station-02: stalls and carts on both sides, a vehicle on the right kerb, hatched boxes and arrows in the middle, long wet paint dashes; no overhead strings in this frame (the camera sits west of the wired stretch). Closer to the line than before, but the overhead is thinner than at 05.

## Tests, pins, the "tag"
ViewTests 15/15, CollapseDressing 19/19, PropsGrounded 45/50, FloatLint 2 kit-near (not mine). npm test: pass. No pin moved by this round (Look tests not re-run this round).
The "tag" piece (PropsGrounded, seeds 3, 13, 24, 29, 44): `HlDressing.Kind.Graffiti`, an S1 piece of the old dressing (the test says "tag off its wall"), at (153.6, y 2.6 to 11.1, 52.5) and (163.6, 11.1, 52.5). It passed 50/50 in my round 6a (on main 3917bfd4's state) and first failed when I merged main with S6b's walled lanes for round 6b, so it came in with that map change; the x 163 tag is outside my lane zone and my lane code does not touch graffiti items. Not verified on a main-only checkout (I tried hiding tags in the lane zone: no effect, reverted).
