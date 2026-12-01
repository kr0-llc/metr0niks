# SailOut: the Uplink run end to end

Plan, 2026-12-01 · kr0: "slowly make sailout uplink playable end to end. For that the map must work well and be cohesive. We will add mobs step by step. For now keep the drones. Leverage all their animations. Use a juicer to make it feel nice. Use the latest Hardlight Uplink rules for mobs and stuff too. After tuning end to end add vaults on the map."

Rules source: `design/gdd.md`, The Uplink raid (splice, stream, responses, guards, activate, zone, charge, extract), the roster table, riot drone stats, Pods. SailOut copies them in game metres with **riot drones as the only State unit** for now: every roster slot, stream pick and add that would be another unit is left out (never swapped for drones), and the boss is not in yet.

## Steps

| Step | Who | Files | Done when |
| --- | --- | --- | --- |
| 1. Map cohesion (M5 part 1) | level agent | `Editor/SoRebuild.cs`, the rebuild plan | Exactly 3 relays as the GDD places them (a slum roof one jet-jump up, the overpass/elevated street, the megablock row); terminal on the podium deck, the far side from the insertion; one walkable route insertion → relays → terminal with no dead ends, no floating or see-through pieces on it; seams between districts closed; edges read as endless city; render near 10 to 15 ms |
| 2. Uplink rules with drones | uplink agent | `Runtime/SoUplinkMission.cs`, `SoDrone.cs`, `SoDrones.cs`, `SoHud.cs` (objective strip, armour) | Splice (7 m, 4 m up or down, clear line, hold E 2.5 s, progress kept), locked terminal with segments, relay beams with distance, stream director (credits, picks, timing, alive cap, landing, opener) drones only, splice responses (drone part of each roster), relay guards, activate (hold E 2 s) stops the stream, zone grows to 55 m over 8 s, charge and its trickle (drones), extract prompt; every Orb_01 clip used (fly normal and combat, the transitions, hits by side, death); numbers from the GDD's riot drone |
| 3. Juice | juicer agent | drone and mission view code only | Hit flash, hit-stop, camera punch, death pop with debris, muzzle and impact flashes, splice and activate beats, zone ring, banners; audio off in tests |
| 4. Play end to end, tune | Claude, then kr0 | | A solo run from the drop to extract in about 6 to 10 minutes; numbers that change go in `design/prototypes/sailout.md` |
| 5. Vaults | later | | After kr0 says the run plays well |

Steps 1 and 2 run at the same time (no shared files); step 3 follows step 2.

## Small tasks (Opus plans, one Sonnet agent per task, kr0 2026-12-01)

Each task is one agent run, a few files, its own check. Claude reviews, commits and pushes after each. A task starts only when the one it depends on has landed.

**Map track** (`Editor/SoRebuild.cs` only)
- M-1. Three relays: `UplinkSpots` to exactly 3 (slum roof one jet-jump up, overpass, megablock row); each spot's walkable approach checked with Bell-E's controller. Rebuild the Uplink scene.
- M-2. The route: a controller walk from the insertion through the 3 relays to the terminal; fix each block on it (trim, ramp, clear a prop); report route and walk time.
- M-3. Seams: captures and probes along the route at each district join; fix gaps, walls across streets, floating or see-through pieces.
- M-4. Edges: close the horizon line between far towers; the city reads endless from every route pose.
- M-5. `SoRebuild.M5()` menu item, render time at 5 route poses (10 to 15 ms), then build the Mech garage once (`SoMechGarage.Build()`) and fix what breaks.

**Rules track** (`Runtime/SoUplinkMission.cs`, `SoDrone.cs`, `SoDrones.cs`, `SoHud.cs`)
- R-1. Splice and lock: 7 m and 4 m reach, clear line, hold E 2.5 s, progress kept; terminal locked with a segment per splice; relay beams with distance; E at a locked terminal names the relays left.
- R-2. Drone unit: the GDD riot drone's health, damage, fire timing, hover, keep-away, hold fire 4 s after landing, double speed past 40 m; every Orb_01 clip mapped (fly normal and combat with transitions, hits by side, death, idle, attack).
- R-3. Stream director, drones only: credits, the pick, group size, timing, alive cap, landing spot out of sight 35 to 60 m ahead, the opener.
- R-4. Splice responses and relay guards: the drone part of each response roster at 60 to 100 m toward the next goal, the stream hold, lift-offs; 1 guard drone per relay with its wake rules and response drones.
- R-5. Activate and charge: hold E 2 s, the stream stops, far units lift off, zone grows to 55 m over 8 s, charge with the drone trickle, then the 6 s extract and the Krew takeover.
- R-6. Console test commands and a scripted run from drop to extract (no autopilot play, just state steps) as the check.

**Feel track** (after R-2 and R-5; drone and mission view code)
- J-1. Drone juice: hit flash, hit-stop, camera punch, death pop with debris, muzzle and impact.
- J-2. Mission beats: splice and activate stingers, zone ring, banners, the takeover.

**Then**: Claude plays it end to end and tunes (T-1); kr0 plays; vaults (V-1 placement, V-2 doors and loot) after kr0 says it plays well.

## Round 2: vaults and kr0's playtest notes (2026-12-01)

kr0's F2 notes from the first playtest, as small tasks next to the vaults.

| Task | Files | What |
| --- | --- | --- |
| V-1 vault spots + start hologram | `Editor/SoRebuild.cs` | Four State vaults per the GDD (one each in the slums, avenue and megablock row 20 to 60 m off the route, one beside the Uplink area), each a kit door in a wall with two camera spots 12 to 24 m from the door and 8 to 12 m up with a clear line; `SoRebuild.VaultSpots()`. kr0: one of the demo's pink holograms, much smaller, at the start, outside a "cyberbr0" shop front |
| V-2 vault rules | new `Runtime/SoVault.cs`, a hook in `SoUplinkMission.cs` | Breach (10 m, 7 m up, clear line, hold E 2.5 s, progress kept), door glow within 40 m, cameras break in one hit, the price (a response squad: 2 riot drones per the GDD, walkers left out), the payout (a spray of scrap cubes as a visual, one pod: repair 70% or overdrive 30%), doors seal at activation |
| L-1 looks | `Runtime/SoToonProfile.cs`, `SoLookLab.cs`, `SoLook.cs`, new look files | kr0: too dark, textures not cartoony enough. 3 or 4 candidate looks with a time of day (night, neon dusk, golden hour, day: sun, ambient, sky tint, fog, post exposure), switchable in the Look Lab and the pause menu, and separate shader control for mobs and the player (their own profile groups). The skybox from Scenario waits on kr0 signing the Scenario connector in |
| J-3 Breaker juice | `Runtime/SoMoveFx.cs` (and its wiring) | kr0: jump and dash juice should match Hardlight's Breaker: port its jump, land, dash and air-dash feel (read only on Hardlight's view code) |
| D-1 enemy placer | new `Runtime/SoSpawner.cs`, console | kr0: place other enemies (Hardlight units or the asset packs' robots) where the camera looks; drones get their AI, others stand as targets for now |
| P-1 frame switcher | the mech rig | kr0: switch between FRAME's two frames and Hardlight's Breaker |
| P-2 pilot start | the mech rig, level | kr0: start as a simple humanoid mannequin walking out of a garage building to the open mech, hop in, the mech closes |

V-1, L-1 and J-3 run first (no shared files); then V-2 and D-1; then P-1 and P-2.

## Round 3: Bell-E's reticle and the rocket timing ring (kr0, 2026-12-01)

kr0: "a reticle for the Bell-E frame; an RMB rhythmic mechanic: hover a mob, click RMB and hold, a targeting indicator around the hovered mob, the ring closes and the user can release. A perfect release locks the missiles onto the mob as homing missiles; otherwise the salvo fires blindly with no lock. Well juiced."

Source of the rhythm: Hardlight's heavy-weapon timing ring (`design/gdd.md`, Heavy weapons and the timing ring): the ring reaches its target 1.0 s after the press; release grade Perfect 1.0 s ± 0.086, Good 1.0 s ± 0.31 outside Perfect, otherwise Miss (released before 0.69 s, or still held at 1.31 s, which fires on its own as a Miss). SailOut uses the same numbers.

| Task | Files | What |
| --- | --- | --- |
| B-1 reticle + lock mechanic | `Runtime/SoBellE.cs` (rocket path), new `Runtime/SoLock.cs`, `Runtime/SoDrone.cs`/`SoBellE.cs` SoTarget (a public Hover/Lock point only) | Bell-E's reticle (a proper one for the frame: centre pip, range ticks, cooldown arc, replacing the plain crosshair). Hover target = the mob (drone, placed enemy, vault camera) nearest the aim ray within a tolerance that grows with distance. Rocket mode RMB: press and hold with a hovered mob starts the lock ring on it (a ring around the mob that closes over 1.0 s); release grades Perfect / Good / Miss. Perfect: the salvo's rockets home onto that mob (turn rate cap, a lock-on tone), each with the Perfect damage bonus (x2 as in Hardlight, once per rocket group, capped). Good: salvo flies toward the mob's position at release without homing (no lock). Miss, or no mob hovered: today's blind salvo (half damage on a Miss grade). X still switches to artillery, which keeps its own behaviour. Cooldowns as now. |
| J-4 juice | new view files, `SoBellE.cs` OnGUI parts only | Lock ring with a bright target ring and a closing ring that glows as it nears the window, a Perfect flash window cue, the grade stamp (PERFECT / GOOD / MISS) at the release with a hit-stop tick, lock-on brackets that snap and lock on the mob with a rising tone hook (no-op), missile trails that bend to the target, a Perfect impact shockwave and camera punch, reduced-effects respected |

B-1 first, then J-4 (they share SoBellE.cs).

## Shared Editor

Same rules as `design/plans/2026-12-01-sailout-droids-drones-m3.md`: one Editor (this worktree's `unity/`); never Play, build scenes or Refresh while `isPlaying` (kr0 playtests); hold `flock /tmp/claude-1000/so-editor.lock` for every Play, scene build or Refresh sequence; leave `SailOutUplink.unity` open afterwards; audio off; no commits by agents.
