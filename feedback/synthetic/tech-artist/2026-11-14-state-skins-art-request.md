# Art request (no spec number yet): State fleet colour study sheet

From: tech-artist, 2026-11-14. For the art thread (art-director) to assign an ASSET number and run. Not canon; for kr0 to mark on the Review Desk. Context: `feedback/synthetic/tech-artist/2026-11-14-state-skins-review.md`.

## Why

kr0: the government bots read "mostly red", one red for everything. The canon sheets already have gunmetal, hazard stripes and cream, and the game lost them. We need to choose the family before we touch shaders.

## Deliverable

One study sheet per variant, three variants A, B, C (3 images, plus at most 2 rerolls of the best one). Each sheet: walker, riot drone, sniper, Bulwark, tick drone and Elite walker side by side, front three-quarter view, same ground line, in the ink look on cream paper (art/style/hardlight-ink.md: thick black contour, wobble, flat washes, two tone bands per surface, no gradients, no gloss). Label strip under each unit: role-colour hex and unit name in hand lettering. Do not redraw the silhouettes; take them from the canon sheets.

Budget: at most 300 CU. Suggested split: 3 first passes plus up to 2 rerolls, about 60 CU each on a Gemini/Scenario image model (not Tripo, no meshes). Stop at 300; report what was spent.

## Palette system to respect (hexes are working values; the sheet may drift slightly)

- Role red (hue 350 to 10 degrees): crimson `b8283c`, brick `a63a34`, signal `d4303a`, oxblood `8e1830` / `620a12`.
- Gunmetal: `3a3d4d` mid, `5c6074` light, `22232e` dark.
- Bone stencil: `e8dcc4` (number plates, stencils).
- Hazard: `ffc21a` yellow on `15121c` black, diagonal bands, matte.
- Lamp: idle sodium amber `ff9a2a`, hunting red `ff2a3c`.

## The three variants

- A, "Issued" (closest to canon): canon red-dominant proportions, but every unit carries gunmetal joints, hazard bands and bone stencils in the same spots; one crimson red for all; amber idle lenses next to one red lens.
- B, "Role-coded": same ratios as A, but the role red shifts by unit: walker brick, drone signal, sniper oxblood, tick and Bulwark crimson, Elite and Juggernaut oxblood. Shared gunmetal, hazard, bone.
- C, "Slate fleet": walker, drone, sniper and tick slate-dominant with red panels and red face plates (about 60 gunmetal / 40 red); Bulwark, Elite and Juggernaut red-dominant. This one departs from canon proportions on purpose; mark it as such.

Within each sheet, show the Elite with deeper plates and a thin gold edge (`ffb02e`), a different treatment than the hazard bands.

## Attach as references

- `art/characters/police-walker/canon/turnaround-v2.jpg`
- `art/characters/riot-drone/canon/turnaround-v3.jpg`
- `art/characters/rooftop-sniper/canon/turnaround-v1.jpg`
- `art/characters/bulwark/canon/turnaround-v1.jpg`
- `art/characters/tick-drone/canon/turnaround-v1.jpg`
- `art/characters/juggernaut/canon/concept-v1.jpg` (hazard bands on limbs)
- `art/levels/megacity/canon/security-base-v1.jpg` (the State's slate base and red lamps)
- For the in-game problem: `art/hardlight/playtest/2026-11-14-state-skins/02-bulwark-walkers-wave5.jpg`

## Prompt guidance

Say: "ink-and-wash character colour study, six robots side by side on cream paper, thick black contour, flat two-tone washes, government police robots in red plates over gunmetal frames with yellow-black hazard stripes and cream stencilled numbers, small amber sensor lights and one red lens, hand-lettered labels". Name the palette hexes in words as well as hex. Keep the line weight and wobble of the canon sheets.

## Avoid

- Pink and magenta anywhere (crew `ff4f9a`), and cyan or teal (crew and megacorps); no neon glow colours except the amber and red lamps.
- Glossy, chrome, 3D-render look, soft gradients, bloom.
- One flat red across a whole unit; no unit may be more than about 70% one hue except the Bulwark shield, Elite and Juggernaut.
- Crew colours on enemies (tan, salmon, sage), grey-white shells (the old look, kr0 flagged it as too grey).
- Changing silhouettes, adding weapons or props, or text beyond the labels.

## Marking

Put the three sheets on the Review Desk (review/README.md): keep, fix or drop per variant, plus a free note on lamp amber and slate-leaning line units. I will map the winner to the `HlInkLit` third colour block and the `StatePalette` table; nothing in the game changes until kr0 marks.
