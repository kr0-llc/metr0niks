# SailOut technical design

Started 2026-11-29 · Spec: [sailout.md](sailout.md).

## Assemblies and folders

| Path | What |
| --- | --- |
| `unity/Assets/SailOut/Runtime/` (`SailOut.asmdef`, Input System only) | `SoMech` (character controller, gaits by camera heading), `SoDrive` (plays the FRAME clips by state: _Start, _loop, _End; `SoPin` holds the Root bone), `SoChaseCam`, `SoFreeCam`, `SoDirector` (T, H, Esc), `SoLevels` (additive level swap, spawn marker, fall-out respawn), `SoHud` (IMGUI controls and level list), `SoPipeline` |
| `unity/Assets/SailOut/Editor/` (`SailOut.Editor.asmdef`) | `SoSceneBuilder` (the rig scene, level copies), `SoLevelBuilder` (the level list and the Gallery), `SoMaterials` (pack material conversion, toon copies of the mech's materials), `SoUndercity` (the Neon Undercity: reads `Hardlight.Gen`'s authored-map build, the editor assembly's only Hardlight reference), `SoAssetStore` (lists and downloads My Assets through the Package Manager's internal services, by reflection), `SoShots` (camera to JPG) |
| `unity/Assets/SailOut/Shaders/SoNeonScreen.shader` | URP unlit stand-in for Daelonik's ASE ScreenGlitchy, HologramSimple and Hologram: same properties, stripes and a glitch band; `_SO_TRANSPARENT` for holograms |
| `unity/Assets/SailOut/Rendering/` | `SailOut-URP`, `SailOut-Renderer` (copies of Flat Kit's example), `SailOut-Post` (bloom, ACES, grade, vignette) |

No code references a pack type, Hardlight, Core or FrameMech code, so the assemblies compile without the packs and Hardlight never sees them. The scene and materials reference pack assets by GUID, and the mech uses FrameMech's `FmMech.controller` asset (one state per FRAME clip).

## Rendering

`SoPipeline` swaps `QualitySettings.renderPipeline` to `SailOut-URP` while the scene is open (Edit and Play) and hands the previous asset back when it closes, so Hardlight's `PC_RPAsset` and renderer are never edited. Flat Kit's screen-space outline and fog features are off in the copy; the per-object outline feature is on.

## Not yet

No tests (no rules). No player build. No co-op. Neon City packs, when added, need `SoMaterials.ConvertPacks` and a rebuild; the street's missing prefabs come back by GUID.

## Look start, lit lift, beams (tech-artist 2026-12-02)

- Play starts in the toon look (`SoLook.Toon = true`, builder and both scenes); the profile opens on "Current bright" unless `SailOut.Look` is set in PlayerPrefs. `L` switches to the packs' lit look, which `SoLookWorld.ApplyLit` lifts with a cool sun, a trilight ambient and +0.95 exposure (`LitSun`, `LitAmbient`, `LitExposure`, `LitLiftOn` to A/B); `SoLook.Swap` lightens the `SoCityFloor` tint under URP Lit and puts the toon tint back on toon.
- Light beams (relay, terminal, droid) use `SailOut/Beam` (`Shaders/SoBeam.shader`, made by `SoBeamMat.Make`): alpha blended, both faces, alpha 0 inside 3 m of the camera and full at 9 m, softened toward the silhouette.
- `SoChaseCam` skips `SoTarget` dummies and `SoDrone`s in its occlusion sweep; `SoTarget.Build` is a training stand (plate, post, board with bullseye), not a pill.
