# Foundry: why it reads as a sunny toy town, not a dystopian mega factory (tech-artist, review)

Mode: review, read-only on code. No Unity run, no capture taken. Every number below comes from the code constants or was judged by eye on the captures listed.
Task: kr0 2026-11-24, "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside? For some of it."
Sim hash before (`git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum`): `da39a3ee…` (empty diff). No files edited except this report.

**What I compared**
- kr0's refs (not canon, used for direction only): `art/hardlight/refs/2026-11-24-megafactory-kr0/01-smog-skyline-pipes.jpg`, `02-enclosed-melt-hall-cranes.jpg`, `03-casting-floor-ladle-pour.jpg`.
- Canon: `art/levels/foundry-belt/canon/industrial-key-street-v1.jpg` (ASSET-093), `industrial-cooling-tower-v1.jpg` (ASSET-089), `kit-concept-a-jsr-district-v1.jpg` (ASSET-079, the kit's surface rule), `art/bible.md` (palette, State palette, works soot rust row), `art/style/hardlight-ink.md`.
- Game: `art/hardlight/playtest/2026-11-24-foundry-screencast/contact-sheet.jpg`, `2026-11-23-foundry-furnace/after/06,07`, `2026-11-23-foundry-fixed-map/01,03,05,07`.
- Code: `Runtime/Feel/HlLook.cs` (Day, Night, UndercityNight), `HlDayNight.cs` (FoundryDay, Dusk), `HlLookFog.cs` (HlFogRules), `Shaders/HlInkOutline.shader` (the day sky at lines 225-255), `Runtime/Dressing/BoardPalette.cs` (FlatBase, District), `Kit/FoundrySmoke.cs`, `Kit/FoundryHeroes.Bay.cs`, `Shaders/HlInkLit.shader` (additional lights), `Settings/{PC,Mobile}_Renderer.asset`.

## Verdict

The refs share four things. The game has none of them by day:

1. **The air is the subject.** In ref 01 the plant fades back in four value steps into teal-grey smog, and the sky is lower in value than the near metal. Ours is a clear blue sky with flat white cumulus and a cream sun disc (`HlInkOutline.shader` 233-253, `_HlDaySky`). That sky alone says "nice day". The Foundry day fog is 30 % of the night's (`HlFogRules.DayShare 0.3`) and the linear fog starts at 160 m (`FoundryDay.FogStart`), so at play range the air is clean.
2. **Value is dark, chroma lives only in heat.** In refs 02 and 03 about 80 % of the frame is under 30 % value, and the only saturated colour is molten orange and a few work lamps. Our Foundry streets are walls of flat, sunlit, saturated colour: brick `#c9573c`/`#cf5a36`, Transit teal `#13a3ad`, AwnTeal `#12c6c0`, mustard `#eab03a`, Indigo `#3550c0` (`BoardPalette.FlatBase`/`District`), lit by a 1.15 key with 0.46 ambient. The JSR mass rule (ASSET-079 A) is canon, but it was drawn for a crew street. At these values the industrial zone reads as a playground.
3. **The sky is occluded.** In the refs, pipes, crane runways, catwalks, ducts and trusses cross over the viewer at every depth. Our streets are 24 m or wider with open sky above, and the one overhead piece per view (the pipe run in 07, the crane gallery in 03) stays a single line.
4. **Scale comes from repetition and small things.** The refs repeat the same tank, stack, crane or duct 6 to 20 times, and they have railings, ladders, 2 m doors and people. Our kit places one of each hero, and between them sit wide empty 8 m slabs (`01-overview-from-south`, `05`). Nothing at human scale tells you the mech is 8 m.

There is also no inside. The one hall that opens to a street (`07-G-open-hall-frame.jpg`) is lit exactly like the street: full sun key on its back wall, a cyan-blue ceiling, the sky in its clerestory. It reads as a stage set, not a dark interior.

Night (`06`, contact sheet frame 3) is closer. Indigo air, sodium lamps, rain and an ember plume help. But the brick and teal stay bright under the night key, and the sky is navy, not smog. The Undercity's night (`HlLook.UndercityNight`: near-black teal air, LutKind 1, a contrast add) is already closer to ref 01 than the Foundry's night is.

## Layer table (game capture vs refs/canon)

| Layer | Refs / canon (ASSET-093) | Game today | Verdict |
| --- | --- | --- | --- |
| Line | Heavy ink on masses, thin on lattice and pipes; far planes lose line | Holds (WorldLineWeight 1, far fade). Far masses keep strong ink, so the backdrop pops forward instead of sinking | Pass; tie far line fade to smog depth (finding 2) |
| Tone | Two bands, dark mid, hot highlights only near fire | Sun key 1.15, a bright lit band on every street wall, a light shadow tint (0.86, 0.86, 0.89) | **Fail**: too high-key |
| Texture | Soot, grime streaks, grates, rails | Kit grime steps; the floor is big clean 8 m slabs; few grates or rails at play camera | Partial |
| Paper | Cream shows through (our style) | PaperTint 0.2 by day lifts every dark toward cream: the opposite of a smog day | Fail in the Foundry (lower it) |
| Colour | Teal-grey smog, gunmetal, rust, fire orange; crew pink/cyan and State red as the only accents | Sky blue, white cloud, brick, teal, mustard, royal blue: six full-chroma families at once | **Fail**: chroma is everywhere, so the crew and State colours lose their job |
| Atmosphere | 3-4 depth layers of haze, height smog, steam at ground, plumes on many stacks | DayShare 0.3; no height-free distance haze (the Undercity has `UcHaze*`, the Foundry does not); 2 hero plumes + vapour, 32 puffs | **Fail** (biggest cheap win) |
| Light | Few hot sources, pools of orange on dark floors, god rays through dust | Sunlit everywhere by day; at night sodium cones and pools (HlLookFog) and window glow | Fail by day, partial by night |
| Scale | Repetition, overhead layers, human props | One-off heroes, open sky, empty slabs | Fail |
| Inside | Enclosed hall, ceiling lost in dark, cranes overhead, molten floor | None; the open hall is lit like outside | Missing |
| Motion | Steam drift, sparks, crane travel, pour | Smoke drift, rain at night; no sparks, no moving crane, no steam vents | Partial |

## Ranked findings (impact on "reads as a mega factory" per cost)

### 1. A smog day key for the Foundry (S, tech-artist, 0 GPU)
- **Refs:** ref 01, and the canon key art's grey-teal day-for-night.
- **Game:** `HlDayNight.FoundryDay` (HlDayNight.cs 67-78), plus the cumulus and sun disc drawn whenever `_HlDaySky.x > 0` (HlInkOutline.shader 233).
- **Cause:** the Foundry day is an "overcast industrial day" tuned for legibility (fix round W). It is still high-key, the sky keeps the ASSET-063 avenue cumulus, and the fog is thin.
- **Change** (a new `HlDayNight.FoundrySmog` LookValues, or retune FoundryDay behind `LookProfile.FoundrySmog`):
  - FogColor `(0.36, 0.42, 0.42)`, a teal-grey around `#6a7676`. FogStart 160 → 60, FogEnd 720 → 360.
  - SkyTop `(0.30, 0.36, 0.38)`, SkyBottom `(0.52, 0.55, 0.52)`. Background = SkyBottom.
  - Key `#e8dcc4` (Bone) at 0.75 (from 1.15). Ambient `(0.30, 0.33, 0.34)`.
  - ShadowTint `(0.62, 0.66, 0.70)`. PaperTint 0.2 → 0.1. Grade `(0.40, 1.05, 0.92, 0.04)`: more S-curve, less saturation and gain, less lift.
  - Saturation -15 (the Volume). Haze stays at 0.06 and Lobes 0.
  - Add a `_HlDaySky` cloud switch: push `x = 0` when foundry-smog is on, so no sun disc and no cumulus. Swap in a smog band instead: reuse the night path's FBM `w` as low grey-brown streaks, with no new noise. One float on an existing global, and one `if` that already exists.
  - Raise `HlFogRules.DayShare` for the Foundry: 0.3 → 0.7.
- **Cost:** 0 ms, 0 passes, 0 variants (globals and Volume values that are already written every frame).
- **Risk:** readability at fight range. NearCap 0.25 to 100 m still holds, so a unit at 60 m keeps about 75 % contrast. The crew pink and cyan get *more* readable against grey. The Uplink beam and relay beams need a check against a lower-value sky (they are emissive, so they should win). Pin it with `HardlightStreetFogTests` (the cover at 60 m) and the existing look tests.
- **Note:** the night blend is sim-driven (`Raid.NightBlend`), so this is a view-only change.

### 2. Distance haze and a repeated far plant on the skyline (S shader + M art, tech-artist + art-director)
- **Refs:** ref 01: banks of tanks, 6+ stacks and 3 cooling towers, each layer lighter and greener.
- **Game:** heroes stand out at full ink against a clean sky, and past the map edge there are grey boxes (`01-overview-from-south`). The Foundry has no `HazeAt` term. The Undercity got one in S4 (`HlFogRules.UcHazeMax 0.78, UcHazeStart 140, UcHazeDensity 0.0028`).
- **Change:**
  - (a) Give the Foundry the same height-free haze: `FdHazeMax 0.7, FdHazeStart 120, FdHazeDensity 0.004`. It reuses the Undercity code path in `HlStreetFog.shader` (the shader twin already exists). Tie the far ink fade (`_HlHighFog`/WorldSilInkTo) to it so far masses lose line weight as they sink.
  - (b) Paint a Foundry skyline ring on the painted skyline band (the `HlInkOutline` look-7 mid band) in three layers: far stacks with plumes, tank banks, cooling towers, ref-01 silhouettes in ink. Art-director paints it as a flat ink strip (Gemini/Scenario plus a cleanup pass). It ships as one texture in the existing band.
- **Cost:** (a) ~0.02 ms (a few ALU in the existing full-screen fog pass), 0 draws. (b) one 4096 x 512 texture, about 1-2 MB compressed on web, 0 draws.
- **Risk:** the haze also eats the heroes. The cooling tower at 400 m+ gets about 0.6 cover, so it becomes a silhouette (good, that is ref 01). The blast furnace flare must stay emissive above the haze. The fog has an `Extinction 0.8` term for that.

### 3. Foundry kit chroma down: soot the masses, keep the colour roles (S-M, tech-artist; art-director wording, kr0 call)
- **Canon:** ASSET-079 A says one flat colour per mass, a thick outline, crew tags as the hero colour. The bible already gives the works soot rust `#643834` (kr0 2026-11-23, option B). The refs have no saturated walls at all.
- **Game:** the kit passes through `BoardPalette.District`/`FlatBase` unchanged. Brick `#c9573c`, Transit `#13a3ad`, AwnTeal `#12c6c0` and Ochre `#e4a836` all sit at full chroma under a bright key.
- **Change:** a Foundry district map in `BoardPalette` (like the Undercity's dark map at lines 121-146), so the kit keeps its flat masses at lower chroma and value:

  | Role | Now | Foundry soot |
  | --- | --- | --- |
  | Brick | `#c9573c` / `#cf5a36` | `#7a4636` |
  | Transit / Slate | teal | `#3f5f66` (oxidised steel) |
  | AwnTeal | `#12c6c0` | `#3c7a78` |
  | Ochre (mass) | `#e4a836` | `#8a6a3a` |
  | Indigo | `#3550c0` | `#3a4058` (gunmetal-blue) |

  Keep full Ochre `#eab03a` **only** on hazard trims, crane bridges and stripes, the industrial accent in ref 02's yellow railings. Crew tags, pink/cyan neon and State red stay untouched, so they become the only loud colour, which is what the pillar "colour says whose street this is" wants.
- **Cost:** 0 GPU (vertex colours chosen at build time).
- **Risk:** this changes a canon look. It is an art-direction call, not mine. I propose wording for the art director (below) and a `LookProfile.FoundrySoot` toggle so kr0 can A/B it. Tests that pin kit colours (`HardlightKitLookTests`, `FoundryHeroes.Shades`) need the new map listed.

### 4. One melt hall: a roofed interior on the route (L, architect + implementer + art-director/Blender + tech-artist)
This is kr0's question. Yes: one big hall the route passes *through* buys more "mega factory" than anything outside. Ref 02 can only exist indoors.
- **Where:** the Convoy furnace gate already has a "covered furnace bay" (GDD-D183, round 1b). Extend it into a 60-80 m wide, 120-200 m long, 40-60 m tall melt hall that both Convoy and Uplink routes cross (an architect and map call in `Resources/Maps/foundry.json`). Alternative: use the slice D assembly bay shell (`FoundryHeroes.Bay.cs`, 60 x 120 m, eave 73 m, a gantry crane at 65 m) as a reference, but on the playable side of the water.
- **Gameplay owner questions (not mine):**
  - Is the roof voxels (it blocks jets, drones, Netsight and the pod drop), or a view-only roof with a voxel ceiling plane?
  - The chase camera needs a ceiling clamp or a roof cutaway.
  - Netsight's top-down view must hide or dither the roof.
  - These touch `Gen/`, `ChaseCamera` and Netsight, so they go to the architect for the full crew.
- **Look contents** (findings 5-8 detail them): a dark interior, molten pools, skylight shafts, a crane row overhead, wall ducts and catwalk layers, steam and sparks.
- **Assets (Blender, kr0 kit + the Foundry blender sets `art/hardlight/kit/foundry/blender/{cranes,pipes,works,props}`):**
  - hall shell modules: 15 m bay column + truss, sawtooth/monitor roof segment with skylight strip, wall duct panel, catwalk run with railing, stair, ladder
  - a ladle (open and pouring), a ladle car on rails, a tundish / runner channel, an arc-furnace pot with a roof-lid, a slag pot
  - a bridge crane with a hook block
- **Budget:** about 6k tris for the shell modules and 8k for the hero pieces, merged per hall like the bay (`BayMaxTris 6000`). This fits the bay's pattern: one mesh, kit F and glow materials, no new material.

### 5. An interior light model: box volumes that switch off the sky (M, tech-artist)
- **Refs:** ref 02 and ref 03. Inside, the sun key does not exist. Light comes from below (molten orange), from skylight shafts (cold white), and from a few work lamps.
- **Game:** `HlInkLit` lights everything with the main key and the scene ambient. Interior darkness from shadows alone will not work: the shadow distance is 50 m (`PC_RPAsset`/`Mobile_RPAsset m_ShadowDistance 50`), so a 60 m roof would not darken a hall seen from the street, and the web quality cannot afford more.
- **Change:** a global `_HlInterior[4]` (box centre, half-size and yaw, plus a 4 m soft edge) set by the district view from the map's hall rects. In `HlInkLit` and `HlGround.hlsl`, inside a box:
  - key × `InteriorKey 0.08`; ambient → `InteriorAmbient (0.10, 0.09, 0.11)`; shadow tint → warm `(0.42, 0.30, 0.26)`
  - window/neon glow untouched
  - the fog pass, inside: colour → warm smoke `(0.22, 0.15, 0.12)`, density × 2, start 10 m
  - outline colour unchanged, so the ink still reads, and actors keep their rim and actor line (the `ActorLayer` path) so mechs read in the dark
  - add an "inside" ease on the camera too: when the camera is in a box, the Volume's PostExposure goes -0.3 and bloom intensity +30 %, the way the Undercity's night already drives the Volume
- **Cost:** 4 box tests per pixel in two shaders: about 0.03-0.05 ms at 1080p. 0 passes. 0 new keywords (a loop over a count of 0-4 globals; with count 0 the branch is uniform).
- **Risk:** light bleed at the box edge where a wall is thinner than the soft edge (keep the edge inside the walls). The Undercity and other districts set count 0. Needs an EditMode test for the box math (`HlInterior.Inside(p)` C# twin, the same pattern as `KitWindowOn`).

### 6. Hot light sources: molten pools, open furnace mouths, pours (M, tech-artist + Blender)
- **Refs:** ref 03 (the pour, the glowing ring at the arc furnace) and ref 02 (orange pools at floor level, read from above).
- **Game:** the hot sources are the flare, the monitor and the furnace rings, all small and far (my 2026-11-23 review measured the flare at 14 x 8 px at 1080p). The slag vat hazards (GDD-D163) are the only molten things on the street.
- **Change:**
  - Emissive slag channels and runner troughs in the floor (glow material, vertex HDR as `KitMeshes.GlowVertex`) inside the hall and along the furnace road.
  - Fake light pools: reuse HlLookFog's lamp pool quads (`PoolLong 11, PoolShort 7, PoolGain 0.6`) with a molten colour `#ff7a1e` core `#ffd08a`, radius 12-18 m, a slow 0.3 Hz flicker.
  - A rising heat column card (HlSmoke ember path) over each pool.
  - No real point lights. The web renderer is Forward with 4 per-object lights (`Mobile_Renderer m_RenderingMode 0`, `m_AdditionalLightsPerObjectLimit 4`), and the spill lights are already spent on neon.
- **Cost:** pools are additive quads. At 12 pools of ~15 m on screen, overdraw is about 0.1-0.2 ms on desktop. On web, cap at 8 pools (the same pattern as `MaxHalosWeb`).
- **Risk:** bloom flooding inside a dark hall. Use the post's bloom threshold (1.05 by Dusk values) and keep pool HDR under 1.6.

### 7. An overhead layer over every street: pipe racks, conveyors, cable trays, catwalks (M, art-director/Blender + map owner)
- **Refs:** ref 01 (giant pipes), ref 02 (catwalk layers), canon ASSET-093 (the pipe run 12 m up is "the first scale cue").
- **Game:** one pipe run and one crane gallery cross a street. The rest is open sky.
- **Change:**
  - A rule in the map/kit plan: a crossing every 30-50 m along each main street at 10-16 m (above jet height rules? the architect checks perch and jump lines), alternating pipe rack (2-4 pipes), conveyor gallery and cable tray.
  - Pipe bundles running along building tops (stepping down and turning: the Kowloon accretion idea, but for industry).
  - The P2 pipes and P3 conveyor Blender sets exist. They need more variants (bends, a T, a riser, an expansion loop, a valve cluster) so the repeats do not read as copies.
- **Cost:** about 400-800 tris a crossing, merged into the kit mesh. 0 materials. The web kit-mesh budget is +3 MB total (the Undercity is already over at 5.6 MB), so reuse pieces and never author unique ones.
- **Risk:**
  - Gameplay: view-only overheads at jet height make shots and jets pass through pipes. Keep them view-only above 14 m, or make them voxels (implementer, hash move).
  - The chase camera clipping into them. `HlLook.SeeRadius` fades actors near the lens, not world. A world see-through near the lens may be needed (the existing `SeeKeep` pattern).

### 8. Repetition and cranes: rows, not single heroes (M, art-director/Blender + tech-artist)
- **Refs:** ref 02 (four identical ladle cranes on one runway, the same stacks repeated) and ref 01 (rows of tanks and stacks).
- **Game:** one gantry crane (the bay), one blast furnace, one cooling tower group.
- **Change:**
  - Inside the hall, a runway with 3 bridge cranes (the bay crane mesh, `CraneTris 1000` each), one moving slowly on a sim-free view clock (`_HlSkyT`, so co-op machines match).
  - Outside, rows: a tank bank of 6-8 identical tanks, a row of 4-6 stacks with plumes (FoundrySmoke `SmokePuffs` spread over more sources at fewer puffs each; `MaxPuffs 96` holds it).
- **Cost:** about 3k tris for cranes. Smoke stays at 2 draws (`FoundrySmoke.Draws`).
- **Risk:** a moving crane must not look like a gameplay hazard. Keep it high and slow.

### 9. Human-scale detail so the 8 m mech reads small (M, Blender + implementer for placement)
- **Refs:** ref 03 (workers, a forklift, railings, floor grates, 2 m doors) and canon ASSET-093 (the people in yellow coats beside the mech).
- **Game:** doors and shutters are mech-scale. There are no railings, ladders, people or small vehicles. The floor is large slabs.
- **Change:**
  - A props set: railings on every roof edge and catwalk, wall ladders, personnel doors (2.4 m) beside bay doors, floor grates and trench covers (the F1b ground already has the atlas cells; raise their density near halls), forklifts, ladle cars, gas cylinder racks.
  - Optional: State worker silhouettes as flat ink cards, static and tiny, only in the hall. Ask kr0, because people in a combat zone are a fiction question.
- **Cost:** tiny tris, but many instances. Merge by block into the kit mesh as the Undercity props do.
- **Risk:** clutter on the cover read. Keep it off the lanes `KitCover` uses.

### 10. Steam, sparks and motion (S-M, juicer)
- **Refs:** ref 03 (sparks off the pour), ref 01 (smoke everywhere), canon ASSET-093 (steam at the street).
- **Change:**
  - Low steam vents at pipe racks and trench grates (FoundrySmoke `Vapour` kind at ground, 4-6 puffs each).
  - Spark showers at pour points and furnace mouths: a GPU-light particle system with additive dots, 40-80 particles, burst every 3-6 s.
  - A ladle pour cycle in the hall, view-only on the sky clock; it could later be the slag hazard tell.
- **Cost:** ~0.1 ms. On web, halve the counts (the `*Low` pattern).
- **Risk:** sparks must not read as weapon fire. Use orange-white (sodium family), never red, pink or cyan.

### Smaller items folded forward
- **Floor:** bias the F1/F1b ground atlas to scorched slab, chequer plate, rail band and drain cells inside and near the halls. The clean "slab A/B" cells read as a car park (`05`). 0 cost (a cell pick in `GroundPlan`).
- **Night:** move the Foundry's night toward the Undercity's: a darker teal-grey sky instead of navy, LutKind 1, ContrastAdd 6. The ember plume and sodium then carry it. S, 0 cost.
- **Works palette:** confirm option B (soot rust and gunmetal) is on in the build. The captures from 11-23/24 still show some teal on the furnace frame from some angles.

## Perf and web budget summary

| Change | GPU (1080p, desktop, estimate) | Web | Draws/materials | Memory |
| --- | --- | --- | --- | --- |
| 1 Smog key | 0 | 0 | 0 | 0 |
| 2a Haze | ~0.02 ms | same | 0 | 0 |
| 2b Skyline strip | 0 | 0 | 0 | +1-2 MB texture |
| 3 Soot palette | 0 | 0 | 0 | 0 |
| 4 Hall geometry | ~0.1 ms (tris) | ok if merged | +0-1 draw | +0.5-1 MB mesh |
| 5 Interior boxes | ~0.05 ms | same | 0 | 0 |
| 6 Molten pools | 0.1-0.2 ms (overdraw) | cap 8 | +1 draw (shared with lamp pools) | 0 |
| 7 Overheads | ~0.05 ms | ok | 0 | counts against the kit +3 MB budget |
| 8 Cranes/rows | ~0.05 ms | ok | 0 | small |
| 9 Props | ~0.05 ms | ok | 0 | small |
| 10 Steam/sparks | ~0.1 ms | halve | +1 | 0 |

All estimates are unmeasured; they need kr0's PC (Profiler, web build). The biggest web risks are mesh memory (the kit budget is already strained by the Undercity) and additive overdraw in the hall (pools, shafts, steam stacked). Cap each through a `Web` constant as HlLookFog does.

## Work breakdown to hand off

| # | Work | Who | Size | Files / systems | Depends on |
| --- | --- | --- | --- | --- | --- |
| W1 | Foundry smog day key, no cumulus/sun, DayShare 0.7, PaperTint down, `LookProfile.FoundrySmog` toggle, before/after at the same cameras | tech-artist | S | `Runtime/Feel/HlDayNight.cs`, `HlLook.cs`, `HlLookFog.cs` (HlFogRules), `Shaders/HlInkOutline.shader` (day sky branch); tests `HardlightStreetFogTests`, look tests | none; kr0 A/B |
| W2 | Foundry distance haze (port UcHaze) + far line fade | tech-artist | S | `HlLookFog.cs`, `Shaders/HlStreetFog.shader`, `HlInkOutline.shader` | W1 |
| W3 | Foundry skyline strip (far plant rows in ink) | art-director (paint) + tech-artist (hook) | M | `art/specs/ASSET-1xx`, skyline band texture | W2 |
| W4 | Foundry soot kit palette (district map) + art-director wording | tech-artist + art-director | S-M | `Runtime/Dressing/BoardPalette.cs`, `LookProfile.cs`; kit colour tests | kr0's word (it changes the canon kit's look in one district) |
| W5 | Melt hall: route and map placement, roof/ceiling rule, camera clamp, Netsight roof hide | architect → implementer | L | `Resources/Maps/foundry.json`, `Gen/Foundry*.cs`, `ChaseCamera`, Netsight; GDD/prototype spec | kr0 yes on "inside"; full crew |
| W6 | Hall shell modules + ladle, ladle car, arc pot, runner channel, bridge crane (Blender, kr0 kit style, ink-ready) | art-director / Blender agent | L | `art/hardlight/kit/foundry/blender/{works,cranes,props}/`, `art/specs/`, `art/drafts/` | spec first; W5 for sizes |
| W7 | Interior light model (`_HlInterior` boxes), inside camera post ease | tech-artist | M | `Shaders/HlInkLit.shader`, `HlGround.hlsl`, `HlStreetFog.shader`, a new `Runtime/Feel/HlInterior.cs` + EditMode test | W5 rects (can be built against a test box first) |
| W8 | Molten pools, slag channels, heat columns, skylight shafts (additive cards, web caps) | tech-artist | M | `HlLookFog.cs` pool path, glow material, `FoundrySmoke.cs` | W6, W7 |
| W9 | Overhead crossings rule + more pipe/conveyor variants | art-director/Blender (pieces), kit thread implementer (placement) | M | `blender/{pipes,conveyor}`, `KitPlan*.cs`/`IndustryPlan.cs`, `foundry.json` | architect check on jet/perch lines |
| W10 | Rows: tank bank, stack row with plumes, crane row | Blender + tech-artist | M | `FoundryHeroes*.cs`, `FoundrySmoke.cs` | none |
| W11 | Human-scale props set and placement | Blender + implementer | M | `blender/props`, kit placement | none |
| W12 | Steam vents, spark showers, pour cycle | juicer | S-M | `Runtime/Feel/*`, `FoundrySmoke.cs` (puff kinds) | W8 for pour points |
| W13 | Floor cell bias near halls; Foundry night toward UC night | tech-artist | S | `GroundPlan.cs`, `HlLook.cs` | none |

Suggested order: W1 + W2 + W13 first, one small tech-artist slice with the biggest change for the least work. Then a kr0 A/B. Then W4 (kr0's word). W5-W8 is the "inside" slice set, on the full crew. W9-W12 run in parallel with it.

## Proposed wording for the art director (not a canon change)

For `art/style/hardlight-ink.md` or `design/prototypes/hardlight.md`, Foundry look:
> The Foundry Belt is State industry under smog. Day is a teal-grey smog day: no sun disc, no cumulus, low sky value, the plant fading into haze in three or four layers. Kit masses keep one flat colour each but sooted (lower chroma and value than the crew streets); full Ochre only on hazard trims and cranes. The loud colours are heat (molten orange, sodium), crew pink and cyan, and State red. At least one roofed hall on the route: dark inside, lit from the floor by molten metal and from above by skylight shafts.

## Open questions for kr0

1. "Inside": is one roofed melt hall the route passes through what you want, or a whole indoor section (several halls)? The roof's gameplay (jets, drones, Netsight, pod drops) needs your call.
2. Soot the kit colours in the Foundry only (keeps the JSR colour on crew streets elsewhere)?
3. Does the Foundry op still start in "day"? A smog day keeps the day-to-night arc but loses the sunny read.
4. People (State workers) as tiny static silhouettes in the hall: yes or no?
