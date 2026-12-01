# Undercity visual critique and improvement plan, 2026-12-01

kr0's ask (2026-12-01): a visual critique of the Hardlight Undercity. Are the ads placed logically, are height clearances good, does the map edge make sense, do the roads look like roads and connect, using best practices. Then a plan with new models, updated models, better textures and better lighting.

**Status: revised 2026-12-01 after kr0's "continue" (14:40Z): build starts with wave 0 and wave 1. kr0 answered the desk question at 16:26Z: "Go wave 1 and the recommended edge", so wave 2 (E1 to E5, the recommended edge concept) is approved and follows wave 1; S1 (deck cap beams to 12 m clear) approved by kr0 on a card at 16:32Z; it is a sim slice (protocol bump, goldens) and runs as its own full-crew slice after wave 1 **and after the Stabilize thread's full test pass reports (hold from 2026-12-01 17:29Z)**; wave 2 waits for the same report. S2 (sealed alley) still waits.** kr0's rulings in that message: new models are built in Blender (skill `metr0niks-blender`, `art/hardlight/kit/`); reduce clutter and bad dressing; Sonnet agents build, an Opus agent critiques art and fit; **no generated maps, the Undercity stays one hand-made, well-crafted map** (edits go through the hand composer `tools/maps/undercity_compose.py` and `undercity.json`, never a generator); **ads are placed by street logic, not by camera view**. The plan is split into small tasks that one Sonnet agent each can do, with before and after captures at fixed stations.

Evidence:
- 40 fresh captures on main build 1dfd5808 (night is the default, plus 6 by day): [art/hardlight/playtest/2026-12-01-undercity-critique/](../../art/hardlight/playtest/2026-12-01-undercity-critique/), start with [contact.jpg](../../art/hardlight/playtest/2026-12-01-undercity-critique/contact.jpg) and the annotated map [map-roads-edges.png](../../art/hardlight/playtest/2026-12-01-undercity-critique/map-roads-edges.png).
- Capture harness: `unity/Assets/Hardlight/Tests/PlayMode/UndercityCritiqueCapture.cs` (Explicit, env `UCCR_OUT`). Its station names (e1, r1, c1, a1 ...) are the before and after stations below. The a/e/r frames use the default Shoulder lens; c frames are eye level (4.55 m); h frames are high orbits; t0 is a top-down.
- Three measurement passes from the map data and the placement code (ads, clearances, roads and edges) and one focused critique pass on 12 frames. Numbers below come from those; where a number is an estimate by eye it says so.
- Earlier work this builds on: [2026-11-23 look critique](../reports/2026-11-23-undercity-look-critique.md) and the [2026-11-25 swarm report](../reports/2026-11-25-undercity-look-swarm-report.md). Night, rain, the State fortress, the holograms and the favela layers from that round are in and are not repeated here.

Sizes used: mech 6.5 m tall (radius 1.56), walker 7.0, bulwark 7.2, elite walker 9.1, elite bulwark 9.4, Juggernaut 16.25 (radius 3.7), drones hover at 8 to 12 m, mech jet head height about 22 m. Nav needs 11 m of air.

## 1. Verdict

The district now has a mood: night, rain, warm shop light on wet ground, the market and spine junction are good (frames r1, a2, c8). What still gives it away as a game level is everything around the streets:

1. **The edge.** From above it is a lit square island in a dark moat with a ring of towers (h1, t0). Every street runs into a flat purple apron and an invisible wall (e1, e4). Only the avenue deck and the metro portals continue believably.
2. **The street layer.** Kerbs, sidewalks, crossings and markings exist only in the slum (x < 306). The avenue, the megablock streets and the podium approach are bare asphalt with stray dashes (a4, r6, t0).
3. **Blank overhead panels.** The hanging cloth over the market and spine renders as flat untextured grey squares. They read as missing textures (a2, r1, c6).
4. **Ads are aimed at the wrong height and bunched on one street.** Half of all placed ads sit on the Liberation street; the Uplink route, the avenue south of z 178 and two of the four cross streets have none.

Clearances are mostly fine for play: every solid overhead structure leaves at least 10 m. The problems are view-only dressing that clips the mech (route ad masts at 6 m, market fallback masts at 3.5 m, low awnings and blade signs) and the transit deck's cap beams one metre under the nav height.

| Heading | Score (1 to 5) | One line |
| --- | --- | --- |
| Ads placed logically | 2 | Facing is right, height and spread are wrong |
| Height clearances | 3 | Solids fine; dressing clips; deck beams 1 m tight |
| Map edge makes sense | 1 | Streets end in a dark apron and an invisible wall |
| Roads look like roads | 2 | Slum yes; avenue, megablocks and podium no |
| Roads connected | 4 | One network; one sealed alley; three streets end in the podium wall |
| Lighting | 3 | Good warm spill in the slum; avenue, megablocks and plaza flat |
| Textures | 2 | Flat ground tone, blank cloth, no marking set east of x 306 |
| Models | 3 | Kit buildings good; megablocks have no ground floor; no street furniture or edge pieces |

## 2. Findings

### 2.1 Ads and signs

What works: every board, screen and mast faces open air and a street or plaza. No ad faces a blank wall, points backwards or sits inside a building. Shop fascia signs over lit fronts are right (r1, e1 "SOUP").

Problems:
- **Height (camera framing is no longer the test; kr0 2026-12-01).** Kept as data only: the default camera is Shoulder (pitch about 12 degrees). State messaging sits above its frame: "UNITY IS MANDATORY" is cut by the top edge on the podium approach and the plaza (r6, a6). The three x440 wall screens span y 11 to 37 m; two are 25 to 27 m tall, so most of each face is never seen while playing. Rooftop boards sit at 28 to 66 m. The readable band from the Shoulder lens is about 6 to 15 m up at 20 to 40 m ahead.
- **Spread.** 8 of the 17 placed landmark ads (3 market masts, 4 route masts, 1 hologram) are on the z 195 Liberation street. The x440 avenue has 3 screens, all between z 117 and z 178, two facing each other 24 m apart; 330 m of it is bare. The z 87 and z 301 streets have none. The Uplink drop street (z 408) has one hologram, 199 m from the next ad, because `MaxRouteMasts` = 4 is used up on the Liberation route.
- **Edge-on screens.** The x440 screens face east or west across a north-south street, so a player walking the street sees them edge-on. Real cities put screens on the wall at the end of a street or on corners at junctions.
- **Inside the fight zone.** Market mast 6 at (156.5, 9, 221.5) stands inside the Liberation ring (centre 160, 205, radius 25). The market mast ring is centred on (140, 205), not on the ring.
- **Blank panels.** The overhead cloth layer is flat grey squares (a2, r1, c6). It is the most visible defect in the district.
- **Missing places.** No ads or screens on the megablock faces (a4), no transit or wayfinding signs under the deck (c1), no street-name or junction signs anywhere.
- **Palette.** The State plaza carries a pink and cyan cross sign (a6); the spine junction a pink vertical neon and a cyan board (r1); the market a cyan-blue ad (a2). The rule says pink and cyan are the Krew's and never the State's. Shop and megacorp neon is a kr0 call (question 4).
- **Kit buildings.** Wall boards and shop signs from code skip all 278 kit lots (the kit meshes carry their own baked signs), so on kit streets the only ads are masts, holograms and baked signs.

### 2.2 Height clearances

Solid structures (collision and mesh match):

| Structure | Clear height | Fits | Verdict |
| --- | --- | --- | --- |
| Transit deck slab, x 320 to 354, full length | 11 m | all but the Juggernaut | OK |
| Deck cap beams, y 11, every 16 m | **10 m** | mech, walker, bulwark; elite walker by 0.9 m | Tight: 1 m under the nav's 11 m, so nav drops a node row under each beam |
| Skybridge flats over the spine (x 354 to 428, 484 to 503) | 11 m | all but the Juggernaut | OK |
| Skybridge hump over x 440 | 17 m | Juggernaut by 0.75 m | Thin margin |
| Gateways and the walled-block gate tunnels | 11 m | all but the Juggernaut | OK |
| Megablock overhangs (bridged alley, cantilever) | 11 to 14 m | all but the Juggernaut | OK; the old "solid passage" bug is gone |
| Metro station deck | 17 m | Juggernaut by 0.75 m | Thin margin |
| Under-deck diagonal braces near columns | about shoulder height by eye (c1) | needs a check | Read as too low |

View-only dressing (no collision, so units walk through it):

| Item | Lowest point | Clips |
| --- | --- | --- |
| Route ad masts (up to 4) | 6.0 m | mech head by 0.5 m, bulwark by 1.2 m |
| Market fallback masts (if they fire) | 3.5 m | every unit |
| Mouth awnings | 3.0 m, 1.6 m proud | any unit near the wall |
| Kerb awnings (80% of bays) | about 4.1 m, up to 1.9 m proud | any unit near the wall |
| Blade signs | from 4.0 m, 1.2 m proud | any unit near the wall |
| Market strings and banners | 8.5 m above the floor | elites, drones; bulwark has 0.2 m under the standard |
| Street strings, laundry, tarps | 10.3 m (`HangLow` 11 is an absolute y, so 1 m lower than its name) | elites, drones, Juggernaut |
| Skybridge tube props (up to 6) | 14 m, 3.8 m thick | a jetting mech passes through a solid-looking tube |
| Roof frame signs | 1.5 m over the roof | a mech that jets onto the roof |
| Street lamps in the slum | lamp head about mech height by eye (e1, r1, r6) | reads too low; the 14 m sodium mast exists but is capped at 6 copies |

Scale reads mixed: shop windows about 5 m tall, a State door about 5 m (too big for a person, too small for a mech), storey-tall slum window slits (e1, r6, c6, by eye). The megablock drums have no ground floor, so their size is unreadable up close (a4).

### 2.3 Map edge

How it works now: the grid edge is an invisible wall at every height. Past it: a dark ground plane, haze, a view-only tower ring from 22 m out, monoliths and three distant highways.

| Side | What is there | Reads as |
| --- | --- | --- |
| West (x 0) | 16 m bare strip, 4 street mouths (z 87, 195, 301, 408) running into the wall; the Uplink insertion at (3, 418) sits against it | End of level (e1, e1b) |
| North and south (z 512, z 0) | 8 m bare strip, 5 street mouths and 5 alleys stopping 8 m short; State kerb wall flush to the edge; avenue deck and x440 open | End of level (e2, e4), except the deck viaduct |
| East (x 768) | Podium slab at 20 m with an open rim, metro portals at both ends | Best edge: a terrace over a deeper city (e3); no parapet |
| Inside: podium wall at x 515 | Streets z 195, 301 and 408 end flat against a 20 m wall; only z 87 has the stair | Dead end (r6) |
| From above | Lit island, dark moat, tower ring, flat skyline cards (h1 to h4, t0) | A level on a table |

Best practice: a playable edge in a city should be a believable reason you cannot go on (a closed checkpoint, a wall with shut gates, a drop, a tunnel), and the city should visibly continue past it (roads and the deck carry on, mass fills the first 50 m, haze swallows the rest).

### 2.4 Roads

- **Connected.** The streets form one network; 99.8% of free ground is one walkable piece. Three sealed pockets of 72 to 126 cells exist (x 275 to 283, z 46 to 59; x 274 to 283, z 360 to 367; x 256 to 263, z 378 to 386).
- **One sealed alley.** Alley x 222 to 236 is closed at z 385 to 403 by two roof-route lots: its north 64 m is a dead end.
- **Hierarchy is clear on paper:** avenue (82 m, with the 34 m deck), then the 30 m spine (z 195) and insertion street (z 408), then x440, then the 20 m streets, the Market Cut and the 14 to 16 m alleys. On screen the arterials look the same as side streets.
- **Road-ness by zone.** Slum (x < 306): sidewalks 2 to 3 m, kerb line as a flat decal, centre dashes, zebra crossings, manholes, drains. Good (r1, e4). Avenue, megablock streets, podium: only grime and loose lane dashes; no kerbs, no sidewalks, no crossings, no stop lines (a4, r6, t0).
- **Marking errors.** Yellow centre dashes run through crossing bars (c6). Lane dashes point several ways with no lanes behind them (r6). No stop lines or signals at any of the 8 X junctions.
- **Seams.** Asphalt, the orange under-deck floor and plaza paving meet with no kerb or joint (c1, a6).
- **Staggered slum junctions.** The slum north-south streets jog 8 to 18 m at each cross street (8 staggered T pairs). For a slum this is fine and is kept.
- **Two "plazas" are built over** (rects at (460, 107) and (388, 428), 41% and 28% covered by megablocks). Data only, not seen in play.

### 2.5 Lighting, textures, models

Lighting: the warm shop spill and the red market wash on wet ground are the best light in the district (a2, r1). The avenue, megablocks and State plaza have almost none and read flat dark grey (a4, a6, e3). There is no regular street lighting rhythm on the arterials.

Textures: the ground is one flat tone in most of the east half; no puddle, patch, oil or grate set outside the slum; no road marking atlas with rules; blank cloth.

Models: the kit buildings are good. Missing: a megablock ground floor (plinth, mech-size service doors, loading bays, pipe runs, screen frames), street furniture (tall masts at a rhythm, signal poles, bollards, barriers), and edge pieces (checkpoint gantry, shutter gate, tunnel mouth, parapet).

## 3. Standards (proposed, for this map and the next ones)

**Clearance** (metres above the floor top):
- Solid overhead structure over walkable ground: 12 m minimum, beams and girders included (one cell over the nav's 11).
- On a Juggernaut route or in its arena: 18 m.
- View-only overhead items over streets and lanes: lowest point 11 m; the market may go to 9.5 m.
- A panel, slab or tube wider than 0.3 m between 11 and 23 m must have collision or go above 23 m (jet head height 22).
- Wall-mounted items below 8 m: at most 0.3 m proud, or breakable. From 8 m up: up to 1.2 m proud.
- Masts and legs in a lane: bottom at 11 m, or the foot at least 5 m outside the lane.

**Ads (street logic, kr0 2026-12-01; the camera is not a placement rule):**
- An ad belongs to a wall or a structure and faces the street or plaza it serves. Normal along the street axis (end wall of a street, corner at a junction, wall facing a plaza) beats a wall that only faces across a street.
- Mount it as a real city would: above the shopfront band (about 8 to 14 m on a wall, never over a door or window run), flush or on a visible bracket, fixed to a wall that is solid and tall enough for it; rooftop boards stand on the roof edge they face; mast and pole ads stand on a footing at a kerb or plaza edge, never in a lane or an objective ring.
- Size follows the wall: no board wider than 70% of its wall face, none that overhangs the wall edge, none that crosses a window run.
- Scale by street class: arterials and plazas get large screens, side streets get small boards, alleys get shop signs only. At most one large ad per 60 m of street, no two facing each other across a street.
- Every arterial and every plaza has at least one ad that serves it; a street with none is a fix, a street with many is a cut.
- Faction colour: State is red, white, gunmetal, grey and sodium; pink and cyan never on State pieces.
- Hologram and landmark placement follows the same logic (sited on the plaza or street it advertises); whether it shows in a given camera is not a rule.

**Roads:** one marking set everywhere (kerb, sidewalk, centre line, stop line, crossing, arrow only where there are lanes); no line crosses a crossing; arterials get a double centre line; every X junction gets a stop line and a signal pole.

**Edge:** every street that meets the edge ends in a visible reason to stop; the first 50 m past the edge is low building mass, not a plane; the deck and avenue keep going.

## 4. Plan

Every task is one Sonnet agent, quick-fix track, view only, unless marked **sim** (full crew, protocol bump) or **art** (art-director pipeline, drafts on the Review Desk first). Each task:
1. Shoots its "before" stations with `UndercityCritiqueCapture` (or reuses the 2026-12-01 set if main has not changed those files),
2. Makes the change in the files listed,
3. Shoots the same stations "after" into `art/hardlight/playtest/<date>-undercity-<task id>/`,
4. Runs `npm test` and `utest --changed`, then pushes to main.

The harness's station list can gain new stations; never rename the existing ones.

### Wave 0: cut clutter and bad dressing (view only, runs first, kr0 2026-12-01)

Rule: fewer, better pieces. A prop earns its place by serving the street (a stall at a kerb, a lamp on a corner), not by filling space. Each task counts the dressing it removes and reports draw calls before and after.

| Id | Task | Files | Stations | Accept |
| --- | --- | --- | --- | --- |
| K1 | Measure and list what is on the streets: counts per class (props, boards, signs, strings, awnings, roof shacks) per 100 m of street, from the run log and the dressing plan code; mark every class that blocks a lane, floats, repeats more than 3 times in view or sits on nothing | read only, notes in `design/reports/2026-12-01-undercity-clutter-audit.md` | all | Audit file with a cut list |
| K2 | Apply the cut list: remove or thin the bad classes, keep lanes at least 6 m clear of props, cap repeats, drop anything the float lint flags | `Undercity/UndercityPlan*.cs`, `UndercityDressing.cs`, `HlDressing*.cs`, `StreetProps.cs` | a1 to a7, r1 to r7, c6 to c8 | Counts per 100 m drop by the audit's target; float lint green; frames read calmer |
| K3 | Remove the blank grey cloth panels now and re-add them as textured pieces in A1 only | `Undercity/UndercityPlan.Street.cs` | a2, r1, c6 | No grey square in any frame |

### Wave 1: biggest visible wins, view only (can run in parallel; one file owner each)

| Id | Task | Files | Stations | Accept |
| --- | --- | --- | --- | --- |
| A1 | Give the overhead cloth real faces: laundry, tarp and banner textures in the district palette (State banners red and white, slum cloth faded), so no grey square is left | `Undercity/UndercityPlan.Street.cs`, its material or atlas | a2, r1, c6, c7, c8 | No untextured panel in any frame |
| A2 | Re-site ad masts by street logic (footings at kerbs and plaza edges, facing along the street they serve, out of lanes and objective rings, per-route cap instead of one cap for the map); lift their lowest point to 11 m for clearance: `RouteMastLow` 6 to 11 m; masts per route instead of 4 in total (3 per route), so the Uplink street, deck and avenue get some; market masts centred on the Liberation ring and kept out of it; `MastScreenLow` 3.5 to 11 m or drop the fallback | `Undercity/UndercityLandmark.Screens.cs`, `UndercityLandmark.cs` | a2, c8, e1, r4, r5 | Masts clear 11 m; Uplink route shows at least 2; none in the ring |
| A3 | Re-place the x440 wall screens by wall logic: on end walls and junction corners facing along the street, above the shopfront band, sized to the wall, at most one per 60 m, spread down the whole avenue | `Undercity/UndercityLandmark.Screens.cs` | a1, r2, e5, e6 | At least one screen in frame on each 120 m of x440 |
| A4 | State messaging by wall logic: podium banners and plaza signs fixed to the podium and State faces they belong to, whole on their wall, facing the approach street | `Undercity/UndercityState.cs` | r6, a6, e3 | Each State notice sits whole on a State wall facing a street, none cut by its own wall edge |
| A5 | Palette pass on signs: no pink or cyan on State pieces; megacorp magenta at least 35 degrees off Krew pink (rule from the street kit) | `Undercity/UndercityPlan.Signs.cs`, `BoardPalette.cs` | r1, a2, a6 | No pink or cyan on any State piece in the set |
| C1 | Wall dressing projection: below 8 m at most 0.3 m proud (mouth and kerb awnings, blade signs start at 8 m), or tie them to break when a unit overlaps | `Undercity/UndercityPlan.Street.cs`, `UndercityPlan.Signs.cs` | a5, r1, e1, r3 | Measured projection list in the task notes |
| C2 | Overhead strings: `HangLow` to an absolute 12 (11 m clear), `MarketLow` to 10.5; lift or remove the 6 skybridge tube props (above 23 m); roof frame panels 8 m over reachable roofs | `Undercity/UndercityPlan.Street.cs`, `UndercityPlan.Roofs.cs`, `HlDressing.Props.cs` | a2, c6, c7, c8 | Lowest string 11 m (market 9.5 m) in the notes |
| R1 | Extend the street layer east: kerb, sidewalk, centre line, crossings and stop lines on the avenue lanes, x440 and the megablock streets (x 306 to 515), and on the podium approach | `Undercity/UndercityFloor.cs`, `UndercityGround*.cs` | a4, r2, a1, r6 | Every arterial frame shows kerbs and crossings |
| R2 | Marking rules: no centre line through a crossing; stop line before every crossing; arrows only where there are lanes; double centre line on the spine and insertion street | `Undercity/UndercityFloor.cs` | c6, r6, r1, r3 | No conflict left in c6 and r6 |

### Wave 2: the edge, view only (one owner for the edge file)

| Id | Task | Files | Stations | Accept |
| --- | --- | --- | --- | --- |
| E1 | West edge: a megablock wall beyond x 0 with a closed State shutter or a rubble plug at each of the 4 street mouths; kerbside dressing on the 16 m strip; the insertion becomes a gate the Krew came through | new `Undercity/UndercityEdge.cs` | e1, e1b, h1, h4 | No street ends in a plane |
| E2 | North and south: a State checkpoint gantry (barriers, closed gate, 12 m arch) at each street mouth just past the edge; fences at the five short alleys; the avenue deck keeps going as a viaduct | `Undercity/UndercityEdge.cs` | e2, e4, e5, e6, h2, h3 | Every mouth has a reason to stop |
| E3 | Fill the moat: low dense block mass (merged meshes, cheap) in the first 50 m past every edge, under the existing tower ring, with haze | `Undercity/UndercitySkyline.cs` | h1 to h4, t0 | No dark plane in the high views |
| E4 | East: a parapet along the podium rim and a canyon drop beyond it (lower plane at about y -30 with fog and tower bases) | `Undercity/UndercityEdge.cs` | e3, h2, h3 | Rim reads as a terrace |
| E5 | Podium wall at x 515: State gates, freight lifts or shutters where the z 195, 301 and 408 streets meet it | `Undercity/UndercityState.cs` | r6 | Each street ends in a door or lift |

### Wave 3: lighting

| Id | Task | Files | Stations | Accept |
| --- | --- | --- | --- | --- |
| L1 | A street-light rhythm: the existing 14 m sodium mast every 30 m along the avenue, x440 and the podium approach (raise its cap of 6); its light as a pool decal on wet ground (web-safe, no extra real-time lights) | `StreetProps.cs`, `HlDressing.Props.cs` | r2, r6, a4, e5 | Even pools along each arterial |
| L2 | Zone keys: cold white strip lights under the deck, hard red and white floods on the podium, screen spill on the megablock streets | `Runtime/Feel/HlLook.cs`, `Undercity/UndercityState.cs` | c1, c2, a6, a4 | Each zone has its own key in frame |

### Wave 4: new and updated models and textures (art)

All new models are built in headless Blender (skill `metr0niks-blender`: kit pipeline, frame, UV contract, budgets, deterministic builds, GLB checks, preview sheets; scripts under `art/hardlight/kit/`), from the existing kit first, at 0 credits. A spec in `art/specs/` first; drafts and preview sheets on the Review Desk for kr0's marks; canon only by kr0. Scenario only on a budget kr0 OKs.

| Id | What | Kind | Used by |
| --- | --- | --- | --- |
| M1 | Megablock ground floor kit: plinth, mech-size service door, loading bay, pipe runs, screen frames, State notice frames | new models | a4, r2 |
| M2 | Edge kit: State checkpoint gantry, shutter gate, rubble plug, tunnel mouth, deck continuation span, podium parapet | new models | E1 to E5 |
| M3 | Street furniture: signal pole, bollards, jersey barrier, kerb strip piece; reuse the existing 14 m sodium mast | new models | R1, L1 |
| M4 | Overhead cloth set: laundry lines, tarps, banners (if A1 needs more than a texture) | new textures, maybe meshes | A1 |
| M5 | Megablock drums: add ground-floor detail and a band of lit windows near street level | updated models | a4 |
| T1 | Wet-asphalt decal set: puddles, patch repairs, oil stains, drain grates, manholes for the east half | new textures | R1 |
| T2 | Road marking atlas with the rules in section 3 | new texture | R1, R2 |
| T3 | Ad and banner faces in State red, white and sodium, with wear and rain streaks; text from the lore-writer | new textures | A1, A3, A4 |
| T4 | Megablock trim atlas (concrete, gunmetal, stains) | new texture | M1, M5 |

### Sim changes (full crew, protocol bump, after kr0's OK)

| Id | Task | Files | Stations |
| --- | --- | --- | --- |
| S1 | Raise the transit deck cap beams from y 11 to y 13 (12 m clear) and the skybridge hump underside to 19 m; check the under-deck braces | `Gen/RaidGen.cs`, nav tests, goldens | c1, c2 |
| S2 | Open the sealed alley at x 222 to 236, z 385 to 403 (or dress it as a closed yard, view only, if the roof route must stay) | `Resources/Maps/undercity.json`, `tools/maps/undercity_compose.py` | new station at (229, 1, 370) |

Order: wave 0 first (K1, then K2 and K3), then wave 1 now (9 tasks, no shared files except where two tasks list the same file; run A1, C1 and C2 one after the other because they share `UndercityPlan.Street.cs`). Wave 2 after kr0 picks the edge concept (question 1). Wave 3 any time. Wave 4 specs can start at once; meshes wait for kr0's keeps. S1 and S2 only on kr0's go. One re-tour with the full station set at the end.

Budget: wave 1 to 3 add dressing only; each task notes draw calls from the run log (the harness logs them per shot) and keeps the night frames within 10% of today's.

## 4b. How it runs (kr0 2026-12-01)

- Builders: Sonnet agents, one per task or per file owner, working in a scratch checkout on kr0-linux (never the SailOut worktree, never while kr0 is in Play, Editor slot rules from CLAUDE.md).
- Critic: one Opus agent (the tech-artist and visual-critic briefs) judges art and fit per wave against the canon art, the palette rule and the standards above, using the before and after frames; its report goes to `feedback/synthetic/tech-artist/`. One review round per wave: one critic pass, one fix pass, one verify.
- Tests: light, per wave: `npm test`, `utest --changed` for the touched view classes; no nightly runs.
- Pushes: small commits to main after each wave, `npm test` first.

## 5. What SailOut's Undercity rebuild should inherit

- The clearance standard in section 3 (SailOut's Bell-E is 4 m, so scale the numbers to its body, but keep the rule shape).
- The ad rules: the readable band from the default camera, one large ad per 60 m, never in an objective zone, faction colour.
- The road marking rules and the edge rule (every street that meets the edge ends in a reason to stop; the city continues past it). SailOut has its own east and south horizon issue on its board row.
- The capture-station habit: fixed stations, before and after.
- Not the models: SailOut builds from the Neon City Bundle.

## 6. Questions for kr0

1. **Edge concept.** Recommended: west a megablock wall with shut State shutters; north and south State checkpoints with the deck and avenue running on as a viaduct; east a parapet over a canyon drop. Or: all four sides as one tall State wall.
2. **Raise the deck beams (S1).** 10 m clear today, 12 m recommended. It changes collision, so it is a sim slice with a protocol bump. Yes or later?
3. **City scale.** Recommended: buildings stay at human scale so the mech feels big, with mech-scale infrastructure (State gates, loading bays, the avenue, tall sodium masts). Or move doors and windows to mech scale.
4. **Pink and cyan on shop and megacorp neon.** The rule bars them from the State. Should commercial signs also avoid them (only the Krew wears pink and cyan), or may shops keep pink as long as it is tinted off Krew pink?
5. **Go for wave 1** (9 view-only tasks on Sonnet, each with before and after captures)?
