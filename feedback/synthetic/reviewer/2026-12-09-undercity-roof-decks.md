# Reviewer: Undercity roof-route decks (view only)

Diff `4482d7801..0f79513c6` (`unity/`), read cold against kr0's ask (2026-12-09, "easy to navigate and well-dressed", the Neon City demo roofs), `design/city-planning.md` section 15 and `BoardPalette.cs`. One round (kr0 2026-11-23). No `Sim/`, map or protocol change: confirmed. No Unity run here. To test the state after the voxels over the decks are emptied, I ran the rules of `Loose` and `RouteRoof` in Python over the real kit GLBs and `undercity.json`, with no solid cell over any deck. Positions below are deck-local metres; "r3 last" is route 3's last step.

**Verdict: fix 1 to 4 before the emptied map lands.** Today's map hides 1 to 3, because the solid props keep those parts. Pictures are draft2 (trim gain 0.72; HEAD is 0.62).

## Must-fix

1. **Emptying the voxels makes `Loose` delete whole building walls.** `UndercityRoofDecks.cs:90` and `:117`. `over` tests only a triangle's highest point, so a wall triangle that runs from the street to just over the deck counts as a "loose roof bit". The inset test (`:109`) has no lower bound either. On r3 last (Kowloon block, 254,271) two tower shells qualify once nothing solid stands over them: x 1.8..7.6, z 11.7..23.1 (from 26.6 m below the deck to 1.2 m over it) and x 22.4..28.2, z 13.1..23.1 (26.6 m below to 0.4 m over). Both facades disappear from the street up. `DistrictView.UcKit` hides the voxels behind them, so the block is solid but see-through. The seven 17 m facade pipes of each Stairway Alley block (r1 step 2, r2 step 3) go the same way. Fix: clip triangles at the deck plane inside the footprint and keep everything under it, or at least never cut a triangle reaching more than about 0.5 m under `k.Top`.
2. **Emptying the voxels also leaves big parts drawn with nothing solid in them.** `UndercityRoofDecks.cs:109`: a part whose box comes within 1.5 m of the edge is always kept as "edge dressing", whatever its size. These stay, and a mech walks through them:
   - r1 step 2 (231,385): a block 5.6 x 13.4 m, 1.7 m high, with a unit on it up to 4.7 m.
   - r2 step 3 (66,235): the same block, turned.
   - r3 last: a platform 6.2 x 12.2 m, 1.8 m high.
   - r1 step 0, r3 step 0 and r2 step 0: one tank each (0.6 to 0.9 m high).

   Fix: the clip in 1 settles this too. If an edge exception stays, limit it to thin parts (for example, reaching 1 m or less in from the edge).
3. **`RouteRoof` reads voxels only, so its pieces will stand inside those kept parts.** `UndercityPlan.Roofs.cs:246-250`. On the emptied r1 step 2 both chosen corners (the AC bank at x 1..4.2, z 1..2.7 and the tank or mast at the other low-x corner) overlap the kept block of item 2. If 1 and 2 clip the mesh, this goes away; otherwise test the kept parts' boxes too.
4. **Cost: `Of` re-reads the whole map text twice per kit building.** `UndercityKitView.cs:187` calls it for each of the 277 lots. `Of` (`UndercityRoofDecks.cs:39`, `:41`) calls `AuthoredMap.Has` and `LoadCached`, and each fetches the text again (`HlMapSource`: `TextAsset.text` in a player, `File.ReadAllText` in the Editor). `LoadCached` then hashes and compares the 130 KB string to find its cache entry. That is about 0.5 MB of garbage per lot, about 144 MB per `HlDressing.Build`, on every raid start and restart (computed from the file size, not profiled). Fix: `PlaceKit` already has `roofDecks`; pass that list (or the deck) into `Buckets`. `Of` should also call the map source once.
5. **No test covers destruction or the emptied deck.** `HardlightUndercityRoofDecksTests.cs`. `Loose_NeverCutsAPartWithASolidVoxelBehindIt` re-checks the condition the code itself uses, so items 1 and 2 both pass it. Add: (a) `OnChunkGone` on a plate chunk: that region rebuilds, with no deck quad or trim over the dead cells and the rest still drawn; (b) on a copy of the grid with every cell over the decks emptied: no cut triangle reaches under the deck, and no drawn mesh stands more than about 0.3 m over a deck cell with nothing solid on it, away from the rim.

## Minor (fold into the next slice)

- **The smallest roof ends up bare.** `UndercityPlan.Roofs.cs:223`, `:245`. With the voxels gone the pad centres on r2 step 0 (9 x 11 m). The 0.5 m margin then overlaps a 1.7 m deep AC bank by 0.2 m in all four corners, so nothing is placed. The test still passes (`dressed.Count > decks.Count / 2`). Use a 1.4 m deep bank or a 0.25 m margin there, and assert every deck has a piece.
- **Trim goes stale when a neighbour falls.** `UndercityRoofDecks.cs:126`, `:207`. `TrimAt` reads the cells beside and over the rim, but `RoofDeckTake` watches only the plate's own chunks. Break r1 step 2 and step 1's shared rim is an open drop with no trim until something else rebuilds its 32 m region. Add the chunks of the rim's outer and upper cells to the deck's set.
- **A falling deck drops bare.** `UndercityKitView.cs:544` returns for a falling piece (`chunk != 0`), so the panels and trim vanish the tick the chunk lets go and plain Stone falls. Nothing floats (`alive` checks `gone`). Acceptable; the kit mesh does the same.
- **The trim does not point anywhere.** All open sides are lit alike and the shared edge, the one the pilot crosses, is mostly dark (`r1-chain`, `r1-s2-down`). `HasNext` and `Next` are known but used only to pick prop corners. For "easy to navigate", mark the side facing the next step (brighter, or chevrons on the deck) and dim the rest.
- **Trim stubs read as scraps.** 1 to 3 m runs are left where a neighbour covers part of an edge (`r1-s2-down` bottom corners, `r2-s1-down` top right, `r3-s1-down` top left). Skip runs under about 3 m. Recheck after the voxels are emptied.
- **Trim weight.** In draft2 the outlines are the brightest shapes in the chain views, stronger than the thin lit edge of the reference, and the ink line breaks the strip into dashes up close (`r3-s1-down`). Judge 0.62 in the final captures; a thinner strip (0.2 m) is the next step.
- **First Light changes too.** `firstlight.json` has 8 roofsteps (routes 2 and 3), so its roofs get decks, trims and new props, though the scope says Undercity only. The lots match, so it should work, but nothing tests or captures it. Run the deck tests on both maps and take one First Light capture.
- **Docs.** No line on the route decks in `design/prototypes/hardlight.md`, `hardlight-tdd.md` or city-planning M6. M6 also still says routes 1 and 3 start on an 8 x 8 m Ramen Shop (now a 17 x 14 m Izakaya).

## Checked, no finding

- Plate destruction: `Take` > `UcTake` > `HousingTake` > `KitTake` > `RoofDeckTake` marks the right region, the early return in `KitTake` no longer skips it, and a broken panel falls back to one quad a cell.
- Solid but undrawn today: none. A part is cut only with no solid cell within 0.5 m of its box, and the Stone plate and crates are always drawn (`ucKitKeep`). At the first damage stage the voxels show under the deck; the deck stays 5 cm over them.
- Maps without roofsteps, seeded Undercity layouts and the Foundry: `Of` returns an empty list and the old roof rule runs.
- The pad on the emptied map is centred on every deck, and the relay keep-off holds on r1 step 0.
- Ground tells and rings lie 0.08 m or more over the floor, so the 0.05 m panels do not cover them. `HlCrewPool` (0.06 m) sits under the seams (0.065 m): a hairline at most.
- Draft2 against before: flat panels and a clear edge read as one walkable chain. It answers the "messy" complaint once the middle props go.
