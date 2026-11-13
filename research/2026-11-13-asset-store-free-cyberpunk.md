# Free Unity Asset Store packs for the Hardlight cyberpunk look (2026-11-13)

Read-only research. Nothing was downloaded or imported, no sign-in. Every row below was read from its own store page on 2026-11-13 (price, size, latest release, pipeline table, licence). Store pages show an empty Description for most of these, so "what is in it" comes from the title and tags only (see "Could not verify").

Filter used: price $0 on the page, URP marked Compatible, latest release 2023 or later, nothing Built-in only. Meshes are fine (we re-material them with HlInkLit/HlInkOutline); photoreal textures can be dropped.

## Ranked shortlist

Licence is the Standard Unity Asset Store EULA for every row (page says "Extension Asset", EULA). Fine in a shipped game; never commit the source to a public repo.

### Props and buildings

| # | Name | Publisher | URL | URP / Unity 6 | Size | Updated | What we would use | Ink fit | Risk |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Modular_SciFi_Pack (146 Objects, LowPoly) | Alex Sobolev | https://assetstore.unity.com/packages/3d/environments/sci-fi/modular-scifi-pack-146-objects-lowpoly-354154 | URP yes, Built-in no; table lists 6000.4.1f1 | 58.9 MB | 2026-04-07 (v1.1) | Modular walls, panels, corridor and base pieces for district blocks, gates, rooftops | Low poly means big flat planes that take two tone bands and a thick outline well | Contents unseen (no description); may be interior/base-leaning rather than street; our project is 6000.6.5f1, one minor ahead of the table |
| 2 | Cyber Box | Tausoft | https://assetstore.unity.com/packages/package/312725 | URP and Built-in yes; table lists 2022.3.44f1 only | 8.9 MB | 2025-03-04 (v1.0) | Probably one box/crate-type prop set; name only | Unknown | Page has no description; tested only on 2022.3; likely tiny. Low value until kr0 looks at it |

### Lighting and atmosphere

| # | Name | Publisher | URL | URP / Unity 6 | Size | Updated | What we would use | Ink fit | Risk |
|---|---|---|---|---|---|---|---|---|---|
| 3 | AERO - Volumetric Fog and Mist | Mirza Beig | https://assetstore.unity.com/packages/slug/277702 | URP only; table lists 6000.3.15f1 | 36.3 MB | 2026-06-13 (v1.8.0) | Raymarched volumetric fog as a URP renderer feature: layered indigo haze between towers, light shafts through street haze | Layered blue haze for depth is explicit in the style guide; tint fog indigo/slate and keep it flat-coloured | Fog is smooth, so it may fight the two-band wash; needs a test against our custom outline feature and Render Graph. Same author has a Unity 6.2 "Volumetric Fog Lite" page (Notion), not checked on the store |
| 4 | LUMINATE - Volumetrics | GapperGames Studios | https://assetstore.unity.com/packages/vfx/shaders/luminate-volumetrics-215100 | URP only; table lists 2023.2.0a15 | 12.5 MB | 2023-08-30 (v2.2.0) | Backup volumetric light for point/spot lights if AERO does not suit | Same as AERO | Older, Unity 6 / Render Graph untested; second choice only |
| 5 | Rainbow Lens Flare VFX - URP | Vefects | https://assetstore.unity.com/packages/vfx/rainbow-lens-flare-vfx-urp-404334 | URP only; table lists 6000.0.23f1 | 32.0 MB | 2026-09-04 (v1.0.1) | Flares on neon, sodium lamps and laser muzzles | Comic-style bloom stars on lamps suit ink art if recoloured pink/cyan/sodium | "Rainbow" palette off-brand; must recolour; may be a VFX-graph/particle setup, not seen |

### Weather and VFX

| # | Name | Publisher | URL | URP / Unity 6 | Size | Updated | What we would use | Ink fit | Risk |
|---|---|---|---|---|---|---|---|---|---|
| 6 | Rain System VFX 2D, 3D | AIK Studio | https://assetstore.unity.com/packages/rain-system-vfx-2d,-3d/325936 | Built-in, URP, HDRP yes; table lists 6000.0.47f1 (the only one verified against a 6000 version for rain) | 680 KB | 2025-07-15 (v1.1) | Rain streaks over the camera view and across the street (the style guide calls for rain streaks on night scenes) | Thin streak rain reads as drawn ink lines if tinted pale and kept few | Tiny, so likely simple; no description; need a look at overdraw next to the mob-perf budget |
| 7 | Ripple Shader Pack - Real-Time Water Ripples | Eldvmo | https://assetstore.unity.com/packages/ripple-shader-pack-%E2%80%93-real-time-water-ripples/321473 | Built-in and URP yes, HDRP no; table lists 2022.3.27f1 | 1.2 MB | 2025-06-22 (v1.0.0) | Puddle ripple technique for wet streets | Ripple rings can be cut to a flat ink-line ring | Tested on 2022.3 only; no description; it is ripples, not a full wet-street shader (no free wet-street/puddle shader found) |

### Sky

| # | Name | Publisher | URL | URP / Unity 6 | Size | Updated | What we would use | Ink fit | Risk |
|---|---|---|---|---|---|---|---|---|---|
| 8 | Stylized Skyboxes (FREE) | Staggart Creations | https://assetstore.unity.com/packages/2d/textures-materials/sky/stylized-skyboxes-free-302248 | Built-in, URP, HDRP yes; table lists 6000.0.65f1 | 63.6 MB | 2026-03-25 | Stylised sky dome as a base for the cloudy-night backdrop | Stylised, not photoreal; can be retinted indigo and have the colour banded | Page does not say whether any sky is a night sky (only a "Night" keyword); may be day-only |
| 9 | AllSky Free - 10 Sky / Skybox Set | rpgwhitelock | https://assetstore.unity.com/packages/2d/textures-materials/sky/allsky-free-10-sky-skybox-set-146014 | Built-in and URP yes, HDRP no; table lists 6000.0.11f1 | 319.9 MB | 2024-07-20 (v1.2.0) | Cloudy night skies (an itch.io copy of the same pack mentions a cloudy moonlit night; not confirmed on the store page) | Painted-ish cloud layers; we would posterise/tint | Big (320 MB) for ten skies; may be photo-based; night content unverified; skyboxes would be a texture swap anyway |

### Decals

No qualifying pack. The only free URP decal asset found, G URP Decals (AG Mythology, https://assetstore.unity.com/packages/vfx/shaders/fullscreen-camera-effects/g-urp-decals-194864, 411 KB, free), was last updated 2021-12-06 for 2020.3, so it is rejected (abandoned before 2023, and Unity 6 URP ships its own DecalProjector renderer feature). Graffiti and grime packs found on the store were all paid or Built-in only. Recommendation: use the built-in URP Decal Projector with graffiti we make ourselves in the ink style (art-director), which is on-brand anyway.

### Technique references

| # | Name | Publisher | URL | URP / Unity 6 | Size | Updated | What we would use | Ink fit | Risk |
|---|---|---|---|---|---|---|---|---|---|
| 10 | Free Outline | Alexander Ameye | https://assetstore.unity.com/packages/vfx/shaders/free-outline-326925 | URP only; table lists 6000.0.85f1 | 89 KB | 2026-11-04 (v2.0.0) | Read as a reference for a clean URP/Render Graph outline feature; compare with HlInkOutline (depth/normal edges, thickness, wobble) | Directly on topic | Only worth reading its code; ours is already tailored. Low risk, tiny |

## Watch list (not on the shortlist)

- **Cyberpunk Neon City - Low Poly Sci-Fi Urban Environment** (Backrock Studios, https://assetstore.unity.com/packages/3d/environments/sci-fi/cyberpunk-neon-city-low-poly-sci-fi-urban-environment-free-urp-r-298393). The title says "FREE | URP Ready" and a search snippet and a deal site showed it at $0, but the store page I read today shows **$19.99**, v1.2.0 released 2026-10-30, 14.6 MB, URP compatible, table 2022.3.62f1. It looks like a past free promotion. It would be the best fit (street lamps, holographic props, road elements, 40+ assets, per the snippet), so check the price in kr0's account; if it is not free, skip or wait for the next promotion.
- **Rejected on the check:** Full Opaque Rain (now $4.99); Neon Signs 3 (paid, Built-in only); NeonSignsPack, Sci-Fi Props Pack, Voxel Cyberpunk City, LSPP (all paid); Toon Shader FX (free but URP not compatible); FREE Dirty Road Sign Pack (free, URP ok, but last updated 2022); Rain Water VFX (page shows product unavailable); G URP Decals (2021).
- **Not Asset Store but free and worth a look:** Unity's own Shader Graph "Production Ready" sample (rain drops, puddles, puddle ripples, snow) from the Shader Graph package; CristianQiu's open-source Unity-URP-Volumetric-Light on GitHub (Unity 6, Render Graph). Neither was fetched in detail here.

## Best five to try first

1. **AERO - Volumetric Fog and Mist**: the layered indigo haze and light shafts the night look needs, current and URP-only; biggest lighting win.
2. **Modular_SciFi_Pack**: the one current, URP, Unity 6 sci-fi kit with real mesh volume, to re-material in HlInkLit for district filler.
3. **Rain System VFX 2D, 3D**: tiny, URP, verified against a 6000 version; try as a few pale ink streaks.
4. **Stylized Skyboxes (FREE)**: a stylised sky base to retint indigo; open it first to see if any night sky exists, otherwise try AllSky Free.
5. **Rainbow Lens Flare VFX - URP**: recoloured to pink, cyan and sodium it puts the comic-style glints on neon and street lamps.

(Free Outline is a cheap read for the tech-artist, not a pack to ship.)

## How to bring them in

1. kr0 adds each pack to their own Asset Store account (we cannot sign in or claim). Nothing is downloaded until then.
2. In the Editor: Package Manager, My Assets, Download, Import. Keep the pack in its own folder, `unity/Assets/<PackName>/`, and add that folder to `.gitignore` (private repo, but the EULA forbids redistributing source, and some packs are large). Commit only our scenes, prefabs, scripts and materials that point at the pack by GUID, as FrameMech does.
3. Add a row to `unity/Assets/<PackName>/SOURCES.md` (outside git if the folder is ignored, so also put the row in a committed `unity/Assets/Hardlight/SOURCES.md`) with the FrameMech columns: Pack, Author, Source URL, Licence (Standard Unity Asset Store EULA), Added date, plus restore steps (Package Manager, My Assets, Import).
4. Meshes get our ink materials (HlInkLit body, HlInkOutline pass); drop the pack's textures and shaders on those meshes. VFX and lens flares are recoloured to the palette (pink/cyan crew, red government, sodium street only). Fog and sky are tinted indigo/slate and judged by the tech-artist against canon art before anything is kept.
5. Check any pack against the mob-perf budget before it goes in a scene, and close the Editor when idle (standing rule).

## Could not verify

- What is inside Modular_SciFi_Pack, Cyber Box, Rain System VFX, Stylized Skyboxes, AllSky Free, Rainbow Lens Flare and the others: every store page returned an empty Description, so contents are inferred from titles, tags and search snippets. Screenshots were not viewed.
- Whether any free sky is a night sky; whether any pack works in Unity 6000.6.5f1 specifically (tables list the newest version the publisher tested, the highest being 6000.4.1f1) or with Render Graph.
- Package sizes are the store's download sizes; imported size may differ. Dates are the store's latest release, not a changelog check.
- Prices are what the page showed on 2026-11-13; free promotions change (see the Neon City conflict). No search exhausted the store: the store's own "Free" filter and category browsing were not available through search/fetch, so other free packs may exist, especially neon signs, graffiti decals and a wet-street shader, where no free URP pack was found.
- Only Standard EULA terms as stated on the pages were read; the EULA text itself was not.
