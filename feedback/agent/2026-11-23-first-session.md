# First session, main 35a7abf8 (two sessions; Esc menu, modifiers, Netsight map, Uplink and extraction NOT reached)

**Verdict.** A new player cannot get through the opening as built: the garage throws on first visit (DaoMenu.Refresh NRE, DaoMenu.cs:245, also after the Tab skip), the beats never run and the Undercity stays locked; with Tab the first mission is reachable but has no drop splash, and the street camera hides the mech and the attackers, so deaths feel unseen. When the mech is in an open intersection, combat, markers and the Blackout cast read very well.

## Opening and garage
- **Blocker (cause found by coordinator: `DaoMenu.Refresh` NullReferenceException on a new campaign's first garage visit, DaoMenu.cs:245 from GarageScreen.Refresh:916; I saw it throw again after the Tab skip, shot 14).** Opening garage beats do not run; the Undercity stays locked. Shots 05, 10, 11. NEW CAMPAIGN gave one transmission (Dz33 "get in your mech", shot 03), then the map (04). GO TO GARAGE showed a mech already on the stand with parts, DROP IN, no Spooky J "No mech? ... hit EQUIP", no EQUIP, no calibrate card (05). DROP IN returned to the city map, all four districts LOCKED, click on Undercity does nothing (11). Eval showed `Save.Opening=1`, `OpeningHas(FrameEquipped)=false`, `OpeningGarageDone=false`, so by `HlGame.Opening.cs` the garage should have hidden the mech and shown EQUIP. A player is stuck with no hint (the map says "get in your mech" while the mech is in front of them). Cause to check: `GarageOpening.OnShown/Restyle` ran too early or not on the first `OpenGarage` after the map; try `NEW CAMPAIGN -> Enter -> Enter` flow with Enter held-through. Files: `Runtime/HlGame.Opening.cs`, `Runtime/Ui/GarageScreen.cs`. Maybe it is the dev toggle in the working tree; re-check on clean main.
- **Medium. One transmission, then black.** Shot 02/03: the Krew box floats on pure black for the whole line; the word "Uplink raid" is never explained. Show the city map dimmed behind the box instead of black, and say in the line what an Uplink raid is (go in, find the uplink, get out).
- **Medium. Stat bars are placeholders.** Shots 05, 06, 09: every part, even EMPTY, shows ARMOUR 100, SPEED 100, HEAT 100 with identical bars. A player cannot tell what a part does except from the one-line blurb (the blurbs are good: minigun "11 shots a second, overheats after about 7 s"). Show real deltas vs the fitted part or hide the bars. File: `Runtime/Ui/GarageScreen.cs`.
- **Medium. Prices are shown as deficits.** Shots 05, 07, 08: "NEED 35 MORE" (upgrade) and "NEED 26 MORE", "NEED 140 MORE" in Dao's list. With 0 scrap I never see what anything costs, only how far I am. Show the price and my scrap, grey the button.
- **Medium. Dao's store is names only.** Shot 08: Composite frame, Shotgun, Rail rifle, Plasma cutter ... no stat, no blurb, no rarity, no tooltip. Why buy? Reuse the Spooky J detail card on selection. Could not buy or sell: 0 scrap, "Only starter parts: nothing to sell yet." (Dao's 30 scrap gift was not given because the Dao beat never ran.)
- **Low. Spooky J vs Dao is readable only by tab names.** PARTS - SPOOKY J / POWERS - DZ33 / SHOP - DAO (shots 07, 08) is a good, clear three-tab split with portraits. "DAO SELLS MORE" button next to "Nothing else owned for this slot" (05) is a helpful cross link.
- **Low. DROP IN has no key.** Hint line "Q E CREW, A D SLOT, W S PART, ENTER FIT" (05): a keyboard player cannot drop in. Add a key.
- **Low. DZ33 powers tab is clear (07):** Blackout 40, Decoy 25, locked slot 3 "from a salvage crate", Trace always on R, with one-line effects. Best screen in the garage.

- **High. After the throw the garage is half-built.** Shots 14, 15: scrap chip and top bar stay empty, keys E/E do not switch tabs (clicking SHOP works, 16), 0 scrap, nothing to buy or sell. Dao still only names + "NEED N MORE"; the store list ends in a dotted line with no scroll cue.
- **Medium. City map after the Tab skip (13, 18):** the objective ("Refit with Spooky J, set your Netsight powers with Dz33, see Dao") is clear; the mission card "First Light" (18) has tiny dim grey text for ROUTE, "At the uplink: a Juggernaut", "What it gives"; only START is loud. Enlarge the three lines that matter.
- **Medium. "BACK TO THE GARAGE" on the report lands on the city map** (23: RESUME - STEP 1 / LEAVE OP 1), not the garage. Rename "CONTINUE" or go to the garage. Files: report screen, `HlGame` flow.

## Drop splash and modifiers
- **High. No drop splash.** START on the map (and RESUME) went straight to "GET READY" then "WAVE 1/4" (19, 20, 24): no contract, condition or twist is shown anywhere, so I cannot judge GDD-D185. Either the splash is skipped on the map path (`HlGame.ShowSplash` only called from the garage path, `GarageScreen.DropPressed`) or modifiers do not roll for op 1. Esc menu: two `QaLive.Keys("Escape")` taps in the running mission opened nothing (25); not judged.

## Undercity (main as of 35a7abf8, being rebuilt)
- **High. The camera hides the mech.** Shots 26, 27, 29, 30, 31: next to a building the near wall covers my mech; only the reticle floats on a sidewalk. Needs a wall-fade or a pull-out near buildings (`HlCamera`, building transparency shader).
- **High. Unseen attackers.** Shots 31-33: armour 42 to 0 in about 8 s with no enemy on screen ("within40m=2"). Show off-screen threat arrows or widen the view.
- **Medium. Streets are long, one-lane and dead-ended.** The start is a dead end at the world's edge with a flat lilac void south of the street (19, 28): looks like a bug. Intersections (37, 38) are great places to fight: open, readable, pods near. Streets between hide the mech.
- **Medium. Landmarks.** Markers (REPAIR 63 M, OVERCLOCK 30 M, VAULT 86 M, PODS n) tell me where to go; nothing tells me where the Uplink is (never found it). Show a distant objective marker from wave 1.
- **Low.** Skybridge and cables overhead (39) add depth and do not block.

## Combat feel and difficulty
- **Medium. Minigun overheats in about 3 s of fire** ("LOCKED 0.7 S", 27, 30); Spooky J's "Heat lock. Stop strangling the trigger." is a good teaching line. Wave 1 (3 enemies, a walker) took 42 armour off me while I moved and shot; a still player dies in about 20 s (22). First mission is not easy for a first-timer, though my harness lag exaggerates it.
- **Medium. Blackout cast (36)** is a strong tell: gantry frame, label, enemies visibly inside. Netsight map via Tab did not open for me (3 taps, 34, 35); HUD TAB chip turns pink when a power is affordable. Not judged.
- **Low. Kill counter top right is under the dev overlay;** "WAVE 4/4 - 8 LEFT" stays stale after a clear (38).
- **Low. Tips are typed out and overlap markers** ("R: TRACE SHOWS EVERY ENEMY N", 38).

## UI and confusion
- **Low.** Title (01): strong art, NEW CAMPAIGN preselected, but the save-code box (bottom right) competes with the Krew crowd and is a big cream rectangle; the dev FPS overlay sits over the art.
- **Low.** City map (04, 10): district names and the locked state are small and dim; "Every district opens once you have a mech and a calibrated Netsight" is in tiny orange type at the bottom of the panel, which is the one sentence a stuck player needs. Enlarge and put it under the objective. The side panels show the 3D garage as stray, unlit blocks (left/right of the map).
- **Low.** The garage top bar (cream box centre, scrap chip top left) is empty for about two seconds after opening (05 to 08), then fills (09). Looks broken.

## Best moment / worst moment
Best: the DZ33 powers tab (07): readable, priced, with the locked salvage-crate slot as a promise. Worst: the map after DROP IN (10, 11): a locked Undercity, a button that does nothing, no explanation; the new player stops here.

## Top 5 suggestions
1. Fix the first-garage-visit opening so EQUIP, calibration and Dao's 30 scrap happen; never let DROP IN land on an all-locked map (route it to the missing beat).
2. If a district is locked, clicking it must say what is missing.
3. Replace the 100/100/100 part bars with real deltas, show Dao's parts with the same card, show price not deficit.
4. Put the city map behind the transmission and name what an Uplink raid is.
5. Bind a key to DROP IN and show it in the hint line.

## Harness notes
- The first session's Editor closed on its own (sentinel cap likely). The game clock runs in real time between my calls: every screenshot and eval cost 3 to 10 s and I died twice standing still. `Keys` forces timeScale 1, so Go/Keys/Hold in one shell line is the only way to act in a held game; add `QaLive.Step(seconds)` to run N game seconds then hold, and make `Keys` re-hold afterwards.
- `Act("fwd")` moved +x, not toward the street's north; document the camera's world axes. Tab taps never opened the Netsight map; add `QaLive.Hold`-style key press (`KeyDown("Tab", 1.0)`).
- `aim nearest` also fires at blocked targets and burns heat; add `nearest visible`.
- QaLive.Keys cannot click; DROP IN, UNDERCITY, GO TO GARAGE need the mouse. I wrote `scratchpad/click.sh "LABEL"` (clicks the first active uGUI Button whose Text contains LABEL); add `QaLive.Click("label")` to the hands.
- Add `QaLive.Opening()` to print Save.Opening bits and flags; I had to eval it by hand.
