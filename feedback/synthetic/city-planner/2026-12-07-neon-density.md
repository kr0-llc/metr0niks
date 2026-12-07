# Neon ad density: Undercity vs the Neon demo (city-planner review, 2026-12-07)

Scope: uc-neon worktree, slice 3b (Neon Ads frames, 18 groups, 100 screens, `tools/maps/undercity_compose.py` ADS + GROUPS -> `ext.ads`).
Evidence: `art/hardlight/playtest/2026-12-07-neon-frames/compare--*.jpg`, `design/reports/2026-12-07-neon-ads-study.md`, `art/hardlight/playtest/2026-12-07-neon-study/01-08`.
Draft, not canon. Placement rules here are visual-plan rules (`design/plans/2026-12-01-undercity-visual-plan.md` section 3), not GDD rules.

## 1. How far off (newest problem first)

1. **At the gameplay camera, after looks almost the same as before.** a10 (z301), a11 (X junction), r2 (avenue junction): 1 to 3 boards in frame, all small and far; the demo frame shows 15 to 30.
   b1 and b2 show the new stacks and clusters only when the camera looks up at a tower. The chase cam (about 19 m behind and above, pitched down) frames roughly 0 to 15 m of wall
   on the near 40 m and 0 to 30 m further out. Our boards start at 12 to 14 m and stand on tall walls, so they sit at the top edge of the frame or above it.
2. **Density is about 5 to 8 times too low.** 100 screens over roughly 5 km of street facade (both sides of the arterials and cross streets) is about 2 boards, or 0.35 groups,
   per 100 m of facade. The demo has a cluster of 3 to 6 boards on about every other tower face (study section 1, Density), which comes to 3 to 4 groups per 100 m of facade on its busy streets.
3. **No low band.** The demo's shopfront neon (08: letter panels, icons, vertical text blades at 1.4 to 10 m) is what a street-level camera reads first. We have flat shop signs only.
4. **Sizes are all medium to large.** Our mix is wall_w, wall_v and wall_s at 4 to 8 m. The demo is about half small pieces (posters, icons, small squares of 1 to 3 m at our scale).
   Small pieces make the "crowded" read for few tris.
5. **Spread is even, contrast is missing.** Groups are spread one per street. The demo piles ads into one or two canyons and leaves the rest bare, and the contrast is what makes
   the canyon read.
6. **End walls and corners are unused.** The walls that close a street's view (T heads, bends, the far side of an X) are what the chase cam looks at most, and none carry a group.
7. Honest framing note: most demo frames are taken from 20 to 60 m up, across a canyon. Our camera never gets that view. The goal is to match the **fill of a chase-cam frame**
   (8 to 15 lit pieces on a canyon street, 2 to 4 on a calm one), not the demo's framing.

## 2. Street classes (which streets get what)

| Class | Streets (proposed) | Why |
| --- | --- | --- |
| Neon canyon | x440 avenue z 117 to z 301 (the megacorp faces); z195 market stretch x 160 to x 440, outside the Liberation ring | Commercial frontage, the main routes players walk, and they read as the "downtown" |
| Lit | z301, z408 (the Uplink drop street, outside the U-site rings) | Secondary arterials: a few groups, long bare runs between |
| Calm | z87, the State plaza and podium faces, the deck underside, census blocks | Government and transit: State plates, one State screen per plaza, sodium light. Bare runs are the contrast |
| Alleys and side lanes (8 to 16 m) | all | Low band only, no wall boards |

## 3. Recipe (numbers at the 8 m mech scale)

**Groups per 100 m of facade (each side counted separately):**
- canyon: 3 groups, the bare run between groups 12 to 25 m, ad area about 12 to 15 percent of the lit facade;
- lit arterial: 1.5 groups, bare runs 40 to 60 m;
- side street: at most 1 group on one side only;
- calm: 0 groups (a State screen at a plaza is the only exception), bare runs of 80 m or more.

**Height bands:**
- **Low, 4 to 10 m (the shopfront band; new):**
  - flush letter panels and icons, at most 0.5 m proud, bottom 4 to 6 m, 1.5 to 6 m wide, one per shop front, about every 12 to 16 m of shop frontage on canyon and lit streets;
  - projecting vertical blades, 1.5 x 6 to 8 m, standing out 1.5 to 2.5 m from the wall at right angles to it so they read down the street axis.
    A projecting blade's bottom is at least 9.5 m (8 m mech plus 1.5 m), or it hangs only over a kerb strip mechs cannot walk.
  - Pieces in this band never sit over a door, never sit in a lane or an objective ring, and never collide (views only).
- **Mid, 9 to 24 m (boards):** clusters and the first board of a stack. The first bottom moves from 12 to 14 m down to 9 to 16 m.
- **High, 24 to 60 m (stacks):** blade stacks of 3 to 5 boards on walls of 36 m or more. These read on the skyline and when the camera looks up a canyon.
- **Roof edge:** one roof_w (10 x 5 m) or roof_u (16 x 4 m) truss board per block on canyon streets, on the parapet facing the street. This is the only ad TopDown reads besides glow strips.

**Size mix by count, per canyon group of 5 to 7 pieces:**
- 1 large (wall_u 12 x 3, wall_w 8 x 4 or wall_s 5 x 5);
- 2 medium (wall_v 4 x 8);
- 2 to 4 small (posters of 2 to 3 m, icons of 2 x 2 m at x4 to x5 of the pack, mast_s 4 x 4).

Across the map: about 15 percent large, 35 percent medium, 50 percent small.

**Corners and end walls:**
- Every X junction on a canyon street gets corner_v wraps, stacks of 2 to 3, on 2 of its 4 corners. A third corner gets a cylinder (once its uv is checked) or a pole.
- On lit streets, one corner per X junction gets a wrap.
- Every end wall that closes the view down a canyon or lit street (T head, bend, the far face of an offset junction) gets the biggest cluster, centred on the street axis, 9 to 30 m up.
  This counts as street logic (the wall faces the traffic), not camera placement.

**Poles:** one cantilever pole per plaza edge or median on canyon streets, about every 120 m, outside lanes and rings. None on calm streets.

**Colour by role:**
- megacorp strips: amber, white or magenta `#c84bff`;
- State strips: `#e0283c` or sodium;
- no `#ff4f9a` or cyan outside the Krew takeover.

Mix two or three strip colours per canyon group. One colour per group, as now, reads flat.

**Budget check:**
- about 300 boards plus about 80 low-band pieces. At 150 to 300 tris each that is about 60k to 100k tris, about 3 times the study's estimate for 120 boards;
- still +1 draw for the frames and +0 to +1 for the neon glow;
- GPU time needs a capture on kr0's PC.

## 4. Rules to relax (visual plan section 3 and slice 3b; none is a GDD rule, so kr0 needs to see the result, not a decision row)

| Current rule | Proposed |
| --- | --- |
| First board 8 to 14 m (stacks 12 to 14 m) | Split it into the bands above. The low band at 4 to 10 m is new. A board's first bottom may be 9 to 16 m |
| At most 1 group per facade per 60 m | Canyon: up to 2 per 60 m, at least 12 m bare between them. Lit and side streets keep 1 per 60 m |
| No two large boards on one street within 60 m | Measure it per side, 30 m on canyon streets |
| None facing each other (within 40 m) | Canyon: allowed if their centres are offset by 8 m or more along the street or 6 m or more in height. Elsewhere it stays |
| A group's patch at most 60 percent of the wall run | Keep it. End walls up to 75 percent |
| Kept unchanged | none in lanes or objective rings; never over a door or window run; faction by building; solid wall 1.5 m over the top |

Open for kr0 (from the visual plan, question 4): may shop neon in the low band use pink tinted off `#ff4f9a`, or must it use the megacorp roles only? Until kr0 answers, the megacorp roles only.

## 5. Checks for HardlightUndercityAdSitesTests (EditMode)

- Each street's groups per 100 m of facade fall within its class band: canyon 2.5 to 3.5, lit 1 to 2, calm 0.
- No bare run on a canyon facade is longer than 25 m, and no calm facade carries a commercial site.
- Every end wall of a canyon or lit street carries a group; every X junction on a canyon street has 2 or more corner wraps.
- Every projecting low-band piece has its bottom at 9.5 m or more, or stands over a non-walkable cell.
- The size mix is 40 percent or more small pieces.
- An offline frame count: from 10 chase-cam poses on canyon streets, 8 or more pieces are in the frustum.
