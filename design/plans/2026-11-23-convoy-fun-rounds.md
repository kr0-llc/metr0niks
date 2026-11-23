# Convoy fun rounds (architect, 2026-11-23)

kr0 (2026-11-23): "Distill the latest into suggestions, hand off to implement and juicer, and repeat the process. Continue until the game feels fun and the experience is clear. Ask for level changes and make suggestions on art as well."

Source: the Convoy race playtest of 2026-11-22: [summary](../../feedback/synthetic/qa/2026-11-22-convoy-playtest-summary.md) (findings 1 to 18, P1 to P3, D169 order), [game-feel](../../feedback/synthetic/game-feel/2026-11-22-convoy-playtest-build.md) (block: readable 0, fair 0), [solo](../../feedback/synthetic/qa/2026-11-22-convoy-playtest-solo.md), [co-op](../../feedback/synthetic/qa/2026-11-22-convoy-playtest-coop.md), [audit](../../feedback/synthetic/qa/2026-11-22-convoy-race-anomaly-audit.md) (F1 to F16). Rules: GDD The campaign, Convoy ([GDD-D161](../../decisions/gdd-decisions.md), [GDD-D169](../../decisions/gdd-decisions.md)); spec `design/prototypes/hardlight.md` (Convoy race, Slice A); TDD `design/prototypes/hardlight-tdd.md` sections 4 (Foundry Belt technical rules), 7 (Netcode), 10 (Testing). Main 8a82ab99, protocol 42; [GDD-D171](../../decisions/gdd-decisions.md) has moved main since the playtest (duo pair seed 4 now delivers).

Each round appends a section here: what it changes, the knobs with old and new values and why, the tests, the result, and what the next round takes. The BOARD carries only the current round's short plan.

**What kr0's go covers.** Tuning the Convoy numbers (every `MissionTune` value named below) and building the accepted [GDD-D169](../../decisions/gdd-decisions.md) pieces. It does **not** cover a new rule: those go as Proposed rows with a recommendation and stay out of the build. Round 1 adds [GDD-D175](../../decisions/gdd-decisions.md) (a delivered truck is safe; not built) and [GDD-D176](../../decisions/gdd-decisions.md) (round 1's player-visible numbers, built for play, Proposed until kr0 plays them, as GDD-D171 did).

---

## Round 1: a winnable, readable Convoy, solo and duo (2026-11-23)

### Player moment

Solo: the furnace gate is a hard fight, not a 40 s melt: inside the 12 m ring you put your mech between the drones and the truck and they shoot you, not it (GF-4: the stay-near rule stands, so "pulling off" means drawing fire within the ring). You see the clamper coming (a red clamp on its back, a ring filling as it bolts) and kill it in time. Each stop clear pops "+1:55" by the clock, and the clock is visibly a race: you bank a little time in acts 1 and 2, spend it on the long last leg, and arrive at the dock with 0:30 to 1:30 left before its add. At the fork Dao says the pickup is lit and a pink beam shows where; you choose: bail for half, or push on. Duo: the same, and a partner who quits never strands you.

### Fun criteria (game-feel grades; verifier measures)

Floors and ceilings (GF-1, GF-5): a sweep that passes a ceiling is as much a miss as one under a floor.

1. **Solo winnable, not trivial:** the QA ace at alert 2, seeds 4 to 13 (10 runs), no god, no dev jumps: reaches the fork in at least 6 of 10, delivers in at least 2 and **at most 8** of 10 (at most 4 of 5 on any five). Alert 1, seeds 4 to 8: delivers in 2 to 4 of 5. A weaker bot (the QA kiter that fires, or the ace with aim error on) at alert 2, seeds 4 to 13: reaches the fork in at least 3 of 10 and delivers in at most 5.
2. **Duo winnable, never harder than solo:** the scripted pair at alert 2, seeds 4 to 13: delivers in at least 6 of 10 and at most 9; and on the same seeds the pair delivers at least as often as the solo ace (GF-1, EX-1).
3. **Clock shape:** on every run that reaches the fork, the clock never sits at the cap after two stops in a row, and time lost to the cap is under 30 s a run. **Dock margin (GF-2, GF-6):** the ace arrives at the dock with 0:30 to 1:30 on the clock (solo and pair medians); no clean run (no clamp on more than 10 s) goes to overtime before the dock, and a clean run arriving with more than 1:30 counts as a miss (the race must still bite).
4. **Length:** a delivered solo run takes 11 to 14 min (10 to 13 once kr0 answers `q-convoy-act3-leg`).
5. **Readable (game-feel rubric readable 2):** each of these is seen in a capture **with 8 or more enemies on screen** (GF-10): the clamper before it bolts (prop and marker), the bolt ring, a clamp on the truck with its bar, the bail pickup (ring, beam, edge arrow with metres) from within 120 m, every add ("+1:55", "+1:15", "MAX -0:22"), OVERTIME, the fork SPLIT chip, and a co-op screen after a partner left. The first roll's clock line passes if the subtitle and Dz33's clock-start line are both in one capture. No toast or card covers the clock, the objective chip or a live stop.
6. **Clamp is a skill check, not a non-event (GF-7):** solo ace kills the clamper before it bolts in 50 to 80% of attempts (was 1 of 6); the pair in at least a third.
7. **Game-feel verdict:** not `block`; fair and readable both at least 1. A loss after DELIVERED is logged apart and does not count against fair while [GDD-D175](../../decisions/gdd-decisions.md) waits on kr0 (GF-3).
8. **Hands (GF-5):** one hand-played solo run and one duo run, by the playtester's hands-on pass or by kr0, before the round is called Done.
9. **Act 3 beats (GF-9; measured, gates round 2 not round 1):** no 90 s of act 3 without a stop, clamp, add or radio line; the verifier reports the longest gap.

### Sim (implementer)

Knobs. New fields are appended inside `MissionTune`'s Convoy race block (`MissionTune.cs` lines 150 to 174, this thread's block; value edits only elsewhere, no reorder; the parked hazards branch owns the rest of the file). The wire reads fields by name order, so a new field changes `WireCount`: protocol 43.

**Which count each knob reads (EX-2).** Every new or changed size-keyed knob reads `Mechs.Count` (pilots in the mission, fixed at the start), as the fuse, clamp armour and barricade already do, so a downed or Left partner neither helps nor hurts it. The stop and dock adds become one value for both sizes, so their count no longer matters (`raceStopCleared` and `raceDockReached` drop their `aliveCount` branch). Only the marker add stays on living pilots, because GDD-D161 writes it that way (0:45 with two alive, 1:00 with one); the downed-partner gain there (+15 s a marker at round 1 values) is small and costs the partner's pay.

| Knob | Now | Round 1 | Count | Why |
| --- | --- | --- | --- | --- |
| `SoloTruckArmor` | 1.25 | **1.5** | `Mechs.Count` 1 | The truck melted in 40 s at the furnace gate; gate plan rung R2 (summary P1) |
| `DuoTruckArmor` (new) | (1.0) | **1.15** | `Mechs.Count` 2 | Pair seeds 4 to 6 lost the truck at the dock on armour; D169's shield later replaces this |
| `SoloTruckAggro` (new; `TruckAggro` 1.25 stays for duo) | 1.25 | **1.0** | `Mechs.Count` 1 | An enemy goes for the truck only when it is no farther than the nearest mech, so a pilot inside the ring draws fire (GF-4) |
| `SoloGateRespEnd` | 0 | **1** | `Mechs.Count` 1 (as built) | Built and off; once a crane gate's guards are dead the gate calls no more drones (gate plan R3) |
| `ClampAheadSolo` (new; `ClampAhead` 40 stays) | 40 | **60** m | `Mechs.Count` 1 | 5 of 6 clampers bolted under an aimbot; about 8 s more to see and reach it |
| `ClampBoltSolo` (new; `ClampBolt` 2 stays) | 2 | **3** s | `Mechs.Count` 1 | A real window after the bolt ring starts |
| `ClampLeashSolo` (new; `ClampLeash` 45 stays) | 45 | **70** m | `Mechs.Count` 1 | A clamper landing 60 m ahead must not be recalled at once; the fallback landing band is capped at the leash minus 10 m (solo 36 to 60 m, duo unchanged 24 to 35 m) (EX-8) |
| `ClampCarryMax` (new) | (none) | **40** s | both | A carrying clamper alive this long without bolting is recalled and lands ahead again, so one clamper held in a stagger loop beside the truck cannot block every later clamp (EX-8) |
| `RaceCap` | 240 | **300** | both | Acts 1 and 2 threw away 35 to 90 s at the cap; bank it for act 3 (H1, P2). Farm check below (EX-6) |
| `RaceStopAdd`, `RaceStopAddSolo` | 105, 105 | **115, 115** | none (one value) | The corrected clock check below: 105 brought the ace to the dock with 0:29 solo and about 0:00 duo (GF-2) |
| `RaceDockAdd` (new; the dock used the stop add) | 105 | **150** | none (one value) | A contested unload needs more than 1:45 for either size (F4, EX-1) |
| `RaceMarkAddSolo` | 60 | **75** | living (GDD-D161) | Act 3's 5:28 rolling floor; D169 (7) names 1:15 as the solo fallback |
| `RaceMarkAdd` (duo) | 45 | **60** | living (GDD-D161) | Without it the pair reaches the dock in overtime (check below) |
| `DockUnloadSolo` (new; `DockUnload` stays the duo value) | 90 | **70** s | `Mechs.Count` 1 | Contested, one pilot's bar took 154 to 270 s |
| `DockUnload` (duo) | 90 | **80** s | `Mechs.Count` 2 | Duo contested was 273 s against 165 s available (EX-1) |
| `DockContestFill` | 0.33 | **0.5** | both | Contested unload at half speed for both sizes (EX-1); no solo field |
| `LastLoadDropsCapSolo` (new; `LastLoadDropsCap` 4 stays for duo) | 4 | **2** | `Mechs.Count` 1 | The solo dock reached 16 alive; the duo has two guns for 4 |
| `RaceStart` | 180 | **180** (kept) | both | Try 150 in round 2 once round 1 proves the armour |

**Clock check, corrected (GF-2; run G's leg times, the ace, before the add at each clear):** the round-1 draft said the dock came at 1:30; the true figure at its values was 3:59 + 2:30 - 6:00 = **0:29** solo, and about 0:00 for the pair (markers 2 x 0:45). With the values above: depot 3:00; weigh-gate clear 2:27 + 1:55 = 4:22; furnace gate 2:57 + 1:55 = 4:52; rail crossing 3:10 + 1:55 = 5:05, capped 5:00 (5 s lost, the only cap hit); fork 2:39 + 1:55 = 4:34. Act 3 about 6:00 with clamps: solo 4:34 + 2 x 1:15 - 6:00 = **1:04** at the dock; pair 4:34 + 2 x 1:00 - 6:00 = **0:34** (the pair kills clampers faster, so likely nearer 0:50). Dock: solo 1:04 + 2:30 = 3:34 for 70 s (140 s contested); pair 0:34 + 2:30 = 3:04 for 80 s (160 s contested). Both inside the 0:30 to 1:30 band; honest runs clear stops slower than run G, so the sweep sets the final add.

**Tuning order if the sweep misses (GF-1):** over a ceiling, back off one lever at a time and rerun: `SoloGateRespEnd` 0, then `SoloTruckAggro` 1.15, then `SoloTruckArmor` 1.35, then `ClampBoltSolo` 2.5. Dock margin over 1:30: stop adds down 5 s at a time; under 0:30: marker adds up 15 s (to at most 1:15 duo, 1:30 solo). Pair under the solo ace: `DuoTruckArmor` up 0.1 at a time to 1.35.

**Farm check (EX-6):** the verifier runs a pair parked at a stop with the clock above 3:00, killing segment drops; if its scrap a minute beats a delivery run's scrap a minute, `RaceCap` goes back to 270 and the result goes in the round's log.

Fixes (rule-conformant; none changes a rule):

- **Fork lock (audit F9, finding 15; EX-5):** a lane's `forkT` drains to 0 while no living pilot is in its ring; while both lanes hold a pilot neither fills (the chip says SPLIT); no lane-A tie win. Either pilot stepping onto the other lane ends it; and after 10 s of SPLIT (`ForkSplitMax`, new, 10) the lane held longer in the split locks, so one pilot cannot stall the team to the clock. New hashed `ForkSplit` and its timer for the view.
- **A left or dropped co-op pilot (audit F3, finding 11; EX-3, EX-4):** GDD Co-op: "A pilot who leaves mid-mission takes a death; if the guest leaves, the host fights on alone." Today the left mech idles and counts alive, so it vetoes the bail, holds overtime and keeps the survivor on duo numbers; and the 60 s rejoin grace outlasts the 30 s pickup window, so a flag at grace end comes too late. Two logged input flags, both set only by the host's net layer on a real disconnect, never by a button:
  - **`Away`** from the tick the host sees the slot drop until it rejoins: that mech is not needed for the bail hold (like a downed one), never holds overtime or a stop's control, and stands still. A rejoin clears it and changes nothing else.
  - **`Left`** when the rejoin grace runs out: the mech is downed for good (no Relink; banks nothing, the GDD's death).
  - Both machines read them from the input log, so replays and a rejoined guest agree. Size-keyed knobs keep `Mechs.Count` (above), so leaving never hands the host solo numbers: a host left alone plays duo armour 1.15, aggro 1.25, fuse 3 s and the duo dock (EX-4: leaving is a net loss, stated so it is a choice). If the input frame has no spare bits, the implementer stops and reports before touching `Net/` (hardlight-tdd section 7 then gains a line).
  - **Not changed (a rule):** a connected guest who stands outside the ring or never presses E still vetoes the bail, since the GDD needs every living pilot. Asked of kr0 in [design/proposals.md](../proposals.md) (host may bail alone after the others have held 5 s); not built.
- **Bail ring on the truck's floor (audit F8):** `lightBail` picks `Nav.NodeAt(x, Truck.Y, z)` first, as `spawnAhead` does; the nearest node at any height only if none.
- **A Sweep lights no pickup (GDD Bail-out; spec Slice A note):** the two callers (`HlGame.cs:273`, `HlGame.Ops.cs:297`) pass `sweepShare: !Campaign.StepPaysFull()` (or the helper `OpFlow` already has). One line each. The game is live today (EX-7: a repeated Sweep bail is the best scrap a minute), so this lands first in the implementer's pass.
- **`check` and `log state` know the race (audit F6):** `DevChecks.Sequence` accepts a Convoy delivery exit or bail in phase Waves; `Stall` counts truck arc, stop progress, clamp armour and bail hold as progress; `log state` adds clock, overtime, fuse, budget, clamp, clamper, bail and fork fields.

Tests (EditMode, new `Tests/HardlightConvoyFunR1Tests.cs`; plus the `Defaults_MatchThePlan` lines in the Convoy race tests):

- Defaults match this table; `WireCount` and protocol 43 pins.
- Count keys: with a duo where one pilot is downed (or `Left`), armour, aggro, clamp, dock unload, fill and last-load drops stay duo; stop and dock adds are 115 and 150 for any count; the marker add follows living pilots (GDD-D161).
- Solo truck armour x1.5 and duo x1.15 at alert 2; solo enemy hunts the mech when the truck is 1.1 times farther, duo still hunts the truck.
- `SoloGateRespEnd`: no response drone after the gate's guards die (solo), unchanged duo.
- Solo clamper lands 60 m ahead, is not recalled before it reaches the truck, bolts at 3 s not 2; the fallback band stays within 60 m; duo 40 m and 2 s unchanged; a clamper carrying for 40 s is recalled even while staggered beside the truck.
- Cap 300; an add past the cap reports its loss.
- Dock: solo 70 s, duo 80 s, contested fill 0.5 for both; solo at most 2 last-load drops, duo 4.
- Fork: 1 s on A, leave, 2 s on B locks B; both lanes held: no lock, `ForkSplit` true; after 10 s split, the lane held longer locks.
- `Away`: a dropped guest is not needed for the bail; the host bails alone inside the 30 s window; the guest's mech holds no overtime; a rejoin clears it. `Left`: the slot is downed for good. Host and replay hash equal for both.
- Bail node: on a seed with a gantry node nearer than the street node, the ring stands on the truck's floor.
- Sweep (EX-7): through the real op flow, not only `RaidSpec`: an op Sweep and a paid-step replay of the Convoy light no pickup; the guest's raid and a raid resumed from a save build the same `Tune` (`BailWindow` 0) off the Setup wire (extend `HardlightConvoyBailSpecTests`).
- DevChecks: a bail and a delivery exit raise no `FAIL sequence`; 60 s of clamp shooting is not a `softlock`.
- Same seed, same hash (solo and duo).

Pins: Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut, ScriptedWave5 and TandemRevivePair must not move (no Convoy in them). Convoy goldens (FoundryConvoyPair and the Convoy pair replays) move by design of a tune change: re-record each with a cause line in the commit. If a non-Convoy pin moves: stop, report the hash and the cause, do not re-record.

Unity skills: `unity:unity-cli` (compile, EditMode). No new package.

### Views (juicer)

Only views; the sim's events and fields already carry everything (`HlEv.RaceAdd` with the lost seconds in V, `ClampTell`, `ClampOn`, `BailLit`, `BailOut`, `Overtime`, `Impounded`, `ClamperId`, `ClampBoltT`, `BailX/Y/Z`, `ForkSplit`).

1. **Bail pickup (finding 4, GF-3):** a pink Krew ring (6 m) and a tall pink beam at `BailX/Y/Z`, an edge arrow with metres when off screen, a hold ring filling over 2 s per pilot, the window's seconds on the ring. While the pickup is lit, Spooky J's "Truck is stalled" line is held (one guard in `Comms.TruckStalled`).
2. **Clamper and clamp (finding 5, GF-6):** a clamp prop (hazard-banded block, red lamp) on the clamper's back while `ClamperId` is set, a red chevron over it within 120 m and an edge arrow beyond; a bolt ring at the truck filling over the bolt time from `ClampTell` (broken on A 1); on `ClampOn` the prop sits on the truck's flank with an armour bar.
3. **Clock (finding 9, GF-5, audit F13):** "+1:55" (or the add) pops by the clock on `RaceAdd`, and "MAX -0:22" in grey when time is lost to the cap; a one-time subtitle on the first roll: "THE STATE IMPOUNDS THE TRUCK AT 0:00 · CLEAR STOPS FOR TIME"; STANDBY before the depot and DELIVERED after, instead of a frozen number; a pulse at 0:30.
4. **Truck ring (co-op M5):** draw the 12 m stay-near ring round the truck while no pilot is in it; the chip reads "GET BACK TO THE TRUCK · 34 M".
5. **Fork split and a dropped partner:** the chip reads "SPLIT · STAND ON ONE LANE" with the 10 s count while `ForkSplit`; a partner `Away` shows "PARTNER DROPPED · BAIL WITHOUT THEM" on the bail card and greys their pilot card.
6. **Lobby (finding 13):** a line under ALERT from the room's op: "OP 2 · FOUNDRY BELT · CONVOY", for host and guest.
7. **Cards hold (finding 14):** first-sight ("NEW MONSTER") cards and CONTRACT toasts wait while a stop is being worked or a clamper or clamp is live, then show.
8. **Krew race radio (D169 (6), game-feel's first pick), in a new file** `Runtime/Ui/RaceRadio.cs`: its own beat list, its own said-mask and line table (`Resources/Text/krew-race-comms.json`), shown through the existing comms card by one small entry point on `Comms` (a `PushText(speaker, line)` or the like). `Comms.cs` is also touched on the `vaultfx` branch, and `CommsBeat` side beats must sit before `GetToUplink` in a byte enum with a 32-bit said-mask (28 members today), so race beats never go in that enum. Round 1 beats (only what the build has; checkpoints, energy, cells and turrets wait for their slices): **Dz33** the clock start, 0:30, overtime, a clamp bolted; **Dao** the depot (what the load is worth, LORE-D12), the bail-out lit and taken, truck armour at 25%, the dock, the last load (the delivery keeps the existing `ConvoyDelivered`). D169's queue: one line every 3 s, Dao's lines first, any other line waiting more than 4 s is dropped.
   **Line text needs the lore-writer:** D169's row names the events, not the words. The lore-writer drafts `content/text/_proposed/2026-11-23-convoy-race-comms.yaml` from a brief (`content/text/_proposed/briefs/`), barks at most 8 words, generate 5 keep 3 with the critic (`npm run lore:critic`); kr0 accepts on the desk. The juicer ships plain fallback words written from the D169 row (e.g. "Clamp on the truck. Shoot it off.") until then.
   **Minimum slice (GF-8), always in round 1:** `RaceRadio.cs` with its queue, Dz33's clock-start line and Dao's bail-lit line (the Player moment promises it). Order after that: the clamp bolted, overtime, the dock, the last load, 0:30, armour at 25%, the depot, the bail taken. Whatever does not fit after items 1 to 7 moves to round 2.
9. **Sound (audio off in automated runs unless testing juice):** a new `Runtime/Feel/RaceCues.cs` for the add tick, the MAX thud, the bolt ratchet and the overtime alarm, using the existing synth API without editing `HlSynth.cs`.

Tests: `Runtime/Feel/Tests/HardlightConvoyRaceFeelTests.cs` (new): the pop text for an add and a capped add; the hold rule for cards; the bail arrow metres; the radio queue order and the 4 s drop; STANDBY and DELIVERED. Captures for each Fun criterion 5 item, mid-fight with 8 or more enemies on screen, including the fork split and a partner who left (GF-10), to `art/hardlight/playtest/2026-11-23-convoy-fun-r1/`. Unity skills: `unity:unity-cli`, `unity:ui`. No new package.

### Out of scope (round 2 or later)

- [GDD-D175](../../decisions/gdd-decisions.md) (a delivered truck is safe): Proposed, not built.
- D169 (7) three acts and checkpoint banners, (5) the Convoy Netsight layer, (1) and (2) the shield generator and energy, (3) cells, (4) turrets (D169 order from the summary).
- An escort policy for `HlAutopilot` (finding 17); text fixes of finding 18; `Raid.MaxResumes` static and `Valid` lower bounds (audit F11, F12); `RaceStart` 150.
- Level changes: wait on kr0's answers below.

### Specialists

- **game-feel:** plan review done 2026-11-23 ([report](../../feedback/synthetic/game-feel/2026-11-23-convoy-fun-r1-plan.md), concerns; GF-1, 2, 4 to 10 folded above; GF-3 waits on kr0's D175 answer); build mode next on the verifier's captures and numbers: the gate.
- **exploit-hunter:** plan review done 2026-11-23 ([report](../../feedback/synthetic/exploit-hunter/2026-11-23-convoy-fun-r1-plan.md), concerns; EX-1 to EX-8 folded above); build audit after the implementer (the `Away`/`Left` flags, the farm check, the Sweep fix).
- **narrative-consistency:** none in round 1 (the critic checks the radio lines).
- Playtester and anomaly-hunter run with the verifier (sweep seeds 4 to 13; the hand-played solo and duo runs; co-op drop and leave mid-race C5 to C7, and a drop at the fork inside the bail window).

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
