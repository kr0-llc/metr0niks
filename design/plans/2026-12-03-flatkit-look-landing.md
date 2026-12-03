# Flat Kit look: landing on main (2026-12-03, plan only, nothing pushed)

kr0 chose Flat Kit style A "Clean ink" as Hardlight's look. This says what happens when the side branch lands on main. Code: `HlFlatKitSwap`, `HlFlatKitOutline`, `LookProfile` (`ShaderLook.FlatKit`, `FlatKitStyle`), the `_HlSoftCel` branch of `HlInkLit.shader`.

## 1. A main build without Assets/FlatKit (CI, utest runners, web deploy clone, build worktrees)

Checked by reading the code:
- Nothing references a pack type at compile time. There is no `using` of the pack and no asmdef reference. The shader is found by name (`Shader.Find("FlatKit/Stylized Surface")`), the outline feature by reflection.
- `HlFlatKitSwap.Available` is false without the pack, so `LookProfile.FlatKit` is false and `LookProfile.SoftCel` is true. The game draws the soft cel look in HlInkLit. `InkLookTests` already asserts this.
- `HlFlatKitAlwaysIncluded` is an Editor-only build step. With no pack it finds no shader and does nothing, so the tracked `GraphicsSettings.asset` is untouched.
- Net effect: those machines run, test and ship soft cel, never an error.

## 2. A machine that should see the real Flat Kit look

The pack is paid and gitignored (`unity/Assets/FlatKit/`), so each machine restores it. Recipe in `unity/Assets/SailOut/SOURCES.md`:
1. Download store id 143368 (Flat Kit: Toon Shading and Water, Dustyroom) with `SoAssetStore.Download(143368L, ...)`; it lands in `~/.local/share/unity3d/Asset Store-5.x/Dustyroom/`.
2. `AssetDatabase.ImportPackage(path, false)`, then import `Assets/FlatKit/[Render Pipeline] Universal (URP).unitypackage`.
3. Needs kr0's Unity account signed in on that machine. Do this on every machine that builds a release: the release build machine, and the web deploy clone if the web build should match.

## 3. Risks

1. **A release ships soft cel without the pack.** A build machine missing the pack builds quietly with the fallback look. Mitigation: the release preflight (`build.sh`) checks `Assets/FlatKit` and fails loudly.
2. **Saved look resets.** `hl.shaderLook4` and `hl.flatKitStyle1` already exist. Flat Kit is the default, so players who never picked a look get it. Players who saved Flat or Soft cel keep that pick. Only a key rename would reset them; do not rename.
3. **Tests differ by machine.** With the pack, `Available` is true and some captures differ; without it, soft cel. Rules tests (tier 1) do not care. `FirstLightFlatKitCapture` is `[Explicit]` and needs the pack, so it skips on CI.
4. World InkLit materials stay on HlInkLit (they draw facades, grime and windows); only actors and plain URP Lit swap. The look is therefore mostly soft cel plus Flat Kit actors and outline. That is intended.
5. Web (WebGL): the pack's shader and the runtime-added outline feature are untested in a web build.

## 4. Steps when kr0 says go

1. Merge the side branch (no pack files are in git).
2. Preflight check for the pack on the build machine.
3. Restore the pack on kr0-linux, the build worktrees and the web clone.
4. Run `npm run utest -- --changed` on one machine with and one without the pack.
5. Capture the six First Light views once on main; kr0 checks them.
