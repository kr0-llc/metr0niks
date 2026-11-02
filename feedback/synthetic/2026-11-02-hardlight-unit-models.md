# Review: Hardlight unit models (ASSET-017), round 1

Reviewer, 2026-11-02. Read cold against the plan on `BOARD.md` ("Hardlight unit models: plan"), `art/style/hardlight-ink.md`, `art/bible.md` and the seven sheets. View-only art and model change: no sim, no GDD rule touched.

**Verdict: pass with shoulds. No blockers.** `npm test` passes (unit-models check: 13 checks, 7 units). The C# reads as compiling in Unity 6, but the `Hardlight.Units` EditMode tests have not run anywhere. The verifier must run them on kr0's PC before this counts as done.

## Findings, newest problem first

### Should

1. **Hit flash is pink on government units** (`UnitRig.cs` comment, `UnitModels.MaterialFor`). The InkLit `_FlashColor` property defaults to `(1, 0.31, 0.6)`, which is crew pink (`InkLit.shader` line 17). `Lit()` never sets it, and the rig tells callers to set only `_Flash` in a MaterialPropertyBlock. Flashing a gov unit that way breaks the canon rule "never pink or cyan on a government unit". Fix one of two ways: set `_FlashColor` per side in `MaterialFor` (for example white or `GovRed` for gov), or say in `UnitRig` that the property block must also set `_FlashColor`. Add an EditMode assert either way.
2. **The police walker reads as a box on legs, not the sheet's hunched bull** (`tools/unit-models/units/police-walker.mjs`). In the side and three-quarter views it has a flat-topped slab carapace, straight column legs and a small plow hanging at knee height. The sheet has a domed carapace that slopes down to a low head, crouched legs with the knees out, and a broad plow across the whole front. The style guide warns about exactly this "van" read. It is provisional, so this does not block. Before kr0 marks it: lower the head and the front of the Body, slope the top, splay the legs, and widen the plow to the full front width.
3. **Bulwark and Enforcer have nearly the same silhouette.** Both are red stacked boxes with dome pauldrons, a dome helmet and box legs. Only the shield and the red shade (GovRed against GovRedDeep) tell them apart. From the slice's chase camera, without the shield (side-on, shield edge-on), they will be hard to tell apart. The style guide wants each unit to read by silhouette. Give the Enforcer its sheet traits: the long rifle held across the body, the tall backpack with two thrusters, slimmer limbs. Keep the Bulwark bulky.
4. **The rig gives no handle to the drone's spinning props** (`RigSpec.rotors` and `UnitRig.Rotors` point at `Rotor0..3`, the tilted rings). The plan and the BOARD note say `Prop0..3` spin, but views can reach them only with `Find("Prop0")`. Add `props` to `RigSpec` and `Props[]` to `UnitRig`, plus a test.
5. **The 14 MB of previews will grow on every fix round** (`art/hardlight-units/*.png`, about 2 MB each). The sheets they sit beside are 0.25 to 0.45 MB JPGs. The renderer is deterministic, so an unchanged re-render adds nothing, but each round of fixes adds about 14 MB to `.git` (180 MB now). Render the previews at 1200x510, or quantise to an 8-bit palette PNG. The art is flat washes, so it should fit in about 0.3 MB with no visible loss. Then update the `W`/`H` check and the spec's format line.
6. **GovRed hex differs from the style guide.** `palette.json` has `GovRed cc3d3d`; `art/bible.md` and `hardlight-ink.md` give `#e0283c` (canon colour, working hex). Use `e0283c`, or record the change in the style guide so the two stay one source.
7. **`GameObject.CreatePrimitive` at runtime** (`UnitModels.Prim`). Unity documents that it can fail in player builds when code stripping removes `BoxCollider`, `SphereCollider` or `CapsuleCollider`, and this project ships WebGL and IL2CPP-style builds. It also creates and destroys colliders in play. Use `Resources.GetBuiltinResource<Mesh>("Cube.fbx")` (and `Sphere.fbx`, `Cylinder.fbx`, `Capsule.fbx`) instead. The EditMode tests would not catch a stripping failure.
8. **Draw calls: 64 to 117 renderers per unit.** A wave of 15 to 20 enemies is about 1,500 renderers. Flashing through MaterialPropertyBlocks also takes those renderers out of the SRP Batcher until the block is cleared. That is fine for the first slice. Note in the plan for M2 that static parts should be combined per pivot and material (`Mesh.CombineMeshes`), and the block cleared (`SetPropertyBlock(null)`) when the flash ends.

### Nit

9. **The C# and npm tests disagree on the crew colour rule.** The C# `GovernmentGlowIsRedAndCrewHasNoRed` bans every `Gov*` key on crew units, including GovDark and GovGrey. The npm check bans only GovRed, GovRedDeep and GovAmber. Pick one rule and use it in both.
10. **The Elite test breaks if a trim part ever glows.** `EliteSwapsOnlyTheTrimToAmber` compares against `MaterialFor("GovAmber", false)`. No trim part glows today. Either add an npm assert that trim parts never glow, or compare against `MaterialFor("GovAmber", part.glow)`.
11. **The sniper shows two eyes, but the review page says three.** The sheet has three lamp eyes (two stacked, one to the side). The model's front view shows two, and the review page's "Matches" note says three. Add the third eye or correct the note.
12. **Tim-o's pink emblem is only a couple of small pink ticks.** The sheet has a large gear-and-fist badge on the right chest, the only crew pink on the frame. A flat pink plate (box, about 0.9 m) on the right chest would read in game.
13. **The renderer clips shadow puddles at the panel edges** (`render.mjs`, the `x < PW * v + 4` guard). The walker, Scuttler and drone three-quarter views show hard-edged rectangles. Fade the puddle to zero before the panel edge, or clamp `rx` to the panel.
14. **The preview hazard stripes do not match Unity's.** The JS renderer stripes along the local position; Unity tiles a 32 px diagonal texture over primitive UVs (cube faces 0 to 1 each). Bands will look different in game. Note it on the review page so kr0 does not mark the stripes off the previews.
15. **`author.mjs` `link()` with `roll`.** `euler: [ex, ey, roll]` applies Rz first, which tips local Y off the a-to-b line when roll is not 0. No unit uses roll today. Remove the option or apply roll as a Y spin.
16. **Rig and spec caches go stale with domain reload off.** `UnitModels.specs` and `palette` cache forever, so editing a JSON in the Editor with domain reload disabled shows the old tree. Add a `ClearCaches()` with `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`.
17. **The new `.cs.meta` files are two lines with no trailing newline** (as `InkPocTests.cs.meta` is). Unity will rewrite them with a MonoImporter block on first import, which shows up as a diff on kr0's PC. That is harmless; commit the rewrite.
18. **Scaling to the sim.** `HeightMetres` is per unit, so the slice must scale every unit by one shared factor (sim mech metres ÷ 8), not each unit to its own height. One line in the `UnitRig` doc comment would prevent the mistake.

## What checks out

- **Compile (by reading):**
  - The namespaces, the `Object` resolution and the C# 7 tuple keys are fine. `Mathf.Max` with params, `SetVertices`/`SetTriangles` with lists, and `ColorUtility` out var all compile.
  - `InkVolumeFactory.Lit(Color, Color = default, Color = default)` matches both call sites, and InkLit has `_BaseMap`, `_BaseMap_ST` and `_Flash` in UnityPerMaterial.
  - The JsonUtility DTOs are all `[Serializable]` with public fields. The flat pivot list avoids recursive types, and unknown fields (`preview`, `note`) are ignored.
  - `Hardlight.Units.asmdef` references only `InkPoc.Render`. The test asmdef mirrors `InkPoc.Tests.asmdef` (Editor only, nunit, `UNITY_INCLUDE_TESTS`, `autoReferenced: false`).
- **GUIDs:** all 20 new GUIDs are unique across `unity/`.
- **C# and JS twin:**
  - Both use `Quaternion.Euler` as Ry·Rx·Rz with left-handed signs (checked on the three axes).
  - Both scale the same way: cylinder and capsule y ÷ 2 (height 2), cube and sphere at 1, and a matching unit cone (±0.5).
  - Pivots carry no scale, so parent then part TRS gives the same matrices in both. Bounds use the same method (the AABB of the transformed local mesh box), the same way `Renderer.bounds` works.
  - The mirror helper (x → −x, euler (x, −y, −z)) is a correct reflection. Cone winding is clockwise from outside (Unity front faces). The preview camera's right is Cross(up, forward), so front views are not mirrored.
- **Rig against the plan:**
  - Walker: Root at the feet facing +Z; Hips, then the legs FL, FR, RL, RR with no pivot euler, so they swing about X at the hip; GaitA is FL+RR and GaitB is FR+RL; Turret, Muzzle0, Tell, Eye, and Mark on the Turret.
  - Drone: Root at the hover centre, Body as the tilt pivot, Eye, two Muzzles.
  - Tim-o: TorsoYaw, then TorsoPitch, then Body.
  - Every unit has a Mark above the top of its bounds. No colliders and no Update; UnitRig is references only. Elite swaps only trim, and gov only.
- **Scale and faction:** the sizes match the style guide (8 m mech; walker 6.5, sniper 5, Scuttler 2.7, Bulwark 7, Enforcer 8, Tim-o 8, drone 5.3 across) within 5%. No pink or cyan on any gov unit, and no gov red on Tim-o. Gov glow is GovRed only.
- **Fidelity (the five keeps):**
  - **Tim-o:** reads well. Ball torso, sage band, warm lens, twin back cylinders, rotary gun on the right and drill on the left.
  - **Scuttler:** close to the sheet.
  - **Bulwark:** reads (shield on the left arm with the hazard bands and slot, red core on the back).
  - **Sniper:** reads (hammerhead, thin legs, hazard pauldrons), blockier than the sheet.
  - **Drone:** reads (cube pod rather than a rounded one, four hazard rings, claw feet, one big eye).
- **Tests:** they are meaningful. The schema check is exercised by a negative case. The JSON-against-source check stops hand edits from drifting. `UnitId` and the JSON files are parsed both ways. The C# side checks bounds, physics, material sharing and Elite.
- **Hygiene:** files are claimed on BOARD, two INDEX rows are added, the spec's format line and status are updated, and no out-of-scope paths are touched (`unity/Assets/Hardlight/**` is absent here).

## Hand-off

- **Implementer:** items 1, 4, 5, 7, 9 and 10 are code. Items 2, 3, 11 and 12 are model edits in `tools/unit-models/units/*.mjs` followed by `npm run units:render`. Item 6 is a palette change. Nits 13 to 18 are optional.
- **Verifier:** run `unity recompile` and then `unity command test run --mode EditMode --filter Hardlight.Units` on kr0's PC. Until then the C# is unverified.
- **Round:** 1 of 3.
