# Convoy fun rounds (architect, 2026-11-23)

kr0 (2026-11-23): "Distill the latest into suggestions, hand off to implement and juicer, and repeat the process. Continue until the game feels fun and the experience is clear. Ask for level changes and make suggestions on art as well."

Source: the Convoy race playtest of 2026-11-22: [summary](../../feedback/synthetic/qa/2026-11-22-convoy-playtest-summary.md) (findings 1 to 18, P1 to P3, D169 order), [game-feel](../../feedback/synthetic/game-feel/2026-11-22-convoy-playtest-build.md) (block: readable 0, fair 0), [solo](../../feedback/synthetic/qa/2026-11-22-convoy-playtest-solo.md), [co-op](../../feedback/synthetic/qa/2026-11-22-convoy-playtest-coop.md), [audit](../../feedback/synthetic/qa/2026-11-22-convoy-race-anomaly-audit.md) (F1 to F16). Rules: GDD The campaign, Convoy ([GDD-D161](../../decisions/gdd-decisions.md), [GDD-D169](../../decisions/gdd-decisions.md)); spec `design/prototypes/hardlight.md` (Convoy race, Slice A); TDD `design/prototypes/hardlight-tdd.md` sections 4 (Foundry Belt technical rules), 7 (Netcode), 10 (Testing). Main 8a82ab99, protocol 42; [GDD-D171](../../decisions/gdd-decisions.md) has moved main since the playtest (duo pair seed 4 now delivers).

Each round appends a section here: what it changes, the knobs with old and new values and why, the tests, the result, and what the next round takes. The BOARD carries only the current round's short plan.

**What kr0's go covers.** Tuning the Convoy numbers (every `MissionTune` value named below) and building the accepted [GDD-D169](../../decisions/gdd-decisions.md) pieces. It does **not** cover a new rule: those go as Proposed rows with a recommendation and stay out of the build. Round 1 adds [GDD-D175](../../decisions/gdd-decisions.md) (a delivered truck is safe; not built) and [GDD-D176](../../decisions/gdd-decisions.md) (round 1's player-visible numbers, built for play, Proposed until kr0 plays them, as GDD-D171 did).

---

## Round 1: a winnable, readable Convoy, solo and duo (2026-11-23)

### Player moment

Solo: the furnace gate is a hard fight you win by pulling enemies off the truck, not a 40 s melt. You see the clamper coming (a red clamp on its back, a ring filling as it bolts) and kill it in time. Each stop clear pops "+1:45" by the clock, and the clock is visibly a race: you bank a little time in acts 1 and 2, spend it on the long last leg, and arrive at the dock with a minute or two to unload. At the fork Dao says the pickup is lit and a pink beam shows where; you choose: bail for half, or push on. Duo: the same, and a partner who quits never strands you.

### Fun criteria (game-feel grades; verifier measures)

1. **Solo winnable:** the QA ace at alert 2, seeds 4 to 8: reaches the fork in at least 3 of 5 and delivers in at least 1, no god, no dev jumps. Alert 1, seeds 4 to 6: delivers in at least 2 of 3.
2. **Duo winnable:** the scripted pair (`HardlightConvoyTests` pair bot) delivers on seeds 4 to 6 at alert 2; seeds 7 to 9 still deliver.
3. **Clock shape:** on every run that reaches the fork, the clock never sits at the cap after two stops in a row, and no clean run (no clamp left on more than 10 s) goes to overtime before the dock. Time lost to the cap is under 30 s a run.
4. **Length:** a delivered solo run takes 11 to 14 min (10 to 13 once kr0 answers `q-convoy-act3-leg`).
5. **Readable (game-feel rubric readable 2):** in captures, each of these is visible without the strip: the clamper before it bolts (prop and marker), the bolt ring, a clamp on the truck with its bar, the bail pickup (ring, beam, edge arrow with metres) from anywhere within 120 m, every add ("+1:45", "+1:15", "MAX -0:22"), the clock's meaning on the first roll, and OVERTIME. No toast or card covers the clock, the objective chip or a live stop.
6. **Clamp is a skill check:** ace kills the clamper before it bolts in at least half the clamp attempts (was 1 of 6).
7. **Game-feel verdict:** not `block`; fair and readable both at least 1.

### Sim (implementer)

Knobs. New fields are appended inside `MissionTune`'s Convoy race block (`MissionTune.cs` lines 150 to 174, this thread's block; value edits only elsewhere, no reorder; the parked hazards branch owns the rest of the file). The wire reads fields by name order, so a new field changes `WireCount`: protocol 43.

| Knob | Now | Round 1 | Who | Why |
| --- | --- | --- | --- | --- |
| `SoloTruckArmor` | 1.25 | **1.5** | solo | The truck melted in 40 s at the furnace gate; gate plan rung R2 (summary P1, GF-1) |
| `DuoTruckArmor` (new) | (1.0) | **1.15** | duo | Pair seeds 4 to 6 lost the truck at the dock on armour (GF-9); D169's shield later replaces this |
| `SoloTruckAggro` (new; `TruckAggro` 1.25 stays for duo) | 1.25 | **1.0** | solo | An enemy picks the truck only if it is no farther than the nearest mech, so a solo pilot can pull fights off the truck (P1) |
| `SoloGateRespEnd` | 0 | **1** | solo | Built and off; once a crane gate's guards are dead the gate calls no more drones (gate plan R3) |
| `ClampAheadSolo` (new; `ClampAhead` 40 stays) | 40 | **60** m | solo | 5 of 6 clampers bolted under an aimbot; 60 m gives about 8 s more to see and reach it (GF-6) |
| `ClampBoltSolo` (new; `ClampBolt` 2 stays) | 2 | **3** s | solo | A real window to kill the clamper after the bolt ring starts |
| `ClampLeashSolo` (new; `ClampLeash` 45 stays) | 45 | **70** m | solo | A clamper landing 60 m ahead must not be recalled at once by the 45 m leash |
| `RaceCap` | 240 | **300** | both | Acts 1 and 2 threw away 35 to 90 s at the cap; bank it for act 3 (H1, P2) |
| `RaceDockAddSolo` (new; dock used `RaceStopAddSolo`) | 105 | **150** | solo | A 70 s unload plus the last load and a clamp needs more than 1:45 (F4) |
| `RaceDockAdd` (new; dock used `RaceStopAdd`) | 105 | **105** | duo | Split so the solo dock can move alone; duo unchanged |
| `RaceMarkAddSolo` | 60 | **75** | solo | Act 3's 5:28 rolling floor; D169 (7) already names 1:15 as the solo fallback |
| `DockUnloadSolo` (new; `DockUnload` 90 stays) | 90 | **70** s | solo | Contested, one pilot's bar took 154 to 270 s |
| `DockContestFillSolo` (new; `DockContestFill` 0.33 stays) | 0.33 | **0.5** | solo | Contested unload runs at half speed, not a third |
| `LastLoadDropsCapSolo` (new; `LastLoadDropsCap` 4 stays) | 4 | **2** | solo | The solo dock reached 16 alive |
| `RaceStart` | 180 | **180** (kept) | both | Try 150 in round 2 once round 1 proves the armour |

Clock check (run G leg times, solo): depot 3:00, weigh-gate clear about 4:12, furnace gate clear about 4:32, rail crossing about 4:35, fork about 3:59 (no add capped); act 3: about 6:00 with clamps, markers +2:30, so the dock arrives at about 1:30, +2:30 = 4:00 for a 70 s unload (140 s contested). Duo keeps 1:45 at the dock.

Fixes (rule-conformant; none changes a rule):

- **Fork lock (audit F9, finding 15):** a lane's `forkT` drains to 0 while no living pilot is in its ring; while both lanes hold a pilot neither fills (the chip says SPLIT); no lane-A tie win. This makes the GDD's "the team picks the branch" true. New hashed bool `ForkSplit` for the view.
- **A left co-op pilot (audit F3, finding 11):** GDD Co-op: "A pilot who leaves mid-mission takes a death; if the guest leaves, the host fights on alone." Today the left mech idles and counts alive, so the bail needs it, it holds overtime, and the survivor gets duo numbers. When the host gives up on a slot (its rejoin grace is over), the host's next input frame carries a `Left` flag for that slot (both machines read it from the log); the sim downs that mech for good (no Relink, never holds, not alive for the bail, adds, marker or stop adds). `FuseFull`, the clamp's armour and the barricade keep reading `Mechs.Count` (by design, audit F7). A rejoin inside the grace changes nothing. If the input frame has no spare bit, the implementer stops and reports before touching `Net/` (hardlight-tdd section 7 then gains a line).
- **Bail ring on the truck's floor (audit F8):** `lightBail` picks `Nav.NodeAt(x, Truck.Y, z)` first, as `spawnAhead` does; the nearest node at any height only if none.
- **A Sweep lights no pickup (GDD Bail-out; spec Slice A note):** the two callers (`HlGame.cs:273`, `HlGame.Ops.cs:297`) pass `sweepShare: !Campaign.StepPaysFull()` (or the helper `OpFlow` already has). One line each.
- **`check` and `log state` know the race (audit F6):** `DevChecks.Sequence` accepts a Convoy delivery exit or bail in phase Waves; `Stall` counts truck arc, stop progress, clamp armour and bail hold as progress; `log state` adds clock, overtime, fuse, budget, clamp, clamper, bail and fork fields.

Tests (EditMode, new `Tests/HardlightConvoyFunR1Tests.cs`; plus the `Defaults_MatchThePlan` lines in the Convoy race tests):

- Defaults match this table; `WireCount` and protocol 43 pins.
- Solo truck armour x1.5 and duo x1.15 at alert 2; solo enemy hunts the mech when the truck is 1.1 times farther, duo still hunts the truck.
- `SoloGateRespEnd`: no response drone after the gate's guards die (solo), unchanged duo.
- Solo clamper lands 60 m ahead, is not recalled before it reaches the truck, bolts at 3 s not 2; duo 40 m and 2 s unchanged.
- Cap 300; solo dock add 150, duo 105; solo marker 75; an add past the cap reports its loss.
- Solo dock: 70 s unload, contested fill 0.5, at most 2 last-load drops; duo unchanged.
- Fork: 1 s on A, leave, 2 s on B locks B; both lanes held: no lock, `ForkSplit` true.
- Left pilot: the `Left` flag downs the slot; the survivor alone bails with 2 s of E; host and replay hash equal.
- Bail node: on a seed with a gantry node nearer than the street node, the ring stands on the truck's floor.
- Sweep: an op Sweep Convoy has `BailWindow` 0 through both callers (extend `HardlightConvoyBailSpecTests`).
- DevChecks: a bail and a delivery exit raise no `FAIL sequence`; 60 s of clamp shooting is not a `softlock`.
- Same seed, same hash (solo and duo).

Pins: Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut, ScriptedWave5 and TandemRevivePair must not move (no Convoy in them). Convoy goldens (FoundryConvoyPair and the Convoy pair replays) move by design of a tune change: re-record each with a cause line in the commit. If a non-Convoy pin moves: stop, report the hash and the cause, do not re-record.

Unity skills: `unity:unity-cli` (compile, EditMode). No new package.

### Views (juicer)

Only views; the sim's events and fields already carry everything (`HlEv.RaceAdd` with the lost seconds in V, `ClampTell`, `ClampOn`, `BailLit`, `BailOut`, `Overtime`, `Impounded`, `ClamperId`, `ClampBoltT`, `BailX/Y/Z`, `ForkSplit`).

1. **Bail pickup (finding 4, GF-3):** a pink Krew ring (6 m) and a tall pink beam at `BailX/Y/Z`, an edge arrow with metres when off screen, a hold ring filling over 2 s per pilot, the window's seconds on the ring. While the pickup is lit, Spooky J's "Truck is stalled" line is held (one guard in `Comms.TruckStalled`).
2. **Clamper and clamp (finding 5, GF-6):** a clamp prop (hazard-banded block, red lamp) on the clamper's back while `ClamperId` is set, a red chevron over it within 120 m and an edge arrow beyond; a bolt ring at the truck filling over the bolt time from `ClampTell` (broken on A 1); on `ClampOn` the prop sits on the truck's flank with an armour bar.
3. **Clock (finding 9, GF-5, audit F13):** "+1:45" (or the add) pops by the clock on `RaceAdd`, and "MAX -0:22" in grey when time is lost to the cap; a one-time subtitle on the first roll: "THE STATE IMPOUNDS THE TRUCK AT 0:00 · CLEAR STOPS FOR TIME"; STANDBY before the depot and DELIVERED after, instead of a frozen number; a pulse at 0:30.
4. **Truck ring (co-op M5):** draw the 12 m stay-near ring round the truck while no pilot is in it; the chip reads "GET BACK TO THE TRUCK · 34 M".
5. **Fork split:** the chip reads "SPLIT · STAND ON ONE LANE" while `ForkSplit`.
6. **Lobby (finding 13):** a line under ALERT from the room's op: "OP 2 · FOUNDRY BELT · CONVOY", for host and guest.
7. **Cards hold (finding 14):** first-sight ("NEW MONSTER") cards and CONTRACT toasts wait while a stop is being worked or a clamper or clamp is live, then show.
8. **Krew race radio (D169 (6), game-feel's first pick), in a new file** `Runtime/Ui/RaceRadio.cs`: its own beat list, its own said-mask and line table (`Resources/Text/krew-race-comms.json`), shown through the existing comms card by one small entry point on `Comms` (a `PushText(speaker, line)` or the like). `Comms.cs` is also touched on the `vaultfx` branch, and `CommsBeat` side beats must sit before `GetToUplink` in a byte enum with a 32-bit said-mask (28 members today), so race beats never go in that enum. Round 1 beats (only what the build has; checkpoints, energy, cells and turrets wait for their slices): **Dz33** the clock start, 0:30, overtime, a clamp bolted; **Dao** the depot (what the load is worth, LORE-D12), the bail-out lit and taken, truck armour at 25%, the dock, the last load (the delivery keeps the existing `ConvoyDelivered`). D169's queue: one line every 3 s, Dao's lines first, any other line waiting more than 4 s is dropped.
   **Line text needs the lore-writer:** D169's row names the events, not the words. The lore-writer drafts `content/text/_proposed/2026-11-23-convoy-race-comms.yaml` from a brief (`content/text/_proposed/briefs/`), barks at most 8 words, generate 5 keep 3 with the critic (`npm run lore:critic`); kr0 accepts on the desk. The juicer ships plain fallback words written from the D169 row (e.g. "Clamp on the truck. Shoot it off.") until then. If the radio does not fit the juicer pass after items 1 to 7, it moves to round 2 whole.
9. **Sound (audio off in automated runs unless testing juice):** a new `Runtime/Feel/RaceCues.cs` for the add tick, the MAX thud, the bolt ratchet and the overtime alarm, using the existing synth API without editing `HlSynth.cs`.

Tests: `Runtime/Feel/Tests/HardlightConvoyRaceFeelTests.cs` (new): the pop text for an add and a capped add; the hold rule for cards; the bail arrow metres; the radio queue order and the 4 s drop; STANDBY and DELIVERED. Captures for each Fun criterion 5 item to `art/hardlight/playtest/2026-11-23-convoy-fun-r1/`. Unity skills: `unity:unity-cli`, `unity:ui`. No new package.

### Out of scope (round 2 or later)

- [GDD-D175](../../decisions/gdd-decisions.md) (a delivered truck is safe): Proposed, not built.
- D169 (7) three acts and checkpoint banners, (5) the Convoy Netsight layer, (1) and (2) the shield generator and energy, (3) cells, (4) turrets (D169 order from the summary).
- An escort policy for `HlAutopilot` (finding 17); text fixes of finding 18; `Raid.MaxResumes` static and `Valid` lower bounds (audit F11, F12); `RaceStart` 150.
- Level changes: wait on kr0's answers below.

### Specialists

- **game-feel:** plan mode now (score the Player moment and the criteria), then build mode on the verifier's captures and numbers; the gate.
- **exploit-hunter:** plan mode now: the cap at 300 with the time pay (banking time for scrap), the solo dock fill, the bail with a left partner, a pilot leaving on purpose to bail alone or to get solo numbers, the fork split as a stall, the Sweep bail fix.
- **narrative-consistency:** none in round 1 (the critic checks the radio lines).
- Playtester and anomaly-hunter run with the verifier (solo ace seeds 4 to 8; co-op leave mid-race C5 to C7).

### Level changes asked of kr0 (`review/questions.json`)

| Id | Ask |
| --- | --- |
| `q-convoy-act3-leg` | The fork-to-dock leg is 5:28 of rolling (about 985 m), longer than the four legs before it together (about 4:00). Shorten it to about 3:30, add a minor stop on it, speed the truck up after the fork, or keep it? |
| `q-convoy-furnace-gate` | The truck parks in the open while the pilot walks 52 m to the console. Give it a covered bay, move the console to about 30 m, add a flank catwalk, or keep? |
| `q-convoy-bail-pad` | Where should the Krew pickup stand: a fixed pad on the fork plaza with a Krew van, the end of the lane the team did not take, or anywhere 20 m off the truck as now? |
| `q-convoy-dock-bay` | The dock is an open quay where 16 enemies reach the truck from every side. A walled bay with two gates, a crane perch over it, container cover, or keep? |
| `q-convoy-fork-choice` | Lanes A and B give no reason to pick one. A short hot lane and a long quiet one, a marker (time) on one and a pod on the other, or keep? |
| `q-convoy-lane-cover` | Along the route there is little low cover within the truck's 12 m ring. Add container, slag-cart or barrier cover every 60 to 80 m, keep the lanes open, or only at the stops? |

### Art suggestions (for the art-director later; suggestions only, art never blocks a slice)

| Piece | One-line spec suggestion | Canon refs | Spec in `art/specs/`? |
| --- | --- | --- | --- |
| Convoy truck | Krew-built armoured hauler, 6 m tall to match the hit cylinder, asymmetric bolt-on plates, pink tags, one cyan cab lamp, State mech cores under a tarp; reads by silhouette from the chase camera (today a dark box) | `art/bible.md` Shape language (crew), ink palette, LORE-D12 cargo, ASSET-093 scale cues | No (new) |
| Shield bubble (D169) | Cyan Netsight-hex dome over the truck, ripple on hit, pops pink-red at brownout; tech-artist shader, not a painting | ink palette (cyan = crew holograms) | No (new; tech-artist) |
| Clamp prop | State clamp: symmetric gunmetal block, hazard yellow and black bands, one red lamp, carried on a Police walker's back, bolts to the truck's flank | ASSET-006 Police walker (canon turnaround-v2, no turret), ink palette hazard bands | No (new) |
| State turret (D169) | Symmetric gunmetal pylon turret, many small red eyes, hazard bands; hacked: same mesh, pink lamps, Krew tag sprayed on | `art/bible.md` Shape language (government); ASSET-004 ink-r6 shows red spider turrets (draft, not canon) | No (new) |
| Energy cell (D169) | Salvaged grid cell, glowing cyan core in a pink-taped cradle, carried on the mech's back, readable at 3 to 4 px per metre | ink palette, LORE-D12 | No (new) |
| Depot and dock dressing | Depot: a Krew yard in the scrap yard zone, graffiti, sodium lamps; dock: the quay with State gantry cranes and container stacks as cover | ASSET-067 map (canon: scrap yard, quay zones, Convoy route), ASSET-097 cranes, ASSET-079 kit | Yes (067, 097, 079); depot and dock set dressing not yet |
| Weigh-gate and furnace gate | State booth with barrier arm and beacon at the weigh-gate; crane gate under the furnace with hazard bands | ASSET-085 State booth, ASSET-097 cranes, ASSET-090 blast furnace | Yes |
| Sirens and alarm lights | Rotating red beacons on State booths, gates and walkers' light bars, triggered at the alarms; a small beacon kit prop | ASSET-006 red light bar, ASSET-088 and ASSET-091 beacons | Partly (beacons on landmarks); no alarm prop |
| Bail pickup | Krew van or skiff on a pad with a pink flare beam and smoke | ink palette (pink = crew) | No (new) |

### Round 1 result

(The verifier appends: knob values as shipped, the sweep table, the criteria met or missed, game-feel's verdict, and what round 2 takes.)
