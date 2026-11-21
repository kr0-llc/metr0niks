# Foundry kit slice 2b, rain and fog: look review (tech-artist, review mode)

2026-11-20. This review is read-only on code. Branch `claude/project-thread-udktbq`, code at `ba7109c3` (slice 2b) and `b3067cfa` (rain, fog, lamp glow). Captures were taken at the same cameras with kit off and kit on: `art/hardlight/playtest/2026-11-20-foundry-kit/s2b/`. Day is `look night 0` and night is `look night 1`. The extras are night street shots with the kit on: `night-street-fog-off`, `night-street-rain-off`, `night-street-quality-low`, and the mid view with `look lineweight 1` (`kit-on-mid-day-lw1-night.png`, which is a night capture despite its name).

**Canon target (ASSET-079, art canon):**
- `art/levels/foundry-belt/canon/kit-concept-a-jsr-street-v1.jpg` (kr0's named target for the street at night)
- `kit-concept-a-jsr-district-v1.jpg` (starred)
- `kit-concept-b-overwatch-street-v1.jpg`

ASSET-081 is still at review, not canon. My previous report is `2026-11-20-foundry-kit-slice-2-look.md`.

**Sim hash:** `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum` = `da39a3ee5e6b4b0d3255bfef95601890afd80709` (no diff) at the start and at the end. This review changes no code. GPU cost was **not measured**. Every ms figure below is an estimate from the shader code, and the real numbers still need kr0's PC.

## What the concept does that the game does not (the root cause)

In concept A, the **walls are warm**: brown, rust and greige masses. The **roofs are cool**: slate-grey corrugated sawtooth. The light is **amber**: orange clerestory strips with dark mullions, and sodium lamps that throw hard trapezoid cones onto warm ground pools. The indigo is in the sky and the shadows, not on the walls.

The game has this the wrong way round. The hall mass is `Ink.Slate` (`KitPlan.cs:121`), which turns saturated royal blue under the night wash. The roof decks are rust, and they read as terracotta clay tile. The glow is cream (WinWarm), not amber.

Measured over the whole frame, the mean R minus B on `street-night` is -53.9 with the kit off and -43.7 with the kit on. The share of warm pixels goes from 3.98 % to 4.77 %. So the kit makes the street warmer only by a hair, and it is still a blue picture. Concept A's street is about half warm.

## Verdict per view and time

| View | Day: kit on beats off? | Night: kit on beats off? |
| --- | --- | --- |
| Street 6 m | **Mixed, leaning yes.** The structure now reads: a first-floor furnace strip on both walls, a rust frame and cornice, a darker base, roller doors. The voxel face's pale pink and cyan cells are gone, which is cleaner. The walls are still the same blue as kit off. | **Mixed.** The furnace strip at street height is the one real gain: it is continuous and visible from the lane. It is not warmer, though. The strip is cream, the walls are royal blue, the lamp halos are small salmon discs and the cones barely show. Kit off has more lit windows high on the walls, so it looks about as alive. It does not read like concept A yet. |
| Mid 22 m | **Mixed.** Pilasters, the band and the cornice give the structure B asks for, which beats kit off's noisy blotched voxel grid. The plated bays read as scattered rust stickers (see below). | **No.** Kit off shows about 50 lit window cells across two faces. Kit on shows about 8 lit panes plus the band (bright-pixel share 1.54 % with kit off, 0.95 % with kit on). The facade goes dark and blotchy. The plates darken to maroon blobs. |
| High 90 m | **Mixed, leaning no.** The roof decks read as Mediterranean clay tile, a small brick-bond pattern in terracotta. The concept's roofs are slate corrugated sheet. The tile also fights the sawtooth steps, so the tooth rhythm reads less than in kit off. | **No.** No north light shows on any roof at night. The warm-pixel share falls from 21.6 % (kit off: rust roofs plus lit cells) to 5.5 %. The concept's signature from above, rows of orange glazing, is missing. |

### The specific questions

- **Plated hall-middle bays: stickers, not plating.** `build_kit.py:124-137` puts three plates of 1.2 to 1.7 m at offset, overlapping positions on each 4 m bay. They are trim-coloured (rust) and outlined. `MidRoll` picks a plated bay per bay at random. At 22 m the result is a confetti of rust rectangles at random heights with no alignment to the bay grid or the floor line. Designed plating reads as courses: whole-bay or multi-bay sheets on one floor with aligned seams, a tone of the mass rather than a contrast colour. Neither concept A nor B has patch plates on halls. A uses rust streaks for that wear.
- **Lit window share at mid height by night: too low.** Window bays are a minority of hall middle bays. Only a share of them is lit, rising from 16 % by day to 45 % at night (`LitPct`, `NorthLo`/`NorthN`), so lit panes are roughly 5 to 8 % of middle bays. Kit off's voxel schedule lights about 45 % of cells. The schedule is wired correctly: the mid capture has more lit panes at night than by day. There are just too few panes to light.
- **Furnace band at street height: pass on placement, fail on colour.** It sits on the first floor over the 8 m base, it runs unbroken, and the 6 m camera sees it. That was finding 4a last round, and it is done. But it reads cream-white with faint mullions. In concept A it is saturated amber `#ff9a2e`-ish, with dark mullions and a hotter bottom edge, and it is the warmest thing in the frame. It also looks about the same by day and by night.
- **Rust-textured roofs: wrong material.** See High above. Swap the colours: slate deck, rust or ochre trim and walk ring, and orange glazing on the north lights.
- **Line weight 0 vs 1 (mid 22 m, night): 1 is better. Make it the default.** At 22 m the silhouette ring is already 2 px, so `lw 1` mostly does what the seam rule says it does: pilaster bevel lines and plate outlines go lighter (dark-pixel share 12.5 % to 9.4 %, which includes shadow). Roof teeth, the corner and the cornice keep their weight. The facade reads more like A's thick outer line with few inner lines. It costs nothing (a global float). Line weight at 60 and 140 m, where the 2 px floor and the 70 m seam fade really act, still needs captures.
- **Fog density and lamp halos and cones against the concept: too faint and too cool.**
  - The fog itself (`HlFogRules`: 0.0065 per m, starting at 14 m, halving every 6.3 m up) is almost invisible at street scale. `night-street-fog-off.png` and `kit-on-street-night.png` differ mainly in the halos, plus a little haze at the far end of the street.
  - The fog colour is the indigo horizon times 0.9. The concept's street end dissolves into a warm orange and violet glow.
  - The halos are 2.2 m discs. Additive sodium over indigo turns them salmon or pink.
  - The cones (`ConeGain 0.3`, 2.6 m bottom radius, two bands at 0.5 each) show only as a faint warm smear on the walls.
  - There is **no ground pool**. In A, the warm pools on the street and the hard-edged trapezoid cones are most of the warmth.
  - The halos are tied to `look fog`, so fog off or quality low also removes all lamp glow.
- **Rain: pass.** The streaks are 1 px, sparse and white. They read as rain, do not hide units, and disappear on quality low (confirmed in `night-street-quality-low.png`). `night-street-rain-off.png` is otherwise identical, so the cost is only the streaks. Nice to have later: streaks warm up inside the lamp cones (flecks already do), and a wet sheen that reflects the cones. Neither is needed to beat kit off.
- **Performance (estimate, unmeasured):**
  - Fog pass: one full-screen triangle, about 30 ALU and one depth tap, roughly 0.05 to 0.1 ms at 1080p on desktop.
  - Glow pass: at most 160 lamps x 4 triangles, additive, with small overdraw. Under 0.05 ms.
  - Line weight: 0.
  - Per the README, the kit adds about 35 draws, about 0 SetPass and about 26 to 48k triangles at the slice 2 cameras.
  - Frame-time numbers for s2b are still owed.

## Ranked changes (smallest first; each closes a gap at street or mid, day or night)

| # | Change | File | Builder | Cost (est.) | What it buys |
| --- | --- | --- | --- | --- | --- |
| 1 | **Glow is amber, brighter at night.** Kit glow emission from WinWarm cream to a deep amber (core near `#ff9a2e` toward `#ffb347`; the art-director confirms the hex as *working*), times `lerp(1.0, 1.8, _HlNeon.x)` so the band and panes swell at night. Check whether that night gain already reaches the kit glow; the captures say it does not. Make `look lineweight 1` the default at the same time. | `unity/Assets/Hardlight/Runtime/DistrictView.Kit.cs:182-188`, `Feel/HlLook.cs:36` (default) | implementer (hex: art-director) | 0 ms, 0 variants | The furnace strip becomes the warm hero of the street, as in A. Cleaner seams at mid. |
| 2 | **Swap warm and cool: warm walls, slate roofs.** Hall mass `Ink.Slate` becomes a warm mass (rust-brown or a new working "hall greige"; never near `#e0283c`), with trim the darker partner. The roof deck and walk ring (`VDeck`, `VWalk`) take slate. Repaint the roof deck strip as corrugated sheet (long ribs along the slope), not clay tile. | `Runtime/Dressing/Kit/KitPlan.cs:121` (hall recipe), `:772-799` (deck colours); `art/hardlight/kit/foundry/blender/paint_atlas.py` and `trim_layout.json` (deck strip) | implementer (recipe), art-director (atlas, palette pair) | 0 ms (vertex colour, same 2048 atlas) | The single biggest "warmer than kit off" lever, day and night. The roofs stop reading Mediterranean. Keep the night wash: the walls go warm-violet, not orange. |
| 3 | **Warm fog low, cool fog high, a bit thicker.** In `HlStreetFog` pass 0, lerp the fog colour by the sample's height above the street, from a sodium-tinted dusk (horizon mixed about 35 % toward `#ff9a2e` at y below 6 m) to today's horizon by about 25 m. Raise `Density` from 0.0065 to about 0.009 so the street end sinks the way it does in A. Keep `Start` at 14 m so the mech stays crisp. | `unity/Assets/Hardlight/Shaders/HlStreetFog.shader` (Fog pass), `Runtime/Feel/HlLookFog.cs:21` | tech-artist | about 3 ALU per pixel, 0 passes, 0 variants | A warm far end with neon cutting through, which is the concept's depth read. |
| 4 | **Sodium cones and ground pools that read.** `ConeGain` from 0.3 to about 0.55. `ConeBottomR` from 2.6 to about 4.5 m: A's cones fan to roughly a lane width. Add a third sprite per lamp, a flat two-band ink ellipse on the street under the head (about 6 x 4 m, core plus wash, alpha about 0.35), so the lit ground shows. Halos: shrink the outer wash and add a little white to the core so they stop going salmon over indigo. Keep the lamp glow on when `look fog off` (only quality low drops it). | `Runtime/Feel/HlLookFog.cs` (constants, `FogShown` split), `HlStreetFog.shader` (Glow pass), `Runtime/Feel/HlWeather.cs` (glow mesh, +4 verts and 2 tris per lamp) | tech-artist | +2 triangles per lamp (at most 160), additive ground fill, under 0.05 ms | "The sodium lights going through." This is most of the warmth in A's street. |
| 5 | **Lit window rows on hall middles and north lights from above.** On a hall's street-facing long faces, put one continuous row of window bays per middle floor: about 50 % of middle bays, in runs of 3 or more, not singles. The night share stays at 45 %. Separately, find out why no north light shows in `kit-on-high-night.png`: either the Rust deck is laid over the tooth slopes, or the north-light rolls never pass the schedule. | `Runtime/Dressing/Kit/KitPlan.cs` (hall middle weights near :102-107, `MidRoll` to runs; roof strip vs deck near :743-799) | implementer | about 2 triangles per extra pane, glow submesh only | Mid at night is no longer darker than kit off. High at night gets the concept's orange teeth. |
| 6 | **Plating as courses, not stickers.** Rework `bay-plated`: one or two full-width sheets per bay (4 m wide, 1.5 to 2 m tall), seams on the bay edges, a rivet line, in the mass colour one tone darker (not trim rust). Lay plated bays in horizontal runs across 3 or more neighbours on one floor, and never a plated bay alone. Add A's wide rust streaks under the band and the cornice instead. | `art/hardlight/kit/foundry/blender/build_kit.py:124-137`; `KitPlan.cs` (`MidRoll` runs); `KitMeshes.cs:357-378` (plate colour role) | art-director (piece), implementer (placement, colour role) | 0 ms, fewer triangles | Mid reads as designed cladding. Removes the "random rust stickers" read that undoes the kit's purpose (kr0: "so the buildings don't look random"). |

## Turn `look kit` on by default for the Foundry?

- **Not yet.** Today kit on is mixed at street, worse at mid and high by night, and mixed by day.
- **After 1, 2, 4 and 5: yes for the Foundry.** Those four make the street at night warmer than kit off, and mid at night at least as lit. 3 and 6 make it read like concept A rather than merely beat kit off.
- **Rain and fog:** keep rain on for op 2 at night now. Keep `look fog` on, since it is cheap and harmless, but it earns its place only once 3 and 4 land.
- **Gate:** before flipping the default, re-capture the same six views (plus 60 m and 140 m for line weight) and measure frame time kit on vs off on kr0's PC.

## Open (needs kr0's PC)

- GPU ms for the fog and glow passes, line weight 1, and kit on minus kit off at 1080p and on WebGL. None of it is measured.
- A moving capture (10 s orbit at 22 m and 60 m) for shimmer under `lineweight 1`, and rain motion.
- The cause of the missing north lights at night (change 5) needs an Editor look.

## Proposed wording for the art director (not canon; for ASSET-081 / section 13)

"Halls: warm masses (rust-brown or greige) with slate corrugated roofs. Amber is the only warm light: the furnace strip, the windows and the north lights. Plating comes in courses of whole bays, never as single patches."
