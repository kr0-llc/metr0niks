# SailOut Uplink: QA playthrough (U-4), 2026-12-02

Video: `/tmp/claude-1000/qa-run/sailout-uplink-qa.mp4` (3:41, 1280x720, H.264 yuv420p, 20 fps, 74 MB); sheet `/tmp/claude-1000/qa-run/sheet.jpg`; timeline `/tmp/claude-1000/qa-run/qa-log.txt`.
Made by `Metr0niks/SailOut/QA Playthrough Video` (`unity/Assets/SailOut/Editor/SoQaRun.cs`). Plan: `design/plans/2026-12-02-sailout-uplink-boss-breaker-hud.md` U-4.

How it was played: a scripted pilot on the real input seams, not teleports. It steers the chase camera and walks with WASD relative to it, fires Bell-E's saw and the RMB rocket lock ring (Perfect and Good releases), holds E, does the slum roof jump with the jet, and dashes away from the boss's tells. Walks with no enemy in sight are time-lapsed 3x. Fights, holds and the boss play at 1x. God mode (console `god`) came on by itself when armour fell under 35% (1:28). The final run needed no nudges or warps.
Run: drop, relay 1 (slum roof) 0:09, vault 1 cracked 0:27 (squad, 10 scrap, Overclock pod), Overdrive droid 0:31, relay 2 (overpass) 1:31, relay 3 1:51 to 2:07, hack 2:13, Juggernaut lands 2:21, F5 to the Breaker 2:27, boss down 2:35, zone 100% 3:31, extract 3:37, receipt 3:38. In-game time 4:29.8, 41 drones downed, armour 104/300, scrap 10. Releases: 18 Perfect, 11 Good, 0 Miss; 1 pile-bunker Perfect. No console errors.

## Bugs and issues

1. **The Juggernaut dies in 12 to 27 s (balance, high).** In the final video it lands at 2:21 and dies at 2:35. Its 450 hp at tuning 1 does not survive two Perfect rocket salvos: one Perfect salvo plus the stagger took it from 450 to 284 in 3.7 s (2:21 to 2:25). The Breaker then finished it with one pile-bunker Perfect. The other runs took 27 s and 12 s. It died at 14 to 30% zone charge, so the GDD's "hold at 100% while it lives" never came into play. Its kit barely got to show: one charge, one smash, one block, one bash.
2. **The hold after the boss is long and empty (pacing).** From 2:35 to 3:31 (76 s of game time) the job is to stand in the zone while a stream of up to 4 drones trickles in. There is no new threat, and the hold is the dullest part of the video.
3. **The chase camera goes inside the Juggernaut (camera).** When the boss stands behind the mech, the camera ends up inside the boss's mesh and fills the screen (seen in an earlier run during the Breaker close fight). The cause: `SoChaseCam` skips colliders that belong to a `SoTarget` when it checks for blockers, and the boss is a `SoTarget`.
4. **World labels overlap (HUD).** "RELAY", "UPLINK · LOCKED" and "PLAZA" stack on the same spot, and their distances merge into one number (it reads like "4528 M"). Visible 0:00 to 0:20 and again near 1:40 to 2:00.
5. **The drop is not shown (flow).** Control is live 0.2 s after Play: phase Waiting becomes Relays at once and no pilot walk-out plays in SailOutUplink. The video starts on the street.
6. **Hard spots for walking (level).**
   - Overpass ramp foot near (155,-1,63): the pilot snagged there and needed a jump (1:26).
   - Droid plinth at (25,1,35): a route only exists to within 7 m of it, and in one run the mech stuck at (18,0.2,35).
   - Walking off the slum roof drops the mech onto a ledge at y 4.2, not the street.
   These are worth a visual-critic or level check.
7. **Ricochet burst (log, low).** A single ricochet block fired 14 bolt beats in 3 s in one run. Check that this matches the RicochetSpray and cap the design intends.

## Fun and readability

- **Reads well:** the HUD (armour, ROCKETS/HEAT, objective strip, radar, scrap counter); the PERFECT and GOOD stamps; the JUGGERNAUT banner; the boss's red telegraph cones; the GOD tag; the EXTRACT ▸ ENTER countdown; the receipt. The rocket lock ring on drones feels good: 29 releases, no Misses once you learn the 1.0 s.
- **Plaza:** the terminal on the plaza floor and the zone ring read clearly. The boss marker lands 19 to 23 m out, in view. The square is wide and flat, which suits the fight. Big pink geometry fills the top of the frame at the extract.
- **Walks:** the 465 m leg from the vault to the overpass relay takes about 70 s of game time with drones on the way, the longest stretch with no objective change. Relay 3 to the terminal is short and good.
- **Bell-E against the boss:** her Perfect salvos out-damage everything else, so the boss fight is over before the Breaker matters. The F5 swap itself is seamless.
