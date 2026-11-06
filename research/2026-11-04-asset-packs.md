# Asset packs for the final art direction

Written 4 November 2026 for kr0, who wants to finalize the art direction and asked what asset packs we could use: isometric art with animations and a matching world, or a rigged, modular, puppet-style mech system. Research only: no prototype or game code changed. Sources were read through web search results, not fetched page by page, so every price, licence line and version below is "check the store page before buying". Builds on `research/2026-10-29-iso-sprite-workflows.md` and `research/2026-10-29-puppet-rig-workflows.md` (the generation side) and is judged against `art/style/hardlight-ink.md` (ink line, watercolour wash, cream paper, crew pink/cyan vs government red, 8 m mechs, Tim-o as the shape anchor).

## Verdict

No pack on any store looks like Metr0niks. Every candidate is either low-poly flat colour (Synty, Quaternius, Kenney), PBR sci-fi (Mech Constructor) or pixel art (itch.io isometric packs), and none has our hand-inked comic look, our red-government rule or Tim-o's shape language. So a pack can only buy us **geometry, rigs and animation**, and the look must come from our own ink shader (`research/2026-11-04-ink-shader-approach.md`) and our canon sheets. Read that way:

- **Isometric direction:** buy no 2D isometric sprite pack. They are all pixel art, which fights the ink look, and several forbid use with AI tools, which blocks our Scenario repaint pipeline. If kr0 wants an isometric game, the cheap honest route is our existing 3D scene under a fixed orthographic camera with the ink shader, using a low-poly modular city kit as blockout. That is a camera change, not an asset purchase.
- **Modular mech direction:** this is where a pack can really help. The best buy-to-test is **Mech Constructor: Heavy Robot** (about $14, Unity 6 and URP listed, walk/turn/run/death animations, modular parts) as a rig and animation donor under the ink shader, with the free **Quaternius Animated Mech Pack** (CC0) as a zero-risk first test. Synty's **POLYGON Mech Pack** has the best modular kit (104 parts, pilots, cockpit) but ships with no animations.
- **Generate vs buy:** for the mechs players look at all game (Tim-o and the crew, the canon government units), generating from our canon sheets (Meshy draft, Tripo polish, then rig) keeps the look and the lore; a bought mech will always look like someone else's game. Packs win for animation clips, background props and blockout.

## Direction 1: isometric art with animations and a world

| Candidate | Link | Licence and terms | Style fit | Animation | Unity / pipeline | Price | Risks |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Kenney Isometric Tiles City / Isometric Assets bundle | [kenney.nl](https://kenney.nl/assets/isometric-tiles-city), [itch bundle](https://kenney.itch.io/kenney-isometric-assets) | CC0: commercial, multiplayer, no credit needed | Clean flat vector, no grime; blockout only | None (tiles) | Sprites, any pipeline | Free | Looks generic; no sci-fi or cyberpunk set confirmed |
| Isometric Cyber Streets (philtacular) | [itch.io](https://philtacular.itch.io/pixel-art-tileset-isometric-cyber-streets) | Commercial use allowed; **forbids AI, crypto, NFT, web3 use** | Pixel art cyberpunk; clashes with ink | Not confirmed | Tilemap sprites | Paid, check page | The no-AI clause bars Scenario repaint |
| 32x32 Isometric Asset Pack + animated character (kyle-d) | [itch.io](https://kyle-d.itch.io/32x32-isometric-asset-pack) | Commercial ok, no resale, **no AI art tools** | Pixel art, not sci-fi | Animated character | Tilemap sprites | Paid | Same no-AI clause; wrong theme |
| Isometric Dungeon Designer, Cyberpunk Edition (galefirerpg) | [itch.io](https://galefirerpg.itch.io/isometric-dungeon-designer-cyberpunk-edition) | Commercial, unlimited projects, may modify | Interiors, painted-pixel | None confirmed | Sprites | $19.99+ | Interiors only, no mechs |
| Isometric Modular City Pack (Artyom Zagorskiy) | [itch.io](https://artyom-zagorskiy.itch.io/isometric-modular-city-pack) | CC BY 4.0: credit required | Modern city, not cyberpunk | None | Sprites | Free / crowdfunded | Unfinished pack; credit line |
| Stellar Mech (Astek) | [itch.io](https://astek-game-studio.itch.io/stellar-mech-mm-gun-100-high-res-2d-pixel-art), [GameDev Market](https://gamedevmarket.net/asset/stellar-mech-mm-gun-100-high-res-2d-pixel-art) | Check page | Hi-res pixel mech, two-colour palette | 8 directions, 11 animations, Unity package with animator | Sprites | Paid | One mech; pixel look; no crew/government pair |
| 8-directional drone robot (hormelz) | [itch.io](https://hormelz.itch.io/8-directional-drone-robot) | Check page | Pixel | 8 directions, 15 animations (walk, shoot, dodge...) | Sprites | Idle/walk/shoot free | Drone, not mech |
| Synty POLYGON Sci-Fi Cyber City (3D, for an ortho camera) | [syntystore.com](https://syntystore.com/products/polygon-sci-fi-cyber-city) | Synty EULA (check resale and AI-training clauses) | Flat low-poly; takes an ink shader well; 157 buildings, 19 characters | Characters rigged (Synty humanoid) | Unity, URP via convert or extract | $100 (often discounted), or Synty subscription from $30/mo | Recognisable "Synty look" unless the shader hides it; 8 m mech scale vs their human scale |
| Synty POLYGON Sci-Fi City (3D) | [Asset Store](https://assetstore.unity.com/packages/3d/environments/sci-fi/polygon-sci-fi-city-pack-art-by-synty-115950) | Asset Store standard EULA | Cleaner than Cyber City | Characters rigged | Built-in/URP | $49.99 | Same |

**Recommendation (isometric):** if kr0 wants to test an isometric camera, do it as a **3D isometric** shot of the current Hardlight district with the ink shader and Kenney or Synty blockout pieces behind it, not with a 2D sprite pack. Generated 2D isometric sprites from our 3D meshes stay possible later (the clay-grid repaint in `research/2026-10-29-iso-sprite-workflows.md`), and need no pack.

## Direction 2: rigged, modular, puppet-style mechs

| Candidate | Link | Licence and terms | Style fit | Rig and animation | Unity / pipeline | Price | Risks |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Mech Constructor: Heavy Robot** (and Light and Medium Robots) | [Heavy](https://assetstore.unity.com/packages/slug/174229), [Light/Medium](https://assetstore-fallback.unity.com/packages/3d/characters/robots/mech-constructor-light-and-medium-robots-39969) | Asset Store standard EULA: ship in any commercial or multiplayer game, per-entity licence | PBR military sci-fi; silhouettes are generic, parts swappable | Idle, walk (+back), turn while walking/running, run, turn in place, death; Light/Medium add jump and shoot recoil; root motion | Listed for Unity 6000.0 with Built-in, URP, HDRP; v2.2, Oct 2025 | Heavy ~$14; Light/Medium ~$29 | PBR textures fight a flat wash, so the ink shader must ignore them; check bone layout for torso twist (our aim) |
| **Synty POLYGON Mech Pack** | [Synty](https://syntystore.com/products/polygon-mech-pack), [Asset Store](https://assetstore-fallback.unity.com/packages/3d/characters/robots/polygon-mech-pack-low-poly-3d-art-by-synty-262118) | Synty EULA / Asset Store EULA | Flat low-poly, chunky; closest shapes to "salvaged crew mech"; flat colours are easy to re-ink | 104 mech parts, humanoid Mecanim rig, 2 pilots, cockpit, 15 FX; **no animations** | Unity 2021.3+, Standard and URP (Unity 6 URP needs material convert) | $99.99 list, seen at $40 on sale | We would author or retarget every clip; humanoid rig suits bipeds only (not Runner, Warden) |
| **Quaternius Animated Mech Pack** | [OpenGameArt](https://opengameart.org/node/126992) | CC0 on the listing (some Quaternius packs moved to their own licence; confirm on quaternius.com) | Simple low-poly | Rigged and animated (count not confirmed) | FBX/glTF, any pipeline | Free | Very simple; a test donor, not final art |
| Spine 2D mech soldier animation pack | [Asset Store](https://assetstore.unity.com/packages/3d/animations/spine-2d-animation-mech-soldier-character-animation-pack-182887), [Gumroad](https://ducvu.gumroad.com/l/ZAejR) | Asset Store EULA / Gumroad terms | Painted 2D side view | Spine skeleton, PNG sequences, PSD source | Needs the Spine runtime and a Spine licence to edit | ~$5 | Side-on 2D only; a different game |
| Modular Mech Asset Pack (Penflower Ink) | [itch.io](https://penflower-ink.itch.io/modular-mech-asset-pack/purchase) | Check page | Drawn 2D parts, 200+ pieces | Parts only, rig format not stated | Sprites | Paid | Format unknown; would need our own 2D Animation rig |
| Unity 2D Animation + PSD Importer (tool, not a pack) | [docs](https://docs.unity3d.com/Packages/com.unity.2d.animation@7.1/manual/PreparingArtwork.html) | Unity package | Our own drawn parts in our ink style | Bones, weights, IK; PSB in, prefab "actor" out | Unity 6 package | Free | Only fits a 2D game; we already proved generated part sheets drift (puppet research, 29 Oct) |
| Sketchfab rigged mechs | [store licence FAQ](https://help.sketchfab.com/en/articles/16152225-store-license-usage-faq) | CC-BY ok with credit; **CC BY-NC is not usable**; Store "Standard" ok, single seat, model must not be extractable | Varies per model | Varies | glTF/FBX | Free to paid | Per-model checking; mixed quality |

**Recommendation (mechs):** run a one-day buy-to-test of rigs under the ink look before any big purchase: import the free Quaternius mech and Mech Constructor: Heavy Robot (about $14) into a lab copy (not the Hardlight scene), put the ink material on them and compare against the Tripo mesh we already have. If a pack rig plays well, use it as an **animation donor** (retarget its clips onto our generated meshes), not as our mech's look. Hold Synty's Mech Pack unless kr0 wants a kitbash crew where players assemble mechs from parts, since that pack's real strength is modularity, not motion.

## Generate vs buy

| Need | Buy | Generate (Scenario, costs from `metr0niks-scenario-models` study) | Pick |
| --- | --- | --- | --- |
| Crew mechs (Tim-o, Breaker, Runner, Support, Longshot) | Generic shapes, off-lore | Meshy draft ~60 CU, Tripo P2 polish ~220 CU, rig 20 to 40 CU, library motion ~32 CU per move | Generate: they are the game's face and already have canon sheets |
| Government units | Generic red repaint | Same route from canon sheets (police walker, sniper, Bulwark...) | Generate |
| Walk, run, turn, death clips | Mech Constructor, Quaternius | Meshy library motion, Uthana text-to-motion (~208 CU/clip) | Buy or library; cheaper and better weighted |
| City blockout and background props | Kenney (free), Synty | Meshy props ~60 CU each | Buy for blockout, generate hero props |
| Isometric sprites | Pixel packs only | Clay-grid repaint ~4 CU per move per facing | Generate, only if kr0 picks a 2D iso game |

## Cross-cutting risks

- **"No AI" clauses.** Several itch.io packs forbid AI use. We feed images to Scenario and Tripo, so any such pack must never enter a generation prompt or reference slot. Track the licence per asset in `art/` metadata if we buy.
- **Asset Store EULA.** Art assets ship in commercial and multiplayer games under the standard licence; "Extension" assets (shaders, editor tools) need a seat per person who installs them ([EULA FAQ](https://assetstore.unity.com/browse/eula-faq)).
- **Look drift.** Packs pull the game toward "a Synty game". The ink shader and our canon colours must override them, or the pack stays in the blockout layer.
- **Scale and rig.** Packs assume human-scale or 2 to 4 m robots; ours are 8 m with torso aim. Check bone layout before buying.
- **Unity 6.6 / URP 17.6.** Most packs list Unity 6.0 and URP; Synty needs material conversion.

## kr0's itch.io collection (read 4 November 2026)

kr0 curated 45 packs at https://itch.io/c/8439641/kr0niess-collection. Every page below was fetched and its licence, AI disclosure and contents read on 4 November; prices are the itch minimums that day. kr0's Unity Asset Store "save for later" list needs kr0's login, so it is **not reviewed yet** (see the end of this section).

### Verdict on the collection

The collection says more about where kr0's taste is going than any search did: it is mostly **3D low-poly cyberpunk** (Neon City, Quaternius Downtown, monogon voxel, CircuitForms mechs) and **pixel or pre-rendered isometric cyberpunk** (PVGames Cyber City, Cyber Streets). One family stands out: **CircuitForms by jimmys7777** is a modular, rigged, animated mech system with a **baked inverted-hull outline**, which is the closest thing to our ink line on any store, it is free at its core, human-made, and licensed for commercial use. It is the first pack worth putting under our ink shader. For a world, **Quaternius Downtown City MegaKit** (CC0) and **Neon City** (Unity 6, URP 17, $19.99) are the two 3D bases that fit our current Hardlight camera; **PVGames Cyber City** is the only isometric world big enough to make a whole game from, but it is pre-rendered 2D and would mean a different game.

### Mechs and units (direction 2)

| Pack | Price | Licence | What it is | Fit and risks | Call |
| --- | --- | --- | --- | --- | --- |
| [CircuitForms Mech_00](https://jimmys7777.itch.io/mech-00) / [Mech_00 OutlineFree](https://jimmys7777.itch.io/circuitforms-mech-00-clean) | Free (name your price) | Commercial use, may modify, no resale or redistribution, credit optional. Human-made models, rigs and animations (an LLM only helped the swap script) | 6 body sets, 15 attachments, 2 weapons; generic (non-Humanoid) rig with **attachment bones**; 31 clips (idle, walk, strafe, run, crouch-walk, jump, shoot L/R, shoulder shoot, melee, hit, die), root and in-place; palette textures; Unity body-swapper script. Mech_00 has a baked outline, OutlineFree is clean | **Best fit in the whole research.** Outline plus flat palette is one step from our ink look; swapping the palette gives crew pink/cyan and government red with no repaint. Small chunky robot proportions: needs an 8 m scale and our silhouettes (Tim-o's round torso) to read as Metr0niks. Check the rig allows torso aim separate from legs | **Test first** |
| [CircuitForms Mech_01 Scrap Tech](https://jimmys7777.itch.io/circuit-forms-mech-01-scrap-tech) | $6.30 | Same as above, "no generative AI of any kind" | 3 more body sets (S/M/L), melee weapons, 5 guns, modules, armour, jetpack, missile pods | "Scrap tech" matches the crew's salvaged shape language. Expansion: needs Mech_00 | Buy if Mech_00 passes |
| [CircuitForms Mech_2H](https://jimmys7777.itch.io/circuitforms-mech-2h) | $4.20 | Same | 3 two-handed weapons, 11 clips, with upper-body layered clips (UB_*) | Layered upper-body clips are exactly what torso aim needs. Melee-heavy; our crew shoot | Maybe |
| [CircuitForms PSys_00](https://jimmys7777.itch.io/circuitforms-psys-00) | $8.40 | Same; code AI-assisted | Wings, boosters, flame VFX, flight clips | Matches Shift jet dash and Space boost (kr0, 2 Nov) | Buy if Mech_00 passes |
| [CircuitForms Wheelo_00](https://jimmys7777.itch.io/circuitforms-wheelo-00) / [Wheelo_01](https://jimmys7777.itch.io/circuitforms-wheelo-01) | Free / $6.30 | Same | Unicycle cube robot, skinned, 4 (free) or 12 clips with shoot, bite, hit, die | A cheap enemy body; not in our roster today (riot drone, walker, sniper, Tick, Bulwark, Warden) | Hold |
| [Stylized Sci-Fi Mech Robot (RetroStyle Games)](https://retrostylegames.itch.io/stylized-sci-fi-mech-robot-asset) | Free | "Royalty free"; full terms not on the page, check the readme | One mech, 26k tris with LOD, rigged, idle, walk, landing, death; Unity package; made for isometric | Single painted underwater-themed mech, few clips; a scale and camera reference, not a system | Reference only |
| [IRIS-01 drone](https://fran-zerogame.itch.io/game-ready-low-poly-sci-fi-drone-iris-01) | Free demo / paid 2K | **CC BY 4.0: credit required** | 1,472-tri drone, PBR, FBX/BLEND | Could be a riot drone blockout; PBR look, credit line | Hold |
| [Free Voxel Dystopian Characters (monogon)](https://maxparata.itch.io/voxel-dystopian-characters) | Free | **CC BY-ND 4.0: credit, and no derivatives** | Voxel people | No-derivatives means we may not recolour or re-ink them; voxel is the legacy look | Skip |

### World, city and isometric (direction 1)

| Pack | Price | Licence | What it is | Fit and risks | Call |
| --- | --- | --- | --- | --- | --- |
| [Quaternius Downtown City MegaKit](https://quaternius.itch.io/downtown-city-megakit) | Free | **CC0** | 300+ modular pieces for Boston/NYC-style city blocks; Unity, Godot, Unreal | Clean modular base; the ink shader can own it fully; no licence risk at all. Modern US city, so Chinglish signs, neon and grime come from us | **Use as blockout** |
| [Neon City Low Poly Cyberpunk (Anras)](https://anras.itch.io/neon-city-low-poly-cyberpunk-pack) | $19.99 | Commercial use, no resale or redistribution | 125 prefabs: 19 buildings each with a **destroyed** version, 45 props, rubble, 17 robots (1 rigged), 6 characters (2 rigged: walk, run, fire), armoured truck, 3 turrets; one URP Lit material, 1 unit = 1 m | Built for Unity 6 and URP 17, our exact stack. Destroyed variants suit mech fights. Published 3 November 2026: no reviews yet | **Strong second** |
| [Voxel Cyberpunk Street (monogon)](https://maxparata.itch.io/voxelcyberpunkstreet) | Free sample, €16.95 to €59.95 | Licence on the store page (check) | 380+ voxel props, FBX, Unity package in the Dev tier | Voxel is the legacy Grime Micro look (kr0: keep the prototypes apart) | Skip for Hardlight |
| [PSX Industrial Area (Bowley3D)](https://bowley3d.itch.io/psx-industrial-area-pack) | Free / $1 | Commercial ok, no redistribution, credit optional | 4 buildings plus yard props, FBX | Tiny; PSX textures we would strip. Cheap industrial props | Optional |
| [Low Poly Vehicle Mega Pack (amaraha)](https://amaraha.itch.io/16-cars) | $1 | **CC BY-ND 4.0** | 16 cars incl. police, SWAT, ambulance | No-derivatives blocks recolouring police to State red | Skip |
| [PVGames Cyber City](https://pvgames.itch.io/cyber-city-core-tiles): Core $14.99, [Industrial](https://pvgames.itch.io/cyber-city-industrial-sector-tiles) $7.19, [Silver Strip](https://pvgames.itch.io/cyber-city-the-silver-strip) $7.19, [R&D](https://pvgames.itch.io/cyber-city-rd-tiles) $7.19, [Outskirts](https://pvgames.itch.io/cyber-city-outskirts-tiles) $4.79 | ~$41 for all five (or the RPGTools bundle) | PVGames standard licence (check the readme); Core says no generative AI | ~14,000 pre-rendered 3D isometric tiles, inside and out | The largest and most consistent isometric cyberpunk world anywhere. But it is a 2D isometric RPG look (soft rendered 3D), not ink; the author cannot share the 3D sources, so it cannot be re-inked or re-angled | Only if kr0 picks 2D isometric |
| [PVGames Cyber City Backgrounds](https://pvgames.itch.io/cyber-city-backgrounds) | Free | PVGames licence | 79 backgrounds, **AI-generated** and hand-edited | Fine as mood reference; avoid shipping AI art we did not make | Reference only |
| [Cyber Streets Isometric (philtacular)](https://philtacular.itch.io/pixel-art-tileset-isometric-cyber-streets) | $7.49 | Commercial ok; forbids AI, crypto, NFT, web3 use | 32x32 isometric pixel tiles, Aseprite source | Pixel art, and the no-AI clause keeps it out of Scenario | Skip |
| Pixel backgrounds and sprites: [Arludus backgrounds](https://arludus.itch.io/2d-pixel-art-cyberpunk-backgrounds), [Stray Paws](https://meowsterpiece-07.itch.io/stray-paws), [City Ruins](https://free-game-assets.itch.io/city-ruins-pixel-art-background-pack), [Billboards](https://free-game-assets.itch.io/free-billboards-and-advertising-pixel-art), [Animated ads](https://free-game-assets.itch.io/animated-ads-cyberpunk-pixel-art), [Townspeople](https://free-game-assets.itch.io/free-townspeople-cyberpunk-pixel-art), [Crimson Syndicate](https://lunascra.itch.io/crimson) | Free to $2.70 | Commercial ok, no resale (Crimson's free sample needs credit) | Side-on parallax and small pixel sprites | A 2D side-scroller or pixel look; nothing for a 3D ink game except billboard content ideas | Skip |

### UI, icons, VFX, audio and concept art

| Pack | Price | Licence | Notes | Call |
| --- | --- | --- | --- | --- |
| PIKU cyberpunk UI ([HUD](https://pikurtv.itch.io/cyberpunk-hud-ui-kit), [inventory](https://pikurtv.itch.io/cyberpunk-inventory-equipment-ui-kit), [skill tree](https://pikurtv.itch.io/cyberpunk-skill-tree-ability-bar-ui), [hacking terminal](https://pikurtv.itch.io/cyberpunk-hacking-terminal-ui-kit), [mission log](https://pikurtv.itch.io/cyberpunk-mission-log-data-files-ui-kit), [weapons icons](https://pikurtv.itch.io/cyberpunk-weapons-implants-consumables), [ability icons](https://pikurtv.itch.io/sci-fi-ability-skill-icons)) | $1.33 to $2 each, ~$12 all | Commercial ok, no resale; **AI-assisted graphics** | Gunmetal, cyan, violet glossy UI: the generic cyberpunk look, not ink on paper, and kr0 already picked UI layouts (2026-11-03 marks). Useful as wireframe reference for the hacking terminal (Netsight) and skill tree (Netsight upgrades) | Reference only |
| [Pixel-Banner sci-fi icons](https://pixel-banner.itch.io/sci-fi-tools-and-resources-icons-pixel-art), [components](https://pixel-banner.itch.io/sci-fi-components-icons-pixel-art) | $2.88 each | Commercial ok, no resale | 32x32 pixel icons | Skip |
| Mallowmouse [food](https://mallow-mouse.itch.io/world-table-400-food-cooking-assets) and [medical/tech](https://mallow-mouse.itch.io/medical-tech-400x5) icons | $0.49 each | Commercial ok; AI-assisted | Cozy rounded vector; wrong tone. Nutrient+ items aside, skip | Skip |
| [SF Scan VFX (domontypef)](https://domontypef.itch.io/sf-scan-vfx) | $2.70 | Commercial ok, edits and recolour allowed; procedurally rendered PNGs | Sweep, detect, lock-on sequences in cyan/amber/violet, 512 px, 30 fps | Netsight scan and lock-on cue; recolour to our cyan. Cheap and allowed | **Buy** |
| [99 Procedural Materials Vol. 2 (JulioVII)](https://juliovii.itch.io/99proceduralvol02) | $2.79 | Royalty-free, no resale | PBR 4K plus Substance sources | We are moving away from PBR detail; skip unless the tech-artist wants grunge masks | Hold |
| [Free Shooter Synthwave Music Pack (alkakrab)](https://alkakrab.itch.io/free-shooter-synthwave-music-pack) | Free | "100% copyright free", human-made; confirm terms in the download | 8 synthwave tracks | kr0 asked for fun synthwave (2 Nov). Temp music or a fallback for the Scenario soundtrack | **Use as temp** |
| [DEADKEY terminal and CRT sounds](https://godboyhappy.itch.io/deadkey-terminal-crt-interface-sounds) | $0.99 | Commercial licence included; synthesised by hand-written DSP, no AI | 318 UI and terminal sounds, 11 loops | Netsight and garage UI sounds for a dollar | **Buy** |
| [Cyberpunk Character Stockart Megapack (dieselshot)](https://dieselshot.itch.io/cyberpunk-character-stockart-megapack) | $20 | Stock-art licence (check) | 123 painted 2500x3000 character pieces | Portrait style for briefings; not our ink style; check whether game use is allowed | Hold |
| [Science Fiction Character Deck A (slothhoffman)](https://slothhoffman.itch.io/sfcda) | $10 | **CC BY-NC-ND 4.0: not for commercial use** | Painted portraits | Cannot ship | Skip |

## kr0's Unity Asset Store list (read 5 November 2026)

kr0's public list https://assetstore.unity.com/lists/saved-assets-2476082503840 has 40 packs. Every page was opened on 5 November (two ProtoFactor pages timed out: SCI FI Robots Pack Vol 1 and Explosive Spider Bot; they share the ProtoFactor notes below). All are under the **Standard Unity Asset Store EULA, Single Entity**: fine to ship in a commercial, multiplayer game, one licence for kr0's company; no AI clauses. Our stack is Unity 6000.6.5 with URP 17.6.

### Verdict on the list

The list is almost all **realistic PBR military mechs** (ProtoFactor, Denis Daraban, Shumn1y, Mikael Art) plus mech audio. Two packs change the shortlist:

- **FRAME Project (LPSF, $60)** is the best **animation library** for a player mech in either list: 388 clips with start, loop and end parts, including **jet slide on the ground and flight**, which is exactly kr0's Shift jet dash and Space boost. Modular armour plates over one frame, cockpit, Blender rig source, Unity 6000.5 URP. Risk: one armour set, one weapon type, two ratings, PBR look.
- **ProtoFactor singles ($30 to $35 each)** are the best **enemy donors**: generic rigs with many clips (Droid-OII 103, Mining Mech 54, Light Biped Mech 33, Quadroid 32, Quadraped Mech 24, all with root-motion variants), quadrupeds for the Warden and police walker gaits, and an **Anti Riot Droid** in Mega Pack Vol 3 that matches our riot drone. Their symmetric military design already fits the government shape language. They are 17k to 40k tris with 4K PBR, URP only, so the ink shader must ignore their textures. Buy singles, not the $350 to $400 mega packs, until one passes the ink test.

Everything else is a hold or a skip; audio is worth a short list for the music and sounds thread.

### Mechs and units

| Pack | Price | Unity / URP | Rig and animation | Fit | Call |
| --- | --- | --- | --- | --- | --- |
| [FRAME Project (LPSF)](https://assetstore.unity.com/packages/package/404660) | $60 | 6000.5.3, URP only | 388 clips (walk, run, jet slide, flight, fire), start/loop/end; Blender rig | Player-mech motion donor; modular plates suit crew salvage | **Test** |
| ProtoFactor singles: [Light Biped Mech](https://assetstore.unity.com/packages/package/187021), [Light Assault Mech](https://assetstore.unity.com/packages/package/284257), [Quadraped Mech](https://assetstore.unity.com/packages/package/187020), [Light Quadruped Mech](https://assetstore.unity.com/packages/package/298812), [Quadroid](https://assetstore.unity.com/packages/package/304859), [Droid-OII](https://assetstore.unity.com/packages/package/212187), [Mining Mech](https://assetstore.unity.com/packages/package/189951), [Light Mining Mech](https://assetstore.unity.com/packages/package/293735) | $29.99 to $34.99 | 6000.5.1, URP only (Built-in materials to upgrade) | 23 to 67 bones, 13 to 103 clips, root-motion variants; Quadroid ships a split-into-pieces model for death explosions | Government enemies; quadrupeds for walker and Warden gaits | **Buy one to test** (Quadroid or Light Biped) |
| ProtoFactor bundles: [Robots Pack Vol 2](https://assetstore.unity.com/packages/package/212188) $129.99 (8 units), [Mega Pack Vol 2](https://assetstore.unity.com/packages/package/186888) $349.99 and [Vol 3](https://assetstore.unity.com/packages/package/298914) $399.99 (30 characters each, Vol 3 has Anti Riot Droid, Scout Droid, Heavy Battle Armor), Robots Vol 1, Explosive Spider Bot, [Hover Freight Train](https://assetstore.unity.com/packages/package/251428) $39.99 | as above | as above | Many aliens and creatures we would never use | Only after a single passes |
| [Modular Sci-Fi Robots, Quadruped S (RadialMoon)](https://assetstore.unity.com/packages/package/414976) | $9.99 | 2022.3, Built-in and URP | 13 parts, 80 builds, 15 clips; a **Torso_Yaw bone** for independent aim | Small low-poly quadruped: Scuttler or Tick-sized enemies; cheap | **Buy to test** |
| [Fully Animated Low Poly Modular Robots (Juanpmh)](https://assetstore.unity.com/packages/package/312388) | $49.99 | 2022.3, URP | 10 robots from 60 parts, 17 clips, atlas colours | Same idea as CircuitForms, cartoon, paid | Hold (CircuitForms is free) |
| [POLYGON Mech Pack (Synty)](https://assetstore.unity.com/packages/package/262118) | $99.99 (updated Aug 2026) | URP | 104 parts, humanoid rig, no clips | As in the first section | Hold |
| [Sci-Fi Mecha Pack (Shumn1y)](https://assetstore.unity.com/packages/package/406962) | $329.99 | 6000.0, all pipelines | 7 mechs, 18 to 37 clips each, modular parts, 5 skins | Anime military look, 20k to 80k tris; expensive | Skip |
| [Battle Mech Pack (Mikael Art)](https://assetstore.unity.com/packages/package/270420) | $65.95 | 2021.3, all pipelines | 6 heavy mechs, rigged and animated, LODs | Realistic heavies; possible Bulwark/Enforcer reference | Hold |
| SuperBotPack Vol 1 to 4 and [Etasphera90](https://assetstore.unity.com/packages/package/415022) (Denis Daraban) | $300 to $400 per volume | 2022.3 / 6000.6, URP | 10 bots per volume; Etasphera90 44k polys, 15 clips | Realistic, heavy, expensive | Skip |
| [Hammer Battle Mech MK2 (OP3D)](https://assetstore.unity.com/packages/package/293030) | $25 | Built-in only | Walk and hatch only | Too few clips | Skip |
| [SteamPunk Spider Mech](https://assetstore.unity.com/packages/package/234112) | $24.99 | Built-in only | Simple IK rig | Wrong theme and pipeline | Skip |
| [Mech Robot Set 3 (PolyAnarchy)](https://assetstore.unity.com/packages/package/81306) | $25 | 2017 | Not read (page had no details) | Old | Skip |
| [Low Poly Scifi Turrets](https://assetstore.unity.com/packages/package/107425) | $4.99 | 2017 | 7 animated turrets | Cheap rooftop or Bulwark turret blockout | Optional |

### Systems and world

| Pack | Price | Notes | Call |
| --- | --- | --- | --- |
| [Mech Combat Kit (VSXGames)](https://assetstore.unity.com/packages/package/164854) | $50 | A code template: rigidbody mech controller with foot IK, jetpack, loadouts, cockpit and third-person cameras. Our deterministic Sim and netcode already own movement and loadouts, so it would fight our architecture | Reference only (foot IK) |
| [Fantastic City Generator](https://assetstore.unity.com/packages/package/157625) | $300 | Click-to-generate low-poly city with traffic | Skip: our district generator does this |
| [Rubble and Debris Modular Set](https://assetstore.unity.com/packages/package/116330) | $19.99 | 4K PBR rubble, LODs, URP | Optional dressing for destroyed streets |
| [Sci-fi brain infographics UI](https://assetstore.unity.com/packages/package/257833) | $9.99 | Promo-video graphics | Skip |

### Audio (for the music and sounds thread)

| Pack | Price | Notes | Call |
| --- | --- | --- | --- |
| [AAR Mech SFX](https://assetstore.unity.com/packages/package/294330) | $39.99 | Steps, boosters, tracks, weapons, mech HUD, **transformation** (Runner), 3 tracks | **Top pick** |
| [Sci-Fi Weapons Cyberpunk Arsenal (Shapeforms)](https://assetstore.unity.com/packages/package/183531) | $49 | 1,400 sounds, 50+ weapons, beams, shields, hit markers | Strong second |
| [Robot Movement SFX](https://assetstore.unity.com/packages/package/351114) | $15.99 | 261 servo and mech movement sounds | Good with AAR |
| [Cyberpunk synthwave game music pack (Cyberdog)](https://assetstore.unity.com/packages/package/253349) | $15 | 12 industrial synth tracks (combat, victory, defeat) | Temp or fallback music |
| [Cyberpunk SFX (Rumsklang)](https://assetstore.unity.com/packages/package/185006) | $4.99 | Small weapon-focused set | Cheap extra |
| [Advanced UI Sounds](https://assetstore.unity.com/packages/package/37340) | $35 | 928 UI sounds, 2016 | Hold (DEADKEY covers UI for $0.99) |
| [Quute UI](https://assetstore.unity.com/packages/package/312292) | $29 | Cute UI sounds | Skip: wrong tone |

## Combined shortlist (both lists)

1. **Player mech:** CircuitForms Mech_00 (free) for modular parts and the outline look; FRAME Project ($60) for jet-dash and flight motion.
2. **Enemies:** one ProtoFactor single (~$30) and RadialMoon Quadruped S ($9.99) as government rig donors.
3. **World:** Quaternius Downtown City MegaKit (free) and Neon City ($19.99).
4. **Feel:** SF Scan VFX ($2.70), DEADKEY ($0.99), AAR Mech SFX ($39.99).

Total to test everything: about $165, all in a lab copy, never in Hardlight until kr0 picks.

## kr0's shortlist (6 November 2026)

kr0 narrowed the Asset Store picks to 11 packs: https://assetstore.unity.com/lists/shortlist-483751d . Total about **$1,202**; the two SuperBot volumes are $800 of that.

| Pack | Price | Roster job it could fill | Notes | Phase |
| --- | --- | --- | --- | --- |
| FRAME Project | $60 | Crew mech motion; Enforcer (a mirror of a crew mech) | 388 clips incl. jet slide and flight | 1 |
| SCI FI: Quadraped Mech (ProtoFactor) | $29.99 | Police walker gait; Warden scaled to 28 m | 67 bones, 24 clips, 3 weapons | 1 |
| Modular Sci-Fi Robots, Quadruped S | $9.99 | Scuttler or Tick-sized enemies | Torso_Yaw bone, 80 builds | 1 |
| AAR Mech SFX | $39.99 | Steps, boosters, mech HUD, Runner transform sounds | Audio carries no look risk; hand to the music and sounds thread | 1 |
| SCI FI ROBOTS PACK VOL 1 (ProtoFactor) | $129.99 | Tick drone (Explosive Spider Bot), rooftop sniper (Mech Biped), drop pods (Landing Pod), orb drones | 9 robots; **includes the Explosive Spider Bot**, so the $14.99 single is redundant if this is bought | 2 |
| Battle Mech Pack (Mikael Art) | $65.95 | Bulwark and heavy government frames | 6 heavy mechs, all pipelines | 2 |
| SCI FI: Explosive Spider Bot | $14.99 | Tick drone | 18-bone Mecanim Generic, 9 clips; only if Robots Vol 1 is skipped | Drop |
| Etasphera72 (Denis Daraban) | $30 | One realistic bot | 45k tris, 16 clips, 4K PBR | Hold |
| SuperBotPackVol3 / Vol4 (Denis Daraban) | $400 each | 10 realistic bots each | Not a discount over singles like Etasphera72 ($30); highest polycount and the furthest from ink | Hold |
| Rubble and Debris Modular Set | $19.99 | Destroyed-street dressing | 4K PBR, LODs | Optional |

**Recommendation:** buy Phase 1 (about $140) plus the free CircuitForms Mech_00 from itch, run the ink-shader lab test on FRAME, the Quadraped Mech and Quadruped S, and only then Phase 2 (about $196). Hold the SuperBot volumes until a single Denis Daraban bot passes the same test. That keeps the first spend near 12% of the shortlist.

## Decisions for kr0 (on the Review Desk, Questions tab)

1. `q-art-direction-camera`: stay third-person 3D with the ink look, or test an isometric 3D camera.
2. `q-mech-pack-test`: buy kr0's shortlist in phases (Phase 1 about $140) and test each phase under the ink shader in a lab copy.

## kr0's answers (6 November 2026)

- `q-art-direction-camera`: Decide later. Each new pack gets its own scene first; the GDD and lore adapt once something works. Final art is still open; kr0 really likes ink so far.
- `q-mech-pack-test`: Not yet. Instead, one scene per pack, each in its own thread: FrameMechPrototype, ProtofactorPrototype, CircuitFormsPrototype and voxel2 (a voxel-heavy world with monogon's characters and kr0's itch voxel collection). No Quadruped S scene. Judge each as its own direction, not only by ink fit.
