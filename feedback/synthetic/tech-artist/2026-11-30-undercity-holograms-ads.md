# Undercity look at night: holograms and ads (tech-artist review, 2026-11-30)

Mode: review (read-only on code). Question (kr0 2026-11-30): "the visuals of the map match the aesthetic, we can improve the look for the holograms and ads". Undercity first.

## How the frames were made

- Build: origin/main `04136b26f`, in a scratch checkout (`Metr0niks-ta-look`, removed after the run). Batchmode PlayMode with graphics, `-noaudio -hlnosave`, one Editor slot, closed at the end. The harness was temporary and is not committed.
- Scene `HardlightRaid`, `NewCampaign` + `DropIn`. That is the first op, a **Liberation**, so the insertion is (60, 205). Waves were off and enemies cleared. `LookProfile.SetNight(On)`, rain left at the game's rule (it rains at night).
- Camera: the live `ChaseCamera` in the view the game starts in. That view is **TopDown**: pitch 40 degrees down, FOV 52, lens about 23 m back and 23 m up. The frame's top edge is about 14 degrees below the horizon. My attempt to switch to the Chase view inside the harness did not take: the 07 frames are TopDown too, and I renamed them to match.
- 1920x1080, 4x MSAA, JPG q85. Folder: `art/hardlight/playtest/2026-11-30-undercity-look/`. Camera positions and the hologram's viewport position per shot are in `run.log`.
- No HUD in these frames, because the overlay canvas is not in a camera render. HUD overlap is judged from the S4 captures in `art/hardlight/playtest/2026-11-30-hud-strip/`.
- GPU ms: **not measured**. Batch `UnityStats` gave 414 to 938 draws and 0.24 to 1.2 M triangles per frame. Web cost below is reasoned from shader and draw counts.

| Frame | Where |
| --- | --- |
| `01-insertion-street` | Liberation insertion (60, 205), facing east |
| `01b-uplink-insertion-street` | Uplink insertion street (14, 418) |
| `02-liberation-market-square` | Liberation zone (ring at x160 z205), from x132 |
| `03-overpass-deck` | Overpass deck (337, 15, 440), facing south |
| `04-megablock-row-x440` | Megablock row along x 440 (the ad-screen street), facing north |
| `05-uplink-terminal` | State podium, terminal at (672, 262) |
| `06-hologram-close` | Podium, 45 m from the hologram's foot |
| `07-state-plaza-toward-hologram` | Podium (600, 21, 200) facing the figure |
| `07b-avenue-x470-toward-hologram` | Avenue x470 facing the plaza |
| `08-ad-screen-street` | 18 m from the first x 440 screen (439, 24, 178) |
| `09-ad-screen-market` | 16 m from a market mast screen (156, 9, 221) |

Earlier review the same day (FLAT look, red blots, `look ucsafered`): `2026-11-30-undercity-look.md`. This one covers only holograms and ads.

Canon compared: `art/levels/megacity/canon/megacorp-ads-v1.jpg` and `billboards-v1.jpg` (ASSET-030), `undercity-market-v1.jpg` and `undercity-stacks-v1.jpg` (ASSET-019), the ASSET-042 ad cuts (`b-*.png`), `art/style/hardlight-ink.md`. The Health-Link panel in megacorp-ads-v1 is the canon's only hologram: a translucent figure in a light cone from a projector puck, with horizontal scanlines and a bright rim.

## Layer table (holograms and ads; canon vs game)

| Layer | Canon | Game | Verdict |
| --- | --- | --- | --- |
| Line | Ink frame round every screen and board, and lamp brackets on top (billboards-v1). The hologram has a bright rim and no ink line | Screens have a flat amber frame and no ink line, because `Hardlight/Holo` has no outline pass. The hologram has a white grown rim pass | ok for the hologram; screens lack the ink frame |
| Tone | Screens are lit pictures: the field glows, faces and products sit in flat washes | x 440 screens are a dark glass panel with a 28% colour bar, a sun disc and glyph words, at one value (`UndercityLandmark.ScreensMesh` l.338-389). Lit boards get a flat grey flood added (`Billboards.Mesh.cs` `Flood` 0.4, l.50; TODO l.82) | **miss**: they read as signs, not ads |
| Texture | Hologram: fine horizontal scanlines, see-through core, a light cone and a base fade | `HlHolo` alpha 1 on the core (`uv1.x` 1), one sliding bright band at 0.3 lines/m, no cone, no base fade | **miss**: it reads as a flat red cut-out |
| Paper / haze | Neon cuts through the haze | Ad and hologram lights cut through fog (fine) | ok |
| Colour | Megacorp ads glossy and cold (cyan, magenta, pastel). State red and white. Neon is the only saturated light | Screens are amber `#ffc35a` and orange `#e8862a`, the same family as sodium lamps, windows and food signs (04, 08, 09). Yellow and white window grids are the most saturated thing in the megablock frames (04, 07b) | **miss** |
| Motion | Pirate-broadcast glitch, scanlines, flicker | Screens are static apart from a slow band sweep. The hologram rim breathes. No cut, no cycle, no glitch | **miss** |
| Placement and scale | One or two ads in every street view | At the default TopDown view **the hologram is in no frame**: its viewport y is 1.7 to 3 or behind the lens in every shot, and its base is at y 52 while the frame's top edge sits about 14 degrees below the horizon. Six tall screens on x 440 and three masts at the market; elsewhere 0 or 1 ad per frame | **miss** for the hologram, thin for ads |

## What breaks the aesthetic, ranked

1. **The hologram is never seen in play.** The 160 m figure floats at y 52 to 212 (`UndercityLandmark.HoloAt`, `HoloScale` 2). The default TopDown camera sees nothing above its own eye, so the figure is in no shot (`run.log`: holoVp y 1.71 to 2.98, or z < 0). This matches the 2026-11-24 re-tour (contact-H), so the problem is the view, not one bad spot. The only sign of it is the wet-street red wash (`HlNightPools` holo lobe). That reads as a soft red smear with no source, close in hue to the crew pink on the player's mech (07b, 01).
2. **The ads do not read as ads.** The x 440 screens have no picture: a colour bar, a disc and two glyph words in amber and orange. From the street at 40 degrees down, the near screen is a flat olive-yellow sheet with an orange frame filling the top of the frame (08). From 30 m it is one more warm vertical sign among the windows (04). The canon ads are pictures (faces, products, a doctor hologram). The ASSET-042 megacorp cuts already ship in the `BoardRefs.commerce` atlas.
3. **Warm monochrome.** Sodium asphalt, amber signs, yellow and white window grids and amber screens put everything in one hue family. The canon night is indigo with neon as the only saturated light, and pink and cyan read at a glance. Pink and cyan now belong to the Krew alone (kr0 2026-11-23), so the megacorp ads are where a cold, saturated second colour can come back.
4. **Overhead strings clutter the top band in TopDown.** At the market, the cables and yellow bulbs make dark horizontal bars across the top 20% of the frame (02). That is the band where the objective strip sits (`2026-11-30-hud-strip/liberation-hold-the-block-segments.png`). Near the masts they cover half the frame (09).
5. **The State plaza has no light source in frame.** The red band, rings and terminal read well (05, 06), but the podium is a lit floor with nothing glowing over it.
6. **Lit billboards wash out.** The `BoardKind` boards' lit faces add a flat grey `Flood` (0.4) on top of the picture, and the code has an open TODO for a textured glow (`Billboards.Mesh.cs` l.82). Few boards are in the default frames, so this ranks lower.

## Changes (ranked by look bought per cost)

Ownership: per BOARD.md and the brief, the thread "Finalize Hardlight district 1" owns the Undercity look and the toon shader files. It is not on BOARD.md yet. I read that as: `Runtime/Dressing/Undercity/*`, `Shaders/Holo/HlHolo.shader`, `Shaders/HlNeon.shader`, `Shaders/HlInkLit.shader`, `Runtime/Dressing/Billboards*.cs`, `Runtime/Feel/HlNightPools.cs` and `Runtime/Dressing/LookProfile.cs`. The Liberation thread holds the S4 HUD files (`Runtime/HlHud.cs`, `Runtime/Ui/ObjectiveStrip.cs`) until they are released. Every change below is view only (no `Sim/`, no hash, no protocol) and goes behind a `LookProfile` switch so kr0 can A/B it.

| # | Change | File(s) | Web cost | Who builds |
| --- | --- | --- | --- | --- |
| 1 | **Street-scale State holograms the default camera can see.** 2 to 4 projector holograms 18 to 30 m tall, standing on the podium edge, the plaza approach and one slum roof (kept clear of the Liberation ring and the terminal circle). Each gets a projector puck and a light cone, the canon Health-Link layout. Keep the 160 m figure for the skyline (Chase and Shoulder views, intro). Let `UndercityHologram` lean the figure back up to 30 degrees toward a high camera. The current `_Dim` (24 to 60 m) stays, so none hides a fight. Needs kr0's yes: this is the re-tour's open item 3 (a lower or larger hologram) | `UndercityLandmark.cs` (`HoloSpots`, `Mount`, reuse of `HologramMesh` at scale 0.25 to 0.4, cone mesh), `UndercityHologram.LateUpdate` | +1 transparent draw per figure (about 1.5k triangles each), fill only where it covers the screen; none cast shadows | D1 thread (tech-artist under its claim) |
| 2 | **Hologram shader in the canon hologram language.** A see-through core (alpha 0.55 to 0.7, rim pass stays opaque and bright). Fine horizontal lines fixed in world y (2 to 3 per metre at street scale, 0.6 on the landmark) under the existing sweeping band. A 15% fade at the base into the puck. A glitch every 4 to 8 s for 0.12 to 0.2 s: 1 to 3 bands shift 0.5 to 2 m sideways and dip in alpha (hash on `floor(_Time.y * rate)`, vertex stage). Red and white only | `Shaders/Holo/HlHolo.shader` (fragment and vertex), material floats set in `UndercityLandmark.Mount` | ALU only (+about 12 instructions), no variant, no new pass | D1 thread |
| 3 | **Ad screens show pictures.** Map the ASSET-042 megacorp cuts (`b-nutrient`, `b-titan-flex`, `b-umbrella-family`, `b-holo-doctor`, `b-pill-pack`, `b-metro-fuel-a/b`, `b-exec-smile`, `b-helper-bot`) onto the x 440 and market screens. The picture is self-lit at night: emission = picture x gain, with no grey flood. Add a thin ink frame and a 2-per-metre scanline mask. Do the same for lit `BoardKind` faces (closes the `Billboards.Mesh.cs` TODO: `_EmissionFromVertex`-style textured glow in place of `Flood`) | `UndercityLandmark.ScreensMesh` (uv0 from the `BoardRefs` rects), a texture path in `HlHolo.shader` (uv1.z flag, as `HlNeon` does) or a new `Shaders/Holo/HlScreen.shader`. `Billboards.Mesh.cs` `BoardMaterials`/`SetBoardGlow` and one line in `HlInkLit.shader` | 1 texture sample per screen pixel. The commerce atlas already ships (no new download). Still one mesh, one draw | D1 thread |
| 4 | **Ad motion.** Each screen cycles 2 or 3 cuts every 6 to 10 s, phase-staggered by `Look`, with a 0.2 s cut (scanline wipe or a 3-frame block glitch). The word band scrolls slowly. One cycle in six, a "pirate broadcast" frame: a crew-pink tag with glitch blocks, the Krew hacking the feed (canon megacorp-ads Titan-Flex panel). All in the shader: the atlas rects go into uv2 and uv3, and the index is `floor((t + phase) / period) % n`. No per-frame script, no mesh rebuild | `UndercityLandmark.ScreensMesh`, `HlHolo.shader` / `HlScreen.shader` | ALU only | D1 thread. The pirate frame needs the art director's and kr0's ok (crew colour on a megacorp face) |
| 5 | **A megacorp colour of its own.** Amber and orange collide with sodium lamps, windows and food signs. Proposal: a cold pair kept apart from crew pink and cyan, State red and sodium, for example ice white `#e8f4ff` with violet `#8f7cff`. This is the art director's wording to settle for kr0: the style guide's proposed "glossy cyan and magenta" conflicts with kr0's 2026-11-23 rule that pink and cyan are the Krew's only. The code comment at `UndercityLandmark.cs` l.18 still says "cyan and magenta" while the code uses amber (l.44) | `UndercityLandmark` `AdAmber`/`AdOrange`, `BoardRefs.CommerceTint` | none | Art director wording first, then the D1 thread |
| 6 | **Face the top-down camera.** (a) Cant the x 440 screens 15 to 20 degrees down toward the street. (b) Add 3 to 5 rooftop billboards along the routes, canted 30 to 40 degrees back so they face a 40-degree camera (the rooftop kind already exists). (c) Project the ad picture on the wet asphalt in front of each big screen: the light-pool path with the cut as a cookie, a Jet Set Radio-style floor ad, and what TopDown sees most. Density target: 1 to 2 ad reads per default frame on the routes, 0 in the Liberation ring's middle and on the podium fight floor | `UndercityLandmark.TryScreen`, `Billboards.Place.cs` / `Billboards.Mesh.cs` (rooftop tilt), `HlNightPools.cs` (picture pool) | (a, b) inside existing batches; (c) 1 texture sample in the pool pass | D1 thread |
| 7 | **Give the red wash a source and a shape.** Tie the hologram's wet-street lobe to the street projectors (#1), so every red pool sits under a visible emitter. Push it to State red `#e0283c` at lower saturation with a scanline-striped or emblem edge, so it reads as light from a sign and not as fog or crew pink. Ad spill (`SpillWarm` cream) takes the screen's colour and pulses on each cut | `HlNightPools.cs`, `LookProfile.WetHolo`, `Billboards.Mesh.cs` `SpillWarm` | none (uniforms) | D1 thread |
| 8 | **Keep the HUD band clean.** In TopDown, overhead strings, cables and bulbs within about 25 m of the lens stipple out, extending `HlLineDepthClip` (the Line flag already dithers past 45 m) with a near-camera fade. Holograms and screens dim to 40% where they fall in the objective strip's screen box (screen-space test in the shader, box from a global the HUD sets) | `Shaders/HlNeon.shader`, `UndercityPlan` overhead (market), `HlHolo.shader`. One `Shader.SetGlobalVector` line in the HUD | ALU only | Shaders and overhead: D1 thread. The global line: change request to the Liberation S4 owner (`HlHud.cs` / `ObjectiveStrip.cs`) |

Outside the hologram and ad scope, noted for the D1 thread: the window grids are brighter and more saturated than any neon in 04 and 07b. `look ucwindim` exists and is off by default (District 1 item 3); turning it on is the cheapest step back toward "neon is the only saturated light".

## Risks

- #1 and #6c add transparent and pool layers over fights. Keep the `_Dim` rule, keep the Liberation ring and terminal circle clear, and check enemy and reticle read in one fight frame before landing.
- #4's pirate frame puts crew pink on a megacorp face, which is a palette rule question for kr0.
- #3 depends on the cuts' garbled-word bands: use `BoardCut.Pic` (clear of words) or the slogan cuts only, so no image-model text shows.
- Web: none of these adds a pass or a keyword variant. #1 is the only new draw. Fill from a 30 m figure at 40 m is small next to the existing fog and rain.

## Open questions for kr0

- The hologram: street-scale projectors (#1), or a camera that tilts up, or the red wash alone (re-tour item 3)?
- The megacorp colour pair (#5) and the pirate-broadcast frame (#4).

Sim hash check (review, no code changed in the repo): `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Core | sha1sum` = `da39a3ee5e6b4b0d3255bfef95601890afd80709` before and after (empty diff).
