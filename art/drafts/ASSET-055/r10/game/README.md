# ASSET-055 r10: Undercity drop splash, the Breaker drops in (draft, not canon)

kr0, 2026-11-21: "I want undercity to be like foundry belt where the character comes down. Otherwise it looks good", and "Just regenerate the background without the mech if you need to." Run r10 = the r9 dark reveal with the r8 fall.

The beats are r8's (`../../r8/game/README.md`, the fall, squash, shake, flash and UI timeline in `underpass/sequence.json`) with two changes:
1. `underpass/empty-plate.png` (also `background.jpg`) is a Scenario edit of the canon panel with the Breaker and its dust removed (mask edit, Ideogram 4.5 Precise Edit; prompt in `art/prompts/ASSET-055-r10.txt`). It replaces r8's patch-copy plate. `empty-plate-alt.png` is the other output.
2. `sequence.json` has a `darkness` block (r9's dark reveal): the whole plate is filled with `rgba(8,10,26,0.74)` until impact, with screen glows at the lamps and signs so they stay lit, and it cuts away at impact under the flash.
At impact `rest.png` (the canon pixels between the Breaker's limbs) fades in over 0.08 s and `dust.png` (the painted dust cloud) bursts from the feet, so the landed frame is the canon painting. Draw order and the rest are as r8c. The animatics `../ASSET-055-r10-undercity-uplink-raid-breaker-game.mp4` (2.5 s) and `...breaker.mp4` (4.5 s review) come from `../capture-seq.mjs`.
