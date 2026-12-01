# Foundry 2 grey box: level design and art critique (2026-12-01)

Source: `tools/maps/foundry2_compose.py`, plan sections 2.1 and 3, `topdown.png`, the refinery and cooling voxel previews, two pack stills.
Judged from the script and the top-down only: nothing was played, and no in-game capture was seen. Coordinates are x, z in metres.

## Verdict

1. The skeleton is right: an L-shaped 734 m Convoy (about 4 min rolling), three relays in three kinds of space, a boss floor framed by the bay and the tower.
2. Not ready to dress: the Warden's "clear" disc has four decks standing in it, two Convoy doors open into a wall, and the dock finale has no door ahead.
3. Biggest art risk: the refinery hero is 117 x 172 m of near-solid orange, and the grey box reserves neither its footprint nor a palette split.

## Findings, most important first

### 1. block, Warden arena: the four crane decks stand inside the clear disc, and at 14 m no jet reaches them
Decks at (431|519, 211|299) have inner legs 54 m from the centre (475, 255); the disc is 63 m. Jets reach about 9 m.
Fix, line 105: centres become `(422, 202), (528, 202), (422, 308), (528, 308)` (inner corner 66 m out). Same loop: deck `y` 14 to 9, leg `h` 14 to 9.
If jets are proven to reach 14 m, keep 14 and only move them.

### 2. block, Convoy: D8 and D9 open into the east lane's north wall; the held checkpoint and the dock have almost no door ahead
D8 mouth (446..454) and D9 mouth (506..514) lie inside the wall boxes `B(410,0,354,50,8,2)` and `B(490,0,354,48,8,2)`.
At checkpoint 2 (arc 549) the only door 30 to 120 m ahead is D8, 85 m off; for the last 40 m to the dock no door is ahead at all.
Fix: move D8 to `pos [430,0,357]`, `mouth [426,353,434,357]`, `routeM arc(430,340)` (65 m ahead of the checkpoint).
Replace the two north wall boxes with `B(410,0,354,16,8,2)`, `B(434,0,354,26,8,2)`, `B(490,0,354,16,8,2)`, `B(514,0,354,24,8,2)`.
Add D10 at the dock's east gate: `pos [584,0,337]`, `facing 1`, `mouth [580,333,584,341]`, `hatchY 10`, `routeM arc(550,340)`.
Not checked: whether `hatchY 10` lets units drop over an 8 m wall. If it does, only D10 and the D8 move are needed.

### 3. fix, furnace zone: the grey box does not reserve the refinery's real footprint, so site B, D3, the slag channels and the rails sit inside the hero
The grey box draws a 24 m tower and three 10 m columns in a 140 x 150 m void; the voxel hero is a 117 x 172 m mass, mostly solid deck.
Fix: stamp the refinery shape (or a `Slate` ghost of its occupied columns) at x 232..349, z 100..272, stoves to the west, before any other zone work.
Then run a column check: site B's ring centre needs 80% free columns with 12 m headroom within 20 m. If (300, 215) fails, slide B east in 10 m steps.
Clip the rails to z 40..98 and delete the two `Ochre` slag paints (the hero brings its own).
The hero's south face at z 100 then closes the canyon's north side (finding 4), and D3 (260, 97) becomes a door in that face.

### 4. fix, Convoy corridor: two long open flanks make the "tight corridor" a field
(a) Canyon north side, x 230..372: open to the casting floor, and D3 stands in open ground. Solved by finding 3; until then add `Slate (232,100,349,125,16)` to the filler list.
(b) North lane east side, z 216..322: 106 m open onto the apron, and D7 has no building behind it.
Fix (b): add `B('Slate',409,0,226,2,8,66)` (gaps stay at z 216..226 and 292..322, the checkpoint plaza and D7's mouth).
Back D7 with a guard hut `B('Slate',413,0,294,6,10,12)`; the hut and wall sit outside the 63 m disc and give boss-fight cover on the west.

### 5. fix, hazards: none sits in front of a door, and H1 pours on the truck's own stop
H1 covers the full lane at x 194..206 where the truck halts (205). D1, D4, D5, D7, D8 and D9 have no hazard at their mouth.
Fix: H1 `rects [164,62,176,72]`, `trigger [170,12,63]` (D1). H2 `disc [300,70,8]`, `trigger [300,12,63]` (D2).
H3 `rects [383,122,391,138]`, `trigger [382,10,130]`, stop 3 (D4, in the wall gap). H4 `rects [383,224,395,238]` (D6's gap).
H5 `disc [510,349,7]`, `trigger [510,10,355]` (D9). Add H6 `burst`, `disc [430,349,7]`, `trigger [430,10,355]`, stop 5 (new D8).

### 6. fix, Sabotage: the sites are a line, not a triangle, and the way to the pad is a 7 m alley
A (75, 230), B (300, 215), C (460, 385) lie west to east, so the order is always A, B, C, then a 320 m run with no objective.
The straight way south to the pad (520, 70) is the 7 m gap between the hall's east wall (x 448) and the filler at x 455.
Fix: in the filler list change x0 455 to 468 on `(455,22,..)`, `(455,100,..)`, `(455,150,..)`: a 20 m street, and a south exit for the boss floor.
Move the three apron tank cars to x `(470, 493, 516)` so they clear that street.
Order freedom needs a site move (A to the conveyor yard near (245, 320) would give a real triangle); that departs from the plan, so it is an architect call.

### 7. fix, tank farm: the basins are solid 6 m plateaus and the catwalk floats 2 m above them
"Low maze of bunds" is two 54 m slabs; a deck at 8 m over a 6 m top is neither a roof route nor cover.
Fix, replace line 48 per `cx`: a 3 m bund ring, `B('Stone',cx-27,0,214,54,3,2)`, `B('Stone',cx-27,0,266,54,3,2)`,
`B('Stone',cx-27,0,216,2,3,50)`, `B('Stone',cx+25,0,216,2,3,50)`, and a tank `B('Stone',cx-10,0,231,20,8,20)`.
The deck `B('Deck',55,8,238,65,1,6)` then bridges the two tank tops, R1 (85, 9, 241) stays, and its three legs can go.
Cut a 6 m gate in each ring's south wall at x cx-3..cx+3 so the site A ring is reachable on foot.

### 8. fix, visual: orange floods the palette, so the hero has no read and hazards will vanish
In the refinery preview orange is about 70% of the faces, red is specks, white is absent; the pipe run and conveyor are orange too.
Fix in `iz_palette.json`: `rust_panel` on structure (frames, trestles, decks, casting-house walls) to gunmetal; orange only on round vessels and pipes.
`concrete_main` to grey, `metal_panel` to white (tank shells, hall cladding), `red_panel` and `yellow_panel` to red.
Target on any hero: gunmetal and grey 60%, orange 25%, white 10%, red 5%. Reserve orange tank cars and valves for shootable hazards.

### 9. fix, visual: thin parts voxelize to speckle
Cooling tower: light vertical dashes all over the shell and a frayed rim. Refinery: railings and small pipes become 1-voxel teeth and dots.
Fix in `iz_voxelize.py`: drop voxels with one or no face neighbour, then a 3 x 3 majority-ink pass per exposed face.
Skip source objects whose smallest bound is under 0.6 m (railings, cables); keep legs and trestles at a 2 x 2 minimum.

### 10. fix, pipe canyon: the pack run is one kinked pipe on plinths about 40 m apart, not two straight runs on 20 m legs
The piece is 283 x 24 m because of its dogleg; dropped on z 60..66 the bend swings about 15 m sideways into the lane.
Fix: two copies, the second mirrored in z, long straight section on the lane side, both doglegs bowing outward (south to z 52, north to z 100).
Grey box now: trestle step 20 to 40 (`range(100, 372, 40)`) and legs 8 m wide in x: 14 fewer posts, and the plinths become the canyon's cover.

### 11. polish, landmarks: the bay is a blank 95 m wall and the west half has no tall marker
Fix: replace `B('Slate',538,0,215,62,95,80)` with a door recess: `B(568,0,215,32,95,80)`, `B(538,40,215,30,55,80)`,
`B(538,0,215,30,40,10)`, `B(538,0,285,30,40,10)` (a 60 x 40 m mouth, 30 m deep; the Warden fits under it).
Add the plan's bridge crane: `B('Rust',409,26,252,129,3,6)` with a west leg `B('Rust',409,0,250,3,26,10)`.
West marker: a flare stack `B('Rust',84,0,205,4,45,4)` beside site A, tip in sodium orange.

### 12. polish, rail crossing: the rails start under a warehouse and stop in open ground
Fix: split filler `(105,22,360,52,16)` into `(105,22,340,52,16)`; start the rail paints at z 4 and end them at the hero's south face (z 98).

## Keep

- The L route: three legs, two turns, no doubling back, and the truck drives through a roofed hall mid-run.
- Door gaps cut for D4 and D6 in the lane walls: the right pattern, copy it everywhere (finding 2).
- Relay spread: catwalk, tower deck, hall floor; about 840 m insertion to terminal through every zone.
- The apron's size (126 m square) and its framing: bay east, cooling tower north-east, furnace west.
- Tank cars on the apron's south siding as boss-fight bursts, outside the disc.
- The cooling tower voxel shape: the hyperboloid reads at 1 m; gunmetal on a pale base is the palette to match.
- The dock: walled yard, two gates, a crane deck over the truck.
