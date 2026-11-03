# Hardlight lab: kr0's notes and presets

- `YYYY-MM-DD-notes.md`: written by the lab (F2 in the scene). One entry per note: time, scene time, tick, level, wave, the sliders that differ from default (with the default), the text, an optional screenshot in `shots/`.
- `presets/*.json`: slider presets saved from the panel (only the values that differ from `RulesProfile.Default`, plus waves on/off and the level). Load one to get back the same rules hash.
- Open the lab with the menu `Hardlight/Play Lab` (F3 panel, F2 note, F5 apply, F6 slow-mo, F7 spawn, F4 clear).

## What you can change
- Tune tab: every movement, weapon and enemy number the raid reads (Shift dash speed and time, Space jet, mech speed, gun, pile heavy, drone and walker numbers) plus the rules (ring and heavy timing, combo, armour, scrap, waves, level scaling). Apply (F5) restarts the raid with them.
- Spawn tab: drone or walker (elite for walkers), count, ahead of the mech (30 to 60 m) or at the aim point. F7 spawns, F4 clears.
- Presets hold both the rules and the movement numbers (only what differs from default).

## Not yet
- A few numbers are still fixed and only shown: gun range, pile heat and cone, drone wind-up, walker tell and charge time, elite numbers.
- Spawned or cleared enemies are not in the input log, so a raid with them cannot be replayed. Each note says how many were spawned.
- After a win or a loss, R restarts the raid; the lab puts your sliders, waves setting and level straight back.
