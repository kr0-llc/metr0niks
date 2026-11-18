# Playtester re-check, release pass, 2026-11-18 (run 2)

Build: the open Editor on `Metr0niks-release-play` (main 1a6a3494 + one test commit), after a script reload. Muted. Save sandboxed (`HlGame.SaveDirOverride` = a scratch folder). Hands-on only (no kiter or ace sweeps), driven by `HlDev.Run`, `HlGame` calls and the F9 autopilot (kr0 lifted the no-autopilot rule), so "feel" is an observer's read, not a human's. Screenshots (1280x720): `art/hardlight/playtest/2026-11-18-recheck/`. Named `-run2` and not `-recheck` because the checker's `request_id` pattern only allows `<date>-playtester[-runN]`.

## Verdict

- **First Light plays well and looks better.** The Warden is named, its barrage rings are filled discs, the garage is clean, Netsight is clearer and the new facades (brick, rust streaks, LUCKY NOODLE, State gear boards, clouds) give the day look some grime.
- **Op 2 is now startable but cannot be played.** Convoy and Strike have no view: no truck, no sites, no objective line, only GET READY for ever. A player who finishes First Light will press it. That is the one blocker.

## Earlier findings 2 to 10: fixed or not

| # | Finding | Status | After |
| --- | --- | --- | --- |
| 2 | Warden called JUGGERNAUT; thin barrage rings | **Fixed.** WARDEN on the bar, the banner and the beat; rings are filled red discs with an outline | 14, 21-warden-tell-3 |
| 3 | Camera buried in debris at death | **Partly.** No pink wall now, and the Juggernaut shows, but a dark smoke and wreck blob fills the lower half and black chunks fall over the top | 23-death-7 |
| 4 | `elites N` stacks Elites | Not re-tested (`spawn ... ring` now exists) | n/a |
| 5 | Op 2 unreachable; pink NOT BUILT YET | **Fixed as asked, worse in play.** Op 2 starts with the right spec (Convoy, FoundryBelt, alert 2); locked ops show a gunmetal LOCKED · COMING SOON. See finding 1 | 25, 30, 32 |
| 6 | Cards over the threat ahead | **Fixed.** The wave line fades over a walker; HOLD THE ZONE is one line under the bar. New: the contract card hides a pod label (12) | 06, 17, 12 |
| 7 | Garage overlaps | **Fixed.** No pill under the tip, HACK THE PLANET whole, NEED 35 MORE. The NEXT line still lies on painted wall letters | 01, 03 |
| 8 | Day look pastel and clean | **Partly.** Facades have kinds, rust, signs and boards; the sky has clouds. Roads are still covered in dark parallelogram decals and ink strokes; the Uplink plaza is still an empty pale plane; the Uplink is still a cyan cylinder | 36, 40, 04, 19 |
| 9 | Small text, crowded markers | **Mostly fixed.** `[1] [2] CAST`, an L · LEGEND card, spaced Bandwidth markers. The OVERCLOCK sub-line is still about 9 px at 720 | 08, 09, 10 |
| 10 | Wording | **Fixed where seen.** COPY SAVE CODE; "Destroy 400 blocks: shoot buildings and pillars apart"; no CONTRACT · SHARED. Splash and receipt not seen | 30, 02 |

## Findings, most important first

### Combat, flow and difficulty

1. **Blocker: op 2's Convoy and Strike have no view.** `op 2` drops into a Convoy (spec right, the truck at 81,66 in the sim), but nothing draws the truck, the route or a stop; the top line says GET READY at 34 s and later, and nothing says "stay near the truck" (it waits with `Why` 0, no pilot near). `strike 4` is the same: guards stand, but no site, charge or objective is drawn, and Netsight shows none (35). No Runtime file reads `Raid.Truck` or the Strike sites. What a player feels: dropped into an empty yard with no goal; no agency, no feedback at all. Fix: until juicer slice V-c lands (`MissionHud.cs`, the truck mesh, stop shapes), have the city map treat a kind with no view as unbuilt (gunmetal LOCKED · COMING SOON on op 2), e.g. a view-side check in `Runtime/Ui/CityMapScreen.cs` and `HlGame.Ops.PickOp`. 25 to 28, 33, 35.
2. **High: losing an op raid shows the climb's words.** After the Convoy ended: "the climb goes back to level 1", "YOU REACHED LEVEL 2 · WAVE 1", NEW CLIMB, while the map still shows op 2 at step 1 (RESUME · STEP 1). The player is told the wrong cost of dying (a broken reward/consequence loop). Fix: an op branch in `Runtime/Ui/ReportScreen.cs` (op name, step, what is kept, BACK TO THE CITY MAP), no wave count for Convoy and Strike. 29, 30.
3. **Medium: the death read is better but still muddy.** At 0 armour the near smoke blob covers the bottom half and falling chunks the top; the report says MECH DESTROYED with no cause. Fix: fade the mech's own wreck smoke within 6 m of the lens (Runtime camera rig, juicer) and add "Destroyed by: Juggernaut smash" to `ReportScreen`. 23-death-7, 24.
4. **Medium: L1 wave 1 bites now.** Under the HEAT WAVE contract the F9 autopilot went from 100 to 16 armour in 25 s of wave 1 (it overheated: heat 66). Last pass it cleared wave 1 untouched. Good for challenge escalation, but re-measure with the headless ace before itch; the heat condition may be doing the work, not the enemies. 05, 06.
5. **Low: a walker clips into the mech in melee**: its red body sits inside the crew mech (06). Fix: a push-out radius in the view, or the sim's walker stop distance.

### UI/UX

6. **High: the Netsight Bandwidth bar is full at 0 Bandwidth.** In the Strike the number reads 0 and every card says "You need more bandwidth", but the bar is full cyan (35, same as at 100 in 08). The bar never shows the resource. Likely cause: `bwFill` is `Image.Type.Filled` without a sprite (`Runtime/Ui/NetsightScreen.cs:144-145`), so `fillAmount` does nothing.
7. **Medium: the boss bar jumps to the bottom in the far camera** and sits on the mech's feet and the red barrage discs it must read (20, 21-warden-tell-3); in chase the Warden stands under the bar (19). Fix: keep the bar at the top, fade it to 40% when the boss is under it (`HlHud`, the bar placement and `BusyFor`).
8. **Medium: unlabelled orange dashed rings pile over the HUD.** Off-screen markers clamp into the stat column and the boss-bar pips and cut BANDWIDTH in two (16, 39); they vanish with `hud off` (41), so they are HUD. Fix: clamp edge markers outside the stat and bar rects, and give them a shape that says what they are (`HlHud`).
9. **Medium: labels collide.** REPAIR 87 M lies on OVERCLOCK 65 M (37); the CONTRACT card hides REPAIR 0.9 (12); on the city map the red markers sit on UNDERCITY, MINISTRY CORE and NIGHT BAZAAR, and the route line crosses the names (30). Fix: stack pod labels by screen y (`HlHud`), and offset node markers in `CityMapScreen`.
10. **Medium: the city map contradicts itself.** Night Bazaar's node says OPEN in cyan, the panel says "Not built yet" and LOCKED · COMING SOON (32); while op 2 runs, op 3's button is a live pink OP 2 IN PROGRESS (31). Fix: a LOCKED node state for unbuilt ops, and a gunmetal in-progress button (`CityMapScreen.cs`).
11. **Low: Crackdown reads as the scrap count.** The tiny red CRACKDOWN label sits under the gear and its number, so "0 CRACKDOWN" reads as one item; the meter itself is a 5 px bar with pips (14, 17). Fix: its own row with a 12 px bar and the tier number.
12. **Low: smaller things.** The OVERCLOCK chip's title sits on its own fill bar and the sub-line is about 9 px (10); Minigun and Shotgun cards have blank hatched thumbnails (01); `hud off` leaves the pod markers and PODS box (41); the HEAT WAVE and SCRAP STORM chips never say what they do (02, 14).

## Checklist

- Mech, reticle, nearest threat at once: yes in 06, 22, 21-tell-3; no in 19 (Warden under the bar) and 23-death-7.
- Kinds readable: the Warden reads at a glance in far (20); street enemies at night are dark shapes (22).
- Armour, heat, Bandwidth, affordable powers: yes on the street (07, 10); no in Netsight (finding 6).
- Netsight: two-input cast, legend, controls card: yes (08, 09). WASD pan and zoom not tested.
- Pods: where and when they expire, yes (14, 15); labels collide (37).
- Garage and briefing: parts and costs yes (01, 03); conditions unexplained (02).
- Text: no Brownout anywhere; every screen says Blackout.

## Best and worst moment

- **Best:** the Warden in the far camera at the Uplink (20): red State hull, eyes and teeth, spider legs, a red lock line to the mech, the hex dome; the filled barrage discs (21-tell-3) make a tell you can dodge.
- **Worst:** op 2's Convoy (27, 28): 30 s in an empty night yard, GET READY at the top, the truck you must guard invisible, and the autopilot walked 176 m away from it because nothing says where it is.

## What to tune (not applied)

| Knob | Now | Suggest | Why |
| --- | --- | --- | --- |
| HEAT WAVE condition heat rate (`RaidObjective.HeatWaveOn`, `HlTune` heat) | as built | re-measure first | Autopilot lost 84 armour to overheating in wave 1; a first-raid condition should teach, not punish |
| `HlTune.CrackTiers` | 150/300/... | hold | Crackdown stayed at tier 0 to 1 in every raid I ran (it was 0 in Convoy and Strike); judge after op 2 has views |
| Warden barrage ring count at the screen edge | as built | fewer, nearer | Most discs land off-screen; the ones on-screen read well |

## Go/no-go for itch

**No-go.** Blocker: op 2 is startable from the city map and its Convoy and Strike have no objective view (finding 1). Fix it by gating op 2 back to LOCKED · COMING SOON until slice V-c lands; then fix findings 2 (op loss wording) and 6 (Netsight bar), both small. With those three, First Light is a **go**.
