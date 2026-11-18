# Hardlight UI S1 to S4: verifier captures (2026-11-16)

Linux development player built from `ui-redesign` at 6e987227 (the merge of origin/main into the UI branch), `bash tools/playtest/build.sh --only linux --dev`. Played in Xephyr at 1920 x 1080 (and 1920 x 1200 for the co-op boss check), Vulkan on the RTX 3090, audio muted, saves and prefs in temp folders (`-hlsavedir`, `XDG_CONFIG_HOME`), input through XTest, captures with ffmpeg x11grab. Dev console (backquote) for level, seed, god, freeze, wave, killall, tp and timescale. Co-op is a LAN host (driven) plus an autopilot guest on 127.0.0.1, both on this PC. No IP addresses are on screen in any capture.

The mouse look does not survive XTest pointer warps in Xephyr: after any mouse motion the chase camera pitches far down. Frames with a steep top-down view (boss 24 to 28, co-op 29 and 31) come from that, not from the game's default camera.

| File | What it shows |
| --- | --- |
| 01-title-coldstart-poster | First title after a cold launch: the garage poster, and it stays a still (two frames 6 s apart are identical). See finding F3 |
| 02, 03-title-loop-a/b | Second visit to the title (garage, BACK): the garage loop plays (frames differ) |
| 04-title-rooftop-coldstart-poster | `hl.titleLoop` 1: the rooftop poster on a cold launch, also still |
| 05-splash | Drop splash: LEVEL 1 OF 5, UNDERPASS, contract and condition stickers (the condition is mid-slide), job line |
| 06 to 08-garage-parts/powers/nextraid | Garage tabs PARTS · SPOOKY J, POWERS · DZ33 (holo), NEXT RAID · DAO, on the live bay. 06 shows finding F2 |
| 09, 10-garage-plate-parts/powers | `hl.garageBackdrop` 1: the canon garage-bay plate behind the same tabs |
| 11 to 13-hud, hud-combat, hud-tip | Raid HUD: vitals with bars, Bandwidth, the cast list (1 BLACKOUT 40, 2 DECOY 25, R TRACE 20), condition chip, scrap, pod arrows; 13 has the first tip card |
| 14, 15-hud-uplink-beat/ready | The beat card: GET TO THE UPLINK with distance; UPLINK READY · EXTRACT › ENTER with its timer |
| 16, 17-netsight, netsight-legend | Netsight map (Tab), then the legend on L |
| 18-pause | Pause: PAUSED, contract card, SAVE CODE, controls |
| 19, 20-settings, settings-display | Settings GAME page and the DISPLAY page (VSync, render scale, diagnostics) |
| 21 to 23-bug-form/typed/saved | Report a bug end to end: the form, text typed (36/500), SAVE: "Saved. Send this zip to kr0." with the path. The zip held description.txt, system.txt, settings.json, Player.log and screenshot.png; the folder open went to a stub (no file manager opened) |
| 24-boss-solo | Solo boss phase after the uplink: JUGGERNAUT bar docked at the top, beat under it (PAUSED · NOBODY IN THE ZONE) |
| 25-boss-solo-charged | UPLINK CHARGED · DROP THE JUGGERNAUT |
| 26, 27-boss-solo-column/close | The Juggernaut's head-to-core column in the top band: the bar moves to a low band, as designed |
| 28-boss-solo-podlabel | A world pod label (REPAIR) drawn over the beat line; see finding F5 |
| 29-boss-coop-1080 | Co-op at 1920 x 1080, partner card up, boss column off screen: the bar sits at the old home (top about 222 px), clear of the partner card (R2-M1 fixed) |
| 30-boss-coop-1080-column | Same raid, boss in the top band: bar low, as designed |
| 31-boss-coop-1200 | Co-op at 1920 x 1200: the bar at the old home, clear of the partner card |
| 32-boss-coop-1200-column | 1920 x 1200 with the boss in the top band: bar low |
| 33, 34-report-receipt(-0.2s) | The EXTRACTED receipt (extracted with numpad Enter): KREW GARAGE · UNDER THE VIADUCT, Kills, Contract FAILED, the dev-raid line, Left on the floor, BANKED with the gear, BACK TO THE GARAGE and SAVE CODE |
| 35, 36-report-destroyed(-stamp-in) | MECH DESTROYED card: LOST, KEPT, YOU REACHED, NEW CLIMB; 36 is the frame before the stamp lands |
| 37-garage-after-enter-0.4s | Finding F1: 0.4 s after one press of the main Enter key on UPLINK READY the game is already back in the garage; the receipt never showed |

## Findings

- **F1 (blocker for the receipt).** One press of the main Enter key on UPLINK READY extracts and also presses BACK TO THE GARAGE on the receipt, so the receipt is skipped (37, reproduced twice; a 2.5 s hold does the same). Numpad Enter extracts and the receipt stays (33). `HlInput` latches Extract on Enter and the report's default button takes the same press as Submit. The same wiring exists on main (`DefaultButton` for Report, Enter on Extract), so the bug may predate S4, but S4's receipt is what it hides.
- **F2.** Garage PARTS cards clip their text at 1920 x 1080: the first letter of the name (Minigun, Shotgun, Rail rifle) and the right end of FITTED and the price (44, 192) are cut by the card edge (06, 09). The Minigun and Shotgun cards have no thumbnail (hatched blank); the Rail rifle has one.
- **F3.** On a cold launch the title loop does not play: the poster stays (01, 04; the garage and rooftop clips both). After BACK from the garage the loop plays (02, 03). Most likely `TitleBackdrop.PrepareTimeout` (2 s) runs out during the first seconds of the player, and the fallback never retries.
- **F4.** The bug report's saved path box touches the top of the GAME and BACK buttons (23).
- **F5 (low).** World pod labels (REPAIR, OVERCLOCK) draw over the boss bar and its beat line (28) and under the Netsight legend (17). One pod arrow reads "12136 M" in the boss arena (24).
- The title's logo wash is a hard-edged dark rectangle (01 to 04), visible against the poster.
- **F6.** The receipt was already complete (every line printed, BANKED at its final 150, no feed-in offset) in the first frame grabbed after the numpad-Enter extract (34, roughly 0.3 to 0.5 s after the key). The juicer's note has the paper feeding for 0.4 s and the total settling at about 1.9 s, so the print and count-up were either skipped or much faster than planned here. Worth a look by game-feel on a screen recording.

## Pass 2: walkthrough video (2026-11-17)

Linux development player rebuilt from `ui-redesign` at 7a812c27 (`bash tools/playtest/build.sh --only linux --dev`, build id 2026-11-17.7a812c27, 0 errors). Played in Xephyr at 1920 x 1080 with `-force-vulkan -popupwindow`, saves in temp folders (`-hlsavedir`), prefs in a temp `XDG_CONFIG_HOME`, input through XTest, music off. Sound is the effects only, recorded from a PipeWire null sink (the player's stream was moved onto it; nothing played on the desk speakers after the first seconds of the first launch). Solo only, so no IP addresses are on screen.

Two sessions are cut together. Session 2 (starter build) gives the title, garage, fight, Netsight, pause, Uplink READY, receipt and the death. Session 1 (dev `loadout tank`) gives the Repair pod and the Uplink approach, hack, INCOMING and Juggernaut beat, because its chase camera was level there; in session 2 the camera had pitched to top-down. Dev tools were used only to skip dead time: `scrap 300` before the garage, `god on` for the first raid, `bandwidth 100` before the casts, `wave 4` / `clear queue` / `killall` and `timescale 3` to reach the Uplink, `tp pod`, `freeze on` while waiting for the charge, `armor 25` before the second drop. The fighting is the F9 autopilot. Console frames are cut out. None of these mark a solo raid as a dev raid: both receipts bank normally.

| File | What |
| --- | --- |
| pass2-walkthrough.mp4 | 3:25, H.264 1920 x 1080 CRF 26, AAC, 76 MB |
| pass2-walkthrough-720.mp4 | Same, 1280 x 720, 36 MB |
| pass2-01-title-loop-coldstart | Title on a cold launch: the garage loop is playing (frames 4 s apart differ) |
| pass2-02-garage-parts | PARTS after buying the Shotgun: names, FITTED and prices sit inside the cards |
| pass2-03-garage-powers | POWERS holo after UPGRADE: Blackout Mk II · 34 |
| pass2-04-netsight-legend-cast | Netsight with the legend open, Decoy and Blackout cast at the mech (Bandwidth 100 to 41) |
| pass2-05-uplink-incoming | INCOMING · 6 after the hack, zone dome growing, comms "Upl1nk is ours" |
| pass2-06-uplink-juggernaut-charge-beat | JUGGERNAUT bar with UPLINK CHARGING 4% · HOLD THE ZONE under it |
| pass2-07-uplink-ready | UPLINK READY · EXTRACT › ENTER (and an empty COMMS card, N5) |
| pass2-08-receipt-banked | EXTRACTED receipt after one tap of Enter: BANKED 56, PAID |
| pass2-09-mech-destroyed | MECH DESTROYED card after the second drop |
| pass2-10-garage-sky-after-raid | Finding N1: the garage after a raid, showing only sky |

### Chapters

| Time | Chapter |
| --- | --- |
| 0:00 | Cold launch: title poster, then the garage loop; the save-code card |
| 0:11 | Garage: PARTS, buy the Shotgun (44) and fit it; POWERS holo, UPGRADE Blackout to Mk II; NEXT RAID card; SAVE CODE (COPIED); DROP IN |
| 0:49 | Drop splash: LEVEL 1 OF 5, UNDERPASS, Bring it down, Scrap storm |
| 0:54 | Fight (wave 1) |
| 1:08 | Netsight (Tab), legend on L, cast Decoy (2) then Blackout (1) |
| 1:37 | Repair pods landing, then "Armour repaired +34" (session 1) |
| 1:45 | Pause, Settings (music OFF), DISPLAY page, back to the raid |
| 2:00 | GET TO THE UPLINK · 270 M (session 1) |
| 2:13 | HOLD E · HACK IT at the terminal |
| 2:16 | INCOMING countdown, zone growing |
| 2:23 | JUGGERNAUT lands (name card) |
| 2:26 | Boss bar with the charge beat under it: UPLINK CHARGING n% · HOLD THE ZONE |
| 2:33 | Juggernaut down; HOLD THE ZONE · n% |
| 2:40 | UPLINK READY · EXTRACT › ENTER (session 2) |
| 2:42 | One tap of main Enter: extract, "Left on the floor", receipt feeds in, BANKED settles at 56, PAID |
| 2:52 | A fresh Enter: back to the garage (277 scrap) |
| 2:57 | Second drop: splash |
| 3:06 | Fighting without god at 25 armour |
| 3:18 | Mech destroyed, then the MECH DESTROYED card (LOST, KEPT, YOU REACHED LEVEL 2 · WAVE 1, NEW CLIMB) |

### F1 repro (main Enter on UPLINK READY)

- **Single quick tap: PASS.** Session 2, tap 1.4 s after UPLINK READY showed. The raid extracted on the tap, the receipt fed in about 1.5 s later and stayed up, untouched, for 17 s. A fresh Enter then went to the garage. It is in the video at 2:40 to 2:55.
- **2.5 s hold: PASS.** Session 1, third raid. Enter went down 0.4 s after UPLINK READY and was held 2.5 s. The receipt was up at release and still up 3.5 s later (BANKED counting 54 to 92). A fresh Enter then went to the garage. Not in the video (scratch recording only).

### Pass 1 findings rechecked

- F1: fixed (above).
- F2: the PARTS text no longer clips at 1920 x 1080. The Minigun and Shotgun cards still have no thumbnail.
- F3: fixed. The title loop plays on a cold launch, in all three launches that reached the title.
- F5: still there. Pod arrows and REPAIR labels draw over the beat card (HOLD THE ZONE / PAUSED · NOBODY IN THE ZONE), and pod labels overlap each other.
- F6: fixed. The receipt prints in, then BANKED counts up and PAID stamps (2:44 to 2:47).

### New findings

- **N1.** After one raid the garage showed only sky (pass2-10): the bay camera looked straight up. In that raid the chase camera had ended pitched straight up (autopilot plus dev input). The next garage visit looked right. The garage view seems to inherit the raid camera's pitch.
- **N2.** After the boss lands (night), a camera pitched up at the zenith gives an all-black screen (mean luma about 1.5 of 255), with only the HUD visible. `look night off` brings the day sky back, so this is the night sky colour, not a render failure. It still reads as a broken screen.
- **N3.** One native crash at startup in five launches: SIGSEGV in UnityPlayer and mono, right after "resizing window to 1920 x 1080" (Xephyr, Vulkan). The relaunch was fine.
- **N4 (dev only).** The dev console's Enter also presses the screen's default button. On the title it hit NEW CLIMB (the "climb is lost" confirm), once in the garage it hit DROP IN, and on the receipt it hit BACK TO THE GARAGE. It is the same family as F1.
- **N5.** At UPLINK READY the COMMS card shows with no text (pass2-07).
- **N6.** The "n PODS LOST" text stays on screen behind the receipt.
- **N7.** In Netsight, "WAVE 2 IN 1: 3 DRONES 1 WALKER" draws on top of "WAVE 1 CLEARED".
- **N8.** The Shotgun has no garage mesh: it shows as a pink box on the arm (pass2-02). Its description line is clipped by the top edge of the stats panel.
- **N9.** The Juggernaut died within about 10 to 15 s at level 1 in both Uplink runs (autopilot, tank build and starter build). The boss beat may be too short to read. This is for game-feel.
- **N10.** The heat label "LOCKED 1.0 S" runs into the heat bar.
- **N11.** If nobody presses Enter, UPLINK READY's 6 s run-out extracts on its own (session 1, first raid). Check this is intended.
- The title wordmark's pink 0 has no slash yet (kr0's slashed-zero rule of 2026-11-17).

## Pass 3: the S4 fixes (2026-11-17)

Linux development player rebuilt from `ui-redesign` at 2a74710e (`bash tools/playtest/build.sh --only linux --dev`, build id 2026-11-17.2a74710e, 0 errors; the four Settings/ProjectSettings files the build touches were restored). Same rig as pass 2: Xephyr at 1920 x 1080, `-force-vulkan -popupwindow`, a fresh temp save (`-hlsavedir`), temp prefs, XTest input. Sound is the effects only: the player's stream went to a PipeWire null sink (`hlrec`), checked with `wpctl` right after launch and again at the end (linked only to `hlrec`, never to the desk outputs). The title has no music track and music was turned OFF in Settings before any clip used here was recorded. One session, no startup crash this time (1 launch). Invert Y was turned on mid-session, because under Xephyr every XTest pointer move adds up to a downward pitch (pass 1); with it on, the same artefact pitches the camera up. Dev tools only to skip dead time: `god on`, `clear queue`, `killall`, `look night on/auto`, `freeze`, `tp pod`, `timescale 3` (back to 1 before the zone filled), F9 autopilot to the Uplink, `armor 5` and `spawn walker 3` for the death. The captions in the video name each chapter; the dev console frames show a blank panel (see P3-1).

| File | What |
| --- | --- |
| pass3-fixes.mp4 | 1:30, H.264 1280 x 720 CRF 28, AAC, 10.9 MB, faststart |
| pass3-01-title-slashed-zero | Title: METR0NIKS with the slashed pink 0 |
| pass3-02-garage-after-raid | The garage straight after the extract: front pose on the bay |
| pass3-03-garage-parts-shotgun | PARTS with the Shotgun selected: two bores with thin pink rings on the arm, the description and stats inside the panel |
| pass3-04-night-pitched-up | Night, the chase camera at its highest pitch: indigo sky |
| pass3-05-netsight-wave-cleared | Netsight: WAVE 3 CLEARED alone |
| pass3-06-netsight-wave-in | Netsight 1 s later: WAVE 4 IN 0: 4 DRONES, 2 WALKERS (AN ELITE) alone |
| pass3-07-receipt-banked | EXTRACTED receipt: KREW GARAGE, BANKED 56 with the cyan BANKED stamp, nothing behind it |
| pass3-08-mech-destroyed | MECH DESTROYED stamped in ink black |

### Chapters

| Time | Chapter |
| --- | --- |
| 0:00 | Title (music off), the logo held 4 s; the dev console opens, `scrap 520` + Enter: the title stays, CONTINUE · LEVEL 2 is not pressed |
| 0:11 | Night (`look night on`), the camera swept up: indigo sky behind the mech |
| 0:22 | Netsight open, `clear queue`: WAVE 3 CLEARED, then WAVE 4 IN on its own line, then ELITE WALKER INBOUND |
| 0:34 | HOLD THE ZONE 85 to 99%, the autopilot extracts at 100%, "Left on the floor: 35", the receipt feeds in, BANKED counts to 56, the BANKED stamp lands |
| 0:48 | One Enter on the receipt: back to the garage after the raid, front pose |
| 0:56 | Garage: the dev console's `scrap 500` + Enter (DROP IN not pressed), Minigun then Shotgun on the arm with its description |
| 1:13 | Second drop: the splash (LEVEL 2 OF 5, FREIGHT YARD) |
| 1:18 | Armour 5 against three walkers: destroyed, then the MECH DESTROYED card |

### The fixes

- **N1, garage after a raid: PASS.** The raid ended with the chase camera pitched to its top limit (looking up into the sky, the first frames of the 0:34 chapter), the same condition as pass 2's sky-only garage. The garage came up in the front pose on the bay (0:48, pass3-02) and stayed there through the console and the part changes. One raid tested, not a sweep.
- **N2, night sky pitched up: PASS with a caveat.** At the chase camera's highest pitch (`ChaseCamera.PitchLo` -35 degrees, the most the player can look up) the sky is indigo, not black. Mean RGB of the top band (y 0 to 120, x 600 to 1500, 1920 x 1080): 43, 47, 86 (luma 49) in pass3-04, and 45, 49, 86 / 53, 64, 96 (luma 51 / 64) in two other frames. In the sky band under it (y 140 to 400): 37, 37, 87 to 48, 57, 94. Pass 2 measured a mean luma of about 1.5. The sky does not darken toward the top of the frame. Caveat: -35 degrees with this lens puts the top edge of the frame at roughly 60 to 65 degrees up, not the zenith. Pass 2's black zenith frame came from an odd camera state (autopilot plus dev input) that I could not reproduce with normal input, so a true straight-up view was not measured.
- **N4, dev console Enter: PASS** on the title (0:00) and the garage (0:56, and once more before the first drop): the command ran (HLDEV log), no button got pressed. Not tested on the receipt.
- **N6, "n pods lost" behind the receipt: PASS.** Nothing is drawn behind the receipt (pass3-07). The raid had pods out (PODS 8, "expire at wave clear") before the extract.
- **N7, WAVE CLEARED vs WAVE IN: PASS** twice (waves 2 to 3 and 3 to 4). Side effect for game-feel: the strip now waits for the toast, so the WAVE n IN countdown is seen only at IN 1 and IN 0 (about 1 s) before the Elite line.
- **N8, Shotgun: PASS.** Two dark bores with thin pink rings, no pink box; the description sits inside the stats panel (pass3-03). The Minigun and Shotgun cards still have the hatched fallback (known, no art).
- **Slashed zero: PASS** on the title wordmark (an ink bar and a pink bar across the pink 0; pass3-01). The garage's KR0 wall sign shows a thin bar too.
- **Receipt words: PASS.** KREW GARAGE under EXTRACTED, the cyan BANKED stamp (no PAID).
- **MECH DESTROYED in ink black: PASS** (pass3-08).
- **N3 startup crash:** not seen in 1 launch (no evidence either way).

### New findings

- **P3-1 (dev only, predates S4).** On Linux the dev console draws no text: `DevHost` asks the OS for Consolas or Courier New (`Font.CreateDynamicFontFromOSFont`), neither is installed, the player log says "Unable to load font face for [Consolas]" and "Can't Generate Mesh, No Font Asset has been assigned". The panel is blank cream: the command line, the output and the title are invisible. Commands still run. Present since 0eb7fef1.
- **P3-2 (dev only, N4 family).** Keys typed into the console still reach Netsight: typing `clear queue` with Netsight open toggled the legend (the L). Enter is held now, letters are not.
- **P3-3.** UPLINK READY was not seen: with the autopilot on (F9), the extract fired the moment the zone reached 100%. Not a bug, but the 6 s run-out (N11) was not re-checked.
- F5 still there: pod arrows and the "Overheated" tip sit over the GET TO THE UPLINK beat card; a pod arrow read 5103 M at a pod 14 m away.
- The receipt has a tall empty space between the last line and BANKED when there are only three lines (pass3-07).
