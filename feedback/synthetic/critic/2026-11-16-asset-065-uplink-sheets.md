# Critic: ASSET-065 uplink area sheets, round 1 (2026-11-16)

Docs checked: spec `art/specs/ASSET-065-uplink-area-sheets.md:28-31`, `design/city-planning.md` section 11, city-planner note, `art/bible.md:30` (State palette, no pink on State) and `:42-44` (no text in images), canon junction-station-v1, police-walker turnaround-v2 (four-legged, crouched, dozer plate).

## Verdicts

| Draft | Verdict | Score | Main reasons |
| --- | --- | --- | --- |
| station-a.jpg | fail | 0.55 | Elevation strip shows 4 cars (spec: 3). Canopy covers only part of the deck, no 96 m platform read. Mech is an upright armed humanoid, not the canon four-legged walker. Pink in train stripes, platform trim and the red-pink signs. Dense tower backdrop clutters the reference. |
| station-b.jpg | conditional pass (best station) | 0.75 | Quadruped with dozer plate matches canon. Full-length glass and slate canopy over a long platform. 3 cars in both views. Pillar pairs with cap beams, stairs with a kiosk at each foot, portal blocks with red banners. Daylight, clean background. Fails to fix: pink sign boards, pink platform strip and pink train stripe (bible.md:30); the word "metres" and scale numerals are legible (bible.md:44), crop or repaint the scale bar. |
| breakables-a.jpg | fail | 0.45 | Heavy legible text: title "METR0NIKS REGION | REGULATION ASSETS", every prop label, barricade band. Barricade is red-banded, not grey. Four-legged silhouette is the better scale cue. No pink. |
| breakables-b.jpg | conditional pass (best breakables) | 0.65 | Prop labels are blank squiggles (good). Some text remains: title, "14 m", "STATE" on banners and the right barricade. Silhouette is a humanoid biped, not the walker: wrong, drop it. Has two barricades, one clean grey. No pink. |

## Station scale check

Both: deck clearance reads about 2.2 to 2.6 mech heights (spec 2.25), so scale holds. Neither shows the 14 m masts against the 18 m deck convincingly; lamps are about deck-underside height, so they read too short. Station-b shows the walker crouched, which makes the clearance look larger than 2.25 (about 2.8), so it still passes. Neither draws the 2 platforms separately. Neither contains legible lore text beyond scale bars.

## Props as image-to-3D refs (breakables-b preferred; breakables-a as fallback)

| Prop | Use as ref? | Notes |
| --- | --- | --- |
| Light mast | b yes, a yes | Both clean single pole and head. A is full height and cleaner; B shows only a 14 m label overlap. |
| Kiosk (4 m) | b yes | Shutter, awning, door; clear three-quarter view. A is acceptable too. |
| Vending machine | none | Not drawn on either sheet; needs a new draw. |
| Grey barricade | b yes (left one) | Clean grey slab. A's has a red WARNING band: redraw or strip the text. |
| Ambulance | b yes | Cream and teal, red/cyan lights, no State red, clean views. A is also usable (smaller). |
| Patrol car | b yes | Black and white with red lamp; readable. A is fine too. |
| Van | both yes | Plain grey. |
| Planter and tree | both yes | Clean. |
| Monument | both usable | B is cleaner (no emblem). A's fist-and-gear banner and suit statue are readable too. Both need a toppled state later. |
| Metroliner car | station-b | Side view of a car in the elevation and the full train in the main view is clean enough; A's elevation has 4 cars. Needs one dedicated car sheet for modelling. |

Need redrawing: vending machine (missing), barricade in A (text), walker silhouette in B (wrong silhouette), any prop with a "STATE" word.

## Pick

- Station: station-b. Fix pink to red or cyan, remove scale-bar words.
- Breakables: breakables-b. Remove silhouette and all words ("14 m", "STATE", title), fix pink if any (none seen).
- Neither sheet is ready for canon as drawn; both need one repaint round (regenerate: true).

Avoid next round: pink on State vehicles or signs, any readable words or numerals, humanoid mech silhouettes, 4-car trains.

# r2 (2026-11-16)

Docs: spec `art/specs/ASSET-065-uplink-area-sheets.md`, `art/bible.md:30` (State palette), `:42-44` (no text), canon police-walker turnaround-v2, `design/city-planning.md` s11.

## Sheet checks: did r2 fix the r1 fails?

| r1 fail | station.jpg | breakables.jpg |
| --- | --- | --- |
| Pink on State items | PASS. Train stripes, banners, signs are all state red. | PASS. Banners, patrol stripe and lamp are red. The only magenta is the vending panel (intended). |
| 3 cars | PASS. 3 cars in the main view and in the elevation strip. | n/a |
| Full-length canopy | PASS in the main view (glass roof spans the whole deck between the portal blocks). Elevation strip canopy is shorter than the deck, so it contradicts the main view; minor. | n/a |
| No readable text | PARTIAL. No words, but the scale bar still shows numerals 0, 10, 20, 50 (bible.md:44). Crop or blank them. | PASS. No title, labels, "STATE" or "14 m". |
| Four-legged walker | PASS in the main view (crouched quadruped, dozer plate). In the elevation strip the walker is tiny and reads as a biped; low-value. | PASS-ish. Black quadruped silhouette, not the r1 humanoid. Reads as a four-legged crouch. |
| Taller masts | FAIL. Lamp heads still sit at about half the deck underside height. They do not read as 14 m against the 18 m deck. | PASS. Mast is the tallest prop, matching the ruler. Vending machine now present (new, magenta, not crew pink). |

Station: fail on masts and scale-bar numerals only; otherwise the best version so far. Breakables: pass.

## Image-to-3D crop gate (before meshing)

| Crop | Verdict | Reason |
| --- | --- | --- |
| mast-1k.png | go | Whole pole, base and head visible, grey and sodium orange, upright. Caveat: pale orange glow wash below the head has a hard clipped edge; the mesher may build a blob, so keep the glow out of the mesh. Thin object, small in frame. |
| kiosk-1k.png | go | Whole, isolated, three-quarter view, grey, shutter, awning and door readable. Tiny glyph on the side panel is harmless. |
| vending-1k.png | go | Whole, isolated, three-quarter view, gunmetal body, panel is megacorp magenta/violet, not #ff4f9a. UI marks are non-letters. Faint pink floor shadow, ignore. |
| barricade-1k.png | go | Whole, grey, clean slab, no band or text, rest pose. |
| patrol-car-1k.png | go | Whole, isolated, three-quarter, black/white/red with red lamp bar and sodium headlamps. State red only. |
| ambulance-1k.png | no-go | Stray parts of other props: the label fragment "KIOSK" top-left, the edge of a box along the bottom and a leaf at bottom-right. Text violates bible.md:44. The vehicle itself is good (cream and teal, no State red). Re-cut cleanly from r1 breakables-a, or repaint. |

Result: 5 go, 1 no-go (ambulance). The sheet-level regenerate need: station masts and scale numerals.

### Added crop: metroliner-car-ref.jpg

| Crop | Verdict | Reason |
| --- | --- | --- |
| art/drafts/ASSET-050/r2/metroliner-car-ref.jpg | go | One whole car, isolated on a clean ground, no text, three-quarter view, natural rest pose on bogies. Palette matches the station.jpg cars: white/grey body, State red stripe, cyan windows, dark skirt. Long body (about 5:1) fits 26 x 5 x 5 m; two door pairs and a gangway end give a rigid, simple form. No pink. Minor: windows are flat cyan, so keep them as glass in the mesh. |

Final tally: 6 go (mast, kiosk, vending, barricade, patrol car, metroliner car), 1 no-go (ambulance).
