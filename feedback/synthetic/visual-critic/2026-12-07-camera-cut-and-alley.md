# Camera cut and dead-end alley, 2026-12-07

Build: dev Linux player of main (Xephyr :83, Vulkan, sound muted by a pactl loop), read-only on code. Captures in `2026-12-07-camera-cut-and-alley/`. No Editor was opened, so there were no renderer-level raycasts. Causes below come from capture plus the shader and camera code. Confidence is marked on each.

## 1. Camera inside a building hides the mech

Pose: First Light, tutorial beat 5 (SPLICE THE BOX), mech at about x114 z216. The QA b5b HUD (VAULT 59 M, box 92 M) matches that spot exactly, not the tut-box mark (126,124), which is 92 m away. Repro: `-hldev "tutorial on 5"`, console `tutorial beat 5`, `tp 114 216`, press T to the low chase view, then turn the mouse yaw until a facade fills the screen (about +800 px from the street view). Not pixel-identical to b5b; same state.

| id | class | sev | what the capture shows | cause | smallest fix |
| --- | --- | --- | --- | --- | --- |
| C1 | other (see-through cut) | major | 1-pane-over-mech.jpg: a bright lit window pane stays solid over the mech while the wall around it dithers. 0-qa-b5b.jpg: only the panes and an uncut wall draw. | `unity/Assets/Hardlight/Shaders/HlInkLit.shader` line 251: `if (_SeeThrough > 0.5 && !streetFace && !paneKeeps) HlClipColour(...)`. A fragment that is a lit kit window pane (`paneKeeps`) skips the cone, so every lit pane on a facade stays in front of the mech. The `look ucwindim` switch (`_HlKitNearDim`) would cut panes only above the mech chest and is off by default. | Cut panes too once they are inside the cone: change line 251 so panes clip when `HlOcclusion(ws) > 0.5` (keep the "never stipple a pane" rule only outside the cone), or default `UcWinDim` on. |
| C2 | other (cone geometry) | major | 2-wall-veil-over-mech.jpg: the mech sits under a wall veil that is mostly solid. | `HlCone` (`HlInk.hlsl`): focus is the chest at feet + 5.5 m (`Runtime/Feel/HlLook.cs` line 641) and radius `SeeRadius` 6.5, `SeeStop` 4.5, all tuned for the 8 m mech. Now the mech is 4 m, so the cone centre is 1.5 m above its head. The cone stops 4.5 m short of that point and ramps out over 3 m (`smoothstep(stop, stop-3, t)`), so the facade the mech stands against (within about 7 m of the focus along the ray) is never cut. `SeeKeep` 0.18 leaves an 18 % dither ghost at full fade. Fragments under feet + 1.8 m (`FloorGuard`) never cut, so ground-floor shopfronts stay. | `HlLook.cs` lines 99 and 641: focus to feet + 2.5, `SeeStop` to about 1.5, `SeeKeep` to about 0.1. |
| C3 | other | minor | Lens depth: `ChaseCamera.FadeKeep` 13 m lets the lens stand in or behind a wall. With C1 and C2 it is why the mech vanishes. | `ChaseCamera.cs` line 418. | Leave it. Fix C1 and C2 first. |

Not the cause: ad boards and neon cards. HlNeon includes HlInk and dithers (0-set captures show them veiled). `Hardlight/Card` (`HlCard.shader`) does not include HlInk, so card standees and graffiti never cut. They are not window cards and were not seen between lens and mech here. Lens behind two buildings: not confirmed. Undercity 03 and 16: 03 is a neon box (HlNeon, cone applies, covers a third of the mech anyway); 16 is a roof slab cutaway with the same C2 stop-short and floor-guard limits. I did not re-probe those.

## 2. Dead-end alley on the Uplink route (Undercity)

Evidence: `undercity.json` footprints rasterised at y = 1 with the compose script's own rule (`6-megablocks-raster.jpg` zoom), and the player.

- The megablocks relay is at (450, 300) on band 4's north-south street `x 440..460, z 0..512`. The street runs 284 m north from the relay to the district edge and ends against a facade at about z 16 (3-street-x450-north-end-z30.jpg, 4-street-x450-north-end-z22.jpg). 284 m is almost exactly what 28 s at about 10 m/s covers, so this is the most likely route QA walked. It is a 20 m street, not a lane. The "roll-up gate" is ordinary shutter dressing on that closing facade. This match is by distance and layout, not by a capture of the gate itself (confidence: medium).
- No ground-level exit: the street's side yards (x 388..440 and 460..515) close on the facades. The route to the terminal (672, 262) leaves the street eastward at z 87, 195, 301 or 408 (the E-W streets), not northward.
- Likely taken: yes. From the relay the Uplink marker points east-northeast and is top-clamped when the camera faces north. The straight line to it runs through the megablock facades, and the only long straight run toward the top of the screen is this street.
- Other real dead ends in the map (lanes to the district edge): x 60, 140, 236 for z 8..87 (north edge); x 112, 238 for z 428..504 (south edge). Lane (222, 321, 14x87) is blocked at z 385..402. `LANE_PICK` in `tools/maps/undercity_compose.py` already notes that the x 238 lane was dropped for pacing.

Smallest fix, either:
1. Route cue: a State directional sign at the relay street's north junction (z 301 and z 195) pointing east, or a barricade or hazard-striped gate prop across x 440..460 near z 280 so the street reads as closed. Ads and signs list in `ext.ads` of `Resources/Maps/undercity.json` (11 wayfinding signs exist; none at x 440).
2. Open the north end: leave a 20 m gap in the facade at z 8..16 into the band-4 yard, or give the street an east exit between z 87 and 195 (yard x 460..515, z 107..195 plaza).

## Patterns

- Every lit kit window pane ignores the see-through cone (HlInkLit line 251). One change clears C1 for all kit facades.
- The cone values (`SeeRadius`, `SeeStop`, focus height) are from the 8 m mech and are now about 2x too high and too far for the 4 m mech (C2).

## Process note

Typing into the dev console drops the first character when the console was just closed, and typed letters leak into the game (Netsight toggles). Leave 3 s between commands.
