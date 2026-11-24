# F4 smoke columns, under `look smog` only (2026-11-24, fix pass)

Spec: `feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md` P4 and the F4 row. Everything applies only with `look smog on` (Foundry, off by default); smog off is today's mesh exactly (70 puffs, same sizes, same sources; a test pins it).

## Shots and the mech
Files: `01-depot`, `05-furnace-gate`, `08-readability-60-100m`, each `-before.png` and `-smog-on.png`. Method as `../README.md` (op 2 Convoy `convoy 4242`, chase pitch 5, photo mode, `look night off`, audio muted, god, 2560 x 1440, `SetPaused(false)` before every shot, smoke clock run 6 s before freeze; for 08 the freeze is lifted for 5 s so the walker lands on the ground, then frozen). The loadout is the campaign default of the project I shot in (starter: minigun and pile driver); I did not change it.

The round-3 PNGs in `../` show a lower-detail voxel-style mech from another project state (no Tripo mesh loaded) that I could not reproduce. So "before" is shot in the same Editor session, same mech, same camera, with the pre-F4 smoke and sky code (the five F4 source files at `98686ef0` swapped in), and "after" with the F4 files. Those two are directly comparable. I read all six PNGs: no menu, plumes visible, the walker at 60 m and the drone at 100 m in 08 readable.

## Changes (this pass in bold)
- `FoundrySmoke.cs`: stack smoke 12 to 45 m (6 to 21), rise 140 (55), life 22 s (11); vapour 0.9 to 2.3 of the lip (0.5 to 1.15), rise 140, life 26 s; puffs 16 vapour and 20 smoke under smog (12, 14). 5 roof flues (4 hall roofs, the scale house) from the kit plan, puffs 2.5 to 9 m. **Flue mouths raised to roof + 12 m and at least 32 m; flue colour now (0.60, 0.59, 0.64), close to the vapour's, not charcoal.** `MaxPuffs` 160; smog on 139 puffs, off 70, still one mesh and 2 draws.
- `HlSmoke.cs`: rebuilds with smog and the kit plan.
- `HlSmoke.shader`: day ember under smog **0.5 (was 0.96 in the first pass; 0.3 today)**, so the chimney plume is brown, not State red.
- `HlInkOutline.shader`: smog-only dark masses in the sky pass, **mask threshold 0.44 (was 0.50), weight 0.92 (0.82)**; the band starts at 10 degrees elevation, so the ochre horizon is untouched.

## Frame cost
Still 2 draws, 1 material. Puffs 70 to 139 (vertices 280 to 556, triangles 140 to 278). The sky roll is three fbm taps in the sky branch. GPU ms unmeasured; fill with 45 m puffs is the risk, unprofiled.

## Median luma (PIL, Rec.709, 640 x 360; sky = top 35 %; same session). The mock is 0.181, sky 0.180
| Station | before | F4 | sky before / F4 |
| --- | --- | --- | --- |
| 01 depot | 0.220 | 0.220 | 0.191 / 0.192 |
| 05 furnace gate | 0.219 | 0.219 | 0.189 / 0.189 |
| 08 readability | 0.218 | 0.215 | 0.185 / 0.170 |

Every sky median stays at or above 0.15 (lowest 0.170).

## Verdict against `05-furnace-gate-after-2d-mock.jpg`
- **Ember:** at 0.5 the chimney plume is a dark brown with a rust edge in 01, not red; it no longer reads as State red.
- **Smog roll:** now visible as large flat dark masses across the upper right and top of 01, 08 and the top of 05, with the ochre band below untouched. Still a wash of two or three soft masses, not the mock's hard-edged ones, and the median barely moves except in 08 (the frame with the most open sky).
- **Flues:** in 08 the roof puffs are light grey-lilac stars over the roofline, far softer than the black blobs; the scalloped star outline is the puff shader's shape and unchanged. No flue puff sits at street height.
- **Readability:** the crew pink stays the brightest colour on the mech; the red State walker at 60 m (the pink-and-red body behind the truck) and the drone at 100 m are readable in 08.
- **Still short of the mock:** the mock's top third is solid smoke; here it is the column, the roll and the flues. P3 molten glow (F3) is the bigger gap. Not done: quality low and night under smog unshot, GPU ms unmeasured.
