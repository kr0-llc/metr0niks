# Neon ads, visibility pass: night draw calls, tris and READABLE boards, same session (2026-12-07)

BEFORE = origin/main (the pre-3b world: the 3a map, `Temp/hl-neon-off` = plain painted frames, 62 screens), AFTER = this branch (Neon frames; 24 facade groups, 55 blades, 13 two-sided poles, rigid corners, 60 flush neon pieces and 17 neon blades: 424 screens counting back faces). `UndercityCritiqueCapture`, seed 4242, 1920x1080, `UnityStats` after `cam.Render()`.

"in frame" = the plan's boards whose centre is in the frustum within 150 m (the old count). **READABLE** = faces the camera, at least 12 px wide and 600 px2, within 150 m, and at least one of nine face points in line of sight through the voxel grid (a solid cell on the way blocks it); `readable neon` counts the neon pieces the same way.

Budgets: night draws within +10 percent: pass (the frame mesh is one draw; blades and back faces add no draw). Tris +65k at the stations that see the map (the accepted ceiling is about +100k). Kit web size about 1.0 MB raw, 0.10 MB gzipped.

| station | draws before | after | delta | tris before | after | delta | in frame before | after | READABLE boards before | after | readable neon after |
|---|---|---|---|---|---|---|---|---|---|---|---|
| r2-avenue-junction | 3438 | 3441 | +3 (+0.1%) | 1703998 | 1768992 | +64994 | 10 | 50 | 1 | 7 | 3 |
| r6-podium-approach | 2194 | 2196 | +2 (+0.1%) | 1096544 | 1164527 | +67983 | 0 | 0 | 0 | 0 | 0 |
| a4-megablock-state-screens | 2707 | 2708 | +1 (+0.0%) | 1467854 | 1532970 | +65116 | 3 | 12 | 0 | 0 | 0 |
| e5-avenue-south-end | 379 | 375 | -4 (-1.1%) | 790621 | 855317 | +64696 | 0 | 0 | 0 | 0 | 3 |
| c1-under-deck-relay | 662 | 663 | +1 (+0.2%) | 1004648 | 1069764 | +65116 | 1 | 1 | 0 | 0 | 1 |
| c2-under-deck-mid | 1571 | 1570 | -1 (-0.1%) | 1262624 | 1327700 | +65076 | 7 | 12 | 3 | 3 | 2 |
| a6-podium-plaza | 1477 | 1476 | -1 (-0.1%) | 887368 | 890072 | +2704 | 0 | 0 | 0 | 0 | 0 |
| a10-street-301 | 5183 | 5184 | +1 (+0.0%) | 2332953 | 2397825 | +64872 | 3 | 27 | 1 | 7 | 0 |
| a11-x-junction-corner | 2536 | 2535 | -1 (-0.0%) | 1354788 | 1419768 | +64980 | 6 | 39 | 3 | 10 | 1 |
| b1-blade-stack-x440 | 2680 | 2681 | +1 (+0.0%) | 1297451 | 1362567 | +65116 | 1 | 13 | 0 | 1 | 0 |
| b2-stack-z195 | 1356 | 1355 | -1 (-0.1%) | 1093512 | 1158592 | +65080 | 12 | 52 | 2 | 3 | 0 |
| b3-pole-x440 | 919 | 916 | -3 (-0.3%) | 962982 | 1027926 | +64944 | 6 | 47 | 1 | 9 | 3 |

Target of the pass was 10 or more readable boards at r2, a10 and a11: a11 reaches 10; r2 and a10 reach 7. The podium side and the avenue's south end (r6, a6, e5) carry no board by street logic (calm faces); a4 and c1 see only the deck and its pillars.
Captures: `before/`, `after/` (1280x720 JPG q80), `compare--<station>.jpg` = before | after | the closest Neon demo frame, `takeover/strip.jpg` the Krew front on the first screen past index 64.
