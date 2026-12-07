# Neon ads study for the Undercity (tech-artist, review/study, 2026-12-07)

kr0 2026-12-07: "get ads and billboards from the neon bundle and place them so it looks good like in the neon bundle demo scenes."
Read-only on game code. Captures (8 JPG, 1280 x 720, q80) are in the `uc-neon` worktree: `art/hardlight/playtest/2026-12-07-neon-study/`. Nothing here is canon.
This file sits in the `gifted-haibt-5c549e` worktree because a hook blocked writes into `uc-neon`; copy it to `design/reports/` there.

**Capture caveat.** The shared pack master was already converted by `SoMaterials.ConvertPacks` (screens on `SailOut/NeonScreen`, steel and plastic on Flat Kit
Stylized Surface), and I rendered in this project's URP with the scene camera (post processing on). So the frames show how the pieces are mounted and what they look
like through the toon stand-ins, not the packs' original built-in look. The Ads demo scene came out washed (daylight fog); Neon High City looks right (night).
NeonScene01, NeonScene02 and NeonUnderground00 frames were taken and thrown away (bad framing). The Neon City street scenes are sparse in ads (tens of pieces among 900 to
2400 instances, mostly small letter signs and 0.8 x 1 m posters), so the dense target look is **Neon ADS Demo** and **Neon High City**.

## 1. How the demos mount ads (from the .unity YAML and the captures)

| Pattern | Evidence | Numbers |
| --- | --- | --- |
| Stacked vertical blades | 07, 02, 03; Ads demo ScreenAD06 x4 at scale 3.1 | 3 to 5 identical boards, one above the next, pitch 1.06 to 1.12 x board height (ScreenAD06: 13.4 m pitch for 12.4 m boards; ScreenAD04 x5 at scale 1.8, 4.3 m pitch; HoloRoundSemi x4, 5.5 m pitch; CornerVertical x3 at scale 0.86, 10.1 m pitch). Stacks start 12 to 13 m up and run to 63 m on tower faces |
| Mixed-size cluster on one facade | 06, 02 | 4 to 8 boards in a 12 x 20 m patch: one big wide, a few vertical, a curved cylinder, a corner wrap, at different depths; sizes from x0.3 to x3.1 of the 2 x 4 base |
| Corner wraps | 06, Ads demo CornerVertical/Square | the board turns the building edge; a stack of 3 or 4 up the same edge |
| Cylinder / curved signs | 05, 06 | curved vertical (3.2 m across, 8.9 m tall) on a footing or bracket, alone at plaza corners |
| Pole or truss boards | 01 (AD_Structure01: 23.5 m tall, 13 m reach), Ads demo ScreenSctructure00 to 10 | steel pole with 3 to 6 boards of mixed size on cantilever beams, or a rooftop truss with 1 to 3 boards |
| Shopfront neon | 08, NeonPannel00 to 16, Neon Signs | letter panels and icons at 1.4 to 10 m (one to three floors), 1.3 to 6.4 m wide, tube-and-bracket build, 3k to 11k tris each |
| Holograms | 03 (right), Holo Round Wide Ultra 10 m | translucent, on poles or free in the air, never on a wall |
| Heights | YAML | wide and square screens bottom at 3 to 9 m, stacks from 12 m, logos 4 to 14 m. Floor height not measured; consistent with our 8 to 14 m wall-board bottom rule |
| Density | 02, 04 | clusters of 3 to 6 per facade, then a long bare run; about one in two tower faces above 12 m carries something, about a tenth of a lit facade's area is ad (visual estimate, not counted) |

Verdict against our map: the 54 sites are single boards at set heights. The demos read as crowded because of stacks, mixed sizes and 3D hardware (frames, brackets,
poles, glow strips), not because of more boards. Today's Hardlight screen is a flat quad with an ink band (`UndercityLandmark.Screens.cs`, ScreensMesh), no frame body.

## 2. Pack inventory (measured in the Editor, LOD0)

Ads pack: 40 prefab folders, about 900 prefabs, but about 25 distinct frame meshes; "Variant" prefabs differ only in the face material. Sizes in m (depth x height x width, frame
included). Sub-meshes: sub0 steel frame (Flat Kit toon, BareSteelScratched00), sub1 glow strip, sub2 the screen quad.

| Family | Frame size | Screen quad | Tris (frame / glow / quad) | Separate screen submesh |
| --- | --- | --- | --- | --- |
| Screen Vertical (AD06) | 0.94 x 4 x 2 | 1.83 x 3.83 | 130 / 8 / 2 | yes, 2-tri quad |
| Screen Wide (AD04) | 0.47 x 2.25 x 4 | 3.83 x 2.12 | 130 / 8 / 2 | yes |
| Screen Wide Ultra (AD05) | 0.94 x 2 x 8 | 7.66 x 1.83 | 130 / 8 / 2 | yes |
| Screen Square (AD03) | 0.94 x 4 x 4 | 3.83 x 3.83 | 130 / 8 / 2 | yes |
| Screen Corner Vertical / Wide / Square | 4.3 wide, 11 / 4 / 7 tall | wings 4.2 wide, 10.45 / 3.8 / 6.65 tall | 90 / 16 / 6 | yes, 6 tris (wings and bevel) |
| Screen Curved Vertical / Wide / Wide Ultra (+ Invert) | 3.2 x 8.9, 3.2 x 3, 4.3 x 2 | wraps the cylinder | 120 / 36 / 16 | yes, 16 tris |
| Screen Holo (Wide, Vertical, Square) | as Screen plus a holo plane | quad plus translucent plane | 130 / 8 / 2 + 26 | yes, plus a holo renderer with 4 LODs |
| Holo Flat (Logo, Square, Vertical, Wide, Wide Ultra, Wide Extra) | 0.2 to 0.9 thick; 5 to 20 m | the whole plane | 26 | it is only a screen |
| Holo Round Semi (+Text), Holo Round Wide Ultra / Extra | 2.5 x 4.8 x 5; 10 x 7.3 x 10 | the whole mesh | 224 to 448 | it is only a screen |
| Holo Relief | 5 x 5 | the whole mesh | 2048 | it is only a screen |
| Moving Screens | 16.4 x 8.4 | animated, 34 renderers | 1464, 100 sub-meshes | mixed, skip |
| Screen Sctructures (11) | 1 to 10 deep, 7 to 33 m tall | several quads each | 1.4k to 23k, 15 to 197 renderers | yes, many |
| Support Beam Basic / Pieces / Structure | beams 0.22 m thick, 0.5 to 5 m long, up to 25 m tall | none | 44 per beam, 124 per joint; 1k to 15k per structure | n/a |
| Neon Pieces / Basic (tubes, corners) | tube 0.1 m thick; 1 to 2.5 m | none | 24 per tube, 72 to 144 per corner | n/a, all glow |
| Neon Signs (Icon00 to 20) | about 1 x 1 x 0.16 | none | 68 to 2.7k | n/a, all glow |
| Neon Pannels (17) | 0.18 x 1 to 3.9 x 1.3 to 6.4 | none | 2.8k to 11k (letters 6k at LOD0, 0.5k at LOD1) | n/a |

Neon City street ads (`2_Deco/Street Deco/Street Ads`, `Underground/Signs`): Hologram 5 (4 x 6.4 m, 8 tris), Misc 11 (posters 0.8 x 1 m; AdvertBlock00 to 02 up to
3.7 x 2.4 or 2.7 x 6.9 m, 94 to 117 tris), SignLetters 20 (0.4 to 3 m, 44 to 1.7k tris), WallLights 16 (Neon005 to 009; AD_Structure00/01/02 at 6 x 9 m or 2 x 23.5 x 13 m, about
5.5k to 6k tris, 55 to 63 renderers). All on Flat Kit toon after conversion. Their face textures are 0.8 to 71 MB PNGs; we never need them.

**Shaders.** The dlnk library holds six ASE shaders (`ScreenGlitchy`, `Hologram`, `HologramSimple`, `LeavesAnim`, `WaterSimple`, `TransShadow`), Amplify v1.9.3.2 built-in
surface shaders: not URP compatible, they render pink. Daelonik's URP add-ons cover Neon City, Buildings, High City and Underground, not the Ads pack, so the Ads screens
depend on our `SailOut/NeonScreen` stand-in (same property names). What drives the image: `_MainTex` (+`_MainTex_ST`), `_EmissiveColor`, `_EmissionIntensity`, `_Opacity`,
stripes and glitch vectors. An atlas rect per instance is possible with `_MainTex_ST` through a MaterialPropertyBlock (breaks SRP batching), **but that shader has no Krew
takeover, no cut cycling, no letterbox and no state per screen.** The face must be `Hardlight/Screen`: drop the pack's sub2 quad and emit our own picture quad (position and
size taken from the pack's quad) into the existing merged screen mesh with the uv0..uv7 contract. The glow strip (sub1) becomes a mode-0 flat self-lit quad in the same mesh,
coloured by faction. Only the steel frame (sub0) and beams need a new opaque draw. Unverified: the uv0 layout of the corner and curved quads (6 and 16 tris); read it at
build time before using them.

## 3. What SailOut already does (reuse)

- `SoUndercity.AdPieces()` loads whole prefabs from eight folders (Screen Vertical, Curved Vertical, Holo Flat Vertical, Screen Wide, Holo Flat Wide, Neon Basic, Screen Square, Holo Flat Logo); `Measure` gets bounds.
- `Baked()` merges a prefab's LOD0 renderers into one mesh, one submesh per material; reuse this merge for the kit bake.
- `Lorify` picks an ASSET-107 face by folder shape (Vertical, Wide, UltraWide, Square, Logo) and swaps every `SailOut/NeonScreen` material of the prefab for a per-face opaque or `_holo` material (`LoreMat`). It works per material, not per submesh, and has no takeover: only the shape-to-face map (`ads.json`) carries over.
- `AdsOn` puts random boards on facades (55 % slum, 30 % towers per face, scale x0.6 to x3 fitted to the facade), `DeckAds` one every 36 m on deck edges (scaled to 10 m), `UplinkScreens` a ring of 14 on poles. All random, none clustered or stacked; the hand placement in `ext.ads` is better.
- SailOut's scale is about 2 x the pack (lamps x2, ads x0.6 to x3, deck boards 10 m): it matches the Hardlight scale below.
- `SoMaterials.ConvertPacks` edits the pack materials in place on the shared master. Do not run it from a Hardlight thread.

## 4. Recommended mapping

**Scale.** Hardlight metres are game metres, mech 8 m. The pack props are authored oversize (a screen is 2 x 4 m), so a 2 x 4 board at x2 is exactly our 4 x 8 board: use
x2 on the 2 x 4 family, x1.5 on the ultra, x4 to x5 on neon tubes and letters (a 0.1 m tube becomes 0.4 to 0.5 m, readable from the 19 m camera). The demo scenes use x0.3 to x3.5 of native size themselves.

| Our mount | Neon piece | Scale | Result vs our box | Note |
| --- | --- | --- | --- | --- |
| wall_v 4 x 8 | Screen Vertical | x2 | frame 4 x 8, quad 3.7 x 7.7 | depth 1.9 m at x2 is deeper than `Proud`; keep depth at x1 |
| wall_w 8 x 4 | Screen Wide | x2 | frame 8 x 4.5, quad 7.7 x 4.2 | trim 0.5 m of height or accept 4.5 |
| wall_u 12 x 3 | Screen Wide Ultra | x1.5 | frame 12 x 3, quad 11.5 x 2.75 | |
| wall_s 5 x 5 | Screen Square | x1.25 | frame 5 x 5 | |
| mast_v 3 x 6 | Screen Vertical on ScreenSctructure04/05 or a Support Beam Structure pole | x1.5 | quad 2.7 x 5.7 | quad bottom must stay at 6 m (`MastBottom`); measure the structure quads first |
| mast_s 4 x 4 | Screen Square on a pole | x1 | | |
| corner_v 3 x 6 per wing | Screen Corner Vertical | x0.6 | wings 2.5 x 6.3 | |
| corner_w 6 x 3 per wing | Screen Corner Wide | x1.4 in plan, x0.8 in height | wings 5.9 x 3 | non-uniform scale changes the bezel 20 %: check on screen |
| roof_w 10 x 5, roof_u 16 x 4 | ScreenSctructure03 / 06 / 07 truss (5 to 21 m tall) or AD_Structure00 | x1 to x1.4 | | none placed today (needs a roof scan); structures are 2k to 7k tris |
| sign (State plate) | none | | keep the existing wayfinding plate |

**New cluster types the demos use and the map lacks** (each is a list of mount boxes in `ext.ads`, so the rules and `HardlightUndercityAdSitesTests` still apply to each box):
1. **Blade stack**: 2 to 4 wall_v (or wall_s) boards at pitch 1.08 x height, only on walls 24 m or taller above the street, first bottom at 12 to 14 m. Biggest single gain (captures 02, 03, 07).
2. **Facade cluster**: one large board plus 2 or 3 small (wall_s, mast size, corner) in a 12 x 20 m patch at different depths (0 to 1.5 m). A tower face gets a cluster; the long bare run between stays (captures 02, 06).
3. **Cantilever pole**: AD_Structure01-style pole with 3 to 6 mixed boards, for plazas and the avenue edge (capture 01).
4. **Shopfront neon**: replaces the flat shop signs' blade, arrow and box kinds with Neon Basic, Icon and Pannel pieces (glow only, no face), at the 3 to 9 m band.
5. **Cylinder sign**: Screen Curved Vertical at plaza corners, only after the curved quad uv is checked (capture 05).
6. Not recommended: holograms on walls (Hardlight has its own holo shader), Moving Screens (100 sub-meshes), Neon Pannel letters at LOD0 (6k tris a word; use LOD1).

**Colour rule.** Pack glow strips and neon pieces come in red, green, blue, violet, orange, cyan and white. Recolour every strip, tube and icon through vertex colour by role; keep none of the pack's
tints. State: gunmetal body, strip State red `#e0283c` or sodium. Megacorp: strip amber `#ffb347`, white, or magenta `#c84bff` (hue 282, 52 degrees off `#ff4f9a`, past the 35 degree floor). No cyan and no `#ff4f9a`
except in the Krew takeover. The steel frame takes a vertex-colour `HlInkLit` material (`KB_Lit` style); the pack's steel textures (4 maps of 1 to 7 MB per material, about 5 materials) are not worth carrying.

## 5. Costs

| Item | Estimate | Basis |
| --- | --- | --- |
| Tris per board | 150 to 300 (frame 90 to 130, glow 8 to 40, quad 2 to 18) | inventory |
| Tris, 54 sites | about 12k; with 120 boards in stacks and clusters about 30k; each pole structure 1.4k to 23k (use the small ones; 8 of them about 40k) | inventory |
| Draw calls | **+1** (frames merged into one opaque vertex-coloured mesh); screens and glow stay in the existing single transparent mesh (+0). Separate renderers with GPU instancing would be 54 to 120 draws and cannot carry per-screen Krew state: not recommended. Neon pieces: +1 glow draw, or +0 as mode-0 quads in the screen mesh | `HlScreen.shader` contract |
| GPU at 1080p | unmeasured (geometry only, no new texture, no new pass); expect under 0.2 ms | flag: needs kr0's PC |
| Web build size | about 1 to 2 MB of mesh data (about 0.5 MB gzip) for baked, vertex-coloured, LOD0-only frames and beams. If the pack steel and plastic textures were kept at 1024 compressed: about 10 to 14 MB more. The pack's 1.0 GB of ad PNGs (Square 184 MB, Vertical 283, Wide 228, Ultra 118, Hologram 41) stay out because nothing references them | estimate, not measured |
| Chunk behaviour | a screen hides with its chunk when the wall falls (`Chunk` per screen in `UndercityAdScreens.Make`); frames must do the same, so bake frames per chunk or tag vertices, not one static blob. Open risk | code read |
| Ink | frames go through the ink pass like any mesh; check line weight on 130-tri frames against the Kitbash buildings | untested |

**Licence and failing clearly.** `unity/Assets/SailOut/SOURCES.md`: pack files are paid, never redistributed, never in a public repo. A baked mesh is a derivative: do not
commit it. Generate it into a git-ignored folder (for example `Assets/Hardlight/Art/NeonAds/NeonAdKit.asset`) with a menu command (Hardlight > Build > Bake Neon Ad Kit) that needs
`npm run packs:link`, like the SailOut levels. A build or thread without the packs then fails loudly, not with missing boards:
1. `HardlightBuild` preflight throws `BuildFailedException("Neon ad kit missing: run npm run packs:link, then Hardlight > Build > Bake Neon Ad Kit")` when the asset is absent or has fewer than the expected pieces.
2. The runtime loader asserts the kit in `Awake` (fail fast, no `if (kit == null) return`) with the same message, in the Editor and in dev builds.
3. Sim, node and rules-only utest tiers never touch it; a kit test fails with the message, or `Assert.Ignore`s it only in a thread that never linked packs, never a silent green.
kr0 decides whether the generated kit may ship in the web and desktop builds at all (compiled, normal EULA use, as any game with the asset).

## 6. Recommendations, ranked by look per cost

1. **Frames only, our faces**: bake about 12 frame kits (vertical, wide, ultra, square, corner x3, 4 poles) to one vertex-coloured kit; screens stay `Hardlight/Screen`, Krew takeover untouched. About +1 draw, 12k tris. Largest gain: 3D hardware, glow strips, depth.
2. **Blade stacks and facade clusters** in `ext.ads` (new cluster rows in `undercity_compose.py`, same rule checks). No new art, only tris.
3. **Fail-clear kit and preflight** (section 5), before any Hardlight code references the kit.
4. Shopfront neon pieces and cantilever poles after 1 to 3 are on screen and kr0 has seen them.

**Blockers.** None for the study. Open for kr0: (a) may a baked, git-ignored kit ship in builds; (b) the corner and curved uv check and the mast structure quad heights need an Editor pass in the build slice; (c) GPU time and ink weight need a capture on kr0's PC; (d) a build slice needs files claimed on `BOARD.md`; `UndercityLandmark.Screens.cs` and the Undercity dressing may belong to the Hardlight lead, so that part is a change request.
