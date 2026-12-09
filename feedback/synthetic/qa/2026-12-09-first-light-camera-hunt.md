# First Light camera hunt, 2026-12-09

Build: dev Linux player of main (f53a67dfc fix on top of 13bab1cef), Xephyr :81, `-hlport 7781`, fresh save, NEW CAMPAIGN. Note: the first attempt hit the LookProfile static-init crash (fixed in f53a67dfc); this run is the real one.
Played with a scripted XTest pilot (mouse relative motion, W/A/S/D, jets). Dev aids used and said so: `god on`, `tutorial beat 5` (skipped training), nothing else. No libcams/tp/killall/win. Proof captures: `2026-12-09-first-light-camera-hunt/` (12 JPEGs).

## Verdict
The cameras are NOT hard to find. All four are shown with world markers + distance from the first frame of the hunt, on the radar, and on the M map with their sweep cone, and the briefing says "Check Netsight for the State's cameras". The agent's trouble was reaching them: a 306 x 234 m walled block, mech body-blocked by patrol walkers, drones and (after cam 2) snipers, and the pilot sticking on roof ledges. A QA bot that "does not explore" is partly right: nothing forces exploring, but nothing hides the cameras either.

## Timeline (raid clock; hunt began about 00:36 when vision closed)
- Training skipped to the box at 00:00-00:27 (beat 5, spliced). 00:27 objective SWITCH ON NETSIGHT; Tab 00:32 (Dz33 "Use Trace"); R Trace 00:34 (Dz33 "Don't hog the bandwidth"; Trace lit all four but NONE is on screen from the street and the grid view shows only a pink sliver at the screen edge). 00:39 hunt live (objective DESTROY THE CAMERAS, 4 pips, "POD INBOUND").
- M map at 00:45, zoomed out: four red camera icons with distances 77 E, 94 N, 103 W, 140 SW (03). Exit map 00:55: all four have world markers/edge arrows (04).

| Camera | Spotted | How | Broken | Shots / aim lock |
|---|---|---|---|---|
| 1 east, first 77 m | 0 s (marker + red beam seen at 36 m at 01:06) | world marker, beam cone, map | 01:26 (50 s after hunt start) | 2 bursts (1.2 s missed, 1.5 s killed it); the pink aim diamond on the lens needed a +55 px nudge, lock felt helpful (05) |
| 2 west gate, ~20 m street | 0 s on map; lens + cone seen 07:33 | marker + sweeping beam (07) | 07:45 (7 min after start), broken by stray minigun fire at an adjacent drone; Spooky J "Watch out for snipers!" fired | about 1 burst |
| 3 north (94 m, then 23 m south of the north wall) | 0 s (map 05:14 shows it 23 m below the wall with its beam) (10) | map, marker | NOT broken | walked past it twice; marker kept flipping side |
| 4 west/south-west (46-63 m alley, then 123/90 m) | 0 s | markers, map zoom (08) | NOT broken | shots into the alley hit roofs/water tank, not the lens |

Game ended for me at 11:55 raid clock (11 min into the hunt) when the player window closed on its own (clean shutdown in `player.log`, no exception; likely a key leaked from the console, not judged a game bug). Cap of 15 min was therefore not reached: 2 of 4 broken, 2 found-but-unreached.

## What stopped progress
1. Patrol walkers body-block and shove the mech even with god on; a walker standing in a street gap pinned me for ~2 min (r0-r6 frames identical for 40 s) (09). Needed dash + jet sideways to get out. No readable "you are stuck" cue.
2. Snipers drop when two cameras are left (about 4 m after cam 2) and aim at the pilot from the roofs; their red lasers and the walker red zones fill the screen (11, 12).
3. Roof edges and tall buildings: W into a wall/ledge does nothing; the 46 m "north" camera sat behind building mass, shots hit roofs.
4. Camera yaw by mouse feels coarse (about 15 px per step swings 10 to 90 degrees depending on pitch); aiming at a 2.5 m lock radius on a camera 20-50 m up needs fine adjustment.

## Findings
UI/UX
1. (Low) Trace result is invisible on the grid screen: 4 cameras lit but none inside the frame at 00:34; the only cue is the Dz33 line. Show them as edge arrows during Trace (02).
2. (Medium) Markers pinned to the screen edge flip sides as the mech turns and the number jumps (distance to a different camera?), so "follow the arrow" loses the player; add a numeric id/colour per camera and a bearing arrow on the radar (04, 07).
3. (Medium) The map is the best tool, but it opens flat north-up at default zoom with the cameras at the edge; zoom-out is two wheel clicks away and unannounced. Open the hunt's first M at full-block zoom (03).
4. (Low) Pink aim-diamond line to the lens is the aim-lock cue but is easy to read as a drone marker; label it.
Combat/difficulty
5. (High) Patrol walkers + body-block pin the pilot more than they hurt; a human also gets stuck in alleys (09). Let walkers yield, or give the mech a dash-out prompt when pinned for 3 s.
6. (Medium) Snipers arrive when two cameras are left, exactly when the pilot is far from cover; with god on I could ignore them, without it the last two cameras are the hardest (11).
7. (Low) Cameras 6-12 m up behind rooftops can be unshootable from the street; check lines of sight in `firstlight.json` camera landmarks.

## Fixes (not applied, file guesses)
- Trace arrows: view code for Netsight trace / `HlHud` markers (`Runtime/`), plus `Sim` camera trace list already exists.
- Map default zoom: Netsight map view camera, search `NetsightMap` in `Runtime/`.
- Walker shove: walker steering/avoidance in `Sim/` walker AI (`PatrolWalker` beats), and pilot push-out.
- Camera placement/LoS: `unity/Assets/Hardlight/Resources/Maps/firstlight.json` landmark `fl-camera-*`.

## Go/no-go
Not an itch blocker. The camera hunt is readable; the friction is navigation. Re-test the pinned-mech case by hand (no scripted bot) before a push.
