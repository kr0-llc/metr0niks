# Review: Weak points rework (21437cc2 rules, e5c39317 views), 2026-11-21

Against GDD-D153 (8) and (9) (reworked 2026-11-21) and the BOARD.md plan "Weak points rework". Read cold, not compiled (no Unity here). Nothing was run.

## Verdict: ship with fixes

One test will probably fail for the wrong reason (must-fix 1). Two smaller items are listed after it. I found no compile breaker, no determinism break and no way to take a deal in one press.

## Must-fix

1. **Wrong assertion, `unity/Assets/Hardlight/Tests/HardlightUnknownStopTests.cs:132-143` (`APlansCard_NamesTheMob_OneInThree_X15...`).**
   - The loop asserts `"1 in 3"` on every offered card.
   - `SafehouseScreen.StopText.PlansLine` deliberately leaves "1 in 3" out for the Juggernaut and the Warden, because a boss has one weak point of its own. The test at line 162 asserts exactly that.
   - So the test fails whenever `c.PlansOffer()` for the `AtFirstStop` seed contains the Juggernaut. The Warden only appears when the rules field one.
   - The offer is deterministic from the op seed, so it is stable, but it is a trap for the next reseed or tuning change.
   - Fix: assert "1 in 3" only for non-boss types and "weak point" for the Juggernaut and Warden, or pin the offer by seeding.

## Should-fix (not blocking)

2. **Crackdown Heat start is silent to the player.**
   - `RaidCrackdown.updateCrackdown` raises tier 2 on the first tick and emits `HlEv.CrackdownTier` with A=2.
   - `Comms.cs:257` only gives a beat for tiers 1, 3 and 5. A Heat start therefore gets the siren sting (`RosterCues.cs:97`) plus the FLAGGED tag, but no radio line.
   - The cost is already stated on the card and in the prompt, so this is not a rule break. It is a missed beat for the juicer or lore-writer: "Flagged: they know".

3. **A Plans card is dense and may be hard to read.**
   - `StopText.PlansCard` is a title plus two lines, and the `EveryPlansCard_FitsItsCard` test checks `preferredHeight`. It only measures `Cards[1]`'s Text rect, and it forces the text into it rather than reading the real card.
   - Confirm with a screenshot at 1080p.

## Checked and fine

**Compile and callers.**
- No remaining caller of `PlansUnit`, `TakePlans()` with no argument, `WeakPop`, `MaxWeakTicks`, `WeakTickSize`, `WeakTickAlpha`, `WeakTicks`, `MobFeel.Exposed(rules, e)` or `FindAny` (repo grep over `unity/Assets`, tests included).
- `PlansOffer`, `TakePlans(int)`, `HlGame.TakePlans(int)`, `SafehouseScreen.plans` and `DoTake` agree.
- `ExposedBit` stays public static and the new tests use it.
- `Enemy.Exposed` and `RulesProfile.CrackStart` are declared once.
- `CrackdownStrip.Flagged` and `CrackdownMeter.Build` are updated together.
- Esc: `HlGame.cs:427` calls `safehouse.CancelDeal()` (field exists, returns bool, unused result is fine).

**Golden and hash safety.**
- Raid ctor, `Raid.cs:212`: `CrackdownPts` is set only when `CrackStart > 0`, so a default raid is unchanged.
- `HashCrackdown` and the per-enemy `0xE805` hash only when set. Default raids hash as before. Tests cover the default hash, the CrackStart hash and the marker hash.
- `rollExposed` runs in `dropIn` after `armElite` and before `Enemies.Add`.
  - It draws from `Stops.PlansRoll(Seed, e.Id)`, which is a `StateHasher` stream, not `Raid.Rng`.
  - It has no clock, float or Unity use.
  - It adds no spawn.
  - The test `TheRoll_NeverTouchesTheRaidRng` compares `Rng.S` and each mob's `Cd`.
- Warden: `dropIn` may mark it by the Juggernaut bit, because `W` is null at that point. `wardenBody` (`RaidWarden.cs:105`) then overwrites with the Warden bit, so the Juggernaut-only plan does not mark a Warden. A test covers it.
- Cap order is spawn order, so it is deterministic. A roll past a cap marks nothing, which has the same outcome as the GDD wording.

**The roll and the caps.**
- 1 in 3 flat. 6 marked alive (a boss never counts). 2 drones or ticks together. A death frees a slot. A boss is always marked and uses no slot. All match (8).
- Damage: x1.5 in the same slot after Trace (`RaidCombat.cs:225`), a marked boss only while `e.Weak > 0`. The boss core x2 and the outside x0.6 are untouched, and `weak` is hoisted but computed the same.

**Heat lifecycle.**
- Set by `TakePlans` after the bank check and the offer check.
- `OpProgress.Clear` and `LeaveOp` keep it. A death keeps it.
- Cleared only in `Campaign.cs:371` and `:380` under `!res.Coop`, which covers the "banked at Sweep pay" path.
- Co-op neither spends it nor takes a deal (`StopIsCoop`), and `WireRules` drops it from a room.
- `StopRules` returns the original `r` when nothing is set, and it does not stack (a single 300).
- Tests cover each of these.

**Resume code v14 and save v9.**
- The code carries Heat as bit 16, and the damage mask is widened to match. `Exposed` fits its byte. A v10-13 code is refused as older.
- Save v9: `Version < 9` sets Heat false and keeps the five Exposed bits. The migration tests were updated (`CurrentVersion` is referenced, not hardcoded, except the two tests that assert 9).

**Two-press confirm.**
- `DoTake` Defector path: closed gives "no deal"; out of range is refused; a short bank sets "not enough scrap" and does not select; the first press (`pending != card`) only selects and returns null; only the second press on the same card calls `TakeWipe` or `TakePlans`. There is no single-press path.
- `Refresh` clears `pending` when the card is greyed (bank fell short), when the stop is not a Defector or not open, and on `Show` and `DoWalkOn`.
- Esc clears it. Another card moves it.

**Cost shown before the choice.**
- The card shows the unit, 1 in 3 (or the boss weak point), x1.5, "Crackdown starts at tier 2 next mission, until you extract", and the price. The selected-state prompt repeats the price and "Esc cancels". `DealsText` shows FLAGGED after the buy. This matches the plan.

**Views.**
- `MobAiFx` reads sim state only (`Enemy.Exposed`, `Dropping`, `Alive`, `Y`, `H`). It holds no sim waits.
- Time is `Time.unscaledTime` and `Time.deltaTime` for gating only. The pool is capped at `Stops.PlansCap`. A boss gets none.

## Docs
- `hardlight-tdd.md` and `BOARD.md` were touched in both commits.
- GDD-D153 (8) already carries the rework. I did not check the GDD body text (the gdd-keeper owns it).

## Open
- Not compiled: Unity has to run the Core, Hardlight and feel test assemblies once. The verifier should run them, then do a screenshot pass of the Defector cards and the diamonds on a Tick (smallest mob) and a Bulwark.
