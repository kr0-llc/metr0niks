# Undercity look critique, 2026-11-23

kr0's ask: make the Undercity more cyberpunk; tour the whole zone and critique its look and cohesion; then split the work for a swarm of smaller agents.

Evidence: the tour on main (d531488a) in [undercity-tour-2026-11-23](../../art/hardlight/playtest/undercity-tour-2026-11-23/), with 70 captures, [tour-facts.md](../../art/hardlight/playtest/undercity-tour-2026-11-23/tour-facts.md) and [collision.md](../../art/hardlight/playtest/undercity-tour-2026-11-23/collision.md). Start with the [tour contact sheet](../../art/hardlight/playtest/undercity-tour-2026-11-23/contact-A-tour.jpg).

## 1. Verdict

The layout works. The map is big, the streets mix wide and narrow, the roof routes play, and the kit buildings look good up close.
It does not read as cyberpunk yet. It reads as a clean toy town at noon.
Light is the biggest gap: a cream noon sun, flat ambient and no haze. Night is only a dusk tint.
The slum is too sparse and repetitive. It is separate shop boxes on bare asphalt, and 1 in 4 is the same ramen shop.
The State is almost absent (8 cameras, all on vaults), and the edges show a bare grey plane under a floating sky band.

| Heading | Score (1 to 5) |
| --- | --- |
| Structures connect, nothing hangs in the air | 3 |
| Lighting and ambience | 1 |
| Textures and shading | 2 |
| Collision vs mesh | 4 |
| Building variety | 2 |
| Slums read as favela or cyberpunk | 2 |
| Oppressive State architecture and surveillance | 1 |
| Look at distance | 1 |
| Overall cohesion | 2 |

## 2. Findings

### Structures connect, nothing hangs (3)
Now: every kit building sits on its voxels, and the gateway skywalks and deck piers meet their supports ([D4](../../art/hardlight/playtest/undercity-tour-2026-11-23/D4-pier-foot-deck-edge.jpg), [D5](../../art/hardlight/playtest/undercity-tour-2026-11-23/D5-gateway-skywalk-joint.jpg)). 667 of 8,535 dressing objects float more than 0.35 m off anything solid. Most are neon strokes on the kit mesh, which is fine.
Worst:
- Roof props and neon on the avenue kerb strip (x 283 to 306) stand on a drawn roof 3 to 6 m above the collision. See [F4](../../art/hardlight/playtest/undercity-tour-2026-11-23/F4-roofprops-293-116.jpg) and [F5](../../art/hardlight/playtest/undercity-tour-2026-11-23/F5-roofprops-294-446.jpg).
- 3 podium roof crown strips float 13 to 18 m up, at (619, 64, 470), (684, 36, 470) and (707, 51, 44).
- 2 skybridge ends hang in air (near (445, 16, 132) and (83, 16, 180)). Roof decals float, the worst at (35.8, 29, 140) and 28 m up. 14 lamp heads on rooftop boards have nothing under them.
- Dark panels hang at roof height in [D8](../../art/hardlight/playtest/undercity-tour-2026-11-23/D8-slum-shack-cluster.jpg) and are not identified yet.

Fix: every prop snaps to the solid top under it or is removed, and a float lint fails the build.

### Lighting and ambience (1)
Now: one cream key light at 1.2 with soft shadows to 50 m and flat bluish ambient. There are no lights by day. Fog only starts at 160 m.
Worst:
- Day reads as noon in a clean town ([05](../../art/hardlight/playtest/undercity-tour-2026-11-23/05-market-square.jpg), [C2](../../art/hardlight/playtest/undercity-tour-2026-11-23/C2-high-se.jpg)).
- Night with rain is mid grey violet, with no dark and no neon pools on wet ground ([B-05](../../art/hardlight/playtest/undercity-tour-2026-11-23/B-05-market-square.jpg), [B-17](../../art/hardlight/playtest/undercity-tour-2026-11-23/B-17-overpass-deck.jpg)).
- No haze inside the play space, so there is no depth layering.

Fix: the Undercity plays at night in rain. That means dark ambient, a sodium orange key with a cool teal fill, low height fog, bloom only on emissives, and neon and screen light pooling on wet streets.

### Textures and shading (2)
Now: all 125 kit buildings are flat vertex colour with no textures. Street props are textured, so they look richer than the buildings behind them.
Worst:
- The kit greens, teals and creams look like toys in daylight ([C1](../../art/hardlight/playtest/undercity-tour-2026-11-23/C1-high-sw.jpg), [12](../../art/hardlight/playtest/undercity-tour-2026-11-23/12-roof-route-3-roof.jpg)).
- No grime, no rain streaks, no lit window slots, no light strips.
- The podium is a flat cream slab ([24](../../art/hardlight/playtest/undercity-tour-2026-11-23/24-uplink-terminal.jpg)).

Fix: keep the flat look, and add in the shader a palette remap, grime darker at the base, streaks under ledges, light panel noise, and lit window slots and light strips.

### Collision vs mesh (4)
Now: mesh and voxel bounds agree within 0.5 m, and only 0 to 4 % of any mesh sticks out of its voxels.
Worst, solid where the mesh is open (a mech hits air):
- silo cluster 42 %
- bridged alley block 27 % (its passage is solid)
- walled block 21 %
- hero stack 19 %
- ramen shop 18 % (23 copies)

PodTower A and C roofs are too small for a mech ([E-14 blend](../../art/hardlight/playtest/undercity-tour-2026-11-23/E-14-walled-gate-street-blend.jpg) shows the fit).
Fix: re-bake so passages wider than 6 m and taller than 10 m stay open, and add flat roof caps where a roof is too small.

### Building variety (2)
Now: 125 buildings from 23 pieces. 8 Tokyo shop pieces make 70 % of them, and the ramen shop is 23 copies.
Worst:
- The same 200 % shop box on every slum street ([02](../../art/hardlight/playtest/undercity-tour-2026-11-23/02-low-slum-street.jpg), [06](../../art/hardlight/playtest/undercity-tour-2026-11-23/06-slum-plaza.jpg)).
- Silhouettes repeat from above ([C1](../../art/hardlight/playtest/undercity-tour-2026-11-23/C1-high-sw.jpg)).

Fix: stack 2 or 3 whole kit buildings into taller composites, mirror and rotate pieces, recolour per building, and cap any one piece at 8 %.

### Slums read as favela or cyberpunk (2)
Now: wide clean asphalt between separate boxes. The whole district has 2 laundry lines and 6 roof shacks.
Worst:
- No overhead layer: no cables, laundry or tarps across lanes ([03](../../art/hardlight/playtest/undercity-tour-2026-11-23/03-narrow-lane.jpg), [D8](../../art/hardlight/playtest/undercity-tour-2026-11-23/D8-slum-shack-cluster.jpg)).
- Roofs are bare flat decks ([08](../../art/hardlight/playtest/undercity-tour-2026-11-23/08-roof-route-1-roof.jpg)).
- Signs sit flat on walls, not stacked out over the street.

Fix: cable webs and laundry over lanes, tarps over plazas, shacks, tanks, antennas and dishes on most slum roofs, blade signs stacked 2 to 4 high, and kerb clutter that keeps the lanes clear.

### Oppressive State architecture and surveillance (1)
Now: 8 surveillance cameras, all on vaults. There are posters and boards, but no State buildings with weight.
Worst:
- The State annex wears the Krew's pink and cyan ([22](../../art/hardlight/playtest/undercity-tour-2026-11-23/22-state-annex-vault.jpg), [D7](../../art/hardlight/playtest/undercity-tour-2026-11-23/D7-state-annex-cameras.jpg)).
- The podium is a cream slab with small separate buildings ([D7b](../../art/hardlight/playtest/undercity-tour-2026-11-23/D7b-state-podium.jpg), [C2](../../art/hardlight/playtest/undercity-tour-2026-11-23/C2-high-se.jpg)).
- No cameras at crossings, on the overpass or on rooftops.

Fix: a dark brutalist State fortress at the podium with plinth legs, gunmetal and concrete, and thin red light slots. Add camera masts at crossings and on the overpass with sight cones (dressing only), rooftop drone docks and State screens on megablocks.

### Look at distance (1)
Now: 29 skyline towers stand alone on a bare grey plane. The painted skyline band floats above the horizon with a gap under it.
Worst:
- The bare plane and lone towers past every edge ([27](../../art/hardlight/playtest/undercity-tour-2026-11-23/27-edge-west.jpg), [C3](../../art/hardlight/playtest/undercity-tour-2026-11-23/C3-high-ne.jpg)).
- The floating sky band ([C2](../../art/hardlight/playtest/undercity-tour-2026-11-23/C2-high-se.jpg)).
- No haze layers, so the city has no depth.

Fix: a dense view-only city ring beyond the edges, haze that swallows it in layers, the sky band lowered to the horizon, a few huge lit monoliths, and elevated highways running off into the distance.

### Overall cohesion (2)
The parts do not share one mood. The slum is cheerful, the podium is a clean plaza, and the edges are empty. One night palette, one haze and one State presence would tie them together.

## 3. Target look (words only)

kr0's four references are inspiration only. They are not in the repo, and nothing is generated from them.
- A teal, foggy megacity of huge monoliths with thin light strips and small logos, with elevated highways stacked overhead.
- A sodium orange night waterfront: brutalist towers on splayed plinth legs, warm lit slots in dark mass, heavy haze.
- A dense stacked tenement cluster: balconies, pipes, AC units, water tanks, antennas and signs, every building a different height.
- A circular terraced plaza with a giant hologram and tall vertical ad screens.

Rules that stay:
- Palette: red, gunmetal, white, grey and sodium orange. Pink and cyan belong to the Krew, never the State.
- The flat default shader stays.
- Roofs stay a play layer, and the mix of narrow and wide streets stays.

## 4. Work streams

These are for smaller-model agents. No two streams share a file. Each works in its own worktree and pushes on its own once it compiles and `npm test` passes. Each re-shoots its stations into `art/hardlight/playtest/undercity-look-<stream>/` with the same camera as the tour.

Only **S6 Map edits** touches `undercity.json` and `tools/maps/undercity_compose.py`. Other streams send it map requests through BOARD.md. S6 runs after S2 lands. Streams that change the sim (S2, S6) bump the protocol one at a time.

| # | Stream | Goal | Claims (files) | Must not touch | Accept | Size | Blender |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S1 | Grounding | Nothing floats | `Runtime/Dressing/HlDressing*.cs`, `Billboards*.cs`, `StreetProps.cs`, a new `Tests/HardlightFloatLintTests.cs` | Kit view, map, shaders | Float lint over 0.35 m is green; F4, F5 and D8 re-shot clean | M | No |
| S2 | Collision truth | Voxels follow the open parts of the mesh | `art/hardlight/kit/kitbash/blender/shape_bake.py`, `Gen/Kit/UcKitShapes.g.cs`, shape-report | Map, view | collision.md re-run: no piece over 10 % solid-in-air; every roof holds a mech; E-14 re-shot | M | Yes |
| S3 | Lighting and night | Real night in rain: sodium key, teal fill, dark ambient, neon and screen pools, wet streets; Undercity defaults to night with rain; sky band lowered | `Runtime/Feel/HlLook.cs`, `HlWeather.cs`, `Runtime/Dressing/LookProfile.cs`, the post volume profile | Fog files, shaders, `HlInk.hlsl` (S5 and S9 may need it: ask on BOARD) | B-01, B-05, B-17, B-24 and C2 re-shot dark with light pools; frame cost noted | M | No |
| S4 | Haze and distance | Layered height fog, a dense view-only city ring past the edges, no bare plane, lit monoliths, distant elevated highways | `Runtime/Feel/HlLookFog*.cs`, a new `Runtime/Dressing/Undercity/UndercitySkyline.cs` (skyline moved out of UndercityKitView) | HlLook.cs, map | C1 to C4 and 27 to 30 re-shot: no bare plane, no gap under the sky | M | Optional |
| S5 | Kit shading | Palette remap, grime gradient, streaks, light panel noise, lit window slots and light strips | `Ink/Shaders/InkLit.shader` (Hardlight/Kit/InkLit), `Ink/Shaders/InkNoise.hlsl`, the kit material | Other shaders, view code | D1, D2, C1 and 12 re-shot; no new textures | M | No |
| S6 | Map edits (one owner) | Slum variety and density: stacked composite buildings, mirror and rotate, recolour, 8 % cap per piece, more alleys between stacks | `Resources/Maps/undercity.json`, `tools/maps/undercity_compose.py`, `Gen/Maps/KitStamp.cs` (stacking) | View, shaders | Variety histogram has no piece over 8 %; map tests green; 02, 06 and C1 re-shot | M (sim, protocol bump) | No |
| S7 | Favela layers | Cables, laundry and tarps over lanes and plazas; roof shacks, tanks, antennas and dishes; stacked blade signs; kerb clutter | `Runtime/Dressing/Undercity/UndercityDressing.cs`, `UndercityPlan.Street.cs`, `UndercityPlan.Roofs.cs` | HlDressing (S1), map | 03, 06, 08 and D8 re-shot dense | L | Optional, for kit cable and tarp pieces |
| S8 | State and surveillance | Brutalist State fortress at the podium and annex in State colours (gunmetal, concrete, red slots, plinth legs); camera masts at crossings and on the overpass with sight cones; drone docks; State screens on megablocks; all dressing only | A new `Runtime/Dressing/Undercity/UndercityState.cs`, new State kit pieces in `Art/Kitbash/state/` | Sim, map, other dressing files | 22, 23, D7, D7b and C2 re-shot; camera count in the facts file | L | Yes |
| S9 | Signs and landmark | One giant hologram over the Uplink plaza, seen from every street; tall vertical ad screens; a small screen cluster at the market; lore-safe text via the lore-writer | A new `Runtime/Dressing/Undercity/UndercityLandmark.cs`, `UndercityPlan.Signs.cs`, sign words, a hologram shader in `Shaders/Holo/` | Kit shader, map | 01, 05, 14 and C1 re-shot with the landmark visible | M | No |

**Order:**
- S1, S3, S4, S5, S7, S8 and S9 can start at once.
- S2, then S6, run in sequence because both change the sim.
- One re-tour at the end with the same stations and facts files.

**Needs kr0 first:** anything that makes cameras, sight cones or scan lights affect play is a rule change. Night as the Undercity default is a look choice; I recommend yes (question 1).

**Open gaps:**
- GPU frame times need the profiler on kr0's PC.
- Skybridge end close-ups did not frame them.
- D7 does not show the annex cameras.
- Bloom and colour-grade values were not read (the profile is built at runtime).

## 5. Questions for kr0

1. **Should the Undercity always play at night in rain?** Recommended: yes, with day kept as a dev switch. **kr0 2026-11-23: yes.**
2. **Should State cameras stay dressing only, or spot you?** Recommended: dressing only for now. **kr0 2026-11-23: yes.**
3. **Can S8 kitbash new State buildings in Blender from your kit's pack_01 and pack_08 pieces?** Recommended: yes, with drafts on the Review Desk before they are canon. **kr0 2026-11-23: yes.**
4. **Should one giant hologram over the Uplink be the district landmark?** Recommended: yes, a State propaganda figure, with the text from the lore-writer. **kr0 2026-11-23: yes.**
5. **Run all 9 streams at once on smaller models?** Recommended: yes, with S2 then S6 in sequence and one re-tour at the end. **kr0 2026-11-23: yes.**
