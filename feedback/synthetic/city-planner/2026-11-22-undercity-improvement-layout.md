# Undercity improvement plan: the layout half

city-planner, 2026-11-22, for kr0. Proposed: nothing here is a rule until kr0 says yes. New names are proposed (they go to `design/proposals.md`); only `place.night-bazaar`, `place.extraction-point`, `faction.government`, `faction.megacorps` and `faction.crew` have lore ids. The look half (shading, palette, signs as art) is the art-director's and tech-artist's.

**About the references.** All 16 images are BigMediumSmall marketing renders (the Cyberpunk and Chiba City packs). No Kowloon or favela photos were among them, so those ideas come from `research/2026-11-20-cyberpunk-metropolis-kit.md` and general knowledge. We take ideas only: we never copy a building, sign or logo, we never run these images through Scenario, Gemini or Trellis (the packs say no AI use), and they stay out of the repo. Every piece below is drawn fresh, in flat cel colours and the State palette, and built as a Blender-scripted kit (metr0niks-blender skill) or as voxel boxes.

## 1. The Undercity today

Source: `Hardlight/Gen/RaidGen.cs`, Undercity loop (lines 205 to 231); the district is 480 x 336 x 96 m.

- **Where it is.** Band 1 is the strip from x 0 to the avenue (`AvA`, 80 to 96 m), cut into 5 or 6 rows by the 20 m east-west streets that run across every band. Wave 1 lands here, in sight of the insertion.
- **What gets built.** Each row half is a run of single boxes, 18 to 32 m wide and 7 to 20 m tall, one deep to the row's centre line. Each box has a 1 m roof slab, warm windows on 30% of the wall, a 30% chance of an awning at 4 m, a 20% chance of a pink or cyan neon bar and a 30% chance of one 3 m tank. 25% of lots are left empty and 30% of gaps are 14 to 24 m yards.
- **What's flat:**
  1. **One box per lot.** There's no ground floor, middle or top and no shared floor height, so it reads as crates, not tenements (the same finding as the op 2 captures).
  2. **One layer.** Nothing stacks, overhangs or bridges, and no roof leads to another roof. The roofs (7 to 20 m) are scattered heights with no way up except jumping, so they're never a second street.
  3. **No overhead layer.** No cables, laundry or sign arms over the streets, and nothing between the shacks and the 14 m deck. The district's best mood (canon ASSET-019 `undercity-valley`, `undercity-stacks`) is missing.
  4. **No purpose.** No market, square, shrine or water tower. Empty lots are random, so every row plays the same.
  5. **No silhouette.** The west edge stops at x 0 at shack height, so the skyline is the podium's alone and the Undercity has no profile of its own.
  6. **Street edge.** The avenue kerb is a bare 4 m strip: no crossings, bollards, metro mouth or barriers, and none of the 48 to 64 m kerb cover (open review item M3).

## 2. What to take from each reference group

| Group | Take | Leave |
| --- | --- | --- |
| **Megablocks** (BMS hero and mega buildings) | One fused mass with a podium base, a body with neon belts and a cap with tanks and antennas. Big simple shapes with fine trim on top. Shops tucked under an overhanging body. | Clean corporate glass. Photoreal panel noise (ink throws it away). |
| **Kowloon walled-city stacking** | Blocks fused into one wall. The rooftop as a second street (shacks, tanks, antennas). Plank bridges between roofs. Cable webs over alleys. Narrow alley canyons with daylight from above. | 2 m slots: a mech can't use them, and they hide the enemy read. |
| **Favela hillside terracing** | Houses stepping up a slope, each roof the next house's yard. Stairs and ramps zig-zag between them. A water tank on every roof. One lookout at the top. | A real hill: the world is flat, so the "hill" is a built mound of old concrete stumps. |
| **Chiba/tenement buildings** (BMS 2 to 6 storey walk-ups) | Ground floor different from the floors above (shutter, awning, lanterns). Fire stairs on the outside. A billboard frame or tank cage on the roof. Duct and pipe runs down the side. A corner building that turns the corner. | Human-scale detail made bigger. The mech is 8 m (art bible), so a tenement is 4 to 8 floors of 3 m, not 2 floors. |
| **Street kit** (crossings, bollards, metro mouth, poles, barriers) | Crossings at every street meeting, kerb lines, a metro stair mouth as a small State landmark, light and signal poles, hazard barriers. | Scaled-up bollards. Human props stay human-size dressing the mech crushes. Mech cover comes from mech-size props (section 3, phase A). |
| **Neon signs and boards** | Vertical blade signs on steel arms. Sign stacks on a facade. Picture-only shop signs. One big sign per block as a landmark. | Any copied logo or word. Shop signs stay picture-only. |
| **Highway modules** | Elevated legs on pillar rows, ramps and loops, decks above the slums. | Dead ends. Every line ends in a portal (city-planning section 2). |
| **Trash and dressing** | Bag heaps, box piles and litter fields gathered against walls and pillars. | Ankle-height litter as gameplay. It's view-only. |

## 3. Changes in phases

Every phase keeps **the fixed rules**:
- Fight streets 20 m or wider.
- 12 m clear over every street, yard and alley (nav `Clear` 11). Cables, laundry, signs and bridges sit only above 12 m.
- One connected walk from the insertion to the podium. The 75% two-mechs-abreast check still passes.
- Wave 1 lands in band 1, 60 to 100 m along the path, on street cells only, never on a roof.
- The Uplink square (180 m) and the clear disc are untouched.
- The band-2 vault door keeps a Slate or Stone shack face on the avenue's west kerb (`AvA - 16` to `DeckX`), and camera walls stay flush at 8.5 to 11.5 m.
- Relay marks, if the backlog brings them, get the same reserve-first rule as vaults.
- Colour roles: State red only on State things; crew pink and cyan only on tags, holograms and shop fronts under the shop-neon allowance; Sodium only as street light.
- Web budget: about 90 draw calls for the whole district, 3 kit materials, and signs in one atlas with one glow material. Kit pieces are instanced, and voxels stay in the palette material.
- Generation time stays well under `raidBuildMs` 3000 (today about 30 ms). The determinism goldens are re-cut once per phase, on purpose.

### Phase A: quick wins (the generator only, no new building types)

1. **Base, middle, top on every shack.** Each lot becomes 2 or 3 stacked boxes: a ground floor 6 to 8 m tall in a different colour with a shutter or awning; a middle of 3 m floors with windows in 4 m bays; a cap with a tank, AC cage or billboard frame. Heights go from 7 to 20 m up to 12 to 36 m.
   - *What you see:* tenements, not crates.
   - *Why it's more fun:* taller walls make real alley canyons. Roofs sit at jet height. The ground floor is the 12 m breach chunk, so a breach reads as "through the shop".
   - *Must keep:* the avenue-kerb shacks stay 20 m or under, so the 14 m deck and its skyline still read from the insertion.
2. **Rooftop shacks and tanks.** Half the roofs get 1 or 2 shacks (6 to 10 m wide, 4 to 6 m tall) and a water tank, set back 2 m from the edge.
   - *Why it's more fun:* cover on the roofs, and a mech-size reason to look up. The pack's roof-lurk rule already punishes camping (`RoofRise` 4 m).
3. **Height gradient.** The tallest stacks (30 to 36 m) back onto the west map edge, and roofs step down toward the avenue.
   - *What you see:* the Undercity reads as a slope down to the deck, like a favela facing the State.
   - *Why it's more fun:* the high ground is behind the insertion, the low ground ahead. Players read it as "go east".
4. **Overhead layer.** Cable webs, laundry lines and blade sign arms cross every alley and every second street, at 12 to 20 m.
   - *How:* view-only, instanced kit meshes on one material. They have no collision, so they never stop a jet. They drop as debris when the wall they hang from breaks.
5. **Purposeful gaps.** The 25% random empty lots are replaced by, per row:
   - one 8 m alley canyon, which fits a mech and a walker but not an Elite or the boss (nav fit);
   - one yard of 24 m or more with a trash heap (4 to 8 m, crushable) and a burning barrel.
   - *Why it's more fun:* flank routes the big enemies can't follow, and cover at mech scale.
   - *Must keep:* alleys don't count toward the 75%. Every alley joins a street at both ends.
6. **Street kit at the avenue and street meetings.**
   - Painted crossings at each meeting.
   - One mech-size cover piece every 48 to 64 m on the kerb: a stall cluster, a 12 x 3 x 2 m stencilled barrier, a container or a burnt car. This closes M3.
   - One State metro stair mouth (16 x 8 x 6 m, cyan transit sign) per district on the avenue kerb. It's a small landmark and a natural wave-1 drop spot.
   - Bollards and signal poles stay human-size, crushable dressing.

### Phase B: new building types (one kit each; names proposed)

1. **Tenement with shop base** (the new filler; Chiba walk-up).
   - *Size:* 16 to 24 m wide, 18 to 36 m tall. The ground floor carries a picture-only shop sign from the 8 shop kinds. Outside fire stairs, a duct run, a corner variant that turns the street.
   - *Why it's more fun:* every street front reads as "whose street", and stair runs give tick-climb lanes.
2. **Fused block** (Kowloon; working name "walled block").
   - *Size:* one mass 60 to 90 m along x, a full row deep, 36 to 56 m tall, with 1 or 2 light wells. A 20 m gate passage with 12 m clear runs through it on the street line, so the street still runs through. Its roof is a shack field with plank bridges.
   - *Why it's more fun:* a vertical arena. The passage is a choke and a breach target, and the roof is a sniper perch with a way up.
   - *Must keep:* at most 1 per district. The roof is reached by a stair tower or terraces (no jet-only roofs over 2 hops). The passage's ceiling is an 8 m upper chunk that can fall: a collapse hook.
3. **Terrace mound** (favela hillside).
   - *Size:* a built mound of 4 to 6 terraces, 4 to 6 m apart in height (to be checked against one jet hop in the Lab), 48 to 80 m across, against the west edge. Zig-zag stair-ramps 8 m wide climb it (walkable, 1 m up per 2 m along, like the deck ramp). Shacks stand on each terrace, with a water tower at the top.
   - *Why it's more fun:* a jet-jump playground with a clear climb, and it overlooks the wave-1 street.
   - *Must keep:* walkers path only on ramps (nav `Foot` 2), so terraces are mech and tick space. A landing picker never drops on a terrace.
4. **Plank and pipe bridges.** Spans 4 to 6 m wide between roofs at 14 m or higher, over alleys or 20 m streets.
   - *Built as:* breakable `Span`s with their ends as support, so shooting one drops it on the street below (collapse damage, CRUSHED).
   - *Why it's more fun:* rooftop routes, plus ambush drops onto a wave in the street.
   - *Must keep:* 12 m clear underneath. At most 6 per district.
5. **Stall stumps under the deck.** Market stalls on stumps, 4 m or lower, between the pillar rows, leaving the 26 m clear lane.
   - *Why it's more fun:* it fills the dead zone under the deck and gives cover that gets crushed when a span falls.

### Phase C: landmarks (one or two per district, from the seed; each one readable from the insertion)

1. **Water tower plaza** (from the old Underpass U1, which kr0 liked). Four legs carry a 10 m tank at 16 to 24 m over a yard of 32 m or more. Shooting all four legs drops it as a collapse.
   - *Why it's more fun:* it teaches "the city is a weapon" in wave 1.
2. **Neon gate arch.** A sign gantry over a 20 m street, bottom at 14 m, with one big picture-sign as the block's landmark.
   - *Why it's more fun:* a breakable that falls across the street as a wall of rubble, which reroutes walkers.
3. **Megablock edge wall.** A 48 to 80 m backdrop slab along the west edge (H cap 96), with sign belts and lit windows. It gives the Undercity its own skyline and hides the map's end.
   - *Must keep:* not walkable, and it counts as the edge wall.
4. **Market square** (proposed; not the Night Bazaar unless kr0 wants the stop shown in the district). A 32 x 32 m square under sign stacks, with stalls ringed round it.
   - *Why it's more fun:* the natural wave-1 arena.
5. **Highway leg over the Undercity** (later, the BMS highway idea). A 32 m deck at 28 m across z, with a tunnel portal at z 0 and at z D. It needs network checks and its own budget line.

## 4. Checks to turn into EditMode tests (seeds 1 to 300, as today)

1. No voxel and no bridge underside below 12 m over any street, yard or alley cell of band 1.
2. The walk from the insertion to the podium passes. The 75% two-abreast check holds, alleys excluded.
3. Every alley joins a street or yard at both ends. Each one is 8 m or wider and passes the walker fit but not the Elite fit.
4. Each band-1 row has 1 alley and 1 yard. The district has 1 to 2 landmarks, at most 1 fused block and at most 6 bridges.
5. Wave-1 landing cells are street cells only, in band 1, 60 to 100 m along the path.
6. Every roof above 14 m reached on foot has a stair, ramp or terrace path, or is within 2 jet hops of one.
7. The band-2 vault door still finds a Slate or Stone face on every seed that found one before.
8. Colour roles (city-planning section 9, check 6) hold on band 1.
9. A draw-call and material count for the band (measured in the Lab capture) stays inside the 90 / 3 + glow budget.

## 5. For the art-director (requests, not art)

- A **type sheet per new type**: tenement with shop base (3 variants plus a corner), fused block, terrace mound, plank bridge, water tower plaza, neon gate arch, megablock edge wall. Each one flat cel, State palette, with an 8 m mech outline for scale.
- A **sign atlas brief**: 24 picture-only shop signs (the 8 kinds x 3), 6 blade arms and 3 big landmark signs, drawn fresh. No reference images go into any model.
- A **band-1 map board**: top-down, with the gradient, alleys, yard, landmark and bridges marked, beside today's capture.

## Open questions for kr0

1. Should the Undercity rise toward the map edge (the favela slope, recommended) or stay low everywhere?
2. Can the Night Bazaar stand in the district as a landmark, or does it stay a city-map stop only?
3. Phase C5, the highway leg: now, or with the neon district in ops 3 to 6?
