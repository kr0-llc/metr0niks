# City-planner review: Undercity ads takeover slice 2 (7 ad placement, 8 map look wave 3), 2026-12-06

Review mode, one critic round. Request: kr0 2026-12-05, "make sure to improve the look of the map and placements of ads".
Worktree read: `.claude/worktrees/uc-adsites` (claude/uc-adsites, ff8647ba7 per drawcalls.md).
I judged it against visual plan §3 (ads, clearance) and wave 3 (L1, L2), `design/level-design.md`, and `design/city-planning.md` (colour roles, Sodium = street light only).
Evidence I used: `art/hardlight/playtest/2026-12-06-map-look/contact.jpg`, after frames r2, r6, c1, e5, a4, a6, a10, a11 and `drawcalls.md`; `2026-12-06-ad-placement/after/` frames a1, a11, c9; the `ADS` block in `tools/maps/undercity_compose.py` (lines 1048 to 1123); `UndercityLightPlan.cs`; and the audit `design/reports/2026-12-06-undercity-ad-audit.md`.

**Verdict: ship with follow-ups.** Placement now follows street logic: end walls on z195/301/408, eight corner wraps, a site at least every 120 m on every arterial, nothing in a lane or ring, and zero facing pairs. Draw calls are flat (median +0.4%). The look gain is real on the avenue (r2, e5) and z301 (a10). It is weak under the deck (c1, c9), on the podium (a6) and on the megablock drums (a4). Nothing here blocks the ship. Five follow-ups are listed below.

## Problems, newest first

1. **Wayfinding plates lie about the map (c9, `deck-1..11`).** The 11 plates rotate words on a 48 m beat. METRO sits at z 72 and z 314, STATION at z 218, HOSPITAL at z 264, CLINIC at z 456, EXIT at z 26 and z 410. The compose script names no hospital, metro stair or station near any of these bays. A plate with no arrow at a bay with no exit is decoration in the State's font, not wayfinding. Real wayfinding sits at decision points (the four crossings under the deck at z 87, 195, 301 and 408, and the ramp foot) and gives one destination per direction with an arrow. The MARKET 市場 plate in c9 reads well as an object: white on gunmetal, legible at about 30 m. Only its job is wrong.
2. **Corp boards on the State corner block at x 294 to 302.** `z87-5w` (corp wall_w, x 294, z 87) is 8 m from `z87-6c` (State corner wrap, x 302, z 87). `z195-5w` (corp wall_w, centred x 297, so it spans about x 293 to 301) is about 5 m from `av-4c` (State corner wrap, x 302, z 195). In each pair, two factions share one building corner. That breaks city-planning's colour roles: red, State boards and posters belong on State-owned buildings only, and the avenue's west kerb is the State's. The audit's "faction gap" question is really this pair problem, not the avenue as a whole.
3. **Avenue faction split: keep it and write it as a rule.** The west wall (x 302 to 306) carries only State boards (av-1, 4, 6, 7, 8, 10). The east wall (x 388 to 389) carries only corp boards (av-2, 3, 5, 9). The avenue is 82 m wide. A State kerb staring across a lane-filled avenue at the megacorp face is a zone key and a dystopian read, not a clash. Fix the rule rather than add a gap: **one faction per wall face and per block corner; across a street, factions may face each other; on one face, State and corp sites keep 40 m apart** (the same number `Billboards` already uses).
4. **Most wall sites face across the street, not along it.** Of the 54 ad sites, about 21 face along the street: the 3 end walls, pod-1w, 8 corner wraps and 9 masts. About 33 are wall boards whose normal points across: every avenue wall board, x4-1/3/8, and nearly all z87/z195/z301/z408 boards. On the 82 m avenue that is fine, because the far wall is seen square-on from the other kerb. On 20 to 30 m streets these boards are edge-on from any distance and only turn square within about 25 m, which is also where an 11 m bottom leaves the chase frame (a11: the RICE board sits in the top third at about 25 m; a10: BEER is already half out at the near kerb). §3 already ranks "along the street beats across". The cure is the city's own: **projecting blade boards** (perpendicular to the wall, on a bracket, facing along the street). See follow-up 2.
5. **Wall boards 8 to 14 m up, above the frame within about 30 m.** kr0 ruled on 2026-12-01 that the camera is not a placement rule, and I keep that. The real cause is item 4: an along-street board is read from 60 to 150 m away, where an 11 m bottom sits mid-frame, so the near-field cut-off does not matter. Most of the 33 across-street boards have y = 11 (the terrace ones read 15 to 21 absolute). On streets 30 m wide or less, a 9 m bottom keeps the board in frame down to about 20 m and stays inside 8 to 14 m. Proposed as a default, not a rule change.
6. **Megablock drums still bare (a4).** The audit counts "megablock faces x 354 to 515" as served by av-2/3/5/9 on the flat east avenue wall. The a4 frame looks at the round drums and shows no ad. A flat ASSET-117 frame cannot mount on a drum. The drum needs a wrapped ticker band (proposed `band_u`: a 12 to 24 m arc, 3 m tall, bottom 11 m, magenta corp only), one per drum facing the street it fronts.
7. **Mast rhythm thinned: 62 masts against roughly 76 ideal.** The two N-S lines are about 496 m long. At 30 m per kerb that is about 17 masts per kerb, or 68, plus about 8 on the approach. So about 14 stations (about 18%) were skipped by the lane rule: on x440 the 2 m wall-foot strip has no room for a 2.95 m footing. The kerbs are staggered by 15 m, so one skip makes a 45 m street gap, already over the plan's 40 m cap. Two skips in a row on one side make a 75 m hole. A city lights narrow streets from the wall: a bracket lamp with the same 13.4 m head on a wall arm, no footing. **Fallback: where `Find` fails, mount a wall bracket at the same station.** That gives zero skips and the rhythm holds.
8. **Podium approach shows no sodium rhythm (r6).** r6 after shows short lamps and the State red flood on the door. There is no 14 m mast and no pool beat leading to the podium wall. The `approach` line runs AvB+4 to PodX-6, about 117 m (4 stations per kerb), minus the x440 crossing avoid band. Whatever survived is not in frame. The approach is the State's front door, so give it floods rather than sodium: red and white masts paired on both kerbs every 30 m, and keep sodium for the public streets. That is the stronger zone key.
9. **Under-deck key too weak to read as its own zone (c1, c9).** c1 shows a few small cold-white strip rectangles on the slab. c9's ceiling reads amber from the beam-edge strips, and the floor pools are faint grey discs. A player still reads the space as the avenue's sodium grey. The key needs either continuous strips along each beam line (every 16 m beam, not spot rectangles) or pool intensity at least 2x the current cold pools. Lighting levels are visual-critic's and tech-artist's call; the layout ask is one strip per beam bay, both carriageways.
10. **Podium plaza (a6) floods read faintly.** The red stripe and the white-cross board read. The "hard red and white floods on the rim" show as one white pool and a faint red rim. It is acceptable for this wave; flagged for L2's tuning.
11. **Two large State boards 37 m apart on one wall.** `pod-1w` (x 515, z 168) and `z195-8e` (x 515, z 205) are both wall_u on the podium's west wall. The test passes because they serve different streets. The wall reads crowded from the plaza. Move pod-1w to z 150 or below (45 m or more apart) or shrink it to wall_w.
12. **Mast arm short for the avenue.** HeadStreet 2.67 m puts the lamp head 2.67 m into an 82 m avenue, so pools hug the kerbs (e5, r2) and the middle carriageway beside the deck stays dark. It is acceptable because the deck strips light the middle. Note it as a future longer avenue arm (an 8 m reach, one mech).
13. **a1 station looks at a wall.** `a1-screen-street-x440` after frames a building face from about 5 m with no x440 board in view. That station cannot judge x440 placement. A new station is needed, `a1b-x440-along`, at street centre looking north from z 60 toward x4-2c and x4-3w. Never rename a1.
14. **Slogan on a commerce board (a10).** The BEER board carries "EFFICIENT. SILENT. LOYAL.", a State voice on a corp board. It may be deliberate co-branding, but it blurs the faction read the slice is building. It is a narrative-consistency item and goes to kr0 below.

What works: the end walls at x 515 (a10 shows the far board centred down z301), the corner wraps at junctions (a11 RICE), masts facing along the street, the market mast cut, the lane and ring keep-outs, and the mast pools on the avenue at e5 and r2 (sodium, kerb-footed, out of the lane). The red flood and door on the podium wall (r6) read clearly as State. Draw calls are within +3.5% at every budget station, and there are zero new real-time lights.

## Top 5 follow-ups (numbers)

1. **Wayfinding at decision points, with arrows.** Replace the 11 rotating plates with 8 to 10 plates, placed as follows:
   - **Crossings:** 2 per under-deck crossing (z 87, 195, 301, 408), one on each approach pillar. Each plate's bottom is 6 m, flush on the pier, and its face looks along the deck.
   - **Ramp foot:** 1 plate.
   - **Word and arrow:** each plate shows one word plus an arrow glyph (← → ↑), and the word must name a place on this map within 250 m along the side street. That gives MARKET ← at z 195 (market x 140 to 180), PODIUM → at z 195 and z 301 (x 515), and DECK or METRO ↑ only at the ramp foot or a stair that exists.
   - **Unbacked words:** HOSPITAL and STATION are dropped unless a lot is one (if the white-cross State block in a6 is a hospital, it gets HOSPITAL → at the nearest crossing).
   - **EXIT:** only at the deck ends z 26 and z 506, pointing at the edge gates.
   - **Test:** every `sign` has a `to` target mark within 250 m and an arrow that agrees with the side street.
2. **Projecting blade boards on narrow streets.** Add a new mount `blade_v` (3 x 6 m, perpendicular to the wall on a bracket, bottom 11 m or more, so it meets §3's view-only overhead rule; projection up to 4 m allowed above 11 m). On z87, z195, z301, z408 and x440, convert at least 1 in 3 across-street wall boards to blades, which is about 10 of the 33. That gives along-street sites ≥ 50% on every street 30 m wide or less. Keep the ≤1 large per 60 m rule. A §3 edit for kr0 is in Q2 below.
3. **One faction per face and corner.**
   - **Move:** change `z87-5w` and `z195-5w` to State, or move them 40 m or more west, off the x 294 to 302 State corner block.
   - **Rule:** on any one wall face, State and corp sites keep 40 m apart. Across a street there is no faction gap.
   - **Test:** a pair check per face. The avenue split (west State, east corp) is written into `design/city-planning.md` as an adjacency rule.
4. **No skipped mast stations.** Add a wall-bracket fallback (same head, 13.4 m, arm 2.67 m, no footing) wherever `UndercityLightPlan.Find` fails on a kerb with a solid wall behind. The test becomes: on every served kerb, gaps are 30 ± 3 m, and the longest unlit run along a street (both kerbs merged) is 40 m or less on the avenue, on x440 and on the approach. Expected count: about 76 heads. The podium approach takes State red-and-white flood masts instead of sodium, 4 per kerb.
5. **Zone keys that read.**
   - **Under the deck:** one cold-white strip per beam bay (every 16 m), both carriageways, with pool strength at least 2x the current pool.
   - **Megablock drums:** a `band_u` ticker (magenta, corp, bottom 11 m) on each drum facing the avenue or x440. There are about 6 drums visible from a4 and the avenue.
   - **Station:** add `a1b-x440-along` so x440 can be judged at all.
   - **Acceptance:** visual-critic calls c1, c9, a4 and a6 "distinct key" and r2, e5 and a1b "a board ahead".

## Rules this adds to `design/city-planning.md` (after kr0's answers)

- Ads: one faction per wall face and per corner; across a street, factions may face each other.
- Along-street sites (end walls, corners, masts, blades) make up 50% or more of sites on streets 30 m wide or less.
- Wayfinding signs stand at decision points, carry an arrow, and name only a place on the map.
- Street lights: every arterial kerb station is a mast or a wall bracket, never skipped. The State approach is lit with red and white floods, the public streets with sodium.

## Questions only kr0 can answer

1. **Avenue faction split.** Keep State on the west wall and megacorp on the east, facing each other across the 82 m avenue, as a deliberate zone key? Or do you want a gap?
2. **Projecting blades.** May a board project up to 4 m from its wall above 11 m (§3 now caps wall items at 1.2 m proud from 8 m up)? This is how dense cities point signs down a street.
3. **Board height on narrow streets.** Default 9 m bottoms on streets 30 m wide or less, so boards stay in frame closer in? The 8 to 14 m rule is unchanged, and the camera is still not the rule.
4. **Wayfinding words.** Should plates only name places that exist on the map (MARKET, PODIUM, DECK, EXIT), with arrows? Or do you want "city beyond" words (METRO, HOSPITAL, STATION) as flavour pointing off-map? If a6's white-cross State block is a hospital, is it one in lore?
5. **The podium approach.** Lit as the State's (red and white floods), not with public sodium?
6. **"EFFICIENT. SILENT. LOYAL." on a beer board.** Deliberate State and corp co-branding, or should State slogans stay on State boards only?

## Queries still to run (no Bash here)

- `npm run art:find -- "megacity district street lights wayfinding"` and `npm run lore:ask -- "hospital metro station Undercity"`: whether a hospital or metro station has a lore id or a lot on this map.
