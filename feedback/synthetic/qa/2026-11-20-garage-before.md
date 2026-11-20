# Garage pass: before captures and UX notes (2026-11-20)

Garage finish thread, step 1. A hands-on pass of the garage as it stands on main at `82fb8328`, before any garage work. Read-only on code.

**How it was run.** Unity Editor play mode, scene `Assets/Scenes/HardlightRaid.unity`, worktree `../Metr0niks-garage` (branch `garage-finish` off origin/main), audio muted (`PULSE_SERVER` off and `audioMasterMute`), sandboxed save. Render resolution forced to 1920x1080; captures are `ScreenCapture` at full resolution. Campaign set up through eval and the dev console: new campaign, First Light marked taken, 450 scrap. That marks it a dev campaign, so the garage shows the pink DEV chip; ignore it. Buttons were pressed by invoking their `onClick`, Esc through Input System key events, so hover and press states were not seen. The Settings > Diagnostics FPS monitor was on in this machine's prefs; it shows in `00`, `02`, `03` and `04` and was off for the rest (pref put back on afterwards).

Captures: `art/hardlight/garage-pass/before/`.

## Captures

| File | What |
| --- | --- |
| `00-title.png`, `01-title-continue.png` | Title before and with a campaign (CONTINUE) |
| `02-transition-frame0.png`, `03-transition-frame5-0.5s.png`, `04-transition-sheet-3s.png` | Title to garage: frame 0, 0.5 s, and a 30-frame sheet over 3 s |
| `10..15-parts-*.png` | PARTS on ARM R, ARM L, CORE, SHOULDER, LEGS, REACTOR |
| `16-parts-arm-r-rail-not-owned.png` | A part not owned selected (Rail rifle, BUY FROM DAO · 192) |
| `17..21-parts-*.png` | Bought, upgraded to Mk III, upgrade with no scrap, worn parts with Repair, after Repair |
| `30-powers-dz33.png` | POWERS · DZ33 |
| `31-next-raid-dao.png`, `32-next-raid-in-op2.png` | NEXT RAID · DAO with no op picked, and inside op 2 |
| `40-city-map.png` | City map from Dao's counter |
| `50-esc-from-garage.png`, `51-save-code-clicked.png` | Esc out of the garage (title), SAVE CODE pressed (COPIED) |
| `60-bay-no-ui.png` | The bay with the garage UI hidden |
| `61-bay-idle-10s.mp4` | 10 s of the bay idling with no UI (10 fps frame grab, 1280 wide) |
| `70-drop-in-splash.png`, `71-drop-in-lands-on-city-map.png` | DROP IN with no op picked: the climb briefing, then the city map |
| `72-op2-start-raid.png`, `73-raid-running.png`, `74..77` | START op 2, the raid, Esc pause, Abandon, the report, back in the garage |

## What is animated today (`61`, `04`)

Moving: the mech turns slowly on the pad, the camera drifts a little, two blocky crew figures shift (the cyan one with an arm out, the yellow one). Each crew tab and slot tab moves the camera to a new framing (a cut, see B1). Still: the ceiling fan, the wall screens, the neon signs, the shelves and props, Dao, DZ33 and Spooky J (none of them appears as a character). The garage UI has no motion of its own besides the tab hooks.

## Bugs

| Id | Severity | What | Evidence |
| --- | --- | --- | --- |
| B1 | major | DROP IN with no op picked (after First Light) shows a full climb briefing, "LEVEL 1 OF 5 · UNDERPASS · Clear the waves, get to the Uplink, drop the Juggernaut", then lands on the city map instead of a raid. The briefing promises a raid that never starts | `70`, `71`; `HlGame.PrepareSoloDrop` returns false after the splash already showed |
| B2 | major | NEXT RAID · DAO with no op picked shows a Level 1 climb contract (Full Combo, condition HEAT WAVE, a random seed) that DROP IN never plays; the splash for the same press then says condition REINFORCED. Two different conditions for one press | `31` vs `70` |
| B3 | major | SHOULDER has five parts; the fifth card is cut off under the detail column with no scroll bar, arrow or hint that more exist | `13` |
| B4 | minor | Upgrade with too little scrap: "NEED 57 MORE" wraps onto two lines and spills out of its button; the "NOT ENOUGH SCRAP" line sits on the panel's bottom edge, half clipped | `19` |
| B5 | minor | With worn parts, "Repair · 87" is squeezed under the upgrade button and touches the panel's bottom edge; the three buttons (FITTED, upgrade, repair) do not fit the column | `20` |
| B6 | minor | The "not enough scrap" message stays after the state changes (still up after parts were worn and Repair appeared) | `20` |
| B7 | minor | Report after Abandon on a dev campaign: the "Dev campaign: nothing banked" toast covers the BACK TO THE GARAGE button; the receipt still stamps BANKED over 0 for a destroyed mech | `76` |
| B8 | minor | The counter button's GameObject is named "Opens after First Light" while its label reads DAO'S COUNTER: CITY MAP (stale name; breaks name-based UI tests and tools) | button list during the pass |
| B9 | minor | Fitted weapons in the bay are primitive stand-ins: the Rail rifle is a grey bar of discs that pokes through the cyan crew figure and changes shape after the upgrade | `16`, `17`, `20`, `77` |

## UX confusions

| Id | What | Evidence |
| --- | --- | --- |
| U1 | No transition from title to garage: frame 0 after CONTINUE is already the full garage, a hard cut from an illustrated title to a 3D bay. Garage to city map and back are hard cuts too | `02`, `04`, `40` |
| U2 | Most part cards have no art: Minigun, Shotgun, Pile-bunker, Bunker-buster, Empty, Composite frame, Ablative slag-plating, Cryo-vent heatsink, every leg, Reactor Mk1 and Mk3, Cold-fusion cell are a grey hatch. 7 of 23 cards have an icon (Rail rifle, Plasma cutter, Mag-winch, Nanite core, Twin-pod mortar, Cryo flash-vent, Reactor Mk2) | `10..15` |
| U3 | The selected card is hard to tell apart: only a thin pink rim, the same one the FITTED card has. Which card the detail column describes is unclear | `16` |
| U4 | The upgrade button has no verb: "Mk II · 35" reads like a label, not a button. On POWERS the same act says "UPGRADE · 35" | `10`, `30` |
| U5 | Card state words are inconsistent: FITTED, OWNED, a pink price; the range chip replaces the card's top line on some cards ("30 M · WEAK VS DRONES" in pink) and is a plain "220 M" on others | `10`, `17` |
| U6 | The stat bars show three bars with no numbers or scale; deltas ("-4", "+15") float far to the right of the bars, and "+15 POWER +8 WEIGHT" sits above them in another colour. Power and Weight are not bars | `16` |
| U7 | A wide empty band between the last card and the detail column on every slot with three or four parts; the detail text is right-aligned and runs to the panel edge with no full stop | `10`, `16` |
| U8 | Upgrade level is not on the card: after Mk III the Rail rifle card looks the same as Mk I | `18` |
| U9 | Wear is not shown on cards: with every part at 60% wear the cards look new; only the Repair price says so | `20` |
| U10 | The crew tabs name characters (Spooky J, DZ33, Dao) who are not in the bay; the tab is the only place they exist. Nobody hands over the part, nobody speaks | `30`, `31`, `60` |
| U11 | POWERS opens a holo panel over the mech's head and chest; the mech is hidden behind it | `30` |
| U12 | NEXT RAID inside op 2 says "LEVEL 2" in the header and "ALERT 2" under Replay a seed; the op and step (the important part) are in small text under "REPLAY A SEED" | `32` |
| U13 | The status strip under the counter ("1 OF 6 NODES TAKEN", later "OP 2 FOUNDRY BELT · STEP 1/5 · ALERT 2") is a dark bar over the bay with no frame; it reads as a debug line | `10`, `77` |
| U14 | The top bar covers the bay's own sign "METR0NIKS REFIT BAY" in every framing; only the no-UI shot shows it | `10`, `60` |
| U15 | Wallet words differ: garage "66 SCRAP", city map "BANK 66", report "BANKED" | `21`, `40`, `76` |
| U16 | Pause in a raid has no way back to the garage but ABANDON RAID (a death); expected for an op, but a player who dropped in by mistake has no cheap way out | `74`, `75` |
| U17 | City map: lock icons and red markers sit on top of district names (Stacks, Ministry Core, Glass Quarter, Undercity) | `40` |

## Missing art and dead spots

- The crew are blocky primitive figures (box bodies, cylinder heads); two overlap each other by the bench. A pink figure is cut by the left edge in most framings.
- The bottom-right floor of the bay is empty in the default and no-UI framings; the shelves on the right are the only dressing.
- The ceiling fan does not turn, the wall screens do not change, the neon does not flicker.
- No part icons for most cards (U2); no Dao counter object in the bay (the counter is a UI button).

## Works

- Buy (BUY FROM DAO · 192) buys and fits in one press; scrap drops 450 to 258.
- Upgrade (105) and Repair (87) work and refresh the scrap.
- Esc closes an open crew tab first, then leaves the garage for the title; Esc on the city map goes back to the garage. BACK does the same as Esc.
- SAVE CODE copies the code and the button reads COPIED.
- City map START on op 2 drops straight into the Convoy; Abandon then BACK TO THE GARAGE returns with the op step shown.
- No console errors in the pass (one unrelated pipeline CLI error from my own command).

## Top fixes (for the garage thread)

1. B1/B2: when no op is picked, DROP IN should go to the city map without the climb splash, and NEXT RAID should say "Pick an op at Dao's counter" instead of a climb contract.
2. U1 + the animation list: a short transition from title to bay and between garage, city map and back; give the bay life (fan, screens, neon, crew idle).
3. B3/B4/B5/U3/U4: lay out the PARTS shelf so every card fits or scrolls visibly, the selected card stands out, and the action column has room for FIT/BUY, UPGRADE and REPAIR with verbs.
