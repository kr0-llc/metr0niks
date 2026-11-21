# ASSET-055 r11: drop splash, game-ready for the smelter row and freight yard (draft, not canon)

kr0 kept r9b for the Undercity ("Keep, build it", 2026-11-21) and asked for the other two scenes in the same way. r11 is r9b's package per scene: `smelter-row/` (Foundry Belt, Convoy) and `freight-yard/` (Foundry Belt, Sabotage). Read `../../r9b/game/README.md` for how to build it: the beats, the plate and camera, the ambient overlays and the UI are identical. The only differences are the files and these numbers.

Per scene: `plate.png` (2752x1536 empty street: the canon panel with the Breaker, jets, dust, chips and splash repainted by Scenario GPT Image 2.5 inside `plate-erase-mask.png`; everything outside that mask is the canon pixel for pixel), `breaker.png` + `breaker.json` (the Breaker cut at full res), `dust.png` + `dust.json` (the canon's painted dust, with the building and street furniture the r8 patch also changed cut out), `sequence.json` (beats, text, lamps), `poster.jpg`. The canon is `art/ui/canon/drop-splash-<scene>-v1.jpeg`; it fades in after the landing so the end frame is the canon still.

| Scene | Panel | Head line | Button | Job line |
| --- | --- | --- | --- | --- |
| smelter-row | foundry-belt, Convoy | `OP 2 · CONVOY` / FOUNDRY BELT | `DROP IN · CONVOY` | Escort the truck to the end: it moves only while you stay close. |
| freight-yard | foundry-belt, Sabotage | `OP 2 · SABOTAGE` / FOUNDRY BELT | `DROP IN · SABOTAGE` | Plant the charges at the guarded sites across the district. |

Impact is at 0.60 s (game, 2.5 s) and 1.02 s (review, 4.5 s) in both. The lamps in `sequence.json` are warm glows only (these two scenes have no pink or cyan signs). Tooling: `../make-mask.py <scene>`, `../compose-plate.py <scene> <empty plate>`, `../gen-seq.py <scene>`, `../capture-seq.mjs <scene> <game|review>`; the chosen empty plates and the alternates are in `../plates/`.
