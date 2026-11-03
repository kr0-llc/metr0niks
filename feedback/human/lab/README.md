# Hardlight lab: kr0's notes and presets

Two scenes. Menu `Hardlight/Play Lab` opens the **Showroom**; `Hardlight/Play Combat Sandbox` opens the raid with sliders and spawning. **F10** switches between them (in the Editor; a player build needs both scenes in its build list).

## Showroom (assets and animations, no raid)
- A plain stage in the game's ink look: flat floor with a faint grid and rings, one pedestal, an 8 m scale pole (a tick a metre), a dark-grey backdrop.
- Left column: Assets (the assembled Breaker, riot drone, police walker, Elite walker, and every Tripo mesh part: torso, legs, thigh, shin, arms, minigun housing, barrels, walker body and leg, rubble pile), each with its source file, triangles, vertices and size in metres. Animations (named states from the game's own numbers), View, Notes.
- Keys: Up/Down asset, Left/Right animation, Space play or hold, comma/period one frame, [ ] speed, drag to orbit, wheel to zoom, middle drag or WASD to pan, F refocus, R auto-rotate, T Tripo meshes on/off, Tab hide the panel, H help, F2 note, F12 screenshot, F10 combat sandbox.
- A note records the asset (and its file), the animation and clip time, speed, camera yaw, pitch and zoom, and an optional screenshot (`shots/`).
- Not there: wireframe view.

## Combat sandbox (the raid)
- F3 panel, F2 note, F5 apply (restarts the raid), F6 slow-mo, F7 spawn, F4 clear.
- Tune tab: every movement, weapon and enemy number the raid reads (Shift dash, Space jet, mech speed, gun, pile heavy, drone and walker numbers) plus the rules (ring and heavy timing, combo, armour, scrap, waves, level scaling). Apply restarts the raid with them.
- Spawn tab: drone or walker (elite for walkers), count, ahead of the mech (30 to 60 m) or at the aim point.
- Presets hold both the rules and the movement numbers (only what differs from default).

## Files here
- `YYYY-MM-DD-notes.md`: one file a day, written by either scene.
- `presets/*.json`: slider presets from the sandbox panel.
- `shots/`: screenshots.

## Not yet
- A few numbers are still fixed and only shown in the sandbox: gun range, pile heat and cone, drone wind-up, walker tell and charge time, elite numbers.
- Spawned or cleared enemies are not in the input log, so a raid with them cannot be replayed. Each sandbox note says how many were spawned.
- After a win or a loss in the sandbox, R restarts the raid; the lab puts your sliders, waves setting and level straight back.
