# Foundry Belt: why it does not read as a mega factory, and the look work to hand off (tech-artist, review)

Mode: review, read-only on code. kr0 2026-11-24: "I still feel like the map doesn't read like mega factory industrial dystopian. Shouldn't we be inside? For some of it."

**What I looked at**
- kr0's three references (inspiration only, not in the repo, nothing generated from them): R1 a hazy teal megafactory exterior, R2 a vast dark interior hall with gantry cranes and molten glow, R3 a steel-mill interior with a ladle pour and warm/cool light.
- Game captures, FLAT look: `art/hardlight/playtest/2026-11-23-foundry-furnace/after/01..07` (main 7f9183f7, 2560 x 1440, chase lens), `2026-11-23-foundry-smoke/s7-orbit-all-day|night.jpg`, `2026-11-24-foundry-screencast/contact-sheet.jpg` (main 9c2e273f).
- Canon: `art/bible.md` (State palette; the works' soot rust row), `art/style/hardlight-ink.md`, ASSET-079 concept C (dystopia street and district), ASSET-090 / 093 as cited in my 2026-11-23 report.
- Code: the files cited in section 2.

**What I did not do.** I did not run Unity. Every game number below is read from the code or measured on a capture. No GPU time is measured: every cost is an estimate until kr0's PC and the web build profile it. The mock in section 4 is a 2D paint-over, not a render.

## 1. Verdict

The Foundry is lit and coloured like a toy port town at noon, and you play all of it outdoors under an open sky. The shapes are right (gantry, ladles, stacks, cooling towers, the 73 m assembly bay). The light, the colour and the roof are wrong.

Five causes, in order of how much of the read they cost:

1. **Value.** The frame is mid-grey to bright. The references are 60 to 75 % dark; our day is 6 to 8 % dark.
2. **Hue count.** Four or five loud hue families share the frame (teal, blue, mustard, brick, plus the crew's pink). The references have one family plus one accent.
3. **No hot light.** Molten metal is the references' only saturated light and it lights the floor and the air. Ours is small glow quads on far heroes; nothing warm reaches the ground by day.
4. **Thin, pale air.** There is haze in the code, but by day it is 30 % density and light grey, so it brightens the distance instead of sinking it. No bands, no height-free distance haze on the Foundry.
5. **Nothing overhead.** The references are mostly ceiling, crane and pipe. Our streets are open sky from kerb to kerb, and the one roofed place (the Convoy's furnace bay) is small.

Night does not rescue it: the Foundry's night is the shared indigo-violet night with the crew's pink and cyan cloud lobes, and it only arrives after the Uplink is activated.

| Heading | Score (1 to 5) |
| --- | --- |
| Value structure (dark mass, bright accent) | 1 |
| Palette discipline (one family, one accent) | 1 |
| Molten light and emissive | 2 |
| Air: haze, smoke, particles | 2 |
| Sky | 1 |
| Floor | 2 |
| Scale cues and overhead structure | 2 |
| Interior read | 1 |
| Line and flat-shade quality (the ink itself) | 4 |

The last row matters: the outline, the flat steps and the kit modelling hold up. This is a grade, palette and light problem first, and a geometry problem (roofs, overhead) second.

## 2. Side-by-side reading

Measured with a script on each image (480 px wide, Rec. 709 luma on the sRGB values, HSV saturation). "Hue families" counts 30-degree hue bins that hold more than 3 % of the frame at saturation over 0.25.

| Image | Luma p5 / median / p95 | Share darker than 0.2 | Share brighter than 0.7 | Mean saturation | Share strongly saturated (over 0.5) | Hue families over 3 % |
| --- | --- | --- | --- | --- | --- | --- |
| R1 teal exterior | 0.02 / 0.13 / 0.50 | 66 % | 0 % | 0.26 | 0 % | 1 (teal 180: 26 %) |
| R2 dark hall | 0.07 / 0.15 / 0.35 | 76 % | 1 % | 0.13 | 1 % | 1 (orange-red: 4 %) |
| R3 ladle pour | 0.08 / 0.26 / 0.60 | 30 % | 3 % | 0.22 | 12 % | 1 (orange-red: 26 %) |
| Game 01 depot, day | 0.20 / 0.36 / 0.91 | 6 % | 10 % | 0.20 | 8 % | 4 |
| Game 05 furnace gate, day | 0.17 / 0.34 / 0.64 | 8 % | 3 % | 0.34 | 28 % | 4 (red 16 %, orange 6 %, teal 11 %, blue 10 %) |
| Game 07 north street, day | 0.19 / 0.34 / 0.68 | 6 % | 4 % | 0.28 | 22 % | 2 |
| Game s7 orbit, day | 0.31 / 0.54 / 0.90 | 0 % | 20 % | 0.16 | 5 % | 1 |
| Game 02 depot, night | 0.14 / 0.27 / 0.52 | 39 % | 3 % | 0.39 | 36 % | 5 (blue 29 %, indigo 15 %, red 7 %, magenta 6 %, teal 3 %) |
| Game s7 orbit, night | 0.14 / 0.19 / 0.44 | 55 % | 0 % | 0.44 | 49 % | 2 (blue 35 %, indigo 31 %) |
| Mock (section 4) | 0.07 / 0.18 / 0.48 | 58 % | 2 % | 0.24 | 8 % | 1 (orange-red: 27 %) |

Reading it layer by layer:

| Layer | References | Game today | Verdict |
| --- | --- | --- | --- |
| **Value structure** | Dark base, median luma 0.13 to 0.26. Two thirds of the frame under 0.2. The only bright pixels are light sources (molten metal, lamps, a skylight) and they are 1 to 3 % of the frame. | Mid-grey base, median 0.34 to 0.54. The brightest thing is the sky and the clouds (10 to 20 % of the frame over 0.7). The darkest thing is the mech's outline. | Fail. Inverted: sky is the light source and the factory is the mid-tone. |
| **Saturation** | Low everywhere (mean 0.13 to 0.26) except the accent. In R3 the 12 % that is saturated is all one hue: orange. | Day: 22 to 28 % of the frame strongly saturated, spread over 4 families. Night: 36 to 49 % strongly saturated blue-violet. | Fail. Saturation is on walls and sky, not on light. |
| **Hue count** | 1 family + 1 accent. R1: teal air, tiny red lamps. R2 and R3: grey steel, orange metal. | 4 to 5: kit teal `#13a3ad`, Slate blue `#2c8fbc`, mustard `#eab03a` / `#e4a836`, brick `#cf5a36` / `#c9573c`, plus the crew's pink and cyan and a blue sky. | Fail. Also a rule problem: teal and blue walls sit one step from the crew's cyan. |
| **Fog and haze layers** | R1: 4 to 5 clear depth bands; each band loses about a third of its contrast; the far towers are 10 to 15 % off the sky value. R2: black air, depth only from lit pools. R3: warm haze round the pour, cool haze at the far door. | One thin layer. By day the far street goes pale grey (05, left). No bands, the skyline cut-outs sit crisp on the horizon. | Fail. |
| **Light sources** | R2: about 15 small warm points and 4 to 5 molten pools, no sky. R3: three sources: the pour (warm, dominant), a cool skylight shaft on the floor, a blue-white console. Each one lights the floor near it. | One cream key light at 1.15 from above, flat ambient. Emissive: amber windows, the furnace monitor, the flare, hot rings, all past the grid edge. No warm light on the floor by day. | Fail. |
| **Scale cues** | Tiny workers and rails against 60 m machines; repeated bays vanishing into haze; cranes over the lens. | Good pieces exist (ladle gantry, 73 m bay, cooling towers) but the play streets are 2 to 4 storey coloured boxes; the big things stand outside the grid as backdrop. | Partial. |
| **Overhead structure** | R2 and R3: 40 to 60 % of the frame is roof truss, crane girder, pipe or duct. R1: pipes cross the foreground. | Sky to the top of the frame in every street capture. One gantry and one pipe bridge in 05. | Fail. |
| **Line** | n/a (photoreal) | Heavy silhouette, fine seams, holds at range. | Pass. Keep. |

**Translation into our look (not photoreal).** Take four things only: (a) a dark, low-saturation base in the State palette's gunmetal, grey and soot rust; (b) flat haze bands that step the value toward a smog horizon, drawn as flat washes with a hard-ish edge, the way the ink sky is drawn; (c) one accent, sodium and furnace amber, used as flat two-band shapes (hot core, orange rim) and as flat floor pools, the way the Foundry lamp pools are already drawn; (d) overhead mass in silhouette with the ink line. No PBR, no soft volumetrics, no texture detail.

## 3. What the code does today

Paths are under `unity/Assets/Hardlight/`.

### Sky and time of day
- **The Foundry starts every raid in day and stays there until the Uplink is activated.** `Sim/RaidExtract.cs:23-32`: `NightBlend` is 0 until `ActivatedAt`, then eases to 1 over `HlTune.NightTime`. `Runtime/Feel/HlDayNight.cs:130-131` (`TargetFor`) forces blend 1 only for the Undercity look; the Foundry follows the sim. So relays, Convoy, Sabotage and Strike all play at noon.
- **The Foundry has its own day key, an "overcast industrial day", but it is light.** `HlDayNight.cs:67-78` (`FoundryDay`): sky top `(0.60, 0.66, 0.76)`, horizon `(0.86, 0.86, 0.86)`, key light cream `#f2ebe0` at 1.15, ambient `(0.46, 0.47, 0.52)`, fog colour `(0.62, 0.63, 0.67)`, grade gain 1.0 and lift 0.085. It was made on 2026-11-21 to fix "the day pass read as night blue", so it was pushed bright on purpose.
- **The cartoon clouds are drawn for every district whenever any day shows.** `Shaders/HlInkOutline.shader:233-254`: a cream sun disc with a pen ring and flat cumulus (`step(0.6, noise)`) with cream tops `(0.96, 0.93, 0.86)`, a blue underside `(0.66, 0.72, 0.88)` and an ink edge, weighted by `_HlDaySky.x`. `Runtime/Feel/HlLook.cs:242` sets that weight from the blend only. There is no per-district switch, so an overcast key still gets fair-weather cumulus. This is the single most "toy" element in the frame.
- **The Foundry has no night of its own.** `HlDayNight.cs:102`: night is `HlLook.Night` unless Undercity. `HlLook.cs:120-133`: indigo sky `(0.16, 0.16, 0.33)` to mauve `(0.27, 0.21, 0.43)`, lilac haze `(0.62, 0.42, 0.82)`, and `Lobes = 1.6` with `LobePink #ff4f9a` and `LobeCyan #38e1ff`: the crew's colours glowing in the cloud over a State works. The Undercity already replaced this with `UndercityNight` (`HlLook.cs:138-150`: near-black teal, sodium key, `Lobes = 0`). The Foundry was not given the same.

### Fog and haze
- **There is fog on the Foundry, so "no haze" is not quite right; it is thin and pale.** `Runtime/Feel/HlLookFog.cs:23`: density 0.009 per metre at night, falloff 0.11 per metre (half every 6.3 m up). `:35` `DayShare = 0.3`, so day density is 0.0027. `:27` caps cover at 25 % out to 100 m (kept low so units read). `:261-272` (`At`): fog colour is the sky's horizon x 0.9, so by day it is about `(0.77, 0.77, 0.77)`: it lifts the far street to pale grey (visible at the far end of 05). The warm low band only switches on with the lamps (`:265`, `HlDayNight.Lamps(t)`), so there is no warm layer by day.
- **No distance haze bands.** `HlLookFog.cs:181-185, 209, 236`: the height-free distance haze (`HazeMax`, `HazeStart`, `HazeDensity`) is set for the Undercity only; the Foundry's `At` leaves it 0.
- **Under FLAT the built-in fog is cut to about a third.** `Shaders/HlInkLit.shader:658`: `c = flatLook ? lerp(c, MixFog(c, i.fog), 0.35) : MixFog(c, i.fog)` ("the colour blocks stay clean at range"). With `FogStart 160`, `FogEnd 720` (`HlDayNight.cs:69`) that leaves almost nothing inside a 200 m street.
- **Quality low and the web halo caps.** `HlLookFog.cs:166`: `FogShown` is false on quality low, so low-end machines get no street fog at all. `:40-41`: web cuts lamp halos to 64 and their range to 90 m.

### Palette and district colour
- **Every kit wall, hero and ground piece on the Foundry goes through one map: `BoardPalette.District`.** `Runtime/DistrictView.Kit.cs:289-298` (`KitColour`) calls `BoardPalette.District(ink, raw, band) * (0.88 + 0.12 * tone)`.
- **Under FLAT that map is deliberately saturated.** `Runtime/Dressing/BoardPalette.cs:66-68`: "Clean, saturated colour blocks". `:85-111` (`FlatBase`): Slate `#2c8fbc`, Rust `#c9573c`, Ochre `#e4a836`, AwnTeal `#12c6c0`, Indigo `#3550c0`, Glass `#78d8f2`. `:69-83` (`FlatBlock`): Noodle mustard `#eab03a` / brick `#cf5a36`, Transit teal `#13a3ad`, Megacorp blue `#2f4fd0` / `#62d6f4`.
- **Housing picks its mass from those loud roles.** `Gen/FoundryStructure.cs:306`: tenement masses are `Rust, Ochre, AwnTeal`, workshops `Ochre, Rust`. The authored map carries the pick per block (`Gen/Maps/FoundryKitShapes.cs:439`, the `m` field of `Resources/Maps/foundry.json`). `Runtime/Dressing/Kit/KitPlan.Housing.cs:46`: tenement trim is Slate, so the blue.
- **There is already a district recolour mechanism, used by the Undercity only.** `BoardPalette.cs:23-51` (`UndercityLevel`, `UndercityRole`): role-by-role overrides to gunmetal, concrete and sodium, with an A/B bool. `:55` applies it first in `District`. The Foundry has one override only: the street (`:18`, `FoundryStreet #5b5651`, `:56`).
- **The works-only palette exists for four heroes only.** `Runtime/Dressing/Kit/FoundryHeroes.Furnace.cs:136-140` (`WorksColour`: soot rust `#643834`, hearth `#4a2c2a`, gunmetal dark `#22232e`, gunmetal light `#5c6074`, dome grey `#8a8f9c`, bone `#e8dcc4`), switched on at `Runtime/DistrictView.Heroes.cs:40` (`worksPalette: true`). kr0 accepted it on 2026-11-23 ("Soot rust and gunmetal") and it is in `art/bible.md`. The kit halls have a muted option too: `DistrictView.Kit.cs:52` `KitWarmMass #94775f`, `KitWarmTrim #5e4536` (`look kitwalls warm`, the default). Housing, sheds, gantries, pipes and ground pieces have neither.

### Emissive and molten light
- **All Foundry glow is vertex colour on one glow material, capped at 3.4 HDR.** `Runtime/Dressing/Kit/KitMeshes.cs:602-605` (`GlowGain`, `GlowVertex`).
- **Heat sources that exist:** `FoundryHeroes.Furnace.cs:116` slag glow at the tap holes, `:119-120` `HeatLevel 2.4` (hot rings, heat), `:125-130` the monitor, the flare and its white-hot core. `DistrictView.Kit.cs:49` `KitAmber #ffb82a` (furnace band, windows, north lights). All on walls or far heroes.
- **By day the amber is turned down.** `HlLook.cs:44-48`: lit windows glow at `KitWinDayGain 0.3`, the always-lit furnace band at `KitBandDayGain 0.5`. Day bloom is weak: `Runtime/Feel/HlLut.cs:45` threshold 1.0, intensity 0.7. So by day the furnace band cannot bloom.
- **Nothing lights the floor from metal.** The only floor light on the Foundry is the sodium lamp glow (`HlLookFog.cs:39-53`: halo, cone and a flat two-band pool 11 x 7 m per lamp head, all in one mesh), shown with the lamps, so night only. The ladle gantry (`Runtime/DistrictView.Landmarks.cs:88`) is Rust and Ochre with no glow at its vats. I could not tell what the orange floor panel under the gantry in capture 05 is; it reads as paint, not light.
- **Real lights are budgeted and unused by day.** `HlDayNight.cs:147-154`: no additional light under blend 0.15. `Runtime/Feel/HlNeonSpill.cs:23`: a pool of 12 unshadowed point lights, moved to the nearest signs. `Settings/Mobile_RPAsset.asset:48`: 4 additional lights per object.

### Smoke
- `Runtime/Dressing/Kit/FoundrySmoke.cs:38`: at most 96 puffs in one mesh, 2 draws. `:85-97`: six sources, all on heroes past the grid edge (three cooling towers, the hero stack, the works' chimney, furnace fumes). `:68-73`: stack smoke grows from 6 to 21 m radius, rises 55 m, drifts 120 m; vapour rises 70 m. Nothing rises from inside the play space, nothing crosses the street overhead, and by day there is no ember (`Ember` shows at night only). Against a 100+ m stack a 21 m puff is a wisp; from the street it covers 1 to 2 % of the frame (01).

### Floor
- `BoardPalette.cs:18`: `FoundryStreet #5b5651`, a warm mid-grey (value 0.36). F1 added slabs, joints, trenches, rails, paint and stains (`Shaders/HlGround.hlsl:8, 46, 240`; `Runtime/Dressing/Kit/GroundPlan*.cs`), but at the chase camera it reads as one flat grey with pale lane paint (01, 05).
- The wet-street reflection term exists and is Undercity only: `Shaders/HlInkLit.shader:133-140` (`_HlWet`, up to 32 lit sources as arrays), `Runtime/Feel/HlNightPools.cs:117-120`, `LookProfile.Wet`.

### Interiors: what already exists
- **A roof that fades while you are under it.** `Runtime/Dressing/Kit/ConvoyLevelDressing.cs:55-83` and `Shaders/HlInk.hlsl:11-12, 36-38` (`_HlRoofCut`, `HlRoof`): one axis-aligned box stipples out to 85 % while the truck or a living pilot stands under it, eased in 0.33 s. One roof box only (a single global rect).
- **The see-through cone and the occlusion fade.** `HlLook.cs:600-631` and `HlInk.hlsl:49-53, 70`: a Bayer stipple cone from the lens to the mech (radius 6.5 m), a floor guard so the street never cuts, and a second cone to the nearest attacker within 55 m. On by default (`LookProfile.Fade`). This already opens walls and low ceilings between the lens and the mech.
- **The camera under a deck.** `Runtime/ChaseCamera.cs:215, 220, 325, 330`: a wider FOV under a deck (`PlayFovUnderDeck 68`), and the lens never lifts into a solid roof.
- **A huge interior that is backdrop only.** `Runtime/Dressing/Kit/FoundryHeroes.Bay.cs`: the 60 x 120 m assembly bay, 73 m eaves, trusses and sodium floods inside, on the far quay. View only, no collider, never entered.

## 4. Proposals

Sizes: S is under a day for one agent, M is 1 to 3 days, L is more or needs new assets. Web risk is for WebGL 2 on a mobile-class GPU inside the 750 MB budget. Every item goes behind a `look` switch so kr0 can A/B it at the same camera.

### P1. A Foundry district grade: smog sky, no cumulus, haze bands (S to M, web risk low)
- **What.** Two new look keys, `FoundrySmog` (the district's base, replacing `FoundryDay`) and `FoundryNight` (replacing the shared `Night` on this district), plus a cloud switch.
  - Sky: top a dark steel teal about `#1f2a30`, horizon a dirty sodium brown about `#7d6046`, in the ink sky's flat wash steps. Cumulus and sun disc off on this district (`_HlDaySky.x` multiplied by a per-district weight; the sun may stay as a dull disc behind the smog, kr0's call).
  - Key light down from 1.15 to about 0.7, slightly warm grey; ambient down to about `(0.22, 0.24, 0.27)`; shadow tint cool gunmetal; grade gain about 0.85, lift about 0.03.
  - Haze: switch on the height-free distance haze for the Foundry (the Undercity's `HazeMax` path) with a smog colour, start about 60 m, max about 0.6, and raise the day share of the street fog from 0.3 to about 0.7 with a **dark** fog colour (sky horizon x 0.6, not x 0.9). Keep `NearCap` (25 % to 100 m) so units stay readable. Warm low band on by day at about half strength.
  - Night: near-black with a sodium-brown horizon, `Lobes = 0` (no crew pink or cyan in the State's sky), the Undercity's bloom values as a start.
- **Effect.** Moves the median luma from about 0.35 to about 0.18 to 0.22 and takes the sky out of the top of the value range. On its own this is about 40 % of the fix (the mock's sky and exposure steps).
- **Files.** `Runtime/Feel/HlDayNight.cs` (keys, `Blend`), `Runtime/Feel/HlLook.cs` (`ApplyAt`: the cloud weight), `Runtime/Feel/HlLookFog.cs` (`At`: haze and day share for the Foundry), `Shaders/HlInkOutline.shader` (one multiply on the day-sky weight; optional flat smog bands), `Tests/HardlightDayNightLookTests.cs`, `HardlightStreetFogTests.cs`.
- **Cost.** No new pass, no new draw, no texture. The fog pass already runs on the Foundry; the distance haze term is already in its shader.
- **Web risk.** Low. One caveat: on quality low the fog pass is off (`FogShown`), so the smog must also live in the sky colours, the key and the built-in fog. Under FLAT the built-in fog is cut to 35 % (`HlInkLit.shader:658`); raise that share on the Foundry (a global, not a variant) or low-quality machines get a dark sky over clean bright walls.
- **Readability risk.** Medium. Enemies are State red and gunmetal: against a dark gunmetal world they lose their value contrast. Their red lamps and the actor outline carry them; check at 60 to 100 m before and after, and keep the fog's near cap.

### P2. A works-only palette on everything in the district, housing included (M, web risk none)
- **What.** A `FoundryRole` override in `BoardPalette`, built like `UndercityRole`, applied first in `District` while a Foundry level draws. It maps every ink role to the State set, keeping value steps between building kinds so blocks still separate:

| Role today (FLAT) | Now | Proposed | From |
| --- | --- | --- | --- |
| Rust (brick tenements, sheds) | `#c9573c` / `#cf5a36` | soot rust `#643834`, a lighter step `#7a4a40` for housing | bible, works row |
| Ochre (mustard housing, bollards) | `#e4a836` / `#eab03a` | warm concrete grey `#6e675c` on walls; hazard yellow stays only on bands, posts and paint | new mix, needs kr0 |
| Slate (trim, tenement trim) | `#2c8fbc` | gunmetal light `#5c6074` | bible |
| AwnTeal, Transit teal | `#12c6c0`, `#13a3ad` | gunmetal `#3a3d4d` | bible |
| Indigo, Megacorp blue | `#3550c0`, `#2f4fd0` | gunmetal dark `#22232e` | bible |
| Glass | `#78d8f2` | dark glass `#3e4650`; lit panes stay amber | new mix |
| Stone, Pillar | `#8a8f9c`, `#b4b8c2` | grey `#8a8f9c`, `#6f747f` | bible |
| Cream | `#f4e4bf` | bone `#e8dcc4`, used sparingly (State booth, stripes) | bible |
| Street | `#5b5651` | `#3d3a37` (see P6) | new, needs kr0 |
| NeonPink, NeonCyan on Foundry shop signs | pink, cyan | sodium `#ff9a2e`, warm white `#fff0d0` (as the Undercity did, kr0 2026-11-23: pink and cyan are the Krew's only) | bible rule |
- Housing stays housing: it keeps its shape, its lit windows and its laundry; it just lives under the works' soot. If kr0 wants the workers' blocks to keep one colour note, give them the lighter rust step and bone window frames, not a second hue.
- **Effect.** Hue families drop from 4 to 1 plus the accent. Strongly saturated area drops from about 25 % to under 10 %, and all of what is left is amber light and the crew's pink and cyan, which then pop. This is the other 40 % of the fix.
- **Files.** `Runtime/Dressing/BoardPalette.cs` (the override and its A/B bool), `Runtime/DistrictView.cs` or `DistrictView.Kit.cs` (set the flag at Init, as `UndercityLevel`), `Runtime/Dressing/Kit/KitPlan.Housing.cs` only if trim roles need to change, a new `Tests/HardlightFoundryPaletteTests.cs` (pure mapping test: no role returns a hue within 40 degrees of crew pink or cyan; saturation under 0.5 except glow). The sim's ink bytes and `foundry.json` are not touched: this is a view remap, like the Undercity's.
- **Cost.** Zero GPU. Vertex colours and material colours only. A `Recolour` on switch.
- **Web risk.** None.
- **Needs kr0.** Yes: this widens the bible's works row from four heroes to the whole district and adds two working hexes (concrete, street). Proposed wording for the art director is in section 6.

### P3. Molten light: pours, slag channels, floor glow, light shafts as cards (M, web risk low)
- **What.** Four flat, cheap pieces, all on the existing glow material or the lamp-glow mesh:
  1. **Hot metal faces.** A two-band disc (white-hot core `#ffe8be`, sodium rim) on the mouth of every ladle and vat: the three on the ladle gantry, the slag carts on the Convoy lane (`ConvoyLevelDressing.PropKind.SlagCart`), the furnace tap holes. Always lit, day gain 1.0 (exempt from `KitBandDayGain 0.5`).
  2. **Pours and slag channels.** A flat stream quad from a tilted ladle to the deck, with a slow UV scroll on the sim clock (`_HlSkyT`, as the smoke); slag channels as a glow strip laid in the existing F1/F2 floor trenches.
  3. **Floor glow pools.** The lamp pool sprite reused: a flat two-band ellipse on the street under every hot source, 12 to 20 m across, amber, drawn by day as well. This is the piece that makes metal "light the ground" with no light at all.
  4. **Light shafts as cards.** A few fixed, flat, sodium-tinted trapezoid quads (premultiplied, about 10 to 15 % cover) hanging from skylights and hall mouths, faded by view angle so they never go edge-on. Static, no depth read needed if they are placed in open air.
- **Real lights: use few.** One or two unshadowed point lights at the nearest pour, taken from the existing `HlNeonSpill` pool of 12 (not added to it) and switched by distance, so mechs and enemies near a pour get a warm rim. No shadows, ever. The floor read comes from the fake pools, not from these.
- **Effect.** Gives the frame its one accent and its one story: "something here is molten". In the mock this is what makes the capture read as a foundry instead of a dim port.
- **Files.** `Runtime/DistrictView.Landmarks.cs` (gantry vats), `Runtime/Dressing/Kit/ConvoyLevelDressing.cs` (slag carts), `Runtime/Dressing/Kit/FoundryHeroes.Furnace.cs` (tap holes, channels), a new `Runtime/Feel/HlMoltenGlow.cs` (pools and shaft cards as one mesh on the lamp-glow shader, built like `HlLookFog`'s glow mesh), `Runtime/Feel/HlLook.cs` (day gain exemption, bloom day threshold on the Foundry), `Shaders/HlInkLit.shader` only if the day gain exemption needs a vertex flag.
- **Cost.** One more transparent draw (the pool and shaft mesh), a few hundred quads. Overdraw is the cost: keep cards few (under 12 on screen) and never stacked more than 2 deep. Day bloom on the Foundry raised to about the dusk values (threshold 1.05, intensity 0.95) so the hot core blooms; bloom already runs.
- **Web risk.** Low to medium, all of it overdraw from large transparent quads on a mobile GPU. Halve the count and the pool size on web, as the lamp halos already do (`MaxHalosWeb`).
- **Rules check.** The slag vat hazard pours a 6 m damaging pool (GDD-D131, D165). Scenery glow must not look like that pool: scenery pools are soft, flat and unrimmed; the hazard keeps its amber outline and diamond (hardlight.md, Convoy hazards). The juicer owns `HazardFx.cs`; no edit there.

### P4. Big smoke and steam columns as scenery (S to M, web risk low to medium)
- **What.** Scenery only. Steam as a hazard stays dropped (GDD-D163); nothing here hides a unit or stands on a vent place.
  1. **Scale the existing plumes up.** Stack smoke from 6 to 21 m radius to about 12 to 45 m, rise 55 to 140 m, life 11 to 22 s; vapour to match. Same puff count, same draws.
  2. **Add 4 to 6 sources inside or beside the play space**, on roofs only (hall flues `roof-flue-stack`, the gantry, the scale house), mouth at 20 m or more over the street so no puff ever crosses a sight line at unit height.
  3. **A smoke ceiling.** Two or three very large, slow, flat dark masses drifting high over the district (150 m and up), so the top of the frame is smoke, not sky. Can be drawn in the sky pass (`HlInkOutline`, where the cumulus is now: replace the fair-weather cloud with a smog-roll band using the same noise), which costs nothing extra.
  4. **Day ember.** Let the chimney's ember tint show by day at about 40 %.
- **Effect.** Fills the top third of the frame with moving dark mass. Also the cheapest "overhead structure" we can get before any new geometry.
- **Files.** `Runtime/Dressing/Kit/FoundrySmoke.cs` (sizes, sources, budget constant `MaxPuffs`), `Shaders/HlSmoke.shader` (day ember), `Shaders/HlInkOutline.shader` (smog roll in the sky), `Runtime/Feel/HlSmoke.cs`, the smoke tests.
- **Cost.** `MaxPuffs` 96 to about 160: still one mesh, 2 draws. The risk is fill: puffs are opaque-ish billboards drawn in forward and in the depth-normals prepass; a 45 m puff near the lens covers a lot of pixels.
- **Web risk.** Low to medium. Keep big puffs far (over 120 m) and high; quality low keeps the current halving. The sky-pass smog roll is free.
- **K25 check.** Bigger plumes are light, drifting masses, but they must not sit behind the objective panel at the rest pitch; re-shoot the K25 stations.

### P5. Embers and ash (S, web risk low)
- **What.** One camera-following particle mesh built like the rain (`Runtime/Feel/HlWeather.cs`, `Shaders/HlRain.shader`): hard little squares, no soft sprites. Ash: pale grey, slow, falling and drifting with the smoke's wind, everywhere on the district. Embers: amber, rising, only within about 40 m of a hot source, on the glow material so they bloom.
- **Effect.** Puts the air in motion at the lens, which sells "inside the smoke" even outdoors. Small but constant.
- **Files.** A new `Runtime/Feel/HlAsh.cs` (or a mode of `HlWeather`), `Shaders/HlRain.shader` or a small `HlAsh.shader`, `LookProfile.cs` (`look ash`).
- **Cost.** One draw, 300 to 600 quads, no overdraw to speak of. Halve on web. Reduced effects (F8) cuts it to a third, like the smoke clock.
- **Rule of thumb.** Ash replaces rain on this district by default. Rain plus ash plus smoke is too much noise over a fight.

### P6. Dirty, wet floor (M, web risk medium)
- **What.** Three steps, cheapest first:
  1. Darken the street to about `#3d3a37` and the lane paint to a worn bone at 60 % (part of P2).
  2. Strengthen what F1 already draws under the smog grade: soot stains pooled along walls and under pipes, darker slab joints, scorch marks round hot sources. All in `HlGround.hlsl`'s existing stain path, no new sample.
  3. Wet patches: turn on the Undercity's wet-street term on the Foundry, fed by the molten sources and the lamps, so each pour drags a broken amber streak across the slab toward the lens.
- **Effect.** Step 3 is the "molten metal lights the floor" read at its best: one streak per source, flat, in the ink style.
- **Files.** `Runtime/Dressing/BoardPalette.cs`, `Shaders/HlGround.hlsl`, `Runtime/Feel/HlNightPools.cs` (source list and the district gate), `Runtime/Feel/HlLook.cs` (`ApplyLights`: the gate at line 346 is `undercity && neon && !low`).
- **Cost.** Steps 1 and 2: zero. Step 3: the wet term loops up to 32 sources per street fragment (`_HlWetPos[32]`), which is the most expensive thing the lit shader does.
- **Web risk.** Medium for step 3. Cap the Foundry at 8 sources and 60 m reach on web, off on quality low (it already is). Measure before defaulting it on.

### P7. Interior rendering: what going under a roof needs (L, web risk medium; needs a map decision first)
kr0's question, "shouldn't we be inside, for some of it?": yes. A third of this district should be under a roof, and the look can carry it. What the renderer needs, and what we already have:

- **Camera under a roof.** The chase lens sits 7.5 m up and 19 m back (`ChaseCamera.cs:215`); mechs are 8 m. A hall needs a clear height of about 24 m or more (an eave at 24 to 30 m is realistic for a casting hall and is what the kit's foundry halls are) so the lens stays under the trusses and jets still work. The lens already refuses to enter a solid roof and widens its FOV under a deck. Low mezzanines and pipe bridges are handled by the see-through cone.
- **Roof fade or cutaway.** Two tools exist. The `_HlRoofCut` box fade (one rect today) for the high orbit, photo mode, Netsight and spectating: extend it from one box to a small array (4 to 8 rects) so several halls can fade, each eased on "a pilot is under it". The occlusion cone for everything between the lens and the mech. With a 24 m+ roof the chase lens is under the roof, so in normal play the roof does **not** fade: you see it overhead, which is the point. Only the high cameras cut it.
- **Lit by furnace glow and skylight shafts, with no real light.** Inside a hall is a separate look zone: a per-zone blend (by the same rects as the roof fade) toward an interior key: the main light's contribution cut to about 15 %, ambient to near black with a cool tint, the flat shadow step tinted gunmetal. Then everything visible is emissive or fake: P3's floor pools under each furnace mouth and ladle, P3's shaft cards under each sawtooth north light (the kit already has north lights that glow, `HlLook.cs:49-53`), sodium bay floods with the existing lamp cones, amber on the bay numbers and hazard marks. This is the Undercity night recipe applied by zone instead of by district.
- **Real lights vs fake.** The main light's shadow map does not darken an interior under FLAT (the lit band is flat steps; a roof casts a shadow only if it is a caster and inside the 50 m shadow distance). So the interior darkness must be the zone blend, not shadows. Real additional lights: URP forward on WebGL 2 with 4 per object (`Mobile_RPAsset.asset:48`); every one adds a loop pass to every lit fragment in range, and the kit is merged into big chunks, so one light touches whole walls. Budget: 2 to 4 unshadowed point lights near the local player, from the existing pool. Baked lightmaps are out: the district is destructible (chunks fall), the kit is merged at runtime from vertex colours, and lightmaps would cost tens of MB against the 750 MB budget. If a richer bake is wanted later, bake to **vertex colour** in the kit merge (a per-vertex "interior" weight in a spare channel), which is free at runtime.
- **What the Undercity fade already gives us.** The cone, the floor guard, the attacker cone, the Bayer stipple, the `look fade` switch, and the tests. Nothing new is needed for walls. New work is only the multi-rect roof cut and the zone blend.
- **Costs.** Zone blend: a handful of globals and one lerp in `HlInkLit` (no variant if it is an always-on lerp with weight 0 outside). Multi-rect roof cut: a short loop in `HlInk.hlsl`'s clip path, on every fragment of roof-layer materials only. Shaft cards and pools: P3's mesh.
- **Web risk.** Medium, from two things: a tall hall means long sight lines through many transparent cards (cap them), and alpha-stippled roofs break early-z over a large part of the screen for the high cameras (only while orbiting; acceptable).
- **Not a look decision.** Putting collision roofs, columns and doors on the map changes sight lines, jet routes, mortar arcs (the Warden's barrage, mortar shells into a roof), sniper perches and the Convoy route. That is a map and rules change (`foundry.json`, protocol bump, GDD review) and belongs to the architect and kr0. The cheapest first step that is look-only: **roof the Convoy lane and one relay yard with view-only truss and crane canopies** (open lattice, no collider, 30 m up) so the read is "inside a works" while nothing about play changes. Then pick one real hall (the furnace gate's cast house is the obvious one: it already has the roof fade) as the first playable interior.

### P8. Overhead structure and scale cues (L, Blender; web risk low to medium)
The references are mostly overhead mass. The kit has the pieces (pipe runs, conveyor bridge, ladle gantry, cranes from ASSET-094..099) but they are placed sparsely and painted bright.
- Dense crossings: a pipe rack, conveyor or crane girder over the street every 40 to 60 m, at 16 m or more (over the mech and the jet arc's start), in gunmetal dark so they read as silhouette against the smog.
- Repetition into haze: the same bay frame repeated 8 to 12 times down a street edge is the scale cue in R2; with P1's haze bands each repeat steps lighter.
- Small-thing cues at the base of big things: railings, ladders, a 2 m door on a 60 m wall (the bible's scale rule).
- New Blender pieces worth making: a long-span roof truss bay (24 to 30 m clear), a sawtooth skylight strip with a shaft-card socket, a casting-hall column, a ladle with an open mouth and a tilt pose, a slag runner (channel) set, a heavy overhead crane with a hook block, a duct elbow family (R1's big pipes). All flat colour per role, bevels where the ink line should fall, as ASSET-081.
- **Cost.** View-only merged meshes on the kit's two materials: triangles, not draws. Keep the district's added triangles under about 150k and check the web build's memory (meshes are small next to textures; the kit has one atlas).
- **Files.** `art/hardlight/kit/foundry/blender/`, `art/specs/ASSET-1xx`, `Runtime/Dressing/Kit/IndustryPlan.cs`, `WorksPlan.cs`, `KitCatalog.cs`.

### P9. Night or day as the district default
**Recommendation: neither noon nor the shared night. Make "smog" the Foundry's base, a permanent dim day-for-night, and let the existing day-to-night blend take it darker after the Uplink is activated.**
- Why not full night from the start: the Undercity is now the night district (kr0 2026-11-23). Two night districts in a two-op game read as one place. A furnace-lit brown-black smog at "three in the afternoon" is the Foundry's own identity, and it matches R1 (a day you cannot see) as well as R2 and R3.
- Why not keep day: the numbers in section 2. A clear overcast day cannot hold molten light as an accent; amber needs a base under about 0.25 luma to read as light.
- What it means in code: `FoundrySmog` replaces `FoundryDay` at blend 0, lamps and windows are forced to their "on" schedule on this district from the start (lamp level about 0.7, lit-window share about 0.4), and the sim's `NightBlend` still drives blend 0 to 1 into `FoundryNight` when the boss lands, so the "sky dims as the giant drops" beat (GDD-D111) survives. No sim change.
- kr0 decides; the switch is `look night` plus a new `look smog on|off`.

## 5. The mock (2D, not the game)

`art/hardlight/playtest/2026-11-24-foundry-megafactory/`:
- `05-furnace-gate-before.jpg`: the game capture `2026-11-23-foundry-furnace/after/05-convoy-furnace-gate-day.jpg`, resized to 1920 x 1080 and labelled.
- `05-furnace-gate-after-2d-mock.jpg`: a Python (Pillow, numpy) paint-over of that capture. **It is a 2D mock, not a render, and the label is burnt into the image.**
- `05-furnace-gate-side-by-side.jpg`: both at half size.

What the mock does, in the order of the proposals: replaces the sky with a flat-banded smog gradient and removes the cumulus (P1); remaps teal and blue to gunmetal light, mustard to grey, brick to soot rust, keeping each surface's own value so the flat bands survive (P2); cuts exposure, more on the floor (P1, P6); adds a haze band at the horizon and a cooler one high up (P1); adds two-band hot faces on the three ladles, a pour, a slag strip, a floor pool, two shaft cards and embers (P3, P5); two large smoke masses behind the roofline (P4); leaves the crew mech's colours untouched.

Where the mock is wrong, so nobody builds to it literally: it has no depth buffer, so haze follows screen height, not distance; the palette remap is by hue, so a few panes and signs landed in the wrong role; the sky noise bands are wavier than the shader's wash would be; the shaft cards are too opaque and too regular; the smoke masses are crude. The value structure is the part to trust: the mock's median luma is 0.18 with 58 % of the frame under 0.2 and one hue family, which sits between R1 and R3 in the table in section 2.

## 6. Work packages

No two packages share a file except where a dependency says so. Each is behind a `look` switch, re-shoots the same stations (`2026-11-23-foundry-furnace` cameras 01, 03, 05, 07, the s7 orbit, plus the K25 stations) into `art/hardlight/playtest/2026-11-24-foundry-megafactory/<package>/`, and records GPU frame time on kr0's PC and the web build as measured or unmeasured. None touches `Sim/`, `Tune.cs` or `foundry.json` unless it says so.

| # | Package | Goal | Files (claim) | Size | Depends on | Blender | Needs kr0 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| F1 | Smog grade | `FoundrySmog` and `FoundryNight` keys, cumulus and sun off on the district, distance haze and darker day fog, FLAT fog share on the Foundry, `look smog` | `Runtime/Feel/HlDayNight.cs`, `HlLook.cs`, `HlLookFog.cs`, `Shaders/HlInkOutline.shader` (sky block only), `Dressing/LookProfile.cs`, look and fog tests | M | none | No | Q1, Q2 |
| F2 | District palette | `FoundryRole` remap of every ink role to the State set, housing included; shop neon to sodium and warm white; pure mapping test | `Runtime/Dressing/BoardPalette.cs`, the `DistrictView` init flag, new `Tests/HardlightFoundryPaletteTests.cs` | S to M | none (F1 first is nicer for captures) | No | Q3 (bible wording) |
| F3 | Molten glow | Hot faces on ladles, vats, carts and tap holes; pours; slag strips; floor pools and shaft cards as one mesh; day gain exemption; Foundry day bloom | `Runtime/DistrictView.Landmarks.cs`, `Dressing/Kit/ConvoyLevelDressing.cs` (props only), `Dressing/Kit/FoundryHeroes.Furnace.cs`, new `Runtime/Feel/HlMoltenGlow.cs`, new `Shaders/HlMolten.shader` if the lamp-glow shader cannot be shared | M | F1 (needs the dark base to read); asks F1 for the bloom values through BOARD | Optional (open-mouth ladle from F8) | Q4 |
| F4 | Smoke columns | Bigger plumes, 4 to 6 roof sources in the play space, day ember, smog roll in the sky | `Dressing/Kit/FoundrySmoke.cs`, `Runtime/Feel/HlSmoke.cs`, `Shaders/HlSmoke.shader`, smoke tests; the sky roll is a change request to F1 (it owns the sky block) | S to M | F1 for the sky roll | No | none (scenery; GDD-D163 untouched) |
| F5 | Ash and embers | One camera-following particle mesh, `look ash`, replaces rain by default on the district | new `Runtime/Feel/HlAsh.cs`, new `Shaders/HlAsh.shader`, `LookProfile.cs` is F1's: ask for the switch through BOARD | S | F1 | No | Q5 (ash instead of rain) |
| F6 | Floor | Darker street and worn paint (with F2), stronger soot and scorch in the existing stain path, then the wet term on the Foundry fed by molten sources | `Shaders/HlGround.hlsl`, `Runtime/Feel/HlNightPools.cs`, `Dressing/Kit/GroundPlan*.cs` (stain placement) | M | F2 (street hex), F3 (source list) | No | none; wet default waits on a web measurement |
| F7 | Interior look kit | Multi-rect roof cut (4 to 8), per-zone interior blend (key cut, dark ambient), zone rects from the dressing; no map change | `Shaders/HlInk.hlsl` (roof path), `Shaders/HlInkLit.shader` (one lerp), `Dressing/Kit/ConvoyLevelDressing.cs` roof block moved to a new `Runtime/Feel/HlInteriorZones.cs`, tests | M | F1, F3; conflicts with F3 on `ConvoyLevelDressing.cs`: run F3 first or split the roof block out first | No | Q6 |
| F8 | Blender: megafactory pieces | Long-span truss bay, sawtooth skylight strip, hall column, open-mouth ladle with tilt pose, slag runner set, overhead crane with hook block, big duct elbows; flat roles, bevels for the ink line; spec and drafts to the Review Desk | `art/specs/ASSET-1xx-foundry-megafactory-pieces.md`, `art/hardlight/kit/foundry/blender/megafactory/`, `art/drafts/ASSET-1xx/`, GLBs in `Art/Meshes/FoundryKit/` | L | none to start; `metr0niks-blender` skill | Yes | drafts are not canon until kr0 marks them |
| F9 | Overhead canopies (view only) | Place F8's trusses, cranes and pipe racks over the Convoy lane and one relay yard, 16 m+ clear, no collider; repetition into the haze | `Dressing/Kit/IndustryPlan.cs`, `WorksPlan.cs`, `KitCatalog.cs` | M | F8, F2; K25 re-check | Uses F8 | Q6 |
| F10 | First playable interior (not look work) | One real roofed hall on the map with collision, doors and nav: the cast house at the furnace gate | architect's plan; `Resources/Maps/foundry.json`, `tools/maps/`, `Gen/Maps/`, protocol bump | L | F7, F8; full crew | Yes | Q6; a map and rules review (mortar arcs, jets, snipers, Convoy) |
| F11 | Blender: adjust the kr0 kit | Re-export or re-role kit pieces whose baked vertex roles fight F2 (pieces that carry teal or mustard as a second role); soot and grime variants at the base | `art/hardlight/kit/`, the kit's Blender scripts | M | F2's capture pass tells which pieces | Yes | none |

**Order.** F1 and F2 first, together: they are small, they share no file, and every other package is judged on top of them. Then F3 and F4 in parallel, F5 and F6 after F3. F8 can start on day one in Blender. F7, then F9, then F10 if kr0 wants a real interior.

**Biggest risk across the set.** Enemy readability in a dark gunmetal world (State units are gunmetal and red). Every package's captures must include one frame with a walker and a drone at 60 and 100 m. If they sink, the fix is in the fog's near cap and the enemies' lamp gain, not in brightening the district.

## 7. Questions for kr0

1. **Smog as the Foundry's base look (dim brown-teal day-for-night), going darker when the Uplink is activated?** Recommended: yes. The alternative is full night like the Undercity.
2. **Remove the cartoon cumulus and sun from the Foundry sky?** Recommended: yes; other districts keep them. Optional: a dull sun disc behind the smog.
3. **Extend the bible's works palette to the whole district, housing included?** Recommended: yes. Proposed wording for the art director to put in `art/bible.md` under the works row (I do not edit the bible): "Foundry Belt district (all buildings, housing included): soot rust `#643834` and its lighter step `#7a4a40`, gunmetal `#3a3d4d` / `#5c6074` / `#22232e`, grey `#8a8f9c`, warm concrete `#6e675c` *working*, bone `#e8dcc4` as trim only, street `#3d3a37` *working*. No teal, blue or mustard walls. Hazard yellow only on bands, posts and paint. Furnace amber `#ffb82a` and sodium `#ff9a2e` are the only saturated colours the district owns; pink and cyan stay the Krew's."
4. **Scenery molten glow on the Convoy lane and the gantry, next to the real slag-pool hazard?** Recommended: yes, with scenery pools kept soft and unrimmed so the hazard's amber outline stays the only "this hurts" mark.
5. **Ash instead of rain on the Foundry?** Recommended: yes.
6. **Inside: start with view-only canopies over the Convoy lane and one relay yard (no rule change), then one real roofed hall as its own slice?** Recommended: yes to both, in that order.

## 8. Not covered

- No Unity run, no new game captures, no GPU or memory numbers. Every cost above is unmeasured.
- I did not read `HlStreetFog.shader` line by line; the distance-haze claim rests on `HlLookFog.cs`'s `FogParams` and its C# twin.
- I did not check which kit pieces carry a second baked role that F2's remap would miss (F11 exists for that).
- I did not check the Warden fight's readability under a dark grade; its zone ring, safe shade and barrage marks need their own before/after.
- `BOARD.md` summary and `INDEX.md` row are left to the orchestrator (this run wrote only this report and the mock images).
- `Sim/` hash (`git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum`) before and after: `da39a3ee5e6b4b0d3255bfef95601890afd80709` (empty diff) both times.
