# Ink look review: Hardlight vs the canon ink boards (tech-artist, review mode)

Date: 2026-11-04. Asked by kr0: push the Hardlight shader towards the comic ink style, with "a Jet Set Radio like shader look but with our ink aesthetic". Technique inputs: `research/2026-11-04-ink-shader-approach.md` (It's All Over recipe, Ben Golus jump-flood outlines).

**Limits of this review.** Read-only. Unity cannot run in this cloud thread: every GPU cost below is an estimate, **unmeasured**, and nothing here was recompiled or captured. Motion (line boil, animation) was judged from code only, since captures are stills. kr0's PC needs to capture before/after at the same camera for each step.

**Canon targets (binding):** `art/ink/canon/battle.png`, `mechs.png`, `enemies.png`, `world.png` (ASSET-040); `art/characters/tim-o/canon/turnaround-ink-v1.jpg` (ASSET-012); style `art/style/hardlight-ink.md`, `art/bible.md`.
**Game captures:** `art/hardlight/polish-street.png`, `polish-props.png`, `polish-blackout.png`, `look7-mech.png`, `playtest/2026-11-03-run2/18-bulwark.jpg`.
**Code read:** `unity/Assets/Hardlight/Shaders/HlInkLit.shader`, `HlInkOutline.shader`, `HlInk.hlsl`; `Ink/Render/InkLook.cs`, `InkOutlinePass.cs`, `InkVolumeFactory.cs`; `Runtime/Feel/HlLook.cs` (holds the live pass `HlInkPass`); `Runtime/HlRunner.cs` `InkGrade()`; `Runtime/TripoKit.cs`; `unity/Assets/Settings/PC_Renderer.asset`.

## Layer table

| Layer | Canon shows | Game shows | Verdict |
| --- | --- | --- | --- |
| Line | One confident warm black-brown line. Silhouette about 4 px at 1080p, panel seams about 2 px, slight wobble, even along its length | Near-pure black (`lineColor` 0.003, HlRunner InkGrade). The silhouette swells from 2 to 13+ px with pressure noise and dry-brush breaks, and is drawn on both sides of the edge. Buildings get the same weight as mechs (polish-street, look7-mech) | **Off**: too heavy and blotchy on actors, too busy on the world, no hierarchy |
| Tone | Two flat tones per surface (base and a cooler shadow), soft wash edges, purple wash puddles under units | Three bands: lit, 62 % mid and shadow (HlInkLit:218-222). On Tripo mechs they sit on top of shading already baked into the texture, giving photo-like mottling (look7-mech, polish-street) | **Off**: three tones on the world; muddy on the actors |
| Texture | Almost no hatching: one hatched pit in battle.png, faint watercolour granulation | Two hatch systems. World-space diagonal plus cross hatch on every wall facing away from the moon reads as chain-link fence (polish-street right wall, polish-props upper walls). There is also screen-space hatching in post (HlInkOutline:126-133) | **Off**: hatching is too much, in the wrong places, and slides under the camera |
| Paper | Cream `#f4ecdc` shows through everywhere, visible grain | `paperTint` 0.04, `paperGrain` 0.07. The grain is 1.6 px value noise, so it reads as digital noise. No cream show-through | **Missing** |
| Colour | Warm muted pastels: salmon + sage crew, teal shadows, cream lights. Each unit reads as one or two colour blocks | Lavender wash over everything: flat ambient (0.4, 0.42, 0.55), lavender fog, cool shadow tint, saturation -8. The crew mech is one tan ramp with no second block. Neon signs are pastel | **Off**: no colour blocks; actors don't pop |
| Motion | (stills) Lines drawn once; readable at a glance | 8 fps boil on jitter, pressure and dry brush, all in screen-space noise and on every line in the world. QA round 1 already reported far-end flicker | **Unverified**: needs a video capture; likely shimmer on the world |

What works and should stay: the depth plus normal full-screen line pass (the right base, as in It's All Over step 3), the distance taper, the see-through stipple, HDR neon with bloom threshold 1.0, the night indigo sky with a skyline, crew pink and cyan vs government red on the HUD and units (18-bulwark).

## Findings (ranked by look gained per cost)

### 1. Actors need a thick, even silhouette that the world does not get (the Jet Set Radio line)
- **Canon shows:** every unit is closed by one even, heavier line, and the city's lines are lighter (battle.png, enemies.png).
- **Game shows:** the same depth-edge stroke on everything. The mech's outline is lumpy (look7-mech), and in polish-street the mech gets lost among equally inked facades.
- **Cause:** one screen-space depth test (HlInkOutline:92) with no notion of "actor".
- **Smallest change:** Ben Golus jump-flood outline on an actor mask:
  - (a) draw actors into an R8 mask through a RendererList filtered by a rendering layer. Set the layer bit where actor renderers are made: `TripoKit.Mount` (unclaimed), plus a change request for the primitive fallbacks in `ActorViews.cs`/`EnemyView*` (Hardlight lead).
  - (b) Run a JFA init pass and ceil(log2(maxPx)) flood passes; 3 passes cover 8 px.
  - (c) Composite a constant-width line of 5 to 7 px at 1080p, before the world line in the same ink pass.
  - World depth lines drop to about 2 to 3 px.
  - Toggle: `HlLook.ActorJfa`.
- **Cost:** mask about 0.05 ms, 3 or 4 full-res RG16F passes about 0.2 to 0.35 ms, composite about 0.05 ms. Unmeasured.
- **Risk:** the mask has no depth test against occluders. Use ZTest against the camera depth so a wall in front cuts the line. Skinned or animated parts must render to the mask too.
- **Owner:** new `Ink/Render/InkJumpFloodPass.cs` + `Shaders/HlInkJfa.shader`; `TripoKit.cs`; change request on `ActorViews.cs`, `EnemyView*`.

### 2. The silhouette bleeds onto the background and its width swings far too much
- **Canon shows:** the line sits on the object's edge at about one width (Tim-o turnaround).
- **Game shows:** a dark halo off the mech into the sky (look7-mech), and dry-brush blobs.
- **Cause:** HlInkOutline:47 takes `abs(d1-d3)`, which is symmetric, so pixels on the far side also fire. The comment "the nearer side owns the line" is not what the code does. Pressure 0.45 to 1.7 (line 87) × 3.8 px, plus a third ring at 1.6× (line 92), gives a reach of 2 to 10 px on each side.
- **Smallest change:**
  - One-sided test: `dz = max(0, max4(d) - cd) / cd`.
  - Narrow the pressure to 0.8 to 1.2.
  - Drop the 1.6× ring, then retune `Silhouette` to about 2.5.
- **Cost:** saves 4 depth taps per pixel (cheaper).
- **Risk:** thin poles or wires may lose their far-side line. Check the skybridge and AC units (polish-props).
- **Owner:** `Shaders/HlInkOutline.shader`, `Runtime/HlRunner.cs` InkGrade.

### 3. Two tones, not three, with a wash bloom at the terminator; posterize the baked mech textures
- **Canon shows:** base + shadow only, with a slightly darker pooled edge where the wash meets (mechs.png knees and shoulders).
- **Game shows:** a 3-band ramp (HlInkLit:218-222). The Tripo texture's baked shading and ink fight the ramp and give a mottled, photo-like mech (look7-mech, polish-street).
- **Smallest change:**
  - Replace the hard-coded thresholds with a 2-step ramp. Either drop `band==0.5`, or sample a 1D ramp texture set from the look profile (It's All Over step 1).
  - Add edge darkening: `c *= 1 - 0.18 * (1 - smoothstep(0, fwidth(lit)*2.5, abs(lit - thr)))`.
  - In the `_GradeAmount` path, quantize `gl` to 2 or 3 steps before the gradient map (`floor(gl*3)/2` with a soft edge), so the ramp, not the bake, does the shading.
- **Cost:** about 0 (a few ALU ops).
- **Risk:** the world may read flatter at night. Keep `rampWobble` so the terminator stays hand-drawn.
- **Owner:** `Shaders/HlInkLit.shader`; look values in `Runtime/HlRunner.cs`.

### 4. Crew mechs need two colour blocks in their frame colours, not one tan ramp
- **Canon shows:** salmon `#e8a07e` + sage `#a9c7a0` (Tim-o, mechs.png). The style guide gives Breaker pink and slate.
- **Game shows:** a tan-and-rust single-hue ramp (TripoKit.cs:104-113). The body reads as one beige blob with no accent panels.
- **Smallest change:**
  - Make the gradient map two-tone. Split by the texture's hue or by an ID mask channel into body and accent, each with its own dark/light pair.
  - Drive both from a per-frame palette table, so Tim-o, Breaker and the others read by colour.
  - Add an EditMode test that crew palettes contain no government red and government palettes no pink or cyan.
- **Cost:** about 0.
- **Risk:** the Tripo bakes may not separate cleanly by hue. Fallback: paint a 256 px ID mask per mesh (art-director task).
- **Owner:** `Runtime/TripoKit.cs` (unclaimed), `HlInkLit.shader`; mesh masks via art-director.

### 5. Hatch from SSAO and contact, not from every back-facing wall; remove the post hatch
- **Canon shows:** shadows are flat wash; hatching only where things crowd (the pit in battle.png).
- **Game shows:**
  - A cross-hatch lattice across whole facades (polish-street right wall, polish-props). Cause: HlInkLit:231 fires `h2` wherever `ndl < 0.06`, which is every wall facing away from the moon.
  - A second, screen-locked hatch in post (HlInkOutline:126-133) that slides over moving geometry.
- **Smallest change** (It's All Over step 2):
  - Add `#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION` and sample `GetScreenSpaceAmbientOcclusion(uv).directAmbientOcclusion`.
  - Hatch where AO is below about 0.6 or inside cast shadow near the terminator. Drop the `ndl` trigger.
  - Delete the post hatch once this lands.
- **SSAO is already paid for and unused:** `PC_Renderer.asset` enables it (Intensity 0.4, Radius 0.3), but HlInkLit never samples it.
- **Cost:** 1 texture sample; the post hatch removal saves about 0.05 ms. Unmeasured.
- **Risk:** a 0.3 m radius is small for 8 m mechs. Raising it to about 1.2 is a renderer-asset change, which needs **kr0's yes**.
- **Owner:** `HlInkLit.shader`, `HlInkOutline.shader`; `PC_Renderer.asset` only with kr0's yes.

### 6. Paper and ink colour: cream show-through and a warm line
- **Canon shows:** cream paper everywhere; ink is warm black-brown, never pure black.
- **Game shows:** `paperTint` 0.04, grain 0.07 as 1.6 px value noise (HlInkOutline:178-182); `lineColor` (0.003, 0.0025, 0.008) (HlRunner InkGrade).
- **Smallest change:**
  - Paper multiply weighted by luma, so lights go cream and night darks stay deep: `col = lerp(col, col*paper, tint * smoothstep(0.2, 0.8, luma))` with tint about 0.2.
  - A tileable 512 px paper grain texture in screen space instead of the value noise. Generated or CC0; no store asset.
  - `lineColor` about sRGB (0.12, 0.09, 0.10).
- **Cost:** 1 texture sample, saves 4 noise calls.
- **Risk:** the netsight view must keep its own paper amount (it already scales by `_InkNetsight`).
- **Owner:** `HlInkOutline.shader`, `HlRunner.cs`.

### 7. Colour blocks: warm key light, cool shadow, actors exempt from the desaturating grade
- **Canon shows:** warm lights, teal or violet shadows, saturated unit blocks.
- **Game shows:** a lavender wash over the whole frame (polish-*): flat ambient (0.4, 0.42, 0.55), lavender fog, ColorAdjustments saturation -8, and `_HlGrade` lifting darks (HlRunner InkGrade).
- **Smallest change:**
  - Key light cream `#f4ecdc`, ambient a step darker and cooler, ColorAdjustments saturation 0.
  - Use the actor mask from finding 1 to skip the grade's desaturation and darks-to-slate push on actors, so mechs and enemies pop (the JSR read).
  - Neon stays the only saturated light.
- **Cost:** about 0.
- **Risk:** the street may lose its night mood; A/B with the toggle.
- **Owner:** `HlRunner.cs` InkGrade, `HlInkOutline.shader`.

### 8. World ink should fade with distance in tone, not only in width
- **Canon shows:** world.png's far market lines go lighter and browner with depth.
- **Game shows:** facade ink (HlInkLit:131-177) at full strength out to about 66 m, and depth lines black out to 420 m. Far streets turn into a black-line mesh (polish-street alley).
- **Smallest change:** lerp `lineCol` toward the fog colour by `smoothstep(40, 250, cd)` (HlInkOutline:174-175). Start the facade fade earlier (`1.6 - distC/110` → `1.3 - distC/80`).
- **Cost:** 0.
- **Risk:** far enemies need their lines. Exempt them with the actor mask (finding 1).
- **Owner:** `HlInkOutline.shader`, `HlInkLit.shader`.

### 9. Boil only what should be drawn alive
- **Canon shows:** n/a (stills). The style asks for "slightly wobbly, confident" lines.
- **Game shows (code):** an 8 fps boil drives jitter, pressure and dry brush on every pixel's lines (HlInkOutline:65-97), in screen space, so the world shimmers under camera motion.
- **Smallest change:** boil and wobble only the actor JFA line, at 6 to 8 fps. World lines get a static, world-anchored wobble (noise on reconstructed world position), so they stay stable while the camera moves.
- **Cost:** about 0.
- **Risk:** unverified until a video capture exists.
- **Owner:** `HlInkOutline.shader`.

### 10. Render-graph hygiene before adding passes (checked against `validate-urp-render-graph-renderer-feature`)
**What is right:**
- The descriptor comes from the graph (`GetTextureDesc`).
- Depth and normals are declared and bound with `UseTexture`.
- `PassData` is fully set on each record.

**Issues:**
- The render functions are non-static lambdas (HlLook.cs:136, InkOutlinePass.cs:50). Make them `static`.
- `HlInkPass` duplicates `InkOutlinePass` line for line. Keep one class and pass the material in.
- `UseAllGlobalTextures(true)` is broader than needed.
- The pass is enqueued from `beginCameraRendering` for every Game camera.

**When JFA lands:**
- Keep script enqueue, so `PC_Renderer.asset` does not change without kr0's yes.
- Record mask → JFA → composite in one `RecordRenderGraph` with explicit handles.

**Cost:** 0. **Risk:** low. **Owner:** `Runtime/Feel/HlLook.cs`, `Ink/Render/InkOutlinePass.cs`.

## Jet Set Radio in ink: what to borrow

- **Borrow:**
  - Thick, even, closed silhouettes on characters only (finding 1). This is most of the JSR read.
  - Hard two-band cel shading with a hue-shifted shadow rather than a darker one (finding 3: shadow tint per palette, e.g. salmon → violet-rose, sage → teal).
  - Saturated actor colour blocks against a quieter world (findings 4, 7).
  - Graffiti energy as crew pink/cyan tag decals on walls and armour.
  - A juicer-side speed-line or after-image smear on dash and jets, drawn as ink strokes.
- **Keep ours:** cream paper show-through, watercolour edge-pooling and granulation, warm hand-wobbled line, crew pink/cyan vs government red, night indigo haze.
- **Skip:** JSR's glossy full-saturation world, pure-black vector lines, flat sky with no paper.

## Suggested build order

1. **Shader-only quick wins, behind `HlLook.InkV2`** (findings 2, 3, 6, 8): one-sided silhouettes, two-band ramp with edge pooling and posterized mech bakes, paper and warm ink, tonal distance fade. No new passes; likely a net GPU saving. Capture polish-street, look7-mech and 18-bulwark before and after.
2. **Actor mask + jump-flood silhouettes** (findings 1, 4, 7, 9, 10): the actor layer set in `TripoKit.Mount` (change request to the Hardlight lead for `ActorViews.cs`/`EnemyView*`), the JFA pass, two-tone crew palettes with the EditMode palette test, actors exempt from the grade, boil on actors only. Estimated +0.3 to 0.45 ms at 1080p, unmeasured.
3. **SSAO hatching** (finding 5): sample SSAO in HlInkLit, hatch on AO and contact only, remove the post hatch. Ask kr0 for the SSAO radius change in `PC_Renderer.asset`.
