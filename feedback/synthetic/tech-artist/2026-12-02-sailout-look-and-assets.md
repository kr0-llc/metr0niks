# SailOut: Neon bundle usage and look audit (review, read-only, file-based)

Date 2026-12-02. Mode: review. No Unity Editor, no captures: every claim below comes from files and the Flat Kit shader source. Items marked (inferred) are not yet seen on screen and need one capture from kr0's PC or the other agent's capture run.

kr0's ask: the level and shader look dark; keep the super colourful profiles as profiles; use all the Neon City bundle assets.

## 1. Neon bundle inventory and use

### How usage was measured

The Uplink run (`Scenes/SailOutUplink.unity`) is a copy of `SailOutLab.unity` plus the rebuilt level `Levels/UndercityRebuild.unity`. That level is built from section prefabs (`Levels/Sections/M1..M4*.prefab`) lifted from the Neon City demo scenes (`SoRebuild.cs`), so the pack prefabs reach the game as nested prefab instances. I mapped every `_DLNK` prefab GUID (from the `.meta` files) and counted references in the Uplink scene, the rebuild scene and the section prefabs: 682 distinct pack prefabs referenced. Caveat: anything unpacked at build time has no GUID and shows as "unused" here. The generated "Neon Undercity" level (`SoUndercity.cs`, `NeonUndercity.unity`) is not part of the Uplink run, so what only it places counts as unused for Uplink.

### Inventory (prefab counts) and use in the Uplink run

| Kind | Folder | Prefabs | Used in Uplink |
| --- | --- | --- | --- |
| Terrain and ground pieces | Neon City 0_Basic Streets Build (Streets 39, Walls 34, High City Streets 127) | 200 | 51 |
| Building shells and interiors | 0_Basic Building Elements (114), Building Interior Floors 94 / Walls 128 | 336 | 169 |
| Buildings, premade | 1_Premade Essential Decorative 73, Neon Buildings Decorative 178 / Realistic 131 / Streets 14, High City (Buildings 1, Decorative 37, Platform Floating 32 / High 26 / Street 97) | 589 | 217 |
| Underground | 1_Premade Underground (Corridor, CorridorLow, Entrance, Halls, Inverted Building, Stairs, Subway Hall, Subway Tunnels) 96, plus 2_Deco Underground (Metro Parts 17, Metro Vehicles 4, Railway 6, Signs 34) 61 | 157 | 0 (kr0 2026-11-30: no underground) |
| Building deco | 2_Deco Building Deco (Balcony, Bridges, CapGrille, CoolingBox, Doors, Elevator, Fence 37, Furniture 39, Items 26, Misc, Pipes 29, Roof Deco, Stairs 25, Sunshade, Tech) | 228 | 78 |
| Lights and lamps | 2_Deco Lighting 21 top level + Lighting/Deco 19 | 40 | 11 |
| Street props | 2_Deco Street Deco: Street Furniture 20, Road Signs 12, Road Marks 19, Cable 27, Sidewalk 32, Street Elements 6, Beams 11, Sculptures 2, Railway 6, Zipper Rail 5 | 140 | 85 |
| Vehicles | Street Deco Cars 28 (Metro Vehicles above) | 28 | 16 |
| Signs and ads (Neon City) | Street Ads 52 (SignLetters, WallLights, Hologram) | 52 | 46 |
| Decals | Street Deco Graffiti 39 (planes), Road Marks (above) | 39 | 0 graffiti |
| Active props | 3_Active Doors 7, Elevator 8, Tech 1 | 16 | 5 |
| Ads pack (Neon props - Ads) | Screens (Vertical, Wide, Square, Curved, Corner, Wide Ultra, Holo variants), Holo Flat/Round/Relief, Neon Basic/Signs/Pannels/Pieces, Moving Screens, Support Beams | 1093 | 0 prefabs |
| SciFi Prop Elements | Luminary Props 4, Luminary Lighting 4 | 8 | 4 (Lighting set) |
| Essential Terrain Pack | Terrain Big 1, Trees 2, Plants 4, Grass 1, Clouds FX 1 | 9 | 2 (Cypress00, ETP_Grass00_LOD) |
| _DLNK Source | chars, TD test | 2 | 0 |

Foliage is thin: the demo vegetation groups were clipped in `SoRebuild.Section` (`DECO_Vegetation` is in the clip list), so trees and plants appear only where the demo kept them. Particle or VFX prefabs: the pack has only the Clouds FX (CloudSystem00, unused) and the neon "Moving Screens" (unused). The Ads look in game comes from the custom krew screens (`SoUplinkScene` loads `Ads/Materials/ASSET-107 krew*`) and the lifted Neon City street ads, not from the Ads pack's own prefabs.

### Unused, ranked by what it buys

1. **Light sources (largest gap).** Unused: Lighting_Deco002_lgt, 002_lgt_00, 003/003b/003c, 004, 005, 006, 007/007b/007c, 00e_lgt2, 00e_lgt3, StreetFocus00b; in Lighting/Deco 16 of 19 unused (StreetFocusLarge00/00b/00c beams, ChineseLamp00/00b, Deco00/00b/00f/00g, Deco001/002/002b/003/004, Deco006_DECO, Deco007_DECO). SciFi Prop Elements Luminary000/003/004/005 Variant: only the Lighting set is used, the Props set (4) is not. Used lamps are a handful of types (Deco001_lgt 941 refs, 002c_lgt 1164, 002d_lgt 827, 00e_lgt 852, StreetFocus00 379), so every street looks the same.
2. **Street-level ground dressing.** Unused: Sidewalk 21 of 32 (all 7 CityTerrain_Sidewalk pieces and corners, all 3 GardenPit planters, every Curb, CurbLow and CurbCorner), Graffiti 39 of 39, Zipper Rail 5 of 5, Street Elements 3 of 6 (ElevatorCap), Beams 8 of 11 (MetalBeam001/002/003, BeamColumn00/01/02, BeamPillar00, BeamStructure02), Road Marks 2 of 19, Cars 12 of 28, Pipes 27 of 29, Tech 13 of 13, Misc 6, Fence 21 of 37, Furniture 28 of 39, Items 17 of 26. Curbs and garden pits are the cheapest way to break up flat asphalt; graffiti planes are the cheapest way to add colour to walls without more rainbow light.
3. **Active props**: GateLarge00, ThinDoor 00, all Elevator systems but one, ElevatorTriggerButton00, TicketPickMachine00 unused.
4. **Ads pack (1093 prefabs, all unused as prefabs).** Neon Signs 20, Neon Basic 32, Neon Pannels 17, Neon Pieces 10, Support Beam Structure/Pieces/Basic 37, Screen Sctructures 11. The signs are the pack's best answer to a coloured but not saturated look: single-colour neon on dark walls.
5. **Terrain pack**: Cypress/Plants/Palm plants, BigTerrain02_002, CloudSystem00 unused; wrong mood for the undercity except the clouds and a few palms on High Town roofs.
6. **Buildings**: Neon Buildings Decorative 136 of 178 unused, High City Platform High 26 of 26 and Platform Floating 31 of 32 unused. These are the pieces that give the skyline depth; they are not street-level.

The generated Neon Undercity builder (`SoUndercity.cs`) is the only code that places by name: Lighting_Deco002c_lgt, StreetFocusLarge00/00b/00c (via `Deco + "Lighting/Deco/"`), Cars, the Holo Round Wide Extra and Holo Relief ads, Premade buildings and High City bridge pieces. Its StreetFocusLarge beams and Holo ads are therefore Undercity-only and absent from the rebuild.

### Lights: how street lamps light the scene (relevant to "dark")

- The demos' bakes do not load in Unity 6 (comment at `SoRebuild.cs:58`), so the M1 sections are lit in real time. Lamp prefabs carry a Light (point, intensity 50, range 20 or 7, `m_Lightmapping: 1` Mixed), so lamps do light in real time, but they are nested prefab instances. The sections hold only about 30 top-level `Light:` components (M1 HighTown 2, LowTown 3, Megablock 24; Avenue and Podium 0 at top level; counts exclude nested lamp lights).
- The only lights SailOut adds itself are a pink sign light (range 16, intensity 6, `SoRebuild.cs:1152`) and one point (intensity 6) in the rebuild scene. Renderer is Forward+ (`SailOut-Renderer.asset` `m_RenderingMode: 2`, additional lights per pixel), so the light count is affordable.
- The Uplink scene has no sun: `m_Sun: 0` and zero Lights. `SoLookWorld.Sun()` finds any directional or makes a hidden `SoSun`; only with TimeOfDay on. With TimeOfDay off (Current look) the scene's own ambient is used: sky (0.21, 0.23, 0.26), equator (0.11, 0.13, 0.13), ground (0.05, 0.04, 0.04), which is very dark.

## 2. Look audit

### Profile table

The five looks are `SoLookPresets.Fill` code (factory values); only Current has a saved JSON. All TimeOfDay looks set outline fade 15 to 90 m, Mobs and Player to OwnToon with red and cyan rims. Fields below are as `Fill` writes them (after my bug note under C1).

| Value | Current | Night neon | Neon dusk (default) | Golden hour | Overcast day |
| --- | --- | --- | --- | --- | --- |
| TimeOfDay | off (scene light) | on | on | on | on |
| Sun colour, intensity, pitch/yaw | n/a | (0.6,0.7,1.2), 1.0, 52/150 | (1.3,0.7,0.55), 1.0, 20/205 | (1.3,0.78,0.45), 1.3, 24/140 | (1.05,1,0.92), 1.1, 55/40 |
| Ambient sky / equator / ground, x intensity | scene: (0.21,0.23,0.26)/(0.11,0.13,0.13)/(0.05,0.04,0.04) x1 | (0.38,0.4,0.72)/(0.3,0.28,0.52)/(0.16,0.12,0.26) x1.2 | (0.55,0.46,0.66)/(0.46,0.36,0.5)/(0.24,0.18,0.26) x0.85 | (0.62,0.52,0.58)/(0.5,0.38,0.38)/(0.28,0.2,0.2) x1.05 | (0.72,0.8,0.92)/(0.56,0.6,0.68)/(0.32,0.32,0.36) x1.0 |
| Sky top / horizon | scene skybox | (0.04,0.03,0.16)/(0.3,0.12,0.46) | (0.1,0.07,0.34)/(1,0.46,0.52) | (0.36,0.5,0.86)/(1,0.72,0.42) | (0.42,0.64,0.95)/(0.86,0.93,1) |
| Fog near / mid / far (rgb, alpha) | (0.05,0.03,0.12,0)/(0.16,0.05,0.26,0.45)/(0.2,0.06,0.26,0.5) | (0.12,0.08,0.24,0)/(0.3,0.2,0.55,0.4)/(0.45,0.26,0.72,0.65) | (0.3,0.16,0.42,0)/(0.55,0.32,0.55,0.35)/(0.95,0.5,0.6,0.6) | (0.7,0.5,0.4,0)/(0.92,0.62,0.46,0.35)/(1,0.74,0.5,0.6) | (0.7,0.78,0.9,0)/(0.76,0.84,0.96,0.35)/(0.84,0.9,1,0.6) |
| Fog start / end, ground mist | 25 / 420, mist alpha 0.4 x0.35 | 30 / 420, 0.4 x0.3 | 30 / 420, 0.4 x0.25 | 35 / 450, 0.35 x0.2 | 40 / 480, 0.3 x0.15 |
| Outline | colour (0.02,0.01,0.05), 1 px, depth 0.02, fade OFF | fade 15 to 90, depth 0.04 | same | same | 2 px, normals 0.2, fade 15 to 90 |
| ShadowDarken / tint / amount | 0.5 / (0.07,0.05,0.16) / 0.45 | 0.68 / (0.1,0.07,0.24) / 0.4 | 0.7 / (0.32,0.2,0.42) / 0.3 | 0.64 / (0.3,0.14,0.32) / 0.45 | 0.66 / (0.25,0.26,0.5) / 0.45 |
| Second band colour, size | (0.03,0.02,0.08), 0.8 | (0.2,0.17,0.4), 0.8 (see C1) | (0.3,0.2,0.42), 0.8 | (0.34,0.2,0.3), 0.8 | (0.4,0.42,0.6), 0.8 |
| LightContribution / LightFalloff | 1 / 0.15 | 1 / 0.15 | 1 / 0.15 | 1 / 0.15 | 0.3 / 0.15 |
| Post exposure / saturation / contrast | 0.5 / +10 / 0 (volume values) | 0.95 / +18 / +4 | 0.7 / +16 / +6 | 0.4 / +14 / +6 | 0.1 / +20 / +8 |
| Bloom threshold / intensity | 1.1 / 1.6 | 0.9 / 2.0 | 1.0 / 1.5 | 1.3 / 1.0 | 1.6 / 0.8 |
| GlowBoost | 2.5 | 2.5 | 2.5 | 2.0 | 1.6 |
| TextureImpact | 1.0 | 0.75 | 0.7 | 0.65 | 0.6 |

Not in the table, same for all post: `SailOut-Post.asset` (the Uplink scene's Volume) has ACES tonemapping (mode 2), vignette 0.25, bloom 2.47 / 3.27 for the lit look; `SoLook.ToonBloom` overrides bloom and `SoLookWorld.Post` overrides exposure, saturation and contrast on the volume's runtime copy only in the toon look. `SailOut-UndercityPost.asset` (exposure 0.9, contrast 8, bloom 0.8 / 2.2) is used by the generated Undercity.

State of the assets as committed: `SoToonProfile.asset` holds Night neon's values in its tuning fields (exposure 0.95, sat +18) but `ActiveLook: 2` (Neon dusk), whose saved copy is empty, so every Play start calls `ResetToDefault` and runs the Neon dusk `Fill`; unless PlayerPrefs `SailOut.Look` holds another title. `SoToon-Fog.asset` (modified in the working tree) was just changed from the Neon dusk gradient (pink far fog) to Night neon's purple fog, then `Passes()` rewrites it on Play anyway.

### What makes the default (Neon dusk) dark and flat

Ranked by how much of it each buys.

**C1. A comment swallows two lines of `Fill` (bug, high value, free).** `SoLookPresets.cs`, the line that starts `p.TimeOfDay = true;` next one: `p.OutlineFade = true; ... p.OutlineDepth = 0.04f;   // the ink must fade out by 90 m or far blocks fill black p.SecondBandSize = 0.55f; p.LightContribution = 0.6f;`. The `//` comment eats `p.SecondBandSize = 0.55f; p.LightContribution = 0.6f;`. So all four looks run with SecondBandSize 0.8 and LightContribution 1.0 (Overcast day sets 0.3 later, so it is the only one that gets its own). Same family as the HardlightHudTests trailing-comment break fixed in 7fa3144e5.

**C2. The second cel band at 0.8 flattens most surfaces to one dark colour (inferred from `Lighting_DR.hlsl`).** Flat Kit lerps the base colour to `_ColorDimExtra` unless `NdotL*0.5+0.5 > size`: at 0.8 only normals within about 53 degrees of the light are lit. Everything else (all roofs and streets under a pitch-20 sun, walls facing away, and each additional light's far side) becomes the flat band colour (0.3,0.2,0.42) for Neon dusk, times light colour and attenuation. That removes albedo and texture detail from most of the frame, which reads as a flat dark violet. At the intended 0.55 the band only takes surfaces facing away from the light.

**C3. Neon dusk's sun is at pitch 20.** A street's NdotL is sin(20) = 0.34, so with C2 the ground sits in the band; sun intensity 1.0 at a grazing angle gives little. Night neon at pitch 52 lights streets (NdotL 0.79).

**C4. No sun and tiny ambient in the scene, and the real lights are few.** If TimeOfDay is off or the toon look is off, the scene's own ambient (0.21 sky, 0.05 ground) is the only fill. With it on, Neon dusk's ambient x 0.85 is fine (about 0.45 average), so ambient is the smaller factor once C1 and C2 are fixed.

**C5. Post.** ACES with exposure 0.7 (Neon dusk) lowers midtones and sat +16 pushes them toward the pure hues that kr0 reads as colourful. ACES also crushes the second band's darks. The lit look (bloom 2.47 / 3.27) is not involved.

**C6. Fog, far.** The far fog alpha is 0.6 to 0.65, but fog start 30 and end 420 with the gradient mid already at 0.35 to 0.4 alpha tints a wash over everything beyond ~200 m (0.5 of the range). Night neon's far fog colour (0.45,0.26,0.72) is a saturated purple wall, Neon dusk's is pink (0.95,0.5,0.6). That is the "rainbow" part.

### Which are the "super colourful" looks

- **Neon dusk** (default): magenta/orange sky horizon (1,0.46,0.52), pink far fog, orange sun, sat +16, ShadowTint violet, flat violet second band. Most saturated hue range of the five, and it is the default.
- **Night neon**: purple fog wall (alpha 0.65), sat +18, violet bands, signs bloom hard.
- **Golden hour**: peach fog and sky, orange rim, sat +14.
- **Overcast day**: sat +20 post but low-chroma light; it is a pastel, not a rainbow. Keep as the bright option.
- **Current** is the dark, desaturated baseline (scene light) and the only one kr0 saved.

Keep all four as profiles (no deletion needed), but fix C1 for all of them and make a new default (below).

### Far darkness notes (design/prototypes/sailout.md)

`sailout.md` only says "The default is dark, ink-outlined and neon" (line 30); there is no far-darkness note in it. The real note is in code, `SoToonProfile.cs` (`OutlineFade` tooltip: Flat Kit only fades the ink with distance when this is on; off, far buildings turn to a black mass of lines, the dark corridors) and `SoLookPresets.cs` (the swallowed comment). Findings:

- `fadeWithDistance` is off only in Current (field default `OutlineFade = false`, fade 40 to 160). Every named look turns it on at 15 to 90 m. So in Current the far city is a black ink mass; in the others the ink is gone by 90 m, which also removes the silhouettes of the far towers (they then rely on fog alone). Suggestion: fade 25 to 140, so the far skyline keeps a thin line.
- `LightFalloff` 0.15: `StylizeLight` does `smoothstep(0, size, distanceAttenuation)`, so a point light reaches full strength once URP attenuation passes 0.15, and falls to zero in a steep last step: hard-edged bright discs and then black. A higher value (0.35) gives softer pools that overlap into continuous street light, which is what the street needs. This is a tooltip-documented behaviour ("0 floods the whole range, higher fades toward its edge"), and the opposite of what 0.15 does.
- Lamp lights have range 20 or 7 at intensity 50; the lamps are spaced about 32 m in the generated level. A pool of 20 m leaves dark gaps between lamps beyond the pool; only fixed by more lights (see assets: Lighting_Deco00x lamps unused) or by a higher ambient floor.

## 3. Findings, ranked by value per cost

1. **Fix the swallowed comment (C1).** File `unity/Assets/SailOut/Runtime/SoLookPresets.cs`, the `Fill` line after `p.TimeOfDay = true;`. Move the comment to its own line so `SecondBandSize = 0.55f` and `LightContribution = 0.6f` apply. Cost: zero GPU, no variants. Risk: every named look changes (brighter, more textured); Night neon's saved `SoToonProfile.asset` copy would need a re-save. Add an EditMode test that `Fill` for each title sets SecondBandSize < 0.7 (the bug class is invisible to the compiler).
2. **Raise the sun pitch and lift the band floor** (new default, below). Cost: zero GPU. Risk: low.
3. **Use the lamp and light prefabs the pack gives** (unused lights list above): swap one lamp type per street block, place Lighting_Deco003/005/006/007 variants on sidewalks and StreetFocusLarge beams over the avenue. Cost: Forward+ additional lights are cheap (budget about 0.1 to 0.2 ms at 1080p for 60 visible per-pixel lights, unmeasured); cap shadows None, as `SoUndercity` does. Risk: more lights in view needs a perf capture on kr0's PC.
4. **Ground dressing**: sidewalk and curb pieces (21 of 32 unused), GardenPit planters (use the Essential Terrain plants inside them), Zipper Rail on the transit deck, graffiti planes on blank walls near street level. Cost: static batched meshes; a few hundred draw calls if not batched (unmeasured). Risk: collision, if the prefabs carry colliders; the builder should strip them like `SoRebuild` does for the others.
5. **Neon signs from the Ads pack**: 20 Neon Signs, 32 Neon Basic, 17 Pannels, as single-hue accents. Cost: emissive materials and bloom; SoNeonScreen shader or the pack's own. Risk: the pack's materials must go through the `SoMaterials` toon conversion (PackRoots includes `_DLNK`).
6. **Outline fade 25 to 140 and thickness 1** so far towers keep a hairline. Cost: none. Risk: dark corridors return if set higher than about 160.
7. **Lower the saturation push**: post +6 instead of +16 to +18; use fog hues within 25 percent saturation. Cost: none.

## 4. Proposed new default look: "Neon night" (readable)

Cyberpunk night, blue-violet air, neon as the only saturated colour, streets readable. A new `Fill` case (same API) next to the other four, so the colourful ones stay as profiles. Set `SoLookPresets.Default = "Neon night"` only when kr0 agrees; add its asset `SoLook-Neon-night.asset`.

| Group | Field | Value |
| --- | --- | --- |
| Time of day | TimeOfDay | on |
| Sun | SunColor, SunIntensity, SunPitch, SunYaw | (0.78, 0.84, 1.1), 1.35, 48, 150 |
| Ambient | AmbientSky / Equator / Ground, AmbientIntensity | (0.5, 0.55, 0.74) / (0.42, 0.42, 0.58) / (0.24, 0.22, 0.32), 1.15 |
| Sky | SkyTop, SkyHorizon, SkyExponent | (0.05, 0.06, 0.2), (0.34, 0.22, 0.5), 0.6 |
| Shade | ShadowDarken, ShadowTint, ShadowTintAmount | 0.75, (0.16, 0.14, 0.3), 0.3 |
| Second band | SecondBand, SecondBandColor, SecondBandSize | on, (0.28, 0.26, 0.44), 0.55 |
| Lights | LightContribution, LightFalloff, ShadowsFromLights | 0.7, 0.35, 0.35 |
| Texture | TextureImpact | 0.7 (Flat Kit still reads albedo; 1.0 is grittier) |
| Fog | FogNear / Mid / Far, FogStart, FogEnd | (0.14, 0.14, 0.26, 0) / (0.24, 0.24, 0.42, 0.28) / (0.34, 0.3, 0.52, 0.5), 45, 380 |
| Ground mist | GroundMist, GroundMistAmount | (0.14, 0.22, 0.36, 0.3), 0.2 |
| Outline | Outline, colour, thickness, depth, normals, fade | on, (0.03, 0.03, 0.08), 1, 0.04, 0.3, fade on 25 to 140 |
| Rim, shine | RimColor, ShineColor | keep cyan (0.18, 0.77, 0.9), keep pink (0.8, 0.44, 0.68) |
| Post | PostExposure, PostSaturation, PostContrast | 0.9, +6, +6 |
| Bloom | BloomThreshold, BloomIntensity, GlowBoost | 1.0, 1.4, 2.2 |
| Mobs, Player | as the other looks (red and cyan rims, OwnToon) | unchanged |

Expected effect: albedo and kit textures show on streets and walls (band 2 only on faces turned away), a blue-grey fog instead of a purple or pink wall, neon signs and the crew cyan and government red the only saturated colours. This keeps Flat Kit's cel bands, ink and rim doing the look instead of a tint. Measure on kr0's PC: exposure may need 0.8 to 1.1 depending on what ACES does to the lamp pools.

For the other four looks, when C1 is fixed, no value change is needed to try them; if Neon dusk still reads as rainbow then drop its sat to +8 and its far fog to (0.7, 0.45, 0.6).

## 5. What needs kr0's PC or a capture

- One capture of the Uplink start with each of: current default, C1 fixed, the new "Neon night" values, at the game camera, to confirm C2 (flat band) and C3 (pitch 20) are what darkens the frame.
- Which look is active at Play (PlayerPrefs `SailOut.Look`), since the asset and the code disagree (Night neon values, Neon dusk selected).
- GPU cost of extra lamps: not measured.

I wrote no code or asset; the three `Sim/` and `Core` hashes are not relevant to this read-only review (no edits made).
