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

---

## Round 2: authored corridor and hazards (architect, 2026-11-23)

kr0 (2026-11-23, verbatim): "i think the convoy game is still very bad. the route is too open and there are no hazards to help." and "for maps. we don't need to support multiple different maps or generating them we need a few solid well designed maps that use the kr0 kit and the new foundry kits".

### Scope after the split (read this first; it overrides the draft below)

The coordinator split the work on 2026-11-23: the kit thread ("Build Foundry Belt modular city kit", plan `design/plans/2026-11-23-foundry-authored-map.md` on main d6cee2e7 / dbc28b5a, **GDD-D194** Proposed) owns the **map**: one fixed Foundry map in `foundry.json`, the route, stops and length unchanged (about 1,185 m), slice **M4** (lane narrowed to 24 m streets with 16 m chokes, cover blocks moved with 60 to 80 m spacing kept, the dock crane perch moved off the truck) and slice **M5** (six one-shot hazards H1 to H6 that pilots shoot, Convoy only: the props, their placement and their trigger spots). Its M5 hazard table is a draft marked "rules owned by the Convoy thread". **This round owns the Convoy gameplay on that map:** how D183's beats sit on D194's lane and chokes, the truck path, spawn doors and pressure per choke, the clock, the hazard **rules** in the sim, the dev truck toggle. Rule row: [GDD-D195](../../decisions/gdd-decisions.md), beside D194 (it does not restate the map).

**Therefore the draft sections further down titled "The map (authored, fixed; no generation)" and "Hazards", its sketch, its stop table, its file claims on `Gen/` and `Runtime/Dressing/Kit/`, the build order and the questions are superseded by this section and kept only as the design ideas handed to the kit thread** (the corridor sizes, door placement and hazard families in them are input for the kit thread, not claims).

**Gap, said plainly:** this step had no shell, so it could not fetch main and did not read the kit plan or main's D194 text. The rules below come from the coordinator's summary of them. Before step 2, the implementer (or the orchestrator) reads M4 and M5 and maps each of H1 to H6 onto one of the four families below by its `kind` in `foundry.json`. A hazard that fits no family goes to the kit thread as a question; the implementer does not invent rules for it.

**D194 is Accepted** (kr0, 2026-11-23, with the option "hazards crush drones": the stack topple and the plate drop also kill drones flying under 20 m). The accepted wording is on main and was not read here (no shell); the drop rule below carries the drone clause.

#### Player moment

The truck grinds down a 24 m steel street with hall fronts close on both sides. You know where the State comes from: a red-framed door 50 m ahead rattles up and a roof hatch blinks. You don't trade shots with the swarm at the door. You shoot the ladle's latch and slag floods the mouth as the walkers step out. At each of D194's chokes there is one hazard worth saving for the moment the drop is in it. Each fires once, so spending it is a choice. Solo, the hazards buy you the time a second gun would.

#### Fun criteria (game-feel grades; verifier measures)

1. **Solo winnable:** round 1 criterion 1 stands. The QA ace, seeds 4 to 13, honest armour, with "hazard hands" (it fires a hazard when 3 or more enemies are in its area): reaches checkpoint 2 in at least 6 of 10 and delivers 2 to 8 of 10. Without hazard hands it delivers at least 2 fewer.
2. **Duo:** never harder than solo. The scripted pair delivers at most 9 of 10.
3. **Known directions:** every leg walker spawns within 6 m of a door mouth. In game-feel's capture review, a pilot facing ahead sees the lit door or hatch before 8 of 10 drops open.
4. **Hazards are tools:** on the ace's delivered runs, hazard kills are 15 to 40% of route kills, at least 4 of the 6 hazards fire per run, and a hazard kills the pilot who fired it in at most 1 of 10 runs.
5. **Tight, not cramped:** a mech passes the truck on either side in every 24 m stretch, and at every 16 m choke (scripted). No walker sits stuck behind the truck in a choke for more than 5 s (no softlock). Capture each choke mid-fight with 8 or more enemies on screen.
6. **Length and clock:** the route is unchanged, so 1b's targets stand: a delivered solo run takes 10 to 12 min, and the ace reaches the dock with 0:30 to 1:30 on the clock.
7. **Readable:** every armed hazard reads at 40 m (its trigger lamp and floor footprint), and every trip gives at least 1.0 s of telegraph before anything is hurt.
8. **Verdict:** game-feel not `block`, with fair and readable both at least 1. One hand-played solo run and one duo run with truck god off.

#### D183's beats on D194's lane (gameplay requirements; mismatches are questions for the kit thread)

| Beat | Gameplay needs from the map | Pressure (who comes, from where) |
| --- | --- | --- |
| Depot | Unchanged | None until the clock starts |
| Weigh-gate (minor) | A 16 m choke at or just past the truck spot. The capture ring stays 30 to 45 m from the truck (F4) | 1b's garrison on its posts, plus one drop from the nearest door beyond the choke |
| Furnace gate (checkpoint 1) | The covered bay (D183 (4)). The console 29 to 31 m away. A choke on the bay's far mouth, so the response drones and walkers come from one side | 1b's garrison; the response drones launch from the furnace hall's hatch; `SoloGateRespEnd` 1 as built. The 1b sweep's pilot-killer leg: the 24 m lane and one front are the fix, no number changes before the sweep |
| Rail crossing (minor) plus barricade | Rail band across the lane; the signal box ring 30 to 45 m away | Half-waves out of a door at the spur mouth, never across the open band from both sides |
| Checkpoint 2 | The held ring off the lane inside the plaza; the plaza's entries are chokes; the sniper perch with a lane onto the ring | The heavier garrison (1b) from the plaza's doors; the sniper |
| Act 3 (about 3:30) and its two markers | Doors along the leg | Each marker's drop is led by a clamper from the door nearest `ClampAhead` (60 m solo, 40 m duo) |
| Dock (checkpoint 3) | Walled bay, two gates, crane deck. **Clash:** D183 (5) puts the perch over the truck (kr0's own desk answer); M4 moves it off the truck. Asked of kr0 (`q-convoy-dock-perch`); until kr0 answers, the sim keeps "a pilot on the deck counts as with the truck" only while the deck stands within `PayDy` and 12 m of the truck | 1b's gate picker, unchanged |

**Truck path.** The route, `TruckAt` and speed are unchanged. In a 24 m street the truck band (8 m) has 8 m margins, so the 12 m ring covers the street wall to wall when a pilot is level with the truck. In a 16 m choke the margins are 4 m: a mech (3.1 m) passes the truck and a walker (5.2 m) does not. A walker blocked by the truck's box re-paths or hits the truck, and the test above pins that it never stalls.

#### Spawn doors (GDD-D195 (1), Proposed)

The doors come from `foundry.json` (the kit thread places them; field list below). A leg's walkers, its clamper and the Elite come out of the doors whose route metre is 30 to 120 m ahead of the truck: the nearest first, then alternating. Riot drones launch from the hatch over the chosen door. If no door is in that band, the next door ahead is used. Garrisons stay on their authored posts. Before the dock, nothing spawns behind the truck. A door that a drop hazard has shut is skipped. Counts and timings are unchanged from rounds 1 and 1b; only the place changes. Code goes in a new `Sim/RaidConvoyDoors.cs`, and `spawnAhead` and the act drops call it.

#### Clock

The route is unchanged, so 1b's clock stands: start 3:00, cap 5:00, stop add 1:30, markers 1:00 solo and 0:50 duo, dock 2:30. The tighter lane changes the fights, not the distance. After M4 lands, the verifier re-derives the leg medians and moves the adds in 5 s steps, in 1b's tuning order, under kr0's go to tune.

#### Hazard rules (GDD-D195 (2); the sim; they replace M5's draft table)

**Common to all six:**
- **Trigger.** A pilot's hits on the hazard's trigger box (primary, heavy or splash) deal `HazardTripHp` 40, about a one-second burst, so one stray round never trips it. Enemy fire and other hazards never count.
- **Credit and pay.** The pilot who dealt the last of the 40 is `By`, and each kill is a collapse kill credited to them, as slag pools are (GDD-D165).
- **One shot.** A hazard fires once, then stays spent: its prop is wrecked and its lamp dark.
- **Telegraph.** `HazardTell` 1.2 s from the trip to the first damage. The floor footprint is drawn from the start whenever a pilot is within 60 m.
- **The truck is never hurt,** and neither is a clamp on it. The kit data must keep every drop rect and burst disc off the truck lane band, and a test pins that.
- **Determinism.** No RNG and no trig. Damage is pulsed every 0.5 s as pools are. The state is hashed only once a hazard has been tripped (as `HashHazards`).
- **Knobs.** Appended to `MissionTune`'s Convoy race block, so the wire count changes and the protocol bumps.

| Family (`kind`) | Effect after the tell | Enemies | Mechs | Notes |
| --- | --- | --- | --- | --- |
| `pour` (slag ladle, vat) | A pool over the data's area rect for 8 s (one `SlagPool` per rect, through a small `PourAt(rect, y, by)` helper in `Sim/RaidHazards.cs`) | Ground enemies 25 a second | 10 a second and +8 heat a second | D165's numbers; drones are untouched |
| `drop` (crane jib, chimney, pipe bridge) | Everything in the fall rect is hit once. If the data names a door, that door is shut for the rest of the mission. If the data marks `blocks`, the fallen piece stands as solid rubble (nav rebuilt once, at the landing tick) | 600 to every ground enemy (walkers, the clamper, the Elite). **Drones flying under 20 m over the rect are killed outright** (kr0 accepted D194 with "hazards crush drones": the stack topple and the plate drop; we apply it to every `drop`) | 60, and shoved 8 m out of the rect | The rect must never cross the truck lane band |
| `burst` (tank, transformer) | A blast disc of radius r from the data (default 10 m) | 300 at the centre falling linearly to 150 at the edge | 40 at most, same falloff | One tick |
| `live` (rail, cable) | The data's band is live for 6 s | Ground enemies on it 40 a second | 15 a second and +10 heat a second while grounded; none when more than 1 m up | Drones are untouched |

**Events for the juicer and the kit thread's props** (appended to `HlEvents`, never renumbered):
- `HazardTripped(id, by, kind, tellTicks)`: the prop starts its tell.
- `HazardFire(id)`: the prop tips, falls, bursts or goes live.
- `HazardEnd(id)`: the pool cools or the band dies.
- `DoorOpen(door, kind)`: walker or hatch.
- `DoorShut(door, by hazard id)`.
- Views also read `Raid.Hazards[i].State/T` and `Raid.Doors[i]`.

**Fields we need in `foundry.json`** (exposed by the kit thread's loader on `FoundryLevel` as typed arrays; the sim reads them at raid start and hashes what it reads):
- **Per hazard:** `id`, `kind` (`pour|drop|burst|live`), `stop` (the leg it serves), `trigger {x,y,z,w,h,d}`, and the area for its kind: `rects [{x0,z0,x1,z1,y}]` for pour, drop and live, or `disc {x,y,z,r}` for burst. A drop may add `door` (an id) and `blocks` (bool).
- **Per door:** `id`, `x,y,z`, `facing`, `mouth {x0,z0,x1,z1}`, `hatchY`, `routeM` (or let the sim compute it).
- **The dock:** `deck {x,y,z,halfX,halfZ}`, `gates [rect]`, and the gate spawn fallbacks (as 1b's `DockGateSpawn`).

#### Dev mode: truck god

As drafted below ("Dev mode: the truck takes no damage"). It is independent of the map and ships first.

#### Files (paths under `unity/Assets/Hardlight/`; none overlaps the kit thread)

**Implementer:**
- `Sim/RaidDev.cs` (`TruckGod`)
- `Sim/RaidConvoy.cs` (truck damage guard, deck rule)
- `Sim/RaidConvoyStops.cs`, `Sim/RaidConvoyRace.cs` (door calls)
- new `Sim/RaidConvoyDoors.cs`
- new `Sim/RaidConvoyHazards.cs`
- `Sim/RaidHazards.cs` (the `PourAt` helper only; the hazards row on the BOARD released it)
- `Sim/HlEvents.cs` (appended)
- `Sim/MissionTune.cs` (race block, appended)
- `Net/HlBuild.cs` (protocol line, at push)
- `Dev/{DevConsole,DevConsole.Setup,DevConsole.Complete,DevScenario}.cs`
- `Tests/ConvoyBot.cs`, `Tests/QA/{QaOpPilot,QaConvoyFunProbe}.cs`
- new `Tests/{HardlightTruckGodTests,HardlightConvoyDoorTests,HardlightConvoyHazardTests,HardlightConvoyChokeTests}.cs`
- the Convoy suites' coordinates, once M4 moves things
- spec lines (`hardlight.md` Convoy race and dev console) and `hardlight-tdd.md` sections 7 and 10

**Not touched (the kit thread's):** `Gen/*`, `foundry.json`, `DistrictProfile`, `FoundryGen`, `ConvoyLevel`, `Runtime/Dressing/Kit/*`, the hazard prop scripts, `hardlight-tdd.md` section 4's map lines.

**Juicer:**
- `Runtime/MissionViews/ConvoyView.cs` (door lamps and hatch blinks, the trip keycap)
- `Runtime/HlHud.cs` (`DevNames` line only)
- `Runtime/Ui/RaceRadio.cs` and `Resources/Text/krew-race-comms.json` (door and hazard calls)
- `Runtime/Feel/RaceCues.cs`
- new `Runtime/Feel/ConvoyHazardTells.cs`: floor footprints, tell rings and the trigger lamp highlight, never the props themselves. If the kit thread's props already draw footprints, this file shrinks to the keycap and the HUD.
- new `Runtime/Feel/Tests/HardlightConvoyHazardFeelTests.cs`

#### Build order (push each step as it compiles; one review round)

| Step | Waits on | What |
| --- | --- | --- |
| 1 | **Nothing; ships now** | Truck god: flag, `DevOps` bit 32, damage guard, console and scenario, `HardlightTruckGodTests`; the juicer's `DevNames` line. Protocol main + 1 |
| 2 | The kit slice that makes a Convoy load the authored map, then **M4** | Retarget the Convoy suites to the new coordinates; truck path and choke tests (`HardlightConvoyChokeTests`); the dock deck rule as kr0 answers. FoundryConvoyPair re-records once with a cause line |
| 3 | Door records in `foundry.json` (M4, or whichever slice the kit thread names) | `RaidConvoyDoors.cs`, `DoorOpen`/`DoorShut`, `HardlightConvoyDoorTests`. Push |
| 4 | Sim can start on test fixtures now; wiring waits on **M5**'s trigger spots | `RaidConvoyHazards.cs`, knobs, events, `HardlightConvoyHazardTests`, the QA ace's hazard hands. Protocol + 1 |
| 5 | Steps 3 and 4 (events) | Juicer views, radio and cues. The kit thread's props read the same events |
| 6 | | Reviewer (one pass) and one fix pass |
| 7 | | Verifier: the sweep (ace with and without hazard hands; acegod with `truckgod`; the pair), captures and hand runs; then game-feel build mode |

#### Tests (scoped `npm run utest -- --changed`; `--final` once)

- **Truck god:** see the draft below.
- **Doors:** every leg walker within 6 m of a door mouth 30 to 120 m ahead; drones at the hatch; the solo clamper from the door nearest 60 m ahead; shut doors skipped; nothing behind the truck before the dock.
- **Hazards, per family:**
  - Below 40 trip HP it does not trip.
  - Tripped, it waits 1.2 s before damage.
  - It hits the right area with the numbers above.
  - The truck and a clamp are untouched.
  - Enemy fire never trips it.
  - It is one shot.
  - A drop shuts its door; a `blocks` drop rebuilds nav once.
  - A drop kills a riot drone flying 19 m over its rect, and does not touch one at 21 m or one outside the rect (D194 "hazards crush drones", the stack topple and the plate drop).
  - Kills are credited to `By`.
- **Hazard data (on the real map):** each M5 record maps to a family. Drop rects and burst discs miss the truck lane band and every ring.
- **Co-op and hashing:** host and replay hash equal for a trip; an untouched raid hashes as with no hazards.
- **Chokes:** a mech passes the truck at every choke; no walker stalls more than 5 s.
- **Pins:** same seed, same hash.
- **Must not move:** every non-Convoy pin. If one does: stop and report.

#### Questions

For kr0 (desk; one item each):
- `q-convoy-dock-perch`, the D183 (5) vs M4 clash.
- `q-convoy-hazard-mechs`
- `q-convoy-spawn-doors`
- `q-convoy-weigh-door`

For the kit thread (not kr0; the orchestrator passes them on):
- **K1:** Which slice adds the doors, with the fields above?
- **K2:** The `kind` of each of H1 to H6. Does any fit none of pour, drop, burst, live?
- **K3:** Keep every drop rect and burst disc off the 8 m truck band and the stop rings.
- **K4:** Why the dock perch moved off the truck (camera, crane geometry?). kr0's answer decides.
- **K5:** Is there a 16 m choke at or just past each beat in the table above?
- **K6:** The id clash. Branch `Metr0niks-district-c` (Undercity pass C) also writes a GDD-D194 (the Undercity at 768 x 512 m); one of the two must renumber when it lands.

#### Specialists

- **game-feel:** plan mode now; build mode is the gate.
- **exploit-hunter:** plan mode now. Look at hazard kills paying out, a drop shutting a door that a garrison or the dock needs, truck god leaking into a banked run, and a deck camp if the perch moves; build mode after step 4.
- **narrative-consistency:** none.

---

*Pre-split draft (superseded where the section above says so):*

Rule row (draft id, now GDD-D195): the authored map, the corridor and the hazards are kr0's ask; the numbers, the spawn doors and the shorter acts 1 and 2 are Proposed, built for play as D176 was. Beats kept from [GDD-D183](../../decisions/gdd-decisions.md): depot, weigh-gate (minor), checkpoint 1 the furnace gate (covered bay, console at 30 m), rail crossing (minor) and barricade, checkpoint 2 (held ring), act 3 about 3:20 with two markers, checkpoint 3 the walled dock with two gates and the crane deck. No fork, no bail-out ([GDD-D182](../../decisions/gdd-decisions.md)), delivered truck safe ([GDD-D175](../../decisions/gdd-decisions.md)). Rules: GDD The campaign (Convoy); spec `design/prototypes/hardlight.md` (Convoy race); TDD `design/prototypes/hardlight-tdd.md` sections 4 (Foundry Belt technical rules), 7 (netcode), 10 (testing); TDD-D52 (voxels are the truth, the kit is a view). Map practice: `research/2026-11-21-mech-map-camera-guide.md` (Tactical Walker street 12 to 18 m, 12 m headroom, jet apex about 15 m, chamfered corners), `design/city-planning.md` sections 2 (every edge built, never a dead end), 12, 13. Art: ASSET-079 and ASSET-081 kit set f, ASSET-085 landmarks (`ladle-gantry`, `state-booth`), ASSET-094 ground (`buffer-stop`, `bollard`, `loading-ramp`), ASSET-095 pipes (`pipe-bridge`, `pipe-rack-*`), ASSET-096 conveyor (`conveyor-gallery`, `transfer-tower`), ASSET-097 cranes (`portal-crane`, `portal-crane-jib`, `yard-gantry`), ASSET-098 works, ASSET-099 props (`bund-wall`, `height-gate`, `transformer`, `yard-mast-*`, `tank-car`), ASSET-102 kitbash (kr0's kit). RAG ids are from reading the specs and piece tables; `lore:ask` / `art:find` were not run in this step (no shell).

**Why round 1b failed, in one line:** the route ran round a 600 x 480 m generated district on 24 to 32 m streets with plazas, so enemies came from every side, the pilot fought in the open and died on the furnace leg (honest ace 3 of 10 to checkpoint 2, 0 of 10 delivered). Round 2 closes the space instead of tuning numbers.

### Player moment

The truck grinds down a steel canyon 20 m wide; walls and hall fronts close on both sides, and you always know where the State comes from: a red-framed roller door 50 m ahead rattles up, a roof hatch blinks. You do not trade shots with the swarm at the door: you shoot the ladle's latch overhead and a sheet of slag floods the mouth as the walkers step out. At the rail crossing you smash the breaker box with your heavy and the rails crackle under the walkers crossing the tracks while you hold the signal box ring. At checkpoint 2 one pilot holds the ring while the other holds E on the crane lever; the jib comes down on the north door, crushes what is in it, and that door stays shut. Solo, the same tools buy you the time a second gun would.

### Fun criteria (game-feel grades; verifier measures)

1. **Solo winnable (round 1 criterion 1 stands):** QA ace, seeds 4 to 13, honest armour, with "hazard hands" (fires a hazard when 3 or more enemies are inside its area): reaches checkpoint 2 in at least 6 of 10, delivers 2 to 8 of 10. The same ace with no hazard hands delivers at least 2 fewer than with them (hazards must matter).
2. **Duo never harder than solo; the scripted pair delivers at most 9 of 10** (round 1 criterion 2).
3. **Known directions:** every walker that spawns on a leg spawns within 6 m of a door mouth; game-feel's capture review: on each leg a pilot facing ahead sees where the next drop comes from (lit door or hatch) before it opens, in at least 8 of 10 drops.
4. **Hazards are tools, not autopilot:** in the ace's delivered runs, hazard kills are 15 to 40% of route kills (floor: they matter; ceiling: they do not replace shooting); each hazard kind fires at least once a run; no hazard kills the pilot who fired it in more than 1 of 10 runs.
5. **Tight, not cramped:** no stumble on the truck's flank (a mech passes the truck on either side in every 20 m stretch, scripted); the chase lens never sits inside a wall for more than 0.5 s on the route (camera probe, captured); a capture of each chokepoint mid-fight with 8 or more enemies on screen.
6. **Length:** delivered solo 9 to 11 min (median), act 3 rolling 3:10 to 3:30; clock checks of round 1 criterion 3 (dock margin 0:30 to 1:30 for the ace) re-derived from the new leg times.
7. **Readable:** every armed hazard reads at 40 m in the Foundry light (lamp and floor footprint); every trigger has at least 1.0 s of telegraph before it hurts anything; a capture of each.
8. **Game-feel verdict** not `block`; fair and readable at least 1; hand-played solo and duo runs (truck god off) before Done.

### The map (authored, fixed; no generation)

One map, `ConvoyYard`, used by every Convoy in the Foundry Belt (op 2; later ops' Convoys get their own authored maps). It is data, not a generator: a table of boxes, stops, doors, perches, cover niches and hazards in a new `Gen/ConvoyMapData.cs`, built into voxels by a new pure `Gen/ConvoyMap.cs` (integer metres, no RNG, no engine types). The seed still drives the sim (drops, garrisons, clamps); it never changes the map. Map 380 x 260 x 64 m (the Foundry grid is 600 x 480 x 96), so the level also builds and meshes faster.

**Sizes (GDD-D194 (2)):** corridor 20 m wall to wall (truck lane 8 m in the middle, 6 m mech margin each side, so a pilot anywhere abreast of the truck is inside its 12 m ring); chokepoints 16 m (4 m margins: a mech still passes the truck); 12 m clear headroom over every corridor cell, 13 m under the covered bay, the tunnel and the crane deck; walls 8 m (yard walls with a 3 m catwalk on top) or 16 to 24 m (hall fronts in kit set f); outer corners chamfered 8 m (two 4 m bays, camera guide 3.3), route fillets R 12; no straight run of corridor longer than 120 m without a gate, tunnel or turn; every map edge is a hall back or a tunnel portal, never an open end (city-planning section 2).

**Top-down sketch** (north up, 20 m per character; `.` corridor, `#` halls and walls, `S` depot yard, `k` minor stop truck spot, `K` checkpoint truck spot, `r` a stop's ring, `c` the furnace console, `G` a gate (choke), `Z` the barricade, `T` the conveyor tunnel, `~` slag channel, `B` the slag bridge, `=` rail, `M` route marker, `L` slag ladle, `C` crane drop, `R` rail breaker box, `X` dock bay, `Q` quay):

```
 x:  0   40   80  120  160  200  240  280  320  360 380
z260 ###################
z240 ######~~###..MC..##    G: act 3 east leg (z 230), marker 2, crane C2 over door D13
z220 ######~~###.####.##    F: north leg (x 230)          H: dock approach (x 330)
z200 ##..M.BBL...####.#Q    E: act 3 north leg (z 190): marker 1, slag bridge, ladle L2, bridge head gate
z180 ##T###~~#######XGXQ    D: tunnel under the conveyor gallery (x 50, z 140-180); dock north gate
z160 ##T###~~#######XKGQ    dock truck spot (330, 150), east gate onto the quay
z140 ##.###.C.######XXXQ    checkpoint 2 yard (x 126-174, z 90-140): crane C1 over its north door D7
z120 ##....G.K.Z..#####Q    C: act 2/3 west leg (z 110): checkpoint 2 (160, 110), barricade (215, 110)
z100 ######r..###=R====#    checkpoint 2 ring (134, 93); rail band (z 80-96) and spur east; breaker R1
z 80 ############kr#####    rail crossing truck spot (250, 62); signal box ring (280, 60)
z 60 SSS#######c#.D#####    furnace console (205, 56); B: north leg (x 250); door D4
z 40 SSS.kG...K.L.######    A: act 1 (z 30): weigh-gate (96, 30) and gate wall (x 100), furnace bay (178-202), ladle L1
z 20 SSS###r############    weigh-gate ring (135, 14) in the scale yard
```

**Route** (centreline, right-angle corners, fillet R 12): (30, 30) depot, east to (250, 30), north to (250, 110), west to (50, 110), north to (50, 190), east to (230, 190), north to (230, 230), east to (330, 230), south to (330, 150) the dock. About **980 m** (round 1b 1,185 m): act 1 160 m, act 2 230 m, act 3 590 m (3:17 rolling at 3 m/s).

| # | Stop | Truck spot | Kind, ring or console | Chokepoint and cover |
| --- | --- | --- | --- | --- |
| 0 | depot | (30, 30) | Depot (Krew yard 60 x 60, walled, the insertion pad inside) | yard gate 16 m onto A |
| 1 | weigh-gate | (96, 30) | Capture, ring r 8 at (135, 14) in the scale yard off the south wall (38 m) | **choke 1:** a 4 m State wall across A with a 16 m gate at x 100 (`state-booth`, `height-gate`); the scale yard is a 30 x 16 m side bay |
| 2 | furnace gate (checkpoint 1) | (190, 30) | CraneGate; console at (205, 56) in a north side bay, 30 m | **choke 2:** covered bay 24 m long (roof underside 13 m, wall on the south side), crane hook east of it; ladle **L1** over the corridor corner apron at x 228 to 248 |
| 3 | rail crossing | (250, 62) | RailCrossing; signal box ring r 8 at (280, 60) in an east side bay (30 m); the train runs on the band z 80 to 96 from the east edge's tunnel portal to a `buffer-stop` at x 236 | level crossing; breaker box **R1** at (266, 100); the stop's half-waves come off the spur mouth (door D5, x 300) |
| - | barricade | (215, 110) | as built (350 solo / 700 duo) | |
| 4 | checkpoint 2 | (160, 110) | Checkpoint ring r 8 at (134, 93), 31 m, inside the yard; sniper perch on the hall roof south of the yard (20 m) with a lane onto the ring | **choke 3:** the yard (48 x 50, 8 m walls with catwalks) with 16 m gates east (x 174) and west (x 126); crane **C1** lever at (150, 100), jib over door D7 (150, 140) |
| 5, 6 | markers 1 and 2 | (90, 190), (270, 230) | route markers (`RaceMarkStops`) | |
| - | tunnel | x 50, z 140 to 180 | under the conveyor gallery (deck top 14 m: a jet perch) | covered stretch |
| - | slag bridge | x 120 to 160 on z 190 | a 20 m deck over the slag channel (x 124 to 156, floor 6 m down, cooled crust: a mech that falls in jets out); bridge head gate at x 160 to 166 | **choke 4:** the bridge and its head gate; ladle **L2** over the bridge's east end |
| 7 | dock (checkpoint 3) | (330, 150) | Dock: walled bay x 306 to 354, z 120 to 180, 6 m walls, crane deck 11 m over the truck (as 1b); gates north (route) and east (quay) | **choke 5:** the two dock gates; door D13 and crane **C2** on the east leg before it |

Stop indices: the sim's stop list is 8 entries (0 to 7 above, markers as stops 5 and 6 skipped like today's); `StopKinds`, `StopNames`, `TruckAt`, `ControlAt`, `StopPlaza` come from the map data, so `RaidConvoy*` keep reading the profile. The skipped plate store, refuel, slag spill and quay gate stops go (no spot on this map).

**Cover:** a niche every 60 to 80 m on straight corridor, alternating sides: the wall steps back 4 m for 12 m and a `bund-wall` block (12 m long, 1.5 m thick, 4 m tall) stands at 8.5 to 10 m off the centreline, so a pilot behind it is inside the ring and a mech fits behind it (4 m to the niche wall); none in a chokepoint, on the rail band or a hazard area. Plaza cover: two blocks at the furnace bay mouth, two in the checkpoint 2 yard (1b's four).

**Flanks:** yard-wall catwalks 3 m wide on 8 m walls (act 1 south wall x 110 to 170, the rail crossing's east side, the checkpoint 2 yard, act 3 north leg x 60 to 110, the east leg's south wall), the tunnel's gallery deck (14 m) and the crane deck. Jets reach all of them (8 m rise, apex about 15 m); walkers cannot (no ramp), drones and snipers can. A pilot on a catwalk is 10 to 13 m off the centreline: in the ring only when level with the truck (2D distance, as today).

**Spawn doors (GDD-D194 (3), Proposed):** 13 doors (8 m State roller doors with a red frame lamp, `bay-loading-door` skinned State) and a roof hatch over each. D1 (70, 40) N, D2 (140, 20) S, D3 (215, 40) N, D4 (260, 50) E, D5 spur mouth (300, 88), D6 (230, 120) N, D7 checkpoint 2 north (150, 140), D8 (90, 100) S, D9 (60, 160) E in the tunnel, D10 (100, 200) N, D11 bridge head (172, 180) S, D12 (240, 210) E, D13 (290, 220) S; the dock's two gates keep 1b's picker. A leg's drops (walkers, clamper, Elite) come out of the doors whose route metre is 30 to 120 m ahead of the truck, nearest first then alternating; riot drones launch from the hatch over the chosen door. A door a crane has shut is skipped. Garrisons stand on authored posts as today (`MissionLayout` marks from the map data). Before the dock nothing spawns behind the truck.

### Hazards (GDD-D194 (4); sim, deterministic, no RNG)

All three hit enemies hard, mechs lightly, **never the truck** (and never a clamp on it). A kill is a collapse kill credited to the pilot who fired the hazard (as slag pools today, GDD-D165), so it pays and counts as that pilot's. Each is a sim object (`ConvoyHazard`: kind, area, state, timer, by) in a new `Sim/RaidConvoyHazards.cs`, hashed only once one has been fired (as `HashHazards`), so an untouched raid hashes the same.

| Hazard | Where | Trigger | Telegraph | Area and effect | Rearm |
| --- | --- | --- | --- | --- | --- |
| **Slag ladle** (L1, L2) | L1 over the furnace gate's east apron (corridor corner, x 228 to 248), where the furnace drop's walkers come in from D3 and D4; L2 over the slag bridge's east end, in front of door D11 | **Shot:** any pilot's hit on the ladle's latch (a 2 x 2 x 2 m box target 10 m up on the gantry, hit like a board: primary, heavy or splash). Enemy fire never trips it | Armed: the ladle glows amber and a hazard-yellow dashed footprint shows on the floor whenever a pilot is within 60 m. Fired: 1.2 s tip (creak, stream), then the pool | A pool 20 m across the corridor x 10 m along it, 8 s: ground enemies 25 a second, mechs 10 a second and +8 heat a second (D165's numbers), riot drones untouched, the truck untouched | 45 s after the pool ends (a fresh ladle swings in; the glow returns) |
| **Crane drop** (C1, C2) | C1: the checkpoint 2 yard, jib over door D7's mouth; C2: the east leg, jib over door D13's mouth | **E:** hold E 1.5 s at the release lever (4 m; same hold as the furnace console; letting go keeps the progress; two pilots do not stack) | 2.0 s creak: a red beacon spins on the crane, a siren, and the fall rectangle is drawn red-dashed on the floor | A fall rect 36 x 10 m across the door's mouth, never over the truck lane band: everything in it takes 600 (walkers, the clamper, the Elite; drones under 10 m), a mech takes 60 and is shoved 8 m out of the rect; the jib stays as rubble cover and **the door is shut for the rest of the mission** | One shot |
| **Live rail** (R1) | The rail crossing: the rail band z 80 to 96 across the corridor (x 240 to 260) and the spur to its mouth (x 260 to 300), where the stop's half-waves cross | **Heavy:** a heavy-arm hit on the breaker box at (266, 100) (the Breaker's strike or pile bunker, a mag-winch launch; primary fire does nothing) | Armed: box lamp white. Fired: 1.0 s of arcs crawling down the rails (white and hazard yellow, never cyan), then live | 6 s live: ground enemies on the band 40 a second, a grounded mech on it 15 a second and +10 heat a second (airborne, more than 1 m up: none), drones untouched, the truck untouched | 30 s after it goes dead |

Knobs are appended to `MissionTune`'s Convoy race block (values above; names `Ladle*`, `Crane*`, `Rail*`), so a sweep can move them; wire count changes, protocol bump. Not built: steam (GDD-D163 dropped it); hazards on Sabotage or the Uplink; a hazard that hurts the truck.

### Dev mode: the truck takes no damage

Console `truckgod on|off` (also `set truckgod on` before a run, and `"truckgod": true` in a `Dev/Scenarios/*.json` flags block and the QA probe), off by default and off in normal play. `DevFlags.TruckGod` (sim): `hitTruck` and every truck damage path leave the armour unchanged; clamps still bolt and stop the truck, the clock still runs, so a playtest agent still meets every beat. Co-op: `DevOps.TruckGod = 32` rides the host's input like `god`. Hashed only when on (`if (TruckGod) h.U(0xDE9)`, appended, so every existing hash stays). Taints the raid as `god` does (`Taint.SoloRaid`: banks nothing). The HUD's dev line names it ("truck god"). Spec line in `design/prototypes/hardlight.md` (dev console), not the GDD.

### What happens to the generator, goldens and tests

- **Bypassed, not deleted (this round):** `District`'s constructor takes the raid kind; a Convoy on `ProfileId.FoundryBelt` builds `ConvoyMap.Build(alert)` instead of `FoundryGen.Generate`. Sabotage and the Uplink keep the generated Foundry, untouched, so **no Foundry Strike or Uplink pin moves**. `ConvoyLevel.cs` (1b's bay, dock and cover voxels) and the Convoy route in `DistrictProfile.Foundry` stay in the generated district for now (removing them moves every Foundry pin); they go when kr0's next authored maps replace the generated Foundry (`design/proposals.md`). Retired for the Convoy: `MissionSites`' Convoy legs and ambush pockets on the generated map, `QuayBerth`, the four skipped stops.
- **Profile:** `DistrictProfile.ConvoyYard` (a new factory, its own block in `DistrictProfile.cs`) carries the Convoy fields (route, stops, rings, dock, gates, deck, cover) from `ConvoyMapData`; `Level.Profile` stays `FoundryBelt` (looks, lights, roster, pay), `Level.Foundry.Profile` is `ConvoyYard`. `FoundryLevel` gains the map's boxes, doors, hazards and catwalks (unhashed view data; the sim hashes what it reads).
- **Goldens:** FoundryConvoyPair and the Convoy pair replays re-record once per sim step, each with the cause line "Round 2 step n: authored Convoy map (GDD-D194), protocol N". Must not move: Level1Solo, Level1SoloWithElite, Level3Pair, DeckJuggernaut, ScriptedWave5, TandemRevivePair and every Foundry Strike and Uplink pin; if one does, stop and report. New pin: the map's grid hash.
- **Protocol:** each sim step pushes at main + 1 (main is 54 at this writing; re-read `Net/HlBuild.cs` right before each push).
- **Tests that pinned the generated route** (FunR1b bay, dock, cover; Convoy stop spots; truck body spots; garrison spots) move to the map's coordinates; the 1b `ConvoyLevel` gen tests stay as they are (the generated district still builds it).

### Files (paths under `unity/Assets/Hardlight/`; implementer and juicer never share one)

- **Implementer (Sim, Gen, Dev, Tests):** new `Gen/ConvoyMap.cs`, `Gen/ConvoyMapData.cs`, `Gen/Tests/ConvoyMapTests.cs`; `Gen/DistrictProfile.cs` (`ConvoyYard` block only); `Gen/FoundryGen.cs` (`FoundryLevel` fields only); `Sim/District.cs` (constructor switch); `Sim/Raid.cs` (line 226: pass `Spec.Kind`); `Sim/RaidConvoy.cs`, `Sim/RaidConvoyStops.cs`, `Sim/RaidConvoyRace.cs` (doors); new `Sim/RaidConvoyHazards.cs`; `Sim/HlEvents.cs` (appended events `HazardArmed`, `HazardFire`, `HazardLive`, `HazardEnd`, `DoorOpen`, `DoorShut`); `Sim/MissionTune.cs` (race block, appended); `Sim/RaidDev.cs` (`TruckGod`); `Net/HlBuild.cs`; `Dev/{DevConsole,DevConsole.Setup,DevConsole.Complete,DevScenario,DevChecks}.cs`; `Tests/ConvoyBot.cs`, `Tests/QA/{QaOpPilot,QaConvoyFunProbe}.cs`; new `Tests/{HardlightConvoyMapRaidTests,HardlightConvoyDoorTests,HardlightConvoyHazardTests,HardlightTruckGodTests}.cs`; the Convoy suites and protocol pins named below; spec and TDD lines (`hardlight.md` Convoy race and dev console; `hardlight-tdd.md` sections 4, 7, 10).
- **Juicer and tech-artist (Runtime, Shaders, audio):** new `Runtime/Dressing/Kit/ConvoyMapDressing.cs` (kit pieces on the map's boxes: set f hall fronts and piers, sawtooth roofs, `bund-wall` cover, `state-booth` and `height-gate` at the weigh-gate, `ladle-gantry` at L1 and L2, `portal-crane` and jib at C1 and C2, `conveyor-gallery` over the tunnel, `yard-gantry` as the dock deck, `pipe-bridge` and `pipe-rack-*` over corridor stretches above 12 m, `buffer-stop` and `transformer` at the rail, `yard-mast-*` lights; kr0's kitbash ASSET-102 for roof clutter and the Krew depot); `Runtime/DistrictView.Kit.cs` (skip the generated kit when the level is the map: one hook); `Runtime/Dressing/Kit/ConvoyLevelDressing.cs` (not drawn on the map); new `Runtime/Feel/ConvoyHazardFx.cs` (armed glow, footprints, tip, pour, creak, beacon, fall, arcs) and `Runtime/Feel/Tests/HardlightConvoyHazardFeelTests.cs`; `Runtime/MissionViews/ConvoyView.cs` (door lamps and hatch blinks from `DoorOpen`; E keycap at the crane lever; a SHOOT keycap on an armed ladle latch within 40 m); `Runtime/MissionHud.cs` (none unless a chip is needed); `Runtime/HlHud.cs` (`DevNames` line only); `Runtime/Ui/RaceRadio.cs` and `Resources/Text/krew-race-comms.json` (Dz33: "Ladle overhead. Drop it on them." the first time a pilot nears an armed hazard; "Door's opening, ahead left." on a door; plain words until the lore-writer's draft); `Runtime/Feel/RaceCues.cs` (creak, pour, siren, arc hum).

### Build order (push each step to main as soon as it compiles and its scoped tests pass; one review round for the whole round)

1. **Truck god** (implementer, small): `DevFlags.TruckGod`, `DevOps` bit 32, the truck damage guard, console, setup key, scenario flag, `HardlightTruckGodTests`; juicer's one `DevNames` line rides with it or follows. Protocol main + 1. Push. Playtest agents can use it from here.
2. **The map, plain** (implementer): `ConvoyMapData`, `ConvoyMap`, `ConvoyYard`, the `District` switch, map-authored mission marks (posts, sniper perches, garrison spots, dock gate spawns), `ConvoyMapTests`, `HardlightConvoyMapRaidTests`, the Convoy suites retargeted, FoundryConvoyPair re-recorded. The voxel mesher draws it in Ink colours: playable. Protocol + 1. Push.
3. **Spawn doors** (implementer): the door picker for drops, clampers and the Elite; `DoorOpen`/`DoorShut` events; `HardlightConvoyDoorTests`. Push.
4. **Hazards** (implementer): `RaidConvoyHazards.cs`, the knobs, events, `HardlightConvoyHazardTests`, the QA ace's hazard hands. Protocol + 1. Push.
5. **Views** (juicer, in parallel from step 2 for dressing, step 4 for hazard fx; tech-artist reviews the look): `ConvoyMapDressing`, `ConvoyHazardFx`, door lamps, keycaps, radio, cues. Plain view first: art never blocks.
6. **Reviewer** (one pass over steps 1 to 5), one fix pass.
7. **Verifier:** the stepped sweep on seeds 4 to 13 (ace with and without hazard hands, acegod with `truckgod`, the pair), captures for criteria 3, 5, 7, the hand-played runs; evidence to game-feel (build mode).

### Tests (EditMode through `npm run utest -- --changed`; `--final` once at the round's last check)

- **`ConvoyMapTests` (Gen):** grid hash pinned; built twice, same bytes; route 950 to 1,050 m, acts 150 to 170, 220 to 240, 570 to 610 m; at every route metre the corridor is 20 m clear (16 m at the five chokes), `LaneClearH` up and 12 m headroom (13 m under the bay, tunnel and deck); no straight run over 120 m without a gate, tunnel or turn; rings 30 to 45 m from their truck spots; the console 29 to 31 m; every door's mouth opens on the corridor with a nav node; every catwalk has a jet path from the corridor (rise at most 8 m, gap at most 6 m) and no foot path; nav walk depot to dock for a mech and a walker (through the bridge, never the channel floor); a mech fits past the truck on both sides at every truck spot; cover niches 60 to 80 m apart outside chokes, rail band and hazard areas, each block 8.5 to 10 m off the centreline; no walkable cell leads off the map; each crane's fall rect misses the truck lane band and every ring; each ladle's pool spans the corridor; the rail band crosses the lane.
- **`HardlightConvoyMapRaidTests`:** a Convoy on the Foundry builds the map (`Level.Foundry.Profile` is `ConvoyYard`), a Foundry Strike and Uplink build the same grid hash as before; two seeds, same grid, different drops; the scripted pair delivers on seeds 4 to 9; same seed same hash (solo, duo).
- **`HardlightConvoyDoorTests`:** every leg walker lands within 6 m of a door mouth 30 to 120 m ahead; drones at its hatch; the solo clamper from the door nearest 60 m ahead; a shut door is skipped; nothing spawns behind the truck before the dock; the dock's gate picker unchanged.
- **`HardlightConvoyHazardTests`:** ladle: one pilot hit tips it after 1.2 s, the pool's rect, enemy 25 a second credited to the shooter, mech 10 a second plus heat, the truck's armour unchanged, enemy fire never trips it, rearmed 45 s after the pool ends and not before; crane: 1.5 s hold, 2.0 s creak, 600 to everything in the rect, 60 and a shove to a mech, the door shut, one shot, released progress kept; rail: a heavy hit fires it and a primary hit does not, 1.0 s then 6 s live, ground enemies 40 a second, a jetting mech untouched and a grounded one 15 a second plus heat, drones and the truck untouched, rearmed after 30 s; host and replay hash equal for each trigger in co-op; an untouched raid hashes as with no hazards.
- **`HardlightTruckGodTests`:** off by default; on, 60 s of fire leaves the armour unchanged while a clamp still bolts and stops the truck; co-op bit rides the input, host and replay agree; off, every Convoy hash is unchanged; the raid banks nothing.
- **Retargeted:** `HardlightConvoyFunR1Tests`, `HardlightConvoyFunR1bTests` (bay, dock, deck, cover asserts on the map), `HardlightConvoyTests`, `HardlightConvoyStopTests`, `HardlightConvoyRaceTests`, `HardlightConvoyGateSoloTests`, `HardlightConvoyTruckBodyTests`, `HardlightGarrisonTests` (Convoy spots), `HardlightConvoyBailSpecTests` (moot parts retired), `NetCoreTests`, `HardlightGoldenHash`, `DevConsoleTests` (`truckgod` row), protocol pins. Feel: `HardlightConvoyHazardFeelTests` (footprint shown within 60 m, telegraph at least 1.0 s, no cyan on a State hazard), `HardlightConvoyRaceFeelTests` (door call).

Unity skills: builders load `metr0niks-unity` and `unity:unity-cli`; the juicer also `unity:ui`. No new package.

### Out of scope

Authored maps for the Foundry's Sabotage and Uplink and removing the Convoy route and `ConvoyLevel` from `FoundryGen` (proposed for kr0); D169's shield, energy, cells, turrets and Netsight layer; the weigh-gate as a factory door with terminals (asked, `q-convoy-weigh-door`); clock retuning beyond re-deriving round 1b's adds from the new leg times (the sweep sets them under kr0's tune go); co-op numbers beyond criterion 2.

### Specialists

- **game-feel:** plan mode now (corridor width, hazard telegraphs, the hazard kill share band), build mode on the verifier's sweep and captures: the gate.
- **exploit-hunter:** plan mode now (hazard farming at a parked truck, the crane shutting a door the dock or a garrison needs, catwalk camping, a hazard trip by an enemy, truck god leaking into a banked run), build mode after step 4.
- **narrative-consistency:** none (State industrial hazards, no lore change; radio lines go through the critic).
- **city-planner** (review only): the map's edges and portals, corridor and choke widths, the slag channel and bridge against section 2. **tech-artist** reviews the kit dressing.

### Level questions for kr0 (`review/questions.json`)

| Id | Ask |
| --- | --- |
| `q-convoy-map-length` | The authored route is about 980 m (1b: 1,185 m): acts 1 and 2 are shorter, act 3 keeps its 3:20. Keep it shorter (recommended), or stretch acts 1 and 2 back? |
| `q-convoy-hazard-mechs` | Hazards hurt mechs lightly (pool 10 a second, crane 60, rail 15 a second) and never the truck. Recommended: as planned. Or: enemies only; or full damage to mechs too. |
| `q-convoy-spawn-doors` | Enemies on the route come out of fixed lit doors and roof hatches ahead of the truck, never from behind. Recommended: doors and hatches only. Or: doors plus a dropship now and then; or keep air drops anywhere ahead. |
| `q-convoy-weigh-door` | Your report 97ad40e7: make the weigh-gate the mega factory's giant door, opened by hacking terminals on both sides. Recommended: yes, as round 2b on this map (two terminals, one each side of the wall). Or: keep the gate and ring. |

### Art suggestions (for the art-director; plain view ships first, art never blocks)

| Piece | One-line spec suggestion | Canon refs | Kit today |
| --- | --- | --- | --- |
| Yard wall with catwalk | 8 m concrete yard wall in 4 m bays, a 3 m steel catwalk with railings on top, ladder rungs (dressing only) | ASSET-081 gaps list (`yard-wall`, `fence`, `yard-gate` not built), ASSET-079 | Missing |
| State spawn door | 8 m roller door (`bay-loading-door`) in a gunmetal frame with a red lamp bar and hazard bands; a roof drone hatch above it that blinks red | ASSET-006 red light bar, ASSET-085 `state-booth` palette (GovRed trim) | Door exists, State frame and hatch missing |
| Tippable ladle | The `ladle-gantry`'s ladle as its own piece on a trolley, a red-and-yellow latch box (the shot target), tilt pose, pour stream | ASSET-085 `ladle-gantry`, ASSET-090 blast furnace | Gantry exists; ladle, latch and tilt missing |
| Crane drop | `portal-crane-jib` fallen pose (rubble cover), a release lever console with a hazard cage | ASSET-097 cranes | Jib exists; fallen pose and lever missing |
| Live rail | Third rail with insulators along the band, a breaker box (transformer-sized, white lamp), arc decals | ASSET-099 `transformer`, ASSET-094 `buffer-stop` | Missing |
| Slag channel and bridge | 32 m channel walls with cooled crust floor and glow seams; a 20 m steel deck bridge with 1 m parapets and a head gate tower | ASSET-090, ASSET-095 `pipe-bridge` | Missing |
| Conveyor tunnel | `conveyor-gallery` as a 40 m covered underpass with portal frames at both ends | ASSET-096 | Gallery exists; portal frame missing |
| Corridor chamfer bay | A 45 degree 8 m corner bay for set f halls (camera guide 3.3) | ASSET-081 | Missing |

### Round 2, step 4b: deep playtest round 1 findings (GDD-D195 (8), Proposed, 2026-11-23)

The coordinator relayed three findings from the deep agent playtest's Convoy round 1: the truck never fell below 987 of 1200 because every stop repairs it; the pilot died instead, since mech armour never comes back; a stop cleared while the player ran past two Captains and held E. Built in the sim:
- `MissionTune.RaceStopRepair` 0.25 to a third (0.0833); the depot start stays full.
- `StopPilotPod` 1: `stopDone` lays one field-repair pod (`layTruckPod`, `TruckShare` 0) `StopPodSide` 7 m off the truck's left side, so pilot armour can come back.
- `strayInStop`: a gate's console holds (`StopWhy` 5) while any living ground enemy (walker, Captain, Bulwark, boss; not response drones) stands on the stop's plaza padded `StopAreaPad` 4 m, or any living Elite is within `StopEliteHold` 15 m of the console. Cause found: the Captains were Crackdown patrol Elites, and `garrisonAlive` counted only the stop's own garrison.
- Tests: `HardlightConvoyDeepPlaytestTests`.
