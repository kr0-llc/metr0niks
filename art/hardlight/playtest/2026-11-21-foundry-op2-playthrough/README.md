# Foundry Belt op 2: single-player playthrough (2026-11-21)

**Build:** branch `claude/foundry-industrial-huge`, tip `900c20cc` (main `d7b36c5b` merged, plus slice A heroes). Unity 6000.6.5f1 Editor, scene `HardlightRaid`, solo, audio muted, save sandboxed (`HlGame.SaveDirOverride` set to a temp folder). The in-game build stamp reads `2026-11-21.ec788b62 editor` rather than `900c20cc` (possibly a stale stamp). `look` printed `kit on`, `heroes on`, `fog on`, `quality high`.

**Pilot:** a scripted pilot hooked on `HlRunner.BeforeStep` (not committed). It fights with `HlAutopilot`'s rules (aim, fire, heavy timing, dashing across orbs and locks, jetting when stuck), walks to each step's objective (the truck, a stop's ring or console, the support of a Strike site, the pickup) and casts Decoy or Blackout from the Netsight map in two inputs. Its level is close to the old autopilot's, below a skilled human's.

**Verdict: stable enough for a playthrough.** All five steps ran in order: Convoy, Unknown (Night Bazaar), Sabotage, Unknown (Defector), Uplink. Op 2 ended with the Foundry Belt KREW-HELD on the city map. There was no crash, no exception and no game-side softlock. The only console warning was `Netsight open took 5.4 ms (budget 4 ms)`.

I could not get through solo by playing alone. Every pass needed some help, listed per step below. The Convoy is the wall: the furnace gate destroys the truck.

## Steps

| Step | Result | Sim time | Help used |
| --- | --- | --- | --- |
| 1 Convoy | PASS (5th try) | 1290 s at 2x step rate (about 21 min sim) | Mech max armour 400 and truck 6000 (eval), armour floor refill 5 times |
| 2 ? Night Bazaar | PASS | - | none. Bought the Cryo flash-vent (140); it was fitted and the HUD shows Q VENT |
| 3 Sabotage | PASS (3rd try) | 732 s | Armour floor at 50% of max (4 refills). Site 3's plant progress forced once (eval, see below) |
| 4 ? Defector | PASS | - | none. Took WIPE THE FILE (48) |
| 5 Uplink (Juggernaut and snipers) | PASS | 405 s | Armour floor at 50% (about 8 refills). Got the Rail rifle salvage crate |

Stills: `stepN-start.jpg` and `stepN-key.jpg` for N = 1 to 5; reports in `step1-report-real.jpg`, `step3-report.jpg` and `step5-report.jpg`; the end state in `op2-done-city-map.jpg`. `step1-key.jpg` comes from try 3 (the furnace gate fight with a Decoy).

**Step 1 tries.** (1) Dev `op 2`, no help: the truck was destroyed at the furnace gate at about 177 s, with 16 enemies there. (2) Dev `op 2`, no help: the mech died at the rail crossing at about 160 s after taking 93 damage with no pod in reach. (3) Dev `op 2` with `god on`: delivered at 1460 s. That run banked nothing and the op did not advance, as designed for a dev campaign. (4) A real campaign (made with `NewCampaign`, then `Progress.Take(1)` and `PickOp(2)` through eval, so First Light was skipped), mech armour 400: the truck was destroyed at the furnace gate at 86 s, and the report read OP LOST, BACK TO STEP 1. (5) The run in the table. In it the truck lost about 4,900 armour at the furnace gate alone, 4.5 times its normal 1,080.

My pilot also stalled twice. The plate store waited about 3 minutes for a lift-wave rooftop sniper; the HUD said CLEAR THE LIFT WAVE · 1 LEFT, which was clear. The slag spill took about 3 minutes to shoot its valves.

**Step 3 tries.** (1) The mech died at about 327 s, shoved about 50 m by walker rams. Drop in went back to the Night Bazaar checkpoint, which remembered the purchase (`resume-at-stop-after-death.jpg`). (2) All three sites blew, then two walkers rammed the mech to death at the pickup (`attempt-strike2-lost.jpg`). (3) Extracted. My pilot kept landing on the pump-house roof next to Site 3's support. The HUD correctly said DROP DOWN TO PLANT (`strike-drop-down-hint.jpg`). I moved the mech to the ground by eval and set `Strikes[2].Plant = 3.95` once. Site 2 was planted with no help.

## Bugs (with repro)

1. **High (view): the camera goes inside the mech against walls.** The screen fills with the mech's shoulder or torso (`camera-clip-plate-store.jpg`, `camera-clip-strike.jpg`, `step3-start.jpg`). Repro: in op 2 Sabotage, walk into Site 1's gallery leg at (215, 93), or stand by the hall at the Convoy plate store.
2. **Medium: a destroyed truck reports MECH DESTROYED.** The mech had 16/100 and 392/400 armour on the two runs (`convoy-truck-lost-says-mech-destroyed.jpg`, `attempt4-trucklost.jpg`). Repro: in a Convoy, idle at the furnace gate console until the truck dies.
3. **Medium: a real, banked Sabotage extract shows the line `Dev mission: not banked +75`.** No dev command was used in that mission (`step3-report.jpg`).
4. **Medium: the report button says BACK TO THE GARAGE after the Convoy and Sabotage extracts, but it opens the next Unknown stop.** Only the Uplink report says ON TO THE CITY MAP.
5. **Low/Medium: a death in step 3 says OP LOST · BACK TO STEP 2 UNKNOWN, but the op is kept at its checkpoint.** OP LOST contradicts what happens. It also names the stop UNKNOWN although it was already revealed as the Night Bazaar (`attempt-strike1-lost.jpg`). GDD-D158 (lost mission loses the op) is not built yet.
6. **Low: the off-screen pickup arrow ("387 M") draws over the objective panel and hides SITE 3 · DONE** (`step3-key.jpg`).
7. **Low: at the Night Bazaar, the sold Cryo flash-vent card reads "replaces your Cryo flash-vent (kept)"** (`step2-key.jpg`).
8. **Low (docs vs build):** the Defector's WIPE THE FILE makes Crackdown climb half as fast. The GDD's Expunge records takes 1,000 points off the meter (GDD-D158, in progress).
9. **Tooling, high for testers: dev helpers cannot carry op 2 forward.** `op 2` marks the campaign dev, and `god`, `stop` and the like mark the mission dev. A dev mission banks nothing and never advances the op step, so a dev-started op 2 stays on step 1 forever. Workaround: through eval, `HlGame.NewCampaign()`, then `Campaign.Progress.Take(1)`, then `PickOp(2)`.

## Difficulty (solo, alert 2)

- **The Convoy's furnace gate is too hard for the truck.** 16 to 17 enemies, and the garrison must die before the console works. The truck died there in 2 of 4 runs without god and lost about 4,900 armour in the run with the 6,000-armour truck. My pilot without help never got past the rail crossing.
- **Crackdown reached MAX during the long Convoy.**
- **Walker rams chain-shove the mech 30 to 80 m and can kill it outright** at Sabotage sites and at the pickup.

## Performance (Editor; five other Editors were open on the machine)

- Usually 100 to 250 FPS.
- Dips to 44 to 49 FPS at the Convoy's furnace gate and rail crossing.
- Dips to 18 to 24 FPS for a few seconds at Sabotage Site 3 (the pump house by the cooling towers).

## Slice A heroes

I never saw them on screen during play. This session's gameplay camera stayed at about 40 degrees down. From the streets, the stack, the tower and the pipe run (300 to 400 m north) project above the top of the frame (viewport y 1.2 to 1.9; `heroes-from-street.jpg`). Setting the yaw and pitch through eval did not change the pitch.

Tall stacks and cooling towers do show in the report backdrops (the far camera, for example `step1-report-real.jpg`, `step3-report.jpg`), with nothing odd about them: no z-fighting, popping or floating. I cannot tell from these frames whether they are the slice A heroes or the ASSET-085 landmarks.

**A human should check with mouse look up and north.**

## Save codes

- Before step 5 (Defector, wipe taken): `HL1-DgEBdwUAAOxP1SACAAAAAwAAAAQAAAAAAAAAAAAAAFgFAAAAAQUKDBIFAAABBAABCwABEQABCWUBAQQAAQEBAQACAAEHAgMDCQAABQAAAAA_AAAAPwAAAO7fHQCdMJoOAQAAAAAAAAAAAAAAHwAAAAAAAAAKAAAAAAAAAAAAAABpdPjF`
- After op 2: `HL1-DgEBMAYAAGXq4AgDAAAAAwAAAAQAAAAAAAAAAAAAAFgFAAAAAQUKDBIGAAABBAABCwABEQABCeYBAwABAQQAAQEBAQACAAMHAAAAAAIAFQAAAAAAAAAAAAAAAAAAAACdMJoOAQAAAAAAAAAAAAAAPwAAAAAAAAAAAAAAAAAAAAAAAABMHl8M`
