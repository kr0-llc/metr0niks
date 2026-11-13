# Hardlight UI capture set, 2026-11-13

Every UI screen of the current Hardlight build, for the UI redesign review.

- **Build:** Linux development player, `bash tools/playtest/build.sh --only linux --dev`, from origin/main `695a1f1e` (built in a fresh worktree, no local changes).
- **Resolution:** 1920x1080, JPG quality about 85 (ffmpeg `-qscale:v 3`).
- **How it ran:** music off (the in-game Music slider at 0, and the audio sent nowhere with `PULSE_SERVER`). The save and prefs went to a temp `XDG_CONFIG_HOME`, so kr0's save was never read or written. 01 and 15 were taken in a borderless window on the desktop. Everything else ran in a nested 1920x1080 X server (Xephyr), driven with XTest key and mouse events. 07 to 11, 13 and 22 used software GL (llvmpipe); the rest used `-force-vulkan` on the GPU. The look is the same on both.
- **Dev tools used:** the backquote console (`god on`, `bandwidth 100`, `spawn`, `boss`, `tp`, `cam chase`, `clear queue`, `killall`, `armor 1`), two scratch scenarios passed with `-hlscenario` (level 1 wave 5, and level 3 wave 4 wiped so the uplink lights), and the game's own F9 autopilot. The console was always closed before a capture.

| # | Screen | How I got there |
| --- | --- | --- |
| 01 | Title, first launch ("No campaign yet") | Fresh save |
| 02 | Title with a code in the Resume from code box | Garage › Replay a seed › Copy resume code, then Esc to title and Paste |
| 03 | Garage, Arm R tab, fitted Minigun | New campaign |
| 04 | Garage, part selected that I can't afford (Shotgun, "Need 44 more", heat bar preview) | Clicked Shotgun |
| 05 | Garage, Netsight hand panel (Blackout, Decoy, Supply locked, Trace) | Netsight hand button |
| 06 | Mission briefing, level 1 | Drop in |
| 07 | Raid start HUD: armour, heat, heavy, wave counter, condition tag, pod arrow, Trace card, Netsight pip, Overclock pod marker | Deploy |
| 08 | Combat HUD: firing, heat rising, drones and walkers, enemy orbs, pod markers | `god on`, `spawn walker 2`, `spawn drone 3`, held LMB |
| 09 | Heavy charge ring around the reticle | `atb full`, held RMB |
| 10 | Netsight map open, 100 Bandwidth, legend, hand row | `bandwidth 100`, Tab |
| 11 | Netsight Blackout cast at the cursor (splash, "Blackout" label, timer on the map) | Pressed 1 in Netsight |
| 12 | Uplink terminal: "HOLD E · ACTIVATE UPLINK" banner and hold ring filling | Level 3 scenario; found the uplink with three `tp` readings of its distance, stood at it, held E |
| 13 | Tip card in the raid ("RMB: hold, let go on the ring") | Shows by itself early in a raid |
| 14 | Pause: Resume, Settings, Abandon raid, tips toggles, contract card with progress, level card, controls card | Esc in the raid |
| 15 | Settings from the title (Music off) | Title › Settings, Music slider to 0 |
| 16 | Boss wave: boss health bar, weak point, boss tip card, combo x2 | Uplink activated (wave 5), then `boss` |
| 17 | Extract charge: "CHARGING 88% · 1/1 IN ZONE" with the zone dome | Level 1 wave 5 scenario, autopilot held the zone |
| 18 | Report: Extracted, level 1, bank 39 | Charge reached 100% |
| 19 | Report: Mech destroyed ("Climb lost: 4 to 1") | New raid, `god off; armor 1`, enemies dropped next to the mech |
| 20 | Garage after a raid (bank 39, level 2 contract "Wrecking crew") | Back to the garage from 18 |
| 21 | Garage, Replay a seed panel (seed, twist, Copy resume code) | Replay a seed button |
| 22 | Heavy released off the ring: MISS, "Retracting" | Let go of RMB early |
| 23 | Settings opened from pause, during a raid | Pause › Settings |
| 24 | Overclock effects row under the HUD (timer bar, "Heat x1.5") | `tp pod` onto an Overclock pod |
| 25 | Title with a campaign: Continue · level 1, banked scrap | Esc from the garage |
| 26 | Co-op menu: Host a raid, join box, LAN row | Title › Co-op |
| 27 | Co-op lobby as LAN host: room code LAN, pilot cards, raid level, Ready, Garage, Start, Leave | Host on LAN. **The line of IP addresses is blurred on purpose** (it showed this PC's addresses) |
| 28 | Zone paused: "PAUSED · NOBODY IN THE ZONE" | Autopilot stepped out of the zone |
| 29 | Uplink approach banner: "UPLINK · 342 M" | Wave 4 wiped by the scenario |
| 30 | Comms card ("Uplink is ours…") and "Elite walker inbound" | Right after the uplink lit wave 5 |
| 31 | Zone charge with a salvage crate message, STILL · DRAINS x2 tag, combo x3 | Boss wave fight in the zone |

## What I could not reach, and why

- **Co-op as host online (room code) and co-op guest:** Host a raid needs the online relay, so I stayed on LAN. Joining needs a second player.
- **Extract choice / Overtime prompt:** both extracts I ran went straight from a full charge to the report. I saw no choose screen.
- **Death moment inside the raid:** the report replaced the raid within about 2 s of the mech going down, between my frames.
- **F-key overlays:** F9 shows only the "AUTOPILOT (F9 to take over)" tag, visible bottom left in 16, 17, 28 and 31. I did not capture F8 reduced effects.
- **Pods expiring timer close-up:** pod tags show in 07, 08 and 17 ("POD 1 — expire at wave clear"). I skipped the `pods-expiring` scenario.

## Things I noticed while capturing (for the review, not fixes)

- Settings, both from the title (15) and from pause (23), is a plain IMGUI panel that doesn't match the ink style. In the raid it draws on top of the armour, heat and heavy bars.
- The co-op lobby prints every local address of the PC in one long line (27).
- On the level 3 extracted report, the "Salvage: Rail rifle" highlight ran over the Taken / Perfect column headers. I saw it but lost that frame. It shows a little in 18 too.
- Dev build only: typing into the IMGUI text fields with synthetic keys (the dev console and the resume field) threw `ArgumentOutOfRangeException` in `TextEditor.DeleteSelection`, and the console field put typed characters in reverse order. None of the captures show it.
- Under software GL (llvmpipe) the 3D world went black after about 15 s of raid while the HUD kept drawing. Under Vulkan on the GPU it never happened, so I believe it is the capture setup, not the game. No capture here shows it.
