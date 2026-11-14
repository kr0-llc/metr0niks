# Lights review: day, night and the blend between (tech-artist, review, 2026-11-14)

Asked by kr0 (2026-11-14): start in DAY, change to night gradually when the boss comes, no ambient rain for now, lights optimized and improved. Read-only: no code, asset or Sim edits. Sim hash rule: `git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum` = `da39a3ee5e6b4b0d3255bfef95601890afd80709` (empty diff) before and after. Canon checked: `art/levels/megacity/canon/avenue-canyon-v4.jpg` (rain, wet overcast, neon accents: closer to dusk than to day; **no canon image shows a bright day**, see Open questions), `art/style/hardlight-ink.md` pillars.

## 1. Inventory and before measurements

Counts come from code (file:line); ms are measured only where the table says so, else estimated for an RTX 3090 at 1080p.

| Item | Night (today's default) | Day (`look night off`) | Where | Cost |
| --- | --- | --- | --- | --- |
| Directional "Moon" | 1, soft shadows, strength 1 | same light, `Day` values | `HlRunner.cs:122-126` | see shadows |
| Shadow cascades | 4 (splits 12/29/54%), 50 m, 2048 map, soft quality High | same | `PC_RPAsset.asset:57-69` | est 0.3 to 0.8 ms CPU at 100 mobs (mob research: 15 to 25% of render CPU at 200); unmeasured |
| Lamp point lights | 4 (range 22, 2.6, repick 0.5 s) | 0 (root hidden) | `HlWeather.cs:17,91-101` | est under 0.05 ms |
| Neon spill point lights | 16 (range 6 to 10, SpillLayer, repick 0.5 s) | 0 (`NeonOn` false) | `HlNeonSpill.cs:27` | est 0.05 to 0.1 ms |
| Dressing "neon pool" lights | **18, always on, range 20, 2.4, Default layer: they light enemies and mechs** | **18 still on** | `HlDressing.cs:31,430-442` | est 0.05 to 0.1 ms |
| Muzzle, ability, pod lights | none (only `GarageKit.cs:141`, garage scene) | none | grep `AddComponent<Light>` | 0 |
| Additional lights total | **38** | **18** | Forward+ (`m_RenderingMode: 2`), far under the 256 cap | per-pixel loop in `HlInkLit.shader:326-353` |
| SSAO | full res (`Downsample 0`), depth-normals source, medium samples, high blur | same | `PC_Renderer.asset:71-83` | est 0.25 to 0.4 ms GPU |
| Bloom / LUT | threshold 1.1, 1.25, scatter 0.68 + 32^3 LUT at 0.5 | InkGrade's bloom (1.0), no LUT | `HlLut.cs`, `HlNeonMath.cs:188` | est 0.2 to 0.3 ms plus 0.05 |
| Window math | `HlWindow` per facade pixel (to 160 m) | old `step(0.84,k7)` cells at 1.0 | `HlInkLit.shader:243-247` | ALU, inside the lit pass |
| Ambient rain | 500 particles + `GetParticles`/`SetParticles` every frame | hidden | `HlWeather.cs:106-112` | est 0.05 to 0.15 ms CPU |
| Moving-light pop | spill and lamp lights teleport every 0.5 s | | `HlNeonSpill.cs:97-104` | visual, not ms |

Measured (Linux dev player, OpenGLCore, RTX 3090, `mobperf-100.json`, seed 4242, 45 s probes, audio off, temp config dir; `tuning-runs/2026-11-14-lights-review/`, build of 2026-11-13). Machine load average at start 3 to 6 (one run at 10). Three runs each, alternated.

| Config (avg ms, runs 1/2/3) | 1080p mean | spread | P99 mean | note |
| --- | --- | --- | --- | --- |
| Night + neon (default) | 3.53 (3.52, 3.64, 3.42) | 0.22 | 5.42 | n1 reran after a first-launch segfault with a fresh config dir |
| Night, `look neon off` | 3.45 (3.55, 3.40, 3.40) | 0.15 | 5.27 | |
| Day, `look night off` | 3.43 (3.47, 3.43, 3.39) | 0.08 | 5.30 | |
| 4K night + neon | 7.45 (7.24, 7.65, 9.30*) | | | *started at load 10, 21.7 ms P95: discard, median of the other two |
| 4K day | 7.17 (7.32, 6.92, 7.26) | 0.40 | 9.82 | |

Reading: the three looks sit inside each other's spread. Night costs at most +0.1 ms over day at 1080p and about +0.2 ms at 4K; that is not resolvable on a shared machine and not the cost to chase. The frame is mostly CPU and submission: 3.5 ms at 1080p against 7.2 ms at 4K means the pixel-bound part is about 0.6 ms per megapixel, so about 1.3 ms at 1080p on this card for SSAO, outline passes, bloom and the lit shader together. A GPU four times slower pays about 5 ms for that: the pixel passes (SSAO, bloom, the light loop) matter on low-end, the light count itself matters less than the shadow submission. No GPU timer on OpenGLCore; CPU savings below are estimates from `research/2026-11-13-mob-performance.md`.

## 2. Optimizations, ranked by saving per risk

| # | Change (smallest) | Saves (est) | Risk | Must not regress |
| --- | --- | --- | --- | --- |
| 1 | **Rain off by default** (section 5): rain root inactive, no per-frame `FadeRain` | 0.05 to 0.15 ms CPU | none | lamps, barricades, sky |
| 2 | Day: the 18 dressing pool lights off (a day pool of coloured light is wrong anyway). Night: cull the 18 to the 6 nearest the camera, skipping those behind it (reuse `HlNeonSpill.SelectNearest`) | 12 to 18 lights; 0.05 to 0.1 ms, more on weak GPUs | low: they are the only neon light on mechs and enemies | mech and enemy colour pools at night: capture before and after at the game camera; tells stay emissive |
| 3 | Spill 16 to 12 with a hysteresis fade (a light fades 0.25 s out, moves, fades in) instead of teleporting | 4 lights; removes the 0.5 s pop | low | pools under signs near the mech |
| 4 | **URP asset change** (`PC_RPAsset.asset`): cascades 4 to 2 (split 0.25), distance 50 to 40 m. The hatch fades to zero at about 41 m (`HlInkLit.shader:~340`, `1.6 - d/26`), so no hatching is lost; far ground loses its shadow shape | 0.3 to 0.8 ms CPU at 100 to 200 mobs, fewer shadow draws and one fewer pass of the biggest casters | medium: shadow edges at 10 m (cascade border) and distant towers read flat | contact hatch near the mech, enemy shadows at 10 to 40 m; kr0's yes needed |
| 5 | **URP asset change** (`PC_Renderer.asset`, SSAO feature): `Downsample 1` | 0.15 to 0.25 ms GPU; more on weak GPUs | medium: `crowd` hatch thresholds (0.12 to 0.28) were calibrated at full res; hatch may shimmer | AO hatch in crowded corners; retune thresholds from a capture |
| 6 | **URP asset change**: soft shadow quality High to Low (`m_SoftShadowQuality 3 to 1`) | est 0.1 ms GPU | low: the ramp quantizes the edge | band edges on mech and ground |
| 7 | `look quality low` switch (a look value, not an asset): spill 0, pool 4, no LUT, bloom off, rain off. Applies 1 to 3 at run time; the asset changes stay kr0's | the low-end answer without touching the asset | low | the default is unchanged |
| 8 | Bake static emissive into the lit shader instead of lights | already done: windows, signs and lamp heads are emissive, not lights | none | do not add lights for them |
| 9 | Light layers | already used (SpillLayer, 1u << 1); add a `PoolLayer` only if #2 is not enough | none | |

Not recommended: lowering the actor-line widths or touching `HlInkOutline` for savings. 6 px mech and 3.2 px enemy lines are not light-dependent and stay as built. The `_HlNeon.y` grade in `HlInkOutline.shader:212-231` may be lerped, not removed.

## 3. Day lighting and the day-to-night blend

### 3a. Day look (round 2, fits the ink pillars; neon stays subtle)

- **Sun:** warm cream `f4ecdc` (today's day key), elevation 40 to 45 deg, same yaw as the moon (-38) so a mech's long shadow falls toward the lens-left; intensity 1.2. Direction stays fixed through the blend (a rotating key makes every toon band edge crawl across walls and the shadow map shimmer); only colour and intensity move.
- **Soft ink shadows:** keep two bands; the shadow band stays cool violet (`0.43,0.44,0.64`, already InkGrade's v2 tint) with the wash bloom at the edge. Soft shadows at quality Low (#6).
- **Ambient gradient** (biggest day gain for about 0 ALU): ambient never reaches a facade today (`HlLook.cs:60-62`). Tint the shadow band in `HlInkLit` by normal: up-facing sky blue `b9c4ea`, side and down-facing warm ground bounce `e8c9b8`. Still two bands, now with a believable day bounce.
- **Sky gradient and clouds:** draw them in `HlInkOutline` where the sky is already shaded (`_HlSky`, lobes at `:47-53`): top `0.4,0.46,0.62` to horizon `0.64,0.67,0.79`, plus 2-octave procedural cumulus as flat cream shapes with a pen outline and a blue underside, drift 0.5 deg/s, no texture; clouds go indigo and take the pink and cyan lobes as the blend advances.
- **Rim and bounce:** reuse the mech skin rim (`_SkinRim`); add a cream rim on actors from the sun side only if captures show mechs lost against bright walls.
- **Contact shadows:** SSAO crowd hatch already does this; a blob shadow under mechs is not worth the extra renderers.
- **Window and sign glow in day:** today the day branch lights `step(0.84,k7)` cells at 1.0 and the 2.4-intensity signs and 0.55 halos run at full all day. Day target: windows off except about 6% faint warm, signs at 0.25 with no halo bloom, lamp heads dark.
- **Day gaps found:** barricades and lamp posts are hidden in day (`HlWeather.Apply` hides the whole root), so the red barricades the canon places at the avenue end vanish; show posts and barricades always, lamp light and head glow follow the blend. Day bloom is InkGrade's threshold 1.0: check cream walls at key 1.2 stay under it.

### 3b. Blend(t): one pure function

`HlDayNight.Blend(float t) -> LookValues` (EditMode-testable like `HlNeonMath`): linear-space colour lerps over three keys, **Day (0), Dusk (0.5), Night (1)**, with smoothstep on t. Dusk is a real key (key `ffa07a`-ish warm, sky horizon pink): a straight Day-to-Night lerp passes through grey. It covers sky top and bottom, background, fog colour and start/end, ambient, key colour and intensity (1.2 to 0.55), shadow tint, paper tint (0.2 to 0.08), `_HlGrade`, `_HlSky` and lobe weight (0 to 1.6), grade saturation (`_HlNeon.y` 1 to 0.82), bloom (threshold 1.0 to 1.1, scatter, tint), LUT contribution (0 to 0.5), and the amounts below.

**Driver (sim-derived, view-side, same on both machines):** `target = Phase<=Approach ? 0 : Phase==Boss ? clamp01((Tick - PhaseTick - Delay) / Dur) : 1` using `Raid.Phase`, `Raid.Tick`, `Raid.PhaseTick` (`RaidExtract.cs:192`, 60 Hz). `PhaseTick` resets at Charge (`:210`), so Charge and Choose read 1. If the boss dies before Dur, `t` would jump: the view slews its own `t` toward `target` at most 1/Dur per second (visual only, never read by the sim). **Dur 45 s (30 to 60), Delay 4 s** so the 6 s landing owns the screen and the sky starts moving as the boss stands up.

**Schedule on t** (per-object stagger by a hash of the sim seed and the object index, never a RNG or the clock):

| Channel | on at | full at | note |
| --- | --- | --- | --- |
| Sky, fog, ambient, key | 0 | 1 | key colour passes the dusk key at 0.5 |
| Lamps (sodium) | 0.15 | 0.45 | first lights of dusk; stagger across lamps |
| Signs and halos | 0.25 | 0.65 | per-sign threshold plus one or two flickers (2 Hz max) |
| Windows | 0.40 | 0.95 | per-room threshold: rooms light one by one |
| Spill pools, pool lights | 0.50 | 1.0 | intensity ramp, fade-swap (#3) |
| Saturation, bloom, LUT | 0.30 | 1.0 | LUT component kept present, `active` only above 0.02 |

### 3c. Step toggles that must become continuous (and the pop each causes)

| Today | Where | Pop if left | Fix |
| --- | --- | --- | --- |
| `LookProfile.Night` picks Day or Night set | `HlLook.ApplyProfile:103` | whole screen jumps | stays the A/B switch; `ApplyProfile` takes `Blend(t)` each frame instead (clamp: Night forces t=1, `night off` forces 0) |
| `NeonOn` bool, `_HlNeon.x > 0.5` | `HlInkLit.shader:243,362`, `HlInkOutline.shader:212,231` | windows and fog correction switch at once | make `x` 0..1; mix the two window branches (a uniform branch, free); lerp the outline grade |
| Facade writes only at night | `HlLook.cs:116` | shadow tint, paper, grade jump at t=0 | add Day values equal to InkGrade's, write every frame |
| `Weather.Apply(night)` SetActive of the root | `HlWeather.cs:82-87` | lamps and barricades appear in one frame | always active; lamp light and head emission scale by the ramp |
| Spill and pool `enabled` | `HlNeonSpill.cs:97`, `HlDressing.cs:441` | pools blink | intensity ramp, fade-swap |
| `HlNeonPost` bloom snapshot, `IsNeon` exact-equals | `HlLut.cs:47-68` | **high risk**: a lerped bloom is read as "not neon" and snapshotted as the original, then the profile drifts | keep two fixed endpoints in `HlNeonPost`, own the bloom through `Blend`, never snapshot mid-blend |
| ColorLookup add/remove | `HlLut.cs:75-93` | a post pass appears: possible one-frame hitch | add once at start, contribution 0, `active` toggled |
| Volume saturation `NeonOn ? 0 : -18` | `HlLook.cs:125` | none in the new default (day 0, neon path 0), but the `neon off` night path jumps | lerp |
| Neon sign `_Intensity 2.4`, halo 0.55 | `HlDressing.cs:660-661` | signs full in day | drive from a global `_HlSignOn`, material untouched |

## 4. Rain: what turns it off

`HlWeather.BuildRain()` makes `rainRoot`, one ParticleSystem (500 strokes, opaque `HlPalette.Shard` material), a child of the weather object. `Apply(night)` shows the lamp/barricade `root` and `rainRoot` together (`HlWeather.cs:85-86`); `FadeRain` returns early when the rain object is not active, and lamp picking is separate (`PickLights`, in `LateUpdate`). So the smallest switch is `rainRoot.SetActive(night && Rain)`. Lamps, lamp lights, barricades, fog, sky and `_HlSky` are not touched by it. Add a seventh `LookProfile` switch **`look rain on|off`, default off** (`Names`, `Get`, `Set`, `SetAll`, `Describe`, as for `neon`; `look old` turns it off, `look new` turns it on, which keeps "new" meaning the whole night profile; say so in the command help). Re-run `ApplyProfile` on `Changed`. Rain at night stays one command away for kr0's A/B; the canon art (v4) has rain, so this is a pause, not a removal.

## 5. Plan for the architect (12 lines, claim files)

1. Round 1 owner: tech-artist builds, implementer adds sim-neutral tests; no `Sim/` edit (hash rule above).
2. R1-a: `Runtime/Feel/HlDayNight.cs` (new, `Blend(t)`, 3 keys, clamps) + `Tests/HardlightDayNightTests.cs` (endpoints equal Day and Night sets, monotone ramps, t clamp, stagger hash stable).
3. R1-b: `HlLook.cs`: default `LookProfile.Night` false, per-frame `ApplyProfile` from `Blend(t)`, view-side slew; driver reads `Raid.Phase/Tick/PhaseTick`.
4. R1-c: `Dressing/LookProfile.cs`: `Night` default off (day start), `Rain` switch default off; `HlWeather.cs`: rain gate, lamps and barricades always built, lamp ramp.
5. R1-d: `HlNeonSpill.cs`, `HlDressing.cs` (pool part only): intensity ramp, fade-swap, pool cull to 6 and off in day (HlDressing.cs is shared with the Hardlight lead: change request on BOARD unless claimed).
6. R1-e: `HlLut.cs` (`HlNeonPost` endpoints, ColorLookup kept), `Shaders/HlInkLit.shader` and `HlInkOutline.shader`: `_HlNeon.x` continuous, `_HlSignOn`, window mix.
7. R1-f: dev commands `look rain`, `look quality low|high`, and a `blend 0..1` command for captures.
8. R1 gate: EditMode `Hardlight`, `unity recompile` zero errors, probe 3x at 1080p within 0.15 ms of the table above, captures at t = 0, 0.25, 0.5, 0.75, 1 and mech/enemy readability at t = 0 and 1.
9. R1 asks kr0 (URP asset, section 2 #4 to #6): cascades 2 and 40 m, SSAO half res, soft shadow Low; measure each in the Editor on kr0's PC before accepting.
10. Round 2: `HlInkLit.shader` ambient gradient in the shadow band, `HlInkOutline.shader` sky clouds and sun/moon sky tint, sign and window day subtlety, dusk key tuning from captures.
11. Round 2 gate: side-by-side with canon (night: `avenue-canyon-v4.jpg`, `black-market-street-v1.jpg`); day has no canon target yet, so the art director proposes wording and one day concept first.
12. Docs: update `hardlight-tdd.md` section 9 (Look profile, Neon lighting, rain switch) in the same commit as the code.

## Open questions for kr0

- Day has no canon image: should art-director make one bright-day ink concept (avenue, same camera) before round 2? Proposed wording for the style guide: "Day is the same comic on paper: cream key, violet shadow band, neon signs dim and unlit, lamps dark; neon is the only saturated light again once the boss lands."
- kr0's yes needed for the three URP asset changes (#4 to #6); no ProjectSettings or asset default was touched.
- The 3-round reviewer limit is not used: this review is read-only, nothing was built, no capture was taken (no Editor, no Unity result claimed beyond the probe numbers above).
