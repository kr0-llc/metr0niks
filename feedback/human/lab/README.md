# Hardlight lab: kr0's notes and presets

Two scenes. Menu `Hardlight/Play Lab` opens the **Showroom**; `Hardlight/Play Combat Sandbox` opens the raid with sliders and spawning. **F10** switches between them (in the Editor; a player build needs both scenes in its build list).

## Showroom (assets and animations, no raid)
- A plain stage in the game's ink look: flat floor with a faint grid and rings, one pedestal, an 8 m scale pole (a tick a metre), a dark-grey backdrop.
- Left column (about 26% of the width, UI Toolkit): the Assets list and the Animations list are both on screen, then play, frame step, speed buttons, scrub and turn bars, View buttons (Spin, Tripo, Pole, Grid), and Note, Shot, Sandbox, Hide. Assets: the assembled Breaker, riot drone, police walker, Elite walker, and every Tripo mesh part, each with its source files, triangles, vertices and size in metres. A held pose is marked exact or approximate (the Breaker gait runs on its own clock).
- Keys: Up/Down asset, Left/Right animation, Space play or hold, comma/period one frame, [ ] speed, drag to orbit, wheel to zoom, middle drag or WASD to pan, F refocus, R auto-rotate (off at start), T Tripo meshes (assembled rigs only), Tab hide the panel, F2 note, F12 screenshot, F10 combat sandbox (an unsaved note is kept as a draft and F10 asks twice).
- A note records the asset (and its file), the animation and clip time, speed, camera yaw, pitch and zoom, and an optional screenshot (`shots/`).
- Not there: wireframe view.

## Combat sandbox (the raid)
- F3 panel, F2 note, F5 apply (restarts the raid), F6 slow-mo, F7 spawn, F4 clear.
- Tune tab: every movement, weapon and enemy number the raid reads (Shift dash, Space jet, mech speed, gun, pile heavy, drone and walker numbers) plus the rules (ring and heavy timing, combo, armour, scrap, waves, level scaling). Apply restarts the raid with them.
- Spawn tab: drone or walker (elite for walkers), count, ahead of the mech (30 to 60 m) or at the aim point.
- Presets hold both the rules and the movement numbers (only what differs from default).

## Files here
- `YYYY-MM-DD-notes.md`: one file a day, written by either scene.
- `presets/*.json`: slider presets from the Lab's Tuning mode. Saving one also appends a row to `tuning-runs/lab-presets.jsonl`, so it joins the sweep history. In Tuning mode each slider says LIVE (acts in the running raid at once) or restart (waits for the Restart button); changed sliders are orange, `r` resets one, the Find box filters.
- `shots/`: screenshots.

## Not yet
- A few numbers are still fixed and only shown in the sandbox: gun range, pile heat and cone, drone wind-up, walker tell and charge time, elite numbers.
- Spawned or cleared enemies are not in the input log, so a raid with them cannot be replayed. Each sandbox note says how many were spawned.
- After a win or a loss in the sandbox, R restarts the raid; the lab puts your sliders, waves setting and level straight back.
