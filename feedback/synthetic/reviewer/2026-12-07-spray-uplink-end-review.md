# Review: ricochet spray (GDD-D263), Good heavy stun (GDD-D264), quiet Uplink ending (GDD-D265), field preview, look profiles

Reviewer, one round (kr0 2026-11-23). Read cold against GDD-D263, D264 and D265 (all accepted by kr0 on the Review Desk on 2026-12-07) and kr0's notes in `feedback/human/2026-12-07-review-desk-marks.md`.
Commits: b164345e (D263), 33961478 (field preview), 33025e39 (look profiles), 95bf3f3a (D265), plus the uncommitted D264 working tree.
No utest output came with the hand-off, so nothing here has been compiled in an Editor. I read the code by hand for Unity API use, namespaces and partials and ran no tests.
There is no architect plan on `BOARD.md` for these slices. BOARD lines 85 and 88 still say D263, D264 and D265 are Proposed.

Paths are relative to `unity/Assets/Hardlight/` unless they start at the repo root.

## Must-fix (back to the implementer, once)

**M1. D265: the "nothing lands" test can pass without testing anything.** `Tests/HardlightUplinkEndTests.cs:60`.
- Its first assert runs straight after `Events.Clear()`, so it is always true.
- In the 90 s run nothing could have landed even without the new code:
  - the Alert Level is almost surely at tier 0 (tier 1 needs 300 points), so `crackPatrol` returns early anyway;
  - no pod is scheduled;
  - the queue is already empty;
  - `updateExtract` never calls `chargeTrickle` in Secure.
- Fix: before the kill, put `CrackdownPts` past a tier and schedule a pod (`podAt`), a queued boss-stage unit and a held group. Assert that each one would have landed with `QuietUplinkEnd` off (or in Boss), then that none lands in Secure. Count `CrackdownDrop` as well as `EnemySpawn`.
- A stuck leftover's `redeploy` (`Sim/RaidEnemies.cs:72`) also emits `EnemySpawn`. Exclude existing ids so the test does not go flaky.

**M2. D265: no test shows the autopilot extracting through the new ending.**
- The quiet ending has no auto-extract, so an autopilot that fails to walk back and hold E leaves the raid in Secure for ever. Sweeps, goldens and nightly runs would run to their tick cap.
- `HardlightLoopTests` and `HardlightExtractTests` now turn `QuietUplinkEnd` off, and `HardlightCoopTests` jumps to Choose. No tier-1 test runs `HlAutopilot` from Secure.
- Fix: add a test to `HardlightUplinkEndTests`. Start from `Secured()`, teleport the pilot 40 m away, drive it with `HlAutopilot` only, and assert `RaidState.Extracted` within about 30 s. Add a two-pilot variant (one holder) if it is cheap.
- The relevant autopilot code is `Sim/HlAutopilot.cs:93` and `:311`.

**M3. D265 HUD: the distance under the strip freezes in Secure.**
- `Runtime/HlHud.cs:2117` shows `▲ N M` to the terminal in Secure.
- But `ExtractHud.Key` (`Runtime/HlHud.cs:2068`) puts the metres into the key only when `approach`. The string is rebuilt only when the key changes, so the number stays at whatever it read when the boss died.
- Fix: also put `WholeMetres` into the key when `r.Phase == ExtractPhase.Secure && r.ExtractLingerAt < 0`. Pin it in `HardlightObjectiveStripTests` or `HardlightHudLayoutTests` with the quiet ending on.

**M4. D264 is not finished: no protocol bump and no golden check.**
- The working tree changes `Sim/RaidCombat.cs` (hitEnemy) and `Sim/HlTune.cs` but leaves `Net/HlBuild.cs` at 142. The row's item (5) asks for a protocol bump and re-recorded Heavy goldens.
- A Good heavy now writes `Stag`, which is hashed. Any golden or replay that lands a Good heavy can move, and a 142 peer would desync against it.
- Fix:
  - bump to 143 with a changelog line;
  - move the protocol pins (`HardlightConvoyFunR1Tests`);
  - run `npm run simtest` on the golden classes and re-record or record "did not move";
  - commit `HardlightGoodStunTests.cs` with its `.meta`.

## Minor (fold into the next slice's plan)

### D265, the quiet Uplink ending

1. **`ExtractPhase.Secure` (5) sorts after Choose, and several view comparisons now treat it as "ready":**
   - `Runtime/NetsightView.cs:298`: the label reads UPLINK READY.
   - `Runtime/NetsightView.cs:324`: the label's key.
   - `Runtime/DistrictView.Extract.cs:63`: `BeaconColour`.
   - `Runtime/DistrictView.Extract.cs:161`: the ready flare fires when the boss dies.
   - `Runtime/Dressing/Undercity/KrewTakeoverView.cs:99`: the Krew takeover now starts when the boss dies, not at the prompt.

   Each of these may be acceptable, but none was chosen on purpose. Make each one an explicit `Secure` case, or write down the choice.

   The sim-side `Phase >= Boss` checks are all fine with Secure: RaidRelays 284/541/546/854, Raid.cs 819/928/975, `nearZone`, `ZoneGrowth`, Spectate 36, InteractFx/RelayFx.
2. **`Runtime/Feel/RelayFx.cs:189`: `Stage()` leaves out Secure.** In Secure the combat pulse (`PulseWave`) drops back to the splice stage (up to 4) instead of `BossStage`. If the quiet should sound quiet, say so in a comment; otherwise add Secure.
3. **`Runtime/NetsightView.cs:315`:** in Secure the Netsight route goes to the zone edge (`InZone`), not to the terminal's reach.
4. **`Runtime/Feel/InteractFx.cs:102`:** `DimTerminal` covers Approach only, so the re-armed terminal gets no dim ring.
5. **No view reacts to the three new events** (`HlEv.UplinkSecure`, `ExtractHold`, `ExtractCountdown`). There is no sound for the hold ticks, the countdown or the moment the boss dies. The row's Views (juicer) part asks for the countdown and the hold. This needs a juicer pass, especially since kr0 asked for a Risk of Rain 2 feel.
6. **Vaults stay sealed in Secure** (`Sim/RaidVaults.cs:117`, `Phase >= Boss`). The row's exploit lens says "a vault squad still wakes on its door" after the boss, which suggests vaults open again. Open question for kr0, below.
7. **`Raid.QuietUplinkEnd` is a mutable static inside `Sim/`.**
   - `RicochetSpray` is a precedent. Production never writes it, but it is in no spec or hash, and 21 test classes flip it in `[SetUp]`/`[TearDown]`.
   - Note it in `design/prototypes/hardlight-tdd.md` (determinism: process-wide sim switches).
   - Plan to retire the old-ending tests that pin an Uplink path that no longer ships: UplinkNoWaveWords, ObjectiveStrip, HudLayout, KrewComms, Spectate, Squad, Revive, Salvage, Loop. Liberation or Strike raids keep the charge and could carry those pins instead.
8. **Thin tests:**
   - Co-op arbitration: two pilots holding at once must give one holder and no faster fill.
   - Pilot B takes over after A lets go.
   - The Alert Level should climb at the late rate (2 a second), not just climb.
   - Leaving reach mid-hold keeps the progress.
9. **Docs:**
   - `design/prototypes/hardlight.md` (lines 104 and 129) still describes the Uplink charge, then the 6 s prompt.
   - `hardlight-tdd.md` does not mention protocols 140 and 142, `Orb.Shooter`, `Enemy.Sprays`/`BoltKills` or `ExtractLingerAt`.
   - `design/gdd.md:147`, `:268` and `:532` still tag the three rows **Planned**. Hand these to gdd-keeper once verified.

### D263, ricochet spray and mob hits

10. **Ticks take three times the damage, against the row's number.**
    - The row says a mob takes "Dmg x RicochetMobMul 1.0". `boltHitsMob` uses `HitKind.Impact` (`Sim/RaidEnemies.cs:440`), and `hitEnemy` multiplies Impact on a tick by `TickImpactMul` 3 (`Sim/RaidCombat.cs:269`).
    - Ping, Plans and stagger multipliers also apply, which is fine as "a hit".
    - Ticks are 18 hp, so a bolt is close to a one-shot. Swarm ticks are `Called`, so this pays nothing, but they eat the 2-kill cap.
    - Either decide this is intended and note it in the row, or skip the tick multiplier for ricochet bolts.
11. **The cap leaks in two places** (`Sim/RaidEnemies.cs:431`):
    - If the boss is dead or gone, `boss` is null and there is no cap at all. Up to 24 bolts in flight with a 4 s life could each hit a mob.
    - `BoltKills` resets in `startBlock` (`Sim/RaidBoss.cs:253`) while the last block's bolts are still flying, so they count toward the new block.

    Neither is a scrap farm (adds are called, the stream is stopped), so this is minor. Keeping the cap on the bolt's own block would close both.
12. **The kill credit is only partial.** `e.LastBy` is set but `hitEnemy` gets `by = -1`. The kill and the Bandwidth credit work, but `Stats.Dealt` is not credited. A Bulwark's `shieldStops(e, -1, ...)` then works without a shooter direction, so check whether a bolt passes through a Bulwark's front shield.
13. **One-bolt volleys now aim off the shooter.** When `m == 1` (a 1-damage cut, common for light shots) the single bolt jitters up to ±12° off the shooter (`Sim/RaidBoss.cs:335`/`:341`). That is about 2 m off at 10 m, so many single bolts now miss the shooter. This is a feel change the row did not ask for; give it to game-feel.
14. **`AnEliteBolt_StillHitsOnlyMechs`** (`Tests/HardlightRicochetSprayTests.cs:168`) only asserts a struct default and tests no behaviour. Fire a real non-ricochet red or drone orb through a mob.
15. **"A called unit pays nothing" is checked for `Kills` only.** Also assert scrap cubes and Bandwidth.

### D264, the Good heavy stun

16. **Pile-bunker Goods get the big stun feedback.** `Runtime/Feel/StunFx.cs:32`: `Big(v, pileHeavy)` is true for any `v > 0` from a pile pilot, so every pile Good (0.75 s) gets the big halo, the hit-stop and the lens beat that were the Perfect's reward. Juicer: make the cue need `v >= HlTune.StaggerTime` (or Perfect) for the big one.
17. **The pile is detected by stun length.** `Sim/RaidCombat.cs:294` treats any `stun > StaggerTime` as a pile. Any later caller that passes a longer stun for a non-pile heavy silently gets 0.75 s. Pass the pile as an explicit flag.
18. **`HlMoveTune` is missing the new constants.** The row's item (3) puts GoodStun and GoodPileStun in `HlMoveTune` (the Lab's tune) too; they are only in `HlTune`.
19. **Missing exclusion tests:** Fixed, Steadfast (lock or surge), the Warden or its parts, an active WinchStun left untouched, and a Called unit that does stun. A note for game-feel: the 0.5 s stun also gives the +50% `StaggerTaken`, which buffs the Good-heavy follow-up as well as kiting.

### Field preview (33961478)

20. **The ghost also shows while the relays lock the terminal** (`Runtime/DistrictView.Extract.cs`, `FieldPreview`; Approach covers the whole Uplink raid from the drop). It may read as "go here" before the terminal can be used. Decide whether to hide it while `RelaysLocked`.
21. **Visual checks once it is compiled:**
    - With `_Grow` 0 and `FieldGlow` 0 in Approach, does the dome draw at `_Fade` 0.4 x `WallOutside` at all? Capture it.
    - `fillArc` is now forced on every frame whenever the zone is up. In Secure that is an empty arc. Confirm `ShowZone` and the new toggle do not fight.
22. **Test edit:** `NoZoneWall_WhileTheTerminalWaits` gained a conditional teleport. It is fine, but `Away(r, 0)` should already put the pilot past 30 m, so the `if` is dead code or hides a bad `Away`.

### Look profiles (33025e39)

The partial class, the members, the enum ranges, `UnityEngine.PlayerPrefs` and the Loc keys (8 in en and es) all check out by hand. The sheet layout fits the 940 px shade. The tests save and restore PlayerPrefs.

23. **SAVE CURRENT with all three slots full and a built-in active silently overwrites slot 3** (`SaveTarget`). Ask first or disable the button.
24. **Rain is never turned off.** `LoadProfile` only switches rain on, and `Apply` sets `RainSet = s.Rain`. After a rainy pick, choosing Standard sets `RainSet` false, which hands rain back to op 2's own night rule. That is likely right; make sure it was meant.

## Determinism and state hash (checked, OK)

- **Hashed:** `ExtractLingerAt` (once set), Phase (byte), `TerminalHoldT`/`TerminalHoldBy`, `Orb.Shooter` (when not 0), `Enemy.Sprays`/`BoltKills` (when not 0).
- **No clock, no Unity:** `SprayJitter` is an integer hash with no clock and no Unity. `DetMath.Sin`/`Cos` come from Core.
- **Order:** the hold arbitration goes in slot order, and `boltHitsMob` walks `Enemies` in list order.
- **Edge case:** if every pilot dies during the countdown, `lossCheck` ends the raid as Lost before `extract()` runs.
- **D136:** `extract()` banks only living pilots, as the rule says.
- **Enter:** Enter is read only in `updateChoose`, which Secure never reaches.

## Open questions for kr0 (BOARD after this round)

- **Vaults after the boss:** in an Uplink raid, should vaults open again after the boss falls (Risk of Rain 2-style looting while the Alert Level climbs), or stay sealed from the hack as now?
- **Ricochet bolts and ticks:** ticks take triple damage from ricochet bolts (Impact). Keep it, or make the bolts plain x1.0 as the row says?
