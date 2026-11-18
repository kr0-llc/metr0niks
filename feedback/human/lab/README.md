# Hardlight lab: kr0's presets and notes

Two scenes. Menu `Hardlight/Play Lab` opens the **Lab** (an arena); `Hardlight/Play Showroom` opens the **Showroom**. **F10** in the Showroom goes to the Lab (in the Editor; a player build needs both scenes in its build list). The Lab key table and the possess controls are in `design/prototypes/hardlight.md` (Scenes).

## Lab (the arena)
- Opens into the Arena district: no waves, god on, combat running. **F3** sidebar, **F4** Arena / Tuning, **F5** start / stop combat, **F6** spawn the pick at the aim, **F7** clear, **P** possess or release, **F2** feedback. The bottom strip lists the keys that work right now.
- Arena mode: spawn any unit (Drone, Walker, Elite walker, Sniper, Tick, Bulwark, Juggernaut, Warden), refit the frame, possess an enemy.
- Tuning mode: every slider says LIVE (acts in the running raid at once) or restart (waits for the Restart button); changed sliders are orange, `r` resets one, the Find box filters. Presets save the changed sliders.

## Showroom (assets and animations, no raid)
- A plain stage in the game's ink look: flat floor with a faint grid and rings, one pedestal, an 8 m scale pole, a dark-grey backdrop.
- Left column (UI Toolkit): Assets and Animations lists, play, frame step, speed, scrub and turn bars, View buttons (Spin, Tripo, Pole, Grid), Note, Shot, Hide.
- Keys: Up/Down asset, Left/Right animation, Space play or hold, comma/period one frame, [ ] speed, drag to orbit, wheel to zoom, middle drag or WASD to pan, F refocus, R auto-rotate, T Tripo meshes, Tab hide the panel, F2 note, F12 screenshot, F10 the Lab.

## What lands here
- `presets/*.json`: slider presets saved from the Lab's Tuning mode. Each Save also appends a row to `tuning-runs/lab-presets.jsonl`, so it joins the sweep history.
- Notes no longer start here: the Lab's F2 is the game's feedback form and posts through the shared web intake (surface "lab", with the Lab's mode, preset, changed sliders, spawned units and puppet kind). With no address set it says where to set it (`HL_FEEDBACK_URL`, or the Address field) and offers a zip.
- `YYYY-MM-DD-notes.md` and `shots/`: the Showroom's F2 notes and screenshots, and older Lab notes.

## Not yet
- Possessing the Warden; the Juggernaut's grab-throw, block, quake and leap while possessed.
- A raid with spawned or cleared enemies is not in the input log, so it cannot be replayed.
