# City-planner review: Undercity visible pass, sub-slice A (2026-11-22)

Read: `design/city-planning.md` s3, s4 (colour roles, shop neon allowance), s9; BOARD plan and notes; `UndercityPlan{,.Signs,.Street,.Roofs}.cs`; captures `art/hardlight/playtest/undercity-pass-a/`; canon `undercity-fight-street-v1.jpg`. Placement rules (three heights, blade proud 1.2 m, lane 16 m, mouths 50 percent, clusters 2 to 4 set back 2 m and 6 m from marks, lines over 12 m) are met in code. The faults are colour roles and canon fidelity. Newest first.

## High

1. **Roof frames ignore fabric and zoning.** `Frame` takes any roof except Garden, Deck, Podium, Pave, Street, Lane, Pillar, Rail, and colours it with `ShopColour` (pink, cyan, lime, violet, all lit). A frame can stand on a Slate, Stone or Indigo (State or Infra) roof: commerce neon on State fabric, against s4 ("pink never on a State or corporate lot except as a tag decal"; shop neon covers shop fronts on Slum, Market, Bazaar and Undercity lots only). Change: reuse the `stateFabric` test on the roof's top byte and skip the frame there (clusters may stay, unlit). Add the same assertion to the tests.
2. **State notices are not limited to State fabric.** `Signs` places a notice on any wall where `!b.Neon` at 18 percent, doubled on Slate, Stone or Indigo. A non-neon slum wall (or Stacks Indigo) gets a red State notice. Rule: State notices only on State fabric. Change: require `b.StateFabric`; drop Indigo from `stateFabric` (Indigo is Infra and Stacks in s4, not State); drop the 18 percent base share.

## Medium

3. **Shop kinds do not follow zoning.** `shop = fh % 4` gives Food, Repair, Bar and Crew per front. s3 names 8 kinds and the spike check wants 6 of 8 per patch. Crew pink is a "shop kind" on 25 percent of fronts, so it is not crew tagging but street pink; canon has pink only as small tags (right, mid-height). Change: pink on at most 1 front in 8 and as stall-size faces; spread the other 7 over amber, cyan, lime, violet, white.
3b. **Palette in the captures.** `KeepOldNeon` keeps the big pink and cyan verticals, so in `insertion-street-on` and `wave1-night-on` pink leads and amber and violet (the canon's lead pair) barely show. Tuning call: cap old pink verticals to 1 per block, or recolour them by shop kind.
4. **Stale captures.** `insertion-street-on.png` and `night-rain-on.png` show opaque beige discs at the wall foot, which round 2 removed. Only `wave1-*` were retaken. Recapture before the fun gate.
5. **Mouths are invisible from the play camera** (open item a). The awning and counter hide the interior; canon shows a lit shutter with a figure. Change: raise the glow band to 1.8 to 3 m and tilt the awning up, or put the glow on the awning underside plus the street spill only.

## Low

6. **Lines are too thin and rare.** Gauge 0.15 m is under 1 px at game zoom; canon's laundry lines are the street's skyline. Use 0.3 m, raise `LineShare`, allow a line over a street between roofs of 15.5 m or more.
7. **Kerb use.** Counters (2 m) and awnings (1.6 m) respect `Kerb` on streets. In alleys (`Kerb = MaxValue`) a mouth is not allowed, so fine; puddles run up to 3.3 m from the wall and are not clamped to the kerb (harmless, flat). Pools are cut at the kerb: good.
8. **Tests to add:** roof frames never on State or Infra fabric; notices only on State fabric; pink under 15 percent of fronts; mouths over all street-facing ground bays are 40 to 60 percent (today the share is of eligible bays only).

Lane clear, heights, set-backs, perch keep-outs, vault and camera faces: no breaks found.
