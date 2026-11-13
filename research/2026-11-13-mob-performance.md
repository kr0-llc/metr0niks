# Hardlight Raid with many mobs: measurements and ranked causes (2026-11-13)

kr0 asked (2026-11-13) to improve performance for large numbers of mobs. This is the measurement pass; no game code changed. Budgets are `design/prototypes/hardlight-tdd.md` section 11 (avg 16.7 ms, p99 33.4 ms, worst 250 ms, at most 5 frames over 50 ms, sim median under 1 ms per tick with 2 mechs).

## How it was measured

- Linux **development** player (`build.sh --only linux --dev`, commit 9a7c91d0) at `unity/Builds/Hardlight-Dev-Linux64`. Machine: Ryzen 7 5800X, RTX 3090, **OpenGLCore** backend (the Linux player's default here), 1920x1080 window, vsync off, audio muted as in `preflight.sh` (`PULSE_SERVER=unix:/nonexistent/none`, no `METR0NIKS_AUDIO`).
- The probe (`-hlpreflight`) and the dev flags **do** run together. The probe drops in at Title, then `DevHost.Boot` (frame 5+) applies `-hlscenario`, whose `level 3` + `seed 4242` restarts the raid; the probe reads `run.Raid` every frame so it follows the new raid, and its autopilot stays on. Probe frames count from 3 s after the first tick (warm-up excluded), 45 s each. Spawns are `commands` in scenarios (`unity/Assets/Hardlight/Dev/Scenarios/mobperf-N.json`, level 3, seed 4242, `god on`), applied at tick 0 right after the restart. `mobperf-200-late.json` spawns at raid t = 10 s via `script`, so the probe sees the spawn hitch.
- Mix: 40% walker, 30% drone, 20% tick, 10% sniper; 2 Bulwarks at 100 and 200. `renderers` and `materials` are counted by the probe at ~5 s, active or not.
- Sim cost: the probe has no per-tick timing, so a new explicit EditMode measure (`Tests/HardlightMobPerfMeasure.cs`, Editor Mono, 1 mech, same mix, best of 2) gives ms per tick. JSONs and `run.sh` are in `tuning-runs/2026-11-13-mob-perf/`.
- Not available without code changes: per-pass GPU time, draw-call counts, per-frame allocation. GC count (`gc0`) is 119 to 126 in every run including the baseline, so mobs add no steady allocation.

## Results (1080p unless noted; ms)

| run | res | avg | p95 | p99 | max | >50 ms | renderers | materials | reserved MB |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| baseline, no extra mobs | 1920x1080 | 2.5 | 4.7 | 8.7 | 24.0 | 0 | 2141 | 159 | 547 |
| 25 mobs | 1920x1080 | 3.8 | 5.9 | 6.9 | 14.2 | 0 | 3258 | 360 | 547 |
| 50 mobs | 1920x1080 | 5.3 | 7.9 | 8.5 | 11.0 | 0 | 4429 | 548 | 549 |
| 100 mobs | 1920x1080 | 7.8 | 10.4 | 11.1 | 30.8 | 0 | 6835 | 960 | 809 |
| 200 mobs | 1920x1080 | 10.7 | 13.8 | 15.3 | 36.8 | 0 | 11407 | 1734 | 817 |
| 100 mobs | 1280x720 | 6.4 | 9.9 | 14.4 | 31.6 | 0 | 6835 | 960 | 553 |
| 100 mobs | 2560x1440 | 9.7 | 13.1 | 13.9 | 18.6 | 0 | 6835 | 960 | 553 |
| 100 mobs, `hud off` | 1920x1080 | 7.5 | 10.3 | 11.2 | 25.1 | 0 | 6835 | 960 | 553 |
| 200 mobs, `freeze on` (AI off) | 1920x1080 | 9.9 | 12.9 | 14.6 | 24.3 | 0 | 11406 | 1733 | 817 |
| 200 mobs spawned at t = 10 s | 1920x1080 | 7.1 | 11.1 | 11.9 | **232.7** | **2** | (spawn after the count) | | 815 |

Per kind, 80 of one kind each (baseline 2.5 ms): walker 4.1 (+0.020 ms per mob), drone 3.2 (+0.009), **sniper 8.2 (+0.072)**, tick 2.4 (about 0: ticks detonate on the godded mech and are gone by the measured window, so unmeasured). Renderers per mob (incl. hidden): walker 57, drone 30, tick 22, sniper 99.

Sim, ms per tick: 25 mobs 0.16, 50 0.21, 100 0.33, 200 0.81, 400 1.76 (superlinear; 0 mobs reads 1.6 because waves and the autopilot run, not explained here). Freeze at 200 saved 0.6 ms in the player, consistent.

All averages stay under 16.7 ms on this machine, and p99 under 33.4 ms. What fails the TDD gates is the **spawn hitch**: 233 ms for 200 at once, 2 frames over 50 ms, against a 250 ms worst-frame budget. A weaker CPU or GPU will not have this headroom; avg grows about 0.04 ms per mob.

## CPU or GPU

CPU/driver-bound here. At 100 mobs the frame went 6.4 (720p) to 7.8 (1080p) to 9.7 ms (1440p) while the pixel count went x2.25 then x1.8; about 80% of the 1080p frame does not scale with resolution. The baseline barely moves (2.8 at 720p, 2.5 at 1080p). The HUD costs about 0.3 ms at 100 mobs and nothing measurable at 200. Resolution-dependent cost (about 1 ms per megapixel at 100 mobs) is the fixed full-screen work: JFA init + 3 steps (`HlLook.JfaFirstStep`: 4, 2, 1) on RG32F, the mask, SSAO, an opaque-texture copy. It does not grow with mob count, so a GPU-bound weak card pays it from the baseline on. The OpenGLCore backend raises CPU submission cost; Vulkan was not tried.

## Ranked causes

Savings below are estimates from the measured slopes unless a number says measured.

1. **Visible renderers per enemy, snipers worst.** A sniper is about 54 primitive meshes plus 2 line renderers (`EnemyViews/SniperView.cs:58-153`), a tick about 10, a walker 5 Tripo meshes. Measured: a sniper costs 3.6x a walker per mob. Each renderer is submitted several times: depth/normals prepass, up to 4 shadow cascades, forward, and the actor mask. Fix: bake the sniper (and tick) to one skinned or merged mesh like the walker, or at least `CombineMeshes` its static parts per pose group. Saves roughly 0.05 ms per sniper (about 1 ms of the 8 at 200 mix, 5 ms for 80 snipers).
2. **Shadows on every enemy part.** `TripoKit.Mount` (`TripoKit.cs:194`) sets `ShadowCastingMode.On`; primitives default On; `PC_RPAsset.asset:57-58` has 4 cascades to 50 m, 2048 map, soft shadows. Enemies spawn 20 to 80 m out, so most are inside the range. Fix: enemy renderers `ShadowCastingMode.Off` beyond the second cascade (or always for ticks, drones and sniper details), and 2 cascades in the PC asset. Not isolated by a build; expected 15 to 25% of render CPU at 200.
3. **Enemies are drawn twice into the actor mask.** `MarkActorParts` (`ActorViews.cs:301-305`) gives enemy renderers both `ActorLayer` and `EnemyLayer`; `InkJumpFlood.cs:67-86` draws the ActorLayer list and then the EnemyLayer list, and the second overwrites the first, so the first draw of every enemy renderer is wasted. Fix: enemies carry only `EnemyLayer`. Saves one of about eight submissions per enemy renderer, about 10% of the enemy slope.
4. **Hidden primitive twin on every walker and drone, plus spawn cost.** `EnemyView.Make` (`ActorViews.cs:285`) builds the full primitive body (about 45 parts, walker) and then the Tripo meshes; each part is `CreatePrimitive` plus `DestroyImmediate(Collider)` (`Ink/Kit/Shapes.cs:31-36`) and each `M()` call is a new `Material` (`ActorViews.cs:279-282`; 8.7 materials per mob). `TripoKit.Register` is a `List.Contains` (`TripoKit.cs:208`). Measured: 233 ms to spawn 200, +270 MB reserved at 80 snipers. Fix: build the primitive body only when F1 asks for it (`TripoKit.Enabled` false), share materials (one per colour via `InkVolumeFactory.Lit`, which already caches) and use a `MaterialPropertyBlock` for flash; pool enemy views. Spawn hitch should fall by about 4/5.
5. **Per-frame `SetFloat("_Flash")` on every material of every enemy**, including the hidden twin (`ActorViews.cs:446`): about 1,700 calls a frame at 200, each dirtying a material for the SRP Batcher. Fix: write only when the value changes (it is 0 most of the time), or a property block on visible renderers only. Estimate 0.1 to 0.3 ms at 200.
6. **Sim O(n^2) loops.** `Separate()` (`Sim/RaidWorld.cs:84-96`) checks every enemy pair each tick; `ActorViews.Capture` scans `raid.Enemies` once per view to find removed enemies (`ActorViews.cs:129`). Measured: 0.33 ms per tick at 100, 0.81 at 200, 1.76 at 400, under the 1 ms gate to 200 but heading past it; the freeze run shows 0.6 ms of the player frame. Fix: a uniform grid (cell about 8 m) for the push pass and a `HashSet<int>` of live ids for Capture. Low priority below about 300 mobs.
7. **`HlRunner.Pacing` every frame** (`HlRunner.cs:310-322`): `WorldToViewportPoint` plus a voxel `Los` per enemy until one is seen, so with none in view it is n ray casts a frame. Not isolated; fix: run it at 4 Hz.
8. **Fixed full-screen cost** (JFA, SSAO, opaque copy; `m_RequireOpaqueTexture: 1` in `PC_RPAsset.asset:23`): about 1 ms per megapixel; not mob-dependent. Cheaper: JFA step count (3 steps at ActorLine 6 px), half-resolution field, drop the opaque copy if nothing reads it.

Not causes: no colliders or physics (the sim is voxel-based; primitive colliders are destroyed), no per-enemy lights (one Moon), audio (pooled voices), GC (flat at 120 collections in 45 s).

## Summary for BOARD.md

Measured Hardlight Raid at 25, 50, 100 and 200 mobs on the Linux dev player (RTX 3090, 1080p): frame avg 3.8, 5.3, 7.8 and 10.7 ms against 2.5 ms empty, all inside the 16.7 ms budget here, but CPU-bound (resolution moves about 20% of the frame), growing about 0.04 ms per mob, and a 200-mob simultaneous spawn hitches 233 ms (budget 250 ms). Per mob a sniper costs 3.6x a walker (about 54 renderers). Ranked causes: renderer count per enemy (snipers, ticks), shadows on every part with 4 cascades, enemies drawn twice into the actor mask, the hidden primitive twin and per-enemy material instances built at spawn, per-frame `_Flash` writes, then the O(n^2) sim pass (0.8 ms per tick at 200). Data in `tuning-runs/2026-11-13-mob-perf/`; the plan comes next.
