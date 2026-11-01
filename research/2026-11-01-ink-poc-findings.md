# Ink proof of concept: findings

2026-11-01 · for kr0 · Unity 6.6 (6000.6.5f1), URP 17.6, on kr0's PC · scene `unity/Assets/Scenes/InkPoc.unity` · captures in [art/ink-poc/captures/](../art/ink-poc/captures/) · target boards `art/boards-hardlight/ink-gameplay.jpg`, `ink-players-b.jpg`, `ink-netsight.jpg`, `ink-enemies.jpg`, `ink-level.jpg`

## Verdict

About **55 to 60 percent of the way to the boards**. The look is clearly "ink and wash at night" and the HUD is close. The frame still reads as a 3D render with an ink filter, not a drawn panel. The three biggest gaps:

1. **Line quality.** One screen-space edge pass gives every line the same weight. The boards vary their contour weight (heavy silhouettes, fine interior detail lines) and draw many small mechanical detail lines that our meshes don't have. The line boil (8 redraws a second) sells "hand-inked in motion", but in stills the lines are thinner and more uniform than the board's.
2. **Asset detail.** Primitive buildings and enemies lack the board's clutter: kanji signage, graffiti, pipes, debris, panel seams. The procedural Breaker reads boxy next to the board's round, bulky Breaker. The Scenario mesh is much closer but rigid (see below).
3. **Value and colour.** The PoC is hazier and flatter: lilac mid-tones everywhere, where the boards have deep indigo darks, saturated neon pools and crisp cream highlights. The watercolour wash reads as soft blotches. It doesn't yet show the board's dry-brush edges or the bleed at paper edges.

Smaller gaps: in Netsight the tall facades hide some unit markers, and the rings bloom white instead of staying orange/pink. Lettering is hand-drawn-feeling (Bangers, Patrick Hand SC) but uses fonts, not true lettering.

## What matched

- **Comic-panel HUD** (`06-hud-timing-ring`, `01-street-gameplay`): rough-bordered cream boxes, P1 pink and P2 cyan armor/heat bars with hatched fills, the pink crosshair ring, the shrinking pile-bunker timing ring, the `COMBO x3` callout and the `PERFECT!` pop. This is the closest match to its board.
- **Netsight** (`07-netsight`, side-by-side `10`): black ground, cyan street grid, every building as a cyan wireframe box, the four crew power cards and the overlink bandwidth meter, all drawn by the same shaders through one global switch (Tab).
- **Set dressing that reads like the board:** the glass walkway on pillars with its breached span and frozen shards, neon signs throwing stepped colour pools, sodium lamps, roll shutters and pilaster facades.
- **Shading:** a two-step toon ramp with wobbly hand-painted band edges, watercolour blotches with darker tide edges, and hatching only in shadow (`05b`, the road under the mech).
- **Effects:** jump-jet fumes and impacts as flat inked blobs that shrink raggedly as they fade (`03-jump-jet`, `04-heavy-strike`).

## Which art workflow worked best

| Workflow | Result | Use it for |
| --- | --- | --- |
| **Procedural shader stack** (InkLit + outline pass + Volume) | Does most of the look, applies to every mesh for free, and is live-tunable | The base of the whole look. Keep it |
| **Scenario image-to-3D** (Tripo P2, 240 CU, about 2 min) | The closest Breaker by far (`05a`, side-by-side `11`): silhouette, panel detail and graffiti come through, and the baked ink texture survives InkLit | Hero meshes. But the output is one rigid mesh with no rig |
| **Primitives in code** | Fast blockout. The street and enemies read but look plain. The procedural Breaker animates well but looks boxy | Level blockout and fallback |
| **Procedural sprites** (UI panels, rings, blobs) | Good: the rough borders and ink blobs look drawn | UI and particles |

**Best combination:** shader stack + Scenario meshes, with the mech **generated part by part** (torso, arm, leg, weapon as separate image-to-3D runs) and assembled on the procedural Breaker's pivots. That keeps the Scenario detail and the working procedural animation. This is the next experiment.

## Do we need Blender?

**Not for the look.** Everything that makes it ink (lines, boil, wash, hatching, palette, Netsight, UI) is shader and Unity work, and none of it touched Blender.

**Blender would fix:**
- Cutting a Scenario mesh into rigid parts and setting the pivots (hips, knees, shoulders, barrels, lance), so an AI mesh can use the procedural animation. Mechs are rigid robots and need no skinning, only segmentation.
- Mesh cleanup (Tripo's 30k triangles fuse parts together) and custom normals, which make cleaner outlines.
- Hand-placed detail lines baked into textures, closing gap 1 on hero assets.

**Blender would not fix:** line weight variation on screen, the palette, the wash, the HUD, or level clutter. Those are shader and level-art work.

**Way to skip it:** generate the mech in parts with Scenario (above). If that works, Blender stays optional. Keep it in reserve for hero-mech cleanup.

## Animation: does procedural read as "animated ink"?

Mostly yes, for mechs. Leg swing with knee lift, a heavy stomp bob, weight lag against acceleration, the torso turning to the mouse with lag, the minigun spinning up with recoil, and the pile-bunker wind-up and strike all read. Paired with the 8 fps line boil, they feel drawn. What's missing for "ink animation": poses held on twos (step the pose at 12 fps to match the boil), smear and anticipation frames, and squash on landings. All three can be added procedurally. No keyframed rig is needed for mechs. Keyframing would matter for pilots or organic enemies.

## Performance

About 3.1 ms a frame (about 320 fps) in the Editor at 1920x1080 on the RTX 3090, with 1,310 unbatched renderers and 29 Forward+ lights. The outline pass costs 32 depth and normal taps per pixel, which is cheap. There's lots of headroom.

## How another scene turns the look on

The reusable part is `unity/Assets/InkPoc/InkRender/` (assembly `InkPoc.Render`, no dependency on the PoC scene or scripts):

1. **Materials:** use `InkPoc/InkLit` (or the presets in `InkRender/Materials/`). `_BaseMap` takes a baked texture, and `_NetColor` sets the Netsight fill.
2. **Outline pass:** either add **Ink Outline Feature** to the URP renderer asset (Renderer > Add Renderer Feature), or add an `InkLook` component to the scene with `injectPass` on. That enqueues the same pass from script, so no shared renderer asset has to change. This PoC uses the second route.
3. **Volume:** a global Volume with `InkRender/InkVolume.asset`. Turn on post-processing on the camera.
4. **Tuning:** every knob (line width, boil, depth/normal sensitivity, wash, ramp, hatching, paper, sky, panel frame, Netsight) is a field on `InkLook`. Edit it live in Play. `InkPoc > Rebuild Ink Render Assets` regenerates the Volume and the materials from code.

## Controls and what's in the scene

WASD legs, mouse aims the torso, LMB minigun, RMB aim down sights, hold E and release when the ring meets the crosshair for a perfect pile-bunker strike, Space jump-jets, Tab Netsight, F1 Scenario mesh or procedural Breaker, P comic-panel frame, H hide HUD, F9 autopilot. `InkPoc.InkDemo.Shot("street" | "ads" | "jet" | "strike" | "charge" | "closeup" | "netsight" | "plaza")` stages and freezes a capture pose for the Unity CLI.

## Notes

- I added one package to the shared project: **glTFast 6.20.0** in `Packages/manifest.json`, to import `breaker.glb`. Everything else stays in `Assets/InkPoc/` and `Assets/Scenes/InkPoc.unity`. `Metr0niks/Sim` is untouched.
- Text uses uGUI `Text` with the OFL fonts Bangers and Patrick Hand SC (in `InkPoc/Resources/InkPoc/`, licences alongside). TextMeshPro's essential resources aren't imported in this project, and importing them adds project-wide assets.
- There's no video clip: Unity Recorder isn't installed and there's no ffmpeg on the PC. Add the Recorder package if kr0 wants clips.
- Tests: 4 EditMode tests in `InkPoc/Tests` (timing ring, perfect window, gait symmetry, hit test). They pass, and `npm test` passes.

## Next steps

1. Generate the Breaker in parts with Scenario and mount them on the procedural rig (answers the Blender question for good).
2. Line weight: thicker silhouette lines from the depth edge (object ID or depth-jump strength) and thinner crease lines. Add an inverted-hull pass on hero meshes for bold contours.
3. Pose on twos and add smear frames, to match the boil.
4. Value pass: deeper darks, less fog and paper haze, stronger neon pools, painted decals (kanji signs, graffiti) on the facades.
5. Netsight: lower facade wire density, orange heat-signature blobs that draw on top of the wireframe.
