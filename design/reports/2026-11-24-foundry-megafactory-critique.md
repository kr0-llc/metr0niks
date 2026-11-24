# Foundry Belt: why it does not read as a mega factory, and the work to hand off (2026-11-24)

kr0, 2026-11-24, with three references (a smog-teal megafactory exterior, a vast crane hall seen from above, a melt shop with a ladle pour): "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside? For some of it. Let's do a deep critic of the zone and provide suggestions and a break down of work we can hand off. Some agents will have to use blender to create more assets or adjust the kr0 kit."

This is the summary. Everything here is **proposed**; nothing is built and no rule has changed. The four studies behind it:

| Study | File |
| --- | --- |
| Layout (city-planner) | `feedback/synthetic/city-planner/2026-11-24-foundry-megafactory-critique.md` |
| Look (tech-artist), with a 2D mock | `feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md`, `art/hardlight/playtest/2026-11-24-foundry-megafactory/` |
| Kit gaps (art-director) | `art/specs/ASSET-105-foundry-megafactory-gaps.md` |
| Can we go inside (architect) | `design/reports/2026-11-24-foundry-interior-feasibility.md` |

## Verdict

kr0 is right. The Foundry is a works drawn at town scale, lit like a seaside noon. Yes, part of the mission should be inside: one great casting hall on the Uplink route. The code can do it.

## The critique

**1. It is a town, not a plant.** 86.6% of the map is open asphalt and only 13.4% is built. Housing covers more ground (14,736 m²) than the halls (14,366 m²). The west leg of the Uplink route runs past 160 m of tenement front. Even the halls are dressed like tenements: window grids, AC units, cables, kiosks.

**2. Nothing is big where the player is.** The reference-scale pieces exist (109 m chimney, 65 m stoves, 122 to 132 m plant towers) but they are view-only backdrop outside the map. Everything the mech touches is 4 m bays, at most four mechs tall. 71% of built ground sits in one 19 to 31 m band, so there is no skyline. No door on the map fits an 8 m mech (the largest is 5.2 x 6.2 m).

**3. Nothing is overhead and nothing is inside.** 1.1% of the Uplink route (8 of 741 m) and 3.2% of the Convoy lane have structure above them. The only interior is one 480 m² alcove. The references are the opposite: pipes, cranes and decks stacked over the viewer in every frame.

**4. The light and colour are wrong.** Measured on the images: the references have a median brightness of 0.13 to 0.26 with 30 to 76% of the frame near black, one hue family and one accent (molten orange). Our day captures sit at 0.34 to 0.54, 0 to 8% dark, with four loud hues (yellow, blue, orange, teal). The sky is blue with cartoon clouds; the fog is pale and brightens the distance; the whole op plays at noon because night starts only when the Uplink is activated.

**5. The furnace does not light anything.** Molten light is a few small glow quads on far heroes, halved by day. Nothing glows on the floor, nothing pours, the smoke plumes are small.

## Suggestions

**The idea.** One State works with a process line west to east: scrap in at the west yard, stoves and smelter north-west, the casting hall in the middle, plate out the north yard, assembly east, ship at the quay. The slag yard and its Uplink stay under open sky.

**Go inside: one casting hall (option B).** Roof the existing canyon block (about x 212-402, z 132-291) into one hall, 40 m clear, with the lowest hall removed for an 89 x 78 m pour floor. Three open roof bays let pods, wave spawns and a relay beam in. The Uplink route runs through it (about a quarter of the route goes under a roof). Mezzanine decks at 8 and 16 m keep roof-jumping alive indoors. The Convoy lane, the Strike sites and the Uplink disc do not move; the hall gates stay shut in Convoy.

Why 40 m: the camera, Netsight cursor and jet arc all work unchanged at 40 m; at 24 m every jump flips the camera into its under-deck mode.

What already exists in code: roofs over walkable ground, multi-level nav, the see-through cone, a roof cutaway (one rectangle, Convoy furnace bay), an indestructible-shell list. What must be added: an interior record on the map, a spawn cap under ceilings, a multi-rectangle roof cut, rain off indoors, interior fill light.

**Outside: enclose, cover, repeat.** A six-stove row along the west road, an overhead pipe crossing about every 48 m on both routes, a valve portal, crane rails over the quay street. Housing becomes works buildings on the same footprints, with one worker barracks row kept at the edge.

**The look, in order of impact per cost.**
1. Smog grade: a Foundry sky with no cumulus and no sun, dark haze bands, darker fog. About 40% of the fix.
2. Works palette on everything in the district, housing included (soot rust, gunmetal, grey, bone bands). About another 40%. Needs kr0's yes on the art bible wording.
3. Molten glow: hot faces on ladles and carts, pours, slag strips, floor pools, light shafts as cards. The frame's one accent.
4. Big smoke columns and a smog roll in the sky; ash and embers instead of rain. Scenery only, GDD-D163 untouched.
5. Overhead trusses, cranes and pipe racks.

The tech-artist recommends a permanent dim smog day that goes darker when the Uplink is activated, so the Foundry does not become a second Undercity night.

**Main risk.** State units are gunmetal and red; they can sink into a dark gunmetal world. Every capture set includes a walker and a drone at 60 and 100 m.

## Scope options

| Option | What | Cost | Result |
| --- | --- | --- | --- |
| A | Look pass and overhead structure only; no interior | about 5 small to medium slices, no rules change | Reads as a works, still never inside |
| **B (recommended)** | A, plus one casting hall on the Uplink route | A plus about 8 slices and a Blender hall kit; protocol bump, lint and golden re-pins | Reads as a mega factory, a quarter of the Uplink is inside |
| C | Most of the map interior | Reopens the Convoy lane work; fights spawns, Netsight, snipers, beams and weather everywhere | Not advised |

## Work breakdown

Ids: F = look (tech-artist report s6), WP-A to D = Blender (ASSET-105 s5), I = interior code (feasibility report), M = map (city-planner report s5).

**Wave 1, can start at once, in parallel, no shared files**

| Package | Who | What | Size |
| --- | --- | --- | --- |
| F1 Smog grade | tech-artist + implementer | `FoundrySmog`/`FoundryNight` keys, cumulus off, haze, fog; `look smog` | S-M |
| F2 Works palette | tech-artist + implementer | `FoundryRole` remap of every ink role, housing included | S-M, needs the bible yes |
| WP-A Hall shell and decks (Blender) | Blender agent | columns, 40 m truss, roof deck and monitor, crane rail, 16 x 16 m portal, mezzanine decks, legs, rails | M-L |
| WP-D Megaworks exterior (Blender) | Blender agent | stove unit and flue arch, giant pipe 16 with tee, riser, pier and 40 m bridge, conveyor incline | M-L |
| Refs | art-director | 3 reference specs (megahall interior and mezzanines; arc furnace, pit and slag; mill, stock and barracks), about 300 CU | M, needs the CU yes |
| I1 Interior record | architect, then implementer | `ext.interiors` on the map, read into `RaidLevel`; TDD row | S |

**Wave 2**

| Package | Who | What | Size | After |
| --- | --- | --- | --- | --- |
| F3 Molten glow, F4 Smoke columns | tech-artist + implementer | as above | M, S-M | F1 |
| WP-B Hot end (Blender) | Blender agent | bridge crane, trolley, hung ladle, pour, arc furnace front, casting pit, slag channel and pot | L | refs kept |
| WP-C Mill, stock, ducts, barracks (Blender) | Blender agent | coil and slab stacks (cover), wall duct stacks, barracks bays | M | refs kept |
| M-A Map pass A | implementer, city-planner review | housing swaps, stove row, pipe crossings, valve portal, quay crane rails | M | WP-D, F2 |
| I2 Hall on the map | full crew | shell, columns, gates, roof bays in `foundry.json`; protocol bump; lint and pins | M | I1, WP-A |
| I3 Spawn cap, I4 Immune shell | implementer | nothing lands on the roof; shell takes no damage | S, S | I1 |

**Wave 3**

| Package | Who | What | Size | After |
| --- | --- | --- | --- | --- |
| F7/I5 Roof cut and interior blend | tech-artist + juicer | multi-rectangle roof cut, dark ambient indoors, overview included | M | I2 |
| I6 Camera, I7 Rain off, lights, beam | quick fixes | from the interior record | S, S | I2 |
| F5 Ash, F6 Floor | tech-artist + implementer | ash and embers, soot and wet floor | S, M | F3 |
| F11 kr0 kit adjust (Blender) | Blender agent | re-role pieces that fight the palette, grime variants | M | F2 captures |
| Audits | exploit-hunter, game-feel, playtester | hall roof and oculus drops, shut gates, pacing with 180 m indoors, captures | S each | I2 to I7 |

## Decisions for kr0

1. Scope: A, B or C. (Recommended: B.)
2. Works palette on the whole district, housing included (an art bible wording change).
3. 300 CU for the three missing reference sheets (312 of 1,000 used).
4. Hall rules, if B: 40 m clear; indestructible shell with breakable columns and decks inside; enemies come through open roof bays; one relay under an open bay on the pour floor.
5. Smog as the Foundry's base look (dim day, darker at activation), ash instead of rain.
6. One barracks row at the edge is enough housing.

## Merged with the second plan (same day)

A second critique ran on kr0-linux the same morning: `design/plans/2026-11-24-foundry-megafactory.md` (slices S1 to S11, kit spec ASSET-106, packages PA to PG). The diagnosis is the same. Use one list:

| This report | That plan | Note |
| --- | --- | --- |
| F1 Smog grade, F5 Ash | S1 Smog day | same work |
| F2 Works palette | S2 Sooted kit palette | same work |
| M-A Map pass A, WP-D Megaworks exterior | S3 Skyline and pipes, S4 Works faces, S5 Housing becomes works, S11 Pipe walls | S4 is the "halls dressed like tenements" fix |
| WP-A Hall shell, WP-B Hot end, WP-C Mill | S6 Hall kit and cranes, S9 Floor props | ASSET-105 and ASSET-106 list overlapping pieces: build each piece once, ASSET-106's ids win where both name one |
| I1 to I7, F7 | S7 Casting hall, S8 Interior light | see below |
| (option C parts) | S10 Other interiors | later |

**The one real difference: where the first hall goes.**
- This report: the canyon block on the Uplink route, about 190 x 160 m, 40 m clear.
- That plan: over the Convoy run (x 244-316, z 42-102), 72 x 60 m, 30 m clear, "roof the lane, the halls become its walls".

Recommendation: build the small Convoy-run hall first as the proof (a fifth of the area, the roof cutaway already works on that bay), but at 40 m clear, not 30: the feasibility study found that between 24 and 37 m every jet jump flips the camera into its under-deck mode and Netsight's cursor lands on the roof. Then the Uplink canyon hall as the second, larger interior.
