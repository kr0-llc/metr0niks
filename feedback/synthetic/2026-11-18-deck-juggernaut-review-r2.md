# Review round 2: Juggernaut on the overpass, wave 3 (J sim) and the boss switch, branch `warden-sim`

Reviewer, round 2 of 3, 2026-11-18. I read the full diff `origin/main...origin/warden-sim` (through 493d583b: a4454ceb merge, c0a63f1f fixes, 493d583b docs) in a fresh worktree, again as a compiler would. Round 1: `2026-11-18-deck-juggernaut-review.md`.

**Verdict: pass.** No compile error found. Every round 1 fix item is closed or handed over with a written plan. What is left: two hand-offs (the architect signs the blow reading; the Garage hub thread takes the `HlGame.cs` line), the verifier's Unity run (compile, goldens, record `DeckJuggernaut`, the seed count), and nits. `git merge-tree` against today's main (d60dbbde): clean. Main is still on protocol 7.

## Compile pass on the new code (no errors found)

- `RaidSetup.WardenBit` (const byte) and `WireRules` (static) are reachable from NetHost and the tests. `(warden ? RaidSetup.WardenBit : 0)` types to int, then is cast to byte.
- `Raid.DeckHold/DeckTell/DeckRide` are now `public const`, used by the Hardlight.Tests NetCore test. `Raid.NearestSpan` is `internal static` and calls the private static `Dist2` from inside the class. `DeckWalkCheck` is an `internal Func<Chunk,bool>`; `System` is imported.
- `loseDeck`/`footprintOn` use only existing members. `bossAI`'s Recover branch calls `Fall`, so the boss does come down.
- NetCoreTests: `Rig.Host/Add/StartRaid/Run(double)/Probe/Probes/HostDev/Desyncs`, the `Dev(flags, op, short arg)` helper, `DevOps.God`/`Wave`, `AssertSameHashes`, the `W(...).Setup().Done()`/`R(...).Setup()` round trip and `Raid.Rules` (public readonly, the same object passed in, so `AreSame` holds) all exist with those signatures.
- Tests:
  - `new Chunk { Id = .. }` (no declared constructor) and the local function `Box` compile.
  - `Assume.That`, `District.SpansFallen` and `Chunk.PieceX` are fine.
  - `ScrapPayout.Cubes(rules, in Kill)` takes a `new Kill{..}` without `in`.
  - `r.Rng.S = ..` writes the struct field in place, and `var rng = r.Rng` copies it.
  - `Raid.Has` is public.
- Measure: `PilotInput.Make(mx, mz, ax, ay, az, byte)` and `PilotInput.Fire` exist; tuple returns with `-1` literals convert to `(float, bool, float)`.
- Golden scaffold: `HardlightDeckJuggernautTests.Quick` is now `internal`, which the same assembly can see.
- There is no `csc.rsp` with warnings as errors (the unused `same` counter in the NetCore test would be a warning at most).

## Round 1 items

| # | Item | Status |
| --- | --- | --- |
| 1 | Flag bit or protocol clash | **Closed.** Bit 2 (`NetMsg.cs:21,73,127`), bit 1 left to MissionTune. BOARD has a landing-order rule (each of D36, D133 and D41 bumps from main's value; the bits are fixed). TDD sections 7 and 12 are updated. |
| 2 | Wire test | **Closed.** NetCoreTests round trip (preset, null, Default→null) and host/guest sync through the smash and ride, with probes and hashes. |
| 3 | Host normalises | **Closed.** `WireRules` in `NetHost.cs:96`; tested that the host builds from the preset, not its own object. |
| 4 | Span shot out teleports | **Closed.** `loseDeck` in hold, tell and creak; gravity, no stomp, no core. Two tests. |
| 5 | Golden, probe, scrap test | **Closed in code.** Scaffold `DeckJuggernaut = 0`, inconclusive until the verifier records it; `[Explicit]` probe; scrap ×0.6 test (draws the same `Rng` copy, asserts want < full, so a missing ×0.6 fails it). |
| 6 | Blow aimed 8 m ahead | **Open, architect.** Kept as D119's `SmashAhead`. Hit at 4.5 m, miss at 6 m and miss on the street are now tested, and the reading is in the TDD D134 row, but nothing shows the architect or kr0 accepting it. One line on the plan closes it. |
| 7 | Docs | **Closed.** TDD D134 row, line 57, section 12, MissionTune line; spec `bosses` and Bosses lines; comments. |
| 8 | Claims | **Closed on BOARD.** The Garage hub thread must take `HlGame.cs:76` when it rebases, or hand it over before merge. Coordinator: tell that thread. |
| 9 | 10 s cap in real time | **Closed.** `DeckT += realDt` in `updateBot` before the stagger and Blackout returns; tested. |
| 10 | Footprint | **Closed.** `footprintOn`. |
| 11 | Node ids | **Closed.** Comment. |
| 12 | Walk test passes on nothing | **Closed.** A span is picked on at least 10 of seeds 1–20 (a floor). The skip test uses the `DeckWalkCheck` seam and a tie-break test uses `NearestSpan`. |
| 13 | One piece | **Closed.** One fall, one landing, `PieceX.Length == cells`, `SpansFallen + 1`. |
| 14 | `Raid.Forward` uses System.Math | Deferred to DetMath commit 2 (agreed). |
| 15 | `InputLog.Flags` comment | **Closed.** |

## New findings, newest first

1. **nit: the probe cannot see a kill on the deck.** `HardlightDeckJuggernautMeasure.Chase` (`:21-27`) walks each mech straight at the boss with no nav and stops 20 m away on the floor plan. From the insertion that ends under or beside a 14 m-high slab, where the deck blocks line of sight. It cannot reach the deck or the ramp. "Died on the deck before the smash" will read about 0 whatever the risk, and a wall in the straight line can stall a run ("not within 180 s"). Kill times after the drop are still useful. For the exploit question, add a variant that puts the pilots on the deck (teleport after the landing, at 20 to 40 m along the span), or report how many runs had line of sight.
2. **nit: one `loseDeck` comment describes a path that cannot happen.** In `deckRide`, `b.T <= 0 → loseDeck` is commented "broken out mid-creak". `District.Damage` only breaks a `Standing` chunk, so a creaking span cannot be shot out. The real path is a span that lands on the same tick it lets go (support directly under it, land 0): the boss then gets neither stomp nor core. That is harmless (it fell 0 m), but fix the comment.
3. **nit: the seed-count floor is low.** `footprintOn` needs every cell under the 7.4 m disc to be the span at the floor's layer. A rail, a tram track or the station canopy under the centre line raises `FloorAt` and rejects the point, so more seeds may fall back to the street. The floor of 10 out of 20 will not catch a drop from 18 to 11. The verifier should record the real count and raise the floor to it, as the test comment says.
4. **nit: the golden passes as Inconclusive until it is recorded.** `HardlightGoldenHashTests.cs`, `DeckJuggernaut == 0` gives `Assert.Inconclusive`, which a Unity run does not count as a failure. Recording it is a verifier step for this slice; it must not be left at 0 on main.
5. **nit: `DeckT` runs on through the tell.** It also counts through DeckTell and is hashed there, though nothing reads it in that step. Harmless and deterministic; mention it if the TDD row lists `DeckT`.

## Switch off and determinism

Re-checked after the fixes:
- The only new hook on the switch-off path is `RaidEnemies.cs:20` (`DeckStep` is 0: no-op). The rest of that path is as in round 1. Goldens should not move.
- With the switch on, `NearestSpan`'s tie on equal float `Dist2` resolves by id, so the order is fixed.
- `DeckWalkCheck` is a test-only seam, never set by the game, not hashed.
- Real-time `DeckT` uses `realDt`, the same on every machine.
- No new RNG draw.

## Hand-off

Verifier: compile; EditMode `--filter Hardlight` (switch-off goldens unchanged); record `DeckJuggernaut`; report the seeds 1–20 span count and raise the floor; run the probe. Architect: one line accepting or changing the blow reading (item 6). Coordinator: the `HlGame.cs:76` hand-over to the Garage hub thread. Then game-feel on the J view slice when it comes.
