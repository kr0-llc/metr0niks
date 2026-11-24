# Undercity screencast, 2026-11-24

`undercity-2026-11-24.mp4`: 79 s, 1280 x 720, 30 fps, H.264 (crf 23), no audio, 33 MB. Built on origin/main 53738d4d (branch `uclook-cast`). FLAT look, the shipped default: night (auto in the Undercity) with rain.

## How it was captured
Temporary PlayMode harness in a batchmode Editor (Vulkan), not committed. Real raid scene, the real chase camera (`HlRunner` follows the mech; default Chase view), mech driven through `HlRunner.ScriptedInput` (move toward waypoints, jet hops, stuck recovery), enemies cleared every frame, dev God on, audio muted. `Time.captureFramerate = 30`, so every frame is a fixed 1/30 s step; each frame the camera rendered into a 4x MSAA 1280 x 720 texture and was written as JPG (q92), then `ffmpeg -framerate 30 -i f_%05d.jpg -c:v libx264 -pix_fmt yuv420p -crf 23 -movflags +faststart`. The first 20 frames after each cut are dropped so the camera has snapped.

## Segments (hard cuts, mech teleported with `DevTeleport`)
1. 0 to 20 s: insertion street, from (9, 415) east along z 418 to x about 160.
2. 20 to 41 s: market street, from (40, 205) east to about (185, 212).
3. 41 to 56 s: avenue, from (430, 262) east to (500, 262) (the hologram's red cone and the red wall light come into frame).
4. 56 to 70 s: a flat roof at (328, 235), 15 m up, with jet hops, the camera swinging round.
5. 70 to 79 s: the highest flat roof found in x 100..600, z 150..420, at (176, 254), 44 m up; the camera sweeps across the slum.

## Looked wrong or not done
- The big red hologram does not close the avenue in frame: the mech stops at x 500 and the chase camera looks along the street at a pitch that shows its red cone and wall lights, not the whole screen.
- The default chase camera sits high (about 45 degrees down), so the shop fronts and signs are small; overhead cables and lights cross the lens at times (about 30 s).
- Segment 4's roof is small; the mech jets off its edge near the end of the segment and lands on a neighbouring deck.
- No enemies, no HUD (camera rendered to a texture, no overlay UI).
- Walled lanes at x 40 are not on main and were skipped.
