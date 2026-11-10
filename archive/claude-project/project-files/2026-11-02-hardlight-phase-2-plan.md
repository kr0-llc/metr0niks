# Hardlight phase 2: plan

2026-11-02 · architect · status **Proposed** (rule changes wait for kr0's yes, section G). Sources: `design/gdd.md` (the rules), the shared core ([plan](2026-11-02-shared-rules-core.md)), the [M3 play test and look passes](../feedback/synthetic/2026-11-02-hardlight-m3-playtest.md), the [Netsight concept](../design/concepts/hardlight-netsight.md), [ink meshes](../art/hardlight/meshes/README.md).

**kr0's direction (2026-11-02):** separate the voxel game entirely and optimise for Hardlight; multiplayer stays; make the game look better; QA play-tester review; no WebGL guest; music and sound in a separate thread; a movement and combat lab in a separate thread; fix Netsight design and UI; audit the GDD and build the gaps; good items; the level feels claustrophobic (keep the map, maybe a smaller mech); style review, 3D models if needed, more of the Ink look; better animation. **Not in scope:** the procedural metropolis (Metro Lab stays paused), new maps, the WebGL guest.

**Order (S under half a day, M a day or two, L three or more):**
P0 legacy split (B, M) -> P1 tune as data (S) -> P2 claustrophobia (C, S) -> P3 items pack A (A2, L) -> P4 Netsight redesign (A3, L) -> P5 style review, models, animation (D, L, runs beside P3/P4 in views only) -> P6 enemies pack (A1 item 3, M) -> P7 QA pass (E, M) after each of P3, P4, P6. Threads F1 and F2 run beside everything from day one.

## A. GDD gap audit

### A0. Status of every GDD system in Hardlight

Found by reading `Hardlight/Sim`, `Core/` and the GDD; "built" means a rule and a test exist.

| GDD system | Hardlight status | Note |
| --- | --- | --- |
| Timing ring, ATB, heat, lockout, dash, Perfect/Good/Miss | Built | Core `Grade`, `TimingRing`, `Atb`, `Heat` |
| Combo and stagger (D35) | Built | Core `Combo`; stagger in `RaidCombat` |
| Waves 1 to 5, levels 1 to 5, Overtime, Extract prompt, scrap economy (half normal kills, D61) | Built | Core `WaveTable`, `LevelScale`, `ScrapPayout` |
| Pods: Field repair, Overclock | Partial (2 of 4) | Scrap cache and Strike beacon missing |
| Contracts | Partial (3 of 10) | BringItDown, FullCombo, WreckingCrew |
| Sector conditions | Partial (3 of 9) | Reinforced, HeatWave, ScrapStorm; plus 3 "twists" (Hardlight's own) |
| Garage, buy, swap, weapon upgrades Mk I-III, wear and repair | Built in Core and garage UI | Upgrade and wear UI exists; no item set worth upgrading (A2) |
| Parts list (27 parts) | Partial: 14 of 27 | Missing 13, the build-defining ones; blueprints by level (D42) missing too (A2) |
| Call-in supplies (D54) | Missing | Netsight Supply drop would cover it (A3) |
| Seed and typed seed, save, campaign, death reset (D59), records | Built | Records shown in garage |
| Co-op: 2 mechs, host campaign (built); partner revive, leaving a room (D24) | Built; revive missing, leave partial | Revive is S on shared scrap |
| Enemies: roster of 7 plus Elite | Partial: riot drone, police walker, Elite (3 of 8) | Sniper, tick drone, Bulwark, Wrecker missing |
| Bosses (4) incl. the Warden | Missing; the boss slot holds an Elite walker | Largest gap in the loop |
| Destruction (chunks, supports, collapse) built; hazard props (tower, stacks, crane, slag) | Props missing | Pillars/spans only. Add 2: A1 item 7 |
| Zones, shutters, 5 districts | Deliberately out of scope | One district; kr0 keeps the map |
| Netsight (not in the GDD yet) | Partial: 2 powers, hold-Tab overlay | Redesign A3 |
| Audio: 9 cues, ~55 effects, 10 voice lines | Partial (procedural `HlSynth`) | Thread F1 |

### A1. Gaps worth building, ranked

1. **Items** (kr0's first ask) - 13 missing parts, no weapon variety beyond minigun/shotgun and pile/buster. A2 below. L.
2. **Netsight redesign** - the playtest's biggest design finding. A3. L.
3. **Bosses and the enemy roster** - a raid with only drones and walkers has no peak. Order: Rooftop sniper (uses roofs, forces vertical aim), tick drone pack (swarm; makes Arc caster and mortar matter), Bulwark (shield; makes Perfect and flank matter), then a Juggernaut-style boss for wave 3 and the Warden for level 5 later. M each; sniper first. A3.
4. **Pods: Scrap cache and Strike beacon**, then **call-ins** - they give scrap a sink and the race for pods a stake. S, S.
5. **Kill credit (D48, no window in Sim today), multi-kill callouts, "CRUSHED xN"** - the city-is-a-weapon pillar needs a payoff you can see. S.
6. **Revive** - co-op needs a reason to keep the partner alive. S.
7. **Hazard props**: a water tower (four legs over the plaza) and a container stack, placed by dressing rules in the existing map. M. Later.
8. **Contracts 4 to 10 and conditions 4 to 9**: cheap rows in Core `Levels`, but each needs a test. S per three. Later.

Deliberately not built: zones and shutters, Blackout-as-sector-condition (name taken by the power), settings and remap.

### A2. Items: what makes an item good, and the set

**A good item (checklist, every part must pass all six):**
1. **One verb.** It changes what the player does, in one line ("holds the trigger and chews pillars"), not a stat bump (GDD pillar: "upgrades sharpen, never add raw stats").
2. **A cost** in power, armor, speed, weight or heat (pillar: every part is a tradeoff).
3. **Visible on the mech**: a silhouette change on the part's mesh and a colour/VFX signature (rail = long barrel and cyan streak; mortar = twin pods on the shoulder). Each new part ships with a mesh or a kitbash and a fire effect, or it does not ship.
4. **A tag** from five synergy lanes, three or more parts each: **Heat** (Redline, Cryo, Mk2, Overdrive), **Timing** (Pile, winch, hammer, Mk2 ATB), **City** (plasma, mortar, Breach, winch), **Swarm** (Arc, mortar, flash-vent, shotgun), **Netsight** (Uplink antenna, Blackout, Mark).
5. **Rarity pacing**: common 15 to 30 (try-me), rare 25 to 90 (a choice), epic 95 to 140 (a build). Level 1 offers 2 rares affordable after the first extract (bank ~90 at half scrap; check with the sweep), epics by level 3.
6. **A source**: the shop (all), blueprints by first extract of level 2 to 5 (D42), and one **salvage crate** per raid carried by the Elite (new, G).

**Pack A (build first, 7 parts, all in GDD Parts list, each a Core `PartDef` plus a sim hook):**

| Part (GDD) | Slot, rarity | Verb | Cost | Lane |
| --- | --- | --- | --- | --- |
| Rail rifle | ArmR epic 110 | One slug every 1.1 s through every enemy in line and pillar chunks | weight +22, heat +15, slow | Timing/Swarm |
| Plasma cutter | ArmR rare 45 | Short-range torch with 4x structure damage: you cut pillars in 2 s | 5 m range, heat +20 | City |
| Siege mortar | Shoulder epic 100 | Q: two shells on the cursor, 7 s cooldown | weight +24, speed -4 | City/Swarm |
| Cryo flash-vent | Shoulder rare 40 | Q: dump heat even in lockout, slow enemies in 4 m | no passive weapon | Heat/Swarm |
| Nanite repair core | Core epic 95 | After 3 s unhit, repair 2 armor/s | weight +10, heat +8 | Heat |
| Reactor Mk2 | Reactor rare 60 | More power and ATB fill | runs hot | Heat/Timing |
| Industrial mag-winch | ArmL rare 55 | ATB cable reels a drone in, Perfect tears a pillar's base | 8 m range | Timing/City |

**Pack B (after the roster has 3 enemy types; blueprints by level):** Redline vent (L3), Seismic hammer (L3), Arc caster (L2), Breach charges (L4), Overdrive core (L5), Grav-skids (L5). One new part is not in the GDD and needs kr0's yes (G): **Uplink antenna** (Shoulder, rare 55): Bandwidth gain +50% and Netsight powers cost 20% less, but no active; it competes with the mortar for the slot, so Netsight is a build, not a free layer.

**Claims / tests / risks.** Files: `Core/Campaign/Parts.cs`, `Hardlight/Sim/{RaidCombat,RaidWorld,Raid,PilotInput,HlTune}.cs` (implementer), item meshes and fire VFX in views (juicer, D). Tests: per part, one EditMode rule (rail pierces N, plasma voxel x4, mortar splash radius and cooldown, vent clears lockout, Nanite 2/s after 3 s, mag-winch pull distance, mk2 ATB time); a golden hash per loadout; a "no dominant build" sweep (E, Optimizer) before Pack B. Risk: balance (run the exploit-hunter on the plan first: scrap vs price, rail vs walkers, Redline self-damage); the rail is a hitscan that also carves, check the structure-damage cap; each part is a view task as well (art budget, D).

### A3. Netsight redesign

**What is wrong now (playtest + concept):** Bandwidth is 100 by wave 5 with 70 unspent, so powers are never a choice and gains are invisible (no pulse); Blackout leaves no sign in the street for its 10 s; the Mark's payoff is unframed; the hint bar overlaps the Heavy Ready bar; power cards read grey even when affordable; markers are large flat discs where the boards use small icons and there is no paper-map frame; only 2 powers; the overlay is a separate place you visit, not part of the HUD.

**Design (keeps solo = brace with no slowdown, and the name Blackout, D67):**
- **Cast in two inputs.** Hold Tab (brace, map opens in 0.25 s), then press 1, 2 or 3: the power casts **at the cursor**, the overlay stays up 0.4 s to show the result, then closes on release. One-handed alternative: tap a power key with no Tab (brace + armed), then left-click to cast. No drag, no confirm dialog.
- **A hand of three.** The garage gets a "Netsight deck" row: pick 3 of 5 powers (Blackout 40, Structural mark 30, **Ping** 20: outline enemies through walls 8 s and show sniper perches, **Decoy** 25: a fake mech icon that drones walk toward, **Supply** 50: a pod lands at the cursor with the pod race). Choosing the hand is the build.
- **Bandwidth is a decision (reworks D63).** Fill: Perfect +10, walker kill +5, drone kill +2, chunk break +2, no passive. Target total over 5 waves 130 to 190 (today ~330 at 4/10/3), so 3 to 4 casts a raid, and the bar is full only if you hoard. Overflow is wasted. Co-op shares one meter and shows who cast last. Uplink antenna (A2) is the dial to buy more.
- **Readability.** Small pictogram markers (drone, walker, sniper with a facing cone), pillar labels with load percent, and a **preview at the cursor**: Blackout shows its disc and how many enemies are inside; Mark shades the footprint of the span it would drop and counts enemies under it. A paper-map frame with a legend; the hint bar moves to the bottom centre beside the hand.
- **HUD integration.** The hand sits bottom centre as three cards with key labels, a cost, a ready glow when affordable and a pulse on every Bandwidth gain (the playtest asks for both); street cues for every live power (ground ring and static dome for Blackout with a countdown at its edge, a pulsing crack on a marked pillar, a "FALLS" shout when it lands); a short cast sting and a camera nudge when leaving the map.
- **Co-op:** a braced mech takes half damage (D67); show a shield dome on the braced mech so the partner knows to cover.

**Claims / tests.** Sim: `Bandwidth.cs`, `PilotInput.cs`, `Raid.cs`, `RaidCombat.cs` plus new powers (implementer); `NetsightView.cs`, `HlHud.cs`, `Ui/*`, `Feel/HlPowerFx.cs`, `HlBlackoutFx.cs`, `Shaders/HlNetsight*` (juicer). Tests: fill table per source; cost per power; cast at cursor needs Tab or armed; Ping reveals; Decoy changes drone target; Supply drops a pod; bandwidth-earned range in an autopilot raid; hash includes the hand. Risks: the solo player is braced and cannot fight while casting, so keep every power instant (0.4 s); Decoy and Ping need drone sight rules in `RaidEnemies` (check determinism); Bandwidth rework changes D63, so kr0 must say yes first.

Roster order (A1 item 3, M each): sniper (roof perches; tell 0.6 s; Mark and Ping counter it), tick drone pack (18 hp, 1.5 m blast), Bulwark (60 degree shield; a front Perfect breaks it), then a wave-3 Juggernaut. Names per D65/D66. Tests: one rule per enemy, a wave-table sweep, exploit-hunter on pods and perches.

## B. Legacy split

**Goal:** the voxel game and its labs stop compiling, running tests and shipping by default, and stay runnable on demand. Nothing is deleted without kr0.

**What Hardlight still needs from older folders (found by reading the asmdefs and `using` lines):**

| Dependency | Used for | Absorb into |
| --- | --- | --- |
| `CityLab/Gen` (`Rng`, `VoxelGrid`, `GreedyMesher`, `Palette`, `CityGen`) via `Hardlight.Sim` | district voxel grid and meshing | `Hardlight/Gen/` (asmdef `Hardlight.Gen`, no engine refs, namespace `Hardlight.Gen`) |
| `RaidLab/Gen` (`RaidGen`, `Ink` palette and helpers) via `Hardlight.Sim` and 82+ uses in `ActorViews` | the district generator and the Ink colour/shape kit | the same `Hardlight.Gen` (generator) and `Hardlight/Ink/` (`Ink.cs`, runtime shape helpers) |
| `InkPoc/InkRender` (`InkLook`, `InkVolumeFactory`, `InkOutlinePass`, `InkNoise.hlsl`) | URP ink feature | `Hardlight/Ink/Render/` (asmdef `Hardlight.Ink`); Hardlight already has its own `HlInk*` shaders on top |
| `InkPoc/Runtime` (`InkUiArt`, fonts in `InkPoc/Resources`) | UI paper art, Bangers and Patrick Hand fonts | `Hardlight/Ink/`, `Hardlight/Resources/Fonts/` |
| `InkPoc/Resources/breaker.glb` | the old Breaker | nothing; Hardlight uses its own Tripo `breaker-*.glb`. Retire. |

**Method (one commit per step, `git mv` so GUIDs and scenes survive):**
1. Add `Hardlight.Gen` and `Hardlight.Ink` as **copies**, switch Hardlight's asmdef references, and keep the same golden hashes: `HardlightGoldenHashTests` and the district hash must not move (S). The originals stay frozen until step 3.
2. `git mv` `Metr0niks`, `ArtBoards`, `NetPoc`, `MetroLab`, `CityLab`, `RaidLab`, `InkPoc`, `_Archive` and their scenes (`Prototype`, `HelloMetr0niks`, `SampleScene`, `InkPoc`, `MetroLab`, `NetPoc`, `ArtBoards`, `InitTest*`) under `unity/Assets/Legacy/`. Give every Legacy asmdef `"defineConstraints": ["METR0NIKS_LEGACY"]`. With the symbol unset (the default) none of it compiles, so it adds no domain-reload time, no tests to the default run and no code to a build. `tools/legacy.mjs on|off` sets the symbol (Player Settings define), and `npm run test:legacy` turns it on, runs the voxel, Metro Lab and Net PoC EditMode suites and turns it off. Core stays at the top level; `Metr0niks.Core` is shared by name for now (rename to `Hardlight.Core` only with kr0's yes; it is churn).
3. Retire the originals of the copied Gen/Ink code: Legacy then references `Hardlight.Gen` for its Gen needs (Metro Lab's goldens must not move) or keeps frozen copies if they differ.
4. Rewrite `tests/core/layering-check.mjs` paths (it hardcodes `Metr0niks/Sim/...`) and the `npm test` list; add a check that no non-Legacy asmdef references a Legacy one.
5. `EditorBuildSettings`: only `HardlightRaid` (and `HardlightLab` later). The voxel WebGL guest is **frozen, not deleted**: its code moves under Legacy; no web builds or guest tests run (kr0: "we don't need the webgl guest").

**Delete only with kr0's yes (list for the open questions):** `_Archive/`, `InitTestScene*`, `Readme.asset` and `TutorialInfo/`, `Proof/`, the old `Prototype`/`HelloMetr0niks`/`SampleScene` scenes, `NetPoc` (Hardlight.Net replaced it), `InkPoc/Resources/breaker.glb`, root `art/hardlight/_*.png` scratch captures that are uncommitted.

**Hardlight-first optimisation (measure first, then cut; M):**
- **Build size 559 MB -> target under 250 MB, stretch 150.** Step one is the `BuildReport` (top 30 assets, per-category sizes). Suspects, in the order I would check: Netcode/Unity Services/test-framework packages and their DLLs, URP shader variants, the 25 MB of Tripo GLBs with 4096 px textures (cut to 2048 at import, not at runtime; KTX/crunch), `Resources/` folders (everything in them ships), and Mono vs IL2CPP stripping (Managed Stripping High with `link.xml` for Netcode).
- **Shader variants.** An `IPreprocessShaders` that strips every URP variant Hardlight never uses (one pipeline asset, one quality level, no lightmaps, no APV, a single shadow-cascade setting), plus a shader-variant collection warm-up asset. Target: variant count down by 60% and no first-use hitch.
- **Resources.** Move the `Hardlight/Shaders/Resources` shaders and `Meshes` behind the existing `HlShaderRefs` asset and a `HlMeshRefs` asset (direct references, not `Resources.Load`); then nothing in `Resources/` ships by accident.
- **asmdef graph.** Hardlight.Runtime references Hardlight.Net which references Unity Services and Netcode; split `Hardlight.Net.Transport` (NGO, Services) from the pure protocol so the Sim, the lab and the QA runner never load Netcode; EditMode test asmdefs stay editor-only; move the `RaidGen` generator out of the hot compile path (it changes rarely).
- **Startup.** Log a `Startup` stopwatch (splash to interactive title). Target: title interactive in under 4 s on kr0's PC; the district generate-and-mesh runs behind the title (jobs or a coroutine over frames), the garage stage builds on first open, not at boot.
Tests: a `build-size` budget file read by the verifier (fail over +10%); a variant-count check; the title-time stopwatch printed in the verifier note.

## C. Claustrophobia (keep the map)

The mech is 8 m tall on streets generated for a 6 to 8 m mech with 12 m street chunks; the camera sits 21 m back, 9.5 m up with a 58 degree lens, so walls fill the frame and the camera spring pulls in under the deck (`ChaseCamera` pulls to 17 m and 7.5 m "low"). Options, all keeping geometry:

| Option | Change | Effect | Cost |
| --- | --- | --- | --- |
| 1. Smaller mech | `MechScale` 0.8 -> 0.65 (6.5 m) | Street looks 20% wider relative to the mech; radius 1.92 -> 1.56 m; also fits narrower gaps | `MechScale` is a `const` baked into hit boxes and reach; becomes data (P1); tuning (pile reach, orb hit box) follows the knob |
| 2. Camera | Distance 21 -> 24, Height 9.5 -> 11, Fov 58 -> 52 | Wider view without a fish-eye; fewer pull-ins | Mech reads smaller; less cinematic |
| 3. Enemies | cap 5 alive at once; spawn at 60 to 100 m (already) | Less crowding | Less pressure; no change to the feel of the walls |
| 4. Dressing | keep-out lane: no prop within 4 m of the nav centreline, signs and cables above 14 m, fewer awnings at street level | Walls feel farther without changing a voxel | Less street clutter (the look passes added it); keep it on facades |
| 5. Fog and haze | start fog at 120 m (already) | Adds depth in the distance, does nothing for closeness | none |

**Recommendation: 1 + 2 + 4 together; leave 3 and 5.** `MechScale` 0.65 (6.5 m), camera Distance 24, Height 11, Fov 52, MinDistance 12, and a 4 m dressing keep-out. kr0 asked about 6 to 7 m: 0.65 sits in the middle; the lab (F2) exposes the knob so kr0 can try 0.6, 0.65 and 0.7 live and pick.
**Test (EditMode, no GPU):** (a) a clearance ratio: for the seed-4 district, median nav lateral clearance divided by the mech diameter on the street band must be at least 1.25 times today's value (the test records today's number first); (b) a camera test: along the autopilot's walk of a raid, the share of ticks where the camera spring pulls in below 80% of Distance is at most 10%; (c) the dressing keep-out: no prop bounds intersect the nav centreline corridor. Plus a capture before/after in the verifier note. Risk: the pile reach, Perfect knockback and `StepUp` scale with the mech and feel different; the hash changes once, so the golden hashes are re-recorded in the same commit.

## D. Style and animation

**D1. Style review (read-only; art-director + game-feel, S).** Brief: compare `art/hardlight/*.png` captures with `art/boards-hardlight/ink-*.jpg` using the look-4 measurement script (check it into `tools/look/measure.py`; it was in the scratch dir). Output: `art/hardlight/style-review/<date>.md` with a ranked gap list, each gap with a board crop next to a game crop and the metric (luma percentiles, saturation, ink share); game-feel adds a `block/warn/pass` on readability (can you read enemy, pod and pillar at game distance). Run once now and again after P5.

**D2. Models to generate with Scenario (Gemini 3.1 reference at 13 CU, then Tripo P2 at 240 CU, ~253 each; last round spent 1,570 CU on 6).**

| Tranche | Meshes | Runs | CU |
| --- | --- | --- | --- |
| A, articulation (needed for the animation work) | Breaker upper leg and lower leg and foot (mirror for the other side), minigun barrel cluster, walker body without legs, walker upper and lower leg, drone body, drone rotor | 8 | ~2,020 |
| B, item parts (A2 says visible or it does not ship) | rail arm, plasma cutter arm, mortar pods, flash-vent, mag-winch arm, Nanite core torso plate, Reactor Mk2 pack | 7 | ~1,770 |
| C, roster and props | rooftop sniper, tick drone, Bulwark, skybridge, rubble pile (2 variants) | 6 | ~1,520 |
Total ~5,300 CU. **Ask kr0 for tranche A and B now (~3,800 CU), C after the sniper is built.** Each spec goes to `art/specs/` first; drafts are never canon (CLAUDE.md). Fallback if a Tripo run fails twice: kitbash from primitives (as `ActorViews` does) and ship; art never blocks a logic slice.

**D3. Animation (juicer, views only, M-L).** Each item has a test in `Hardlight/Runtime/Feel/Tests` or a PlayMode check, and a state in the lab's scrubber (F2):
- **Walk cycle:** a stride phase driven by ground speed (not by time), foot planting with two-bone IK for the split leg (knee folds), hip bob, torso counter-twist; legs slide less than 0.1 m per stride (test).
- **Weapons:** barrel spin that spools up with fire rate and heat; per-weapon recoil curves (minigun shudder, shotgun kick, pile lunge and retract, buster recoil back); muzzle and mortar-pod open/close.
- **Jet and dash:** thruster plumes on Space and Shift (pink/cyan per the style guide), a landing squash, dash smear frames.
- **Hit reactions:** a directional flinch from the damage vector (the sim event has it), staggered pose, heavy knock-back lean; a death break-up with parts flying off.
- **Enemy locomotion:** the walker gets a diagonal-pair gait with leg lift and a shoulder dip on Tell; the drone rotors spin, it banks into its velocity and bobs; spawn drop-in with anticipation.
- **Test:** gait phase advances in proportion to speed; foot plant error under a threshold; rotor angular speed above zero while alive; recoil returns to rest within 0.4 s.

**D4. Ink-look items left (juicer, views and shaders, S each; measured with D1's script against the look-4 numbers).**
- Glass skybridge between two roofs (2 per district; `HlDressing`, `DistrictView`); rubble piles, also at breach sites from the sim's `Rubble` chunk, and lane marks (`HlDressing`, `BoardPalette`).
- Garage flatness (`GarageStage`): p25 luma 31 +-5 (today 40), ink share 11 (today 19), a rim light on the mech.
- Dry-brush wash (`HlInkLit.shader`, `HlInk.hlsl`): edge-weighted bristle streaks instead of soft noise.
- Kanji and graffiti decals on facades, light pools under signs (`HlDressing`, `HlNeonHalo.shader`); pink share 12% vs the board's 7%.
- Cleaner pen lines on the Tripo meshes: a normal-edge threshold per material (`HlInkOutline.shader`).

## E. QA play-tester agents

**What it is.** A QA pass is four persona agents (general-purpose subagents with a brief) that each play Hardlight through a **persona input policy**, collect numbers from a headless runner, then write one report each in the existing specialist format.
- **Runner (implementer, M):** `Hardlight/Sim/Qa/` (engine-free `PersonaPolicy : IPilot`, built on `HlAutopilot`/`ScriptedInput`) and a menu/CLI entry `Hardlight > QA > Run` (`unity command eval`) that plays N raids per persona on seeds 4 to 8 and levels 1 to 3 and writes `feedback/synthetic/qa/<request_id>/<persona>.metrics.json`; captures for the Feel critic go in the same folder. No rule changes, no new engine code in Sim.
- **Report:** `feedback/synthetic/qa/<request_id>/<persona>.{json,md}`, same fields and caps as `tools/schemas/specialist-report.schema.json` (finding, severity, path/line/quote evidence, plus a `metric` and `seed` field); `agent` enum gains `qa-rookie`, `qa-optimizer`, `qa-coop`, `qa-feel`; `tests/crew/report-check.mjs` includes them. The orchestrator writes the brief (YAML as in `tools/schemas/README.md`); a persona may not change any file outside its folder.

| Persona | Plays like | Measures | Fails the pass when |
| --- | --- | --- | --- |
| **Rookie** | Never reads the HUD: stands still 10 s, ignores the ring and pods, taps Tab at random | time to first damage, first kill, first Perfect; deaths by wave; how often the Extract prompt is missed; UI text seen vs actions taken | more than 40% die before wave 2 at level 1, or no Perfect by 3 minutes |
| **Optimizer** | Perfect play, tries every loadout in A2 on seeds 4 to 8 | clear time, armor lost, scrap per minute, Bandwidth earned/spent, builds that win more than 70% (dominant) | a dominant build; scrap beats price curve by 2x; a power cast every wave |
| **Co-op partner** | Two policies on one raid: one braces in Netsight, one holds the street; also a drop-out mid raid | deaths while braced, Bandwidth contention, scrap split, revive use, golden-hash match between host and replay | any desync; a braced player dies more than 1 in 3 casts |
| **Feel critic** | Scripted heavy shots at every grade, dashes, jets, hits, power casts, with a capture per event | frames from input to first visible response, hit-stop ms, shake amplitude, cue-to-sound latency, animation pose vs event | any response over 3 frames, a missing cue, or an animation pop |

**Where and when.** Reports to `feedback/synthetic/qa/`; the verifier runs a pass after P3, P4 and P6 (kr0's rule: minimal runs mid-way, a full pass at milestones) and copies blockers to `BOARD.md`. Findings that change a rule go to the architect, not the persona.
**Tests:** the runner is deterministic (same seed and persona = same metrics hash); persona policies are covered by two EditMode tests each. Risk: autopilot is not a human, so Rookie and Feel results are advisory; kr0's play still decides.

## F. Separate threads (briefs; they never touch this thread's files)

**F1. Music and sounds** - claims: `unity/Assets/Hardlight/Audio/**` (new), `Hardlight/Runtime/Feel/{HlAudio,HlSynth,HlAmbience,UiSfx,FeelCues,PodWatch}.cs`, `Feel/Tests/Audio*`. Reads only: GDD Audio section, `HlEvents`, `HlTune`.
1. Ask kr0 first which direction: the GDD says synthwave; the Ink look suggests lo-fi percussive (G, Q7). Default: synthwave with ink-brush percussion.
2. Cues for the prototype: title/garage, combat loop, breather, extract sting, campaign-over sting, boss layer (later).
3. Effects: the GDD's list for what Hardlight has (weapons by kind, ring grades, dash, jet, pod, scrap, chunk, collapse creak, drone/walker tells, Netsight open/cast).
4. Options: stay procedural (`HlSynth`) or generate stems with Scenario audio; check the clips in (small), keep the build budget.
5. Mix rules from the GDD (warnings cut through, grade sounds on release, pitch variation and voice limits, partner quieter).
6. Tests: every `HlEv` has a cue; peak below 0 dBFS; voice cap; startup cost under 50 ms. Do not edit `Sim/`, `NetsightView.cs`, `Ui/`, `Dressing/`; ask this thread for a hook if one is missing.

**F2. Movement and combat lab** - claims: `unity/Assets/Hardlight/Lab/**` (new asmdef `Hardlight.Lab`, refs Sim and Runtime), `Scenes/HardlightLab.unity`, `Hardlight/Tests/Lab/**`, menu `Hardlight > Play Lab`, `feedback/human/lab/` (inbox written by the form). Needs P1 (tune as data) for live knobs.
1. A small flat arena with a street slice, ramps, a pillar row and a span so movement, dash, jet and the city can be tried.
2. Spawn panel: kind, level, Elite, count, at the cursor; kill all; god mode; freeze AI; infinite Bandwidth and ATB.
3. Live knobs: `MechScale`, speed, dash, ring windows, heat, camera numbers, damage; reset to defaults; the knob set saved to a JSON preset.
4. Animation scrubber: pick a unit, pick a state (idle, walk, fire, recoil, hit, tell, charge, jet, death), speed, pause, step frame, pivot gizmos.
5. Feedback form (F8): rate movement, combat, animation 1 to 5 plus free text, the current knob values and a timestamped screenshot, saved as markdown + JSON; agents transcribe it (CLAUDE.md).
6. Reads the sim through public API only; asks this thread for any Runtime hook. Tests: a session's hash is recorded with its knob set; the form writes a valid file.

**File ownership of this thread (phase 2):** implementer `Hardlight/{Sim,Net,Tests,Gen,Ink}`, `Core/**`, `Legacy/**`, `tests/`, `tools/legacy.mjs`, `tools/look/`; juicer `Hardlight/Runtime` (except the F1 audio files), `Shaders`, `Resources`, `Scenes/HardlightRaid.unity`; verifier `art/hardlight/`, `feedback/synthetic/qa/`; art-director `art/specs/`, `art/hardlight/style-review/`, `art/hardlight/meshes/`.

## G. Decisions (all Proposed; also added to the logs) and open questions

| Row | Decision | Changes |
| --- | --- | --- |
| GDD-D68 | Item set: Pack A (7 parts), Pack B by level, Uplink antenna, salvage crate carried by the Elite; "good item" checklist | adds a part and a source |
| GDD-D69 | Netsight: hand of three from five powers, cast at the cursor in two inputs, Bandwidth reworked | replaces D63 |
| GDD-D70 | Hardlight mech 65% of the old frame (6.5 m), camera and dressing keep-out | replaces D64's 80% |
| GDD-D71 | Enemy build order: sniper, tick drone, Bulwark, then bosses | order only |
| TDD-D27 | Legacy split under `Assets/Legacy`, `METR0NIKS_LEGACY` define; `Hardlight.Gen`/`Hardlight.Ink` copies | repo layout |
| TDD-D28 | Hardlight constants (`MechScale` etc.) become per-raid data, hashed | needed by the lab and C |
| TDD-D29 | QA persona runner and `qa-*` report agents | tooling |

**Open questions for kr0:**
1. Yes to the Legacy split (and to the delete list in B)? Rename `Metr0niks.Core` later or never?
2. Mech 6.5 m, camera 24/11/52 and the dressing keep-out: go, or try 0.6/0.7 in the lab first?
3. Rework Bandwidth (replaces D63) and the hand of three? OK to add the Uplink antenna and the Elite salvage crate?
4. Scenario budget: approve tranches A and B (~3,800 CU)?
5. First item pack: Pack A as listed, or swap anything (for example a Redline vent now)?
6. Audio direction for F1: synthwave, Ink-lo-fi, or both?
7. Rename the leftover "Brownout" wording in code and sounds to Blackout (D67)? I assume yes.
