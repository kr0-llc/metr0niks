# Metro Lab captures: city-planner review

Nov 2, 2026 · city-planner (synthetic) · Seed 4, Default 2560 x 2560 m, plus Manhattan 6144 x 2560 m · Against `design/city-planning.md`, `art/style/hardlight-ink.md` and the canon in `art/levels/megacity/canon/`.

Captures: `art/metro-lab/unity-seed4-default-{overview,avenue,plaza,interchange,layercake,junction,factory,hospital,slum,base}.png`, `manhattan-overview.png`, `network-overlay.png`, `ink-pass2-after-{overview,street,avenue}.png`.

## Verdict

The scale pass works. Streets fit an 8 m mech with room to spare, the avenue canyon and its viaduct read, the interchange is a real stacked structure, the factory chimneys work as a landmark, and the budget holds (plan 34 ms at Default and 196 ms at Manhattan, about 80 live chunks). The city does not read yet. From above it is one lavender field of flat-roofed boxes with no height gradient and no red core. The slum is a block of tall tenements, the security base is hidden among towers, and lines still end at the city edge as cut decks over nothing, which is kr0's "stops abruptly" complaint. Pink and cyan are used as general street neon, including on the government avenue. It looks clean and uniform, not dystopian.

Counts: **5 High, 8 Medium, 3 Low** (16 findings).

## High

**H1. Lines end as cut decks at the city edge, and one leg may dangle inside the city.** In `unity-seed4-default-slum.png` the highway deck stops dead at the city rim over the void. In `network-overlay.png` the lower-left highway (pink) runs from the west edge and appears to stop about a quarter of the way in, with no interchange or T in view. The rule allows an "edge portal", but nothing is built there, so a legal end looks like a dead end.
- Rule change: an edge endpoint must be built as one of these: (a) a **run-out**, where the deck keeps going 256 m past the city rectangle on pillars into the fog over an outer-sprawl skyline card; (b) a **tunnel portal** wall 32 m wide x 16 m tall, cut into a retaining wall; or (c) a **State checkpoint gantry** (GovRed) on the deck at the edge. Rail uses (a) or (b).
- Check: every highway and El endpoint has a portal object of one of these kinds. Overlay: endpoint markers in green (legal) or red (dangling). Confirm the lower-left leg in the plan graph. If it ends mid-city, it must end in a T junction.

**H2. Districts don't read from above.** In `unity-seed4-default-overview.png`, `ink-pass2-after-overview.png` and `manhattan-overview.png`, towers of similar height and colour fill every zone. The core shows no red, the spires don't stand above the Stacks, the Foundry Belt is grey, and the canon city map's bands (red core, wedges of slum, industry tinted to one side) are missing.
- Generator: make the zone height bands hard caps, not just weights. Give each zone a roof and wall colour set: core Slate with GovRed roof rings; Xenu Spire Glass and Cream with holo crowns; Stacks Stone and Indigo; Foundry Rust and Ochre; slum dense Rust and AwnRed roofs at 16 to 64 m.
- Check: median roof height per zone runs core > corporate > Stacks > industry > slum, with a step of at least 48 m between core and Stacks. At least 70 percent of lots in each zone use that zone's palette.

**H3. The slum is not a slum.** `unity-seed4-default-slum.png` shows 64 to 100 m tenements with the same window grid as the megablocks, wide streets, and no alleys, shacks, trash, market squares, cables or laundry. The patch also sits at the city edge, not pressed against the core or spires. In `unity-seed4-default-hospital.png`, a low Rust and AwnRed cluster sits one street west of the hospital. If that cluster is a slum patch, it breaks "never touches a hospital".
- Generator: apply section 3 as written. Slum blocks split into 8 to 24 m lots with 8 m alleys every 32 m. Tenements are 16 to 64 m plus rooftop shacks. Each tile gets a 32 x 32 m market square and one 24 m fight street. Cables and laundry go above 12 m (ASSET-031 cables).
- Check (already in section 6, now failing visibly): median height of slum lots at most 48 m; ground coverage of slum blocks at least 80 percent; every slum tile touches a core or Xenu Spire tile; no slum tile within one tile of a hospital.

**H4. The security base can't be found.** `unity-seed4-default-base.png` shows a row of hangar bays (good) and a pale drone tower lower than its neighbours. It has no surveillance spire with the searchlight cluster (kr0: keep it), no perimeter wall, no turrets and no red floods. Towers of 200 m and more bury it. The canon `security-base-v1.jpg` is a walled red compound that reads at a glance.
- Rule change: around each base site, a **clear ring** 64 m deep where buildings are capped at 48 m. The spire is at least 64 m taller than anything within 192 m. A 16 m perimeter wall has a turret every 48 m. GovRed floods light the apron and the hangar mouths.
- Check: spire present, with 6 or more lights; the height-cap ring holds; the hive has 6 or more cradles, each with a red light.

**H5. Pink and cyan go beyond crew tags and holograms (the verifier's note, confirmed).** In `ink-pass2-after-avenue.png` and `unity-seed4-default-junction.png`:
- pink ground-floor neon bands run along the avenue walls, which is government core;
- pink strips light the undersides of the sky bridges;
- tall pink and cyan stripes run up tower faces (overview, base, Manhattan);
- cyan bollards stand every 16 m along the avenue;
- cyan window lights appear in every zone.

`hardlight-ink.md` (palette rules, and line 96: megacorp ads are "glossy cyan and magenta") allows corporate ads, so my section 4 rule needs to be precise:
- Rule change: brand pink `#ff4f9a` only on crew tags and crew holograms. Cyan only on holograms, Netsight, metro and El signage, and corporate ad panels (ASSET-030b) on corporate lots. Corporate ads use **magenta**, a separate entry next to pink, never `#ff4f9a`. Core and avenue walls carry State red propaganda (ASSET-030a) and Sodium floods, never pink. Bollards are unlit or Sodium. WinCyan windows only on corporate lots.
- Check: no `#ff4f9a` emissive on government or core lots except tag decals; cyan emissive only on corporate lots, stations and holograms.

## Medium

**M1. The interchange underside is empty, and the ramps look like stairs.** In `unity-seed4-default-interchange.png` and `-layercake.png`, the ground under the decks is bare paving, against the rule "Undercity market fills it" (canon `undercity-valley-v1.jpg`). The 1:4 ramps render as stepped voxel stairs. An inner diagonal deck in the interchange capture seems to end in a point, so check it. Fix: fill the market under the decks (keep a 40 m lane loop clear for mechs). Draw ramp surfaces as sloped decks. Check: every ramp ends on a deck or an arterial.

**M2. The overlay hides the rail logic.** In `network-overlay.png` only highways (pink) and one El line (cyan) are coloured. Line 1 on the avenue viaduct and the metro are not, and the El line appears to run parallel to the avenue rather than across it, so the Junction station is not shown as a crossing. Fix: give each network kind its own overlay colour, and mark stations, junctions and endpoints. Check: Line 2 is perpendicular to Line 1 and meets it at the Junction station.

**M3. Streets have room but no cover, and something stands in a lane.** In `ink-pass2-after-street.png` the 40 m street fits the mech, but it is bare, and a tall column stands in the middle of the travel lane. Rule: nothing stands in the travel lanes of an arterial or local except the pillar row under a highway or El, which must sit on a median. Add a cover piece at the kerb every 48 to 64 m (barrier, kiosk, wreck, trash heap; 4 to 8 m tall). Check: no prop or pole cell inside a lane, and cover density per 100 m of street at least 1.5.

**M4. The hospital reads only from straight above.** In `unity-seed4-default-hospital.png` the cross-shaped tower reads in plan, but it has no helipad ring, no cyan ring glyph, no ambulance ramp and no queue of shacks at the gate, and the podium is an empty grey slab. From the street it is a generic block. Fix: build section 4's cues. Also raise the ward tower to the 120 to 160 m band so it stands above the slum next to it.

**M5. Repetition: flat roofs, one window grid, identical boxes.** Every capture shows the same flat roofs and window rhythm, and the plaza cover is a set of identical boxes. Fill with canon sets:
- **ASSET-031 trim kit:** water tanks, AC banks, dishes and antennas on 60 percent of roofs under 120 m; fire escapes on Stacks and slum facades; cables between slum buildings above 12 m.
- **ASSET-029 shop signs:** ground floors in slum, market and Stacks, one sign shape per shop kind (8 kinds).
- **ASSET-030 billboards:** State red (030a) on the core, avenue walls and highway gantries; megacorp ads (030b) on corporate faces and on facades facing the highway.

Rule: no two neighbouring lots share both facade and height band.

**M6. The factory is the best landmark but is missing its signature cues.** In `unity-seed4-default-factory.png` the sawtooth halls and 8 chimneys read. Smoke plumes, robot-arm gantries, the giant holo limb and a siding are missing (the freight line is off by default). Fix: plumes first, since they read from 2 km. Add a stub siding, ending at buffer stops, even when Line 3 is off. The red chimney caps break "red only on government" (corporate site): use Ochre bands instead.

**M7. The city edge is a void.** The city ends as a square slab on lavender (overlay, slum capture). The canon city map has a coast, piers and an irregular rim. Rule: two sides are sea wall and piers, two sides are outer sprawl drawn as skyline cards in the fog. Highways leave over bridges or through portals (H1).

**M8. The Ministry tower and the plaza don't say "government".** `unity-seed4-default-plaza.png` shows a voxel dome, a cyan-barred obelisk and sodium lamps. No stepped ziggurat with red setback rings is identifiable, and there is no checkpoint, propaganda or red. Fix: place the Ministry on the plaza axis, opposite the avenue mouth, with GovRed rings. Swap the cyan bar on the obelisk for red, and the box cover for metro kiosks, checkpoint booths and propaganda plinths.

## Low

**L1. Red highway parapet lamps on every pillar** use up the scarce government red and dilute the core. Keep them only at ramp ends, checkpoints and edge portals.

**L2. The Manhattan preset repeats one tower grid across 6 km.** The Xenu Spire clusters (one per 2 km) and the three interchanges don't stand out. Once H2 is fixed, re-check this preset first.

**L3. The overlay uses crew pink and cyan for highways and El,** which muddles palette reviews. Use debug colours outside the palette (white, yellow, green).

## Concept art requests (for the art-director)

- None new. ASSET-029, 030 and 031 and the megacity canon cover every fix above. If needed after M1, a single plate of the interchange underside market at the 24 and 40 m deck heights.

## RAG queries still needed (no Bash this run)

- `npm run lore:ask -- "State propaganda megacorp ads colour"`, to confirm whether the magenta in megacorp ads is a separate entry from brand pink.
- `npm run art:find -- "edge portal tunnel checkpoint highway"`, for any approved edge treatment.
