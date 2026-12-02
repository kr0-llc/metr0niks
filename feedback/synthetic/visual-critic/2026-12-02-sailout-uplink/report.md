# Visual critic: SailOut Uplink, end to end (2026-12-02)

Measured on 20 clean street poses (gamma-space brightness 0-255). Captures and probes sit beside this file.

| Measure | Lit (Play default) | Toon Neon dusk | Night neon | Golden hour | Overcast day | Current |
| --- | --- | --- | --- | --- | --- | --- |
| Mean brightness | 23 | 66 | 82 | 80 | 102 | 33 |
| Pixels under 20/255 | 58% | 14% | 8% | 8% | 12% | 47% |
| Lower half (street) mean | 19 | 74 | 109 | 96 | 120 | 33 |

Why dark, by measured effect: (1) Play starts lit (`SoLook.Toon = 0`, `SoSceneBuilder.cs:57`), no sun, weak night ambient; (2) light falls off west to east: slums 77 lights at mean 51, avenue 33 at 43, megablock row 197 at 5, podium 4 lights total 8; (3) the toon outline inks ground 30-90 m away into a black horizon band (outline off: near-black 23% to 5%); (4) near-black floors: `SoCityFloor` (base 0.035, stays lit in toon), slums `Water 1`; (5) lit fog density 0.02 greys everything past 80 m.

Findings: B1 light (blocker), B2 city floor black past the kit ground edges, B3 `Water 1` flat mint with blobs in toon, B4 CYBERBR0 sign text shows through a block (text shader ignores depth, culls nothing), B5 link road north lane runs under the 2.0 m `BuildingPlatform00` slab (3.05 m headroom for a 4 m mech; south lane clear), B6 outline band, B7 placeholder beacons and lock cubes (a camera in the 2.3 m beam gets a full-screen wash), B8 primitive vault cameras. Unfinished: U1 empty seams (x 64-98 z 10; x 218-240 z 50), U2 empty climax (podium: 4 lights, bare plain), U3 edges stop dead, U4 three kits at three light levels, U5 unused packs (Neon props - Ads 0 of 1,093; Neon City builder 676 of 1,818; Essential Terrain 2 of 9; SciFi Prop Elements 4 of 8), U6 four identical vault doors.

Fixes that clear several: start in toon; one lighting pass per district; real materials for `SoCityFloor` and `Water 1`; outline fade or threshold; dress seams, podium and edges with Neon props - Ads and support beams.
