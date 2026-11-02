# Metr0niks art bible

The one page every art prompt, spec and review checks against. Working version, 2026-11-02. kr0 picked **Grime Micro** as the style (2026-11-02, from `art/voxel-boards/`); anything below that kr0 has not said is marked *working* and can change on kr0's word.

## Identity

Renegade crews build ~10 m mechs out of scrap to fight a dystopian city government, at night, in the rain. The crew's machines look hand-made and loved; the government's look issued and identical. Every frame should answer: whose street is this?

## Style: Grime Micro

- Fine voxels with per-voxel colour noise, light chips on exposed edges, grime darkening upward from the street to about 9 m.
- Wet glossy streets, ambient occlusion, low bloom. Light does the storytelling: sodium orange for the government, neutral fill on the crew so their colours stay true.
- Hand-painted pink and cyan crew tags on walls and armour.
- References: `art/voxel-boards/b-grime-micro.png` (the pick), Tim-o canon in `art/characters/tim-o/canon/` (mech design language).

## Palette

| Role | Colour | Hex (*working* except pink) |
| --- | --- | --- |
| Brand pink, crew tags, the 0 in kr0 / Metr0niks | pink | `#ff4f9a` |
| Crew hacker light, Netsight, crew rim | cyan | `#38e1ff` |
| Crew mech body (Tim-o family) | salmon / peach | `#e8a07e` |
| Crew mech accents | sage / pale green | `#a9c7a0` |
| Government lamps, warnings | sodium orange | `#ff9a2e` |
| Government armour | clinical white and blue (lore), gunmetal on the boards | `#e6ebf0`, `#2f5d8a`, `#3b4048` |
| Night, shadow | ink blue-black | `#0e1118` |
| Wet street highlight | cold grey | `#8a94a3` |

Rules: pink and cyan belong to the crew; orange belongs to the government. Open: the lore entry `faction.government` says clinical white, blue and sodium orange, while the voxel boards used gunmetal and orange; kr0 to pick. Never put government orange on a crew mech (the boards drifted Tim-o toward orange: watch for it).

## Shape language

- **Crew:** rounded torsos, asymmetric bolt-on parts, visible repairs, one big readable tool per frame, a single lens or eye.
- **Government:** hard angles, symmetric, matching panels, many small red or orange eyes, hazard bands.
- **Readability at game zoom:** a mech reads by silhouette and one colour block at 3 to 4 px per metre. Small detail is noise; give enemies lamps so they read in the dark.

## Scale

Mechs ~10 m. Doors, street lamps and cars are the scale cues: a door is 2 m, a street lamp 6 m, a tenement floor 3 m.

## Text in images

Image models ignore "no text". Generate without words, then add any signage in-engine or in post from `content/text/`. Text an image model wrote is never lore (`lore/style.md`).

## Never

Real brands, logos or cities. Government orange on crew. Gore. Drafts on a `reference.html`.
