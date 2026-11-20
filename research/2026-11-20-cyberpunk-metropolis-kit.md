# Real cyberpunk metropolises: what a Foundry Belt kit should copy

2026-11-20, for the Foundry Belt modular city kit (thread "Build Foundry Belt modular city kit"). kr0 on the Review Desk (`q-foundry-op2-look`): "we need some concept art and a dedicated team building it so it looks like a real city ... use unity assets or have agents study cyberpunk metropolises and create some sort of modular kit so the buildings don't look random. We also want things to be performant." This note is the study; the concept art (ASSET-079) and the kit spec build on it. Research, not canon.

## Why the op 2 blocks read as random

Captures in `art/hardlight/playtest/2026-11-19-foundry-op2/`: each building is one extruded box with a texture, sizes picked per lot, no shared floor height, no base, middle and top, no street wall. Real dense cities read as cities because of four things the boxes lack:

1. **A shared grid.** Floors repeat at one height (3 to 4 m), bays at one width (4 to 8 m). The eye reads a rhythm and believes the scale.
2. **Base, middle, top.** A ground floor that is different (shutters, shop fronts, loading doors, a canopy), a repeating middle, a cap (parapet, water tanks, roof shacks, signs, plant).
3. **A street wall.** Buildings meet the pavement edge and each other; gaps are deliberate (alleys, yards, gates), not leftover.
4. **Layers of clutter on the grid,** not instead of it: pipes, cables, AC units, signs, fire escapes, all snapped to the same bays.

## The cities to study, and the one thing to take from each

| City (district) | What to take | Kit piece it implies |
| --- | --- | --- |
| Hong Kong, Mong Kok and Yau Ma Tei (tong lau tenements) | 4 to 8 storey walk-ups at the street wall, projecting signs on steel arms, enclosed balconies, AC units in every bay | Tenement facade module (4 m bay, 3 m floor), sign arm, AC cluster |
| Kowloon Walled City (gone, well documented) | Accretion: blocks fused into one mass, rooftop as a second street, pipes and cable bundles everywhere | Rooftop shack, cable bundle, bridge plank between roofs |
| Chongqing (Hongyadong, Liziba) | Vertical layering: the street on level 0 and level 6 at once, bridges and stairs between them, a monorail through a block | Deck and stair kit, building-to-building bridge, rail through a block |
| Shenzhen urban villages ("handshake buildings") | Narrow canyons between tall thin blocks, 2 m apart, cables strung across | Narrow alley set, overhead cable spans |
| Tokyo, Shinjuku and Kabukicho; Osaka Dotonbori | Vertical sign stacks on facades, neon layered over plain concrete | Vertical sign stack (picture-only), facade light strips |
| Seoul, Sewoon Sangga and Euljiro | A megastructure spine with small workshops in its base | Workshop shutter base module |
| Ruhr (Zollverein), Pittsburgh, Nizhny Tagil, Baosteel | The foundry itself: sawtooth halls, gantry cranes, slag yards, conveyor bridges, stacks, cooling towers; huge simple shapes | Hall bay module (sawtooth roof segment), conveyor bridge, stack, gantry |
| Detroit and Gary (decline) | Rust, broken glass, plated windows, rail spurs through the street | Damage variants: boarded bays, missing panels |

## The three game directions in the concept round

- **Jet Set Radio (Tokyo-to).** Flat colour blocks, thick black outlines, exaggerated chunky shapes, tilted perspective, graffiti on every wall, sunny or dusk sky. Take: cel shading and outlines (already accepted), big readable colour masses, crew tags as the hero colour. Risk: too cheerful for the State.
- **Overwatch (Hanamura, Busan, Junkertown, Route 66).** A strong kit with hero landmarks; clean material breakup (one material per mass, trims at edges), hand-painted texture with little noise, every lane readable from the third-person camera. Take: bevelled, slightly oversized trims; a landmark per block; readable lanes and high ground. Risk: too clean for "grimy future".
- **Cyberpunk dystopia (Blade Runner, Ghost in the Shell, Akira, Kowloon).** Rain, haze, sodium light, brutalist mass, State red as the only saturated colour, crowd clutter. Take: mood and the State palette. Risk: noise; the mech and the objectives disappear in it.

The pick sets the kit's surface rules, not its shapes: all three use the same modular grid below.

## What makes a modular kit cheap (the web build too)

- **One grid:** 4 m bay, 4 m floor for halls and 3 m for housing, 8 m multiples for footprints (matches `design/city-planning.md` section 4).
- **Trim sheets, not unique textures:** one 1024 or 2048 trim atlas per faction set (Foundry, Slum, State), shared by every piece, so a whole district draws in a handful of materials.
- **Static batching and GPU instancing:** a piece repeated hundreds of times (a hall bay, an AC unit) is one mesh drawn instanced; whole buildings merge into one mesh per material per 64 m chunk at load.
- **Three LODs plus an impostor box** for anything over 48 m away; the third-person camera rarely sees past 250 m in the 600 x 480 m district.
- **Decals for variety:** grime, tags, posters and signs as decals or a second UV set, so ten facades come from one mesh.

## Unity assets checked before

`research/2026-11-04-asset-packs.md`, `research/2026-11-13-asset-store-free-cyberpunk.md` and `research/2026-11-16-asset-store-free-street-props.md`: no pack matches the ink look; Quaternius Downtown City MegaKit (CC0) and Neon City (Anras, URP) are the nearest world bases. A pack gives geometry only; our look comes from the ink shader and our own trim sheet, so a pack is useful as a blockout source, not as the look. The kit spec decides after kr0 picks a direction.
