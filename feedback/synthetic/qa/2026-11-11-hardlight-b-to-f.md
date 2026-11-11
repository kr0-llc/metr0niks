# Playtester, Hardlight B to F on main (301fdc64), 2026-11-11

Basis: **numbers only**. No hands-on pass and no screenshots: this machine has no Linux player build (no `unity/Builds`), the only display (`:1`) is kr0's live desktop with his Editor open, and there is no Xvfb. Nothing in "what it looks like" was seen. Runs: `art/hardlight/playtest/2026-11-11/runs/` (36 files, headless EditMode, my own worktree Editor, one at a time).

## Verdict

- Level 1: waves 1 to 4 are **about right** for a dodging bot (15 of 18 reach the extraction point lit); wave 5 and the extraction are **too hard for any bot I have**: 0 of 24 aces extract (6 plain ace, 18 zone ace), best charge 73%. Whether a human does better is the open question for kr0.
- A pure mover cannot avoid everything: 6 of 6 kiters take 84 to 105 armour from drone orbs in wave 1 and 4 of 6 die by 201 s, while never firing (so wave 1 never clears). Kiting alone does not win.

## Numbers (level 1, seeds 4 to 9 unless stated; levels 3 and 5 not run, the brief asked for level 1)

| Pass | n | Outcome | Damage by source (shot / ram / collapse / drop-in) | Dodgeable share |
| --- | --- | --- | --- | --- |
| kiter | 6 | 4 dead (97 to 201 s), 2 alive at the 240 s cap, all stuck in wave 1 | 602 / 0 / 0 / 0 (orbs 84 to 98 each) | 0.86 to 1.0 |
| ace (old feet in zone) | 6 | 0 extracted, 5 dead (4 in wave 5), 1 timeout in wave 4 | 342 / 350.5 / 0 / 0 | 0.91 to 1.0 |
| zone ace (new, dodges in the zone) | 6 | 0 extracted, 6 dead in wave 5 | 487 / 253 / 0 / 25 | 0.82 to 1.0 |
| zone ace, seeds 4 to 21 | 18 | 0 extracted, 17 dead, 1 timeout; 3 died in waves 3 or 4 before the point lit | 1112 / 1016 / 0 / 50 | |
| rookie | 6 | 6 of 6 reach wave 2; 2 die in wave 3, 4 in wave 4; none past wave 4 | 476.5 / 438.5 / 96 / 0 | |

Perfect rate: ace 0.50 to 0.88 (mean about 0.6), zone ace mean 0.57.

## Answers

1. **B tells, walker-ram share: 51% on the plain ace, seeds 4 to 9 (350.5 of 692.5); 47% whole raid and 43% for waves 1 to 4 only (211 of 491) over 18 zone-ace seeds. Target under 40%: missed, but down from 59% (254 of 428).** Every ram hit is telegraphed (dodgeable share about 1.0 on ram), so the cost is not unfairness, it is dash cooldown: the bot dashes 260 times per raid and still eats a ram every 10 s or so. Orbs (259 in waves 1 to 4) are now level with rams. No captures (see Basis).
2. **C1 rookie: 6 of 6 reach wave 2 alive (target 5 of 6). Met.** Tips (read from `Runtime/FirstRaidTip.cs` and `Ui/TipCard.cs`, not seen): the card is placed relative to the crosshair (below it, with a circle test that moves it off enemies), so by construction it does not cover the crosshair. Within a raid no tip repeats (`triggered` set). Across raids the six cards come back every raid **until the first extract**: with extraction this hard, a player who never extracts sees the Move and Fire cards in every raid. I did not run `HardlightTipCardTests`.
3. **D extraction, zone ace, 18 seeds.** Point lit to activation (E held 2 s): 14 of 18 activate; median 71 s, range 33 to 227 s. 5 of 18 kill the wave-5 boss and start the charge; **0 extract**. Best charge 73% (seed 8, died 7 m from the point with 9 drones alive, armour 2). Typical death: the 60 s charge trickle (6 drops, a walker from 30 s) lands drones, orbs take the last armour (orb damage 98 to 105 in seeds 8 and 20). The charge does read as a stand in the sim (phase Charge, inside count), but I did not see the HUD strip. Two runs never activate: plain ace seed 7 (900 s) and zone ace seed 9 (700 s, 151 m from the point): bot or route, check by hand.
4. **E Bandwidth: plain ace earns 172 to 281, mean 218 (target 200 to 280: 2 of 6 inside, 3 under, 1 over by 1); zone ace mean 183 (runs cut short by death). Casts per raid (PowerCast, includes Ping): plain ace 8.2, zone ace 6.7 (target 4 to 6): a little high.** Blackout casts are rare (2 of 6); Ping dominates.
5. **F crate (events only, not seen):** the Elite spawned and a crate dropped in 17 of 18 raids that got that far (seed 12 died in wave 3 first); 14 picked up and opened at once; the 3 missed are the bot not chasing it. Code has a carrier view on the Elite (`EnemyView.Carrier.cs`), a gold cube and beam (`ItemFx.SyncCrates`), tinted open rings and a toast. Rule check: a death loses the crate item, and nobody extracts, so in these runs **no crate item was ever banked**.

## Top findings (combat and difficulty)

1. **High. Extraction is a wall for a bot (0 of 24).** A player feels: win wave 4, then die on the podium with the item. Deaths all sit at 105 to 187 armour taken per raid: armour is a flat budget refilled only by pods. Fix: see tuning below. Evidence: `art/hardlight/playtest/2026-11-11/runs/zace-*`.
2. **High. F and D clash.** The Elite's crate item is lost on death (`HlGame.cs` line 250) and extraction is the hardest minute of the raid, so the best reward in the game is also the one least often kept. Decide with kr0 whether a crate opened in the raid should survive a death at wave 5 (a rule, GDD-D92).
3. **Medium. Charge trickle is orb-heavy.** 6 drones landing 30 to 60 m out while you stand in a 12 m ring leaves no cover;. Fix: `RulesProfile.TrickleCap` and `TrickleEvery`.
4. **Medium. Walker ram still 43% of waves 1 to 4 damage.** `HlTune.WalkerDmg` 22, `WalkerTell` 0.5.
5. **Medium. Approach 33 to 227 s (median 71) from point lit to E held.** Likely the 3-drone approach trickle plus a long walk, but I cannot tell without the map. Check seeds 7 and 9 by hand for a route problem.
6. **Low. First-raid cards repeat until a first extract** (`TipSequence`, `hl.firstExtractDone`): cap by raids shown (say three), not by an extract few will reach.
7. **Low. Cast count 6.7 to 8.2 per raid** against 4 to 6: Ping at 6 s spacing from the bot, fine for a human, but check Trace cost.

## UI/UX

Not checked this run (no render): HUD readability, Netsight map, garage, briefing, tips on screen, extraction strip, crate on the Elite's back. Last visual evidence is `art/hardlight/playtest/2026-11-08/`.

## Best and worst moment

Best: zone-ace seed 8, charge at 73% with 9 drones inbound and armour 2: a real close call, the sim gives the stand a shape. Worst: zone ace seed 9, 480 s of wandering 151 m from a lit point, nothing happening.

## What to tune (suggestions, none applied)

- `RulesProfile.TrickleCap` 6 to 4 and `TrickleEvery` 6 to 8 s: fewer orbs in the stand. Re-run `zace` seeds 4 to 21: aim for 30 to 50% extract, not 0.
- `RulesProfile.ChargeTime` 60 to 45 s if the above is not enough; `HlTune.ZoneRadius` 12 to 16 so a mover can kite inside the ring.
- `HlTune.WalkerDmg` 22 to 18 or `WalkerTell` 0.5 to 0.6: ram share toward 35%.
- `RulesProfile.PodHeal` 0.4: one repair pod in the approach so the stand does not start on 10% armour.

## Go/no-go for itch

**No-go until a human plays it.** Blockers: (1) a dodging bot extracts 0 of 24; kr0 must try one extraction by hand, and if he also fails, tune the stand (above); (2) the visual side of B, C1 and F is unseen: needs a Windows dev build and a hands-on pass; (3) the crate rule above.

Code added: `unity/Assets/Hardlight/Tests/QA/QaZoneAce.cs` (persona `zace`), registered in `QaRunner.cs` and `HardlightQAKiterTests.cs`.
