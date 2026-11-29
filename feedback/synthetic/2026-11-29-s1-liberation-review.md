# Review: S1 Liberation (GDD-D208), branch `s1-liberation` (2026-11-29)

Reviewer, one round (kr0 2026-11-23). Diff `b002d6a20..3974a0935` (4 commits, 42 files). Checked against BOARD.md plan S1, "Plan reviews folded", the kr0 corrections in S2 (Liberation patrols), GDD-D208 and D209 (3), and the game-feel and exploit-hunter plan reports. Code was read and Unity tests were not re-run; the sim-tier and utest results come from the hand-off.

**Verdict: one must-fix. The rest is minor and goes into the S2/S3/S4 plans.**

## Must-fix

### M1. Crackdown patrols never contest the zone (rule mismatch with kr0's correction)
- Where: `Sim/RaidLiberation.cs` `LibContests` uses `isWaveUnit(e)` (`Sim/Raid.cs:178`), and that excludes `e.Crack` (and `e.Spill`, `e.Called`, `e.RespOf`).
- Rule: BOARD S2 line, kr0 correction: in Liberation, patrols "contest it like any ground unit, under the 15 s rule". As built, a patrol walker can stand in the square and the fill keeps running.
- Do: in `LibContests`, swap `isWaveUnit(e)` for a ground-hostile test that counts wave units and Crackdown patrols (`e.Crack`). Keep the 15 s `LibIn` clock, air drones, latched ticks and parts out. Then decide on spilled wave units (`e.Spill`, after the kill count is met). They are still hostiles on the ground, and the 15 s cap already rules out a softlock, so the reviewer's recommendation is that they contest too. Write the choice in the `LibContests` comment.
- Tests (tier 1, `HardlightLiberationTests`): (a) a patrol walker (`Crack = true`) that lands inside the zone holds the fill and stops after 15 s; (b) patrol kills count toward `WaveKills` in a Liberation wave (also part of kr0's correction, and currently untested); (c) if spilled units contest, a spilled unit inside holds the fill.
- The LiberationSolo and LiberationPair goldens will probably move, so re-record them (.NET 8) and say so in the hand-off. The Uplink goldens must not move, because `LibContests` only runs in a Liberation.

## Minor (next slice's plan)

1. **Crackdown reset is not wired** (EX-5/GF-5). `Campaign.EndCrack(..., reset)` and `Raid.CrackdownResets` are built and tested, but neither caller passes the flag: `Runtime/HlGame.Ops.cs:123` and `Runtime/OpFlow.cs:374` (the co-op stay-on path). Add both to S3, which first builds a Liberation step, along with a test that goes through the real end-of-mission path. Also, `Campaign.cs:285` adds the `reset` doc line after `</summary>`, outside any XML tag; move it into a `<param>`.
2. **No twist in op 1 (GF-6) is not built.** `Core/Rules/MissionMods.cs` was on the S1 file list (pools) and is untouched. No op draws a Liberation spec yet, so add the empty Liberation pool for op 1 to S3.
3. **The Elite's fallback lands off the ring.** `pickEliteSpawn` → `nearestEliteFit` uses `InBand(band)`, not the ring or sector (the implementer flagged this). It only fires when no ring pick fits an Elite. Give it a ring-aware fallback, or add a lint that every sector has an Elite-fit ring node on the Undercity.
4. **Wave 1 lands 3 s after the trigger.** Entry or 20 s calls wave 1, and it lands at entry + 3 s or 23 s. D208 says it "lands" on entry or at 20 s, and the plan adds the 3 s call. This reads as intended, but write it in the GDD fold (gdd-keeper) so the number is not ambiguous.
5. **Crew hazards in Liberation.** `RaidConvoyDoors.MissionOf` maps Liberation to "uplink", so Liberation would arm the Undercity's Uplink hazards. `undercity.json` has none today, which makes this harmless now. When `hazards-c` rebases, map Liberation to its own mission name (or to none).
6. **Zone cell.** The implementer picked x 160, z 205, r 25 and the insertion at x 60, z 205. The plan asked the city-planner to pick the cell. Have the city-planner confirm it in S2 or S3. The lint passes the plan's distance rules.
7. **Test gaps:** the co-op fill share with a dead partner (EX-7: downed mechs do not count, currently tested only through the bounty); `ThePatrolCap_HoldsUntilWave5Lands` checks only the `PreClimax` predicate and never counts live patrols against `CrackWaveCap`; no test shows the state hash changes when `LibFill` or `LibIn` changes (hash coverage); no test shows a Liberation spec never reaches the climb (it is structural today).
8. **Views (S4):** in a Liberation, the breather strip in `Ui/LoopHud.cs` ("WAVE n IN s", centred about 180 px from the top at 1080p) sits on top of `LiberationZoneView`'s line (150 to 194 px) and stamp (205 to 275 px). `HlHud.TopLine` is correctly blocked for non-Uplink raids. Either S4's strip owns that band or the strip is gated off in a Liberation.
9. **Docs:** the hardlight spec's "District maps" line "wave N lands in band N, 60 to 100 m from the mechs" is now false for Liberation. Fix it in the gdd-keeper fold together with the GDD Waves section (row 5, zone ring).
10. **Determinism (low):** `LibSegments` floors `LibFill * 5 + 1e-4f`. The fill is clamped exactly to `Wave / 5f`, so the epsilon covers the boundary, but this is one more float compare of the kind behind the known Mono golden split. No action now. Keep it in mind when the float fix lands.
11. **Fun watch (EX-2/EX-1):** once a wave's kill count is met, nothing of that wave lands, and before M1 nothing contested the zone. Watch Liberation scrap per minute against the Uplink raid in the build sweep, as the plan says.

## Checked and fine
- Rules: five 30 s segments (150 s); fill at the inside/living share, paused when nobody is inside or the zone is contested, never drains, capped at the wave's segment; a wave ends only on its kills AND a full segment, then an 8 s breather with the next wave called 3 s ahead from another 120-degree sector; wave 5 = row 4 + 1 Elite + 1 sniper, no boss, quota = roster, three groups; Elites on waves 3 and 5 (tested at alerts 1 and 3); LIBERATED pays 30 x the alert scrap scale once, to living pilots, into mission scrap, so the Sweep share applies at bank (`Campaign.cs:508/513`); patrols stop at LIBERATED; 6 s Extract prompt; Crackdown x2 from wave 4's end; patrol cap 2 until wave 5 lands; only the band-2 vault opens (breach and dev paths both use `VaultShut`); pods 15 to 40 m; the downed partner is revived at the ends of waves 1 to 4.
- Softlocks (EX-3): the 15 s contest cap, air drones and latched ticks excluded, the wave 5 kill count, and a `Unlanded == 0 && alive == 0` clear for empty waves.
- Determinism: draws come from the raid `Rng` in tick order; trig goes through `DetMath`; `Clock` is tick time; the Liberation state, `libLast`, `libSegShown`, `libContested` and `LibIn` are hashed (Liberation only); `LibInside`, `LibContesting` and `LibWaveCleared` are derived each tick and read only by views.
- Uplink untouched: every branch is gated on `RaidKind.Liberation`; `PreClimax` and `CrackdownLate` keep the old Uplink expressions; the Liberation mark is appended last to `Level.Marks`; the Uplink goldens did not move (hand-off).
- Co-op: `RaidKind.Liberation = 3` rides the existing spec bytes (`FromWire`), protocol bumped to 109.
- Views: `LiberationZoneView` only reads the Raid and its events (TDD-D16). The TDD section 4 row and the spec's "District maps" row were added.
