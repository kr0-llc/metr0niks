# Canon sound effects (kr0 keep, 2026-11-20)

kr0 marked keep on these eleven on the Review Desk Listen tab, 2026-11-20 (`feedback/human/2026-11-20-review-desk-marks.md`, `review/marks.json` ids `aud-sfx-*`). Same convention as `art/audio/music/canon/`. Generated with Scenario (project Metr0nik), Mirelo SFX 2.0; table and Scenario asset ids in `art/drafts/hardlight-soundtrack-2026-11-02/README.md`.

Byte-identical copies sit in `unity/Assets/Hardlight/Resources/HlAudio/Sfx/`, but the game does not play them yet: `HlSynth` still synthesises every sound. Wiring a clip table into `HlAudio` (play the kept clip when one exists, fall back to the synth) is the open follow-up.

| File | Would play for (HlSynth.Sfx) |
| --- | --- |
| sfx-blackout.mp3 | BlackoutZap, BrownoutCast |
| sfx-boom.mp3 | Boom |
| sfx-clang.mp3 | Clang (Bulwark shield) |
| sfx-far-siren.mp3 | FarSiren |
| sfx-impact.mp3 | Impact |
| sfx-kill.mp3 | Kill, MechDown |
| sfx-land.mp3 | Land |
| sfx-minigun.mp3 | Minigun |
| sfx-pod-take.mp3 | PodTake |
| sfx-scuttler.mp3 | Scuttler pack (no Sfx yet) |
| sfx-wave-horn.mp3 | WaveHorn |

Second round, kr0 keep 2026-11-20 evening:

| File | Would play for |
| --- | --- |
| sfx-dash.mp3 | Dash, AirDash |
| sfx-drone-zap.mp3 | DroneZap |
| sfx-ui-confirm.mp3 | UiConfirm, UiClick |
| sfx-footstep.mp3 | Footsteps (from the Scenario bake-off, no Sfx yet) |
| sfx-laser.mp3 | Laser (from the Scenario bake-off, no Sfx yet) |
