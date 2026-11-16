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
