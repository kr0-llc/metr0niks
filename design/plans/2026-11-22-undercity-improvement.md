# Undercity improvement plan (2026-11-22, proposed)

kr0, 2026-11-22: "make the undercity district even cooler ... megabuildings, neon signs, set dressings, city building, slum buildings ... kowloon walled city ... favelas ... a beautiful and immersive game that's fun with a cartoony cyberpunk aesthetic." Nothing here is a rule or canon until kr0 marks it. Full working: [layout half](../../feedback/synthetic/city-planner/2026-11-22-undercity-improvement-layout.md) (city-planner), [look half](../../feedback/synthetic/tech-artist/2026-11-22-undercity-improvement-look.md) (tech-artist).

**References.** kr0's images are BigMediumSmall marketing renders (Cyberpunk and Chiba City packs) plus a concept painting. We take ideas only: no sign, building or logo is copied, no image model (Scenario, Gemini, Trellis) ever sees them (the packs say no AI use), and they stay out of the repo. Kowloon and favela ideas come from our canon `undercity-stacks-v1` / `undercity-market-v1` and [the metropolis research](../../research/2026-11-20-cyberpunk-metropolis-kit.md).

## The problem in one line

The Undercity reads as "a cyberpunk street", not "the Undercity": one flat box per lot (7 to 20 m, `RaidGen.cs` 205 to 231), nothing stacked, bridged or overhead, 2 to 4 signs a frame all at one height, empty street floors and roofs, no cables, light only from signs, a bare avenue kerb, and no skyline of its own.

## What we take, translated to cartoony cyberpunk

- **Base, middle, top** on every building (the packs' strongest idea), clutter snapped to the 4 m bay and 3 m floor grid so density reads as order.
- **Kowloon:** fused blocks, the roof as a second street, plank bridges, cable webs over alley canyons. **Favela:** houses terracing up a built mound, every roof a yard, a tank on each.
- **Signs as a family of shapes** (blade on an arm, pill, plate, wire letters, stacks) at three heights, with our own invented glyphs and pictograms.
- **The cartoon:** silhouette over surface (clutter ships as one-shape clusters), flat colour with at most two value bands (grime is a darker band, not a texture), lines from real geometry, fat bevels and thick frames, props at true human size. Neon stays the only saturated light; State palette on structure; crew pink and cyan only on tags and the shop-neon allowance.

## Phases

Every phase keeps: fight streets 20 m+, 12 m clear overhead (cables, laundry, signs, bridges only above 12 m), the connected walk and the two-abreast check, wave 1 on band-1 street cells, the Uplink area untouched, vault and relay marks placed first, colour roles, and the web budget (about 90 draw calls, 3 kit materials, signs in one atlas with one glow material). Goldens are re-cut once per phase on purpose.

| Phase | What you'll see | Why it's more fun | How it's made | Cost (estimates) |
| --- | --- | --- | --- | --- |
| **0. Measure and concept** | Three concept boards: an Undercity fight street at the game camera; a Kowloon stack plus favela terrace; a sign kit sheet (8 shapes, glyph script) | You mark the look before we build it | Art-director, from our own briefs and canon only; draw-call and triangle count of today's Undercity on the web build | About 15 drafts in the credit budget; one measuring session on kr0's PC |
| **1. Light and mood** | Warm light pouring out of open stalls and shop mouths, puddles tinted by the nearest sign, rain at Undercity night, warm fog under the decks, signs that hum, stutter and die | The street feels lived in and night reads as night | Shader and look values only, behind `look undercity on/off` for A/B | 0 to 2 draw calls, 0.1 to 0.3 ms; no concept needed |
| **2. Massing quick wins** (generator) | Tenements instead of crates (12 to 36 m, 2 or 3 stacked boxes); shacks and tanks on half the roofs; the district stepping down from a tall west edge to the deck; cables, laundry and sign arms over every alley at 12 to 20 m; per row one 8 m alley and one yard with a trash heap; crossings, mech-size kerb cover every 48 to 64 m and a State metro mouth | Alley canyons and flank routes big enemies can't follow; roofs at jet height; "go east" reads from the slope; kerb cover closes review item M3 | `RaidGen` (voxels stay the truth for collision, nav and breaking); overhead layer is view-only kit with no collision | Gen work + 9 EditMode checks (seeds 1 to 300); overhead kit a few draw calls |
| **3. Neon sign kit** | 8 sign shapes, an invented 24-glyph script and pictograms (wrench, bowl, chip, eye, cog), colour per shop kind (food amber, repair cyan and lime, bars violet and white, crew-friendly pink), 2 to 3 signs per 8 m of market frontage at three heights | Every street says whose street it is; one big sign per block as a landmark | Blender-scripted frames and arms, hand-drawn glyph atlas (2048), one glow material, merged per 64 m chunk | 4 to 6 draw calls |
| **4. Set dressing kit** | AC stacks, pipes and conduit, cable bundles, laundry, water tanks, dishes, antennas, roof shacks, market stalls with goods, tarps, trash bags, fire barrels, barriers, the metro entrance | Wall feet, roofs and stall rows stop being empty; the skyline gets a ragged silhouette | Blender-scripted kit on one Undercity trim atlas, one cluster per mesh; cables as curves baked per chunk, 0.15 m minimum gauge | 6 to 10 draw calls; risk: thin cables shimmer on web |
| **5. New building types** | Tenement with a shop base (corner variant, fire stairs); one fused "walled block" per district (60 to 90 m, a 20 m gate passage through it, a shack-field roof); a terrace mound against the west edge with zig-zag ramps; breakable plank bridges between roofs; stalls under the deck | A vertical arena and choke; a jet-jump playground overlooking wave 1; bridges you shoot down onto a wave | Blender-scripted base, middle, top grammar over voxel blocks (as TDD-D52 does for the Foundry kit) | 15 to 25 draw calls, 150k visible triangles target; risk: overhangs block the chase camera |
| **6. Landmarks** (1 or 2 per district) | Water tower plaza (shoot the 4 legs, it falls); neon gate arch over a street that falls as rubble; a megablock edge wall for the skyline; a market square; later a highway leg over the district | "The city is a weapon" taught in wave 1; a skyline you recognise | Gen plus kit; the highway leg needs its own network checks and budget line | Per landmark; highway leg later |

**Budget.** Phases 1 to 6 add about 25 to 43 draw calls against the 90 cap, so Phase 0 measures today's count first; if it is over about 50, we merge the old dressing per chunk before adding. Materials: Undercity trim, glow, and one reserved cut-out material for grilles and cages. Two 2048 atlases add about 4 to 6 MB to a web build at 189 of itch's 200 MB.

**Order I recommend.** 0 and 1 now (1 needs no concept and shows a big change cheaply), then 2, then 3 and 4 once you have marked the boards, then 5, then 6. Each phase is one crew slice with its own plan on `BOARD.md`; 2, 5 and 6 change the generator and take the full crew.

## Decided (kr0, 2026-11-22, project thread: "yes to all 7 but keep working in parallel"; relayed by the coordinator)

1. **Flat/cel for Undercity buildings** replaces ink hatching and grime on structure (the bible line goes through the art-director as a proposed edit for kr0's mark).
2. ~~Invented sign script~~ **Reversed (kr0, 2026-11-22, Review Desk mark FIX on ASSET-101: "This doesn't matter so much I rather have Chinese or English words."):** signs carry short real English and Chinese words by shop kind (no brands, no BigMediumSmall sign words, no State slogans on shop signs); ASSET-101 r2.
3. **Favela plaster colours** on the terrace mound only, kept under the neon.
4. **Rain at Undercity night by default**, reversing the 2026-11-14 "rain off by default" for the Undercity only.
5. **The slope:** the Undercity rises toward the map edge.
6. **Night Bazaar** stays a city-map stop only for now.
7. **Highway leg** later, with the neon district.
8. **Start:** kr0 marked the phase 0 boards keep (ASSET-100 canon); the visible pass (BOARD "Undercity visible pass: plan") builds now in parallel with the relays; generator changes land after the relays. `look undercity on|off` stays as a dev A/B switch; the new look is the default.

## Notes

- The `metr0niks-blender` skill does not exist yet; the kit follows `art/hardlight/kit/foundry/blender/` until it does.
- [The BMS packs note](../../research/2026-11-21-bigmediumsmall-packs.md) said there was no AI clause; the listing marks the packs "no AI use", so the note is corrected.
- Needs kr0's PC: draw calls, triangles and GPU ms of today's Undercity on the web build, and before/after captures per phase from the same camera.
