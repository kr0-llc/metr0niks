# Review: Undercity map look wave 3 (sub-slice 8, L1 masts and L2 zone keys), 2026-12-06

Reviewer, one round (kr0 2026-11-23). Branch `uc-maplook`, `git diff origin/main...HEAD` (7cc766f70, 5b0e6cdb7, a93e5c79c). Plan: BOARD.md "Undercity ads takeover, slice 2", step 8; `design/plans/2026-12-01-undercity-visual-plan.md` section 3 (clearance standard) and wave 3. I read the code, the tests and the mast GLB. I did not run Unity: the builder reports utest green for the 9 classes listed and npm test passing.

Scope is clean: no `Sim/`, `Gen/`, `Net/`, `Feel/`, shader or `LookProfile` edits, no real-time `Light`, no per-frame allocation (everything is built once at mount), no new material. `UndercityGround.cs` goes a little past its "Sources only" claim (it also adds the `Fix`, `FixGlow` and `Lights` fields and the `Add` call). That is fine, but it should be noted on the claim.

## Must-fix (newest problem first)

1. **The mast mesh points the other way (`UndercityLightPlan.cs` `PoleOut`/`HeadOut`/yaw).** I read `Art/Meshes/street-mast.glb` directly. The pole is at glTF z +1.1 to +2.5 for every height from 0 to 11 m (centre about +1.75). The arm and lamp appear only at y 12 to 14 and reach to z -2.95. glTFast negates x only (`Jobs.cs` `ConvertVector3FloatToFloatInterleavedJob`: `tmp.x *= -1`), so in Unity the pole is at **+z** and the arm points **-z**. The builder assumed the opposite. With `yaw = LookRotation(n)` (n = into the street), here is what happens in game:
   - the real pole stands about 3.5 m street-side of the kerb line, deeper into the lane;
   - the real lamp head hangs back over the kerb and wall side;
   - the sodium lens quad, the pool and the wet source are drawn at the plan's `Lamp`, about 7 m from the real head, and the lens floats next to the pole top.

   The clearance scan in `Find` (-2.3 to +4.1 m from `at`) also misses the real arm tip at -2.95. The old random masts used the same convention, so the bug is older, but this slice now relies on the lamp position. **Do:** turn the mast 180 degrees (or flip `n`) and take the pole and head offsets from the mesh (about +1.75 and -2.6 local z). Add a test that reads `HlMeshRefs.TryGet("street-mast")`, finds the pole from the low slice and the head from the top slice, and asserts that `Lamp` lies within 1 m of the transformed head. The verifier then confirms with one capture at r2.

2. **Masts break the lane rule, and the test that guarded it was switched off (`HardlightStreetPropsTests` wall-foot test, `Find`).** The plan and standard section 3 say "foot at least 5 m outside the lane" (or bottom at 11 m). `LaneWidth` is 16 m down the street's middle. On x440 and the stair street (20 m wide), `KerbA/B = edge ± 2` puts the pole cell on the lane edge, and the 2.3 x 2.8 m footing reaches into it. The masts also have no collider, so mechs walk through 14 m poles. On the avenue (`AvA + 3`), the pole is also within 5 m of the west lane (AvA..DeckX). The diff exempts `Mast` from the `FreeRun >= LaneWidth + 2` assertion and adds nothing in its place. **Do:** add a lane test: the mesh footprint at y 0 to 11, after the fix in item 1, is at least 5 m outside the 16 m lane, or report the exact shortfall per line. A 20 m street cannot meet 5 m with this mesh. Put the footing at the wall foot (the pre-slice rule) and send the 20 m street case to Open questions for kr0: accept the 2 m strip, wall brackets, or no masts on x440 and the approach.

3. **No relay ring or vault exclusion (`Find`).** Only the extraction ring and the insertion are checked. The `megablocks` relay at (450, 0, 300) sits in the middle of the x440 street at the z 301 crossing. The crossing avoid ends at z 300, so a station at z 297 to 299 can put a footing 4 to 7 m from the splice point (`RelayTune.Reach` 7). The plan's rule is "none in a ring". **Do:** exclude `lv.Relays` within Reach plus 5 m and the vault spots, and add a test over the map's relays.

4. **The deck strips float after a span collapse (`UndercityLights.DeckStrips`).** The cold strips sit under the deck slab, but they are in a ground region mesh with no chunk link. Deck spans are the main collapse targets (GDD "The district"), so the strips stay in mid-air when a span falls. A peer who builds the view after a collapse computes `Underside` from the changed grid and gets a different set from the host's. **Do:** key each strip to its span's chunk and hide it with that chunk, the way props and boards do (or mount the strips with the deck's own chunk meshes). Add a test that collapses one span and checks its strips are hidden.

5. **Podium rim floods can stand in a street mouth or the stair landing (`Floods`).** The rim stations are at x = PodX + 4, every 36 m from z 24, and z 96 falls inside the stair street (87 to 107), where the grand stair reaches the podium. `PodiumCell` checks only the slab and air, so a 7 m post can stand at the head of the approach. **Do:** skip `StairSt..StairSt+St` and every `lv.Streets` range (±2 m) on the rim, and add a test.

6. **The merge test passes when nothing merges (`Mast_ViewMergesThemIntoFewMeshesAndAddsNoLight`).** `MastMeshes <= 12` also holds at 0, which is the per-object fallback with about 70 objects. glTFast keeps meshes readable (`HlMeshRefsBuilder` line 34), so the fallback should not trigger, but the draw-call claim rests on this test. **Do:** assert `MastMeshes > 0` and that no per-mast GameObject exists.

## Minor (fold into the next slice's plan)

- Draw-call evidence is missing. The plan's fun criteria need before and after night draws at r2, r6, a4, e5, c1, c2 and a6 (within 10%), plus zero new lights. The verifier must log them; nothing has been measured yet.
- The TDD line undercounts. `FixGlow` spans two 256 m columns by two rows (mast lenses and strips, plus flood lenses), so it is up to 4 glow and 2 fixture meshes, not "1 fixture and 2 glow". Merged masts are about 8 cells. Net is about +8 draws after the old 6 masts. The plan also asked for a §9 night draw-call budget line, and it is not there.
- On x440 (the megablock street), sodium every 15 m staggered may drown the "ad colour on the megablock streets" key. The `WetMax` 32 nearest pick will favour mast sources over the slice 1 ad spill. Have visual-critic check a4 and a6. If it reads sodium, thin the x440 masts to one kerb or lower `MastK` there.
- `Pools_...` asserts `Sources.Count + Masts < MaxPools` (6000), which can never fail. Check against `WetMax` density instead (for example, at most 32 sources within 60 m of any station).
- The static `cacheFor` in `UndercityLightPlan` keeps the last District (its full grid) alive after the raid. Clear it on dressing teardown, or key the cache on the map tag.
- The x440 line is rebuilt from RaidGen's formula (`hc`). Read the `x440` street from the map's `streets` list instead: the Undercity is one hand-made map.
- `Hard(...)` takes `FloodRz` as `ru` and `FloodRx` as `rv`. The names are swapped. This is cosmetic.
- Fun risk: about 70 poles at 15 m stagger with no near-lens fade. A pole between the chase camera and the mech on a kerb run blocks the view. Check in captures (r2, e5).
- The plan said "≥5 m outside the lane"; the spec text says "poles 3 m inside the edge". Once item 2 is settled, update `design/prototypes/hardlight.md` so it matches.

## Determinism (view placement, co-op)

`UndercityLightPlan.Masts` and `UndercityLights.Add` are pure functions of the map grid and level. They iterate lists in order (the dictionaries are only looked up) and read no clock, Random or Unity state. Both peers place the same set when they build at raid start. The only divergence is item 4, a view built after a collapse. Floats (`LookRotation` yaw, `Cos`/`Sin` for the plaza floods) are view only and never hashed.

## Open questions for kr0 (if item 2 is not settled in the fix pass)

- 20 m streets (x440, the stair approach): the standard wants a mast footing 5 m outside the 16 m fight lane, and a 20 m street has only 2 m. Choose one: allow the 2 m strip at the wall foot, use wall-bracket lamps (a new model, M3), or put masts on the avenue only.
