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
- Level changes: kr0 answered 2026-11-23; see Round 1b.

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

**Verifier, 2026-11-23 (rounds 1, 1b and GDD-D182 measured together).** Round 1 cannot be swept apart any more: 1b and D182 sit on the same branch over it, so there is no build with the fork and round 1's numbers alone. The nearest baseline is 1b's step (a), `ConvoyLevelParts` 0 (round 1's knobs, 1b's route and clock, no bay, dock walls or cover); its numbers are in the round 1b table below. Knobs as shipped: round 1's table, with 1b's clock (stop add 90, marker 60 solo / 50 duo, dock add 150, cap 300, start 180) and no bail (D182). Game-feel's build verdict is not in yet (the evidence goes to it with this record). Record: [tuning-runs/2026-11-23-convoy-fun-r1.jsonl](../../tuning-runs/2026-11-23-convoy-fun-r1.jsonl).

---

## Round 1b: level changes (kr0's marks 2026-11-23)

Source: kr0's Review Desk marks of 2026-11-23 (`feedback/human/2026-11-23-review-desk-marks.md`): `q-convoy-fork-choice` "fuck it keep it simple. don't have this fork."; `q-convoy-act3-leg` "Shorten to about 3:30"; `q-convoy-furnace-gate` "Covered bay and console at 30 m"; `q-convoy-dock-bay` "walled bay with two gates and a crane perch over the truck."; `q-convoy-lane-cover` "Cover every 60 to 80 m"; `dec-gdd-d175` accept. `q-convoy-bail-pad` is unanswered: the pickup stays 20 m off the truck (round 1's floor fix). Rule row: [GDD-D183](../../decisions/gdd-decisions.md) (kr0's answers Accepted; checkpoint 2's form and the clock numbers Proposed). [GDD-D175](../../decisions/gdd-decisions.md) Accepted: built here. Starts after round 1 lands on main (protocol 44); 1b is protocol **45**.

### Player moment

The route reads as one road with three fights that matter: at the furnace gate you park the truck under a roof and fight from its mouth, the console a short dash away; at checkpoint 2 you hold one ring, Dao says the pickup is lit, you bail or push on; the last leg is short and tense, and the dock is a fort: you hold a gate (or each pilot holds one), or jet onto the crane over the truck and shoot down into both. On every leg, and in the furnace bay's mouth and checkpoint 2's plaza, there is a container or slag cart beside the truck to duck behind: cover against walkers and snipers (riot drones fly over it). At checkpoint 2 you hold the ring under a sniper's lane from behind the plaza cover while a heavier garrison comes at you, the beacons spin when the ring is held, and Dao's bail line lands on the clear.

### The new stop list (index: stop, what it is, act)

| # | Stop | Kind | Act and role |
| --- | --- | --- | --- |
| 0 | depot (76, 66) | Depot | start |
| 1 | weigh-gate (136, 66) | Capture | act 1 minor |
| 2 | furnace gate (206, 66) | CraneGate; console moves from (242, 60) to about 30 m, (236, 60) | **checkpoint 1**, now under a covered bay |
| 3 | rail crossing (330, 66) | RailCrossing; the barricade stays on leg 3 to 4 | act 2 minor |
| 4 | **checkpoint 2** (224, 116), the old fork plaza | **`Checkpoint`** (new, appended to `StopKind`): the held ring of the rail crossing (`ring(c, ControlR, ControlHold x holdScale)`, no train) at the old lane-A spot (200, 150, r 8), 41 m from the truck | **checkpoint 2**: lights the bail (`BailAfterStop` 4 unchanged), lays round 1's pod (`RaceForkPod`), keeps the fork's calm and sniper; act 3 starts on its clear (`Act3After` 4) |
| 5, 7 | plate store, slag spill spots | skipped; route markers (`RaceMarkStops` unchanged) | act 3 markers |
| 6, 8 | refuel, quay gate | skipped | |
| 9 | **dock**, moved to the near side of the quay: truck spot about (532, 184), the east end of the quay apron street | Dock | **checkpoint 3**, a walled bay |

**Act 3 length.** The profile's branch A today measures about 715 m from the fork's truck spot to the dock (24 + 189 + 216 + 121 + 136 + 80 m less five 24 m fillets), 3:58 at 3 m/s; branch B is 120 to 200 m longer. The question's 5:28 / 985 m came from the playtest runs; the implementer measures `stopArc(9) - stopArc(4)` on A and B today and logs both first. Moving the dock to (532, 184) drops the dock road leg: about 625 m, **3:28** of rolling. Target: 600 to 660 m (3:20 to 3:40). Whole route about 1,185 m (`ConvoyLenLo`/`Hi` 1150/1250, `Fillets` 6).

### Sim and Gen (implementer)

Claimed files: `Gen/DistrictProfile.cs` (Foundry Convoy block only), `Gen/FoundryGen.cs` (the call and the dock paint), **new** `Gen/ConvoyLevel.cs` (the bay, dock walls, gates, perch and cover as voxels, no RNG draws, after the structures and before the nav build), `Gen/MissionSites.cs`, `Sim/RaidConvoy.cs`, `Sim/RaidConvoyStops.cs`, `Sim/RaidConvoyRace.cs`, `Sim/MissionTune.cs` (race block), `Net/HlBuild.cs`, `Dev/DevChecks.cs`, `Dev/DevConsole.cs`, `Tests/ConvoyBot.cs`, `Tests/QA/QaOpPilot.cs`, the Convoy and Foundry tests named below. Unity root is `unity/Assets/Hardlight/` (the build has not moved to `game/`).

1. **No fork.** `Branch` is always A: `stopArc` drops the `ArcB` branch; the `fork()` handler, `forkT`, `ForkSplit`, `ForkSplitT` go and leave the hash; `HlEv.ForkSplit` stays reserved, never emitted (events are appended, never removed). `MissionTune` fork fields (`BranchHold`, `ForkSplitMax`) stay in place unused with a "retired 1b" comment (no reorder; the hazards branch owns the rest of the file). Branch B's road stays a street in the district (`FoundryStructure` keeps its lane clear, so no building moves for this); `MissionSites` drops B's ambush leg 9 and the `PodPadB` mark; `MissionLayout.ConvoyBranchB` stays for the gen tests only.
2. **Checkpoint 2** as in the table: `StopKind.Checkpoint` appended (value 10), `StopKinds[4]`, `StopNames[4]` "checkpoint 2", `ControlAt[4]` one ring. The bail, pod, calm, sniper and act 3 hooks that keyed on `StopKind.Fork` key on stop 4 / `Checkpoint`. **Its own texture (GF-2):** a garrison heavier than the rail crossing's (`placeGarrison` at the act's wave with share 1.0 and a Bulwark from alert 2; solo scales as every garrison), the kept sniper on a perch with a lane onto the ring, and plaza cover (item 6). The rail crossing's half-waves off the spur do not run here.
3. **Shorter act 3:** `ConvoyRoute` ends `..., (416, 184), (532, 184)`; `TruckAt[9]` and `StopPlaza[9]` the new dock; `Dock` rect the walled bay, about (508, 160)-(556, 208). The old dock rect stays painted as the quay berth so the avenue's east end still meets it (F12); the Strike's key spots use the new `Dock`. The quay gate's spot (480, 184) stays 52 m before the dock (F3 gap 40).
4. **Furnace gate covered bay:** a roof deck at `Headroom` (12 m) over the truck spot, 24 m along the route, on posts outside the 16 m lane band; an 8 m shed wall 10 m off the centreline on the side away from the console, 24 m long. The lane stays clear (`LaneClearH`); the crane hook (230, 66) and `CraneDrop` stay open to the sky.
5. **Dock walled bay:** walls 6 m tall round the `Dock` rect; two 16 m gates: west, where the route enters, and east onto the quay; a crane deck at **11 m** (not `DeckY` 14: under `PayDy` 12, so a pilot on it is with the truck for the hold, the unload, overtime and the pay; EX-1) over the truck spot on four corner legs (the plate store gantry's builder), reachable by the jets, with a line to both gates.
   - **A dock picker for the last load (EX-4):** each surge picks a node 20 to 60 m beyond a gate, outside the walls, alternating gates (west, east, west...); a fixed fallback node per gate in the profile (`DockGateSpawn`), so a surge never fails and the lock and Elite always arm. The Elite spawns inside the bay or at a gate mouth, never on a roof, in a line from at least one gate (EX-5).
   - **The perch is not a free gun (EX-3, GF-5):** at the dock, riot drones and snipers hunt a mech on the crane deck before the truck (they no longer lose the tie to it); walkers and Bulwarks keep the truck rule. The sweep measures it (Fun criteria).
6. **Cover every 60 to 80 m:** a fixed scan along branch A from the depot: a thin low block (container, slag cart or barrier, 12 m long, **1.5 m thick**, 4 m tall) every 70 m (60 to 80 m when the spot is blocked), alternating sides, its inner face 8 to 9 m from the centreline, so both faces stand inside the 12 m ring and a pilot behind it still holds (EX-7); none on a fillet, the barricade's clear band, the rail spur's band or a gate. **Plaza cover (GF-3):** two blocks at the furnace bay's mouth and two in checkpoint 2's plaza, off the truck's lane and clear of the rings and the console path.
7. **Clock retune for the shorter act 3** (D183 (7)): `RaceStopAdd` and `RaceStopAddSolo` 115 to **90**; `RaceMarkAddSolo` 75 to **60**; `RaceMarkAdd` (duo) 60 to **50**; `RaceDockAdd` 150, `RaceCap` 300, `RaceStart` 180 kept. Round 1's measured leg medians replace run G's below if they differ; same tuning order as round 1.
8. **GDD-D175, a delivered truck is safe:** already in round 1's working tree (`huntTarget`, `convoyGoals`, `hitTruck`; exploit-hunter EX-6). 1b only adds its two tests below.
8b. **Per-lever steps for the sweep (GF-6):** `ConvoyLevel` reads a profile bitmask `ConvoyLevelParts` (bay 1, dock walls and perch 2, cover 4; default all on), so the verifier can sweep 1b in steps on the same seeds.
9. Protocol **45** (`HlBuild.Protocol`); the spec (`design/prototypes/hardlight.md` Convoy race lines) and TDD (`hardlight-tdd.md` section 4, Foundry Belt technical rules: the Convoy as built, stop list, no `Branch`; section 10: the goldens) gain their lines in the implementer's commit.

**Clock check (run G's leg times, solo ace; the furnace gate 10 s faster for the bay and the console, checkpoint 2 10 s slower than the 2 s fork for its ring):** depot 3:00; weigh-gate 2:27 + 1:30 = 3:57; furnace gate 2:42 + 1:30 = 4:12; rail crossing 2:30 + 1:30 = 4:00; checkpoint 2 1:29 + 1:30 = 2:59. No cap hit (peak 4:12). Act 3: 3:28 rolling plus round 1's 0:32 of clamps and fights = 4:00. Solo dock: 2:59 + 2 x 1:00 - 4:00 = **0:59**; pair: 2:59 + 2 x 0:50 - 4:00 = **0:39** (the pair clears faster: nearer 0:50). Both inside 0:30 to 1:30. Dock: solo 0:59 + 2:30 = 3:29 for 70 s (140 s contested); pair 3:09 for 80 s (160 s contested). The lowest point before the dock is 1:29 on arriving at checkpoint 2: act 2 now bites. `RaceCap` 300 no longer binds (GF-1). These are carried values (run G's legs, round 1's 0:32 of act 3 fights on another route): the implementer sets 90 / 60 / 50 as starting values, and the verifier re-derives them from **round 1's measured leg medians** before the 1b sweep.

**Baseline and tuning order (GF-6).** Round 1's sweep result is the baseline; 1b is not swept until it is recorded. The 1b sweep runs in steps on seeds 4 to 13: (a) no fork, checkpoint 2, the act 3 length and the clock; (b) plus the bay; (c) plus the dock walls and perch; (d) plus cover (`ConvoyLevelParts`), and reports each step's delta on the criteria. Over a ceiling, back off one at a time: `SoloTruckArmor` 1.35, then `SoloTruckAggro` 1.15, then the solo last load's walkers per gate (at most 2 a surge), then cover spacing to 80 m. Dock margin off the band: stop adds 5 s at a time, as round 1.

**Tests** (EditMode; new `Tests/HardlightConvoyFunR1bTests.cs`, `Gen/Tests/FoundryGenTests.cs`, `Gen/Tests/FoundryStructureTests.cs`; round 1's fork cases in `HardlightConvoyFunR1Tests`, `HardlightConvoyRaceTests`, `HardlightConvoyStopTests` retired with a line naming D183):

- No fork: on every seed the truck's arc equals branch A's; no `ForkSplit` event; a pilot standing at B's old ring changes nothing.
- Checkpoint 2: the stop list matches the table; holding the ring `ControlHold` s clears it; an enemy in the ring freezes it; the clear lights the bail (round 1's bail tests pass on stop 4) and starts act 3.
- Act 3: `stopArc(9) - stopArc(4)` is 600 to 660 m; route length in `ConvoyLenLo..Hi`; F3 (stop gaps), F4 (control 30 to 45 m), F12 (street ends) and F15 hold.
- Furnace gate: console 29 to 31 m from the truck spot; the lane under the roof is clear `LaneClearH` up; a drone 10 m above the roof has no `Los` to the truck; the crane hook's drop still lands.
- Checkpoint 2: its garrison is larger than the rail crossing's at the same alert and size; the sniper's perch has `Los` to the ring.
- Dock: two gates; a walker spawned at each last-load spot reaches the truck through a gate (nav path enters the gate rect); no last-load spawn inside the walls; surges alternate gates; with every node near a gate blocked, the fallback still lands the surge and the lock and Elite arm; the Elite has `Los` from a gate mouth.
- Perch: the crane deck has a jet-reachable nav node with `Los` to both gates; a pilot standing on it holds overtime, fills the unload and is paid at DELIVERED (EX-1); a riot drone in range picks the perch pilot over the truck, a walker still picks the truck (EX-3).
- Cover: along A, gaps between cover blocks 60 to 80 m outside the excluded bands; every block's inner face 8 to 9 m and outer face within 10.5 m of the centreline; a pilot at the outer face is within `ConvoyNearR` and holds; the lane stays clear on every seed; two blocks at the bay mouth and two in checkpoint 2's plaza, none on a ring or the console path.
- Clock: defaults 90, 60, 50, 150, 300; same seed, same hash (solo, duo).
- D175: after DELIVERED, 60 s of enemy fire leaves the truck's armour unchanged and no enemy picks it as a target; a team wipe after the delivery still loses.

**Goldens:** the bay, walls, perch, cover and the moved dock change the Foundry district's voxels and nav, so **every Foundry pin moves** (FoundryConvoyPair, the Convoy pair replays, and any Foundry Uplink or Strike pin): re-record each with the cause line "1b: Foundry Convoy level (GDD-D183), protocol 45". Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut, ScriptedWave5 and TandemRevivePair (Undercity) must not move: if one does, stop and report. No save change.

Unity skills: `unity:unity-cli` (compile, EditMode). No new package.

### Views (juicer)

Claimed: **new** `Runtime/Dressing/Kit/ConvoyLevelDressing.cs` (dresses `ConvoyLevel`'s voxels; reads the profile, never writes the sim), `Runtime/MissionViews/ConvoyView.cs`, `Runtime/MissionHud.cs` (Convoy chips), `Runtime/Ui/RaceRadio.cs` and `Resources/Text/krew-race-comms.json` (round 1's files).

1. **Fork out of the view:** no lane rings, lane bars, B route line or SPLIT chip; the Netsight route draws one line. Checkpoint 2's chip: "HOLD THE CHECKPOINT · 2 OF 3" with its ring.
2. **Furnace gate covered bay:** a State shed roof and wall in gunmetal with hazard bands and a sodium lamp under the roof (ASSET-097 cranes, ASSET-090 blast furnace, ASSET-085 State booth); the console gets a red beacon readable from the truck.
3. **Dock bay:** wall panels and two gate frames with red rotating beacons that light when the last load starts (ASSET-097, ASSET-088 and ASSET-091 beacons); the crane deck as a gantry crane over the truck (ASSET-097), its ladder side lit pink as the Krew's way up.
4. **Cover props:** containers, slag carts and barriers from the Foundry kit (ASSET-079) on `ConvoyLevel`'s blocks, State stencils on containers, one Krew tag in four.
5. **Radio:** Dao's bail-lit line on checkpoint 2's clear; the lines say "checkpoint 2", never "fork". **Required, not follow-up (GF-4, GF-7):** Dz33's gate call when a surge spawns ("East gate, they're coming in."), and a Dz33 call at the quay approach when the truck passes the skipped quay gate spot (from `Truck.Arc` and the stop's arc, view-only), so the last 150 m is not silent. Plain fallback words until the lore-writer's draft.
6. **Dock gates read (GF-4):** the gate beacons are required; a gate arrow on the HUD edge with the count of enemies outside that gate (the view counts enemies in each gate's approach), so a solo pilot behind the walls sees where the surge is.
7. **Checkpoint 2 beat (GF-2):** red alarm beacons on the plaza spin while the ring is held and go dark on the clear.

Tests: `Runtime/Feel/Tests/HardlightConvoyRaceFeelTests.cs` gains: no fork chip or ring on any stop; checkpoint 2 chip text; every `ConvoyLevel` block has a prop. Captures to `art/hardlight/playtest/2026-11-23-convoy-fun-r1b/`. The plain view ships first; new art specs for the bay, the dock bay and the cover kit go to the art-director as a follow-up (art never blocks this slice). Unity skills: `unity:unity-cli`, `unity:ui`. No new package.

### Fun criteria (updated for 1b; round 1's 1 to 3 and 6 to 9 stand)

- **Length (replaces 4):** a delivered solo run takes 10 to 12 min (median of the sweep), no delivered run over 13 min; act 3 rolling floor 3:20 to 3:40.
- **Readable (replaces 5's fork item):** in place of the SPLIT chip, a capture of checkpoint 2's ring with the bail beam lit; plus the covered bay with the truck under it mid-fight, a dock capture showing both gates and the perch, and a pilot behind lane cover inside the truck ring, each with 8 or more enemies on screen.
- **Furnace gate holds, and bites (GF-5, GF-8):** the solo ace's truck keeps at least 50% of its armour through the furnace gate in 6 to 9 of 10 runs (never 10 of 10: the roof must not make it free); the pilot's dash to the console and back leaves the 12 m ring for under 15 s (capture).
- **The dock is a fort, not a camp (GF-4, GF-5, EX-3):** the pair holds one gate each in the scripted run; the truck's armour lost at the dock drops by a third against round 1's median; a bot parked on the perch for the whole last load loses at least half its armour, or its truck loses more than in a hand-played run; a capture shows a riot drone over the wall.
- **Checkpoint 2 is a beat (GF-2, EX-2):** the verifier reports the bail rate (hand-played and a bail-policy bot) and the bail-vs-push expected scrap at checkpoint 2 (carried scrap, the sweep's delivery rate); a bail rate of 0 or a push rate under the 0.73 break-even goes to kr0 (`design/proposals.md`).
- **Cover gets used:** in the hand-played runs the pilot stands within 3 m of a cover block for at least 20% of rolling time.
- **Clock:** no cap loss over 15 s a run; dock margin 0:30 to 1:30 for the ace (criterion 3 as before), and at least 0:15 median for the weaker bot (GF-1).
- **Act 3 beats (criterion 9 kept):** the verifier reports the longest gap; the quay call covers the last 150 m.
- **Per-lever report (GF-6):** each sweep step's delta against round 1's baseline is in the round's log.

### Out of scope

The bail pad's place (`q-convoy-bail-pad`, open); D169 (7) banners, energy, cells, turrets and the Convoy Netsight layer; destructible cover; gates that close. Ideas left out are in [design/proposals.md](../proposals.md).

### Specialists

- **exploit-hunter:** plan review done 2026-11-23 (concerns, folded); build mode after the implementer (perch targeting, the dock picker, thin cover and the ring).
- **game-feel:** plan review done 2026-11-23 (concerns, folded); build mode on the verifier's stepped sweep and captures: the gate.
- **narrative-consistency:** none (no lore change; the radio lines go through the critic).
- **city-planner** (review only): the dock bay's gates meet streets, cover spacing, the quay berth; `design/city-planning.md` section 12 (route, stops, branches) needs its lines updated by the city-planner.

**Plan reviews folded (2026-11-23):** game-feel ([report](../../feedback/synthetic/game-feel/2026-11-23-convoy-fun-r1b-plan.md), concerns): GF-1 to GF-8 above. Exploit-hunter ([report](../../feedback/synthetic/exploit-hunter/2026-11-23-convoy-fun-r1b-plan.md), concerns): EX-1 (deck at 11 m), EX-3 (drones and snipers hunt the perch), EX-4 (dock picker), EX-5 (Elite in a gate's line), EX-6 (D175 already built), EX-7 (thin cover) above; EX-2 (bail against push) is kr0's, measured first and asked in [design/proposals.md](../proposals.md).

### Round 1b result

**Verifier, 2026-11-23** (branch head 60d38791 plus the probe, sim at protocol 46, lands as 48). Harness: new `Tests/QA/QaConvoyFunProbe.cs` (EditMode, ignored unless `unity/Temp/hl-convoy-sweep` names the run; an Editor has no `PT_*` env vars). **ace**: `QaOpPilot` ace with the op-2 garage kit, honest armour, plus the playtester's clamp hands (shoot a carrying clamper within 70 m, else a bolted clamp within 40 m). **acegod**: the same pilot with its armour at 1e6, so the route, the truck and the clock show past the pilot's death. **pair**: `ConvoyBot` (the scripted pair; immortal, a timing model). **perch**: an ace pinned on the crane deck from the dock's start, aiming and firing, real armour. Same seed for the raid and the district. Record: [tuning-runs/2026-11-23-convoy-fun-r1.jsonl](../../tuning-runs/2026-11-23-convoy-fun-r1.jsonl) (89 runs). Steps: parts 0 = (a), 1 = (b) bay, 3 = (c) plus dock walls and perch, 7 = (d) all. Alert 2 is the one that counts (GDD-D191 freezes op 2 at today's alert-2 numbers).

| Group (seeds) | Runs | Reached checkpoint 2 | Delivered | Truck armour left (median) | Clock at arrival, stops 1 / 2 / 3 / checkpoint 2 (median) | Clock at the dock | Lost to the cap (max) | Overtime | Delivered run | Outcomes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| ace a2, (d) all (4-13) | 10 | 3 | 0 | 0.87 | 2:40 / 3:28 / 4:00 / 2:53 | (none reached) | 9 s | never | - | pilot died 10 |
| ace a2, (c) (4-13) | 10 | 4 | 0 | 0.90 | 2:39 / 3:26 / 3:51 / 2:43 | 2:05 (1 run) | 1 s | never | - | pilot died 10 |
| ace a2, (b) (4-13) | 10 | 4 | 0 | 0.92 | 2:39 / 3:26 / 3:51 / 2:46 | (none) | 1 s | never | - | pilot died 10 |
| ace a2, (a) (4-13) | 10 | 5 | 1 | 0.86 | 2:40 / 3:28 / 3:59 / 2:52 | 1:43 | 1 s | never | 10.8 min | 1 delivered, pilot died 9 |
| ace a1, (d) (4-8) | 5 | 4 | 0 | 0.74 | 2:40 / 3:29 / 4:04 / 2:53 | 2:04 (1 run) | 10 s | never | - | pilot died 5 |
| acegod a2, (d) (4-8) | 5 | 5 | 0 | 0.00 | 2:40 / 3:28 / 3:52 / 2:34 | 1:23 (1 run) | 0 | never | - | truck destroyed 5 (4 in act 3, 1 at the dock) |
| acegod a2, (a) (4-8) | 5 | 5 | 1 | 0.00 | 2:40 / 3:28 / 3:55 / 2:45 | 1:43 (1 run) | 0 | never | 10.9 min | 1 delivered, truck destroyed 4 (act 3) |
| acegod a1, (d) (4-8) | 5 | 5 | 0 | 0.00 | 2:40 / 3:29 / 4:04 / 2:51 | 1:44 and 2:05 (2 runs) | 10 s | never | - | truck destroyed 5 (3 in act 3, 2 at the dock) |
| pair a2, (d) (4-9) | 6 | 6 | 6 | 0.39 | 2:40 / 2:57 / 3:09 / 1:48 | 0:55 | 0 | never | 11.7 min | delivered 6 |
| pair a2, (c) | 6 | 6 | 6 | 0.35 | same | 0:51 | 0 | never | 11.7 min | delivered 6 |
| pair a2, (b) | 6 | 6 | 6 | 0.16 | same | 0:51 | 0 | never | 11.8 min | delivered 6 |
| pair a2, (a) | 6 | 6 | 6 | 0.28 | same | 0:55 | 0 | never | 11.7 min | delivered 6 |
| perch a2, (d) (4-8) | 5 | - | - | truck lost 0.10 to 0.26 | - | - | - | - | - | perch pilot dead in 68 to 78 s, 5 of 5 |

**Against the fun criteria (alert 2):**
- **Solo winnable (1): missed, under the floor.** The honest ace reaches checkpoint 2 in 3 of 10 at (d) (game-feel's target 3 of 5; the plan's 6 of 10) and delivers 0 of 10 (floor 2). The pilot, not the truck or the clock, ends every honest run: 6 of 10 die on the furnace gate leg (1.3 to 2.5 min in), the rest in act 3; the truck still has 0.65 to 1.0 when they fall. Kept alive (acegod) the same pilot loses the truck in act 3 or at the dock in 5 of 5 at (d): the solo truck does not survive the 625 m last leg. Both walls stand in the way of a solo delivery.
- **Duo (2): over the ceiling.** The scripted pair delivers 6 of 6 at every step (ceiling 9 of 10); the pair delivers more often than the solo ace (GF-1 holds the right way round). The pair is immortal and kills on a timer, so this is the clock's and the truck's verdict, not a fight.
- **Clock (3): shape met, dock margin off for solo.** Never two stops running at the cap; at most 10 s a run lost to it (limit 30, 1b's 15); no overtime in any run. The pair reaches the dock with 0:51 to 0:55 (in the 0:30 to 1:30 band). The solo ace reaches it with 1:23 to 2:05 (6 runs over all steps and bots): over the 1:30 ceiling, so solo act 3 is a truck fight, not a race. The lowest clock before the dock is checkpoint 2's arrival: 2:34 to 2:53 solo, 1:48 for the pair (the plan's 1:29 was for the ace at run G's pace).
- **Length (1b): pair 11.7 min** (ceiling 12 met, 10 floor met); the only solo deliveries took 10.8 and 10.9 min.
- **Furnace gate (1b): the truck keeps 50% in 10 of 10, every step** (ceiling: never 10 of 10). It enters with 0.86 to 1.0 and the clear leaves it full; the bay changes nothing measurable for the truck. The gate is a pilot killer instead (6 of 10 honest deaths on that leg).
- **Clamp skill check (6):** the honest ace saw 5 clamper drops at (d) and none bolted (it died before most of act 3); acegod: 2 bolted of 13 drops (85% stopped, over the 80% ceiling); the pair: 0 of 36 bolted at (d), 4 to 10 of 35 at steps (a) to (c).
- **Dock fort (1b): the perch is not a free gun.** A pilot camping the crane deck dies in 68 to 78 s, 5 of 5 (needs at least half its armour lost: met, hard). The pair's truck loses 0.10 to 0.35 at the dock with walls (c, d) against 0.16 to 0.28 without (a, b): no third saved; the walls do not yet make it a fort for the truck.
- **Act 3 beats (9):** longest act-3 gap 51 to 87 s (median about 64 s); never over 90 s.
- **Per-lever deltas (GF-6):** (a) to (b) bay: checkpoint 2 reached 5 to 4, deliveries 1 to 0, truck at the gate unchanged; (b) to (c) dock walls and perch: no change solo, pair truck left 0.16 to 0.35; (c) to (d) cover: checkpoint 2 reached 4 to 3, truck left 0.90 to 0.87. Every delta is one run of ten: inside the noise; no lever moves the solo result.
- **Not measured here:** the weaker bot, the hand-played runs (8), the captures with 8+ enemies (5), and the Away/Left drop runs. Bail criteria are moot (GDD-D182).

**What the numbers say (no knob changed here):** solo is not winnable on this build and the pair is too safe. In the plan's back-off order nothing applies (no ceiling is passed for solo). Next round's candidates, for the architect: the solo pilot's survival on the furnace gate leg (the honest ace dies 1.3 to 2.5 min in, so the gate's drones and walkers outgun one mech), then the solo truck in act 3 (`SoloTruckArmor` above 1.5, or fewer act-3 walkers solo), then the pair (a less perfect bot first: the scripted pair cannot lose, so its 6 of 6 is a ceiling of the model). Checkpoint 2 at 2:34 to 2:53 and a solo dock at 1:23 to 2:05 say the stop add can come down for solo once the truck lives (the plan's 5 s steps). The probe's runs that did not deliver also failed their EditMode test after writing every row (a Unity log error mid-run, not read); the rows are whole.
