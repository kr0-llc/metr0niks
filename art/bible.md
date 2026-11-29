# Metr0niks art bible

The one page every art prompt, spec and review checks against. Working version, 2026-11-02. kr0 picked **Grime Micro** as the voxel prototype's style (2026-11-02, from `art/voxel-boards/`); Hardlight Raid uses the ink look (`art/boards-hardlight/ink-*.jpg`, `prompts.json` looks.ink). The palette, shape language, scale and red-government rule apply to both; anything below that kr0 has not said is marked *working* and can change on kr0's word.

## Identity

Renegade crews build ~8 m mechs out of scrap to fight a dystopian city government, at night, in the rain. The crew's machines look hand-made and loved; the government's look issued and identical. Every frame should answer: whose street is this?

## Style: Grime Micro

- Fine voxels with per-voxel colour noise, light chips on exposed edges, grime darkening upward from the street to about 9 m.
- Wet glossy streets, ambient occlusion, low bloom. Light does the storytelling: sodium orange for the government, neutral fill on the crew so their colours stay true.
- Hand-painted pink and cyan crew tags on walls and armour.
- References: `art/voxel-boards/b-grime-micro.png` (the pick), Tim-o canon in `art/characters/tim-o/canon/` (mech design language).

## Palette

| Role | Colour | Hex (*working* except pink) |
| --- | --- | --- |
| Brand pink, crew tags, the 0 in kr0 / Metr0niks | pink | `#ff4f9a` |
| (the 0 reads as a zero, leetspeak: a slash sits BEHIND the ring and pokes past its top and bottom; kr0 2026-11-23) | | |
| Crew hacker light, Netsight, crew rim | cyan | `#38e1ff` |
| Crew mech body (Tim-o family) | salmon / peach | `#e8a07e` |
| Crew mech accents | sage / pale green | `#a9c7a0` |
| Government units and their lasers (**canon**, kr0 2026-11-02) | red | `#e0283c` *working hex* |
| Street lamps (light only, not a unit colour) | sodium orange | `#ff9a2e` |
| Government armour frames | dark gunmetal | `#3b4048` |
| Foundry blast furnace works (soot rust; kr0 2026-11-23, "Soot rust and gunmetal", tech-artist option B) | furnace shell, cast house, chimney and hot-blast mains; hearth band | `#643834`; `#4a2c2a` |
| Night, shadow | ink blue-black | `#0e1118` |
| Wet street highlight | cold grey | `#8a94a3` |

Rules: pink and cyan belong to the crew. **Government units and their lasers are red** (kr0, 2026-11-02, canon; `feedback/human/2026-11-02-megapolis-battlefields.md`): red armour, red lamp eyes, red laser beams, on dark gunmetal frames. Sodium orange stays as street-lamp light, never a unit colour. Never put government red on a crew mech, and never give the government pink or cyan. **State palette (kr0, 2026-11-16, Review Desk q-state-red-skin):** red, gunmetal, white, grey, sodium orange, etc. State-issued bodies (walker, drone, Bulwark, boss, and the rest) draw from this set, not red alone; the earlier "sodium orange is never a unit colour" line is superseded for the State. Fleet colour work (ASSET-062 and the State skins) starts from it. Open: the lore entry `faction.government` still says clinical white, blue and sodium orange; proposed LORE-D1 waits for kr0.

## Shape language

- **Crew:** rounded torsos, asymmetric bolt-on parts, visible repairs, one big readable tool per frame, a single lens or eye.
- **Government:** hard angles, symmetric, matching panels, many small red eyes, hazard bands.
- **Readability at game zoom:** a mech reads by silhouette and one colour block at 3 to 4 px per metre. Small detail is noise; give enemies lamps so they read in the dark.

## Scale

Mechs ~8 m (kr0, 2 November 2026: "lets make the mechs 8m for now"; was 10 m). Enemies keep their size ratio to the mech. Doors, street lamps and cars are the scale cues: a door is 2 m, a street lamp 6 m, a tenement floor 3 m.

## Foundry works palette (PROPOSED, kr0 to mark)

Proposed by the tech artist 2026-11-24 (kr0 picked option A of the Foundry mega-factory scope). Not canon until kr0 marks it. It widens the works row from the four heroes (accepted 2026-11-23, "Soot rust and gunmetal") to the whole Foundry district, housing included.

- **The set:** soot rust `#643834`, hearth `#4a2c2a`, gunmetal `#5c6074` and `#22232e`, dome grey `#8a8f9c`, bone bands `#e8dcc4`.
- **Working steps (new, need kr0):** a lighter rust `#7a4a40` for housing masses, warm concrete `#6e675c` where the kit had mustard or ochre walls, a mid gunmetal `#3a3d4d` where it had teal, dark glass `#3e4650`, pillar grey `#6f747f`, deck `#46423e`. Hazard banding on the floor may keep a dull ochre.
- **Every ink role on the Foundry** maps into the set, including the kit's brick, teal, mustard and blue on housing, halls and shops. Housing keeps its shape, lit windows and laundry; it lives under the works' soot.
- **Shop and housing neon** is sodium `#ff9a2e` and warm white `#fff0d0`, as the Undercity's was.
- **The only loud colours** stay the crew's pink and cyan, State red (State marks only) and molten orange (heat). No other saturated hue on a wall.
- Other districts keep their palettes. Switch: `look works on|off`.

## Text in images

Image models ignore "no text". Generate without words, then add any signage in-engine or in post from `content/text/`. Text an image model wrote is never lore (`lore/style.md`).

## Never

Real brands, logos or cities. Government red on crew; pink or cyan on the government. Gore. Drafts on a `reference.html`.
