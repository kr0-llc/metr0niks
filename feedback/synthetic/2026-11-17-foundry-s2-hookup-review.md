# Review: Foundry Belt slice 2 hookup (3c92d576, a75b3845)

Verdict: no must-fix. Undercity path is untouched; enum append is correct. .NET 8 harness: 80/80 pass (FoundryGenTests, RaidGenTests, HardlightFoundryDistrictTests). Unity Editor run (Sim EditMode, goldens, co-op replay hashes) not run by me.

## Checked and clean
- Undercity byte-identical: RaidGen.Generate body not edited (only the MarkKind enum and two new RaidLevel fields, default Undercity / null). District default parameter keeps every `new District(seed, ev)` call site compiling (no method-group or reflection users found). RaidGen pins and goldens cannot move.
- MarkKind: old 0..8 unchanged, Gate..RoofEdge appended in the same order as FoundryMarkKind (verified by reading both enums, and by the new test). No code casts MarkKind to int or hashes Level.Marks.
- Consumers of Level.Marks: Billboards.Place.cs:110 (Insert), :145 (Insert/Uplink/Patrol/Turret filter), HardlightBossEventMeasure.cs:320, RaidGenTests (Pillar, Extract; Undercity levels only). All filter by kind; none switches with a throwing default. NetsightView.SyncMarks is ping marks, not Level.Marks. No serialization or netcode reads Level.Marks.
- Marks are appended after Build and after MissionSites.Place (which does not read Level.Marks), so standard marks keep their indices.

## Findings

1. MEDIUM - Foundry District is constructible and nav-bakeable, but a Raid on it is untested and mixes Undercity constants. `Sim/Raid.cs:693-695` (`InBand`) uses `RaidGen.DeckY/PodY` and `lv.AvA/DeckX/AvB/PodX` for wave bands; FoundryGen sets those from `BandX` (FoundryGen.cs:512) but `DeckW=0`, `StairSt=0`, and Vault/Station/Hospital/Decks/Spans/Props are empty. `HlInput.cs:44,49` fall back to `RaidGen.L/D` only when `raid == null`. District itself is safe (Carve loops over empty Decks/Spans/Props; test confirms). Nothing constructs `Raid` with a Foundry District, so spawn bands, Billboards (`Billboards.Place.cs:111,339,478` use `RaidGen.St/PodY` and `lv.InsertSt/PlazaSt`) and DistrictView.PlazaKit.cs:52 (`lv.Decks[1]`, throws ArgumentOutOfRange on a Foundry level) would break or misplace. Action: either note in BOARD/TDD that Raid/views must not take a Foundry District until slice 3, or add one test that builds a `Raid` on it (and expect the failures you fix then).

2. LOW - `Level.Marks` loses `Ref` (FoundryGen.cs:66-67, 71). Gate/Site/Support/Ambush/PodPad/Crane marks are indexed by Ref (stop, site, leg). Two Crane marks (hook and gantry) are indistinguishable on Level.Marks except by order. Documented in the comment and TDD, and `Level.Mission` carries the real data, so acceptable; any slice 3 consumer must read `FoundryLevel`/`Mission.Marks`, not Level.Marks. Consider a one-line guard comment on MarkKind.Gate.. so the next reader does not rely on it.

3. LOW - `ToMark` uses `Enum.Parse` per mark (FoundryGen.cs:71): reflection and allocation per mark, fine for generation (hundreds of marks), and fails fast if the enums drift. But it is the only safeguard against drift at runtime; the unit test is the real guard. OK as is. A cast `(MarkKind)((int)k + 9)` would be faster but silently wrong on drift, so keep Parse.

4. LOW - Test quality, `FoundryGenTests.cs:1189-1212`:
   - The name comparison `a.Kind.ToString() == b.Kind.ToString()` is nearly tautological given Parse-by-name; the useful assertions are the ordering/coordinates and `std >= 3`. It does not assert that the standard marks are untouched (Insert/Uplink/Extract/Patrol/Turret counts and values) or that Level.Marks has no Foundry kind before index `std` (e.g. assert `lv.Marks.Take(std)` are all <= MarkKind.Glass).
   - Only seed 4 is covered; the 10-seed loop used elsewhere would catch a seed with an empty mission mark list.
   - `MarkKind_KeepsItsOldValues...` is good (pins 0..8 and the appended offsets). Add `Assert.AreEqual(29, Enum.GetValues(typeof(MarkKind)).Length)` or a last-value pin so an accidental insert at the end is caught.

5. LOW - `HardlightFoundryDistrictTests.cs:15-25`: builds the Foundry grid three times (District, Generate, and Nav bakes on `d.Grid`); fine, but the test does not assert District determinism (two District builds, same Chunks.Count / ChunkOf hash) or that `PropChunk` is empty. The Nav is built by hand (`new Nav(d.Grid)`), not through the District's own nav path, so "District builds a nav" is slightly overstated in the name. The Undercity default test compares only the grid hash, not Marks.Count, so it would not notice marks leaking into the Undercity level (cheap to add: no mark with Kind > Glass).

6. LOW - Docs: hardlight-tdd.md section 4 was updated correctly. BOARD.md says Editor goldens/replay hashes are unverified; the verifier must run them before main (the change touches `Sim/District.cs`, which is in the co-op/golden path even though behaviour is unchanged).

## Hand-back to implementer
Items 1 (decide: note or test), 4 and 5 (small test additions). Nothing blocks the verifier.
