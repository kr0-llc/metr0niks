# Map look and ad placement, draw calls (2026-12-06)

BEFORE = origin/main (e8a8fc6be), AFTER = claude/uc-adsites (ff8647ba7). `UndercityCritiqueCapture`, pinned seed 4242, Uplink raid on the full Undercity, 1920x1080, Editor under Xephyr with `-force-vulkan`, `UnityStats.drawCalls` read right after `cam.Render()` (the harness's own `draws` column in `run.log`). Both sides ran the same harness file (the AFTER one, with the Wayfinding census line removed on BEFORE); the stations a10, a11 and c9 are new, so BEFORE shows the same camera on the old map. Day pass has a4 and c2 added (pool-folder copy of the harness only, not committed).

Budget (plan): night draw calls within +10 percent at r2, r6, a4, e5, c1, c2, a6. All pass:

| station | before | after | delta |
|---|---|---|---|
| r2-avenue-junction | 4162 | 4190 | +0.7% |
| r6-podium-approach | 2564 | 2560 | -0.2% |
| a4-megablock-state-screens | 3119 | 3130 | +0.4% |
| e5-avenue-south-end | 394 | 402 | +2.0% |
| c1-under-deck-relay | 722 | 747 | +3.5% |
| c2-under-deck-mid | 1900 | 1925 | +1.3% |
| a6-podium-plaza | 1726 | 1725 | -0.1% |

No night station is over +10 percent (median delta +0.4 percent). Census: renderers 3028 before, 3036 after; enabled lights 23 both sides (23 and 23; the mast pools are not real Lights); verts 4.22M before, 4.45M after; wayfinding is 11 plates in 2 draws.

All stations:

| pass | station | before draws | after draws | delta | before tris | after tris |
|---|---|---|---|---|---|---|
| night | a1-screen-street-x440 | 3824 | 3852 | +0.7% | 1384136 | 2035284 |
| night | a10-street-301 | 5596 | 5610 | +0.3% | 2208807 | 2589139 |
| night | a11-x-junction-corner | 3243 | 3269 | +0.8% | 1277121 | 1712053 |
| night | a2-market-screens | 5282 | 5296 | +0.3% | 2403904 | 2791958 |
| night | a3-hologram-from-avenue | 2438 | 2434 | -0.2% | 1024645 | 1024735 |
| night | a4-megablock-state-screens (budget) | 3119 | 3130 | +0.4% | 1262490 | 1648896 |
| night | a5-slum-signs-eye | 1617 | 1632 | +0.9% | 1175233 | 1315307 |
| night | a6-podium-plaza (budget) | 1726 | 1725 | -0.1% | 701787 | 683772 |
| night | a7-kerb-strip-boards | 4519 | 4535 | +0.4% | 1596489 | 1953937 |
| night | a8-laundry-lane | 625 | 641 | +2.6% | 1003896 | 1044940 |
| night | a9-tarp-lane | 626 | 626 | +0.0% | 1224050 | 1254056 |
| night | c1-under-deck-relay (budget) | 722 | 747 | +3.5% | 751930 | 1065272 |
| night | c2-under-deck-mid (budget) | 1900 | 1925 | +1.3% | 1077661 | 1381253 |
| night | c3-walled-gateway | 2625 | 2652 | +1.0% | 1662842 | 1943052 |
| night | c4-skybridge-262 | 3691 | 3720 | +0.8% | 1857802 | 2219746 |
| night | c5-bridge-158 | 3059 | 3079 | +0.7% | 1938766 | 2149346 |
| night | c6-lane-cables | 1674 | 1690 | +1.0% | 1270294 | 1410434 |
| night | c7-market-overhead | 5741 | 5755 | +0.2% | 2361720 | 2749774 |
| night | c8-street-banners | 5366 | 5384 | +0.3% | 2395305 | 2814247 |
| night | c9-under-deck-signs | 3352 | 3385 | +1.0% | 1212846 | 1709554 |
| night | e1-west-insertion | 362 | 362 | +0.0% | 657706 | 684142 |
| night | e1b-west-spine-end | 355 | 355 | +0.0% | 687532 | 713968 |
| night | e2-north-edge | 450 | 456 | +1.3% | 793653 | 834963 |
| night | e3-east-edge-podium | 904 | 908 | +0.4% | 358766 | 360056 |
| night | e4-south-edge | 389 | 389 | +0.0% | 868665 | 895101 |
| night | e5-avenue-south-end (budget) | 394 | 402 | +2.0% | 577570 | 908734 |
| night | e6-avenue-north-end | 397 | 407 | +2.5% | 621099 | 893637 |
| night | h1-high-sw | 4881 | 4897 | +0.3% | 2024992 | 2350988 |
| night | h2-high-se | 5183 | 5199 | +0.3% | 1843126 | 2238902 |
| night | h3-high-ne | 5367 | 5381 | +0.3% | 1645634 | 2003082 |
| night | h4-high-nw | 4865 | 4887 | +0.5% | 1995364 | 2336804 |
| night | r1-spine-junction | 4372 | 4388 | +0.4% | 1635827 | 2020955 |
| night | r2-avenue-junction (budget) | 4162 | 4190 | +0.7% | 1506530 | 2111346 |
| night | r3-row-street-87 | 4956 | 4972 | +0.3% | 2428236 | 2824012 |
| night | r4-west-ramp | 3720 | 3739 | +0.5% | 1865960 | 2215386 |
| night | r5-deck-top | 1237 | 1257 | +1.6% | 879515 | 1197891 |
| night | r6-podium-approach (budget) | 2564 | 2560 | -0.2% | 1118479 | 1118569 |
| night | r7-slum-lane | 1561 | 1576 | +1.0% | 1288893 | 1428967 |
| night | r8-podium-door-301 | 2474 | 2474 | +0.0% | 1138510 | 1154260 |
| night | r9-insertion-kit-wall | 379 | 379 | +0.0% | 647944 | 674380 |
| night | r9b-insertion-ads | 4726 | 4744 | +0.4% | 1895908 | 2290362 |
| night | r9c-insertion-board-close | 3518 | 3534 | +0.5% | 1456404 | 1728910 |
| night | r9c-slum-insertion-bare | 2365 | 2380 | +0.6% | 1571715 | 1767333 |
| night | t0-topdown | 7678 | 7694 | +0.2% | 2313930 | 2725150 |
| day | a4-megablock-state-screens | 3116 | 3127 | +0.4% | 1244670 | 1626876 |
| day | a7-kerb-strip-boards | 4515 | 4531 | +0.4% | 1573593 | 1926841 |
| day | c1-under-deck-relay | 719 | 744 | +3.5% | 740842 | 1050614 |
| day | c2-under-deck-mid | 1896 | 1921 | +1.3% | 1054765 | 1354157 |
| day | h1-high-sw | 4887 | 4903 | +0.3% | 2001902 | 2323698 |
| day | h3-high-ne | 5363 | 5377 | +0.3% | 1622356 | 1975604 |
| day | r1-spine-junction | 4368 | 4384 | +0.4% | 1612931 | 1993859 |
| day | r9b-insertion-ads | 4722 | 4740 | +0.4% | 1873012 | 2263266 |
| day | r9c-insertion-board-close | 3515 | 3531 | +0.5% | 1433580 | 1701886 |
| day | t0-topdown | 7674 | 7690 | +0.2% | 2291034 | 2698054 |
