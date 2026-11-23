# BigMediumSmall packs: Cyberpunk, Chiba City, Industrial Zone (2026-11-21)

kr0 asked to review buying three BigMediumSmall (BMS) "Artist Series" collections. Read from bigmediumsmall.com product pages and its EULA on 2026-11-21; the Gumroad checkout pages were not opened.

| Pack | Price | What is in it | Formats |
| --- | --- | --- | --- |
| [Cyberpunk](https://www.bigmediumsmall.com/cyberpunk) | $250, $175 with sale code `paranormal` (30% off, limited time) | 200+ items: 2 hero and 2 mega buildings, 37 modular kit pieces, 8 background buildings, 24 highway modules, 67 neon signs, 24 street props, 13 street lights, a hero car, 12 background cars, 43 posed people (no rig) | Blender 3.6+, FBX, C4D Octane, Unreal 5.5+ |
| [Chiba City](https://www.bigmediumsmall.com/chibacity) | $250 (same code) | 450+ items: 8 hero building assemblies, 8 city blocks, 9 background buildings, 200+ set dressing, roads, 5 carts, 3 rigged hero people, 130 posed people (80k to 150k tris each) | Blender 3.6+, OBJ, FBX, Unreal; USD and Houdini only in the bundle |
| [Industrial Zone](https://www.bigmediumsmall.com/industrialzone) | $250 (same code) | 150+ items: 10 hero buildings (refinery look), 75+ modular building parts, 10 ground pieces, 33 set dressing, 6 cable runs, forklift, 2 rigged people, UE5 demo scene | Blender 3.0+, OBJ, FBX, Unreal; Houdini only in the bundle |

**License** ([EULA](https://www.bigmediumsmall.com/license-agreement)): commercial game use allowed; Individual tier for one person; no reselling or redistributing the models as models. The EULA page has no AI clause, but the listings mark the packs "no AI use" (correction 2026-11-22): never run their renders or models through Scenario, Gemini, Trellis or any image model. **No Unity support is stated** anywhere: FBX in, but every material is rebuilt by hand.

## Fit with Hardlight

- **Look:** all three are photoreal, 4K PBR and grime-textured. Hardlight draws everything through the ink shader (`HlInkLit`, flat ink and wash), so the textures, which are most of what the price buys, get thrown away. What survives is the geometry and the silhouettes.
- **Budget:** the web floor is 30 fps on an integrated-GPU browser (TDD-D52), and itch caps one web file at 200 MB; our WebGL data file is already 189 MB. Hero buildings and 60k to 150k-triangle people do not fit without decimation and a texture strip. The desktop build is 679 MB, over its old 600 MB budget.
- **What we already have:** the Foundry kit is a Blender-scripted kit plus the Quaternius Downtown City MegaKit (CC0, downloaded); Neon City (Anras, $19.99, Unity 6 URP) is on the shortlist for neon streets.

## Recommendation

1. **Don't buy all three** ($525 on sale, $750 list): two of them duplicate what the kit and Neon City cover.
2. **If you buy one, Industrial Zone** ($175 with the code): the refinery hero buildings match the Foundry Belt, and they could stand in for the four Scenario landmarks (ladle gantry, smelter stack, cooling tower, conveyor bridge, up to 270 credits) as Blender kitbash sources, decimated and re-shaded in ink.
3. **Cyberpunk later, for a neon district** (ops 3 to 6): its highway modules and 67 signs are the useful bits; buy when that district is planned, not now.
4. **Skip Chiba City:** a Japanese street with mostly posed realistic people, the weakest fit and the heaviest.

Test anything bought in a lab copy first (as with the mech packs): one hero building through the ink shader, triangles and memory measured against the web floor.
