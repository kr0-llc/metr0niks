# Review: Juggernaut on the overpass, wave 3 (J sim) and the boss switch, branch `warden-sim`

Reviewer, round 1, 2026-11-18. Diff `origin/main...origin/warden-sim` (8d9f8a0e, a690be81), read in a worktree. Checked against GDD-D134 and GDD-D133 (Accepted), BOARD "Juggernaut on the overpass, wave 3: plan" and the Warden plan's Switch line, `design/gdd.md` (Waves, the Juggernaut), `design/prototypes/hardlight-tdd.md`, the `metr0niks-unity` skill. No Unity here: the C# was read as a compiler would read it.

**Verdict: fix, no block.** No compile error found. Switch off changes nothing. The co-op path is deterministic. Before the push, settle the protocol and flag-bit clash with TDD-D41 and D36, add the wire test, fix the teleport when the span is shot out, and record the golden.

## Compile pass (no errors found)

I resolved every new symbol: `Nav.Field/Flow/PathMetres/NodeAt/Rebake/Alive/NX..NZ`, `RaidGen.DeckY`, `RaidLevel.DeckX/AvB/Route` (x,y,z), `Hardlight.Gen.Ink.Stone`, `VoxelGrid.Index/InBounds/Cells`, `District.ChunkOf/ChunkAtCell/Chunks[0]` (a Gone placeholder, not null), `FloorAt/Blocked/nearZone/BossRouteOk/pickBossSpawn/dropIn/landingStomp/Forward/AngTo/DetMath.Atan2`, `Emit` overloads, `ExtractY`, `RefreshFlow/bossFlowTick/eliteFlowTick`. The `Nav.Field` field next to the `Nav` member works the same way `Raid.Flow` already does (Raid.cs:853). Tests: `InternalsVisibleTo("Hardlight.Tests")` covers `DeckHold`, `pickDeckSpan`, `SpanInBand` and `WalkInsertionToUplink`. `SalvageRules.Pool` returns `ulong`. `SplitMix.S` is public. Mixed int/float `Assert.Greater/Less` calls pick the float overload without ambiguity. `Assert.AreEqual(6, r.Queue[0])` compares as numbers. `Enemy.Span` (int) shadows `Hardlight.Gen.Span` only inside `Enemy`, which never names that type. `git merge-tree` against today's main conflicts only in `BOARD.md`. DevConsole (now `partial` on main) and DevConsoleTests merge cleanly.

## Findings, newest problem first

1. **fix: Setup flag bit 1 and protocol 8 are already promised elsewhere.** `Net/NetMsg.cs:68-69,123` and `Net/HlBuild.cs:9` take bit 1 and protocol 8. Main's `hardlight-tdd.md:70` and TDD-D41 (Accepted 2026-11-18) reserve **bit 1 for `MissionTune`** and protocol 8→9. TDD-D36 (DetMath) reserves **7→8**. The branch leaves line 70 unchanged, so the TDD now contradicts itself. Do: move the boss switch to bit 2, or get the architect to renumber D41 to bit 2. Update `hardlight-tdd.md:70`, the D41 row text and the D36 protocol line to the landing order. Whichever of DetMath, Warden and MissionTune lands second must bump again. Put that order on BOARD.

2. **fix: no wire test for the switch.** The only co-op test (`HardlightDeckJuggernautTests.cs:460`) replays an `InputLog` in-process and never touches `NetMsg`. The real co-op risk is Setup bit 1 → `RulesProfile.WardenUplink` on the guest. Add to `NetCoreTests`: a `RaidSetup` with `Rules = WardenUplink` round-trips to `WardenSwitch == true`. Default round-trips to `Rules == null`. A host and guest built from the Setup hash equal through the deck smash.

3. **fix: any non-preset `RulesProfile` is silently lost on the wire.** `NetHost.cs:96` puts whatever `RulesSource` returns into `setup.Rules`, and the host builds from it. The wire carries only "is WardenSwitch". A host profile that differs in any other field (a later dev command, a test, a mix) gives the guest `Default` or `WardenUplink` and desyncs. Do: normalise on the host, `Rules = WardenSwitch(r) ? RulesProfile.WardenUplink : null`, so host and guest build from the same object.

4. **fix: shooting the span out teleports the boss to the street.** If the span is `Break`ed during the hold or tell (state `Gone`, `Drop` 0), `deckAI` calls `startRide` (`RaidDeckBoss.cs:227,237`). `deckRide` then goes straight to `deckLand` (`:288`), which runs `FloorAt` from deck height (`:294-295`). The boss lands up to 14 m lower in one tick, with the stomp and a free 2.5 s core. If its footprint still overlaps a neighbouring span, it hovers on that instead. Do: when the span is gone without falling, set `DeckStep = 0`, `Span = -1` and let `Fall` bring it down. Decide with the architect whether that landing stomps. Add a test.

5. **fix: the planned golden and probe are missing.** BOARD's plan asks for a new scripted golden `DeckJuggernaut` and the `[Explicit]` kill-time probe (pair 35–60 s at level 1, solo ≤ 90 s). Neither exists, and there is no scrap ×0.6 test. Game-feel's gate (c) cannot be judged without the probe. Do: implementer adds the scrap test (`ScrapPayout` with `Deck3`, `RaidCombat.cs:277`) and the probe. Verifier records the golden.

6. **fix: the blow geometry departs from D134 without a recorded sign-off.** `doDeckSmash` (`RaidDeckBoss.cs:258-268`) centres the 5 m blow `SmashAhead` 8 m in front of the boss's heading. A mech beside or behind the boss on the deck is not hit. D134 says "24 within 5 m to mechs on the deck (the ground smash's blow)". The implementer's reading (D119's aimed blow) is defensible, but it changes fun criterion (d). Do: the architect confirms the reading on the plan, or the blow becomes 5 m round the fists' point toward the nearest mech. Also test a mech at 6 m (not hit) and a street mech under the impact (not hit, `|dy| > 6`). Today `TheBlow_Deals24...` (`Tests:239`) puts the mech exactly on the impact point, so a wrong radius would still pass.

7. **fix: docs no longer match the code.** `hardlight-tdd.md` has no as-built row for D134: the events `DeckSmashTell/DeckSmash/DeckLand`, the `0xDEC3` hash term (Raid.cs:989), the nav rebake during the span pick, "goldens unchanged with the switch off". Its line 57 still says `RulesProfile.Bosses = {{5,1}}`, and its section 12 note "the profile is not hashed or sent" is now half false (it is sent). `design/prototypes/hardlight.md:42` (`{{5, 1}}`) and the Dev tools co-op line (`:83`, "Host only, in the lobby: `tune`") do not list `bosses`. `RulesProfile.cs:50` keeps the old "{ wave, first level }" comment above the new one at `:53`. The architect owns the `.md` files; the implementer owns the comment.

8. **fix (claims): the branch edits files claimed by other threads.** `Runtime/HlGame.cs:76` is claimed by the Garage hub thread ("edits `HlGame.cs`"). `HlRunner.cs`, `InputLog.cs` and `Net/*` are not in the Warden thread's claim. The implementer says so on BOARD. Do: hand over or claim them on BOARD before the push, and resolve the `BOARD.md` merge conflict.

9. **nit: a stagger or Blackout in the hold also pushes back the 10 s cap.** `DeckT` advances only inside `deckAI` (`RaidDeckBoss.cs:228`), and `updateBot` returns before `bossAI` while `Stag`/`Off` run (`RaidEnemies.cs:21-27`). D134 says "10 s after it lands" and allows a delay only for the tell. It is small (1 s stagger, a short boss Blackout), but either advance `DeckT` in real time in the hold or write the reading into the plan.

10. **nit: `DeckLanding` checks only the centre cell.** `RaidDeckBoss.cs:123-124` needs only the cell under the centre to belong to the span. The 7.4 m body can overlap an end cap or a neighbouring span, and on the ride down it passes through standing voxels. Prefer a point where the whole footprint's floor is the span, or check that spans are always longer than about 8 m.

11. **nit: the walk check moves nav node ids.** `SpanFallKeepsWalk` (`RaidDeckBoss.cs:148-170`) rebakes twice. `Nav.Rebake` frees and pops ids through a stack, so ids in the box may come back permuted. This is deterministic (same order on every machine) and `RefreshFlow` runs after, but any stored node id (`BossLandNode`, `w5Anchor`) in that box would point elsewhere. None is live on wave 3 today. Say so in the comment. Also, `DeckDropDepth` treats structure rubble as solid where `TryLand` passes through it, and it ignores what rests on the span. Both are already noted.

12. **nit: the walk test can pass without testing anything.** `TheDrop_KeepsTheWalk...` (`Tests:357-369`) uses `Assert.Pass` on a fallback seed and passes when there was no walk before. If `pickDeckSpan` always failed, all 20 seeds would pass. Count the seeds that used a span and assert at least one (ideally most). There is still no test that a span whose fall would cut the walk is skipped, and none for "ties by the lower span".

13. **nit: `TheSpan_Creaks1_2s_ThenFallsAsOnePiece` checks the timing but not "one piece".** It only checks `ev.B == Span`. Assert that a single `ChunkFall`/`ChunkLanded` pair carries all of the span's voxels (`Landing.Voxels == cells`).

14. **nit: `doDeckSmash` uses `Raid.Forward`, which is `System.Math.Sin/Cos`** (`RaidCombat.cs:10`). It is existing code and on DetMath commit 2's list, but this is a new caller. It moves with the migration.

15. **nit: `InputLog.Flags` (`InputLog.cs:11`) now describes only bit 0.** Its comment says NetMsg writes it as the flag byte. Either include bit 1 (or 2) or fix the comment.

## Switch off (Default profile)

Nothing moves. Spawn: `DeckJuggernaut` is false without a Warden row (`Raid.cs:784`). `HasBoss` keeps its meaning through `BossOf`. `bossAI`: `DeckStep` stays 0, and `!Deck3` / `Deck3 ? : BossPhase2` give today's branches. `RaidEnemies`, `RaidWorld` and `RaidRoster` hooks are dead code. Scrap gets `* 1f`, which is exact. Bandwidth calls the same `KillBandwidth`. The hash line runs only when `Deck3`. Events are appended after `TrickleRecalled`. There is no new RNG draw. `District.Drop` is never called. Setup writes flag byte 0 or 1 as before (only the protocol number changes). Goldens should hold; the verifier confirms.

## Co-op determinism (switch on)

The span pick, anchor, landing scan, walk check and trigger take no `Rng` draw and iterate in fixed id order. Headings use `DetMath.Atan2`. Grid edits during the walk check are restored exactly. The one `Rng.Float` in `dropIn` is the same draw any boss spawn makes. The street fallback's last resort, `pickBossSpawn`, draws from `Rng`, deterministically. OK.

## Rule fidelity to D134

Matches: wave 3 at every level in place of the Elite; drops first; carries the crate; standing band-3 span with both caps up; nearest to the anchor; ≥12 m; ties by lower id; walk kept; trigger ≥3 s then 50 m or 10 s; tell 1.6 s; creak 1.2 s (`max(CreakTime, SpanCreakTime)`); falls as one piece; neighbours stand; 400/30; rides unhurt; 18 within 9 m stomp; core 2.5 s; road stays broken; stagger or Blackout in the tell re-rears; street fallback with a ground smash no sooner than 3 s; health 270, 486, 642.6, 734.4, 826.2 (tests take ±0.5); scrap ×0.6; 25 Bandwidth; phase 2 at half; no phase 3, enrage or swarm. Deviations: items 6 and 9. The anchor is "the band-3 node nearest the mechs along the walker field", not where wave 3's ordinary drops land (60–100 m out). That is a reasonable reading; the architect should note it.

## Fun risks (for game-feel and exploit-hunter)

- For up to 10 s the boss stands passive on its span: no block, charge or throw (`deckAI` returns before all of it). At level 1, a pair with rails may burn 270 HP before the set piece, so the smash never happens. The probe should report how often the boss dies on the deck.
- A raid with the switch on is not a dev raid, so it banks normally (like `tune`). Confirm with kr0 whether `bosses warden` should mark the raid as dev while the Warden is a stand-in.

## Hand-off

Back to the implementer for items 1–5 and 8 (architect: 1, 6, 7 docs). Re-review after; round 2 of 3.
