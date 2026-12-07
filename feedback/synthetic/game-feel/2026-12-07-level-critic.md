# Level critic: First Light, Undercity Uplink, Foundry Uplink (2026-12-07)

**Verdict: concerns, with one block candidate (U1).** Basis: `capture` only. The shots in `art/hardlight/playtest/2026-12-07-level-critique/` are paused, with no enemies and no HUD, so this judges the space and its first impression, not combat, markers or the scrap trail. About 55 of the 190 shots were read (list at the end). Image names below drop the map prefix where the section names the map. Not repeated here: marker clamps, the placeholder terminal, mast material, the megablock dead-end alley (QA and visual-critic 2026-12-06).

## Scores (1 to 5)

| Map | Clarity | Pacing of space | Memorability |
|---|---|---|---|
| First Light | 3: one street, one ring, but street and roof share a value in Top-down | 3: short and dense; the climax is the place you started | 2: a crop of the Undercity (`firstlight.json` `_doc`), no place of its own |
| Undercity | 2: dark mech on dark road, facades eat the frame, red is everywhere on the podium | 2: 310 m of repeating crossings, then 270 m of bare deck | 4: the sunburst figure, the eye vault and the slum-to-podium cut are real places |
| Foundry | 3: daylight and colour blocks read at once, but red means nothing and streets are not marked | 2: two long straight legs on one grey tile, then an empty disc | 3: chimneys and cooling towers at eye level; nothing from above |

## Findings, by severity

### Block

**U1. Undercity: the drop frame is two thirds blank wall.** `undercity--w00-3-418-top.jpg`, `-chase.jpg`, insertion (3,418). In Top-down the mech stands in the perimeter wall behind a cutaway circle and the lower 65% of the screen is flat grey wall top; in chase a wall slab and a red panel fill the right half. Impact: the first second of op 1's main mission reads as a camera bug, before the player has seen a street. Direction: move the insertion 25 to 30 m east onto the avenue, or stop the wall view short of the drop. Caveat: the capture stood the mech on the map's `insert` mark; if the real drop lands further in, this falls to minor. One real Top-down drop settles it.

### Major

**U2. Undercity: the insertion avenue is 310 m of the same crossing.** `w02-93-418-top.jpg` and `w04-183-418-top.jpg` are near twins: grey four-way, zebra, sodium pool, one ad board. Nothing changes until `w06-273-418` (narrower, neon, the figure ahead). Impact: the walk reads as commute, and the player cannot say where on the street they are. Direction: one distinct beat about every 100 m (a market spill, a collapsed block, a State checkpoint), and narrow the street earlier so w06's squeeze comes by x 150.

**U3. Undercity: the rail deck leg is 270 m of lane paint.** `w12-337-430-top.jpg`, `w13-337-385-chase.jpg`, `w08-337-432-top.jpg`, route (337,475) to (337,205). From above it is four lanes and gantries; at eye level one vanishing point. No cover, no side exit in view. Impact: the best vantage in the map plays as a corridor with nothing to do but hold forward. Direction: break it twice (a stalled train to climb round, a dropped span that forces the street), and open one side so the podium and the figure are in view while crossing.

**U4. Undercity: the podium is a climax by colour only.** `m02-uplink-548-205-top.jpg`, `-chase.jpg`, `m00-extract-672-262-top.jpg`, `t0-topdown.jpg`, `h3-high-ne.jpg`. The slab is about 240 by 500 m with a dozen objects; round the terminal the only cover is three crates. The cut from warm slum to cold red-striped State floor is excellent; the geometry is a car park. Impact: the Juggernaut fight has no ground to use, so every fight there plays alike. Direction: keep the flat State read but give the 55 m zone two or three height changes and hard cover a mech can break line of sight behind.

**U5. Undercity podium: painted red rings sit where the boss telegraph will be.** `m00-extract-672-262-top.jpg` (red ring and spear decal, radial red-white pad), `m02-uplink-548-205-top.jpg` (red ring at the top edge, red floor stripe, red lamp pools). The GDD stages the landing as "a red streak coming down and a ring on the ground". Impact: a first-timer cannot tell a painted ring from the one that will stomp them for 18. Direction: reserve ring shapes on the podium floor for live telegraphs; keep stripes and chevrons. Basis for the clash is on paper: no telegraph was in the captures.

**U6. Undercity: about 40% of the map has no reason to be visited.** `t0-topdown.jpg`, `run.log` marks. The route and all three relays lie in z 300 to 475; the slum south of z 300 and west of the rail (roughly 320 by 300 m, the First Light crop) holds only stale `Liberation`, `LibCamera` and `Tutorial` marks. Impact: wandering players find twelve blocks of nothing. Direction: put one relay or a vault there, or wall it off for the Uplink.

**U7. Undercity: a red State figure stands at an `Uplink` mark 230 m short of the terminal.** `m04-uplink-321-425-top.jpg`, `w06-273-418-chase.jpg`; `run.log` lists `Uplink 321 0 425` and `Uplink 548 21 205`. It is the best hook in the map (QA praised it), and it stands at the end of the first street like the goal. Impact: the player reaches it, finds no console, and learns the landmark lied. Direction: keep the figure, make that spot pay (first relay, a vault, a Krew line), or move the figure to the podium. Check whether the first mark is live or left over.

**F1. Foundry: the boss arena is a blank beige disc.** `foundry--m01-uplink-512-352-top.jpg`, `-chase.jpg`, `h3-high-ne.jpg`, `t0-topdown.jpg`. About 120 m across, one flat colour, no cover, a tower in the middle whose foot hides the console behind a cutaway. `run.log` marks 8 pits and 3 vents here and none shows in any shot. Impact: op 2's finale looks like a missing texture, and if pits and vents are live hazards they are invisible. Direction: floor the disc as a pour floor (channels, grates, pit rims, vent housings) so the hazards are the architecture. Check that pits and vents draw without the sim running.

**F2. Foundry: red is spent on brick, so the State has no colour.** `w05-130-182-top.jpg`, `m09-gate-416-262-top.jpg`, `m14-relay-144-335-top.jpg`, `w03-130-92-chase.jpg`. Red and orange are the main wall and roof colour, windows glow pink on red walls, and a Krew-pink band wraps the blue block by the arena (`h3-high-ne.jpg`). Impact: red enemies and red telegraphs will sink into red sheds, and pink stops meaning Krew. Direction: push the brick toward rust-brown, keep pure red and pink for State and Krew.

**F3. Foundry: one grey tile for street, yard and apron.** `w07-130-272-top.jpg`, `w05-130-182-top.jpg`, `w00-32-66-top.jpg`. The route's west leg (130,92) to (130,305) is 213 m straight on the same slab with two faint lines; nothing says road. The east leg works better (see keep 3). Impact: the player steers by marker alone and the yards read as untextured. Direction: three ground values (road, yard, plant floor), and more of the worn lane paint.

**F4. Foundry: the drop faces an empty lot.** `m00`/`w00-32-66-top.jpg`, `-chase.jpg`, `h1-high-sw.jpg`. Two painted squares on a bare apron, the plant 100 m off; from above the plant sits in a wide dark margin. The far cyan beam and the crane do give a direction. Impact: no hook; thirty seconds of walking to the first thing. Direction: start the drop inside the depot at (88,66), or bring the depot to the drop.

**A1. All maps: the mech is a dark shape on a dark floor in Top-down.** `undercity--w02-93-418-top.jpg`, `firstlight--w02-150-118-top.jpg`, `foundry--w07-130-272-top.jpg`. About 60 px tall, gunmetal with two small pink patches; in chase the pink reads instantly (`firstlight--w00-60-118-chase.jpg`). Impact: kr0's lens loses the player's own mech first in a crowd. Direction: tech-artist call; a pink rim or ground disc in Top-down only.

**A2. Undercity and First Light: facades cover a third of the Top-down frame.** `undercity--w06-273-418-top.jpg`, `firstlight--w01-105-118-top.jpg`, `firstlight--m06-vault-167-191-top.jpg`, `undercity--m09-relay-330-470-top.jpg`. Tall blocks lean in from both sides, and roof and road share a dark value; at the First Light vault and the megablock relay the mech is behind a roof with a cutaway. Impact: side streets, the vault door and whatever stands at the kerb are hidden in the lens kr0 plays. Direction: lower or fade the storeys above about 12 m in Top-down, and lift roofs a value step above the road. Caveat: capture yaw follows the route; play yaw may differ.

### Minor

**L1. First Light: the climax is a bare crossroads, and it is the first one.** `firstlight--w00-60-118-top.jpg`, `w01-105-118-top.jpg` (white ring, centre near (88,118)), `m01-liberation-160-118-top.jpg`. Three waves and the Elite play on a plain four-way next to the drop, with no cover inside the ring. The `Liberation 160 0 118` mark shows no zone at all; it looks stale. Direction: give the ring one authored thing (the Krew garage front, a barricade), and drop the stale mark.

**L2. First Light: the wall is not in the game.** `firstlight--h1-high-sw.jpg` shows a blank grey slab round the block; no walk shot shows it. The GDD's "walled-off corner" is never seen from the street. Direction: one gate or State wall face at the end of the drop street.

**L3. First Light: the lesson vault hides.** `firstlight--m06-vault-167-191-top.jpg`, `-chase.jpg`. The camera cone reads; the door does not, in either view. Direction: face the door onto the street.

**L4. Undercity: red lamp pools look like camera cones.** `undercity--m07-vault-514-257-top.jpg`. Soft red blobs on the floor beside two red cones. Direction: keep cones hard-edged and move State lamps off pure red.

## Fix first, across all maps

1. The two finales as spaces: the Foundry disc (F1) and the podium round the terminal (U4, U5).
2. The first 30 seconds of both Uplinks: the Undercity drop frame (U1) and the Foundry empty lot (F4).
3. The long sameness legs: Undercity avenue and deck (U2, U3), Foundry west leg (F3).

## Do not lose

1. The Undercity street at eye level: shopfronts, stacked ad boards, sodium pools, the pink mech (`firstlight--w00-60-118-chase.jpg`, `m01-liberation-160-118-chase.jpg`, `undercity--w06-273-418-chase.jpg`).
2. The State's own places: the sunburst figure seen down the street, the eye-fronted vault at (638,352), and the cold podium against the warm slum (`undercity--m01-vault-638-352-top.jpg`, `h3-high-ne.jpg`).
3. The Foundry's daylight, its skyline of chimneys and cooling towers, and the blue-walled lane with orange gates at (220..310,305), the one stretch where the route reads without a marker (`foundry--w03-130-92-chase.jpg`, `w10-220-305-top.jpg`, `w12-310-305-top.jpg`).

## Not checked

- Anything with enemies, HUD, markers, the scrap trail, Netsight or motion; walk times (no speed measured).
- Undercity route from (337,205) to the terminal: the walk shots stop at w13 (337,385).
- About 135 shots unread, among them most Foundry gates and sites, the Undercity vaults at (302,472) and (387,228), `h2` and `h4` of every map, and most chase twins.
- Whether the pits, vents, the first `Uplink` mark and the `Liberation` marks are live (no code read beyond `firstlight.json` lines 1 to 30).
