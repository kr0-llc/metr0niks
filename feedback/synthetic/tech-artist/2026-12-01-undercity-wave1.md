# Undercity wave 1: art and fit critique (tech-artist + visual-critic, review mode)

2026-12-01. Uncommitted wave 1 diff on top of main (wave 0). Before: `art/hardlight/playtest/2026-12-01-undercity-k2/`. After: `art/hardlight/playtest/2026-12-01-undercity-w1/` (same harness, dressing seed 4242). Canon: ASSET-100 boards (`art/levels/megacity/canon/undercity-*.jpg`), ASSET-102 kitbash, `art/bible.md` palette (State: red, white, gunmetal, grey, sodium; pink and cyan are the Krew's only). Judged from frames, run logs and code; no Editor was opened. Side-by-side crops I made are in the session scratchpad and are not needed to reproduce.

Caveat on "same seed": the harness pins the dressing seed (`run.Seed` 4242) but not the raid seed. k2 ran with 104729427 and w1 with 893672935, and each builder run had a different one. Placements look the same, but lit-window patterns change between the frames (r3, r4, a4), and the ads dump's "harness seed 104729427" does not match this run.

## Layers

| Layer | Canon / standard | Game after w1 | Verdict |
| --- | --- | --- | --- |
| Overhead cloth | faded slum laundry and tarps, red and white State banner | vertex-colour garments and tarps; 1 laundry line, 2 tarp lines and 1 banner on the whole map | pass in code, **not seen in any frame** |
| Strings and wires | 11 m clear, market 9.5 m | 11.30 / 9.81 m; wires per view down 30 to 55 % | pass |
| Wall projection | <= 0.3 m proud below 8 m | awnings 0.28, stalls 0.30, blades from 8.00 m | pass |
| Ads: x440 screens | street logic, one per 60 m, readable | 5 screens, all facing across the street; a gap from z 246 to 403 | partial |
| Ads: masts | 11 m clear, kerb footing, out of lanes | 11 m clear, but the pole stands 0.5 m inside the 16 m lane | partial |
| State notices | red and white, whole on State walls | clean in r1, r6, a6; podium poles are now State | pass |
| Palette | no Krew pink or cyan on State or megacorp pieces | the podium cross is pink and cyan; the megacorp screen art is cyan | fail (a6) |
| Road markings | one set, by rule | kerbs, crossings, stop lines, arrows and the double line all read | pass |
| Budget | draws within 10 % of k2 | -1 % to -35 % at every station | pass |

## Tasks against their accept lines

| Task | Accept | Result (numbers) | Pass/fail |
| --- | --- | --- | --- |
| A1 | No untextured panel; cloth reads canon; slum side lanes only | No grey square in any w1 frame. `ClothPalette` has no pink or cyan. The cloth hangs over the 7 m Slate plug boxes that close alley stubs (map prims at (239,152), (276,350), (276,123)); no walkable lane runs under it. The a8 and a9 stations missed (finding 1). | pass-with-fixes (unverified) |
| A2 | Masts 11 m clear; Uplink >= 2; none in the ring; kerb footings; facing along the street | 7 route masts and 1 market mast. Bottoms 12 m over the foot (11 m clear). Uplink 3 (x 84, 223, 361). Market mast 31.8 m from the ring's centre. Every mast faces back along its street. Footings at 7.5 m off the centre line, 0.5 m inside the lane (finding 4). No frame shows an Uplink mast. | partial |
| A3 | One screen in frame on each 120 m of x440 | Screens at z 13, 76, 179, 246 and 403. The 157 m gap leaves z 250 to 370 with none. All five face ±x, across the street, so a1, r2 and e6 show none that can be read; only e5 does. | fail (finding 3) |
| State notices, podium poles | Each notice whole on a State wall, facing a street | Podium-band poles are State only under `UcLook` (Billboards.Place.cs:578). The plaza screen is whole on the vault face. Still open: a Commerce AdTower and a rooftop board on the podium, and the floating 160 m hologram (kr0 calls). | pass |
| A4 | (State kit) | `UndercityState.KitShown` is false, so nothing renders. The `UCCR state` counts in run.log come from the plan only. No change. | n/a |
| A5 | No pink or cyan on State; megacorp magenta >= 35 degrees off | AwnRed now maps to State red `b8283c`. **`BoardPalette.StateSafe` and `MegacorpHue` have no callers outside the tests**, so the rule is not applied to anything drawn. The a6 cross fails (finding 2). The NIGHT MKT poster is gone from every frame, because Commerce wall boards are cut, but the cut is still in the atlas. | fail |
| C1 | Below 8 m at most 0.3 m proud | Mouth awning 0.28, kerb awning 0.28, stalls 0.25 to 0.30, StateNotice 0.08, blades from 8.00 m. Counters and piles up to 2 m are exempt as trampleable. | pass |
| C2 | Strings 11 m clear (market 9.5 m) | 11.30 and 9.81 m measured over 3 seeds. Tubes from 24 m (`UcBridgeMinY`), roof frame legs >= 8 m. Wires per view k2 -> w1: a2 25->17, c6 32->19, c7 31->21, c8 28->13, r3 27->12. | pass |
| R1 | Kerbs and crossings on every arterial frame | r2, a1 and a4 show kerbs, crossings, stop lines and arrows. r6 shows a kerb only: by rule its view is a yard (kr0 call). | pass |
| R2 | No centre line through a crossing; stop lines; arrows only with lanes; double line on z 195 and 408 | 50 crossings and 50 stop lines. The double line shows on r1 and e1. The scattered arrows and sodium dashes are gone (c8 has no stray arrow). c6 and r6 have no conflicts. | pass |
| Gates | No Foundry or `undercity off` leak | `UcLook` in Billboards.Place.cs:450; `ucTube` in HlDressing.Props.cs:86; `Owns` widened but only reached under `UndercityFloor.On` (HlDressing.Ground.cs:90,112); wave 0's HlDressing.cs:286 gate is fixed. No leak found. | pass |

## Findings

1. **Must-fix now: the cloth stations a8 and a9 missed, so A1 is unverified.** Frames: `w1/night--a8-laundry-lane.jpg` and `w1/night--a9-tarp-lane.jpg`. Both cameras sit behind solid lots. In a8 the near wall is dithered by the cutaway and the mech shows through it. a9 looks at a kit facade and an overpass slab, with no tarp. Cause: the cloth does not hang over a lane south of the camera. It hangs over the Slate plug boxes that close the alley stubs: (239..247, z 152..155, top 8 m) and (276..286, z 350..358, top 8 m). The open ground is north of them: a courtyard at x 230..246, z 155..188 off the spine, and a pocket at x 272..286, z 357..369. Smallest fix, at UndercityCritiqueCapture.cs:67-68. Each pose is mech, yaw, camera, pitch (negative looks up), fov:
   - a8: mech `(236,1,166)`, yaw 180, cam `(241, 4.55, 176)`, pitch -18, fov 70. The laundry is 21.5 m out and 8.45 m up, so it sits 3.5 degrees over centre.
   - a9: mech `(276,1,362)`, yaw 180, cam `(279, 4.55, 368)`, pitch -30, fov 70. The tarp is 14.5 m out and 10.45 m up, so it sits 6 degrees over centre.

   Then judge the garments against canon: faded, small and pegged reads right for the ink look; check that the stripe and hem boxes do not z-fight (offsets are only D*1.3).
2. **Must-fix now: the a6 pink sign with a cyan cross is the hospital kit, not a Billboards pole.** Frames: `w1/night--a6-podium-plaza.jpg`, and the same in k2. Settled from code and pixels:
   - The map has no hospital lot. RaidGen.cs:851 stamps `Hospital_Cross_Tower_Main` on the podium.
   - `UndercityKitView.IsCivic` (:390) treats it as civic, so its colours go through `CivicLit1` (:382) and `CivicGlow` (:344).
   - The field measures hue 346, sat 0.60, value 1.0 (#ff6589). `CivicLit1` returns any colour at `deg >= 345` unchanged, so a 346-degree pink-red passes through.
   - The cross measures hue 182, sat 0.29. It is a pale cyan under the `sat < 0.3` (and `< 0.25` in `CivicGlow`) cut-off, so it is kept.
   - The ads builder's census has only one Commerce pole, at (151,432), and no State pole on the podium.

   Smallest fix, UndercityKitView.cs:382-383 and :344-346: treat 290 to 360 degrees as pink, so it goes to State red; turn the cyan band (160 to 220 degrees) white from sat 0.08; and keep the red field at about 0.75 of its peak so bloom does not wash it to pink. RaidGen's comment calls this a megacorp hospital with "cyan and megacorp magenta accents". The palette rule overrides that either way.
3. **Must-fix now: the x440 screens face across the street, and z 250 to 370 has none.** Frames: `w1/night--a1-screen-street-x440.jpg` (k2 showed a readable board, w1 shows only a sliver at z 179), `r2`, `e6`, and `e5` (the only one that reads). All 5 have N = ±x with cant 12. From the avenue's own axis they are seen 65 to 75 degrees off their normal. The standard ranks "normal along the street axis" first. The z 250 to 370 bucket is the curved megablock drums (a4), which have no flat face, so `PlanStreetWalls` finds no candidate. Smallest fix in UndercityLandmark.cs:160-190:
   - For a corner candidate within `CornerReach`, raise the cant to about 35 degrees toward the nearer junction approach, or take the corner's cross-street face.
   - When a bucket has no wall face, fall back to one kerb mast screen in that bucket (`RouteMasts` already has the footing logic).
4. **Must-fix now: the route mast poles stand in the fight lane.** `KerbOff = 7.5` (UndercityLandmark.Screens.cs:205) on 20 m streets puts the foot 0.5 m inside the 16 m lane. The standard asks for 5 m outside it, or nothing below 11 m. The run.log shows spine masts at z 197.5 and Uplink masts at 410.5 and 425.5. Smallest fix: on the spine and the insertion street, set `KerbOff = 12.5` (the 5 m kerb strips at z 190-195, 215-220, 403-408, 428-433, x 16-286), then re-check that Uplink still has at least 2. On x440 and at x 361, put the foot on a plaza edge or drop it. If 20 m streets cannot meet the 5 m rule, kr0 waives it (see kr0 calls).
5. **Must-fix now (probe, one line in the notes): the r3 cream slabs are still there.** Frame: `w1/night--r3-row-street-87.jpg`, two blank cream rectangles on the right wall. The w1-ads notes say "both slabs gone". The census now has 0 Wall Commerce boards, yet the slabs remain, so they never were Commerce boards. They are most likely kit window glow panes (HlInkLit window path, UndercityKitView.cs:238), whose pattern also shifted between runs. a4 has two new cream squares on the far tower (`w1/night--a4-megablock-state-screens.jpg`) and r4 a big cream L-shape (`w1/night--r4-west-ramp.jpg`), probably the same thing. Fix: raycast one pixel in each to name the renderer. If it is the kit glow, cap a lit pane's area or break it with mullions (a later look task). Also decide whether the Undercity's Commerce wall boards come back above 8 m (Billboards.Place.cs:454), since the cut was made on a wrong cause.
6. **Later wave: the A5 tools are not wired in.** Wire `BoardPalette.StateSafe` and `MegacorpHue` into the drawn colours (State boards, sign kit `UndercityPlan.Signs.cs`, `BoardRefs.CommerceTint`) and test them on the drawn mesh, not only on the mapping.
7. **Later wave: a stepped sidewalk edge at the a1 corner.** Frame: `w1/night--a1-screen-street-x440.jpg`, near the mech's feet. The junction sidewalk band is now laid east too and steps along a diagonal building foot. Smooth it, or skip the band where the foot is not axis-aligned (UndercityFloor.cs, the junction sidewalk pass after the rect block).
8. **Later wave (T2): the lane arrow reads as a cross or dagger** at the play distance (r2, a1). The head is 3 stepped quads of 1.2, 0.8 and 0.4 m. A 2 m head with a 1.6 m base would read as an arrow (UndercityFloor.cs `Part(ArrowHead...)`).
9. **Later wave (probe): the c6 skybridge tube, now lifted to y 24 or more, may end in air on its left.** Frame: `w1/night--c6-lane-cables.jpg`, top right. `BuildBridges` anchors to voxels, but kit meshes can sit inside their voxel footprint. Probe its end cells against the kit mesh bounds.
10. **Later wave (carry-over from K2): two kerb piles sit within 6 m of a lane's middle**, minimum offset 0 (run.log `UCCR lane kerb pile`, the same as k2).
11. **Harness hygiene:** pin or log `game.RaidSeed` with `UCCR_SEED` (UndercityCritiqueCapture.cs:303), so before and after share the level and its window lights.

## kr0 calls

- **Cloth density:** 3 cloth pieces on the whole map, all over closed alley stubs that only the top-down camera sees. Is that the "fewer, better" kr0 wants, or should laundry also cross the open slum side lanes at x 124-138 and 120-134 (14 m)?
- **Megacorp cyan in canon art:** the screen and commerce atlas pictures (ASSET-042: BEER, MARKET, the cyan figure, NIGHT MKT) are cyan, and the poster also uses pink. Retint the atlas (T3), or tint it at draw time through `MegacorpHue`?
- **Mast footings:** on a 20 m street, a kerb mast cannot stand 5 m outside a 16 m lane. Waive the rule for masts whose panel is 11 m up, or keep masts to the kerb strips and plazas only?
- **r6 (podium approach):** the yard has no street rect, so no crossing. Add a yard apron rect to the map?
- **Podium:** the floating "UNITY IS MANDATORY" hologram (UndercityLandmark.cs:315), a Commerce AdTower at (646,483) and a rooftop board at (599,280) on State ground.

Verdict: pass-with-fixes
