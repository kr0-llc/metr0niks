# Review: GDD-D180 relay spacing (7f86d552, fba311f7, 3dae4800, ce4f7c19) - round 1

Verdict: no rule mismatch, no Sim change, determinism holds. Ship after the Low items are weighed. No blocker.

## Plan vs code (all match D180)
- 90 m min (`NearT` 90, relaxed 75 > 63 m clear disc, never below), 25 m off-route (15 relaxed), 8 m edges, 60 m from insertion (never relaxed, in `Candidates`), 70 m podium vault door, 12 m any door: match.
- Alerts 1/2: one in west quarter, other >= 120 deg and >= 160 m: `PairOk` + `CosOf(120) = -0.5`; 120 deg is also implied to leave the west quarter. Alert 3: every pair >= 90 deg and >= 120 m (`Apart3` = 2 x `PostR`, pinned in HardlightRelayTests). Relax table order and numbers (cap 450, 130/90 and 100/70, off-route 15, terminal 75, then insertion side) match D180 (6). Roof banned at tier 1 in the pool filter, never relaxed.
- Loop cap 350/450 from Route[7] (podium top) through the needed relays to the terminal, best pair at alert 3: match. Reachability: whole-district walk from the terminal, Roof via a reachable jet cell: match.
- Stream: `seed ^ 0x2E1A`, one `Rng` per tier (`(seed ^ Stream) * 31 + tier`), `Chain` draws from the same `R`; no `Sim/` diff in the four commits.
- Protocol 46 in `HlBuild` and all five pins (Flag, Salvage, TuneData, UnknownStop, NetCore x2): complete, no stray 45.
- Goldens: only ScriptedWave5 and TandemRevivePair re-recorded, with cause line and old value. FoundryConvoyPair and Undercity goldens untouched (diff confirms).

## Findings (newest problem first)

1. **Low - float cosine at the angle limit.** `Gen/RelaySites.cs` `CosAround`: `(ux*ux+uz*uz)*(vx*vx+vz*vz)` is a float product up to ~1.2e11 (> 2^24), so it rounds, and an ARM JIT/IL2CPP build may fuse or widen it differently from x64. Only a pair sitting within a hair of 120/90/70 deg could flip, and then host and guest would build different marks (desync at join, hash mismatch). Do: compare in `long`: `dot <= 0` for 90 deg; `2*dot*abs(dot)... ` or simply `dot*dot*4 >= |u|^2|v|^2` with the sign check for 120 deg, and the same for 70 deg (`dot*dot >= 0.11698 * ...` as a rational, e.g. 117/1000). No float needed. The tests' `Around` stays as is (tolerance 0.01 deg).
2. **Low - silent cap bypass.** `Loop` and `ShareOf` return 0 when `fromS == null` or the podium-to-terminal walk is unreachable, so the 350 m cap then passes everything. Today the podium always connects, but a Pass B Undercity rebuild could break it unseen. Do: assert or log (Gen test) that `sNode >= 0` and `fromS[tNode]` is finite on seeds 1 to 300; no code change needed otherwise.
3. **Low - Gen cost on WebGL.** Relay pass 253 to 260 ms on the Editor (1.6x before; spec text says "about 1.9 times, 0.3 s": make the numbers agree, hardlight.md vs BOARD note). Web play (kr0.space) runs 2 to 4x slower in WASM, so a 0.5 to 1 s hitch at raid build on every peer. Do: verifier times it in the web build; if over 1 s, cache the `Walk` for `VaultSites`/`RelaySites` or build it once per level.
4. **Low - test gaps.** (a) `RelaysStandOfDistinctKinds_StreetMayRepeat` and `NineInTenTiers` are fine, but nothing asserts a placed Street relay re-seats and RELAY MOVED still fires from a Street home (HomeKind == Street, Kind set to Street again: `OldX` ghost must still show; `Moved()` is event driven so it works, but no test). (b) No test that tier 1/2/4 relays sharing a cell merge with the looser relax (`placed[at].Holds[2] = max`). (c) `HardlightRelaySitesNavTests` was not touched; it never asserts the Street kind is used, so a lattice change that drops Street would pass. Add one `Assert.Greater(streetCount, 0)`.
5. **Info - docs.** `design/gdd.md` line 77 (Relays) still says 70 to 130 m, neighbouring sides, 250 m: expected (D180 says gdd-keeper folds after the build); make sure the fold happens. `tuning-runs/README.md` has no D180 row yet (verifier, plan item). Not a code problem.
6. **Info - scope.** `Sim/HlAutopilot.cs` untouched (soak passed at 300 s). No scope creep seen. Juicer commit touches only `NetsightRelays.cs` and its feel test: nothing waits on or alters sim state (Street glyph read from `r.Kind`).

## Fun risks to hand to game-feel (not code)
- Relays can now stand up to ~297 m away; the cap bounds the loop, but a seed relaxed to 450 m is 56 s. Check the timed alert-1 walk on seeds 1 to 20 and a co-op alert-3 split (never 6 hunters on the lone pilot).
- Street relays "against a wall" in the open may be easy to spot but sit in sniper lines; check at alert 3.

Round 1 of 3. Not edited: code, GDD, BOARD.
