# Undercity wave 2 (map edge) and wave 1 leftovers: art and fit review, 2026-12-01

Reviewer: tech-artist (review mode) + visual-critic, Opus. Read-only; judged from captures, the ASSET-114 sheet (now canon, `art/levels/megacity/canon/undercity-edge-kit-sheet-v1.png`), run logs and code. No Editor opened.
Inputs: `git diff 532d4c55b -- unity/`, HEAD 946ef14f6 (leftovers). Frames: before `art/hardlight/playtest/2026-12-01-undercity-w1-final/`, after `2026-12-01-uc-w2-final/` (E1-E5, no leftovers), leftovers `2026-12-01-uc-w1left/`. Seed 4242, night unless noted.

## Layer table (edge pieces in game vs the canon sheet)

| Layer | Canon (ASSET-114 sheet, hardlight-ink) | Game | Verdict |
| --- | --- | --- | --- |
| Line | Ink outline on every chunky form | Gantry, shutter, jamb, fence and parapet all carry the outline (e1, e2, e5) | pass |
| Tone | Two bands, grey mass, dark gunmetal frames | Kit pieces fine; the west wall and rim face are one flat tone with no detail | fix (west wall) |
| Texture | Roller strip on shutters and freight leaves | Shutter rollers read at e1b; the freight leaf is not visible at all (r8, finding 1) | fix |
| Colour | State red, white, gunmetal, grey, sodium; no pink or cyan | Correct roles on every kit piece; the west wall's gunmetal is almost the sky's value (e1) | pass, one value fix |
| Scale | 6.5 m mech; 12 m gantry clearance; 14 m shutters | Reads right: gantry about 2x mech (e5, e6), shutter about 2x (e1b) | pass |
| Motion | n/a (static) | Hologram now fixed, no camera turn | pass |

## Per-edge accept table (plan section 3 Edge standard)

| Edge | Visible reason to stop | City continues past it | Frames | Accept |
| --- | --- | --- | --- | --- |
| West (x 0) | Yes: shutter rows in alcoves; insertion bays raised | **No**: a blank 30 m gunmetal slab replaces the skyline the w1 frame showed and hides the west moat | e1, e1b vs w1-final e1; h1, h4 | fix (F2) |
| North (z 512) | Yes: gantry and boom (x 90, 200, 450); fences on the alleys | Avenue x 450 yes (e6). x 90 / 200: a moat block sits 1.5 m behind the gantry, so the road ends in a wall | e2, e6, h4 | fix (F3) |
| South (z 0) | Yes: gantries (x 94, 194, 450), fences (e4) | Avenue yes (e5); x 94 / 194 same as north (from code, no station frames them) | e4, e5, h1 | fix (F3) |
| East (x 768) | Yes: parapet and corners; reads as a terrace at eye level | **No**: past the rim is the flat skyline floor at y 1; the east moat is all under it (F4) | e3, h2, h3 | fix (F4) |
| Podium wall (x 515) | **No**: the door frame shows, its leaf is buried in the wall, and the podium facade's windows show through | n/a | r8 | fix (F1) |
| Deck (x 320-354) | n/a (runs on) | Yes in code: ring highways start at the deck's ends (`UndercitySkyline.cs:124-125`), visible in t0; no station shows the deck end | t0 | accept, add a station (F10) |

Draw calls, w1-final to w2-final: every station within 10% (edge stations +0 to +3.8%, t0 -8.1%). The leftovers run (`uc-w1left/run.log`) shows +20 to +37% (e3 945, r6 2806, a6 1923). The builder puts that down to a cold Editor, and nothing in the diff adds draws, but no one has checked it (F11).
Gating and safety: `UndercityEdge.Mount` returns unless `LookProfile.Undercity` and `Profile == Undercity` (`UndercityEdge.cs:281`). `CommerceBld` is gated by `UcLook`. The moat is built inside the Undercity skyline. No `Collider`, `Random`, `Time` or hash-code use was added. The plan is pure (map rects plus a hash). `git diff 532d4c55b --stat -- Sim Core` is empty.

## Findings

1. **Podium freight door leaf buried in the wall (must-fix now).** r8: the 20 m frame and red header stand in front of the podium facade, whose lit windows show inside the frame, so it reads as a picture frame, not a door. Cause: the module is placed at `x = podX + 0.9` with yaw 270. The leaf is at local z -0.2 (`build_edge.py:333`), so it lands at world x 516.1, 1.1 m inside the wall face at x 515. Only the piers (front local z 1.0) and the header band (1.12) poke out. Fix: `UndercityEdge.cs:167` `m.At.x + 0.9f` → `m.At.x - 0.3f`. The leaf then sits 0.1 m proud and the piers 1.3 m proud, in the street, view only. Update the Edge test's "flush" bound to match.
2. **West wall is a blank plane that eats the skyline (must-fix now).** e1 and e1b against w1-final e1: the ring towers and lit windows are gone. A 30 m flat gunmetal slab fills the sky above the shutters, close to the sky's value. From above (h1, h4) it is a long windowless concrete box. It also buries the west moat: row 0 (x -22..-8, at most 19 m) is inside the wall, and row 1 (16-25 m) is hidden behind it. Cause: `WallTop = 30` (`UndercityEdge.cs:53`), a plain box (`Compose`, line 219) with no window bands or floor lines. Fix: set `WallTop` to 18, so the lintel stays over the 14 m shutters and the moat rows 1-2 (16-31 m) step up behind as the megablock's upper mass. Then add sparse lit window bands and a floor line every 4 m to the wall's city face (x -1.6) in `Compose`, using the moat band recipe (`UndercitySkyline.cs:311-317`, colour ffb85a). Drop west moat row 0 (`MoatPlan`, `UndercitySkyline.cs:68`), since it is inside the wall.
3. **North and south gantries open onto a wall (must-fix now).** e2 (x 206): through the 12 m arch there is only black, because a moat row-0 block stands 8 m past the edge, 1.5 m behind the gantry's back. The checkpoint guards a road that goes nowhere. Cause: `MoatPlan` clears only the x 280-490 corridor and the west mouths. Fix: next to the corridor test (`UndercitySkyline.cs:64-67`), add `NsMouthX = {90, 94, 194, 200}` (the street centres from `undercity.json`), cleared ±14 m for rows 0-1. The road then runs on under the arch, with row 2 (36-50 m) as the far frontage.
4. **East: no canyon, and the moat is invisible (must-fix now).** h2 and h3: past the rim the ground is the flat skyline floor (`SkylineGroundY = 0.97`, the east quad at `UndercitySkyline.cs:171`), 20 m under the slab, with sparse ring towers. That is the "dark plane" the standard rules out. All the east moat blocks are at base -30 with tops -16 to -4 (`UndercitySkyline.cs:73-75`), so they sit under that opaque floor, invisible, and their triangles are wasted. Plan E4's "lower plane at about y -30" was not built. Smallest fix: on the east, `BaseY = -1` and `H = 6 + 8*hash` (tops 5-13, under the 21 m rim), so a roofscape shows below the terrace. The other option is to drop the east floor quad to y -30 to make a real canyon (kr0 call, see below). The rim face (`UndercityEdge.cs:182`) already reaches -30, so it works with either.
5. **WestMouthZ uses street starts, not centres (later).** `UndercitySkyline.cs:43` has `{87,195,301,408}`. The street centres are 97, 205, 311, 418, so each mouth gap is shifted 10 m south. The wall hides this today. It matters if F2 lowers the wall. Use the centres.
6. **Lintel 0.5 m proud of the wall top (later).** `UndercityEdge.cs:132`: the lintel runs y 15..31 and the walls 0.5..30.5. Use `size.y = WallTop - 14.5f`.
7. **Jamb and wall faces coplanar (later).** The jamb front (x -1.6) and the front blocks' face share a 0.4 m strip at each mouth (`UndercityEdge.cs:141`, the jamb outer face at 10.4 vs the mouth half 10). Risk of z-fighting at grazing angles. Set `gx` to -2.62, or bring the jamb 2 cm proud.
8. **Moat mass reads near-black from above (later).** h1 and h4: the N/S rows are dark boxes, and their bands face the city so they are not seen from outside. Raise the ink from `g 0.30` (`UndercitySkyline.cs:81`) to about 0.38, or put a band on one more face.
9. **The insertion gate does not read as forced (later).** e1: the right-hand bays are raised 3.2 m, half a mech, so the gate still looks shut and the rubble barely shows. Raise them 7-8 m and keep the roll (`UndercityEdge.cs:145`).
10. **Coverage gaps (later).** The E1 kerbside dressing on the west 16 m strip was skipped (the builder's notes). No station shows the deck end against the highway (deck top vs `DeckTop 15`) or the x 94 / 194 south gantries. Add those stations to `UndercityCritiqueCapture.cs`.
11. **Leftovers draw rise unverified (later).** Re-capture a6, r6, e3, a3 and r2 warm on the merged tree and compare with uc-w2-final. Block only if the rise survives.
12. **Hologram rotation set every frame (later, trivial).** `UndercityHologram.LateUpdate` writes a constant. Set it once in `Mount`.
13. **Krew colours on State ground (later, pre-existing).** a6, before and after: a pink and cyan cross sign on the podium canopy, and cyan kerb lights on the plaza. Not from this wave. Route to the A4 owner.

Leftovers verdict: commerce is off the podium. In a6 the lit roof board is gone and the State band stays, and `PodiumBand_HasNoCommerceBoard` covers three seeds. The hologram stands on the slab (`HoloSiteOk`), clear of the Uplink disc, and no longer floats or turns to the camera. Accept.

## kr0 calls

- **Hologram facing.** It faces east, at the plaza, which the standard allows ("sited on the plaza it advertises"). But it is 160 m tall, and the z 255 approach (r6), the slum and the avenue all see its back. The plaza crowd is under it, inside the 60 m dim. Options: (a) keep it east; (b) turn it west, down the approach axis, toward the people it addresses; (c) move it to the plaza's east edge facing west, so both read its front. The builder's probe found structures at x 584+, so this needs a site check. My lean is (b) or (c).
- **East canyon.** Raise the east moat into a low roofscape (cheap, F4 smallest), or lower the east floor to y -30 for the real canyon E4 described.
- **NIGHT MKT poster** (plan question 4), still open from the builder.

Verdict: pass-with-fixes

Must-fix before kr0 looks: F1 (`UndercityEdge.cs:167`), F2 (`UndercityEdge.cs:53`, `:219`; `UndercitySkyline.cs:68`), F3 (`UndercitySkyline.cs:64-67`), F4 (`UndercitySkyline.cs:73-75`). All are view-only, take a few lines each, and need one fix pass plus a re-capture of e1, e1b, e2, e3, r8, h1, h2 and h3.
