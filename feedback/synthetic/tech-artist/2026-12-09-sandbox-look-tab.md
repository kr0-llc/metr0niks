# Tech-artist review: Sandbox Look tab (slices 4-5)

Mode: `review` (read-only on code). Branch `work`, commit 15994782. Plan: `design/plans/2026-12-09-sandbox-redesign.md` section (d) "Shader looks", slices 4-5.
Files read: `unity/Assets/Sandbox/SandboxLook.cs`, `unity/Assets/Hardlight/Runtime/Dressing/LookProfile{,.Snapshot,.Profiles}.cs`, `Runtime/Feel/HlLook.cs`, `Runtime/Dressing/HlFlatKitSwap.cs`, `HlFlatKitOutline.cs`, `HlDressing.cs`, `HlDressing.Props.cs`, `Runtime/DistrictView{,.Kit,.Ground}.cs`, `Shaders/HlInkLit.shader`, `HlInkOutline.shader`, `HlSmoke.shader`, `HlFacade.hlsl`, `Dev/DevConsole.cs` (`look`).
Captures: `art/hardlight/playtest/2026-12-09-sandbox-slices/06-look-tunables.jpg` (Flat Kit: Bold, Open Arena, day), `07-look-ink.jpg` (Ink).
No Unity run: every "does nothing" below is from reading the code path. kr0's PC is needed to confirm it on screen. Sim/Core diff hash: `da39a3ee…` (empty, nothing touched).

kr0's ask was "try different shaders, tweak those shaders, selecting which to include with game". Picking and shipping work. Tweaking is weaker than the tab makes it look. Under the default look (Flat Kit: Bold, with the pack), 6 of the 12 sliders do nothing: flatsteps, flatshadow, celband, celline, celenemy, lineweight. Four more (facadefade, sodium, grime, roofvariety) show nothing in the Open Arena, which has no facade buildings. roofvariety is never live at all. The tags tell the developer the opposite.

## Tunable table

"Affects" lists the looks whose pixels the value really changes, from the code that reads it. FK = Flat Kit with the pack in the build (screenshot 06 shows the pack is present: Flat Kit outlines on the mech). Without the pack, Flat Kit falls back to Soft cel (`LookProfile.cs` `SoftCel`).

| Tunable | Tag now | Current range (console clamp) | Recommended range / step | Affects looks (really) | Evidence |
| --- | --- | --- | --- | --- | --- |
| flatsteps | Flat | 1..4 int | 1..4, step 1 (keep) | **Flat only.** Not Soft cel or FK: with `_HlSoftCel > 0.5` the soft cel branch runs first and the steps branch is skipped. | `HlInkLit.shader:502` (soft cel `if`), `:524-537` (steps `else if`); `HlLook.cs:627` (SoftCel global 1/2 under SoftCel and FK) |
| flatshadow | Flat | 0.2..0.9 | 0.3..0.8, step 0.05 | **Flat** (the shadow step). In Soft cel and FK, only the HlSmoke shadow. Below 0.3 the world step is ×0.78 (about 0.2 of albedo, near black, against the "coloured shadow, never grey or black" intent). Above 0.8 the step disappears at 1-2 steps. | `HlInkLit.shader:533`; `HlSmoke.shader:133-135`; `HlLook.cs:524` (FlatShadowTint), `:614-624` |
| flatgrade | Flat | 0..1 | 0..1, step 0.05 (keep) | Flat, Soft cel, FK on **world** surfaces (world InkLit is never swapped). FK actors are swapped to Flat Kit materials, so it does nothing on them. Only materials with `_GradeAmount > 0`. | `HlInkLit.shader:259-309`; `HlFlatKitSwap.cs:87-88` (world InkLit stays) |
| celband | Cel | 0.05..0.95 | 0.15..0.75, step 0.025 | **Cel, Cel all** only, and only while the `cel` switch is on and ink v2 is on (`CelActive`). Also the Garage bay. `lit` is N·L × shadow, so above about 0.75 nearly every face goes to shadow, and below 0.15 only the back faces do. | `HlLook.cs:517`, `:611`; `HlInkLit.shader:254`, `:552`; `GarageScreen.cs:564` |
| celline | Cel | 1..20 px@1080 | 2..10, step 0.5 | **Cel, Cel all, Flat, Soft cel** (the flat looks force `cel = true` for the actor line). **Not FK** (`_HlNoLines` 1 kills our lines), not Ink (uses `HlLook.ActorLine`), not Plain. Cost: the jump flood needs 3 passes at 4.5 px (the default), 4 from 6 px, 5 from 14 px. kr0 already halved 9 to 4.5 as "too thick". | `HlLook.cs:628-636` (`if (flat) cel = true`), `:540-544` (JfaFirstStep), `:531-532` (1.5..24 px clamp); `HlInkOutline.shader:370`; `LookProfile.cs:178` (kr0 halving note) |
| celenemy | Cel | 1..20 px@1080 | 1..min(celline, 8), step 0.25 | Same looks as celline. Anything above celline does nothing: `Mathf.Min(enemy, mech)`. | `HlLook.cs:635` |
| facadefade | World | 60..220 m | 60..220, step 10 (keep). Mark the kit ring at 160 m | Every look (world InkLit is never swapped). Only on facade-kind walls (`facade` switch on, not Foundry2). **No facades in the Open Arena.** | `HlInkLit.shader:387-389`; `DistrictView.cs:126-134`; `HlOutskirts.cs:166` |
| sodium | World | 0..1.5 | 0..1.5, step 0.05 (keep); tag "World, night" | Every look, **night only** (× `_HlNeon.x`), facade-kind walls only. Shows nothing by day or in the Open Arena. | `HlInkLit.shader:725-728` |
| roofvariety | World | 0..1 | 0..1, step 0.1; tag "World, rebuild" | Every look, but **only at dressing build time**. A slider change raises `Changed`, and `HlDressing.OnLook` does not rebuild for it (nor does the console's rebuild list), so it is **never live**. | `HlDressing.Props.cs:271-272`; `HlDressing.cs:521` (OnLook guards); `DevConsole.cs:1138` (rebuild word list) |
| grime | World | 0..2 | 0..2, step 0.1 (keep) | Every look, facade-kind walls and outskirts. No facades in the Open Arena. | `HlInkLit.shader:390,394`; `HlFacade.hlsl:224-226` |
| lineweight | World | 0..1 | 0..1, step 0.05 (keep; 0 = ink v2 even line, 1 = default) | **Ink, Cel, Cel all, Flat, Soft cel** (ink v2 world lines). **Not FK** (`_HlNoLines`), **not Plain** (ink v2 forced off). | `HlInkOutline.shader:198`, `:369`; `HlLook.cs:603-605`, `:629` |
| statefleet | World | 0..2 int | 3 buttons (0 / 1 / 2), not a slider | Every look (enemy palette family), and only while the `stateskin` switch is on (`Fleet`). Read at enemy build, Sniper re-bake, `TripoKit.RegradeGov`. Under FK the swapped copies are made from the source materials, so whether a regrade follows the swap order is unverified. | `LookProfile.cs:471`; `EnemyViews/SniperView.cs:315`; `HlLook.cs:281-282` |
| night (Fixed blend) | n/a | 0..1 | 0..1, step 0.05 (keep) | Every look | `SandboxLook.cs:321-337` |

## Ranked findings

1. **The tags and the hint line are wrong, so the default look shows a wall of dead sliders.** What the tab says: "Flat applies to the Flat, Soft cel and Flat Kit looks; Cel to Cel and Cel all" (`SandboxLook.cs:233`). What the code does: steps and shadow are Flat only, and celline/celenemy/lineweight drive the flat looks but not FK (table above). **Fix:** give `Tunable` an `Func<bool> Live` predicate and grey the row (`GUI.enabled = false`, with a "(not in this look)" note) when it is false:
   - flatsteps/flatshadow: `Shader == Flat`
   - flatgrade: `LookProfile.Flat`
   - celband: `HlLook.CelActive`
   - celline/celenemy: `HlLook.InkV2 && !LookProfile.FlatKit && (HlLook.CelActive || LookProfile.Flat)`
   - lineweight: `HlLook.InkV2 && !LookProfile.FlatKit`
   - sodium: `NeonOn` (night)
   - facade three: `LookProfile.Facade` and a district with facade kinds

   Change the tag words to the looks list ("Flat", "Cel·Flat·Soft", "Lines", "Night"…). Cost: zero GPU, about 20 lines in `SandboxLook.cs`. Risk: low. The predicates read statics only.

2. **A slider drag fires the full `Changed` chain on every drag event, and under Flat Kit that redoes the whole material swap.** `DrawTunable` calls `t.Set` whenever the value moves (`SandboxLook.cs:348`). Each call raises `Changed`, which runs:
   - `HlLook.OnLookChanged`: `InkGrade` plus `ApplyAt(full)`, which means `FindObjectsByType<Light>`, `DistrictView.Recolour` over every band material, and `TripoKit.RegradeGov` (`HlLook.cs:400`, `:240-245`, `:279-283`)
   - `HlFlatKitSwap.OnLook`: `Sync(true)`, which runs `Restore` (destroys every Flat Kit copy) and then `FindObjectsByType<Renderer>` plus new copies (`HlFlatKitSwap.cs:27-50`)
   - `DistrictView.OnKitLook` and `HlDressing.OnLook`

   The console pays this once per command. A slider pays it per mouse-move event. Unmeasured, but expect hitches and GC while dragging on the default look. **Fix (Sandbox side):** commit on release: set the static while dragging, and call the setter that raises `Changed` once when `GUIUtility.hotControl` returns to 0. Or throttle to about 10 Hz. The flat, cel and lineweight values are read every `LateUpdate` (`HlLook.cs:606-636`), so they still preview live while dragging even without `Changed`. **Fix (owner of HlFlatKitSwap):** early-out in `Sync` when `(Shader, Style)` has not changed since the last swap. Risk: low.

3. **"Reset every tunable and switch (look new)" does not reset 10 of the 12 tunables.** `SetAll(true)` resets only the world line weight and the State fleet; flat*, cel*, facadefade, sodium, roofvariety and grime keep their values (`LookProfile.cs:494-506`; button at `SandboxLook.cs:238`). **Fix:** loop `Tunables` calling `Set(Default)`, then `SetAll(true)`. Better, build a snapshot of defaults and `Apply` it, for one `Changed`.

4. **Rebuild-only values are not live in the tab.** This covers roofvariety, the `decals`, `signrule`, `kinds`, `boards`, `props` and `boardwords` switches, the reset button, A/B Swap and profile Load. The console calls `Dressing.Rebuild()` after those words (`DevConsole.cs:1138`). The Sandbox switches, the reset button, `SwapAB` and `Apply(snapshot)` do not, and `HlDressing.OnLook` does not watch them (`HlDressing.cs:521`). So an A/B whose difference is one of those switches looks the same on both sides. roofvariety is dead even in the console. **Fix:** after any of those (and after `Apply`), call `Ctx.Run?.FeelLayer?.Dressing?.Rebuild()` the way the console does, or add a stamp for them to `HlDressing.OnLook` (Hardlight thread). Tag roofvariety "rebuild" and apply it on release only, because a rebuild is a heavy CPU step.

5. **The slider rows are clipped in the shipped panel width.** In 06, the value readout and the "r" reset are off the right edge (horizontal scrollbar), and the 38 px tag column wraps "Worl/d". **Fix:** tag column about 60 px or shorter words, a `GUILayout.MinWidth` on the slider, and the value and "r" before the slider, or a two-line row.

6. **Quantise to the steps above.** `GUILayout.HorizontalSlider` is continuous, so celline reads as 4.4731 and the "changed" orange (more than 1e-3 off the default) lights up on any touch. Add a `Step` field to `Tunable` and round `nv` to it in `DrawTunable`, the way `Int` already does. Narrow the slider range to the useful range in the table while keeping the console clamp wider. A snapshot can still hold a wider value, so show it as out of slider range instead of clamping it on load.

7. **Live look parameters the code already exposes but the tab lacks** (Flat Kit material settings left out, per the plan):
   - **rain** (auto / on / off). It is in `Names` but deliberately left out of `SnapshotSwitches`, and the snapshot stores `rain` and `rainSet`, yet the tab has no control (`LookProfile.Snapshot.cs:35`, `:53`). Add a 3-way selector next to night.
   - **quality low/high** (`LookProfile.SetQuality`; console `look quality`). It drops bloom, LUT, spill lights and rain, which is the biggest single look delta on low-end PCs. It is in the snapshot but has no control. Add a toggle.
   - **Ink look lines.** The Ink look has no tunable at all. `HlLook.ActorLine` and `EnemyLine` (px at 1080p, used when `cel` is false), plus `Silhouette`, `Interior`, `InteriorDarkness` and `ThinFrom` (`HlLook.cs:88-94`, `:606`, `:632-635`), are public fields and safe live (InkGrade does not overwrite them). Add an "Ink" group: actorline 2..10/0.5, enemyline 1..min/0.25, silhouette 1..6/0.25, interior 0.5..2/0.1. They need new snapshot fields; JsonUtility ignores missing fields, so version 1 files still load.
   - **wetholo / wetrim** (`LookProfile.cs:88`, read by `HlNightPools.cs:310`). They are in the snapshot with no control and no console word. Add 0..1/0.05, tagged "Undercity night".
   - Not recommended: the `InkLook` component fields (hatch, wash, lineBoil). `runner.InkGrade()` rewrites them on every `Changed` (`HlRunner` InkGrade), so a slider would be overwritten by the next change. Move them into LookProfile first.
   - Optional, outside the plan's scope: the Flat Kit outline preset thickness and edge colour (`HlFlatKitOutline.cs:49-57`). This is the only line control FK has. Flag it to kr0 if FK stays the default.

8. **Player settings: no unexpected PlayerPrefs writes, with one sharp edge.** Pick, sliders, switches, A/B and profile Load go through `SetShader`, `SetStyle`, setters and `Apply`, none of which touches PlayerPrefs (`SandboxLook.cs:51-57`; `LookProfile.Snapshot.cs:64-93`). The Ship list Apply (`UseShipped`) and `BootShipped` also write nothing (`LookProfile.cs:664-712`). Repo writes (Save shipped-looks.json, Propose, Export) are Editor-only and labelled. The sharp edge is **"Slot N"**: one click overwrites a full slot with no confirm, and sets `ProfileKey` (`hl.lookProfile1`; slot in `hl.lookSlot1.<n>`) to that slot (`LookProfile.Profiles.cs:146-152`). Three problems follow:
   - (a) The real game boots into the Sandbox's flat, cel, grime and sodium values.
   - (b) The slot holds only the LookSet subset, not the Sandbox look: no lineweight, facadefade, roofvariety, statefleet or switches.
   - (c) It does not write `ShaderKey` or `StyleKey`, so the picked profile's look can disagree with the Settings shader. `ActiveProfile` then reads -1.

   **Fix:** a "Sure?" confirm on a full slot, like Delete. Reword the label to say which values do not travel. Either write the shader and style keys too (as `PickProfile` does) or say that the shader is not saved.

9. **The facade tunables need a scene that has facades.** The Open Arena (06, 07) has skyline cards and a flat floor, so facadefade, sodium, grime and roofvariety have no surface to act on, and sodium also needs night. **Fix:** a hint line or greyed rows (finding 1), and ideally a "Look test" scenario preset: a district map, night Fixed 0.8, camera parked on a facade row with a mech and an enemy, so every tunable has a visible target.

## Layer check (look tab as a tool, not the look itself)

| Layer | Tab covers | Verdict |
| --- | --- | --- |
| Line | celline, celenemy, lineweight (not in FK); no Ink line control; no FK outline | Gap: findings 1 and 7 |
| Tone | flatsteps, flatshadow, celband (each look-specific) | OK once tagged |
| Texture | none (hatch is in InkLook, overwritten by InkGrade) | Leave out until it moves into LookProfile |
| Paper | none (off in flat looks anyway, `HlInkOutline.shader:372`) | OK |
| Colour | flatgrade, statefleet, kitwalls, night | OK; statefleet as buttons |
| World dressing | facadefade, sodium, grime, roofvariety | Needs a district scene and a rebuild hook |

Captures cited: `art/hardlight/playtest/2026-12-09-sandbox-slices/06-look-tunables.jpg`, `07-look-ink.jpg`. Canon was not compared: this review is about the tool, not the look.
