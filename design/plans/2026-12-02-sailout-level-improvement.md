# SailOut Uplink: level improvement plan (2026-12-02)

kr0's ask: build the level out so it feels cohesive and complete from one end to the other, use all the Neon bundle, fix the dark toon default, keep the very colourful looks as profiles. Plan first; kr0 reviews, then it splits into small tasks for smaller agents. The mannequin start is parked (`SoPilotIntro.Parked`).

Sources: `feedback/synthetic/visual-critic/2026-12-02-sailout-uplink/report.md` (+ captures), `design/plans/2026-12-02-sailout-level-cohesion.md` (city-planner: the 11-beat route, districts, gap-to-prefab table, lighting map, tasks C-0..C-13), `feedback/synthetic/tech-artist/2026-12-02-sailout-look-and-assets.md` (asset inventory, look audit).

## Where it stands
- Already fixed today: a `//` comment swallowed `SecondBandSize 0.55` and `LightContribution 0.6` in every named look (flat dark second band). Fix in `SoLookPresets.cs`.
- Measured: the street averages 23/255 in lit (Play default) and 66 in toon Neon dusk; the megablock row has about a tenth of the slums' light and the podium 4 lights; the toon outline draws a black band at the horizon; two floors are near black.
- Layout: the proved route runs 200 m along a bare north band; the seams between districts are empty lots; the podium floats; the overpass is grey boxes; traffic lanes stop at walls; nothing marks district changes or the goal on the skyline.
- Assets: 682 Neon pack prefabs used. Unused: 16 of 19 deco lights, 21 of 32 sidewalk pieces, all graffiti, zipper rail, most pipes and beams, the whole Neon props - Ads pack (1,093), most Neon Buildings Decorative, ETP clouds. Underground stays out (kr0 2026-11-30).

## Phase A: light and look (small, parallel, no layout change)
| Id | Task | Done when |
| --- | --- | --- |
| A-1 | Fix the swallowed preset values; add an EditMode test that every named look has SecondBandSize below 0.7 | Done in code, test open |
| A-2 | Brighter default: add "Neon night" (sun pitch 48, cool ambient, soft blue-grey fog, outline fade 25-140 m, saturation +6, LightFalloff 0.35) as the default; keep Neon dusk, Night neon, Golden hour, Overcast day and Current as selectable profiles | Mean street brightness in toon at least 85 over the 20 critic poses; the other looks unchanged |
| A-3 | Start Uplink in toon (`SoLook.Toon` default) and give lit a sun and ambient 2x so L is a fair comparison | Play starts toon; lit mean at least 45 |
| A-4 | Outline: fade to 0 by 50 m or raise the depth threshold | No black horizon band at the critic's r20 and r09 |
| A-5 | `SoCityFloor` and `Water 1`: kit ground material or toon-tagged lift to about 0.15; asphalt on the slums' walkable water | No black strips at the critic's e01..e06 or flat mint at b03 |
| A-6 | Sign text with a depth-tested, back-culled shader (CYBERBR0) | Sign hidden behind the block at r01 |
| A-7 | Link road north lane under the platform slab: move lanes to z at most 8 or trim the slab | 4 m mech passes x 98-106 on both lanes |

## Phase B: route and layout (the city-planner's tasks, in this order)
C-0 spine and route proof; C-1 `SoCohesionCheck` baseline; then in parallel C-2 north street frontage, C-3 slum gate and transit hub, C-4 corporate gate, C-5 State forecourt, C-6 overpass dress, C-7 podium base and vault annex, C-8 ground detail, C-10 traffic lane ends, C-11 skyline anchors, C-13 haze band; C-9 light pass after the dressing (megablock and podium lights up about 8x, lamps on seams and podium, under 150 lights in view, 15 ms render budget); C-12 ad families waits for kr0's call on ads placed by code. Full detail, files and "done when" are in the cohesion plan. Each task is its own `Editor/Dress/` file with one call line in `M5()` before `Slim()`.

## Phase C: finish and prove
B7/B8 placeholders (beacons, lock cubes, vault cameras) to kit pieces; vary the four vault doors (U6); rerun `SoCohesionCheck`, the scripted Uplink run, and a visual-critic sweep; kr0 plays.

## Order and cost
A-1..A-7 first (an afternoon; Editor use is short). Then C-0, C-1, then Phase B in parallel waves of at most 3 agents sharing the one SailOut Editor under the flock. Total about 20 small Sonnet tasks. No Hardlight files; nothing here needs more than the one Editor.

## Calls for kr0
1. Make "Neon night" the default look (keeps all five existing looks as profiles)?
2. Place ads by code to use all 35 Neon props - Ads folders (the rebuild plan says no ad is placed by code)?
3. A closed metro entrance at street level (stairs shut, nothing underground) as dressing?
4. Place names: the proposed district and gate names are in `design/proposals.md` (not lore); "Podium" stays a layout word only.
