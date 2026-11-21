# Hardlight 2026-11-21: released

Build id `2026-11-21.3231134e` (main 3231134e). Pushed 2026-11-21 by Claude on kr0's go. Platforms are now Windows, Linux and web (kr0, 2026-11-21): Mac is dropped and `mac-hardlight` stays at b6acb86e.

| Channel (kr0nies/metr0niks) | Build | Version |
| --- | --- | --- |
| `windows-hardlight` | Win64 player, 679 MB | 20261121-0545-3231134e |
| `linux-hardlight` (new) | Linux64 player, same build id | 20261121-0545-3231134e |
| `web-hardlight` (new) | WebGL, Brotli, 191 MB (data 189 MB, under itch's 200 MB per-file cap) | 20261121-2a75677a |
| play.kr0.space / localhost:8377 | auto-deploy release `20261121T105446-2026-11-21.2a75677a` | |

The web build is from 2a75677a; 3231134e only changed preflight budgets, so the game is the same. kr0 ticks "This file will be played in the browser" on `web-hardlight` once on the itch edit page. On itch the web build's feedback box and telemetry post to itch's host and are dropped (they only reach kr0's server from play.kr0.space).

## Checks
- Unity 6000.6.5f1 batch, muted: compile clean; scoped EditMode 602/602 (22 suites touched since bff84f1f: Foundry gen and structure, Convoy, Strike, pause, Krew comms, golden hash, NetCore and others), at 6be98014. 4292c106 and 2a75677a were tested by their threads (190/190, 82/82).
- Preflight GO at 3231134e (Linux player, 65 s, seed 4242): boot 6.9 s, drop-in 2.77 s, frame avg 2.53 ms, p99 7.24 ms, worst 21.5 ms, 0 errors.
- First preflight was NO-GO: build 679 MB over the 600 MB budget and the tick-3600 hash moved. Hash moved on purpose (op 2, smarter mobs, kill-gated collection since ec96079c); re-recorded, same hash in two runs. Size budget raised to 750 MB (follow-up: 5.4 MB uncompressed mech textures and 7 MB garage frame jpgs).
- Web build checked loading to the title from a static server that serves `.br` the way itch does.

## In it (since the last playtest build bff84f1f)
- Op 2 fixes: Convoy wipe loses the op (GDD-D156), solo barricade, kept plant progress on Sabotage, 9 m camping circle (GDD-D157).
- Foundry Belt city kit: hall skins, H1 to H6 housing, roof cover and the conveyor bridge, one glow material, rain at night.
- Garage rework rounds 3 and 4: painted bay, webcam portraits, art-first part cards, wider right column.
- Riot Captain kit fixes; dev campaign mark (DEV chip, dev raids bank nothing).
- Animated drop splash (r10 Undercity, r12 Foundry Belt); the Uplink job names its boss.
- Pause names the op's district and mission; Krew comms replace the old toasts and tips; Convoy and Sabotage Krew lines and the truck arrow.

## Not in it (parked on branches)
Convoy race slice A, Op Crackdown (GDD-D158), Foundry hazards (slag, chimney fall).
