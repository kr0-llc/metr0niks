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

## Shared Editor

Same rules as `design/plans/2026-12-01-sailout-droids-drones-m3.md`: one Editor (this worktree's `unity/`); never Play, build scenes or Refresh while `isPlaying` (kr0 playtests); hold `flock /tmp/claude-1000/so-editor.lock` for every Play, scene build or Refresh sequence; leave `SailOutUplink.unity` open afterwards; audio off; no commits by agents.
