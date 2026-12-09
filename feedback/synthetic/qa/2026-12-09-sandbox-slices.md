# Sandbox slices 1-4 and 6, 2026-12-09: player PASS, Editor pass PASS after a one-line freeze fix

Tree: main ce3e4b15d (Sandbox slices 1-4 and 6 plus the player-build fix f53a67dfc); the freeze fix is pushed on top of 5850cd9e8 (slice 7 and the M1-M7 fix pass landed meanwhile, untested here; neither touches items 1 and 2). QA worktree `~/Developer/Metr0niks-sandbox-qa`, packs linked.
Player: dev Linux build (`tools/playtest/build.sh --only linux --dev`), Xephyr 1280x720, `-force-vulkan`, fresh `-hlsavedir`.
Editor: 6000.6.5f1 in Xephyr 2560x1440, Game view fixed at 1920x1080 at 1x, Metr0niks > Sandbox, hands-on by XTest clicks and keys, state read by `script eval`.
Screenshots: `art/hardlight/playtest/2026-12-09-sandbox-slices/`.

## Broken (first)

1. **Combat was not frozen on any map load (fixed in this commit).** The chips said COMBAT FROZEN and `combatOn` was false, but `raid.Dev.Freeze` was false: walkers spawned on the Open Arena walked 10 m in 4 s, and First Light's and Foundry's Walk lost their "enemies asleep". Cause: `DevHost.Update` (`Hardlight/Dev/DevHost.cs:42`) calls `DevConsole.ApplySession()` on every new raid, which sets `raid.Dev = Session.Flags` after `SandboxApp.Adopt` set Freeze. God survived because `SandboxApp.Update` writes it every frame; Freeze did not. Only the Review tab hid the bug (its `SetCombat(false)` writes Freeze directly). Fix: `SandboxApp.Update` also writes `raid.Dev.Freeze = !combatOn` every frame. Verified after the fix: Open Arena, First Light and Foundry 2 load with `Dev.Freeze True`; spawned walkers hold still; F5 starts them; 0 console errors. Proof after: `12-foundry2-start-state-fixed.jpg`.
2. **Panel content is wider than the panel, so labels are drawn off-screen (all tabs).** Long one-line labels (Play's "Loaded: ... (< > in the top bar step through the maps)", the free-camera check text, Look's header, Tune's file path) widen the scroll view past its 580 px, so the panel has a horizontal scrollbar and full-width buttons centre their text out of view. Worst on Play: the three Run control buttons (Start combat, Freeze, Watch) render **blank**, the "Go Playtest" button next to Restart and the Alert "+" are off-screen (`01-play-blank-run-control.jpg`). Also clipped: the Tools tab label ("Too"), Tune's "Save" button ("Sa" / "S"), the profile row's Load / Compare / Export / Delete ("Loac ompar xpor"), Look's "r" reset per tunable, top-bar title "Walk (no enemie". Fix direction: word-wrapped label styles plus `GUILayout.MaxWidth(panelWidth)` (or `ExpandWidth(false)`) inside the scroll view; not a one-liner, so not applied.

## Per check

| Check | Result |
| --- | --- |
| Player build smoke (raid ~30 s) | PASS. Title, intro, garage, `op 1` Splash raid; moved, jumped, shot for ~32 s, objectives ticked (JUMP done). 0 exceptions in 530 log lines; no TypeInitializationException, persistentDataPath, LookProfile or DevConsole errors. `tune profile nosuch` gives a clean error, `tune profile none` works. Warnings only: droid kit missing in this worktree (build env), URP DoF/Panini shaders stripped (old). `00-player-smoke-raid.jpg` |
| Top bar at 1920x1080 | Renders; chips right (INSPECT, COMBAT FROZEN, GOD, SOUND OFF, WORLD FROZEN). Overlaps the HUD's alert/timer panel top right, and with the panel hidden it slides left over the scrap counter. Title truncates on longer map/mission names |
| Start state on 3 maps | FAIL before the fix (item 1), PASS after: Open Arena, First Light, Foundry, Foundry 2, Undercity (Walk and Liberation) all show Inspect, god on, combat frozen, world not frozen, chase camera |
| Play tab | Map list, mission list with greyed reasons, Walk-only line on arenas: good. Run control blank (item 2) |
| Spawn tab | Good: unit grid, count, 30 m ahead / at aim, clear, possess text. `02-spawn.jpg` |
| Review: Juggernaut and Walker | PASS. Both stand on the pedestal 25 m ahead under the raid's look; Rubble hurl (3.00 s) and the Walker clip (2.00 s) play; Pause holds (2.78 -> 2.78), Step advances (2.85), the scrub bar jumps (0.64). `04-review-juggernaut.jpg`, `05-review-walker.jpg` |
| Look: switch and tunable | PASS. Ink and Flat Kit: Bold switch live ("this raid only, Settings untouched"); dragging flatshadow changes the ground shading live and marks the row. `06-look-tunables.jpg`, `07-look-ink.jpg` |
| Tune: save and load | PASS. MechSpeed 8 -> 12.816 shows in the diff; Save writes `qa-1209.json` (only the changed knob, build, protocol 151, rules hash); Reset all -> 0 changed; Load pushes 12.816 back, LIVE. Test profile deleted afterwards. `08-tune-numbers-loaded.jpg`, `09-tune-profiles-saved.jpg` |
| F4 free cam | PASS. Camera 12.0 m behind, 8.0 m above the mech, looking at it; strip shows the fly keys. `10-f4-freecam.jpg` |
| Kitbash round trip | PASS. Tools > Kitbash Preview, F6 > Back to Sandbox returns to Undercity > Liberation > Alert 1. `11-kitbash-back-panel.jpg` |
| IMGUI errors | None: 0 console errors over the whole session |

## Usability, next slice

- Review opens with a ~20-line raw look-state dump (`look night auto decals on ...`) before the unit buttons: put it behind a fold or one line. `03-review-intro-wall.jpg`
- Review's clip list is a nested scroll box one row high: show the clips as a plain list.
- The panel keeps one scroll offset for every tab: Look opened mid-list after Review was scrolled. Reset or remember per tab.
- Tune's sub-tab buttons change width between Numbers and Profiles, and the profile list moves up and down with the diff, so buttons jump under the mouse.
- Tune's slider column covers the Objectives card and the minimap; values are not rounded (`12.81` / `6` wraps).
- Look's tunable rows show no number, and the group column wraps ("Worl / d").
- The HUD reticle and aim line stay on during Review and the free cam, drawn over the specimen.
- "Walk (no enemies)" on Foundry shows 5 sleeping enemies; "Walk (enemies asleep)" says what happens.
- The status line keeps the last tab's message (Look showed "Review: Walker on a pedestal ...").
- Scratch profiles live in the Editor's shared `~/.config/unity3d/DefaultCompany/unity/sandbox/`, so every worktree's Editor sees every other's profiles.
