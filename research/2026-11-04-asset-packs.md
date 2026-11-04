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

## Decisions for kr0 (on the Review Desk, Questions tab)

1. `q-art-direction-camera`: stay third-person 3D with the ink look, or test an isometric 3D camera.
2. `q-mech-pack-test`: approve a small buy-to-test of mech rigs (Quaternius free, Mech Constructor Heavy ~$14) in a lab copy.
