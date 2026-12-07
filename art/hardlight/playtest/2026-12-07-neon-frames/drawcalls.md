# Neon ads 3b, night draw calls and tris, same session (2026-12-07, slice 3b-2)

BEFORE = the pre-3b world (the 3a map, `Temp/hl-neon-off`: plain painted frames, 62 screens), AFTER = the Neon kit frames, 12 mixed stacks, clusters and poles and rigid corner wraps (100 screens). `UndercityCritiqueCapture`, seed 4242, 1920x1080, `UnityStats.drawCalls` and `triangles` after `cam.Render()`, both runs in one Editor session.

Budget (plan): night draws within +10 percent at r2, r6, a4, e5, c1, c2, a6: pass (the frame mesh is one draw). Tris at most +40k: **over by about 15k** at the stations that see the whole map (the screen mesh carries every screen, culled only as a whole): +54 to +56k, of which about 21k is frames and the rest the 38 extra screens' word glyphs.

| station | draws before | draws after | delta | tris before | tris after | delta tris |
|---|---|---|---|---|---|---|
| r2-avenue-junction | 3440 | 3441 | +1 (+0.0%) | 1719960 | 1775034 | +55074 |
| r6-podium-approach | 2196 | 2198 | +2 (+0.1%) | 1112502 | 1170445 | +57943 |
| a4-megablock-state-screens | 2709 | 2710 | +1 (+0.0%) | 1483812 | 1538888 | +55076 |
| e5-avenue-south-end | 381 | 380 | -1 (-0.3%) | 806583 | 827293 | +20710 |
| c1-under-deck-relay | 664 | 665 | +1 (+0.2%) | 1020606 | 1075682 | +55076 |
| c2-under-deck-mid | 1573 | 1574 | +1 (+0.1%) | 1278582 | 1333658 | +55076 |
| a6-podium-plaza | 1479 | 1476 | -3 (-0.2%) | 903326 | 867338 | -35988 |
| a10-street-301 | 5185 | 5186 | +1 (+0.0%) | 2348911 | 2403987 | +55076 |
| a11-x-junction-corner | 2538 | 2539 | +1 (+0.0%) | 1370746 | 1425826 | +55080 |

Kit asset: about 1.0 MB raw, 0.10 MB gzipped (Resources/NeonAds/NeonAdKit.asset; no pack texture). Captures: `before/`, `after/` (1280x720 JPG q80) and `compare--<station>.jpg` = before | after | the closest Neon demo frame from `../2026-12-07-neon-study/`.
