# ASSET-055 r12: drop splash, game-ready for the smelter row and freight yard, with the dark reveal (draft, not canon)

kr0 kept r10 for the Undercity (the dark reveal with the Breaker dropping in, 2026-11-21 08:30Z). r12 gives the other two scenes the same beats: r11's package (read `../../r11/game/README.md`: the regenerated empty plate per scene, `breaker.png`, `dust.png`, the canon fading in after the landing) plus the dark reveal.

What r12 adds to r11 is `sequence.json` `darkness`: until impact (0.60 s game, 1.02 s review) the whole plate is filled with `rgba(8,10,26,0.74)`, with screen glows at the `lamps` (warm amber, radius x 1.6, alpha 0.35) so the furnace and street lamps stay lit. It cuts away at impact under the white flash. The animatics are `../ASSET-055-r12-foundry-belt-{convoy,sabotage}-breaker[-game].mp4`; `../capture-seq.mjs <scene> <game|review>` renders them from `../anim.html` and exactly these files.
