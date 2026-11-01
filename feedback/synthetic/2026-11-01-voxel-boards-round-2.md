# Reviewer: voxel boards round 2 (2026-11-01)

**Verdict:** ready for kr0 to look at, with fixes worth a quick pass. D reads as prototype one by colour, slab and world; the 10 m rescale is clean and scope is clean. D's Scuttler and Brawler weapons are the weak spots, and several tests are weaker than they claim. 0 High, 4 Medium, 7 Low.

Reviewed cold against "Voxel art boards, follow-up: plan" on `BOARD.md`, `art/prototype/{mechs,enemies,world}.png`, `Tune.cs`, and the round-1 report. I read all four PNGs at full size and the diff of `unity/Assets/ArtBoards/`. I did not run Unity or `npm test`; the 75/75 claim is the implementer's. I changed no code or images (I could not crop images here, so small-detail calls are from the 1920 px boards).

## Scope (check 6): clean

- `git status` outside other threads' files: `BOARD.md`, `art/voxel-boards/*`, `unity/Assets/ArtBoards/{Runtime,Tests}`. Nothing under `unity/Assets/Metr0niks/`, no `Prototype.unity`, no `Scenes/ArtBoards.unity` change.
- `unity/ProjectSettings/TimeManager.asset` is modified; the implementer says it predates this work and you excluded it. Do not commit it with this task.
- README states the sim still has a 1.6 m mech and 1 m voxels and the 10 m is visual only (README "Mech size, and the sim"). `BOARD.md` row and the plan carry it too.
- No leftover 1.6 m text on any board or in the README (the remaining 1.6 mentions are sim-unit explanations). Brand: pink 0 in all four titles.

## Round-1 fixes: kept

Insets at yaw 315 and pitch 30, a front and back Bulwark, Tim-o's weapons above the legs (A, now tested), the A Bulwark slab no longer sage, B's Tim-o stays salmon, C's eye is a round ring, the sniper on a roof edge with no pad in the enemy, the Scuttler with a hazard-striped cap, one building scale with a mech silhouette in each panel, 24 px text, the kr0 tag on B and C only, and a test tying the inset to `GameRunner`. Still open from before: A's billboard "AD" is a few pixels, C's "ORDER" smears to "OPDER", and C's substation and container yard are barely visible (README lists all three).

## Items, newest problem first

### Medium

**M1. D's Scuttler is a big salmon slab, not a bomb on legs.** Where: `BoardSubjects.ScuttlerP1`, D enemy column 4.
- In the main view the 3 m Scuttler's cap is the biggest colour area in the panel, a flat coral table on stubby black legs. Nothing says fast or explosive (GDD: runs straight at you, flashes 0.4 s, blows).
- In the game-camera inset the pack of 4 reads as two or three coral slabs, not four bodies.
- In the prototype family red is a small lit window, vent or eye on dark charcoal (`enemies.png`). Here red is a whole surface, so it is the odd one next to the patrol bot, loader and Bulwark.
- Do: shrink the cap to a lid, make the body dark with yellow band (as the loader), put the red in one lit window or eye, tilt it nose-down, and space the pack so four bodies show.

**M2. D's Brawler is not readable as a minigun and spike mech, and its silhouette is slimmer than the prototype's.** Where: `BoardSubjects.BrawlerP1`, D hero.
- Colour and slabs match `mechs.png` (gunmetal, orange shoulder and head cap, cyan visor, grid floor). It is not Tim-o: no cream ring, salmon or sage, and no round shapes.
- At 10 voxels the viewer's-left arm is a dark block with a cyan block and no barrel. The spike is a light-grey slab pointing down on the right.
- The cyan reactor floats at the top left, where `mechs.png` has it up on the back at the right. The legs are thin posts against the prototype's thick slab legs and big feet.
- Do: give the gun arm a 2 x 1 barrel cell forward, a clear steel cone of cells for the spike, move the reactor, and thicken the legs by one voxel. The README already admits the simplification; keep that, but the two weapons are what the hero must show.

**M3. Tests do not cover most buildings or the layout rules.** Where: `ArtBoardTests.BuildingsFollowOneScaleRule`, `ProtoBuildingsAreThePrototypesSix`.
- `BuildingsFollowOneScaleRule` checks board B's `Buildings(st)` only. A and C use different builders (their labels differ from B: 21 m deck, 9 m substation, 19 m billboard), so their heights are unasserted.
- D's heights (8, 17, 7, 16, 6, 15 m) are asserted nowhere. Only the 12 m clear under the overpass is.
- The layout rules (one px/m across the row, a 10 m silhouette in each panel, no label overflow) are only logged at runtime (`BuildingPxPerMetre`, `LabelReport`). Nothing fails if they break.
- Do: loop the scale test over all four styles with per-style ranges. Add one test that `Buildings` for D tops out near the README's heights. If the runner can be built in EditMode, assert `LabelReport` is empty and all six panels share `BuildingPxPerMetre`; if not, say in the README that it is a manual check.

**M4. D's building row wastes its panels, and the 8 m houses beside a 10 m mech change the prototype's feel.** Where: `ArtBoardRunner` building row, D.
- The tallest D building is 17 m (about 160 px at 9.5 px/m) in a panel about 340 px tall. The top half of every D panel is empty, and the scale could roughly double.
- In `world.png` the houses are a few mech-heights tall, so the mech is small among them. Here the town houses (8 m) and shop (7 m) are lower than the mech, so D reads "giant among toys". The architect's 3.5 m floors give this. It is a scale call for kr0, not a code bug.
- Do: raise D's shared scale to fill the panel. Mention in the README that D's houses were kept at 3.5 m floors, so the mech is taller than them, and give kr0 a taller-house option (about 15 to 25 m) if the prototype's town feel matters.

### Low

**L1. Main views are not at a shared scale, and nothing says so.** Where: the upper enemy panels, all four boards. Each is framed to fit, so on D the 3 m Scuttler fills its panel while the 8.8 m Bulwark and the 6.6 m patrol bot look smaller. Only the lower insets are true size. Do: add the height in metres to each name or caption (for example "Scuttler, 3 m") or a note "top views fit the panel; lower views are to scale".

**L2. Three tests are weaker than they read.** Where: `ArtBoardTests`.
- `MechSphereVoxelizesToExpectedCountAtEachVoxelSize` passes tolerance 1f for D, so the analytic check cannot fail (56 against 65.4 is 14 percent off). The exact count of 56 is the real check; drop the vacuous tolerance or state it.
- `InsetCameraMatchesGameRunnerWithZoomScaled` ends with an identity: `gamePx / 6.25 * 10` equals `gamePx * 1.6` by algebra. It does not prove the inset camera uses `InsetPxPerMetre`.
- `ProtoHeroIsTheBrawlerNotTimO` passes the spike and gun checks on any steel voxel at x beyond 2 m and forward, so an arm slab satisfies "spike". Do: assert a tapering run of cells (fewer per row toward the tip) for the spike, and read the camera's `orthographicSize` from a built inset if you can.
- `EnemyHeightRatioToTheMechMatchesTune` allows 1.25 m on A (36 percent of the 3.4 m Scuttler). It is honest about the voxel; just know it is loose on A.

**L3. The same building shows different heights across boards.** Where: building labels (`Mathf.Round(topM)` of the voxel top). Deck 20 or 21 m, substation 8 or 9 m, billboard 18 or 19 m. Fine as snapping, but it can read as an inconsistency. Do: label from the authored height, or put "about" in the README.

**L4. Phone legibility is borderline.** Where: all labels at 24 px on 1920. At about 800 px wide that is 10 px, and the grey secondary lines ("from enemies.png", "GDD: Patrol bot") are low contrast on the dark ground. This meets the round-1 fix. Do: lighten the grey lines, or offer a phone crop per board, if kr0 reads these on a phone.

**L5. Cropped scenery in the upper enemy panels.** Where: the sniper panel on all four boards. The roof or plinth runs off the left and bottom edges (on D the grey plinth is the biggest thing in the panel). The sniper and rifle fit and the insets are clear. Do: shrink or end the plinth inside the frame, or ignore it as scenery.

**L6. The Bulwark's back is tiny on D.** Where: D Bulwark main view. Front and back each take less than half a panel at about 100 px, so the red core at the back is a few pixels. Behaviour still reads in the inset (slab in front, mech beside it), but the open back needs a bigger view. Do: stack front over back or drop the front/back split to a two-row panel.

**L7. No INDEX.md row for `d-prototype-one.png`.** The implementer flagged it. CLAUDE.md wants a row for every new document. Do: add it (or extend the voxel-boards row).

## Checks 1 to 5 in short

1. **D as prototype one:** colour yes (gunmetal, orange, cyan, red lights, hazard yellow, tan, green, terracotta, cyan windows, grid floor, dark void). Slab size yes. Silhouette is partly there: the buildings, overpass and crate stack are very close to `world.png`; the patrol bot, loader and sniper follow `enemies.png`; the Brawler is slimmer and its weapons unclear (M2). Not Tim-o, as tested. The Scuttler is the one that does not fit the family (M1); the Bulwark fits (loader body, gunmetal slab, red core).
2. **Enemy sizes:** the heights follow `Tune.cs` ratios times 6.25 (6.6, 8.1, 6.3, 3.4, 8.8 m), asserted within 5 percent of the mech or one voxel. The Bulwark still signals front-block (slab leads, open back) and the Scuttler's size and pack of 4 read in the inset; its bomb behaviour does not on D (M1), and reads on A to C.
3. **Building rows:** one px/m per board (4.4 on A to C, 9.5 on D) and a 10 m silhouette in each panel. Sizes are believable (tenement 32 m, tower 60 m, deck with 12 m clear). Weaknesses: M3, M4, L3.
4. **Labels and README:** 10 m and the right voxel sizes (1.25, 0.31, 0.63, 1 m; 8, 32, 16, 10 voxels) on all four boards and in the README. Nothing cut off in text. The brand title is correct. Legibility is L4.
5. **Distinctness:** B at 0.31 m still reads Grime Micro: mottled noise, chips, the pink tag on the tenement base, a wet street, with grime to about 9 m (`GrimeHeight` 8.75). A at 1.25 m still reads a 10 m Tim-o: boxy, teal and salmon, weapons visible. A and D are the closest pair: both flat and chunky (8 and 10 voxels), told apart by palette (teal and salmon against gunmetal and orange) and by A's night lighting. B and C differ by treatment, not only post.

## The four styles side by side (neutral, no pick)

Cost is voxels per cubic metre of solid (A 1.25 m, D 1 m, C 0.63 m, B 0.31 m) and mesh faces scale with the square. For a 100 x 100 x 20 m solid block that is about 0.1 M voxels on A, 0.2 M on D, 0.8 M on C and 6.6 M on B. A 5 m sphere is 32, 56, 280 and 2,176 voxels. The ratios are 1 : 2 : 8 : 64 against A. The sim's current voxel is 1 m, the same as D.

| | Look | Reads well | Reads poorly | Cost |
| --- | --- | --- | --- | --- |
| **A, Street Block (1.25 m, 8 voxels to the mech)** | Flat 8-colour palette, night, sodium lamps, cyan rim | Clear silhouettes at game zoom; strong crew and police colour split | Tim-o is a boxy figure; signs hold few letters; floor lines band | Lowest: 0.5 voxels per m³ |
| **B, Grime Micro (0.31 m, 32)** | Noise, chips, tags, wet street, AO, low bloom | Closest to canon Tim-o; surface story; POLICE lettering; street mood | Dark government bodies; small drones read by lamps; noise is mottling at game zoom | Highest: 32.8 voxels per m³, 64 times A |
| **C, Hardlight (0.63 m, 16)** | Dark bodies, glowing edges, holograms, fog, strong bloom | Instant crew against government; the hologram shield says "front blocked" | Dark bodies vanish (substation, containers); bloom smears small text; Tim-o's canon colours dim | 4.1 voxels per m³, 8 times A |
| **D, Prototype One (1 m, 10)** | Flat slabs, 12 colours, no AO, one soft sun, grid floor | Matches the prototype art and the sim's voxel; buildings and overpass look right; cheapest after A | Brawler weapons and the Scuttler are weak; no outlines; small details lost; houses lower than the mech | 1 voxel per m³, 2 times A |

## Handback

Implementer: M1 and M2 are art edits on D (re-render D only); M3 and L2 are test edits; M4 and L1 to L7 are small. The rest needs no action. None of it touches `Metr0niks/`.
