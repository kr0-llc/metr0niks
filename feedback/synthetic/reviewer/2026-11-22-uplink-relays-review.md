# Review: Uplink relays (GDD-D167), round 1

Reviewer, 2026-11-22. Branch `relays` (rebased on origin/main, protocol 39), `git diff origin/main...HEAD`. Read cold against GDD-D167 and D166, BOARD "Uplink relays: plan" with the implementer and juicer notes, the exploit-hunter plan and build audits, the game-feel plan review, the anomaly-hunter plan, and `design/prototypes/hardlight{,-tdd}.md`. No reference-sim counterpart: `tests/reference-sim/sim.js` has no relays, guards or hunter cap, so there is no number in `T` to compare against.

**Verdict: concerns, no block.** The sim is clean on determinism and hashing, and I found no softlock path. What is left: one rule-text deviation that kr0 must settle, one co-op cap leak, a few weak tests, and HUD cues that point the wrong way while the terminal is locked.

## Findings, newest problem first

1. **HUD cues contradict the lock** (fun, medium). `RelayFx.Hud.cs:75` lays a paper card over HlHud's Uplink strip using `HlHud.ExtractTop/W/H`. HlHud still shows its cyan terminal arrow, and at the locked terminal its grey HOLD E ring. So a new pilot gets an arrow to the terminal and a trail to a relay at the same time, which is the GF-4 confusion again. The card also breaks silently if HlHud's layout moves. *Fix:* HlHud's owner makes the two-line change the juicer proposed (while `RelaysLocked`: `ExtractHud.Strip` returns `RelayFeel.Objective`, `ArrowShown` false, no ring), then retire the cover card. Do this before game-feel grades the walk.
2. **Roof relay is not the rule's roof** (rule mismatch, medium; for kr0). D167 (1) says "a podium tower roof the jump-jets reach". As built, a Roof relay is a jet-only perch 5 to 12 m up (in practice the State monument plinth). The spec records this (`hardlight.md`), but GDD-D167 still promises a tower roof, and so does the Player moment ("I jet up to the roof"). *Fix:* the architect puts a one-line amendment of D167 (1) to kr0 (or a taller jet route). The gdd-keeper folds whichever wording kr0 accepts. Game-feel should check whether the plinth repeats across seeds.
3. **Co-op response gate checks the wrong pilot** (co-op, low; still open from the exploit-hunter build audit, "Not checked"). `RaidRelays.cs:374` holds the response clock by `HunterRoomAt(gs.X, gs.Z)`, the pilot nearest the site centre. The drone lands 40 to 70 m out (`pickAroundSite`) and can land on a full partner. *Fix:* after `ResponseDrop` in `updateRelaySites`, if `HunterRoomAt(e.X, e.Z) < 0`, lift the drone off (as `hunterShed` does). Or state the leak in D167 (5). Add a test either way.
4. **EX-1 goes beyond the rule text** (rule drift, low). `RaidHunters.cs:78` counts posted, unalerted guards within 60 m against landings. D167 (5) counts guards "once awake". This was the coordinator's call, but no row records it. *Fix:* the gdd-keeper folds it into D167 (5) text with kr0's nod.
5. **Tautological assertion** (test, low). `HardlightRelaySitesNavTests.cs:49` asserts `Math.Min(n, RelayTune.Required) == Math.Min(n, 2)`. It tests a constant. *Fix:* assert that the Raid built for that seed and alert has `RelaysRequired == min(N, 2)`, and that `RelaysLocked` is false when N is 0.
6. **Weak hash test** (test, low). `HardlightRelayTests.ARelayTouched_MovesTheHash_AnUntouchedRaidDoesNot` compares two identical raids, and `HoldTicks = 0` writes nothing. The "hashes as before" half rests only on GoldenHash 5/5. *Fix:* compare an untouched Undercity raid with the same raid with its relay marks stripped (or with `relaysTouched` false and the hash taken before D167's terms) at tick N.
7. **Autopilot no-jet zone has one test** (softlock risk, low). `HlAutopilot.cs:214-221` disables the stuck-jet within 30 m of a non-Roof relay. Only one seed (alert 2, Roof) is tested. *Fix:* add a soak of the autopilot from the wave-4 clear to the activation, about 20 seeds at each alert, asserting `Phase == Boss` within 240 s.
8. **Suite cost** (tests, low). The 1,000-seed nav test (307 s) and `EverySpanDown_CutsAlmostNoChain` (1,000 `Generate` calls) now run in every EditMode pass. *Fix:* tag them `[Category("Slow")]` (or `Explicit` with a verifier step).
9. **QA probes never see the lock** (scope, low). `QaOpProbe` and the PlayMode Extract and DistrictBig fixtures auto-splice. That is fine for those tests, but there is still no `relays` dev command or relay oracle (AH-10 repro scenes start from the drop). *Fix:* add a DevConsole follow-up row on BOARD.
10. **BOARD is stale** (docs). The implementer note says protocol **36**; it is 39. HlHud `Hud_ReticleUnchanged` (33/34) is called pre-existing: the verifier should confirm it fails on main.

## Checked and clean

- **Determinism.** No UnityEngine in Sim/Gen. `DetMath.Cos/Sin` for the posts. Integer tick counts for the hold, the check and the re-seat. Gen's own stream `(seed ^ 0x2E1A) * 31 + tier`. Gen's `Dictionary` is lookup only, never iterated. Every Sim loop walks Lists in order. `HoldTarget`'s per-tick cache is keyed by `Tick` and filled only by sim callers. Views read only (`InRelayReach` goes through `Los` with no side effects).
- **Hash gating.** `HashRelays` writes only from `relaysTouched` (posted, held, unreachable, trail laid); `HashHunters` only from the first shed. The two re-recorded pins are explained.
- **Softlocks.** The floor check plus the 3 s fail-safe re-seats along Ground-first chains. A spent chain counts as spliced. With no living mech nothing moves. A tier that places 0 relays leaves the terminal open. The nearest-target arbitration cannot pick a relay over the terminal (70 m or more apart).
- **The trail.** The legs add up to today's total (T/3, then half the rest, then the remainder). A third splice adds no cubes.
- **Recall and pay.** The activation recall zeroes `GuardHp`, the sites are pinned, and `updateRelays` stops at Boss. `!b.Relay` blocks the Perfect double.
- **Per-frame garbage.** The views' text rebuilds only when a value changes, and markers and icons are pooled.
- **Fixtures.** The 16 fixture edits are only `DevSpliceRelays()` before the wave-4 jump. One assertion moves 5 to 6 (Vault, per D167 (5)), and the protocol asserts move to 39.

## Open (architect or kr0)

- Relay guard and response kills pay full Bandwidth, while GDD-D169's cell guards pay none.
- D167 (1) Roof wording (item 2).
