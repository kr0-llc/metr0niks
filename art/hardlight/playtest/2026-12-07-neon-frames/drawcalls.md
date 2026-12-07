# Neon ads, last fix pass: night draw calls, tris and READABLE boards, same session (2026-12-07)

BEFORE = origin/main (the pre-3b world: `Temp/hl-neon-off`, plain frames, 62 screens), AFTER = this branch (55 blades, 4 neon blades, 60 flush neon, two-sided masts: 388 screens counting back faces). `UndercityCritiqueCapture`, seed 4242, 1920x1080. READABLE = faces the camera, 12 px wide and 600 px2 or more, within 150 m, one of nine face points in line of sight through the voxel grid.

Budgets: night draws within +10 percent (pass; no new draw), tris +61k (accepted ceiling about +100k), kit web size about 1.0 MB raw, 0.10 MB gzipped.

| station | draws before | after | delta | tris before | after | delta | READABLE before | after | readable neon after |
|---|---|---|---|---|---|---|---|---|---|
| e5-avenue-south-end | 379 | 375 | -4 (-1.1%) | 790501 | 851405 | +60904 | 0 | 0 | 2 |
| r2-avenue-junction | 3448 | 3451 | +3 (+0.1%) | 1707910 | 1769112 | +61202 | 1 | 7 | 3 |
| r6-podium-approach | 2198 | 2199 | +1 (+0.0%) | 1099329 | 1160653 | +61324 | 0 | 0 | 0 |
| c1-under-deck-relay | 668 | 669 | +1 (+0.1%) | 1005536 | 1066860 | +61324 | 0 | 0 | 1 |
| c2-under-deck-mid | 1581 | 1580 | -1 (-0.1%) | 1264352 | 1325636 | +61284 | 3 | 3 | 2 |
| a4-megablock-state-screens | 2713 | 2714 | +1 (+0.0%) | 1469726 | 1531050 | +61324 | 0 | 0 | 0 |
| a6-podium-plaza | 1481 | 1480 | -1 (-0.1%) | 887298 | 888126 | +828 | 0 | 0 | 0 |
| a10-street-301 | 5193 | 5194 | +1 (+0.0%) | 2335403 | 2396483 | +61080 | 1 | 7 | 0 |
| a11-x-junction-corner | 2548 | 2547 | -1 (-0.0%) | 1358246 | 1419434 | +61188 | 3 | 10 | 1 |
| b1-blade-stack-x440-north | 2708 | 2709 | +1 (+0.0%) | 1374696 | 1435888 | +61192 | 1 | 9 | 1 |
| b1b-blade-stack-x440-south | 1040 | 1037 | -3 (-0.3%) | 961343 | 1022495 | +61152 | 1 | 8 | 1 |
| b2-blade-stack-z195-west | 3248 | 3251 | +3 (+0.1%) | 1359055 | 1420191 | +61136 | 4 | 9 | 2 |
| b2b-blade-stack-z195-east | 3160 | 3169 | +9 (+0.3%) | 2106850 | 2168026 | +61176 | 2 | 6 | 0 |
| b3-pole-x440 | 923 | 920 | -3 (-0.3%) | 962910 | 1024062 | +61152 | 1 | 9 | 3 |

Blade stacks are shot at street level from both ends (b1 north and south on x 440, b2 west and east on z 195): both faces read, neither mirrored (`takeover/strip.jpg`: UNITY IS MANDATORY, EAT REAL FOOD, THINGS ARE NOT OK read left to right). Readable boards at the three targets: r2 7, a10 7, a11 10 (target 10).
