---
name: metr0niks-unity
description: How the Metr0niks crew writes, tests and runs Unity code - folder rules, C# habits, EditMode and PlayMode tests, Unity CLI recipes, and which official unity:* skill to load for physics, navigation, multiplayer, post-processing, shaders, audio and UI. Load before any change under unity/.
---

# Metr0niks Unity

Unity 6.6, URP 17.6, project in `unity/`. Our own text: the ideas come from the community `unity-development` skill (akiojin/unity-mcp-server) and the official `unity:*` plugin skills, cut down to what this project uses. Sources in `SOURCE.md`.

## 1. Where code goes

| Folder | What | Who | Rule |
| --- | --- | --- | --- |
| `Assets/Core` | Shared rules (`Metr0niks.Core`, `RulesProfile`) and their tests | implementer | No `UnityEngine`, deterministic; both games read it |
| `Assets/Hardlight/Sim` | Hardlight rules | implementer | Engine-free, references only Core and `Hardlight.Gen`; the Unity sim and its EditMode tests are the rules reference |
| `Assets/Hardlight/Gen`, `Ink` | District generator (`Hardlight.Gen`, engine-free) and ink render and kit (`Hardlight.Ink`, namespace `Hardlight.InkKit`) | implementer, juicer | Hardlight owns them; the Legacy copies stay frozen |
| `Assets/Hardlight/{Net,Runtime,Tests}` | Netplay, views, input, feel, UI; EditMode and PlayMode tests | implementer, juicer | Views read sim state and events and never write a rule (TDD-D16); asmdefs reference only Core, `Hardlight.*` and Unity packages |
| `Assets/Hardlight/{Shaders,Art,Resources}` | URP shaders, GLBs, the few things that must be in Resources | juicer | No new `Resources.Load`: shaders through `HlShaderRefs.Find`, meshes through `HlMeshRefs` (GLB in `Art/Meshes`, then Hardlight > Build > Rebuild Mesh Refs); nothing large in a `Resources` folder |
| `Archive/MetroLab/**` | Metro Lab, a lab of level design, procedural maps and a building showcase (`Gen` engine-free with its own `Gen/Base` copy, `Rendering`, `Runtime`, `Tests`, `Scenes`) | implementer, juicer | Archived 2026-12-02 outside Assets, not imported; formerly referenced no Legacy, Core or Hardlight and nothing references it; scene never in Build Settings; test it with `unity command test run --mode EditMode --filter Metr0niks.MetroLab` |
| `Archive/Legacy/**` | The voxel game and old labs (Metr0niks, ArtBoards, NetPoc, CityLab, RaidLab, InkPoc) | nobody by default | Archived 2026-12-02 outside Assets, not imported; restore a folder with `git mv` (and its `.meta`) only on purpose; nothing in Assets references it |

No new packages and no `ProjectSettings/` changes unless the plan says so and names the package.

## 2. C# habits

- **Cache, don't search.** `GetComponent`, `Find`, `Camera.main` go in `Awake`, never in `Update`. Wire references in the Inspector with `[SerializeField] private`.
- **Fail fast on wiring.** A missing serialized reference is a setup bug: check it once in `Awake` with `Debug.Assert(x != null, nameof(x), this)` and let it throw, rather than `if (x == null) return;` scattered through the frame. Null checks are for things that are allowed to be missing (an optional target, a dead enemy).
- **No per-frame garbage.** No LINQ, `new List`, string building or boxing in `Update`/`FixedUpdate`. Pool particles, projectiles and decals; reuse buffers.
- **Events, not polling.** Views subscribe to sim events in `OnEnable` and unsubscribe in `OnDisable`.
- **Small components.** One job each; a view that grows past ~300 lines splits.
- **No async frameworks.** Plain coroutines or `Awaitable` (Unity 6). UniTask and VContainer are not in the project; do not add them.
- **Names.** Namespaces `Hardlight.Sim`, `Hardlight.Runtime`; asmdefs per folder so Sim cannot see UnityEngine.

## 3. Tests

- **EditMode** for every rule (Sim) and every effect cap or event-to-cue map (Runtime). Fast, no scene.
- **PlayMode** when a slice's Player moment depends on input timing or physics (a heavy hit landing, a jump-jet arc, a Netsight toggle). Load the scene, drive input, step frames, assert on sim state:

```csharp
// Sketch: names other than HlRunner, ScriptedInput and Raid are placeholders.
[UnityTest] public IEnumerator HeavyHit_LandsOnTimedRelease() {
    yield return SceneManager.LoadSceneAsync("Prototype");
    var runner = Object.FindFirstObjectByType<HlRunner>();   // once, not per frame
    runner.ScriptedInput = new PilotInput { /* hold heavy */ };
    for (int i = 0; i < 30; i++) yield return null;
    runner.ScriptedInput = new PilotInput { /* release */ };
    for (int i = 0; i < 5; i++) yield return null;
    Assert.That(/* runner.Raid state shows the heavy hit */ true);
}
```

  Drive the sim through `HlRunner.ScriptedInput` (a `PilotInput?`) first: it tests the rule path without device noise. When the test is about the input layer itself (key timing, rebinding), use `InputTestFixture` from the Input System test framework (`com.unity.inputsystem` 1.20 is installed) to press and release keys. PlayMode tests go in `Tests/PlayMode/` with their own asmdef. The autopilot (`HlRunner.Autopilot`, F9) is not used for checks (kr0 2026-11-29).

## 4. Unity CLI recipes (run inside `unity/`)

| Need | Command |
| --- | --- |
| Editor up? | `unity status`. To open one: `npm run editor:slot -- --project unity` first (also clears a leftover scene backup so the start does not stop on a dialog) (waits while 6 Editors are open or memory is short; cap kr0 2026-11-23), then `unity open`, wait for ready. Close it when done |
| SailOut levels, Foundry, Neon packs | Not in git. `npm run packs:link` symlinks the shared master (`~/Developer/Metr0niks-packs`) into this worktree's `unity/Assets` (`tools/packs/README.md`); the Sandbox greys a level that is not built here and says so. Every Editor imports them into its own Library (long once) |
| Compile | `unity recompile` (zero errors) |
| Tests | `npm run utest -- --changed --no-here` from the repo root (scoped, cached, parallel batchmode through `unity test`; `--class A,B`, `--final` once at a set's last check, `--playmode`; `tools/utest/README.md`). Never one Editor per class; `unity command test run` only for one quick class in an Editor you already have open |
| Build, preflight | `bash tools/playtest/build.sh` and `bash tools/web/build.sh` call `unity build --target … --execute-method Hardlight.Runtime.HardlightBuild.<Win/Linux/WebGL> --output-path … --args "-hlBuildId …"`; preflight uses `unity run` and `unity test`. Run `npm run editor:slot` first; after any batch run `git checkout -- unity/ProjectSettings/ unity/Assets/Settings/` |
| Play | `unity command start` / `unity command stop` |
| Poke state | `unity command eval` on the `HlRunner` instance, e.g. set `ScriptedInput` |
| Errors | `unity command console get --level error` |
| Capture | `unity command game_view` (saves under `Assets/`; move to `art/`, delete the asset copy) |

Composite recipes:

- **Build check** (implementer, juicer): `npm run utest -- --changed --no-here` (it compiles first; a compile error shows in its log tail). With an Editor already open: `unity recompile`, console errors empty.
- **Play check** (verifier): build check, open the plan's scene, start, scripted input or dev console `setup` and scenario lines for 60 s (never the autopilot), console errors, one capture per Player moment, stop.
- **Visual change** (juicer): capture before and after from the same camera; both go in the Feedback map.

Automated runs (batchmode, the Test Runner) are muted; opt in with `METR0NIKS_AUDIO=1` (or `-audio`) for audio and juice checks.

**kr0's save is never an agent's** (Foundry 6a, `HlSaveStore.ResolveDir`): Hardlight saves its campaign to disk. Every agent run passes `-hlnosave` (or `-hlsavedir <temp path>`, or sets `HL_SAVE_DIR`) to a player build, and never ticks Hardlight > Save > Use Real Save In Editor. Test Runner, batchmode, `-hlpreflight` and `-autopilot` runs get a temp folder on their own; Editor play uses the sandbox `hardlight-editor-save` in the temp folder unless kr0 ticked that menu item.

The full CLI is in the `unity:unity-cli` skill.

## 5. Which official skill to load

| Task | Skill | Agent |
| --- | --- | --- |
| Any CLI, Editor, build or test question | `unity:unity-cli` | implementer, verifier |
| Adding or checking a package | `unity:unity-package-management` | architect (decides), implementer |
| Hits, raycasts, triggers not firing, ragdolls | `unity:physics-3d-collision` | implementer |
| Enemy pathing, NavMesh, patrols | `unity:initialize-ai-navigation` | implementer |
| Co-op sessions, lobbies, Relay, hosting | `unity:setup-multiplayer-services` | architect, implementer |
| Voice or text chat for co-op | `unity:setup-vivox-voice-chat` | architect (later) |
| Bloom, tonemap, grade, vignette | `unity:urp-postprocessing` | juicer |
| Custom render passes (outline, Netsight) | `unity:validate-urp-render-graph-renderer-feature` | juicer, reviewer |
| HLSL into Shader Graph | `unity:shader-graph-create-custom-node` | juicer |
| Mixer routing, audio import | `unity:audio-setup-mixers`, `unity:optimize-audio` | juicer |
| HUD, menus, garage UI | `unity:ui` (routes to `ui-uitk` or `ui-ugui`) | implementer, juicer |
| Shipping lines from `content/text` in game | `unity:localization` (accepted text only) | implementer (later) |
| Browser build size | `unity:optimize-web` | verifier (later) |

Skip for now: ads, IAP, live-ops services, 2D tilemaps and sprite atlases (not in the game).

## 7. Specs for the build you touch

Build-specific facts (scale, controls, camera, dev console, recipes, known gaps) are in `design/prototypes/<name>.md` (Hardlight: `hardlight.md`; Voxel2: `voxel2.md`), and its technical design (assemblies, determinism, netcode, saves, tests) in `<name>-tdd.md`; neither is in the GDD or the general `design/tdd.md`. Read both before changing a prototype and update them after.
