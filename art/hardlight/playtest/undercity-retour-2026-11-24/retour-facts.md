# Undercity re-tour 2026-11-24 (after the look pass), captures only

Compare with `../undercity-tour-2026-11-23/` (tour-facts.md there has the original station table). No game code changed.

- **Build:** origin/main `c35672f8` ("Remove a stray InitTestScene and restore ProjectSettings.asset from main"), branch `uclook-retour`. Not moved to a newer main during the tour.
- **How:** a temporary PlayMode harness (not committed) in batchmode with graphics (DISPLAY :1), Unity 6000.6.5f1, `-noaudio -hlnosave`. Scene `HardlightRaid`, `NewCampaign` + `DropIn` (the Undercity), waves off, enemies cleared each frame, god mode. For stations: `DevTeleport` the mech, set the chase camera yaw to the station's facing, mech aimed along that yaw, 100 settle frames, then the real `ChaseCamera` camera renders to a 1280x720 RenderTexture (4x MSAA), JPG q88. The camera is the game's default view: the in-game camera setting is TopDown (pitch 40 degrees down, about 21 m behind and 24 m up), as in the original tour. Free-camera sets (C, D) use the camera with the sim paused, FOV 60 (C5 62; D FOV was not in the original facts, 60 used).
- **Day** = `NightMode.Off`. **Night** = `NightMode.Fixed` 1.0 with `rain` on (the shipped look); night files carry an `N-` prefix, including C and D.
- Not shot (as briefed): sets E and F (collision truth). Original D poses came from tour-facts; D target points were not recorded, so aim points are my reading of the originals.

## Files and counts
| Set | Files | Count |
| --- | --- | --- |
| A day | `01-...` to `33-...` | 33 (30 tour stations + 31, 32, 33) |
| N night | `N-01-...` to `N-33-...` | 33 |
| C day / night | `C1`..`C5`, `N-C1`..`N-C5` | 5 + 5 |
| D night | `N-D1`..`N-D8`, `N-D7b` | 9 |
| H night (hologram sightline) | `N-H-01-x40` .. `N-H-06-x500`, and `...p` (flatter) | 6 + 6 |
| Sheets | `contact-A-day`, `contact-N-night`, `contact-C`, `contact-D`, `contact-H`, `sheet-before-after-1`, `-2` | 7 |

Logs: `run-day.log`, `run-night.log` (several runs appended; mech positions reached, camera positions, H data).

## Stations (mech at x, y, z, yaw; same as the original unless noted)
01 14,1,418 90 | 02 30,1,97 90 | 03 47,1,165 0 (walled lane) | 04 112,1,236 -26 | 05 140,1,205 90 | 06 64,1,330 0 | 07 221,1,311 0 | 08 243,31,394 90 | 09 236,1,418 200 | 10 65,23,263 180 (the sim lands the mech at y 25) | 11 98,1,262 250 | 12 293,25,259 270 | 13 270,1,311 180 | **14 moved to 230,1,258 90** | 15 244,1,250 0 | 16 313,1,336 0 | 17 337,15,440 180 | 18 350,1,250 0 (mech ends on the deck, y 15) | 19 450,1,180 0 | 20 420,1,100 180 | 21 450,1,155 270 | 22 420,1,228 270 | 23 478,1,300 90 (mech ends at y 15, on the podium wall lip) | 24 620,21,262 90 | 25 600,21,150 90 | 26 640,21,70 120 | 27 10,1,311 270 | 28 200,1,500 0 | 29 740,21,300 90 (mech ends at y 35) | 30 194,1,8 180.
New: 31 lane x120 at 127,1,150 yaw 0 | 32 lane x140 at 147,1,50 yaw 0 | 33 wide street (S7's station 02 street) at 60,1,97 yaw 90.

**Station 14 changed:** at (210, 1, 258) the mech now stands against a building wall; the sim lifts it up the wall (y 9 to 17) and the camera looks at a facade (no mech). Six x positions on the same street were tried; x 230 (a crossing on the same street) is used. Day and night, same x.
**Stations 18, 23, 29:** the mech is not at street level (deck, podium lip, rail strip at y 35). 18 and 23 were y 7 in the original draws table, now y 15. 29's mech sits low in frame behind a wall top.

## C and D
C1 to C4: 120 m up, 40 m outside each corner, looking at (384, 0, 256), FOV 60. C2 re-shot (SE corner, camera 808, 120, -40). C5: eye (2, 3, 205) looking east, FOV 62. D poses: D1 30,3.2,-1 | D2 100,53,48 | D3 120.5,17,-0.7 | D4 311,2.5,248 | D5 38,5,-3 | D6 296,12,374 | D7 413.5,12,214.5 | D7b 495,30,240 | D8 30,30,120 (aim points in the harness: D1 24,4,10; D2 66,40,30; D3 124.5,18.5,8.3; D4 320,8,264; D5 32,13.5,16; D6 313,14,388; D7 388,6,229; D7b 560,21,300; D8 70,4,165).

## H: hologram sightline (night, rain, mech faces east, camera at its default pitch of 40 degrees down)
The plaza hologram's mesh is at (672, 52, 262) in this build. Camera pitch angle was 40 for all default shots (36.9 at x330 where the lens is pulled in). Viewport y of the hologram centre (above 1 = above the top edge of the frame) and what the frames show:

| Frame | Hologram in frame? (viewport y) | Red wash or cue visible instead |
| --- | --- | --- |
| H-01 x40 | no (y 1.44) | faint red/pink wash on the street ahead and right of the mech |
| H-02 x150 | no (1.45) | faint pink-red glow on the asphalt in the aisle ahead; a red banner among the strings; the string lights fill the top |
| H-03 x250 | no (1.47) | weak red wash on the crossing, right of the mech |
| H-04 x330 | no (1.41) | faint red glow ahead; the deck pier fills the top |
| H-05 x430 | no (1.67) | only a very faint red tint; no clear cue |
| H-06 x500 | no (1.64) | yes, clearly: red cones and red wall lights of the State block at the top right, and a red wash on the ground right of the mech (these are the vault cameras and wall lights, not the hologram) |

Flatter option `H-0Np` (debug capture: the camera setting was switched from TopDown to Chase for these frames, pitch 25 degrees down, because TopDown clamps pitch at 40 and cannot go flatter; so the lens is also closer, about 18 m back and 14 to 17 m up, a different framing, not only a pitch change). Hologram viewport y at 25 degrees: 1.01, 0.98, 0.99, 0.99, 1.07, 1.12 for x 40 to 500. So at x 150, 250 and 330 the centre is right at the top edge; at 150 and 250 the frame is mostly walls and string lights across the top and I could not see the red cluster in it; at x 330 the deck underside covers the top. Honest answer: a flatter pitch brings the hologram to the top edge of the frame in about three of six positions but it is not clearly visible in any H-0Np frame, and the lens pulls in or the strings and the deck cover the top. The red ground wash is as faint as in the default row, except at 500 where both rows show the red cones.

## What looks wrong or unfinished (honest list)
- **Off-palette colours:** the red State hologram, red banners, red cones and "UNITY IS MANDATORY" panels read strongly in C2, C3, D7b and N-C5 (that is the State, intended red; the brief says pink and cyan belong only to the Krew signs). The magenta and cyan pieces in the frames are mostly the mech (pink) and the Krew tags and signs (N-03, N-09/N-11 street signs). N-02 has a red-pink neon strip at its left edge, and N-03 shows pink Krew-style signs on a wall. I did not find a clearly wrong pink or cyan on non-Krew objects, but at this size I cannot rule out small ones.
- **Missing-shader pink:** none seen on any contact sheet.
- **The podium (24, 25, N-24, N-25) is still a huge empty flat slab** of grey-blue (day) or dark (night); in day it is flatter and bluer than the original cream, which is a change but still empty. 26 metro and 29 edge-east are mostly walls.
- **Empty or thin streets:** 01 insertion street, 06 slum plaza, 04 market cut and the edge shots 27/28 still show wide empty asphalt around the mech (littered with dark decals and arrows, but no props). 20, 21, 19 (megablock row, freight yard, car park) are empty, wet-looking asphalt with scattered tiles and cracks.
- **Day is still dull:** the day frames are dark blue-grey and low contrast; the day look reads like a dim dusk. Night is much darker than the original night and the neon is carried by windows, but whole frames (N-01, N-06, N-24, N-25, N-20) are very dark with the mech nearly the only readable shape.
- **Station 14** had to move (see above): the original gate street position is now inside a wall. Mech and camera at 18, 23 and 29 sit on a deck, a podium lip and a rail strip, not in the street.
- **Strings and cable clutter:** the new string lights and cables cross the lens or the top third in 02, 05, 27, 28, 30, 31, 32 and H-02; they cover distant sight lines. Some wires are black bars across the mech's feet in 02, 27, 28.
- **Far distance:** C1 to C4 (day) show the ring of towers on a bare floor beyond the map edge as before; the hologram looms large close to C2 and C3 and a tower stands on the horizon in the middle of C3. C2 is now properly framed (it shows the SE podium, the hologram and the deck), but the near foreground is a huge grey deck edge.
- **D set:** D3 (the sign) does not show a neon sign; my aim point was a guess and the frame shows a plain tower face. D2 is mostly towers and sky. D5 (the skywalk joint) shows the shopfront and the skybridge as a dark box. Treat the D set as roughly comparable only.
- **Hologram sightline:** see H. From ground level the hologram is not in frame at any default shot.
- **Floating pieces:** I did not run the floating check. In the frames, the skybridge blocks in 03 and D5 look attached; 24 and N-24 show a small floating ring marker at the top (the Uplink marker), expected.
