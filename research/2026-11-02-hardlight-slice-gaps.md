# Hardlight Raid slice: feature gaps and milestones

2026-11-02 · architect · for kr0. Covers the ask "develop the Hardlight Raid prototype until it is playable as a single level: start the game, see the garage, play, extract or die; at least a POC of every part of the GDD; the ink look; ready for multiplayer but no networking yet". The plan and file claims are on `BOARD.md` ("Hardlight Raid slice").

**Direction (kr0, 2026-11-02): "hardlight raid is a different game prototype than the voxel grime micro".** So:

- Hardlight gets its own rules core, views and scene under `unity/Assets/Hardlight/`. It does not build on `unity/Assets/Metr0niks/` (Sim, Runtime, Micro). It may copy patterns from it and reuse InkPoc and Raid Lab code by reference or copy, without editing those folders.
- The GDD is the checklist of parts to cover at POC level, adapted to a raid district. Its rules (isometric camera, Overpass Sector 4, voxel damage) are not changed for this; nothing goes in `gdd-decisions.md`.
- The architecture choice is Proposed as TDD-D26.

## Picks this assumes (pending kr0, cheap to swap)

| # | Pick | Alternatives | Cost to swap |
| --- | --- | --- | --- |
| 1 | **Look: pure ink.** The InkPoc and Raid Lab render stack (InkLit toon ramp and hatching, outline with line boil, wash, paper grain, indigo with pink and cyan spot colour), aiming at `art/boards-hardlight/ink-*.jpg`. Mech: InkPoc's Breaker. Enemies: inked shapes | Neon noir, painterly cel (the other two board sets) | Views only |
| 2 | **Camera:** third-person chase, twin-stick kept. WASD drives the legs relative to the camera; the torso turns toward the crosshair at a turn rate | Torso locked to the camera | The sim takes a world-space move vector either way |
| 3 | **Netsight way A.** Tab overlay; solo, the sim runs at 20%; co-op, the mech braces. Two powers, Blackout and Structural mark, from one shared Bandwidth meter | Way B (uplink nodes), way C (quick-cast minimap) | M3 only; the powers are input bits either way |
| 4 | **Extraction:** after the last wave, a 6 s Extract or Overtime prompt, as in the GDD (M2). The pad on the podium and a vault demolition come as the finale in M4 | Extract only by reaching the pad | One rule in M2 |

Numbers start from the GDD where a part has one (timings, damage, heat, wave counts, scrap, prices). Lengths are multiplied by 6.25, because the GDD's 1.6 m mech is drawn here at 10 m. Mech top speed is the exception: about 8 m/s from InkPoc's feel, since 6.25 x 4.4 m/s would be 27 m/s. Every number sits in `HlTune.cs` for game-feel and kr0.

## Scale and world

- **Units are visual metres.** The mech is 10 m tall with a 5 m footprint. The district is Raid Lab's seed 4 grid as-is: 192 x 192 x 96 m of 1 m voxels, built for this mech (11 m headroom, 1 m steps, drops up to 6 m, 12 m streets).
- **Multi-level from M1.** The walk rules are Raid Lab's `Walkable` test, so the on-ramp, deck, skybridge, grand stair and podium plaza are all reachable and the raid climbs west to east.
- **Collision, aim and pathing all use that one grid.** The sim never touches Unity physics.
- **Destruction in ink is chunks, not voxels.** The grid is cut into breakable chunks: about 8 m blocks per structure, each pillar its own stack, and each deck span between two pillar pairs.
  - A chunk has health from its size and material. A hit puts its structural share into the chunk under the impact.
  - A broken chunk clears its voxels and bursts into ink shards.
  - Chunks link into a support graph: ground, chunks below, neighbours in the same structure; spans are held only by their pillars.
  - Anything left unsupported creaks for 0.9 s, falls as one piece and lands with damage. Two broken pillars drop the span between them.
  - This is where the Structural mark plugs in (M3).

## Gap list

"Unity today" means anything that already exists and can be reused or copied: InkPoc (`unity/Assets/InkPoc/`), Raid Lab (`unity/Assets/RaidLab/`), NetPoc, and the patterns in the voxel game's sim (`unity/Assets/Metr0niks/Sim`, copy only). M1 to M4 are the milestones below.

| GDD part | Reusable today | Missing for Hardlight | Slice POC (milestone) |
| --- | --- | --- | --- |
| Core loop (title, garage, drop in, waves, extract or Overtime; death resets the climb) | Voxel sim's wave, extract and dead flow (pattern) | All of it in `Hardlight/Sim` | One raid with waves and an end panel (M1); title, garage, prompt and report loop (M2) |
| Waves and pacing | GDD wave table and drop order (pattern) | Spawn points on standable ground, out of sight | Five waves: GDD counts, with riot drones for bots and police walkers for loaders (M1) |
| Levels and zones | Raid Lab's bands (Undercity, avenue and deck, civic strip, podium) | Level scaling | Levels 1 to 5 on the same district with GDD scaling. Bands stand in for zones: later levels spawn deeper toward the podium (M2) |
| Contracts | None | Table, progress, reward | One per raid from three: Bring it down (2 spans), Full combo (x4), Wrecking crew (N chunks) (M2) |
| Sector conditions | None | Table, overrides | One per raid from three: Reinforced (chunks tougher, collapse scrap x2), Heat wave, Scrap storm (M2) |
| Extract and Overtime | Pattern | Choose state, 6 s prompt, Overtime wave with x1.5 drops | Built (M2); the pad finale (M4) |
| Controls and camera | InkPoc `MechPilot` (orbit camera, legs and torso, jets, timing ring art) | Driven by the sim, not `CharacterController` | Chase camera, twin-stick, crosshair aim on the grid (M1) |
| Combat: light gun, heat, dash | InkPoc minigun look, jets | Rules in the sim | Minigun with GDD heat and lockout; jump-jet dash (M1) |
| Combat: heavy timing hit | InkPoc ring and Breaker strike animation | GDD ring (1.0 s target, plus or minus 0.086 s and 0.31 s, auto-Miss at 1.31 s), ATB, grades, knockback, stagger, combo | Built (M1); a PlayMode test proves the timed release |
| Mech building and parts | GDD parts table | Six slots, derived stats, weight | Starter four plus about six stat-only parts and one more weapon (M2) |
| Weapon upgrades | GDD prices | Mk I to III | Minigun and pile-bunker (M2) |
| Garage and drop pods | `art/boards-hardlight/ink-garage.jpg` | Garage screen; pods | Garage in ink panels; Field repair and Overclock pods (M2); Scrap cache and Strike beacon (M4) |
| Economy: scrap, repairs, wear | GDD rules | All | Cubes, banking, prices, wear, Repair (M2) |
| Destruction | Raid Lab marks (pillars and the spans they hold), CityLab `VoxelGrid` | Chunks, support graph, collapse, landing | Built (M1, see Scale and world) |
| Hazard props | Raid Lab: deck spans, glass skywalks, the vault tower | Rules | Spans (M1); skywalks and the vault tower (M4) |
| Enemies and AI | InkPoc `Dummy` shapes; voxel sim behaviours (pattern) | Nav over a multi-level grid; the enemies | Riot drone (patrol bot role) and police walker (loader role) (M1); turrets on Raid Lab's turret marks (M2); tick drones (Scuttler role) (M4) |
| Bosses | Voxel sim sniper (pattern) | A boss | Rooftop sniper as the wave-3 and wave-5 boss, with the hard variant on wave 5 (M4) |
| Map | Raid Lab Netsight shaders, InkPoc `HoloMap` | A map of the live raid | The Netsight overview (M3) |
| Player journey and menus | InkPoc comic HUD (`InkHud`, `InkUiArt`) | Title, garage, pause, report, campaign over, victory, settings | Ink panels (M2); victory after level 5 (M4) |
| Match stats | Pattern | Per-player per-wave record and the report | Record plus a report with scrap count-up (M2); per-wave chart (M4) |
| Audio | None | All | Grade sounds, minigun and impacts (M1 juice); five music cues (M2); full pass and voice captions (M4) |
| Save | None | Campaign file | JSON in `persistentDataPath`, written on extract, death and purchase (M2) |
| Co-op readiness | NetPoc (Relay, LAN) proves transport | Input split from devices, replay, snapshot | Input log and replay test (M1); two local input sources, a snapshot draft and its size (M4); no networking |
| Revive, Redline, blueprints, Elites, Warden, call-ins | None | All | Out of the slice |
| **Hardlight: Netsight map** | Raid Lab Netsight look, InkPoc Tab blend | Over the live sim, with actors | Way A (M3) |
| **Hardlight: powers** | None | Rules | Blackout, Structural mark (M3) |
| **Hardlight: Bandwidth** | None | Shared meter | Fills from Perfects, kills and spiking the uplinks (M3) |
| **Hardlight: the climb** | Raid Lab route, ramp, stair and podium | Rules use of them | Walkable from M1; the route sets later waves' spawns (M2) and the finale at the pad (M4) |

## Milestones

Each one is a playable slice through the full crew route; M2 to M4 get their own plans when the one before is Done.

1. **M1, raid core** (planned on `BOARD.md`).
   - Rules: `Hardlight/Sim` on Raid Lab seed 4. Movement on the 1 m grid with ramps and stairs, chase camera and twin-stick, minigun, heat, jump-jet dash, pile-bunker on the GDD timing ring.
   - World: chunk destruction and span collapse.
   - Enemies: riot drones and police walkers in five waves, scrap cubes.
   - Ending: death or extract after wave 5, with an end panel and Restart.
   - Look and tests: the ink look, a small ink HUD, input log and replay test.
2. **M2, the loop.**
   - Flow: title, garage, drop-in, raid, Extract or Overtime prompt, report, garage. A death resets to level 1.
   - Campaign: levels 1 to 5 on the district.
   - Garage: parts with tradeoffs, upgrades, wear and repair, banked scrap, save.
   - In the raid: pods, turrets, one contract and one condition per raid, the stats record.
   - Also: pause, settings, music.
3. **M3, Netsight.**
   - Map: Tab overlay over the live raid (enemies orange, crew pink, load lines on pillars).
   - Time: solo, 20% stepping; co-op, brace.
   - Powers: Bandwidth, Blackout, Structural mark.
4. **M4, finale and variety.**
   - Boss: rooftop sniper, plus the hard variant on wave 5.
   - Variety: tick drones, skywalks, Scrap cache and Strike beacon pods.
   - Finale: vault demolition and the extraction pad.
   - Also: victory after level 5, the per-wave chart, two local input sources and a snapshot draft, the audio pass.

## Risks

- **A new rules core.** Determinism needs one seeded RNG, a fixed tick and no engine calls in `Hardlight/Sim`. The replay test guards it from M1.
- **Pathing on a 192 x 192 x 96 grid.** Raid Lab's per-cell walk test is too slow per tick. The sim bakes a standable-node layer once (2 m nodes with heights), runs flow fields over it, and rebakes only the area of a broken chunk. Budget: bake under 300 ms at load, rebake under 5 ms.
- **Chunk look.** 8 m chunks may break in visibly square bites. The view hides the cut with ink shards and an inked edge on the break.
- **Mech speed and district size at 10 m.** Game-feel judges both in M1 build mode.
- **Names.** Riot drone, police walker, rooftop sniper and tick drones are the voxel boards' recasts and are not canon. Blackout is also the name of a voxel-game sector condition; they are separate games, but the shared word may confuse. Narrative-consistency checks both; kr0 names them.
