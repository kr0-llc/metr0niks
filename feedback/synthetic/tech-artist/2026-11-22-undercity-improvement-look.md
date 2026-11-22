# Undercity improvement plan: the look half (tech artist, 2026-11-22, review mode)

Read for this: kr0's 16 reference images (all BigMediumSmall Cyberpunk and Chiba City marketing renders; none were photos of Kowloon or favelas, so the Kowloon and favela input below comes from our own canon `undercity-stacks-v1` and the city table in `research/2026-11-20-cyberpunk-metropolis-kit.md`), `art/bible.md`, canon `art/levels/megacity/canon/undercity-market-v1.jpg`, `undercity-stacks-v1.jpg`, `black-market-street-v1.jpg`, the look bullets in `design/prototypes/hardlight.md`, the Foundry kit rows in `hardlight-tdd.md` (TDD-D52, the 4b budget ruling), `Hardlight/Shaders/HlFacade.hlsl`, `HlNeon`, `HlNeonHalo`, `HlStreetFog`, `HlRain`, and in-game captures `art/hardlight/playtest/2026-11-16-boards/undercity-night-boards-on.jpg`, `2026-11-20-shaders/flat2-A-night.png`, `vaults/after-street.png`. Nothing here was run or measured in Unity: every cost is an estimate until kr0's PC measures it.

House rules this plan keeps: the references are inspiration only. We never copy their signs, text or designs, and no image model (Scenario, Gemini, Trellis) ever sees them. They stay out of the repo. Look: flat/cel with the State palette. Web: about 90 draw calls, 3 kit materials, every sign in one atlas with one glow material. Fight streets 20 m or wider with 12 m clear overhead. Human-scale props stay human scale.

## 1. Honest read: today vs canon vs references

What already works: indigo night sky, ink outlines on every mass, a colour block per building kind (`HlFacade` kinds 1 to 5), lit window runs from the seed, neon signs that spill light onto their walls, the El deck overhead, State posters, and a skyline with lit windows. The captures read as "cyberpunk street". They do not read as "Undercity".

| Layer | Canon (undercity-market, -stacks) | Game today (captures above) | Gap |
| --- | --- | --- | --- |
| Massing | Accreted boxes stacked 6 to 10 high, balconies, overhangs, rope bridges between stacks, ladders, shacks on stumps | One extruded box per lot with a flat roof line; the facade shader paints the detail onto a flat wall | No depth on the face, no overhangs, no in-between bridges. The single biggest gap |
| Neon density | 8 to 12 signs per frame at 3 heights (stall, first floor, upper stack), vertical blades, small plates | 2 to 4 signs per frame, nearly all in one band 4 to 7 m up, mostly horizontal boxes | Too few, too level, too similar |
| Signage layers | Stall boards, projecting blades on arms, roof frames, hand plates, a pictogram sign (the circuit hand) | Wall boxes, State and commerce billboards, rooftop boards on scaffolds | Missing: blades on arms, pictogram signs, small plates, sign stacks |
| Set dressing | Tarps, laundry, trash bags, fire barrels, stalls with goods, water drums, cages | Bollards, kiosks, vending, wrecks, grey barricades | The street floor and the wall feet are empty |
| Rooftops | Satellite dishes, water tanks, shacks, antennas, laundry lines | Flat parapets, a few AC boxes | The skyline silhouette is too clean |
| Cables | Bundles swagged across every gap and down every pillar | None visible in any capture (city-planning row 2 lists cable) | Missing |
| Light mood | Warm light pouring out of open stalls, sodium lamps on the pillars, rain, puddles holding neon | Closed shutters, rain off by default, flat dry asphalt with hatch strokes; night only after the boss | The light comes from signs, never from inside the buildings |

Against the references: the BMS packs show three things we lack. (1) Every building has a base, a middle and a top. (2) Clutter (AC units, pipes, conduit, sign arms) is snapped to the floor and bay grid, so density reads as order and not noise. (3) The signs form a family of typed shapes: tall blades, pill ovals, round plates, wire-frame neon letters on a grille, and glow strips running along the megablock bands. We take the structure and the density. We leave the surface: 4K grime, real-world scripts and photoreal tubes.

## 2. Cartoony cyberpunk on our look: translate, don't copy

1. **Silhouette over surface.** At game zoom (3 to 4 px per metre), anything under about 0.5 m is noise. Clutter ships as clusters that read as one shape: an AC stack of 3 to 6 units on one bracket, a cable bundle of 3 lines, a laundry line with 6 garments. Each cluster is one mesh, and the outline pass inks it as one silhouette.
2. **Flat colour, at most two bands.** One colour block per mass from a trim atlas. No grime textures. Grime is a value step, as `HlFacade` already does it: a darker base band and a darker sill streak. Paper grain and the cel bands do the rest.
3. **Lines come from geometry.** Seams that should ink must be real breaks in depth or normal (an inset, a lip, a gap). Baked normal-map detail draws no line in our outline pass.
4. **Palette roles.** Structure uses the State set: gunmetal `3b4048`, greys, off-white, sodium `ff9a2e` as light only, and State red as marks and stripes. Commerce neon is amber, violet, lime and white. Crew pink `ff4f9a` and cyan `38e1ff` appear only on crew tags and on the shop-neon allowance (city-planning, kr0 2026-11-07). Neon stays the only saturated light.
5. **Chunky, not bigger.** Props stay true to human size (a door is 2 m, an AC unit 1 m). The cartoon comes from fat bevels, oversized brackets and thick sign frames, never from scaling a prop up.
6. **Translation table.** PBR grime becomes value bands. Real Japanese, Korean and Chinese text becomes an invented glyph script. Glass neon tubes become a flat emissive stroke plus `HlNeonHalo`. Glossy wet asphalt becomes flat puddle decals tinted by the nearest sign (no SSR). Posed realistic people become nothing, or flat silhouette cards inside lit stalls.

## 3. Changes in phases

**Phase 0: concept first (art director; must land before Phases 2 to 4 are built).** Three boards from our own written briefs and our canon (ASSET-019 undercity images, black-market-street, the ink boards), never from the BMS images:
(a) an Undercity fight street at the game camera with a mech for scale, 20 m street, 12 m clear;
(b) a Kowloon stack block plus a favela terrace on stumps;
(c) a sign kit sheet: the 8 shapes and the glyph script.
kr0 marks them on the Review Desk. Cost: about 3 drafts x 5 seeds within the credit budget. Phase 1 needs no concept.

**Phase 1: light, fog, rain, glow (shader and look values only).** Behind `look undercity on|off` for A/B.
- **Interior glow:** open stall and shop mouths become emissive quads on the glow material, in warm tungsten `ffd08a` with a darker inner band, so light comes out of the buildings.
- **Puddle decals:** puddles at the wall feet pick up the colour of their sign's spill.
- **Rain:** on by default at Undercity night.
- **Fog:** a thicker low warm band under the decks (`HlStreetFog` `_HlFogB` per district).
- **Flicker:** steady, hum, stutter and dead-segment states, one per sign by placement hash (view only).

Cost: 0 to 2 draw calls (the decals merge per chunk), about 0.1 to 0.3 ms at 1080p, no new pass, no new variant if flicker lives in `HlNeon`'s existing `_Hum`. Risk: puddles can read as holes in the flat floor. Keep them one value step only.

**Phase 2: neon sign kit (our own signage).**
- **Shapes (8):** vertical blade on an arm, horizontal box, pill oval, round plate, open wire-frame letters on a grille, arrow, stacked blade cluster (3 blades), roof frame.
- **Glyphs:** an invented Undercity script of 24 glyphs. Thick strokes, readable at 4 px per metre, never real CJK, Latin brands or BMS letterforms. Pictogram signs (wrench, bowl, chip, eye, cog) carry the meaning. Lettering from `content/text/` stays optional, per the bible.
- **Colour roles:**

  | Sign | Colours |
  | --- | --- |
  | Food | amber |
  | Repair, salvage | cyan and lime |
  | Bars and the Bazaar | violet and white |
  | Crew-friendly shops | pink allowance |
  | State notices | white on red, unlit or a cold flood; never neon pink or cyan |

- **Made:** Blender script (next to `art/hardlight/kit/foundry/blender/`) builds the frames and arms. The glyphs are hand-drawn vectors packed into one 2048 atlas. Every sign is one glow material and merges per 64 m chunk.
- **Placement:** a three-height rule (stall 2 to 4 m, blade 4 to 10 m, roof 12 m and up), 2 to 3 signs per 8 m of frontage in market bands. Blades project at most 1.2 m and never into the 20 m fight lane.

Cost: about 4 to 6 draw calls visible. Spill stays at the existing 16 lights. Risk: density versus readability of enemies' red lamps. Keep red out of commerce signs.

**Phase 3: set dressing kit (human scale, clustered).**
- **Kit:** AC stacks, pipe and conduit runs snapped to bays, cable bundles (swagged spans above 12 m and down the pillars), laundry lines (above 12 m in fight streets, lower in alleys), water tanks on legs, satellite dishes, antennas, rooftop shacks, market stalls with awnings and goods, tarps, trash-bag piles, fire barrels, water drums, barriers, bollards, and a metro entrance (stairs down, canopy, a pictogram blade).
- **Made:** a Blender-scripted kit in one Undercity trim atlas, with one cluster per mesh. Spans (cables, laundry) are generated as curves between anchors at build time, then baked per chunk.
- **Placement:** wall feet within 3 m of the facade, rooftops, and the gaps between stacks. Nothing in the 12 m headroom over a fight lane. Nothing within 6 m of a sniper perch or spawn, the same rule the boards follow.

Cost: merged per material per 64 m chunk gives about 6 to 10 draw calls visible. GPU-instance only for pieces repeated over 50 times. No shadows on props under 2 m. Risk: dense thin cables make the outline boil and alias on the web build. Give cables a 0.15 m minimum gauge and fade the outline past 60 m.

**Phase 4: facade variety (three archetypes, base, middle and top).**
- **Megablock:** State-built, 48 to 100 m, repeating 4 m bays, gunmetal and off-white, red State stripes, glow strips on every third floor band. These are the backdrop walls of the valley.
- **Kowloon stack:** fused boxes 16 to 48 m, each floor offset 0.5 to 1.5 m, cage balconies, bridges between stacks, AC and cable cover, sign stacks. This is the hero of the Undercity.
- **Favela terrace:** 2 to 4 storey cubes on stumps and slopes, painted plaster in muted blocks (terracotta, ochre, teal and cream, pushed 18 points toward grey at night), outside stairs, rooftop shacks.

Made: Blender-scripted grammar on the 4 m bay and 3 m floor grid, one Undercity trim atlas. The voxels stay the truth for collision, sight, nav and breaking, as TDD-D52 already rules for the Foundry kit. Cost: about 15 to 25 draw calls visible (megablocks far, stacks near). Triangles unmeasured: target 150k visible on web. Risk: overhangs and bridges can block the third-person camera or hide enemies. Keep stacks out of the first 6 m above the walk lane and test camera collision.

**Budget (web, estimates).**

| Item | Estimate |
| --- | --- |
| Draw calls, Phases 1 to 4 | about 25 to 43 added. The current Undercity count is unmeasured; measure first, and if it is over about 50, merge the old dressing into chunks before adding |
| Material 1 | Undercity trim (structure and dressing, opaque) |
| Material 2 | Glow (sign atlas, windows, stall interiors) |
| Material 3 | Alpha-cutout for wire grilles, cages and fringe, reserved, used only if the concept needs it, because overdraw on integrated GPUs is the main risk |
| Download size | Two 2048 atlases at about 4 to 6 MB compressed, against the 200 MB itch cap (189 MB used) |

## 4. Canon and style flags for kr0 (kr0 decides; I propose wording only)

1. **Line and texture.** "Flat/cel with the State palette" replaces the bible's ink hatching for buildings. The bible still says ink, hatching and Grime Micro's grime. The art director should propose a bible line.
2. **Signs.** An invented glyph script replaces the CJK-looking signs in-game and in canon `black-market-street-v1` (real Chinese and English).
3. **Favela colour.** Painted plaster blocks bring more hue into the structure palette. Check they stay under the neon.
4. **Rain.** Rain and puddles on by default at Undercity night reverses kr0's 2026-11-14 "rain off by default".
5. **Process.** `metr0niks-blender` skill not found in either checkout. The kit would follow the Foundry scripts in `art/hardlight/kit/foundry/blender/` until it exists.
6. **Licence.** The packs' "no AI use" terms differ from `research/2026-11-21-bigmediumsmall-packs.md` ("No AI clause"). That note needs a correction.

**Needs kr0's PC:** a draw-call and triangle count for the current Undercity at game camera (web build), before and after captures per phase at the same camera, and GPU ms at 1080p.
