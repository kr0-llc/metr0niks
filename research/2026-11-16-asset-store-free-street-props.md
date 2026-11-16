# Free Unity Asset Store street props, billboards and signage (2026-11-16)

Read-only research for kr0's ask: more propaganda, billboards and street props from the concept art, free if possible. Extends `2026-11-13-asset-store-free-cyberpunk.md` (do not repeat: Modular_SciFi_Pack, Cyber Box, Cyberpunk Neon City at $19.99, Neon Signs 3, NeonSignsPack are covered there). Nothing downloaded, imported or signed in. Every row was read from its own store page on 2026-11-15/16. All store pages have an empty Description, so "what is in it" comes from title, tags and search snippets only (see "Could not verify"). Licence is the Standard Unity Asset Store EULA (Extension Asset) on every row.

Filter: price $0 on the page, latest release 2022 or later, URP compatible (or Built-in only, flagged "mesh only": we re-material everything with HlInkLit/HlInkOutline, so a Built-in pack still gives us shapes).

## Blunt result

The store has almost no free billboards, poster frames, ad screens, vending machines, kiosks, lamp posts or bollards from 2022 on. Searches for each returned only paid packs, deprecated packs, or packs from 2016 to 2021. The free packs that qualify cover barriers, cones, signs, generic city and sci-fi kit pieces. The billboard and propaganda frames are best made ourselves from primitives (a truss frame is a few boxes; see "Still to make").

## Ranked shortlist (qualifying packs, all $0)

| # | Name | Publisher | URL | URP / Unity | Size | Updated | Likely covers (tags/title only) | Risk |
|---|---|---|---|---|---|---|---|---|
| **Billboards, screens** | | | | | | | | |
| 1 | Billboarding and Scrolling Shader Graphs | Pixagonal Games | https://assetstore.unity.com/packages/billboarding-and-scrolling-shader-graphs/306772 | URP yes (also Built-in, HDRP); table 2022.3.7f1 | 32.1 MB | 2025-05-11 (v1.0.7) | Not a mesh. Scrolling UV shader graphs: a ticker or scrolling band on LED ad screens and the "implant" hologram panel | Camera-facing billboard part is for sprites, not ad boards; not tested on 6000.6 |
| **Signage** | | | | | | | | |
| 2 | FREE Dirty Road Sign Pack (store title; listing slug "Industrial Sign Pack (FREE)") | SpeedTutor | https://assetstore.unity.com/packages/3d/props/industrial-sign-pack-free-227650 | URP yes (Built-in, HDRP too); table 2020.3.14f1 | 17.0 MB | 2022-07-29 (v1.0) | Sign plates on poles: a search snippet says 25 prefabs of road signs, markings, industrial symbols. Our red government stencils and warning plates would swap textures | Oldest date that still passes; dirty PBR textures are dropped anyway; Unity 6 untested |
| **Street props** | | | | | | | | |
| 3 | Concrete Props Pack HDRP/URP/SRP | Sat Productions | https://assetstore.unity.com/packages/slug/306471 | URP yes (all three); table 2022.3.29f1 | 65.0 MB | 2025-02-24 (v1.1) | Tags: concrete barrier, urban, industrial, rock; a snippet says 14 modular concrete models. The concrete jersey barrier with warning stencil | Contents inferred; likely plain barriers and blocks, no police plastic barricade |
| 4 | High-Detail Road Cones Pack | Mesh Master | https://assetstore.unity.com/packages/3d/props/high-detail-road-cones-pack-332998 | URP yes (all three); table 2022.3.62f1 | 42.2 MB | 2025-09-11 (v1.0) | Traffic cones (checkpoint and roadblock dressing) | Name only; "high detail" means heavy meshes for a prop we want simple |
| 5 | Megapoly.Art - Urban Props | Megapoly Art | https://assetstore.unity.com/packages/3d/props/megapoly-art-urban-props-217030 | **Built-in only** (URP and HDRP "Not compatible"); 2020.3.26f1; mesh only | 1.4 MB | 2022-05-03 (v1.0) | Tags: trashbin, barrel, cone, trash bag, pallet. Burning barrel body, bins, trash heap pieces | Tiny; tags only; Built-in materials pink in URP until we re-material (we do) |
| 6 | Free Low Poly Simple Urban City 3D Asset Pack | Draftpunk Studios | https://assetstore.unity.com/packages/3d/environments/urban/free-low-poly-simple-urban-city-3d-asset-pack-239474 | **Built-in only**; 2021.3.15f1; mesh only | 2.1 MB | 2023-01-03 (v1.0) | A snippet says 35 street props (road signs, bus stop, trash, traffic lights); another says 90+ models | Counts conflict between snippets; 2.1 MB for 90 models is implausible; likely tiny primitives |
| **City and sci-fi kits** | | | | | | | | |
| 7 | 3D Scifi Kit Starter Kit | Creepy Cat | https://assetstore.unity.com/packages/3d/environments/3d-scifi-kit-starter-kit-92152 | URP yes; table 6000.3.11f1 and 6000.7.0a6 (URP only on the alpha); Built-in also on 6000.3 | 834.4 MB | 2026-09-20 (v4.0) | Free sample of the publisher's modular sci-fi kit line (the paid Vols are walls, corridors, props, signs and screens). Best chance of lights, screens, crates, pipes, cables and AC-like greebles in one pack | Contents unseen; 834 MB; sci-fi interior lean; 118 ratings, 6,067 favourites; the only free pack verified on a Unity 6 table with a 2026 date |
| 8 | Cartoon City FREE - Low Poly City 3D Models Pack | ithappy | https://assetstore.unity.com/packages/3d/environments/urban/cartoon-city-free-low-poly-city-3d-models-pack-328170 | URP yes (all three); tables 6000.0.28f1 and 2021.3.45f1 | 113.6 MB | 2025-08-19 (v1.0) | Free cut of ithappy's modular city line (tags: car, props, modular city assets). Roads, sidewalks, street furniture, buildings | Tags only; cartoon proportions; the "street props" claim is a snippet; free cut of a $129 to $199 line, so likely a small subset |
| 9 | Modular_SciFi_Pack (146 Objects, LowPoly) | Alex Sobolev | https://assetstore.unity.com/packages/3d/environments/sci-fi/modular-scifi-pack-146-objects-lowpoly-354154 | URP yes; table 6000.4.1f1 | 58.9 MB | 2026-04-07 | See 2026-11-13 note; 146 objects | Not re-read today; carried over |

## Best five to add first

1. **3D Scifi Kit Starter Kit** (Creepy Cat): newest, Unity 6 table, the only free pack plausibly holding screens, lights, pipes and sign boxes together. Check its Package Content tab first.
2. **Concrete Props Pack** (Sat Productions): the jersey barrier is the one concept-art prop it plausibly covers cleanly; apply red stencil decals.
3. **Cartoon City FREE** (ithappy): street furniture and sidewalks for the concept art's bench, bins and lamp-type pieces; cartoon scale suits ink.
4. **FREE Dirty Road Sign Pack** (SpeedTutor): pole-and-plate meshes become warning plates and small shop-sign boards.
5. **Billboarding and Scrolling Shader Graphs** (Pixagonal): a scrolling band for LED ad boards; ink-colour it, no mesh risk.

Cones (High-Detail Road Cones, Megapoly.Art) are cheap extras once the first five are checked.

## Concept-art prop to pack (street-dressing-v1, billboards-v1)

"None found" means no qualifying free pack; "maybe" means only a tag or snippet supports it and needs a Package Content check.

| Concept-art prop | Pack and asset | Status |
| --- | --- | --- |
| Government propaganda frame (truss, red eye board), damaged unity frame | None found | Make: truss from boxes |
| Poster frame, 'strength' poster | None found | Make: slab plus frame |
| Megacorp ad screen (implant, bezel) | Starter Kit screens (maybe); scroll shader (#1) | Maybe |
| Megacorp ad frame ('fuel', 'satisfaction') | None found | Make |
| Lamp posts (sodium head, kiosk lamp) | Starter Kit lights (maybe); Cartoon City lamp (maybe) | Maybe |
| Bollards | Cartoon City (maybe); Concrete Props (maybe) | Maybe |
| Concrete barrier with warning stencil | Concrete Props Pack barrier | Likely |
| Red police barricades | None found | Make (plastic block shape) |
| Vending machines (three variants) | None qualifying (Modern Vending Machine PBR is 2018) | Make |
| Kiosk (screen terminal) | Starter Kit terminals (maybe) | Maybe |
| Drone charging post | Starter Kit (maybe) | Maybe |
| Trash heaps | Megapoly.Art trash bag, bin (mesh only) | Partial |
| Burning barrel | Megapoly.Art barrel (mesh only); flame is ours | Likely |
| Bench | Cartoon City (maybe) | Maybe |
| Steaming manhole | None found; flat disc plus our steam VFX | Make |
| Graffiti tags, mural, red stencils | None found free (graffiti packs are paid); URP Decal Projector with our art | Make |
| Cones, road signs (trim-kit, black-market) | Road Cones Pack; Dirty Road Sign Pack | Likely |

## How they come in

1. kr0 adds each pack to their own Asset Store account (we cannot sign in or claim). Nothing is downloaded until then.
2. Package Manager, My Assets, Download, Import into `unity/Assets/<PackName>/`, a gitignored folder (EULA forbids redistributing source; some packs are large; the Starter Kit is 834 MB). Commit only our prefabs, scenes and materials that reference it by GUID, as FrameMech does.
3. Add a row to the committed `unity/Assets/Hardlight/SOURCES.md` with the FrameMech columns: Pack, Author, Source URL, Licence, Added date, plus restore steps.
4. Our ink materials replace theirs: HlInkLit body, HlInkOutline pass; textures and shaders dropped. Built-in-only packs are fine for meshes. Government pieces get red or gunmetal, crew pieces pink or cyan, street light sodium only.
5. tech-artist judges every kept mesh against the canon sheets; check mob-perf budget before use in a scene; close the Editor when idle.

## Still to make ourselves

- All propaganda and ad art: the red eye board, 'strength' poster, fist 'unity' board, Metro-Fuel cans, implant and satisfaction ads. Cut from canon with the ASSET-042 kit cuts; text stays an engine overlay (no text in generated images).
- The frames themselves (truss billboard, poster slab, bezelled ad screen, damaged and graffiti variants): primitives or ProBuilder, about an hour each, and it keeps the hand-built crew look.
- Vending machines, police barricades, kiosks, drone post, shop shutters, awnings, neon tubes: nothing free fits; make or buy later.
- Graffiti, stencils, mural, steam, fire: Decal Projector and VFX from our own art.
- If kr0 will spend a little: Low Poly Street Lamp Pack ($4.99, 6 lamps, 2026-08-28, URP and Unity 6 table, https://assetstore.unity.com/packages/3d/props/low-poly-street-lamp-pack-6-unique-models-388306) covers lamp posts. Also seen paid: Billboard Pack ($7.50, 2020, no pipeline table), City Vol. 2 Signs Billboard ($24.99, URP, 469 MB), Road Cones, Barriers & Street Props ($10.99), Trash Bins & Dumpsters ($10, URP), Industrial Props Pack ($15, cables and pipes tags), Cyberpunk Low-Poly Props ($14.99). Not recommended unprompted.

## Rejected

- Paid on the page: Cyberpunk Neon City ($19.99, still not free), Low Poly City Prop Pack ($5), Simple_CITY ($5.99), MAR-Lowpoly City Street Props ($4.99), Urban Street Props Pack ($19.99), Stylized Urban Street Props ($4.99, "Created with AI"), City - Low Poly 3D Models and City Pack (ithappy, $199 and $129), Shop Sign Boards ($19.99, Built-in), Neon Ads ($59.50), Barriers and Barricades ($24.99).
- Free but old (before 2022): Low Poly Street Pack (2016), Road Props Pack (2021), Simple Street Props (2021), Free Street Props (2019), Industrial Props Kit (2018), Modular Pipes Pack (2019), US Road Signs Free (2020), Modular Lowpoly Streets Free (2021), Modern Vending Machine PBR (2018).
- Deprecated: City Props Pack!, Low Poly Vending Machine, Sci-fi Vending Machine, SCI-FI Modular Pack Free.
- Not on the store page: Amplify Creations "Street Props" (barricades, cone, pedestrian barrier, URP package) turned up only on Fab and a mirror repo; no Asset Store page found, so not listed.

## Could not verify

- Contents of every pack: Description, Technical details and Package Content were empty on every fetched page; items above come from titles, tags and search snippets. Screenshots were not viewed. Open each pack's Package Content tab in the Editor or store before relying on a row.
- Whether any free pack contains a billboard, poster frame, ad screen, lamp post, bollard, vending machine or kiosk: none confirmed.
- Unity 6000.6.5f1 and Render Graph behaviour: tables list tested versions only; the highest free row is 6000.3.11f1.
- The store's Free filter and category browsing were not reachable by fetch; the Top Free list I saw (89 items) had no city, sign or billboard pack, but it is only a snapshot, so other free packs may exist.
- Prices as of 2026-11-15/16; promotions change (see Neon City). EULA text itself not read.
