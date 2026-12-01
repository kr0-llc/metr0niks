# Review: Uplink director (GDD-D228, D229), branch `uplink-director`

Reviewer, 2026-11-30. One round (kr0 2026-11-23). Diff `724da7d6a..HEAD`: implementer f9e923c06 plus the juicer's cues 12a43190f (merge 135f3b4d5). Checked against the plan on `BOARD.md` ("Uplink director (2026-11-30)"), GDD-D228 and D229 in `decisions/gdd-decisions.md`, and the Unity sim. I did not re-run Unity tests; the hand-off's results are taken as reported.

**Verdict: one must-fix, then land.** The director follows D229 (1) to (12): the rate, the bank cap, the cards, the too-cheap filter, the weight x cost pick, the group loop, the 6 s and 10/8/6 s waits, the alive caps, the 60 degree cone, the 30 m clearance, the ring, the opener's fire hold, the stop at the hack, and the Rng order (a) card, (b) spot, (c) units. The hash covers the credits, the next tick, the opener flag, the group count, the holds, and the stream, sniper and Elite counts. The Wave to Row rename leaves Liberation and Convoy as they were: `Row == Wave` whenever `!Responses`, every `first`/`firstWave` guard adds `!Responses`, `FoundryConvoyAt300` did not move, and no Liberation golden moved.

## Must-fix

1. **A kept-alive unit from response 3 can switch the stream off for the rest of the approach.**
   - **Where:** `unity/Assets/Hardlight/Sim/RaidDirector.cs:189-190` (`releaseHolds`).
   - **Why:** `landing` uses `Unlanded = Queue.Count + HeldCount`. Response 3 (wave 4's three groups) keeps its later groups in `Held`, and `RaidRelays.cs:615` releases them only when every wave unit is down. So while the player keeps one response unit alive (a straggler re-drops near them, so it stays within 80 m), `respDoneTick` stays -1 and the 45 s `HoldMax` never starts. In solo the only pilot is held, so no credits accrue and no group lands from splice 3 to the hack, the whole road. D229 (8) names this case: the 45 s cap exists "so a unit kept alive cannot switch the stream off". The plan's exploit-hunter brief lists it too ("keeping a response unit alive to hold the stream").
   - **Fix:** count only what is actually coming in: `bool landing = respPend.Count > 0 || Queue.Count > 0;` (`Held` groups wait on kills, not on a landing). Or, simpler still, start the hold's cap from the splice tick plus `RespDelay` plus a fixed landing allowance.
   - **Test:** add a test in `HardlightUplinkDirectorTests`: alert 1, splice all three relays, kill everything from response 3's first group but one unit kept within 80 m (GodFreeze), and assert that `StreamHeld(0)` is false within `HoldMax` plus 1 s of the first group landing. The existing `TheHold_EndsAtMost45sAfterTheResponseLanded` uses splice 1, which has no Held groups, so it cannot catch this.

## Minor (go into the next slice's plan)

1. **`FirstA1` is 25 s instead of the rule's 15 s** (`Sim/HlTune.cs:377`).
   - D229 (5) and D228 (3) say "about 15 s" and mark the numbers as tuning, so this is allowed. The reason given does not hold, though: the probe's failures come from the roof knock, not the opener's timing, and the probe got worse anyway. 25 s also fails the plan's Player moment ("two drones in sight a breath after I land").
   - Do: go back to 15 s, or ask kr0 to accept 25 s and have the gdd-keeper fold it into D229.
   - `Tests/HardlightDistrictScaleTests.cs:197` now passes `first < FirstA1 + 4f`, so the bound follows the knob and any retune passes silently. Pin it to a number (for example 20 s, or whatever kr0 accepts).

2. **The terminal exclusion is the 55 m full zone, and a last pass reaches 1.5 x 60 = 90 m** (`gatherSpots`, `Widen`). Both are reasonable: the 75 m approach band left a pilot by the terminal with no spot. But pass 3 can land a group past D229 (7)'s 60 m. Ask the gdd-keeper to add "the Uplink's zone takes no landing; with no spot, out to 90 m" to D229 (7).

3. **The death card names THE JUGGERNAUT or THE WARDEN, where D228 (5) says THE BOSS.** This is reasonable: the HUD lint bans a bare BOSS, and the name is clearer. kr0 accepted the row's wording, so it goes to Open questions and the gdd-keeper amends D228 (5).
   - Edge case: `BossKindOf` falls back to Juggernaut when the boss row holds no boss (an Elite in the boss slot), and the card would then name a Juggernaut that never landed. Check that no Uplink alert or profile has an Elite-only last row, or have it say THE HACK there.

4. **The retired tests are right** (approach trickle x4 in Extract, D226 (1) x3 in UplinkEase, the drop roster and the trickle in UplinkResponse): what they tested is gone from every raid with responses. But `approachTrickle` still runs in an Uplink raid with `!Responses` (`WavesOn` off, or a one-wave profile), and now no test covers it. Keep one approach-trickle test on such a raid, or remove the dead path.

5. **Juicer check: `Feel.UplinkStageFeel` matches `Raid.UplinkStage` in play.**
   - Where they agree: stage 1 at the drop, `1 + RelaysSpliced` (at most 4) after each splice, 5 from the activation.
   - Where they differ: (a) before the drop the feel says 1 and the sim says 0 (only the first tick); (b) after a dev `wave N` stage jump, the sim takes N but the feel still reads splices; (c) the feel calls a raid wave-free by `RaidKind.Uplink`, the sim by `Responses` (`Uplink && WavesOn && Waves > 1`).
   - Do: switch `UplinkStageFeel.Stage`/`WaveFree` (`Runtime/Feel/RelayFx.cs:182-189`) to `r.Responses` and `r.UplinkStage`, as the implementer's hand-off asks, so the views have one source.

6. **The co-op hold timer is shared.**
   - `respDoneTick` is one value for the whole team, and `holdStream` resets it, so pilot B's splice restarts pilot A's 45 s.
   - The "near" check counts any response unit, not only that pilot's response.
   - Do: keep a done-tick per pilot (`dirHold` already holds a per-pilot array) and add a two-pilot test.

7. **`Raid.UplinkStage { get; set; }` has a public setter** (`Sim/Raid.cs:177`): a view could write hashed sim state. Make it `{ get; private set; }`; `DevJumpWave` is inside `Raid` and still works.

8. **An empty group:** if `landRing` lands 0 units (every `dropIn` refused), `attempt()` still emits `StreamGroup` with B 0, counts a group and waits 6 s. Treat `landed == 0` as a failed attempt and emit nothing.

9. **Test gaps:**
   - `TheHold_EndsAtMost45sAfterTheResponseLanded` asserts the release but not its timing (≤ landed + 45 s).
   - `TheSameSeed_GivesTheSameStream_AndTheStreamIsHashed` proves the run is deterministic, not that the stream is hashed. Add a check that the hash moves when only the credits or the stream count differ.
   - `StreamUnitsAlive_NeverPassTheCap_AndAnEliteCountsTwo` passes trivially when no stream Elite landed. `Assume` one landed.

10. **Probe evidence (a QA-bot limit, not a blocker).** Seeds 5 and 7 lose the relay roof and never fire, so the opener's 2 drones stand on the bot all raid (481 and 308 armour a minute). The code shows no real difficulty bug there: the opener respects its cap of 2, holds fire 4 s, and pays from the bank. But a pilot that never kills never frees the cap, so the director's ramp, gaps and rising group cost went untested. Before game-feel runs in build mode:
    - give the probe a firing pilot, or a re-climb jet;
    - report pre-splice per seed for 4, 8 and 9 (the hand-off gives only the overall number without 5 and 7);
    - measure D229's gap and cost-ramp criteria.

11. **The `[Draft]` RelaysNearby line** ("Two down. Still locked. Netsight shows the rest.") needs lore-writer, then critic, then kr0, as the juicer flagged.

12. **Cosmetic:**
    - `HlHud.cs:651-652`: LibIncoming's `GDD-D211 (4)` comment now trails the new SpliceResponse line.
    - `NetsightView.cs:223` still keys its cache on `raid.Wave`. It is harmless, since the header shows no stage, but `Row` reads truer.

## For the gdd-keeper (after kr0)

Fold in the implementer's list on `BOARD.md`, plus:
- `FirstA1` if kr0 keeps 25 s;
- the landing exclusion and the 90 m last pass (D229 (7));
- the death card naming the boss by its kind (D228 (5)).

## Open questions for kr0 (BOARD.md)

- The opener at 25 s or at 15 s (D229 (5))?
- The death card says THE JUGGERNAUT or THE WARDEN instead of THE BOSS (D228 (5)): accept?
- Does the splice-3 hold end 45 s after its first group lands, or only after the Held groups land? The must-fix assumes the first, per D229 (8)'s stated intent.
