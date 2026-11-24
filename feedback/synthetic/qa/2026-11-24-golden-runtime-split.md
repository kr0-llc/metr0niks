# Golden runtime split: Unity (Mono) vs sim tier (.NET 8), 2026-11-24

Answer: the split is not in our set and not a Unity-pool artefact. Mono evaluates float expressions at higher intermediate precision than .NET 8, so any run diverges by 1 ulp as soon as a chained float expression is hit. First divergence, Level1Solo (Raid(77,1), autopilot), is tick 152: the solo mech's Vz (and the first Walker's Vx) differ in the last bit; ticks up to 151 hash identically. Likely code: `Raid.cs:371-372`, `d = (float)Math.Sqrt(dx*dx+dz*dz)` then `p.Vz += dz / d * acc * dt` (the mech's ground acceleration); the walker's `Vx *= .8f` / `DetMath.Sin(b.Head) * Move.WalkerSpeed * fw` chains in `RaidEnemies.cs` are the same class. Not confirmed per line; confirmed per class (below).

## Evidence
- Stable: Level1Solo on Mono repeats 11604726727185233832 in two separate sessions (this agent and another thread, main 15e41e23, different pool folders) and twice in one session (probe, 1800 ticks, per-50 series identical). .NET 8 repeats 10965199011932460580 (also twice).
- Per-tick dump (positions, velocities, hp, RNG state, spawn clock, queue) of ticks 140..210, both runtimes: RNG state, wave, spawnT, enemy count and queue are bit-identical at 152; only Mech Vz (-4626662363230109696 vs -4626662362693238784) and Walker E1 Vx differ. Everything after is the 1 ulp carried forward.
- Micro-probe (20000 random float triples, same expressions as 371-372): .NET 8: 0 differences between the fused expression and the same expression with every intermediate stored in a float local. Mono: `Math.Sqrt(dx*dx+dz*dz)` differs from the stored-intermediates version in 1305 of 20000, and `v += dz / d * acc * dt` differs in 20000 of 20000. So Mono keeps intermediates wider than 32 bits (or contracts them); .NET 8 rounds every one.
- The pool folder was current: utest rsyncs Assets from the worktree; the control ran main 15e41e23 and the tests printed the pins of that tree.

## Control on main 15e41e23 (protocol 99): pin, Unity (Mono) value, tier that recorded the pin
| Test | Pin | Unity | Pin recorded by |
|---|---|---|---|
| Level1Solo, RaidSpec Level1Solo | 10965199011932460580 | 11604726727185233832 | sim .NET 8 (2026-11-23, c9be609d) |
| Level1SoloWithElite | 16885025743905689710 | 8450097816918917000 | sim .NET 8 |
| Level3PairWithLoadouts | 8692117456962052493 | 14065480719535034784 | sim .NET 8 |
| DeckJuggernautPair | 15542485179282082385 | 15535506252729307065 | sim .NET 8 |
| FoundryConvoyPair | 17404496104895944635 | 14415601706679571567 | sim .NET 8 at c9be609d; sim on 15e41e23 is already 18327634988556051399 (the Foundry relay moves after c9be609d) |
| BossStaging wave 5 | 14404709099435288091 | 8950231414508339243 | sim .NET 8 |
| EliteKit switch-off | 1617831936749193891 | 12438393557174179040 | sim .NET 8 |
| TandemRevivePair (seed 33) | 13481722642205371241 | 5028232807570588824 | sim .NET 8 (red in both on main: seed 33 stale) |

The second re-record (cdd7c1f0) was NOT verified in Unity: it used the sim tier only (my report says "simtest"). Values recorded before it by Editor runs ("Editor, Mono" in the comments) are the older Mono pins; the 2026-11-23 recordings marked "outside Unity" or "simtest" are .NET. Level1Solo used to agree between runtimes (golden comment: "Level1Solo equals the .NET value"), so the divergence starts when a chained float expression like the one at 372 first changes in the run path; I did not bisect commits.

## What to do (lead's call)
A Mono-only difference means two clients on different runtimes desync. Fix in Sim (store intermediates in locals or cast each step) is the real answer; pinning one runtime only hides it. Until then: pins are .NET 8 values, Unity goldens are red by design. Probe sources (not committed): scratchpad HardlightRuntimeProbeTests.cs, HardlightRuntimeProbe2Tests.cs.

## For the float-fix slice (added by the swarm lead, 2026-11-24)
- **Suspected lines (named, not confirmed one by one):** `unity/Assets/Hardlight/Sim/Raid.cs` about lines 371 to 372, `d = (float)Math.Sqrt(dx*dx+dz*dz)` then `p.Vz += dz / d * acc * dt` (the mech's Vz is the first value to differ, at tick 152 of Level1Solo); in `Sim/RaidEnemies.cs` the walker's `Vx *= .8f` and the `Sin * speed * fw` chains (the first Walker's Vx differs on the same tick). Every chained float expression in `Sim/` is the same kind of risk.
- **Probes:** `feedback/synthetic/qa/runtime-split-probe/` holds the two probe test sources as `.txt` (not compiled): the per-tick state dump and the 20,000-sample micro-probe. Copy one into `unity/Assets/Hardlight/Tests/` as `.cs`, run it in both tiers, and do not commit it there.
- **Method (first divergent tick):** on one tree, dump the state hash every 50 or 100 ticks for one golden in Unity (`npm run utest`) and in the sim tier (`npm run simtest`), diff the two series, narrow to the first tick that differs, then dump the sub-states at that tick (positions, velocities, hp, RNG state, spawn clock, queue) to name the field. A fix is right when the two series match to the end.
- **Recorded state on main from protocol 100:** every golden pin is a sim-tier (.NET 8) value and says so in its comment. Under Unity the golden classes (GoldenHash, RaidSpec Level1Solo, BossStaging wave 5, EliteKit switch-off, CoopReplay) are expected red until the fix; no Mono value is recorded anywhere. TandemRevivePair (seed 1) does not finish within 20,000 ticks under Mono.
- **Risk, untested:** the web build (WebGL, IL2CPP to WebAssembly) and the desktop builds (Mono) may not share float behaviour, and neither is known to match .NET 8. Two desktop clients should agree with each other (same runtime), but a web client playing co-op with a desktop client may desync by the same 1 ulp. `HlBuild.MathTag` does not catch it: its probes are cast at every step, which is exactly the case that agrees.
