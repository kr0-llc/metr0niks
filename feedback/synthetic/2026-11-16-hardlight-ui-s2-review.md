# Reviewer: Hardlight UI build S2 (raid HUD, Uplink beats, JUGGERNAUT), round 1

Date: 2026-11-16. Branch `ui-redesign`, commits 4ba2891d (views) and ed33d083 (tests), implementer note d7b896ed.
Read against: BOARD.md "Hardlight UI build: plan (architect, 2026-11-16)" S2 items 1 to 6, its Tests, Player moment and Fun criteria; GDD Interface; kr0's art-asset-057 mark (`feedback/human/2026-11-16-review-desk-marks.md`); LORE-D7 (Uplink, the pink-1 Upl1nk, JUGGERNAUT); canon `art/ui/canon/uplink-one-name-v1.jpg` and `uplink-boss-banner-v1.jpg`.
Not run in Unity: I read the code and measured text widths from the shipped TTFs (`Resources/Fonts/Bangers-Regular.ttf`, `PatrickHandSC-Regular.ttf`, advance widths from hmtx).

**Verdict: changes requested.** The work matches the plan and the canon closely. Four must-fix items: a layout overlap the tests miss, a boss fill that blinks toward pink, a wave count the map still writes as n/5, and one test that checks nothing. After those, the slice can go to the verifier.

## Rules and determinism

- No rule is ported, so `tests/reference-sim/sim.js` does not apply. The values the views read match the Sim. `HudText.TickLit` uses `bw + 1e-4 >= cost`, which matches `Bandwidth.Spend` (Sim/Bandwidth.cs:18). `ChooseFill = ChooseT / ChooseTime` drains the right way: ChooseT counts down from `Rules.ChooseTime` (Raid.cs:630, 645). The beat order Waves, Approach, Boss, Charge, Choose follows `ExtractPhase`. The one-wave path (Choosing in Waves) returns no wave line.
- `Sim/` and `Core/` are untouched in both commits. No view writes raid state. No new per-frame allocation: strips, the top line, heat labels and the Netsight title are built only on key change.
- EditMode: every rig builds through `HlHud.Create()` (Build runs directly, so it does not depend on Awake or Start), and the banner and strip clocks use `TipDt`. I see no test that depends on Awake, Start or `Time.deltaTime`.

## Must fix (implementer)

**M1. During the boss, the top line runs over the vitals (solo) and the partner card (co-op).**
- Where: `HudText.TopLine`, HlHud.cs:1154.
- Problem: "DROP THE JUGGERNAUT · THEN HOLD THE ZONE" in Bangers 52 is 768 px wide (the elite version is 633).
  - Solo, centred at x 960, it spans x 384 to 1152. The vitals panel ends at x 530, and the line's glyphs (about y -34 to -86) overlap the panel's top-right corner: the header and the R TRACE cap.
  - Co-op, shifted +150, it spans x 726 to 1494, over the partner card (x 546 to 846, y -36 to -186).
  - `InCoop_ThePartnerCard_SitsRightOfTheVitals_ClearOfTheTopLine` measures only "WAVE 4/4 · 99 LEFT" (340 px), so it passes.
- Fix: put only the beat on the top line ("DROP THE JUGGERNAUT" is about 380 px), or set it smaller with the sub line under it. Extend the test so it measures every string `TopLine` can return (both boss variants) and checks it clears the vitals rect in solo and the partner card in co-op.

**M2. The weak-point boss fill blinks toward pink, and the test cannot tell.**
- Where: `BossBanner.Fill`, HlHud.cs:1219; the test is `TheBossBar_SaysJuggernaut_InStateRed_NeverPink_EvenWithAWeakPointOpen`.
- Problem:
  - At the blink's peak, `Lerp(GovRed #e0263f, white, 0.35)` gives about #eb7282, a salmon pink, which sits next to crew pink.
  - The test checks `HlPalette.IsGovernmentRed`. Crew pink #ff4f9a passes that predicate too (r-g 0.69, r-b 0.40), so "never pink" is not tested.
  - The stricter `ReadsStateRed` (b <= 0.35 r) already exists in the same file, and Fill(1) fails it (b 0.51 against a limit of 0.32).
- Fix: heat the fill toward a brighter, warmer red (for example toward #ff3b1f, or a step toward Hazard), not toward white. Assert `ReadsStateRed` on Fill(0), Fill(0.5) and Fill(1). Add a self-test that `PInk.Pink` fails the check.

**M3. The Netsight map still counts waves out of 5.**
- Where: NetsightView.cs:218, `$"NETSIGHT · WAVE {raid.Wave}/{Waves.Length} · {left} LEFT"`.
- Problem: the HUD says WAVE 3/4 and the map says WAVE 3/5. That breaks the plan's one-count rule (item 4: no "WAVE 5/5").
- Fix: build the map title from `HudText.WaveLine(raid, left)` and add the wave line to the `OneName_TheHudTheMapAndTheWordsSayUplink` test, or a sibling test.

**M4. `WithTheBossUp_TheBeatTakesTheTopLine_SoTheBarKeepsItsHome` tests nothing.**
- Where: HardlightShipCheckTests.
- Problem: both `BusyFor` calls pass the same `HudUp` (Extract false), so the test never touches the beat-on-top behaviour.
- Fix: in a rig, set Phase Boss with a live boss and Tick. Assert `StripOnTop`, the Extract card inactive, `BossBarRect.y == BossBarPlace.TopY(canvas)` with no column, and `WaveText` equal to the boss top line.

## Should fix

- **S1. `BusyFor` does not list every live piece** (HlHud.cs:412-424). Comms (x 40 to 680, y -362 to -438), the effects rows and the co-op partner card are missing. When the home band is blocked, `Choose`'s top-down fallback can put the bar on the comms card while "Upl1nk is ours. Something big inbound." types on. The plan asks that `BusyFor` keep the bar off every live piece. Add them to `HudUp` and to the layout test.
- **S2. The Bandwidth ticks cut through the "BANDWIDTH n" word.** The label is 138 px at 24 px (x 10 to 148 in the track). Decoy (25) sits at x 84 and Blackout (40) at x 133, and each tick is a 5 px ink line 40 px tall. Move the word out of the bar (above it or left of the panel row), or keep ticks to the bar's rim.
- **S3. Armour and heat are the same pink at the moment that matters.** `HeatColour` warms to `PInk.Pink` and is pink while LOCKED, and armour is pink. Near the lock both bars read alike, which works against the plan's "differ by colour". Warm heat toward orange or hazard (the tech-artist's call). Test at 0.95 and while locked, not only at 10%.
- **S4. The condition tag follows the Sim's `InMap`, the vitals follow `MapView`** (LoopHud.cs Update, `HlHud.StreetVisible(m)`). On Tab the tag stays alone over the map for the input delay, the jerkiness kr0 named on 2026-11-11. Hide it with `HlHud.StreetShown`.
- **S5. The map's roster still says "BOSS"** on the Juggernaut (NetsightScreen.cs:423, `KindName`). The plan's one-name check covers the HUD and the map. Say JUGGERNAUT and add NetsightScreen.cs to `BossScanned`, or move it to S3 explicitly on BOARD.
- **S6. A stale test and dead constants.** HardlightTipCardTests.cs:350-354 still builds the old bottom hand's rects from `HandScale`, `HandStep` and `HandY`, so its clearance check runs against pieces that no longer exist. Point it at the new caps, then remove `HandScale`, `HandStep`, `HandY`, `NetY`, and `CardTint`, `ChipText`, `HandText` and `CardReady` if only tests still read them.
- **S7. PodWatch still keeps pods out of a 260 px top-left box** (Feel/PodWatch.cs:16), but the stack now ends at 438. This is the juicer's file: hand it to the S2 juicer pass, and have it read `HlHud.HudTopLeftH` rather than a copy.

## Watch in the verifier's 1080p captures (tech-artist)

- The tick key numbers hang from the Bandwidth track down to y -200, exactly the panel's 200 px foot, so they may sit on the panel's ink border.
- The sub line's contrast on cream: cyan #1aa8c8 is about 2.6:1 and pink about 2.8:1. Both match the canon frame, but there is no outline.
- In co-op, the pilot tag (x 16 to 76) and the condition tag (from x 72) touch.
- Ticks for close costs (Trace 20 if held in the hand, next to Decoy 25) are 16 px apart.
- Until the juicer lands, the banner snaps on at alpha 1 and off at 1.5 s. It covers the crosshair for the full 1.5 s, inside the fun criterion.
- `TabLit` reads the cap's colour, so under the reduced-effects TAB wiggle it reads false. This affects the test accessor only.

## Fun risks (game-feel)

- The "Last wave" toast on wave 4, with the Juggernaut wave still to come: a rookie may read it as the end. The plan and canon choose this; game-feel should confirm it on the timed run.
- The UPLINK READY card drops the old prompt's "Keep n scrap · level a to b · armour". The GDD's 6 s Extract prompt does not require that text, but the player loses the bank preview at the decision. Game-feel to judge.

## Docs (architect, after S2 lands)

- `design/prototypes/hardlight.md:58` still describes "HOLD E · ACTIVATE UPLINK" and "UPLINK · n m".
- `design/prototypes/hardlight.md:70` lists the Netsight panel and chips among the `BusyFor` pieces.
- `design/prototypes/hardlight-tdd.md:138, 140, 141` still list the old strip strings ("CHARGING n%", "ACTIVATE UPLINK"), FirstRaidTip's "GET TO THE UPLINK NODE", and the strip sitting "where the boss bar sits" without the beat-on-top rule.
- GDD Interface "Extraction HUD" stays on the old words until GDD-D115 is accepted, as planned.
- For narrative-consistency in S3: the shoulder part "Uplink antenna" (Core/Campaign/Parts.cs:55) shares the objective's one name.

## Scope

The edits outside the claimed files (HardlightHudTests, HardlightTipCardTests) are the minimum needed to compile, and the note declares them. No new package. No scope creep beyond S6's leftovers.
