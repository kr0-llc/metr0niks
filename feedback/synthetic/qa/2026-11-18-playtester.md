# Playtester, release pass, 2026-11-18

Build: Editor on `Metr0niks-release-play` at 2cab12d4 (main + Juggernaut dread kit, Foundry slice 4 Convoy, Dao propaganda, cel look). Music off. Save sandboxed (`HlGame.SaveDirOverride` = scratch folder). Screenshots: `art/hardlight/playtest/2026-11-18-release/` (1920x1080 unless named 720). Headless runs: same folder, `runs/`. Hands-on was driven through `HlDev.Run`, the F9 autopilot (kr0 lifted the no-autopilot rule) and scripted `PilotInput`, so "feel" here is a careful observer's read, not a human's hands.

## Verdict

- **L1 too easy until the boss, L3 about right to hard, L5 hard (spiky).** Waves 1 to 4 are flat. All the danger sits in the wave-5 boss: wave 1 of First Light was cleared in about 10 s, and the autopilot reached the Uplink with 72 armour (06, 13). Then the L3 Juggernaut took 100 armour in about 35 s (19, 20).
- **Moving players cannot avoid everything, but they can avoid waves 1 to 4.** A kiter that never fires dies in 51 to 240 s (8 of 9 runs), and only to drone orbs: about 1 orb in 11 still lands through constant dashing. Nothing else landed a hit on it (it never leaves wave 1, so the later kinds were not tested against a pure kiter). Waves are easy because they are thin, not because a mover dodges them.

## Numbers (headless, seeds 4 to 6; QaRunner `kiter` and `ace`)

| Pass | Lvl | Extract | Survival s | End wave | Armour lost by source (sum of 3) | Dodgeable share | Perfect | BW spent | Longest quiet with enemies, s |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| kiter | 1 | 0/3 | 207, 159, 240 (timeout) | 1 | orb 259 | 1.0 | n/a | 0 | 73, 76, 146 |
| kiter | 3 | 0/3 | 175, 119, 200 | 1 | orb 276, near-drone 8, none 8 | 0.92 to 1.0 | n/a | 0 | 122, 66, 58 |
| kiter | 5 | 0/3 | 51, 117, 60 | 1 | orb 277 | 1.0 | n/a | 0 | 28, 66, 19 |
| ace | 1 | 1/3 | 468, 428, 415 | 5, 5, 5 | near-boss 160, orb 100, walker-ram 28, sniper-lock 16 | 0.35 to 0.68 | 0.50 to 0.54 | 100 to 235 | 48, 42, 32 |
| ace | 3 | 0/3 | 394, 324, 255 | 5, 5, 4 | walker-ram 128, orb 106, none 30, sniper-lock 23, near-boss 19 | 0.77 to 1.0 | 0.50 to 0.57 | 100 to 225 | 40, 45, 50 |
| ace | 5 | 0/3 | 389, 439, 82 | 5, 5, 2 | walker-ram 171, near-boss 110, sniper-lock 42, orb 37, near-walker 30 | 0.24 to 1.0 | 0.32 to 1.0 | 60 to 180 | 38, 70, 4 |

Kiter seed 4 L1: 165 orbs fired, 101 dashes, 15 hits. Ace: 0 Blackout casts in 8 of 9 runs (Trace only), 1 to 4 of 10 pods taken. Ticks, snipers and Bulwarks do almost no damage in any run.

## Top 10 findings

### Combat and difficulty

1. **High: the waves are a flat warm-up and the boss is a wall.** Seen in 06, 09, 13 and the ace table. In waves 1 to 4 there is no rising challenge (a gap in challenge escalation): the L1 autopilot ends wave 3 at 100 armour, and the longest quiet stretches with enemies alive run 30 to 70 s. Then wave 5 kills 8 of 9 ace runs. Fix: add pressure to waves 1 to 4 (knobs below), not to the boss. The dread kit already made the boss harder today. Files: `Sim/HlTune.cs`, `Sim/HlRoster.cs`, the wave tables.
2. **High: the Warden is called JUGGERNAUT.** Seen in 21 to 25. With `bosses warden` the boss bar, the banner and the beat ("DROP THE JUGGERNAUT") all name the wrong boss. The bar label is hard-wired at `Runtime/HlHud.cs:261` (`PlayerWords.Juggernaut`), and `HudText.DropBoss` (HlHud.cs:1125) does the same. This breaks the interpretable gate. The Warden's barrage rings are also thin orange dashed circles, many of them at the screen edges, with no label (24, 25): a weak tell. Fix: take the name from `Raid.Spec`/`Rules` (WARDEN), and give the barrage rings a filled, pulsing wind-up. Juicer for the rings.
3. **Medium: the camera ends up inside falling chunks at the moment of death** (20, frame 2). Pink building cubes fill the screen while armour hits 0: no mech, no boss, no tell. You die and cannot see why (a feedback failure at the worst moment). Fix: fade or cull chunk debris between the camera and the mech in the chase-camera occlusion pass (Runtime camera rig; juicer or tech-artist).
4. **Medium: `setup ... elites N` drops all the Elites on one point**, and they stack in the air (26: two Elites stand on the heads of others). The mass reads as a red wall, and you are dead in 10 s. This is a dev-tool flaw, but it hides how the Elites really play. Fix: spread them in a ring (`DevConsole.Setup.cs`, the spawn for `elites`).

### UI/UX

5. **High for content: op 2 (the Foundry Belt) and Convoy cannot be reached.** Seen in 16 and 17. The city map's big pink primary button reads **NOT BUILT YET**, and `op 2` refuses ("its route has a Strike step"). When I flipped Strike to built at runtime only, the Convoy step played an Uplink raid in the Undercity (`Raid.Spec` = Uplink Undercity): `HlRunner.Restart` never passes a `RaidSpec`. Slice 4 Convoy exists only in the sim, so session 3 of the brief could not be played. Fix: grey out the button (not pink). When Strike lands, have `HlGame.DropIn` and `HlRunner.Restart` build `OpFlow`'s `RaidSpec`. Files: `Runtime/Ui/CityMapScreen.cs`, `Runtime/HlRunner.cs`.
6. **Medium: the HUD cards cover the threat ahead.** In 14 the HOLD THE ZONE card (820x104) hides the walker straight ahead. In 07 a red walker sits under the WAVE 2/4 line. Both break "mech, reticle and nearest threat visible at once". Fix: make the beat card about 64 px tall and set it 40 px higher, or fade it to 40% while an enemy is in the top-centre band (`HlHud.cs`, the `ExtractHud` placement; `HlHud.BusyFor` already knows the bands).
7. **Medium: text overlaps in the garage.** In 02 and 02b an "Opens..." pill sits half hidden behind the "Nothing to buy yet" tip. "NEXT: FIRST LIGHT · ALERT 1" lies over the painted wall lettering, and the wall poster is cut to "ACK THE LANET". UPGRADE 35 shows as a live pink button at 0 scrap (03); it should say NEED 35 MORE. Fix: `Runtime/Ui/GarageScreen.cs` top-left stack (one line, or a tip that replaces the pill).
8. **Medium: the day look is pastel and clean, not a grimy city under the State.** Seen in 06, 07, 09 and 13. The day facades are flat pastel blue boxes, and the rooftop and the Uplink plaza are an empty pale plane (13). Every road carries black ink dashes that read as scribble noise, not litter. The Uplink is a cyan box, not a lit comms tower. Night (19, 26, 28 with `look night 1`) is far better: warm windows, pink neon, sodium pools, State red that reads. Fix: start raids at dusk (the night value curve from the start), add grime decals (stains, ration posters, trash piles) to the roofs and the plaza, cut the road strokes by about half, and give the Uplink a mast with ringed lights. Files: `Runtime/Dressing/LookProfile.cs`, the district dressing; tech-artist and art-director.
9. **Low: small text and crowded markers.** The OVERCLOCK chip's sub-line ("50% FIRE · 25% DMG · HEAT 1.5") is about 11 px at 1080 (07), under the 22 px rule. The pod labels at 720 ("OVERCLOCK 0.6", 26) are tiny. The Bandwidth key markers ▼2 ▼1 collide at costs 25 and 40 (every raid shot). The Netsight controls card says "1 2 CAST", which reads as "12 CAST" (11). The yellow zigzags on the Netsight map have no visible legend (11). Fix: `EffectChips`, `PlayerWords.MapControls` ("[1] [2] CAST"), the marker spacing in `HlHud`.
10. **Low: wording.** The city map says COPY RESUME CODE where every other screen says SAVE CODE (16). The First Light splash says LEVEL 1 OF 5 and not FIRST LIGHT (05). The receipt reads "Spans dropped ×0 ..... 6" (15). Dao's solo card says "CONTRACT · SHARED" (04). The Wrecking crew contract asks for "400 blocks" (21). Fix: `CityMapScreen.cs`, `DropSplash`, `ReportScreen.Receipt` (show the line only when `Spans > 0`, or call it "Rubble").

No Brownout wording anywhere: every screen says Blackout.

## Checklist (yes/no, screenshot)

- Mech, reticle and nearest threat visible at once: **no** in 07, 14, 20; yes in 19 and 28.
- Kinds readable at 10/40/80 m: walker and Juggernaut yes (19, 26); street enemies at 40 m are small dark figures at night (28); the Elite at 40 m in day is a grey blob (09).
- Posture: the Juggernaut and walkers look natural in the stills. Limb clipping not checked (stills only).
- Armour, heat, heavy, Bandwidth and affordable powers: yes. The cast list dims, and the TAB cap turns pink when a power is affordable (07, 08).
- Refused actions say why: heat yes ("Overheated: guns locked", "LOCKED 2.3 S", 19). Dash, jet and power refusals not captured.
- Netsight: powers, Bandwidth and the "n INSIDE" count are clear; a cast takes two inputs (Tab, 1) (11, 12). WASD pan and zoom not tested.
- Pods: yes (where, metres, "EXPIRE AT WAVE CLEAR (n ENEMIES LEFT)", 14, 19).
- Garage and briefing: a part says what it does and costs (02). Dao's card does not explain what the condition SCRAP STORM does (04).

## Best and worst moment

- **Best:** the Juggernaut at dusk (19). Red State hull, skull face, an orange core with WEAK POINT!, the bar with phase pips, the pink and cyan crew mech in front, neon signs behind. It reads in a quarter of a second.
- **Worst:** the same fight 6 s later (20, frame 2). The camera is buried in pink debris, armour drops to 0, and then the DESTROYED card appears with no read on what hit you.

## What to tune (suggested, not applied)

| Knob (file) | Now | Suggest | Why |
| --- | --- | --- | --- |
| `HlTune.DroneFireEvery` | 2.2 s | 1.7 s | Waves 1 and 2 are the quietest stretch; drones are the only thing that touches a mover |
| `HlTune.DroneShotSpeed` | 10 | 12 | The 0.45 s wind-up still tells; constant dashing keeps 89% of orbs off |
| `HlTune.WalkerSpeed` | 1.3 x SpeedK | 1.7 x SpeedK | No walker hit the kiter once; walker-ram is only 28 in 3 L1 ace runs |
| `HlTune.WalkerCooldown` / `WalkerTell` | 1.5 / 0.5 s | 1.1 / 0.45 s | More swings per approach; keeps a visible tell |
| `HlRoster.TickLatchRange` / `TickBlastDmg` | 3.2 / 6 | 4.0 / 10 | Ticks never appear as a damage source; they are noise, not threat |
| `HlRoster.SniperEvery` (L3+) | 4.0 s | 3.2 s | sniper-lock is 16 to 42 per 3 runs; the lock (`SniperLockAt` 0.5) stays fair |
| `HlRoster.BulwarkSpeed` | 1.1 x SpeedK | 1.4 x SpeedK | Bulwarks never land damage; they are a wall to walk round |
| Wave 1 to 2 counts (wave tables, `RulesProfile`) | 2 drones in L1 wave 1 | 3 drones + 1 walker | The first 30 s should ask for a dodge |
| Boss (`BossDmg` 38, `SmashDmg` 32) | today's dread kit | hold | Already the spike; tune the waves first, then re-measure |

## Go/no-go for itch

**No-go, narrowly.** Blockers: (a) the Warden named JUGGERNAUT, if the Warden switch ships on; otherwise none; (b) the city map's pink NOT BUILT YET button on op 2, the first thing a player sees after First Light; (c) the camera buried in debris at death (finding 3). With the switch off and (b) and (c) fixed, First Light alone is a **go**.
