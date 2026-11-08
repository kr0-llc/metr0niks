# Metro Lab Showcase: window colour roles and Junction glass (tech-artist, build)

Nov 7, 2026 · tech-artist (synthetic) · Plan: BOARD "Metro Lab: plans", Slice 3 (claims `MetroLab/Rendering/Shaders/**`, `Runtime/MetroStreetLights.cs`) · Source: city-planner H2 and the fix pass's open item on the Junction glass (`feedback/synthetic/city-planner/2026-11-07-metro-lab-showcase.md`) · Canon: `art/levels/megacity/canon/junction-station-v1.jpg` (ASSET-025), `art/style/hardlight-ink.md` palette, `design/city-planning.md` section 4 colour roles.

## Layer table

| Layer | Canon | Game before | Game after | Verdict |
| --- | --- | --- | --- | --- |
| Colour: windows | Pink and cyan belong to the crew; pink only on crew tags, crew holograms and the shop neon of Slum, Market, Bazaar and Undercity; cyan only on holograms, Netsight, transit signage, corporate ad panels and the hospital ring | `MetroLab/InkLit` (line 108) painted 3.5 percent of lit windows pink and 28 percent of WinCyan windows cyan on every lot | On Showcase Street, pink and cyan windows only on Slum, Market and Undercity lots and the Bazaar and Chop Shop rows; elsewhere warm, or cool office white for the cyan subset | Fixed on the Showcase. The procedural city is unchanged (gated) |
| Tone: Junction glass | A pale, lit cyan-slate glass hall, lighter than the towers behind it | Dark navy glass (`_MWinGlass` 0.12, 0.14, 0.27) with warm and cyan windows on the band | A pale lit glass wash, lighter at the top of each pane, under the ink frames; the WinCyan band lit transit cyan | Closer. Hall wall luminance 0.32 to 0.40 |
| Line | Tall glass bays with thin mullions | A 2 x 2 m pane grid with ink frames | Unchanged | Gap (see Open) |

## Findings and changes

1. **Pink and cyan windows on State, corporate and Stacks lots (H2).** Cause: the shader picked pink and cyan from a hash with no idea of the lot. Change: `MetroStreetLights.WindowRoles` builds one byte per 8 m plan cell (r: crew or shop colour allowed; g: transit glass at El deck height). On a plan with `Gallery` it uploads that as a point texture and sets `_MWinGate`. `InkLit` loads the texel 1 m inside the face, so a face on a lot edge reads its own lot. Cost: one texel load per window pixel, no new pass or variant. GPU ms is **not measured**. Risk: a future Showcase lot of a new kind needs its `Use` or `Zone` in `CrewColourLot`.
2. **Junction hall darker than canon.** Cause: the hall's Glass and WinCyan used the dark window glass, with warm "office" lights. Change: under the g mask the glass is a pale cyan-slate wash (0.42, 0.55, 0.68 to 0.70, 0.84, 0.90) and the band is all lit cyan, which counts as transit signage. Ink frames stay. Risk: none outside the Showcase (gated).

A/B toggle: `MetroStreetLights.ColourRoles` (Inspector). Off draws the old windows.

## Evidence

- Captures (same stop and eye shot, 1280 x 720, Editor Game view; the Editor was restarted between them, so the framing shifts a little): `art/metro-lab/look-before-megablock.png`, `look-after-megablock.png`, `look-before-hq.png`, `look-after-hq.png`, `look-before-junction.png`, `look-after-junction.png`.
- Hue count over each full frame (v > 0.55, s > 0.35; pink 310 to 350 degrees, cyan 170 to 205): megablock pink 440 to 0, cyan 8607 to 6406; HQ pink 30 to 47 (red spire lights at the band edge, not windows), cyan 12668 to 9639; Junction pink 2175 to 192 (plinth neon, not windows), cyan 14666 to 11643.
- Test `MetroWindowColourTests` (6). It renders InkLit window walls into a render texture on the megablock, HQ and hospital lots in modes 2 and 3, and expects 0 pink and 0 cyan pixels. Controls that must show pink: the tenement (Slum) field with the roles on, and the megablock with the roles off. The mask tests check that no State, corporate, Stacks or Medical lot cell allows crew colour, that Slum and Market do, and that the Junction hall is transit glass with no tall lot under it.
- Raw: EditMode `Metr0niks.MetroLab` 545/545; PlayMode `Metr0niks.MetroLab.Levels.PlayTests` 30/30 and `Metr0niks.MetroLab.PlayTests` 1/1; `npm test` exit 0; 0 console errors. Sim diff hash `da39a3ee5e6b4b0d3255bfef95601890afd80709` before and after.

## Open

- The hall's glass is still the shared 2 x 2 m window grid. Canon shows tall bays with thin mullions. A transit pane size (for example 4 x 8 m panes under g) would close it, at the same cost.
- The slate deck and the hall's underside stay dark. That is the deck colour, not the glass.
- M7 (magenta vs brand pink) still waits for kr0.
- For the art director (wording only): section 4 could name "office white" as the colour of lit corporate windows, so cyan stays off corporate glass.
