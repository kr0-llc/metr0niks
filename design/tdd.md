# Metr0niks TDD

Updated Nov 6, 2026 · @kr0 · The previous TDD (the voxel browser build) is kept in [legacy/voxel-tdd.md](legacy/voxel-tdd.md)

This is the general technical design of Metr0niks: the engineering rules every prototype follows. It is not tied to one build, the same way [the GDD](gdd.md) is not. What is specific to a build (engine version, assemblies, netcode, save format, rendering, tests, performance) is in that prototype's own TDD in [prototypes/](prototypes/README.md). The reasons behind each choice are in the [TDD decision history](../decisions/tdd-decisions.md).

## Goals and constraints

- **Team:** one developer, with AI agents writing code and docs on trunk (CLAUDE.md). Fake the expensive parts and make everything data-driven.
- **Platform:** PC, keyboard and mouse.
- **Performance target:** 60 fps at 1080p on a mid-range PC in the heaviest fight a build supports (TDD-D19).
- **Determinism:** the same seed, tuning and inputs give the same raid, in tests, in sweeps and on every client.
- **Looks never touch rules:** the rules do not depend on how the game is drawn, so a build can change its look without changing a rule (GDD-D46, TDD-D16).

## Architecture

- **Rules and views are separate** (TDD-D16). Rules live in engine-free code. A view draws sim state, plays sounds and effects from sim events, and sends input. It adds no rules. Presentation effects (hit-stop, stamps, camera punch, text) never pause or change the sim.
- **One rules core shared by every prototype** (TDD-D26). One engine-free assembly holds the rules the GDD defines once: the determinism kit (RNG, fixed tick, input tape, state hasher) and the rules that need no world geometry (timing ring, ATB, heat, combo, scrap payout, wave table, pods, levels, parts, loadout, campaign, save, seed codes).
- **Each prototype keeps its own sim** for its world, tick order and experiments. It references the core and never another prototype.
- **Raid kinds plug into one raid type** (TDD-D37). A kind is a spec plus an objective module (a partial-class file with one update entry called by kind), not a second raid class; combat, pods, revive and co-op lockstep stay shared, the old kind hashes byte for byte as before, and a kind's state is hashed only when that kind runs.
- **Districts are data plus a generator** (TDD-D38). A district profile holds size, heights, street widths, zones and mission counts; a district with a different shape gets its own generator, so no district's hash moves when another changes. A new district sets a nav and performance budget measured before content work.
- **Mission sites draw after the layout, on their own RNG stream, in a fixed order** (TDD-D39), so a mission change never moves a building, and a layout change is caught by placement checks that redraw a bounded number of times before a fixed fallback.
- **A prototype differs through a rules profile**: values first, a feature flag second. No framework, no interface hierarchy, no copy-paste fork.
- **Layering is enforced by a test**: the dependency direction (core, then sim, then views) is checked on every `npm test`.

## Simulation

- **Fixed step:** 1/60 s ticks, never the frame clock. The sim has no clock, no engine types and no I/O.
- **Randomness:** one seeded stream per raid, owned by the sim. Random draws in a view (particles, pitch variation) never feed back into rules. The climb plan has its own stream.
- **Input:** one record per pilot per tick, so a raid can be replayed from its inputs and played over a network.
- **Events:** everything a view needs that is not state is an event. Event ids are append-only so nothing downstream renumbers.
- **State hash:** covers every field a rule reads and lists the view-only fields it leaves out. It is a same-build guarantee, not a format: one build id gives one hash on every supported platform (TDD-D36).
- **Platform-proof math** (TDD-D36): rules use only IEEE float `+ - * /`, compares, `Sqrt` and `Floor`; trig goes through the shared core's `DetMath`, never the runtime's math library, and an unbounded float-to-int cast goes through `DetMath.ToInt`. A test bans the rest in rules code. Each machine hashes a fixed math sweep (`DetMath.Fingerprint`), logs it at startup and sends it when it joins; co-op refuses a machine whose fingerprint differs. The fingerprint sees a fused multiply-add and flush-to-zero, not a runtime that keeps floats wider than single precision. 32-bit x86 (x87) is not a supported platform.
- **Golden hashes** guard every rule move. A change that moves a hash re-records it in its own commit with the reason in a comment.

## Data and tuning

- **One tuning table per prototype.** Every number a rule uses is a key in it, overridable per raid, and the overrides are hashed. The GDD's numbers are starting values for the sweep ([tuning history](../tuning-runs/README.md)).
- **Scale lives in the prototype.** The GDD is in design units; a prototype scales lengths and speeds in its tuning table and sets durations so each pair still lands.
- **Mission numbers have one home** (TDD-D41). Every number a raid kind, garrison, hazard or district rule uses is a named field of one data class, never a literal in logic. A raid holds one instance; it is hashed only when it differs from the defaults, so the goldens stay, and a changed one is sent with the raid setup so a mismatch refuses the join. No number lives in two homes.
- **Sweeps and personas** play whole raids headless and write metrics records (TDD-D29), so balance is argued with numbers.

## Saves and versions

- **Saves are versioned data** with `Validate` and `Migrate`, written at once on every extract, death, purchase, repair and upgrade. A save that fails validation is refused.
- **Prototype players always play the latest build**, so a migration is optional unless kr0 says otherwise (GDD-D79).
- **Campaign progress through ops lives in the one campaign save** (TDD-D40): a version bump with a migration that does not send an old pilot back through finished content, a `Validate` check per field, and the op table kept as code data, never saved. Op progress is carried by the resume code only; it is not written to disk (TDD-D40, kr0 2026-11-18).
- **Codes** (a campaign code, a seed code) are text forms of the same data and round-trip in tests.

## Co-op

- **Client-hosted rooms** (TDD-D22 to D24, D30). Each pilot owns their input; every client runs the same sim. Transport, protocol version and what is sent are in the prototype TDD.
- **A protocol version** is bumped on any message change, and a co-op change ships with a test that two clients agree on the state hash.

## Testing

- **Every rule has a test that fails when the rule is wrong**, one rule per test. Sim and effect caps are tested in EditMode; PlayMode is for input timing and scene wiring.
- **The gate:** `npm test` must pass before a push (pre-push hook). It checks layering, specialist report schemas, the RAG eval, lore and art specs, and the crew wiring. It does not compile C#.
- **Unity runs** (recompile, EditMode, PlayMode, Play checks) need kr0's Windows machine and are driven through the Unity CLI (`.claude/skills/metr0niks-unity/SKILL.md`). Nobody claims a Unity result they did not see; what could not be run is listed with the commit.
- **Reviews:** a cold review by a separate agent reads each change for compile and rule errors before or just after a push; specialists audit rules, economy and feel and write reports checked by schema.

## Tooling and documents

| Need | Where |
| --- | --- |
| Rules | [GDD](gdd.md), general |
| Build specifics (look, scale, controls, dev tools, status) | `design/prototypes/<name>.md` |
| Technical design of a build | `design/prototypes/<name>-tdd.md` |
| Map and camera best practice (reference, not rules) | `research/2026-11-21-mech-map-camera-guide.md` |
| Retrieval over all of it | `npm run lore:ask`, `art:find`, `rag:context` (kinds `rule` and `prototype`) |
| Agents | `.claude/agents/`, run by `.claude/skills/metr0niks-crew/SKILL.md` |
| Web server, tunnel, auto deploy and feedback push on kr0-linux: what runs, how to start, stop and check it | [tools/web/README.md](../tools/web/README.md), section Services on kr0-linux |

## Prototype TDDs

| Prototype | TDD |
| --- | --- |
| Hardlight | [prototypes/hardlight-tdd.md](prototypes/hardlight-tdd.md) |
| Voxel2 | [prototypes/voxel2-tdd.md](prototypes/voxel2-tdd.md) |
| Metro Lab | [prototypes/metrolab-tdd.md](prototypes/metrolab-tdd.md) |
| Voxel excursion (legacy, browser) | [legacy/voxel-tdd.md](legacy/voxel-tdd.md) |

New prototype: add a spec and a TDD, a row in the prototypes README, and rows in `INDEX.md`.

## Technical risks (every build)

| Risk | What could go wrong | How it is held |
| --- | --- | --- |
| Determinism drift | New random draws, entities or float order change a run | State hash and golden hash tests on every rule move |
| Rules leaking into views | A view starts to decide something | Layering check; views read state and events only |
| Collapse performance | A big collapse drops the frame rate | Measure a large collapse in the heaviest fight; chunk and support graph, not per-block physics |
| Co-op sync | Clients drift | Same sim everywhere, input-only messages, a hash check between clients |
| AI on changing terrain | Enemies stick behind rubble | Refresh flow fields after a collapse and time it |
| Prototype drift | A second build reimplements rules and diverges | One shared core (TDD-D26) |
| Untested Unity code | Code lands that was never compiled | A cold review, the Unity run before kr0 plays, and an honest commit message |
