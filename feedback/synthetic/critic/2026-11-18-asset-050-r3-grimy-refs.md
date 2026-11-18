# Critic: ASSET-050 r3 grimy-future refs (pre image-to-3D)

Date 2026-11-18. Spec: art/specs/ASSET-050-street-kit-meshes.md (r3 note, Runs rows). kr0's fix mark on r2 (2026-11-18): "this reads as metro. but metr0niks is a dystopian cyberpunk. this is the grimey future. the cars and trains look almost anachronistic. if the models already exist you can keep them and use them as like rusty decoration or ancient."

Compared against: r2 preview art/hardlight/meshes/street-kit/street-kit-preview.jpg, canon art/levels/megacity/canon/uplink-breakables-v1.jpg, art/bible.md:7 ("dystopian city ... rain"), art/style/hardlight-ink.md:33-35 (palette roles, "never pink or cyan on a government unit"), design/city-planning.md:51-52 (red only State, Sodium street light only, Magenta never #ff4f9a) and :150 (megacorp ambulances: white, cyan stripe, no State red, no crew pink), :152 (footprints, 6 Sodium masts, 4 kiosks, 6 red barricades, vehicles 10 x 3 x 5).

Test applied to every vehicle: strip the dirt. If what is left is a 1990s to 2020s vehicle, it fails kr0's note ("dirty present" is not "grimy future"). The future has to be in the silhouette: nose shape, wheel treatment, mass, no period details.

Common to all images (not faults): ink line and flat wash on cream paper, matches the ink pillars. No lettering anywhere. No State red on megacorp, no crew pink, no cyan on State pieces except where noted. Sheets are loose in scale, fine per spec.

## Image verdicts

| Image | Verdict | Contradiction |
| --- | --- | --- |
| vehicles-b | fail | Top-left patrol car is the r2 1990s sedan again (box saloon, round headlamps, whip aerial); the van is a present-day ambulance (art/style/hardlight-ink.md, bible :7 vs kr0's note). Bottom-left armoured patrol is a Humvee with a light bar; metroliner is a subway car (rivets, door pairs, red stripe, 1990s headlamps) with skids bolted under. Three vehicles read as 2020s. |
| vehicles-c | fail (palette) | Patrol hull is the strongest future silhouette (wedge, hover pods, bull bar, red lamp row) but the pods glow cyan under a State vehicle (hardlight-ink.md:35: never cyan on a government unit). Ambulance is a 1990s box van with a cyan stripe and tyres: present day. Metroliner is a straight-on side view of an old subway car. |
| vehicles-d | pass (watch) | Patrol: wedge armoured pickup, tyres on gimbal struts, red lamp strip across the grille, no cyan, rust and skids; the least anachronistic State hull, though a Cybertruck-era pickup shape. Metroliner: three-quarter, grey riveted, red band, skids, roof cables; still reads as a retrofitted old subway car (see part pick). Ambulance in this image is a boxy van with wing skids and a bull bar: reads present day, do not use. |
| furniture-a | pass (watch) | Mast and barricade are present-day shapes (a modern LED street lamp with cables, a jersey barrier). Vending is a present-day vending machine with a magenta screen. Kiosk is the clean r2 kiosk with a little rust. Nothing contradicts palette; nothing says "future" either. |
| furniture-b | pass | Mast is a riveted square truss with gusset base, cables, camera, red lamp, sodium lamp, rain streaks. Kiosk is a patched-plate bunker with corrugated awning, cables and a blank magenta sign: the grimiest and least dated piece in the run. Vending has conduit, tape patches and grate. Barricade has a pipe rail and spalled concrete, chevrons only at the ends. |
| furniture-d | pass | Round-pole mast with cable wrap, plate kiosk, vending with strapped conduit, barricade with lifting loops, red band and chevrons. Same grime, clean separate objects. |
| ambulance-a | pass (watch) | Wedge nose, cap box, wheel pods, bull bar, cyan stripe and cross, light bar with magenta and cyan, no red. Reads as a modified pickup camper; still four ordinary tyres with side pods. |
| ambulance-b | fail | Cybertruck-style wedge with a plain cab, four normal wheels and two magenta beacons: reads as a 2020s ambulance conversion, dirty. Fails kr0's note. Roof cable straps are the only retrofit. |
| ambulance-c | pass | Armoured medical hull, wedge nose, boxed cargo body, six wheels in sealed pods, roof light bar and cables, white with cyan stripe and cross, magenta beacons, no red, no pink. The only ambulance whose silhouette is not a van. |

## Per part: single best candidate

| Part | Pick | Why, and watch |
| --- | --- | --- |
| Patrol vehicle | vehicles-d, top-left crop | Wedge hull, gimbal wheels, red lamp strip, no cyan, rust. Crop it away from the metroliner and ambulance (they do not overlap). Watch: aerial and spot lamp are thin, expect them to melt; tell the mesh step to drop the aerial. vehicles-c patrol is the better shape but its cyan hover glow breaks the State palette; only usable if the glow is repainted off. |
| Ambulance (megacorp) | ambulance-c | Six-wheel armoured pod hull is the clearest future read; clean three-quarter, isolated, one object. Magenta is purple, not near #ff4f9a (city-planning.md:150); no red. Watch: the two bumper lamps front and rear are amber, fine. ambulance-a is the fallback. |
| Metroliner car | none passes outright. Least bad: vehicles-d, bottom crop | Every drawing is a 1980s to 2000s subway car (rounded rectangular body, paired doors, ribbon windows, red stripe, headlamps) with skids or bogies added, exactly what kr0 called anachronistic. d is the cleanest three-quarter, isolated, long and low, and fits 26 x 5 x 5. If kr0 accepts "an old retrofitted car, still running" this one goes; otherwise redraw. Avoid for a redraw: ribbon windows with door pairs, a flat vertical subway end, round headlamps, a full-length red stripe, visible steel wheels or bogies, rivet grids that read as a 20th-century riveted car. Ask for a sealed pod or bullet nose, blank armoured side plates with slit windows, no wheels, a mag-rail shoe, and the State red as a panel not a stripe. |
| Kiosk | furniture-b, centre crop | Patched plates, cables, corrugated awning, blank magenta sign, rust streaks: reads grimy and not period-specific. Large clean three-quarter, nothing overlapping. Watch: magenta sign measures 26 to 29 degrees from crew pink (spec Runs row); city-planning.md:150 asks 40, so tint it in engine. The awning slats are thin; expect them to fuse into a ramp. |
| Vending | furniture-d, right crop | Three-quarter, grate, strapped conduit, patched side, blank screen glyph blocks (UI bars, not letters). Watch: the screen shows gibberish bar blocks; the bake will carry them, so paint the face blank in engine. Magenta glow, not pink. |
| Light mast | furniture-b, left crop | Riveted square truss with gusset base, sodium lamp, red surveillance lamp, camera, cable bundle: least like a 2020s street lamp. The sodium lamp is on a mast, as city-planning.md:51 allows. Watch: drawn about 2.5 to 3 kiosks tall, should be 14 m against a 4 m kiosk (3.5). Thin arm and camera will fuse. furniture-d is the fallback and is slenderer. |
| Barricade | furniture-d, bottom-right crop | Jersey barrier with red band, chevron strip, lifting loops, spalled base; no better option, and a concrete barrier is timeless so it is not an anachronism. Red is State red on a State piece, allowed. Watch: the two small loops are thin and may be lost; the pose is a clean three-quarter, isolated. |

## Kept images (at most 3 per run)

- vehicles: **vehicles-d** (patrol; metroliner as a conditional pick).
- furniture: **furniture-b** (mast, kiosk) and **furniture-d** (vending, barricade).
- ambulance: **ambulance-c**; ambulance-a only if kr0 wants a second option.

Total 4 images across three runs, within 3 per run. vehicles-b, vehicles-c, ambulance-b, furniture-a: do not star.

## Derelict variants (art/drafts/ASSET-050/r3/derelict/derelict-preview.jpg)

Verdict: usable as "ancient rusty decoration" for the patrol car and ambulance only, and only as a relic story. Not as live State kit.

- The idea fits kr0's permission: in a far-future city, a 1990s sedan and a boxy van are ancient. They are not the grimy future, but kr0 said ancient decoration is fine, so they work as background hulks, not as live breakables.
- Patrol car and ambulance read well as old wrecks; dead lamps and dark glass help. Watch: the rust is a flat saturated orange smear across the lower body, near sodium orange `#ff9a2e` (art/style/hardlight-ink.md:33 and city-planning.md:51: Sodium only for street light); it should be a browner, duller rust. The patrol car keeps the State red stripe and lamp shell: fine, State piece.
- Metroliner derelict is the weakest. The ink lines and red stripe stay crisp and the orange patches are on the roof and sides like paint splashes. It still reads as a clean 1990s train with spots, not as an ancient hulk. Redo with heavier fade, broken windows and drooping roof panels.
- Kiosk and vending derelicts look only bleached; the dead screen on the vending works, the kiosk change is barely visible and not rusty. They add nothing as decoration.
- Preview is on a white ground (render tool), not paper; judged on texture only. Mast and barricade have no derelict variant, fine.

Answer for the open question: join the kit folder as decoration only the patrol car and ambulance derelicts, with a browner rust. Keep metroliner, kiosk and vending out until re-weathered.

## Regenerate

Metroliner: see the avoid list above (every candidate failed on the same period shape). Vehicles: do not draw a sedan or van or Humvee beside the new hulls (vehicles-b), no cyan glow on State pieces (vehicles-c). Ambulance: no van body, no four ordinary tyres on a wedge (ambulance-b). Furniture: nothing to regenerate; fix magenta tint, mast height and blank sign faces in the mesh step.

## Re-check (metroliner redraw and re-weathered derelicts)

Judged: art/drafts/ASSET-050/r3/metroliner-a.jpg, -b.jpg, -c.jpg (prompt art/prompts/ASSET-050-r3-metroliner.txt) and derelict/derelict-preview.jpg. All three redraws fix the main fault: no ribbon windows, no paired doors, no flat subway end, no round headlamps, no stripe. They read as a sealed armoured capsule, not a train from any era. State red is square panels, sodium orange slits at the nose, no pink. All are one object, three-quarter, isolated, long and low (about 26 x 5 x 5).

| Image | Verdict | Contradiction |
| --- | --- | --- |
| metroliner-a | fail (avoid list) | Dark bogie pods are visible under the body at both ends, against the prompt's "no wheels and no bogies" (art/prompts/ASSET-050-r3-metroliner.txt:3). A track bar is drawn under it, so the mesh step gets a ground rail it must cut off. A long handrail bar runs along the flank over a bright cyan strip, reading as a carriage window line; the cyan strip is the strongest cyan on a State unit (art/style/hardlight-ink.md:35). |
| metroliner-b | pass | Smooth bullet nose at both ends, one continuous dark shoe the full length, two red armour squares, a sealed hatch, thin recessed cyan slits, roof cable conduits, patched plates, grime streaks. Cleanest silhouette and least clutter. Watch: cyan slits are still cyan on a State car (small, glass-like; tint warm or dim in engine if kr0 holds the rule strictly); shadow is large, crop tight; the roof cable straps are thin and will fuse into the roof. |
| metroliner-c | pass (watch) | Same pod idea, more patchwork: many off-white and grey segments, rust at the shoe, a ribbed look. Reads futuristic but a little like a segmented capsule or larva, and the many plate seams will bake as a busy texture. Same cyan slit watch. Fallback only. |

**Best metroliner pick: metroliner-b.** Mesh it whole, with the cable straps simplified. This replaces the earlier "none passes" and the vehicles-d fallback. Kept image for the metroliner: metroliner-b only (one kept image for this run).

**Derelict preview (rust now brown).**
- Patrol car: pass. Brown rust blooms low and on the hood, dead lamp bar, dark glass. Reads as an ancient relic sedan, which kr0 allowed as decoration. Rust is no longer near Sodium orange.
- Ambulance: pass. Brown rust on the cab and lower body, dead lamps, cream paint faded. Same relic reading. The teal stripe is still visible; fine for decoration.
- Metroliner: fail. The brown is laid on as large dark blotches over the whole body at a similar density, reading as camouflage or cow patches, not rust. Ink lines and windows are lost, so it does not look weathered from the bottom up as the other two do. It also keeps the r2 1990s train shape, which is only acceptable as ancient decoration if the texture reads as decay. Redo with rust low and streaking down from seams, broken windows, and the ink line kept.
- Kiosk and vending derelicts are not in this preview; the earlier verdict (no visible change, leave out) stands.

Join the kit folder as decoration: the patrol car and ambulance derelicts. Keep the metroliner derelict out until re-weathered.
