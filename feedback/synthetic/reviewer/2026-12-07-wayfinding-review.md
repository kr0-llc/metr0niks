# Review: Undercity wayfinding, slice 3a (claude/uc-wayfind, c648d050b + b271532e7 + f19d805af)

Reviewer, one round (kr0 2026-11-23). Read against kr0's 2026-12-07 answers, the QA dead-end finding, `design/prototypes/hardlight.md` (ad sites line) and `hardlight-tdd.md` (ext.ads line). Unity tests not re-run; builder's results taken as given.

## Must-fix (newest problem first)

1. **The route cue is drawn in crew cyan inside the State wayfinding mesh, and no test sees it.**
   `UndercityWayfinding.Cue = HlPalette.Hex("38e1ff")` is exactly the canon crew cyan (`HlNeonMath` and `HardlightStateSkinTests.IsCrewNeon` both name it). `Build(signs, cues, ...)` puts the chevrons in the same lit "words" mesh as the State plates. `HardlightUndercityAdScreensTests.EveryWayfindingSignDrawsItsWordInThePillarsFacePlaneWithNoPinkOrCyan` calls the old overload with no cues, so it no longer checks the mesh the game draws. No test builds the chevrons at all.
   My call: as built, this is a State or street piece, not a crew guide. It is permanent floor paint baked into the State's wayfinding renderer and has nothing to do with Netsight. Lit crew cyan also reads as a game objective marker. It shows in every mode on the Undercity, including Liberation, where it points away from the objective.
   Fix: paint the chevrons in State street paint (the off-white or amber of the `UndercityState` palette, optionally with a stencilled UPLINK) and extend the colour test to `Build(signs, UndercityWayPlan.Cues(spec), ...)`. If kr0 wants a crew guide instead, that is a separate crew piece shown only while the Uplink is the objective. Put that under Open questions for kr0; do not ship the hybrid.
   Files: `Runtime/Dressing/Undercity/UndercityWayfinding.cs`, `Tests/HardlightUndercityAdScreensTests.cs`.

2. **UPLINK in Chinese is 上線, which reads wrong.**
   上線 means "go online" or "come on shift". It is not a place. The canon Chinese for the Uplink is 上行鏈路, used on the ASSET-107 faces (`Resources/Screens/HlScreens.json`: 上行鏈路已破解).
   Fix: use 上行鏈路. That is 4 characters, within the zh limit of 4. Rebake `sign-words.json` with the glyphs for 行, 鏈 and 路. Update `content/text/_proposed/2026-12-06-undercity-wayfinding-words.json`, the zh lists in `HardlightUndercityWayfindingTests` and `HardlightUndercityAdSitesTests`, and the spec line in `hardlight.md`. Check that four glyphs stay legible on the 1.56 m inner width (frame c9 or a12).

## Minor (fold into the next slice's plan)

- **The up-1 plate's data is wrong.** `building_of` returns `deck` for every sign, so up-1 says `bld: deck` although it hangs on the north face of mega-e2. Its `street` is `x440`, but it sits on the z301 street's wall. Record the true building and treat plates as State street furniture, excluded from the one-faction rule.
- **The TDD is stale.** `hardlight-tdd.md` (the line on the map's view-only `ext.ads`) names only `ext.ads`. Add `ext.places`, `ext.cues` and `ext.buildings`: view only, never read by the sim, and `HlBuild.MapTag` (MapsHash) changes with the file.
- **BOARD.md has no slice 3a plan or claim row.** Only slice 3b's "out of scope" line mentions 3a.
- **Missing tests:**
  - The cue lies on open street floor at the floor's height (y 1 against `FloorOf`) for its full 44 m.
  - The up-1 plate against the x4-5c corner wrap's wing (the plate's room box skips signs; it stands about 3 m from the wing's end, 3 m lower).
- **Evidence gaps:**
  - No frame from the gameplay camera kr0 plays (top-down) shows the plate or the cue; a12 is a free lens.
  - a1 no longer frames a screen, so no after frame shows that BEER is gone.
- **Arrows near the limits:**
  - deck-1 (MARKET, U) is 243 m away and about 42 degrees off.
  - deck-12 (BLOCKS, U) is about 42 degrees off.
  - A "straight on" arrow before a crossing where the real turn comes later reads loosely. Prefer the L or R turn at the crossing.
- **Fun risk:**
  - Only one UPLINK plate exists. The avenue plates never name the Uplink (it is over 250 m away), so players heading east on z87, z195 or z408 get no Uplink cue.
  - Watch the next QA run before adding more.
- **Ad copy:**
  - CHEERS and ALL NIGHT are bar-kind words used as ad copy. Fine, but give them to narrative-consistency.
  - The new zh words are still `native-reader-needed`, and their text is proposed, not accepted.

## Checked clean

- **Scope:** nothing under Sim/, Gen/ or Net/ changed. No sim code reads `ext.places`, `ext.cues` or `ext.buildings`; the sim's only ext reads are the Foundry `marks`, `layout`, `convoy` and `kitPieces`.
- **Same build on both peers:** plates and cue come from map data only, with integer inputs and fixed order. View maths only (Acos in `UndercityWayPlan`). `Time.time` appears only in the existing mask refresh.
- **Map process:** the map is changed only through `undercity_compose.py`. Its asserts match the tests (250 m, 45 degrees, pillar modulo), and `firstlight.json` comes from the crop script, checked byte for byte by `npm test`.
- **Glyphs:** every glyph in `sign-words.json` is baked.
- **Arrows:** the up-1 arrow (L on a dir 2 plate) points east.
- **Factions and screens:**
  - Avenue factions are mixed by building on both walls, which meets kr0's "mixed and logical".
  - Screens show ad copy only (AdWords), with a test.
  - No "wave" in any word.
