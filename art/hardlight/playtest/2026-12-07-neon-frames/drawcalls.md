# Neon ads, density pass: night draw calls, tris and screens in frame, same session (2026-12-07)

BEFORE = origin/main (the pre-3b world: the 3a map, `Temp/hl-neon-off` = plain painted frames, 62 screens), AFTER = this branch (Neon frames, 29 facade groups, 13 poles, rigid corners and 60 shopfront neon pieces: 276 screens). `UndercityCritiqueCapture`, seed 4242, 1920x1080, `UnityStats` read after `cam.Render()`; "screens in frame" counts the plan's boards whose centre is in the camera's frustum within 150 m (occlusion not tested), neon pieces separately.

Budgets: night draws within +10 percent at r2, r6, a4, e5, c1, c2, a6: pass (the frame mesh is one draw). Tris up to about +100k accepted: +63k at every station that sees the map. Kit web size about 1.0 MB raw, 0.10 MB gzipped (<= 2 MB).

| station | draws before | after | delta | tris before | after | delta | screens in frame before | after | neon in frame after |
|---|---|---|---|---|---|---|---|---|---|
| r2-avenue-junction | 3438 | 3441 | +3 (+0.1%) | 1715170 | 1778240 | +63070 | 10 | 30 | 7 |
| r6-podium-approach | 2195 | 2196 | +1 (+0.0%) | 1110583 | 1173775 | +63192 | 0 | 0 | 0 |
| a4-megablock-state-screens | 2707 | 2708 | +1 (+0.0%) | 1479026 | 1542218 | +63192 | 3 | 9 | 3 |
| e5-avenue-south-end | 379 | 375 | -4 (-1.1%) | 801793 | 864565 | +62772 | 0 | 0 | 2 |
| c1-under-deck-relay | 662 | 663 | +1 (+0.2%) | 1015820 | 1079012 | +63192 | 1 | 5 | 2 |
| c2-under-deck-mid | 1571 | 1570 | -1 (-0.1%) | 1273796 | 1336948 | +63152 | 7 | 10 | 6 |
| a6-podium-plaza | 1477 | 1476 | -1 (-0.1%) | 898540 | 895420 | -3120 | 0 | 0 | 0 |
| a10-street-301 | 5183 | 5184 | +1 (+0.0%) | 2344125 | 2407073 | +62948 | 3 | 22 | 0 |
| a11-x-junction-corner | 2536 | 2535 | -1 (-0.0%) | 1365960 | 1429016 | +63056 | 6 | 24 | 9 |
| b1-blade-stack-x440 | 2680 | 2681 | +1 (+0.0%) | 1308623 | 1371815 | +63192 | 1 | 9 | 1 |
| b2-stack-z195 | 1356 | 1355 | -1 (-0.1%) | 1104684 | 1167840 | +63156 | 12 | 35 | 17 |
| b3-pole-x440 | 919 | 916 | -3 (-0.3%) | 974154 | 1037174 | +63020 | 6 | 30 | 12 |

The chase-camera stations r6, a6 and e5 see no board (the podium side and the avenue's south end carry none by street logic: State plaza and calm faces). Captures: `before/`, `after/` (1280x720 JPG q80) and `compare--<station>.jpg` = before | after | the closest Neon demo frame; `takeover/strip.jpg` the Krew front on the first screen past index 64 (front 1 s ahead = before, 0.2 s in = the datamosh, 1.5 s after, hold, taken).
