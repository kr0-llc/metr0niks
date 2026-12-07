# Neon ad frames, night draw calls (2026-12-07, Neon ads slice 3b-1)

BEFORE = this tree with the A/B switch off (`Temp/hl-neon-off`: the plain painted frames and the old standoff), AFTER = the Neon ad kit on (`claude/uc-neon`). `UndercityCritiqueCapture`, pinned seed 4242, Uplink raid on the full Undercity, 1920x1080, `UnityStats.drawCalls` and `triangles` read right after `cam.Render()`, both runs in the same Editor session. The 2026-12-06 figures in [../2026-12-06-map-look/drawcalls.md](../2026-12-06-map-look/drawcalls.md) were taken on a different Editor and view setup (every station reads 15 to 25 percent higher there), so the budget is judged on the same-session pair.

Budget (plan): night draw calls within +10 percent at r2, r6, a4, e5, c1, c2, a6; tris at most +40k. All pass.

| station | draws before | draws after | delta | tris before | tris after | delta tris | 2026-12-06 figure (other session) |
|---|---|---|---|---|---|---|---|
| r2-avenue-junction | 3437 | 3440 | +3 (+0.1%) | 1711698 | 1733146 | +21448 | 4190 |
| r6-podium-approach | 2186 | 2189 | +3 (+0.1%) | 1097443 | 1118891 | +21448 | 2560 |
| a4-megablock-state-screens | 2698 | 2701 | +3 (+0.1%) | 1465886 | 1487334 | +21448 | 3130 |
| e5-avenue-south-end | 370 | 373 | +3 (+0.8%) | 788653 | 810101 | +21448 | 402 |
| c1-under-deck-relay | 661 | 664 | +3 (+0.5%) | 1012348 | 1033796 | +21448 | 747 |
| c2-under-deck-mid | 1570 | 1573 | +3 (+0.2%) | 1270324 | 1291772 | +21448 | 1925 |
| a6-podium-plaza | 1476 | 1475 | -1 (-0.1%) | 904472 | 867100 | -37372 | 1725 |
| a10-street-301 (capture only) | 5182 | 5185 | +3 (+0.1%) | 2340797 | 2362245 | +21448 | |
| a11-x-junction-corner (capture only) | 2535 | 2538 | +3 (+0.1%) | 1362488 | 1383936 | +21448 | |

The frames are one opaque mesh on one renderer (+1 draw); the other +2 is that renderer in the depth and depth-normals prepasses the ink outline uses. The screen mesh, strip, picture and Krew takeover stay in the existing single transparent mesh (+0).

Captures: `before/` and `after/` (1280x720 JPG q80, station names as in `UndercityCritiqueCapture`): a4, c1, c2, r2, a10, a11 at night.
