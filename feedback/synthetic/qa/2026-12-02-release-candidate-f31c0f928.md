# Release candidate f31c0f928 (protocol 127): hands-on verification

Build played: `/home/kr0/Developer/Metr0niks-build-linux/unity/Builds/Hardlight-Linux64/Metr0niks-Hardlight.x86_64`, release, built 2026-12-01 20:41 at f31c0f928 (provenance: success, clean tree). No dev console, no Editor opened, no dev build made.
Method: the real player in its own Xephyr 1280x720 (software GL, llvmpipe, 4 to 7 fps in raid, so every capture is slow and aim shots are hard to catch). Input by XTest with the window focused (absolute clicks and keys work once the window has X focus; absolute mouse motion does not drive the raid cursor, relative motion does). Save: `-hlsavedir /tmp/hlqa/save`. Muted by the harness. Screenshots: `art/hardlight/playtest/2026-12-02/` (JPGs, 1280 wide). Nothing committed or pushed.

## Checklist

| # | Item | Result | Evidence |
| --- | --- | --- | --- |
| 1 | Title loads | PASS | title.jpg |
| 1 | Esc on title opens Settings; Esc again closes it | PASS | esc-title2.jpg, e3.jpg |
| 1 | Esc on every menu screen opens Settings | PARTIAL | Garage: yes (escm.jpg). City map: Esc goes to the garage (the map's own hint says "ESC GARAGE"). Report ("MECH DESTROYED"): Esc went on to the city map. Pause: Esc resumes. Not checked: collection, co-op lobby, briefing. Decide if the map and report cases are intended. |
| 2 | NEW CAMPAIGN: Dz33 transmission, map cinematic, garage | PASS | transmission typed out with "CLICK OR ENTER, ESC SKIPS" hint; cyan grid, then amber zoom on the node, then garage (m1.jpg is the post-garage map). I drove it with Enter every 3 s, so I did not test that Esc cannot skip the cinematic: NOT CHECKED. |
| 3 | Garage, EQUIP | PASS | eq3.jpg, g2.jpg: Breaker fitted with default parts, Spooky J line, Dz33 power calibration, 2 powers fitted (pw2.jpg) |
| 3 | Frame not washed magenta on first EQUIP | PASS, with a note | The first frame after EQUIP (eq3.jpg) is saturated pink with a hot rim; it settles within about 2 s to white plates with pink trim and detail (g2.jpg). Seen at 7 fps, so the flash may last 1 to 2 frames at full speed. A real display should confirm. |
| 3 | BACK TO GARAGE on the city map is a pink button | PASS | m1.jpg, rep.jpg (bottom left) |
| 4 | First Light onboarding | PASS (partial) | "MOVE, WASD" chip with W/A/S/D key icons, Dz33 line, then "WALK TO THE MARK, WASD" and a MARK 25 M marker (r2.jpg, td0.jpg). I did not walk the three waves: NOT CHECKED (waves, Alert Level rules, 21:9). 16:9 HUD at 1280x720 reads: armour bar, crosshair, mark marker, tips chip, nothing overlaps the mech in Shoulder or Top-down. |
| 4 | Pause menu: F2 hint; room code in co-op | PASS (F2 hint) / NOT CHECKED (room code, needs a co-op room) | pause.jpg shows "F2 SEND FEEDBACK" under the panel, Controls card, Save Code, Abandon (asks "counts as a death", Abandon / Keep fighting). |
| 5 | City map, district, mission start, extract | PARTIAL | City map with Dao greeting, four districts (3 locked), Undercity card with DIVE IN, drop-in card "OP 1 LIBERATION" (m1.jpg, rep.jpg). Mission start works. Extract NOT CHECKED (no waves played). Abandon gives MECH DESTROYED, "OP LOST, back to step 1" (rep.jpg). |
| 6 | F2 form | PASS in raid and in pause (f2raid.jpg: opens over the pause, screenshot preview, Kind chips, note box, SEND/CANCEL); Esc closes it (confirmed); INCLUDE LOGS is on by default and toggles; NOT CHECKED on the title (F2 hint is shown there, title.jpg) and I did not press SEND. |
| 7 | Top-down crosshair | PASS for free cursor; shots and wheel NOT CONFIRMED | See below. |
| 8 | Co-op lobby poster, room code | NOT CHECKED (smoke covers it; no co-op screen opened) |

## Crosshair check (Top-down, T cycles Shoulder, Top-down, Chase, Far chase)
- Free cursor: PASS. With relative mouse motion the reticle moves independently of the mech (rel.jpg: cursor 100+ px to the right and above the mech, mech turned to face it, pink aim line from mech to reticle; fire2.jpg: reticle on the building 400 px away). It is not stuck to the mech.
- Edge turn: PASS. Holding the cursor at the right edge rotated the view (edge2.jpg: streets now diagonal, reticle clipped half off the screen at the edge).
- Shots go to the cursor: NOT CONFIRMED. I held LMB for 3 to 6 s with the cursor on a building; the mech's arm tracks the reticle but the 4 to 6 fps capture caught no tracer or impact. Needs a real display or the Editor eval recipe.
- Wheel tilt: NOT CONFIRMED (6 wheel clicks sent, view changed but edge-turn was still running, so I cannot attribute it).
- Shoulder (default): reticle sits at screen centre, mech at left, aim readable (r2.jpg). Cycling with T works through all four views (t123.jpg); each switch eases in over about 1 s.
- Caveat: absolute XTest motion left the reticle pinned at the bottom of the screen (cc.jpg), so a tester on a real mouse must confirm there is no case where the virtual cursor drifts to a corner and stays (for example after an edge hold or after a pause). I could not tell tool artefact from game bug.

## Findings
1. Medium, UI: F2 form text collides. The "Sent with the screenshot, your note..." paragraph overlaps the bottom edge of the INCLUDE LOGS button, and "[x] INCLUDE SCREENSHOT" touches both ends of its button (f2raid.jpg). Fix in the feedback form layout (`unity/Assets/Hardlight/Runtime`, the F2 form view): give the button a fixed height and the caption its own row.
2. Medium, UX: Esc is inconsistent across screens (see item 1). Players who expect Settings on every screen get the garage (map) or the map (report).
3. Low, UI: the FPS monitor card (Settings, Diagnostics) covers the "TOP-DOWN" camera button and the top of the Controls card (click2.jpg, pause.jpg). It was on in my run from a stored PlayerPrefs value (`hl.diag.overlay`, default off), so a fresh player will not see it. Check the key is not set in the release PlayerPrefs on kr0's machine before screenshots for itch.
4. Low, UX: in the garage after EQUIP, TO METR0NIKS is bright pink while the hint says "Open POWERS and equip your Netsight powers first" (g2.jpg). A live-looking button that refuses is a refused action with no state change; grey it until the powers are done.
5. Low, feel: the first frame after EQUIP is a hard magenta flash (eq3.jpg). Probably intended as a materialise; confirm on a real display that it is one or two frames.
Environment note: playing under software GL is 4 to 7 fps, so any feel judgement (hit-stop, aim latency, tells) is out of scope for this pass.

## Not checked, and why
Three waves and Alert Level rules, extract, 21:9, co-op room code, title F2, shot placement, wheel tilt, Esc during the cinematic: no GPU display, no console in the release build, and 4 fps made walking to the mark and fighting three waves impractical. A real-display pass of items 4, 5 and 7 (shots, wheel) is the remaining risk.

## Go / no-go for an itch push
GO on what I could verify: boot, opening, garage, equip, city map, mission start, F2, pause, and the Top-down free cursor and edge turn all work with no errors or broken visuals seen. Conditional: kr0 should spend two minutes on a real display on the three unconfirmed items (shots go where the cursor is, wheel tilts, a full First Light to extract). No blockers found.
