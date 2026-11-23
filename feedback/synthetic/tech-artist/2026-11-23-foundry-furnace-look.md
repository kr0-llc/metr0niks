# Foundry blast furnace works: landmark read after the 2026-11-23 fixes (tech-artist, review)

Mode: review, read-only on code. kr0's go 2026-11-23; goal: the Foundry district good enough for a playthrough.
Captures: `art/hardlight/playtest/2026-11-23-foundry-furnace/*.jpg` (before, main d3f4ca7b) and `.../after/*.jpg` (after, main 7f9183f7), same cameras, chase lens (60 degrees vertical FOV, `ChaseCamera.PlayFov`), 2560 x 1440, FLAT look.
Canon checked: `art/levels/foundry-belt/canon/industrial-blast-furnace-v1.jpg` (ASSET-090), `industrial-key-street-v1.jpg` (ASSET-093), `kit-concept-a-jsr-district-v1.jpg` (the kit's surface rule), `art/bible.md` palette and State palette, `art/style/hardlight-ink.md`.
Code read: `unity/Assets/Hardlight/Runtime/Dressing/Kit/FoundryHeroes.Furnace.cs`, `FoundryHeroes.cs` (Shade, SideShade, HeroMesh.Col), `FoundrySmoke.cs`, `Shaders/HlSmoke.shader`, `Dressing/BoardPalette.cs`, `StatePalette.cs`, `KitMeshes.GlowVertex`.
I did not run Unity; every pixel figure below is measured on the captures or worked out from the lens and the constants.

## Verdict

Better, and now a landmark from two of the four west streets by day; not yet by night.

- **Day:** yes from the depot (01) and the north street (07). The head frame now stands clear over the lowered block and over the stoves, the chimney and two plumes read as "industry over there". From the Uplink's x 130 leg (03) it is still only a plume and the head frame's tip over a tenement.
- **Night:** half. The plume's ember and the lifted smoke work (02, 06: an orange-based plume that cuts the indigo). The flare is a warm point, not a beacon: about 14 x 8 px at 1080p from 410 to 460 m. The works' masses still read lighter than the sky (the teal domes and frame), which is the wrong way round for a dark industrial silhouette.
- **Colour:** the biggest remaining fail. The stoves, the head frame and the throat are `Ink.Slate`, which FLAT maps to `#2c8fbc`: the same teal family as the kit's Transit blocks (`#13a3ad`) and `AwnTeal` (`#12c6c0`) right in front of them (01, 02). The furnace shell and chimney are `Ink.Rust` = `#c9573c`, the same hue as the brick tenements (`#cf5a36`, 03, 04, 06, 07). So the works borrow both of the city's two loudest colours and stand apart from neither. Canon ASSET-090 and ASSET-093 show a dark rust-brown furnace and dull steel stoves, darker than everything round them.

## Layer table (capture at play camera vs canon)

| Layer | Canon (ASSET-090 / 093) | Game after | Verdict |
| --- | --- | --- | --- |
| Silhouette | Furnace cone + head frame the tallest mass; stoves a row of three under it; chimney taller still | Head frame tallest (good), stoves next, chimney thin; the cone and cast house hidden by halls/blocks from every street | Pass by day at 01/07, fail at 03/04 (sight line), gate (05) by design |
| Line | Heavy outline on masses, thin on the lattice | Outline holds; the lattice reads at about 4 px a beam at 400 m | Pass |
| Tone | Dark masses, two bands | The kit's three-step shade plus grime; values too high (teal domes lit at night) | Fail (value) |
| Colour | Rust-brown furnace, steel-grey stoves, sodium and fire | Teal stoves and frame, brick-orange shells | Fail: shares the kit's teal and brick |
| Glow | Fire at the chimney mouth and tap holes; lit monitor | Flare, monitor, hot rings, lamps: all present, all small at 400 m | Partial |
| Smoke | Dark plumes, fire-lit at the base | Dark by day, lifted and ember-lit by night | Pass |

## Ranked findings

1. **Fix 4, the works' palette (art-bible call, below).** The works share the kit's teal (`Ink.Slate` -> `#2c8fbc` in `BoardPalette.FlatBase`) and brick (`Ink.Rust` -> `#c9573c`). Cause: `HeroMesh.Col` goes through `DistrictView.KitColour` -> `BoardPalette.District`, the same map the kit buildings use, so a hero can't have its own colour today. Smallest change: a works-only colour path in `FoundryHeroes.Furnace.cs` (e.g. `WorksCol(role, tone)` returning fixed linear vertex colours with the same `0.88 + 0.12 * tone` ramp as `KitColour`), used by `FurnaceBody`, `Stoves`, `Chimney` and `GasPlant` only. Slice A and B heroes and the kit keep `m.Col`. Cost: 0 GPU (vertex colours on the same material and mesh, no new material, no new draw); the colour-role test (`FoundryHeroes.Shades`) needs the new roles listed. Risk: low; a FLAT-only path, so the boards look keeps `m.Col` unless kr0 wants both.
2. **The flare is too small and dimmer than the monitor.** `FlareH 6`, `FlareW 2.6` (design) x `WorksS 1.3` = a 7.8 x 3.4 m flame tapering to 35 % at the top. From the depot (about 458 m) that is 0.98 x 0.42 degrees, so about 18 x 8 px at 1080p (18 px per degree on the 60-degree lens), and it reads as about 14 x 8 because of the taper (measured on 02 and 06 after). Its colour `(1, 0.74, 0.36)` sRGB at the glow cap gives an HDR of (3.4, 1.73, 0.36), luminance about 2.0, *below* the boosted monitor (about 2.8). Fix below. Cost: 4 to 6 more glow quads; no draw.
3. **The monitor boost is half a hue shift.** `KitAmber` `#ffb82a` (linear 1.0, 0.48, 0.02) x `HeatLevel 2.4` x `MonitorBoost 2.5` = 6.0 in red, which `GlowVertex` clamps at `GlowGain 3.4`. Red gained 1.42x, green 2.5x: the monitor is about 2.1x brighter in luminance and yellower, not 2.5x. Fine as a look; say so in the comment, or lower `MonitorBoost` to 2.2 (green at 3.4, no change on screen) so the number is honest.
4. **The Uplink x 130 leg (03, 04) still hides the furnace body.** K8's 19 m floor is reached; only a route look point move or moving the block opens it. A map call, not a look fix; the flare at the size below would at least put a warm point over the roofline there at night (the head frame's tip already shows).
5. **The head frame lattice is the landmark's shape, and it is teal.** From 01, 06, 07 the thing that reads tallest is the frame, drawn in `Slate` 1 and 0 (teal), so the landmark's top looks like part of the Transit kit. Folded into fix 4 (frame to gunmetal dark).
6. **The second plume (the furnace top fumes) is small** and reads as a smudge beside the chimney's plume. Leave it: one plume plus the flare is a clearer read than two.

## Fix 4 for kr0: darker sooty shells, stove domes off the kit's teal

The bible's State palette (kr0 2026-11-16, Review Desk q-state-red-skin): red `#e0283c`, gunmetal (`StatePalette.Gunmetal #3a3d4d`, `GunmetalLight #5c6074`, `GunmetalDark #22232e`; the bible's `#3b4048`), white (`Bone #e8dcc4`), grey (`StatePalette.Grey #8a8f9c`), sodium orange `#ff9a2e`. The works are State industry, so they draw from this set. Hexes below are the role's lit tone (tone 2); the code's shade steps (`ShadowShade 0.45`, `MidShade 0.74`, `GrimeShade 0.55`) darken from there. For comparison, the kit in front: teal `#13a3ad` / `#2c8fbc`, brick `#cf5a36` / `#c9573c`, mustard `#eab03a`; the day sky reads about `#a9b4c8`, the night sky about `#262a5e`.

### Option A: gunmetal works, rust only on the chimney (the "issued" look)

| Part | Now | A |
| --- | --- | --- |
| Furnace shell, cast house walls | Rust `#c9573c` | Gunmetal `#3a3d4d` (hearth band GunmetalDark `#22232e`) |
| Stove drums | Slate `#2c8fbc` | Gunmetal `#3a3d4d` |
| Stove domes (lit cap) | Slate lit | GunmetalLight `#5c6074` |
| Head frame, throat, flues, roofs | Slate | GunmetalDark `#22232e` |
| Chimney | Rust + Ochre bands | keep Rust `#c9573c`, bands Bone `#e8dcc4` |

Trade-off: the strongest day silhouette (the whole works 3 to 4 value steps under the kit and the sky) and unmistakably State. But it drops canon ASSET-090's rust-brown furnace, and by night gunmetal sits close to the night sky's value: the works become lamps, rings and a flare with no mass, held only by the ink outline.

### Option B: soot rust furnace, gunmetal stoves with grey domes (my pick)

| Part | Now | B |
| --- | --- | --- |
| Furnace shell, cast house walls | Rust `#c9573c` | Soot rust `#643834` (Rust 40 % into GunmetalDark 60 %); hearth band `#4a2c2a` |
| Stove drums | Slate `#2c8fbc` | GunmetalLight `#5c6074` |
| Stove domes (lit cap) | Slate lit | Grey `#8a8f9c` (shade steps give `#666a73` mid, `#3e4046` shadow) |
| Head frame, throat, flues, roofs, trestles | Slate | GunmetalDark `#22232e` |
| Stove bands, hot-blast main, gas main | Rust `#c9573c` | Soot rust `#643834` |
| Chimney | Rust + Ochre bands | Soot rust `#643834`, bands Bone `#e8dcc4` (the key art's banded stacks) |
| Glow, lamps | Sodium, amber | unchanged: sodium `#ff9a2e` is the only warm light on the works |

Trade-off: the closest match to canon ASSET-090 and ASSET-093 (dark rust-brown furnace, dull steel stoves with a lit dome cap, sodium and fire the only warm notes), and the warm furnace vs cool stoves split keeps the three parts apart inside the group. The shells drop 2 to 3 value steps under the kit's brick and teal, so the works stand apart from the city by value, not hue. The grey dome caps still catch light at night, so the stove row keeps a shape against the indigo where Option A goes flat. Costs: the soot rust is a mix, not a literal bible hex (it is two bible colours blended; the art-director should record it as the works' "soot" if kr0 takes it), and it is still in the brick hue family, so the separation from the tenements is value only. Bone bands on the chimney are a bright note by day; drop them to Grey `#8a8f9c` if they pull the eye from the head frame.

### Option C: bone and gunmetal stoves, red-banded (the "clinical State" look)

| Part | Now | C |
| --- | --- | --- |
| Furnace shell | Rust | GunmetalDark `#22232e` |
| Stove drums | Slate | Bone `#e8dcc4` with two red `#e0283c` bands |
| Stove domes | Slate | Gunmetal `#3a3d4d` |
| Head frame | Slate | GunmetalDark `#22232e` |
| Chimney | Rust + Ochre | Gunmetal `#3a3d4d`, bands red `#e0283c` / Bone |

Trade-off: the brightest night read (bone drums catch the sodium lamps and the city glow, red bands echo the key art's hazard stripes), and it matches the open `faction.government` lore line (clinical white). But by day bone sits on the cream clouds' value and loses the silhouette, red on a building fights the "red is a government unit or laser" combat cue (BoardPalette keeps red to the annex stripe), and it is the furthest from canon ASSET-090.

### Pick: B

It is the only option that is darker than the city by day **and** keeps a shape by night, and it is the one the canon concept already draws. Do it together with the flare change below: the darker shells make the flare and the hot rings the brightest thing on the works, which is the night read we want.

## The flare: bigger, and a white-hot core

Yes, it is too small. Proposed numbers (design units, drawn x 1.3):

| | Now | Proposed |
| --- | --- | --- |
| `FlareH` | 6 m (7.8 m drawn) | 10 m (13 m drawn) |
| `FlareW` | 2.6 m (3.4 m drawn) | 5.5 m (7.2 m drawn) |
| Top taper | 0.35 | 0.5 (a fuller flame, less spike) |
| Screen size at 450 m, 1080p | about 14 x 8 px | about 30 x 16 px (1.65 x 0.9 degrees), about 3.5x the area |
| Colour | outer `(1, 0.74, 0.36)` sRGB at the cap: HDR (3.4, 1.73, 0.36), luminance about 2.0 | keep the outer; add an inner core quad pair at 45 % width and 70 % height, `(1, 0.92, 0.75)` sRGB at the cap: HDR (3.4, 2.85, 1.77), luminance about 2.9, so the core outshines the monitor (about 2.8) and blooms white-hot |

Cost: 4 more glow quads (core, both faces, two planes), no draw, no material. If it should read from every street even round a roofline, the next step is a camera-facing halo card about 3 flame widths wide (about 22 m drawn) on the existing `HlNeonHalo` path at about 0.35 alpha sodium; that one costs a draw, so only on kr0's word.

K25 check for kr0: the flare's top today is at (77 + 3 + 6) x 1.3 = about 112 m, about 15.3 degrees from the north street's west end (about 410 m). With `FlareH 10` it is about 117 m, about 16 degrees. The flame is a light, not a mass, and it does not reach the objective panel at the lens's 12-degree rest pitch in the captures, but it sits past the 14-degree exception, so it needs kr0's nod (or keep `FlareH 8` with `FlareW 5.5`: about 114 m, still about 2.8x the area).

## Not covered

- I did not see a capture of the K25 objective panel with the taller head frame; the after README says the exception holds at about 14 degrees.
- GPU cost is unmeasured; every change above is vertex colour or a handful of quads on the existing glow material.
- `BOARD.md` summary left to the orchestrator (this run was read-only plus this report).
