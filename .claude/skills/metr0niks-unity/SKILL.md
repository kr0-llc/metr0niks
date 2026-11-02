---
name: metr0niks-unity
description: How the Metr0niks crew writes, tests and runs Unity code - folder rules, C# habits, EditMode and PlayMode tests, Unity CLI recipes, and which official unity:* skill to load for physics, navigation, multiplayer, post-processing, shaders, audio and UI. Load before any change under unity/.
---

# Metr0niks Unity

Unity 6.6, URP 17.6, project in `unity/`. Our own text: the ideas come from the community `unity-development` skill (akiojin/unity-mcp-server) and the official `unity:*` plugin skills, cut down to what this project uses. Sources in `SOURCE.md`.

## 1. Where code goes

| Folder | What | Who | Rule |
| --- | --- | --- | --- |
| `Assets/Metr0niks/Sim` | Rules, tuning (`Tune.cs`) | implementer | No `UnityEngine`. Deterministic: seeded RNG, fixed tick, no `Time.deltaTime`, no `Random` from Unity |
| `Assets/Metr0niks/Runtime` | Views, input, camera, feel | implementer (plain view), juicer (feel) | Reads sim state and events; never writes a rule (TDD-D16) |
| `Assets/Metr0niks/Shaders` | URP shaders, render features | juicer | Render Graph only |
| `Assets/Metr0niks/Tests` | EditMode tests (+ `PlayMode/` when added) | implementer, juicer | One rule per test |
| `Assets/<Lab>/` | Labs and boards (RaidLab, CityLab, InkPoc) | whoever the plan names | May read `Metr0niks/` but never edit it |

No new packages and no `ProjectSettings/` changes unless the plan says so and names the package.

## 2. C# habits

- **Cache, don't search.** `GetComponent`, `Find`, `Camera.main` go in `Awake`, never in `Update`. Wire references in the Inspector with `[SerializeField] private`.
- **Fail fast on wiring.** A missing serialized reference is a setup bug: check it once in `Awake` with `Debug.Assert(x != null, nameof(x), this)` and let it throw, rather than `if (x == null) return;` scattered through the frame. Null checks are for things that are allowed to be missing (an optional target, a dead enemy).
- **No per-frame garbage.** No LINQ, `new List`, string building or boxing in `Update`/`FixedUpdate`. Pool particles, projectiles and decals; reuse buffers.
- **Events, not polling.** Views subscribe to sim events in `OnEnable` and unsubscribe in `OnDisable`.
- **Small components.** One job each; a view that grows past ~300 lines splits.
- **No async frameworks.** Plain coroutines or `Awaitable` (Unity 6). UniTask and VContainer are not in the project; do not add them.
- **Names.** Namespaces `Metr0niks.Sim`, `Metr0niks.Runtime`; asmdefs per folder so Sim cannot see UnityEngine.

## 3. Tests

- **EditMode** for every rule (Sim) and every effect cap or event-to-cue map (Runtime). Fast, no scene.
- **PlayMode** when a slice's Player moment depends on input timing or physics (a heavy hit landing, a jump-jet arc, a Netsight toggle). Load the scene, drive input, step frames, assert on sim state:

```csharp
// Sketch: names other than GameRunner, ScriptedInput and Match are placeholders.
[UnityTest] public IEnumerator HeavyHit_LandsOnTimedRelease() {
    yield return SceneManager.LoadSceneAsync("Prototype");
    var runner = Object.FindFirstObjectByType<GameRunner>();   // once, not per frame
    runner.ScriptedInput = new MechInput { /* hold heavy */ };
    for (int i = 0; i < 30; i++) yield return null;
    runner.ScriptedInput = new MechInput { /* release */ };
    for (int i = 0; i < 5; i++) yield return null;
    Assert.That(/* runner.Match state shows the heavy hit */ true);
}
```

  Drive the sim through `GameRunner.ScriptedInput` (a `MechInput?`) first: it tests the rule path without device noise. When the test is about the input layer itself (key timing, rebinding), use `InputTestFixture` from the Input System test framework (`com.unity.inputsystem` 1.20 is installed) to press and release keys. PlayMode tests go in `Tests/PlayMode/` with their own asmdef. For whole-loop checks, turn on `GameRunner.Autopilot` (an instance field, F9 in play).

## 4. Unity CLI recipes (run inside `unity/`)

| Need | Command |
| --- | --- |
| Editor up? | `unity status` (open with `unity open`, wait for ready) |
| Compile | `unity recompile` (zero errors) |
| Tests | `unity command test run --mode EditMode --filter Metr0niks` (PlayMode: `--mode PlayMode`) |
| Play | `unity command start` / `unity command stop` |
| Poke state | `unity command eval` on the `GameRunner` instance, e.g. set `Autopilot = true` |
| Errors | `unity command console get --level error` |
| Capture | `unity command game_view` (saves under `Assets/`; move to `art/`, delete the asset copy) |

Composite recipes:

- **Build check** (implementer, juicer): recompile, EditMode tests, console errors empty.
- **Play check** (verifier): build check, open the plan's scene, start, autopilot or scripted input for 60 s, console errors, one capture per Player moment, stop.
- **Visual change** (juicer): capture before and after from the same camera; both go in the Feedback map.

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
