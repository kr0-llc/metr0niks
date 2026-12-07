# Flat Kit look: landing on main (2026-12-03; landed as an option 2026-12-06)

**Update 2026-12-06 (kr0):** "i still don't see the windows well and prefer to have this as an option on main for now. keep our defaults and include as something in the display menu." So FLAT stays the default and Flat Kit (style A, Clean ink) is a chip in Settings, Display, "Shader" row (FLAT, FLAT KIT), saved as `hl.shaderLook5`. Soft cel, Ink and Cel are reachable only by `look shader`. Below, read "default" as "when picked"; risk 2 no longer applies (the new key drops older picks). Open: the facade windows read poorly under Flat Kit.


kr0 chose Flat Kit style A "Clean ink" as Hardlight's look. This says what happens when the side branch lands on main. Code: `HlFlatKitSwap`, `HlFlatKitOutline`, `LookProfile` (`ShaderLook.FlatKit`, `FlatKitStyle`), the `_HlSoftCel` branch of `HlInkLit.shader`.

## 1. A main build without Assets/FlatKit (CI, utest runners, web deploy clone, build worktrees)

Checked by reading the code:
- Nothing references a pack type at compile time. There is no `using` of the pack and no asmdef reference. The shader is found by name (`Shader.Find("FlatKit/Stylized Surface")`), the outline feature by reflection.
- `HlFlatKitSwap.Available` is false without the pack, so `LookProfile.FlatKit` is false and `LookProfile.SoftCel` is true. The game draws the soft cel look in HlInkLit. `InkLookTests` already asserts this.
- `HlFlatKitAlwaysIncluded` is an Editor-only build step. With no pack it finds no shader and does nothing, so the tracked `GraphicsSettings.asset` is untouched.
- Net effect: those machines run, test and ship soft cel, never an error.

## 2. A machine that should see the real Flat Kit look

The pack is paid and gitignored (`unity/Assets/FlatKit/`). A shared master copy of every paid pack, Flat Kit included, lives at `~/Developer/Metr0niks-packs` (with .meta files). In any checkout or worktree that should see the look, run `npm run packs:link` (on main since 36a7c5219). It links the packs in, never overwrites a real copy, and the links do not show in `git status`. No Asset Store download or import by hand. The store recipe in `unity/Assets/SailOut/SOURCES.md` is only for refreshing the master copy.

## 3. Risks

1. **A release ships soft cel without the pack.** A build machine missing the pack builds quietly with the fallback look. Mitigation: the release preflight (`build.sh`) checks that `Assets/FlatKit` resolves (after `npm run packs:link`) and fails loudly, telling you to run packs:link.
2. **Saved look resets.** `hl.shaderLook4` and `hl.flatKitStyle1` already exist. Flat Kit is the default, so players who never picked a look get it. Players who saved Flat or Soft cel keep that pick. Only a key rename would reset them; do not rename.
3. **Tests differ by machine.** With the pack, `Available` is true and some captures differ; without it, soft cel. Rules tests (tier 1) do not care. `FirstLightFlatKitCapture` is `[Explicit]` and needs the pack, so it skips on CI.
4. World InkLit materials stay on HlInkLit (they draw facades, grime and windows); only actors and plain URP Lit swap. The look is therefore mostly soft cel plus Flat Kit actors and outline. That is intended.
5. Web (WebGL): the pack's shader and the runtime-added outline feature are untested in a web build.

## 4. Steps when kr0 says go

1. Merge the side branch (no pack files are in git).
2. Preflight check for the pack on the build machine.
3. Run `npm run packs:link` in kr0's checkout, the build worktrees (Metr0niks-build-*) and the web deploy clone; add it to their setup scripts so it is never forgotten.
4. Run `npm run utest -- --changed` on one machine with and one without the pack.
5. Capture the six First Light views once on main; kr0 checks them.
