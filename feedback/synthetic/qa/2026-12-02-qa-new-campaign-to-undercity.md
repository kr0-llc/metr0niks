# QA playtest: New campaign to the end of the Undercity (2026-12-02)

Build: main 12b572a5b (protocol 130), the Linux release build in `Metr0niks-qa-linux` (built 17:04 UTC), plus a development build of the same tree for the dev console (god, killall, `op next`). Played in a nested X window on the RTX 3090 (Vulkan, 30 to 40 fps), audio off, fresh save folders, kr0's save untouched. Input was synthetic (XTest), so aiming is slower than a human: difficulty notes say so where it matters.
Screens: `art/hardlight/playtest/2026-12-02-qa/` (numbers below). Resolutions: 1280x720 (16:9) and 1680x720 (21:9).

Route played: NEW CAMPAIGN, Dz33 and Spooky J intros, EQUIP, POWERS, city map, district briefing (First Light hologram), First Light (training, scout, camera hunt, drones, three waves, extract), the ? stop (Chapel), the Uplink raid (relay splice, response, Juggernaut). Release build: up to the training's SHOOT beat (died there). Dev build: the rest, with god mode and `killall`/`libcams break` for the fights.

## Ranked issues

1. **High, playability: the training's SHOOT beat killed a fresh pilot.** Release build, first run: armour 100 to 0 in about 45 s at "Two riot drones ahead". Both times (16:9 release and 21:9 dev) the drones engaged from the side or behind, not ahead, and in Shoulder view their marker sat at the left edge behind the mech's body. Dying sends the op back to step 1 and the training starts again. Screens 09, 10, 28. Caveat: synthetic aim is slow, but a new player also has to find the drones first. Fix: spawn them in front of the camera and in view, keep the edge marker clear of the mech, and ease earlier than 45 s (or lower the training damage further).
2. **High, legibility: world markers draw on top of the transmission boxes.** "CAMERA · 85 M", "VAULT 296 M" and "RELAY 151 M" cover Dz33's, Spooky J's and Dao's words ("The S[CAMERA]all over this neighbourhood", "Relays are ours. U[VAULT]k is open"). Seen four times. Screens 15, 17. Fix: draw the transmission box above world markers, or hide markers under it.
3. **Medium-high, playability: the Uplink is hard to find.** The Uplink icon has no distance label (relays and vaults do), Netsight shows no Uplink or zone, and after the Juggernaut fell the objective read GET IN THE ZONE with nothing pointing to the zone; I could not find it. Screens 23, 25, 26. Caveat: I reached the boss with the dev `wave 5` jump, which may skip the zone's setup; recheck on a real hack.
4. **Medium, text clipping: the loading card's MISSION text overflows.** The second line spills out under the card onto the art (First Light: "...Clear the / blocks..."; Uplink: "...No waves: the State keeps"). Screens 07, 22.
5. **Medium, leftover still present: the F2 form.** The "Sent with the screenshot, your note..." caption overlaps the bottom of INCLUDE LOGS, and "[x] INCLUDE SCREENSHOT" runs edge to edge of its button. The form also uses a system sans, not the game font. Screen 12.
6. **Medium, legibility: Chapel vows show their effect only on hover.** The three vow cards read "OVERDRIVE MIX" with no effect until hovered, then in about 9 px text over the flavour line; "MIX" is never explained, and WALK ON looks like a label, not a button. Screens 20, 21.
7. **Medium, text: Dz33's first line says "we're going on an Uplink raid".** The first mission is First Light now. Screen 31.
8. **Medium, layout: text sits flush on card edges, and the briefing text is small.** UNDERCITY is jammed into the top-left corner of its banner, district and step cards have about 4 px of left padding, and the step panel's body text (about 11 px grey) and the hologram's labels (about 8 px) are hard to read at 720p. The hologram itself works: it loops the camera hunt, 0/6 to 5/6. Screens 05, 06.
9. **Low: city-map labels overlap.** "3 · MINISTRY CORE" and "4 · GLASS QUARTER" collide with each other and their pins. Screen 05.
10. **Low, text: Abandon says "this mission's scrap is lost"** but abandoning loses the whole op. Screen 30.
11. **Low, text: the First Light receipt says LIBERATION BOUNTY.** Screen 19.
12. **Low, UX: Enter skips dialogue but also presses the map's primary button.** With no dialogue open, Enter is DIVE IN, START or DEPLOY, so skipping lines launched a mission twice.
13. **Low: Settings ON/OFF toggles look the same in both states** (dark chip, no pink selected state like the other choices). Screen 13.
14. **Low: tiny hints.** "CLICK OR ENTER · ESC SKIPS" is about 8 px grey on cream (screen 02); Alert Level sub-labels are about 9 px.
15. **Low, 21:9:** menus keep a centred 16:9 frame and the HUD anchors to the edges, which reads fine; the radar touches the bottom edge. Screens 27, 28.
16. **Low, look: the garage mech reads hot magenta** for as long as you stay in the garage (pink panels bloom). No separate first-EQUIP flash showed at 33 fps. Screen 29.
17. **Unverified: E-hold and key autorepeat.** In the nested X server, holding E never finished a splice until X key autorepeat was off (it sends repeated press and release events). Check on a real Linux keyboard that a held E completes a splice.
18. **Dev build only:** the dev console passes typed keys to the game (each "t" typed cycled the camera view); `op next` and dev missions never advance the op, so a dev route needs `op next` after each mission.

## Known leftovers
- F2 text over INCLUDE LOGS: still there (item 5).
- Esc: title opens Settings; in a mission Esc pauses and resumes; Esc on the F2 form closes only the form; on the maps and the receipt Esc goes back (district to globe to garage, receipt to garage). Consistent as "back", no change seen.
- TO METR0NIKS: fixed. It is dimmed with "Open POWERS and equip your Netsight powers first" until both powers are fitted, then bright.
- First EQUIP magenta flash: not seen as a flash; see item 16.

## What worked
The First Light flow runs in order and reads well: MOVE with WASD chips, JUMP AND DASH, SHOOT, LAND THE HEAVY (a 0.8 s hold landed it), SPLICE THE BOX, the HUD revealing piece by piece, CHECK NETSIGHT, DESTROY n CAMERAS · n DRONES with six pips and correct singular and plural, the drone phase, SECURE THE AREA with called waves and red arcs, the x2 Alert clock after wave 2, and the auto extract to the receipt. The Chapel stop, the relay splice and its tick response, the Spooky J boss hint and the Juggernaut bar all show as designed.

## Not checked
Real combat difficulty past the training (synthetic aim), the Uplink hack itself, the extract after the boss and the district-complete screens (`op 2` jumps straight into op 2), co-op, Spanish, audio.
