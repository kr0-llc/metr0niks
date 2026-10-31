# Unity multiplayer prototype plan

2026-10-31 · option paper for kr0 · Proposed, nothing here changes a GDD rule or the TDD until kr0 accepts the rows at the end.

## Where we are

- `unity/` holds a Unity 6.6 project (6000.6.5f1, URP) with the Pipeline package, so a Claude session can drive the open Editor through the Unity CLI: create objects, run C#, enter Play mode, read the console and capture the Game view. Proof: `unity/Assets/Scenes/HelloMetr0niks.unity` and [the Play mode capture](../art/unity-proof/hello-metr0niks-play.png).
- The TDD still says browser JavaScript ships (TDD-D18) and co-op runs on a room server (TDD-D1, TDD-D21). This plan needs kr0 to change both, so it proposes three rows instead of editing the TDD.
- The rules to keep: a deterministic, headless sim at 60 ticks a second, one seeded stream per match, the host's campaign, two players, the side running the sim decides everything, the guest predicts only its own movement, snapshots at 20 a second rendered 100 ms behind (TDD Co-op and netcode).

## Recommended stack

| Need | Pick | Version on this machine | Why |
| --- | --- | --- | --- |
| Rooms and join codes | Multiplayer Services (`com.unity.services.multiplayer`), Sessions API | 2.4.1 | One call creates a session with a join code, which is exactly the GDD's "host a room or join one with a room code" |
| NAT traversal | Relay, through the session | in Multiplayer Services | Two home PCs can connect without port forwarding or a server we run |
| Connection and messages | Netcode for GameObjects (`com.unity.netcode.gameobjects`) on Unity Transport, client-hosted | 2.13.3 | Simple listen-server model; custom messages carry our own inputs and snapshots |
| Two players in one Editor | Multiplayer Play Mode (`com.unity.multiplayer.playmode`) | 3.0.0 (built in) | Replaces the two-tab test: host and guest side by side, and the CLI can drive both |
| Rules | A C# port of `sim.js` in its own assembly with no UnityEngine reference | new | Same role as `sim.js`: one set of rules for play, tests and sweeps |
| Tests | Unity Test Framework EditMode tests, run with `unity test` | 1.8.0 (installed) | Headless, scriptable, can run in the pre-push hook next to `npm test` |

**Not picked:**

- **Netcode for Entities** (6.6.0, built in) has prediction and rollback built in, but it means moving the whole game to ECS. Too much for a solo developer, and our sim already does the job its ghosts would do.
- **NGO's distributed authority mode** spreads ownership across clients. The GDD needs one side to decide damage, credit and ties, so it doesn't fit.
- **A dedicated server** (the old room server) stays possible later; the sim is engine-free, so it can run headless on a server without changes. Not needed for two-player co-op.
- **Running `sim.js` inside Unity through a JS engine** would reuse the rules unchanged, but it is slow at 60 Hz with voxels and hard to debug. It stays useful as a test oracle if the port drifts.

## How the pieces fit

```
 Host PC (player 1, orange)                        Guest PC (player 2, cyan)
 ┌──────────────────────────────┐                  ┌──────────────────────────────┐
 │ View: camera, HUD, VFX, audio │                  │ View: same code               │
 │   reads state, plays events   │                  │   interpolates snapshots      │
 │ Sim (Metr0niks.Sim, C#)       │  input, 60/s     │   predicts own mech movement  │
 │   60 Hz fixed step, seeded    │ ◄─────────────── │ Input sampler                 │
 │   decides everything          │ ───────────────► │                               │
 │ NetBridge (NGO messages)      │ snapshot 20/s +  │ NetBridge                     │
 └──────────────┬───────────────┘ voxel diffs,      └──────────────┬───────────────┘
                │                  reliable events                  │
                └──────── Relay (Unity Multiplayer Services) ──────┘
                          session with a join code
```

- **Sim assembly** (`Metr0niks.Sim`, `noEngineReferences: true`): `Match.Create(opts)`, `SetInput(mech, input)`, `Step()`, state as plain arrays, an event list per tick, `TuneHash()` and `StateHash()`. Doubles and the same operation order as `sim.js`, so results stay close enough to compare rule by rule.
- **View** (MonoBehaviours): never holds a rule. Presentation effects never pause the sim (TDD-D16).
- **NetBridge:** NGO only connects, spawns one player object per client and moves bytes. Inputs go up every tick as the existing bitmask plus aim point. Snapshots come down 20 times a second as compact arrays, with voxel destruction as diffs. Events that must not be lost (wave clear, run over, contract done) go reliable.
- **City:** the voxel cityscape research suggests a seeded layout where only the seed and destruction changes cross the network. That fits this plan, but it is kr0's call and lands in milestone 4 at the earliest.

## Milestones

Each one ends with something kr0 can play or watch, captured through the CLI.

| # | Slice | Done when |
| --- | --- | --- |
| M0 | Editor link | Done 2026-10-31: CLI builds a scene, plays it and captures it |
| M1 | Sim core in C# | One mech moves, dashes, aims and fires; heat; one enemy type; scrap cubes; one wave. EditMode tests port the matching `rules-check.js` scenarios and pass with `unity test` |
| M2 | Single-player view | Greybox of one district, the 2:1 dimetric camera, Input System bindings from the GDD, a basic HUD (armor, heat, wave). Playable in the Editor |
| M3 | Two-player co-op | Host creates a session, guest joins with the code over Relay; inputs up, snapshots down, 100 ms interpolation, own-movement prediction. A Multiplayer Play Mode run through one wave with matching state hashes, plus snapshot size measured |
| M4 | Destruction | A seeded chunk city for one district, the support graph on 4×4×4 chunks, collapses, voxel diffs over the network. Checked against the TDD's collapse performance spike (60 fps at 1080p) |

Later: the rest of the GDD in the order of the fun pass implementation plan, the campaign layer and saves, the Warden.

## What kr0 needs to do

- **Accept or change the three rows below.** Until then, the Unity work stays in `unity/` and `game/` stays empty.
- **Link the project to Unity Cloud** for Relay and Sessions (M3 only). This creates a cloud project under kr0's Unity organization, so it waits for kr0's go. The Relay free tier covers a prototype.

## Proposed decision rows

| ID | Decision | Options considered | Trade-off |
| --- | --- | --- | --- |
| TDD-D22 | The next build is a Unity 6.6 project (URP), replacing browser JavaScript as the build being developed; once accepted, `unity/` moves to `game/` | Keep the browser build (TDD-D18); Godot 4 | Unity has the services for rooms and Relay and an Editor Claude can drive; the browser prototype stops being the game |
| TDD-D23 | Co-op is client-hosted: the host's game runs the sim and the guest connects through a Multiplayer Services session and Relay, using Netcode for GameObjects for transport only | Room server (TDD-D1, TDD-D21); Netcode for Entities; distributed authority | No server to run, and the host already runs the sim in the two-tab test; a host who leaves ends the room, which the GDD already says (GDD-D52) |
| TDD-D24 | The rules are ported to a C# sim assembly with no engine references; `tests/reference-sim/` stays the oracle and its rule scenarios are ported as EditMode tests | Run `sim.js` in a JS engine inside Unity; write new rules straight into MonoBehaviours | Keeps rules testable and headless; the port is real work and can drift, which the ported scenarios catch |
