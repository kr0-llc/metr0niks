# Convoy race and the Relink spike: plan

Architect, 2026-11-21. Status: **plan reviewed, awaiting kr0.** Track: **Full crew** (Sim, Net, save format, economy numbers, co-op risk, a GDD rule change).

**Source.** kr0 on the Review Desk: "this needs some game design. it doesn't sound fun in single player. how do we handle revives should we allow it? what is the lore say about that. i feel like in overwatch convoy is fun because it's 2 teams and a timer." kr0 picked on decision cards (2026-11-21):
- Convoy shape: **"C. Race plus one bail-out"**: A's clock, overtime and clamps, plus one early extract at the midpoint for half pay.
- Revive: **"Relink spike, solo and co-op"**: a Night Bazaar chip, one carried: it fires once when you go down solo; in co-op a partner uses it on you.
- `q-convoy-after-delivery-wipe`: "Loses the mission like any wipe".

**Rows.** [GDD-D161](../../decisions/gdd-decisions.md) (Convoy race, bail-out, after-delivery wipe), [GDD-D162](../../decisions/gdd-decisions.md) (Relink spike), [LORE-D9](../../decisions/lore-decisions.md) (the kill-code), all **Proposed**. Rules referenced: GDD The campaign (Convoy, Night Bazaar), Co-op (No revive, Down at extract), GDD-D129, D132, D136, D152, D153, D156, D158. Lore: `place.night-bazaar` (canon: stalls run by fixers who also run Krew garages), `place.extraction-point` (canon), `faction.government` (proposed), `faction.crew`, `term.netsight`. Canon art: ASSET-083 (stall), Enforcer B Interceptor (`art/characters/enforcer/canon/turnaround-v2.jpg`, no Unity unit).

**Every number in this plan is the architect's** (tunables, kr0 tunes them by playing), unless it is quoted from an accepted row.

**Reviews folded (2026-11-21, round 1, all `concerns`, no block):** game-feel [report](../../feedback/synthetic/game-feel/2026-11-21-convoy-race-plan.md) GF-1 to GF-10; exploit-hunter [report](../../feedback/synthetic/exploit-hunter/2026-11-21-convoy-race-plan.md) EX-1 to EX-11; narrative-consistency [report](../../feedback/synthetic/narrative-consistency/2026-11-21-convoy-race-plan.md) NC-1 to NC-9. The fold table is section 13.

---

## 1. Why

The Convoy today is 15 to 20 minutes of "walk out, hold, walk back" with nothing pulling the team forward but the truck's armour (game-feel 2026-11-18 GF-2, GF-7; playtester 2026-11-21: 0 of 12 solo bots finish it). Overwatch's escort is fun because a clock and a second team push back. Solo we have no second team, so the State is the second team: it races you with an **impound clock** and contests the truck with **clamps**. The route is cut so a sitting is about 10 to 12 minutes. The revive question gets one answer for the whole game: the **Relink spike**, a rare, carried, single-use chip.

## 2. Rules

### 2.1 The impound clock (Convoy only)

- The State is moving to impound the truck. A big clock at the top of the screen, labelled **IMPOUND**, counts down (not "lockdown", which sits too close to Crackdown on one HUD, NC-2; not "sealed", a word canon dropped, NC-1). It **starts at 3:00** when the truck first rolls out of the depot (the load-out wait, capped at 30 s, does not count).
- **Each cleared stop adds 1:45** (stops 1 to 4: weigh-gate, furnace gate, rail crossing, fork). **Reaching the dock adds the same** (the dock's "clear" is the delivery, so it pays on arrival, for the unloading).
- **Two route markers on the last leg:** the long fork-to-dock leg (715 m on branch A, 855 m on B) has no stop, so the truck passing a Krew tag at the old plate-store and slag-spill spots adds **+0:45 with two pilots alive, +1:00 with one**. Shown on the route like a stop, with no work. The segment drop before each marker leads with a clamper (GF-9), so the add is a fight won.
- **Adds read the pilots alive at the moment** (GF-6): a pilot left alone in a duo gets the solo marker add. (Stop adds are 1:45 either way.)
- **The clock never holds more than 4:00** (`RaceCap`, GF-5, EX-9): an add past it is lost. So time banked early cannot carry a team through the dock.
- **At 0:00, overtime** (below). If overtime fails, the **truck is impounded: the mission is lost**, and with it the op (GDD-D156, D158).
- The clock **stops at the delivery**. **What is left on it pays out:** 1 scrap per 10 s left, times the alert's scrap scale, to each pilot with the truck (`RaceTimePay`, GF-1). That is at most 24 x scale (29 at alert 2). Overtime leaves 0.
- The clock is **separate from Crackdown**: it never adds to or reads the Crackdown meter (another thread owns Crackdown, GDD-D158).
- Pause stops it like every timer (Co-op, Pause).

### 2.2 Overtime

- When the clock hits 0:00 the mission goes on in **OVERTIME** while a living pilot **holds**. To hold is to be within 12 m of the truck (the stay-near radius) **or inside the current stop's control** (a capture ring, a console's reach, the signal box ring, a fork entry ring; so a solo pilot can still work a stop 30 to 45 m out).
- **The fuse:** while nobody holds, a fuse burns: **5 s solo, 3 s with two pilots** (GF-3: one walker shove carries a mech 4 to 15 m in 0.5 s). Anyone holding refills it. When it runs out, the truck is impounded.
- **The budget** (EX-2): overtime itself lasts at most **60 s**, held or not, shown as a draining bar. Otherwise a pilot riding the truck holds overtime all the way to the dock. When it runs out, the truck is impounded.
- Clearing a stop, passing a marker or reaching the dock in overtime adds its time (to the cap) and **ends overtime**. The next overtime starts with a full fuse and a full budget.
- A downed pilot never holds. While a Relink reboot plays (1.5 s, section 2.7), the fuse and the budget are frozen (GF-3).

### 2.3 Clamps

- **The clamper:** from act 2 on, the lead walker of **every third segment drop**, of **the drop before each route marker**, and of **the dock's last load** is a clamper (a Police walker with a clamp on its back; the clamp is a job, not a new unit, NC-9; the Enforcer, canon art B Interceptor, takes the job when it has a unit).
- **At most one clamper still carrying its clamp alive, and one clamp on the truck** (EX-10). A clamper that has bolted its clamp is a plain walker and no longer counts. A drop that would make a second leads with a plain walker.
- A clamper ignores mechs and walks to the truck. Within **5 m of the truck for 2 s** (a sparking tell on the walker) it **bolts the clamp on** and then fights as a plain walker. Killing it, or a Perfect stagger, during the 2 s stops the bolt; a staggered clamper that lives tries again when the stagger ends.
- **A clamped truck stops** (its chip reads CLAMPED). It never rolls back (GDD-D132 kept). The clock keeps running. At the dock, a clamp also **pauses the unloading**.
- **The clamp** is a fixture on the truck: **150 armour x the alert's walker health scale, x0.7 solo** (105 at alert 1 solo, about 2.4 s of starter minigun). It is shot off like the barricade (any firing mech whose aim line passes within 2 m of it). Enemies and collapses do not hurt it. The verifier logs the solo shoot-off time at alerts 2 and 5 and caps the scale if it passes 5 s (GF-10).
- Clamps never land at the depot or after the delivery.
- **As built (implementer, 2026-11-21, after the reviewer's round 1; tunables, game-feel to judge):** a segment drop's clamper is not one of the drop's own bodies but a Police walker that lands on its own **40 m ahead of the truck on the route, in the lane** (`ClampAhead`), so the truck drives into it; the drop gives up its lead body for it (a drone from act 2 on: each clamper drop trades a drone for a walker). The dock's last load's clamper is the surge's first plain walker (not its Elite). **Recall:** a carrying clamper more than 45 m from the truck for 4 s (`ClampLeash`, `ClampLeashT`) lifts off with no scrap and lands 40 m ahead again, so a clamper is never simply left behind (the shared flow field leads a walker to the nearest mech, not the truck). **Marker clamper:** besides the segment drop timed before a marker, a clamper lands as the truck comes within `ClampAhead` + 10 s of rolling of an unclamped marker, so a calm or lull that holds the drops does not skip it.

### 2.4 The route: five stops

- Depot, **1 weigh-gate** (contested capture), **2 furnace gate** (crane gate), **3 rail crossing** (signal box), **4 fork** (the team picks A or B), **dock** (unload, last load, the Elite). Same streets, same 1,276 m (A) / 1,416 m (B); no generator change.
- **Leaving this Convoy** (their spots stay on the map; the truck rolls past):
  - **Plate store / loading hold** (three crane lifts): to `design/backlog.md` as a stop kind for a later Convoy (op 3 to 6 routes are data, GDD-D153 (1)).
  - **Refuel** (40 s rest, truck +30%, repair pod): to the backlog with the loading hold. Its rest is covered by the fork's calm and the dock arrival; its repair by the stops' 15% (risk R3).
  - **Slag spill** (three quench valves, the crust): to the Foundry hazards thread's list as a route hazard for a later Convoy; the hazards slice (slag pools, vats) is its natural home.
  - **Quay gate** (wave-3 garrison and a Bulwark): dropped from op 2; the dock's last load is the finale. Its garrison is not placed.
  - The **tick packs** that arrived with the loading hold now come in act 3 segment drops (after the fork). **Act 3 starts when the fork is cleared** (it used to start at the slag spill).
- **The solo act-2 leg** (GF-2; the playtester's wall): solo `BarricadeHp` 350 (scale 0.6 to 0.5; 700 with two), and **no first Bulwark solo** on the stop 3 to 4 leg (it still comes in act 3 drops).
- Kept as built: the 12 m stay-near, 3 m/s, truck armour, the barricade with two pilots, the first Bulwark with two, roof snipers at the fork, branch A's ambush and +30 pay, branch B's pod and pings, stop pay 10 x scale and 15% truck repair per stop, the dock's 90 s unload, 95% lock and Elite, delivery 80 x the alert scale.

### 2.5 The midpoint bail-out

- When **stop 4 (the fork) is cleared**, a **Krew pickup** lights beside its plaza (about 20 m off the truck spot) for **30 s**, with a countdown ring (kr0, Q1: after the fork).
- **Bail:** **every living pilot** stands in the 6 m ring and holds E 2 s (EX-6: a guest alone cannot end the host's first run; downed pilots are not needed). The team extracts. **The mission is won**; the op goes on. Pay: **50% of the delivery pay** (40 x the alert scale, 48 at alert 2), plus the stop pay and cubes already carried (exploit-hunter measured R2: cutting stop pay changes no ranking). Downed pilots go with the team as at any extract (GDD-D136: they bank nothing).
- **No bail on a replay that pays the Sweep share** (EX-1): a Sweep, or a step already marked paid. Without it, "bail, leave the op, restart" would farm about 22 scrap a minute.
- **Push on:** ignore it; it goes dark after 30 s. Full delivery pay plus the time left on the clock (`RaceTimePay`). The crate line is gone (EX-4: the Convoy's dock crate never banks in an op; only the Uplink step banks a crate).
- The clock keeps running during the window, and the truck may keep rolling.
- Offered once a Convoy, never after the window, never after the delivery.

### 2.6 Wipes

- Unchanged: a team wipe before the delivery loses the mission and the op (GDD-D156, D158). **New: a wipe after the delivery loses it too** (kr0, `q-convoy-after-delivery-wipe`); the stand-up beside the truck goes. If any pilot extracts (at the dock or at the bail-out), the team succeeds.
- A destroyed truck loses at once (unchanged). No revive except the Relink spike.

### 2.7 The Relink spike (every mission type)

- **What:** a black-market chip that forces one cold reboot of a mech whose link the kill-code has burnt (lore, LORE-D9). The **only revive in the game** (it fulfils GDD-D152's "rare item ... Planned").
- **Where:** sold only at the **Night Bazaar** Unknown stop, as a **fixed card beside the stall's goods** whenever the pilot does not carry one (it never takes one of the 3 goods slots and never shifts the goods draw). Never in a crate, the garage or the Chapel. Whether Dao fronts one free spike when op 2 first opens, once a campaign, is Q2 (GF-8).
- **Price: a flat 200 scrap** (EX-7: stops redraw every run, so an alert-scaled price is dodged by buying at alert 2 and carrying it to alert 5; flat, it matches the stall's Netsight goods). It never malfunctions.
- **Carried:** at most **one per pilot**. Kept across missions, ops, Sweeps and a lost op until used (like Bazaar goods, GDD-D158 (4) "Kept"); never carried into a new campaign.
- **Fires when the whole team is down** (solo: when you go down). One spike fires: the pilot who went down last if they carry one, else the lowest-numbered pilot who does. A **1.5 s reboot** plays; the mech then stands where it fell: **solo 50% of max armour and 3 s of no damage** (GF-7: a 30% stand-up repeats the playtester's worst moment), **co-op 30% and 2 s**.
- **Co-op, partner relink:** while a partner is up, a downed pilot's own spike is used by the partner: hold **E 3 s within 5 m** of the dead frame (letting go resets). 30% and 2 s. A downed pilot with no spike cannot be relinked; whether a partner may spend their own spike on you is Q3.
- **Spent the moment it fires** (EX-8): the pilot's own campaign marks it spent on `HlEv.Relinked`, on that pilot's machine, before any report. A pilot who then leaves, quits, crashes or loses keeps nothing.
- **Wallet insurance (EX-11, accepted):** a partner can relink a downed pilot just before the extract, so that pilot banks the mission's scrap. This is intended (it is what a revive is for). One carried and 200 a spike keep it bounded, and co-op pilots will tend to carry one.
- In co-op, Unknown stops play as Chapels (GDD-D153 (10)), so a spike is bought in a solo op and brought into a room.
- A relinked pilot is not down at the extract, so they bank as normal.

## 3. Tunables (architect's numbers)

`MissionTune` (Setup wire and hash; appended, defaults pinned in `HardlightMissionTuneTests`):

| Field | Default | Meaning |
| --- | --- | --- |
| `RaceStart` | 180 | seconds on the clock when the truck first rolls |
| `RaceCap` | 240 | the most the clock holds (GF-5, EX-9) |
| `RaceStopAdd`, `RaceStopAddSolo` | 105, 105 | seconds a cleared stop (and the dock arrival) adds; the pair stays so kr0 can split them |
| `RaceMarkAdd`, `RaceMarkAddSolo` | 45, 60 | seconds a route marker adds, by pilots alive |
| `RaceMarkStops` | mask of 5, 7 | old stop spots used as markers |
| `RaceTimePay` | 1 | scrap per 10 s left at the delivery, x the alert scrap scale (GF-1) |
| `ConvoySkip` | mask of 5, 6, 7, 8 | stops the truck rolls past with no work |
| `OvertimeFuse`, `OvertimeFuseSolo` | 3, 5 | seconds with nobody holding before the impound (GF-3) |
| `OvertimeBudget` | 60 | the longest one overtime lasts (EX-2) |
| `ClampEvery` | 3 | every Nth segment drop from act 2 leads with a clamper |
| `ClampBolt`, `ClampReach` | 2, 5 | seconds within metres of the truck to bolt |
| `ClampHp`, `ClampSoloScale`, `ClampHitR` | 150, 0.7, 2 | the clamp's armour (x walker health scale), solo share, aim radius |
| `BailAfterStop`, `BailWindow`, `BailPayShare` | 4, 30, 0.5 | the stop that lights it, its seconds, its share of delivery pay |
| `ActStart2` | 7 to 4 | act 3 from the fork |
| `SoloLeg3Bulwark` | false | the first Bulwark on the stop 3 to 4 leg, solo (GF-2) |

`Raid.SoloBarricadeScale` 0.6 to 0.5 (350 solo; a `Raid` static today, it moves into `MissionTune` with the others).

`RulesProfile` (Core, economy): `RelinkPrice` 200 (flat), `RelinkArmorSolo` 0.5, `RelinkArmor` 0.3 (reads `ReviveArmor`), `RelinkShieldSolo` 3, `RelinkShield` 2, `RelinkBoot` 1.5, `RelinkHold` 3, `RelinkR` 5.

**Pace check (branch A, alert 2, after the fold).** The ace trace clears stops 1 to 3 by about 2:40 of play. Solo: the clock sits at the 4:00 cap after stop 1 or 2, about 3:00 after the barricade leg, about 4:00 after the fork, and about 2:30 to 3:00 at the dock arrival, **counting** the dock's +1:45, against a 90 s unload that runs at a third of the rate while contested and stops while clamped. Overtime comes in about half the solo runs. With two: about the same, with less slack from the 45 s markers and more bodies. Total: about 11 to 12 min solo, about 10 min with two. The verifier measures it (section 8).

## 4. HUD and UX (juicer; views only)

- **Clock:** top centre, large (Overwatch weight), `m:ss`, white, with **IMPOUND** under it. Under 0:30 it turns State red and ticks. Each add pops **+1:45** (or +1:00, +0:45) in Krew pink beside it with a beat; an add lost to the cap shows **MAX** instead. The Crackdown strip stays where it is and keeps its own word.
- **Overtime:** the clock reads **OVERTIME** in red. Under it are the budget (a 60 s bar) and the fuse (a short bar that drains only while nobody holds). **HOLDING** shows under them while the local pilot holds. **The ring the pilot holds lights** (the truck's 12 m ring or the stop's control), GF-4. A looping alarm plays while the fuse burns; it is silent while held.
- **Route strip:** the five stops and two markers as pips along a bar, the truck's place on it, the next add written over the next pip.
- **Clamp:** the clamper wears a red clamp silhouette and a red world marker from its landing; the bolt tell sparks for 2 s. On the truck the clamp gets a red outline, a small armour bar and the chip **CLAMPED · SHOOT IT OFF** (truck why code 6). An edge arrow shows when it is off screen.
- **Bail-out:** a pink pickup ring with a 30 s countdown ring and a card: **BAIL OUT · HALF PAY · ALL HOLD E** and, in small, **PUSH ON · FULL PAY + TIME LEFT**. With two, the ring shows each living pilot's pip (in or out). Both pilots see it; the marker can be pinged.
- **Lost by the clock:** report title **TRUCK IMPOUNDED**, then OP LOST as for any loss.
- **Delivery:** the report line **TIME LEFT 2:10 · +16** (with the alert scale).
- **Relink spike:** a slot icon by the armour bar when carried. Going down: the frame goes dark and static; if it fires, a 1.5 s cold-reboot flicker with pink link lines and **RELINKED**. Co-op: the downed frame shows **RELINK · HOLD E** to the partner (the ring fills over 3 s), and the downed pilot's banner says "Your Relink spike is in the frame: your partner can jack it." Without one: today's banner. On screen a downed mech reads **DOWN** or **DARK**, not destroyed (NC-8, once LORE-D9 is canon).
- **Stall card:** RELINK SPIKE, 200, "One cold reboot when your link burns. One carried." (item text by the lore-writer, at most 30 words).

## 5. Co-op

- **Who sees the clock:** every pilot sees the same sim value (hashed), the downed pilot's spectate view too.
- **Overtime with one pilot down:** only the living pilot holds. The fuse (3 s, the duo value, as two pilots are in the mission) burns while they are away from both rings; the budget runs regardless. A partner relink during overtime means leaving the truck, so the fuse runs unless the frame lies within the 12 m. The fuse and budget freeze only for the 1.5 s reboot.
- **Adds:** marker adds read pilots alive (a lone survivor gets 1:00).
- **Spike hand-off:** a downed pilot's spike is used by the partner (E 3 s, 5 m). On a full wipe one spike fires by the rule in 2.7; that pilot may then jack the partner's.
- **Spend:** each machine marks its own pilot's spike spent at `HlEv.Relinked` (EX-8); a guest who leaves after being relinked has nothing left.
- **Bail:** every living pilot in the ring (EX-6).
- **Wire:** each pilot's spike is one bit in `PilotSet` and the raid's per-mech setup; the race fields ride `MissionTune` (Setup bit 1). `HlBuild.Protocol` goes to the next free number. The bail's "paid at Sweep share" check reads the host's op step (the room's mission, Co-op "The room's mission").

## 6. Tests (one per rule; EditMode, engine-free where possible)

`Tests/HardlightConvoyRaceTests.cs` (new):
1. The clock holds at `RaceStart` until the truck first rolls.
2. A cleared stop adds 105 solo and with two; the dock arrival adds the same.
3. Passing each route marker adds 60 with one pilot alive and 45 with two, once; branch B markers sit at its own arcs.
4. The clock never passes `RaceCap` 240; an add past it is lost.
5. At 0 with a pilot within 12 m: overtime, `HlEv.Overtime` on.
6. Overtime held by a pilot in the current stop's control 40 m from the truck.
7. A downed pilot does not hold. The fuse burns 5 s solo and 3 s with two, then the mission is lost (`RaidState.Lost`, `HlEv.Impounded`, `Banked` 0).
8. Overtime held without a break still ends at `OvertimeBudget` 60 s with the impound (EX-2).
9. A stop or marker cleared in overtime adds time and ends overtime; the next overtime has a full fuse and budget.
10. The clock stops at the delivery, and pays 1 x scale per 10 s left to pilots with the truck; overtime pays 0.
11. The Crackdown meter is the same with the clock on and off over the same seed (never fed).
12. Stops 5 to 8 never start (`HlEv.StopStart` only for 0 to 4 and 9), on A and B; the quay garrison is not placed.
13. Every third act-2+ segment drop, and the drop before each marker, leads with a clamper; at most 1 carrying clamper alive and 1 clamp on; a clamper that bolted no longer blocks the next (EX-10).
14. A clamper 2 s within 5 m bolts: the truck stops rolling, why 6, the clock still runs.
15. The clamp's armour (alert scale, solo 0.7) shot to 0 frees the truck; `HlEv.ClampOff`.
16. Killing the clamper inside the 2 s stops the clamp; a stagger delays it and the clamper tries again.
17. The truck's arc never falls through a clamp, overtime or a stop.
18. A clamp at the dock pauses the unloading.
19. Stop 4 (the fork) cleared lights the bail pickup for 30 s, then it goes dark.
20. Solo, E 2 s in it extracts: `RaidState.Extracted`, the 0.5 delivery share plus stop pay paid, a downed pilot banks nothing.
21. With two living pilots, one in the ring holding E does not extract; both do (EX-6).
22. No bail pickup on a Sweep or a paid replay (EX-1), before stop 4, after the window or after the delivery.
23. Solo barricade 350 (700 with two); no stop 3 to 4 Bulwark solo, one with two (GF-2).
24. A team wipe after the delivery loses the mission (no stand-up).
25. A team wipe before the delivery loses (D156 kept).
26. Same seed, same inputs: same hash with the race fields.

`Tests/HardlightRelinkTests.cs` (new):
27. Solo with a spike: going down in an Uplink, a Sabotage and a Convoy plays a 1.5 s reboot and stands up at 50% with 3 s of no damage; `HlEv.Relinked`.
28. Solo without a spike: the loss as today.
29. Co-op: the partner's E 3 s within 5 m relinks at 30% and 2 s; letting go resets; 5.1 m does nothing.
30. Co-op: a downed pilot without a spike cannot be relinked.
31. Co-op full wipe: the last-down carrier fires; else the lowest index; none, the loss.
32. The overtime fuse and budget freeze for the reboot.
33. A relinked pilot holds overtime and banks at the extract.
34. Host and guest hashes match through a relink (`Tests/Net/NetCoreTests`).

Core `Core/Tests/RelinkSpikeTests.cs` (new) and pins:
35. The stall offers the spike only when not carried; the goods draw is unchanged by it.
36. Flat price 200 at every alert; greyed when short.
37. One carried at most; kept after an unused lost op and a Sweep; gone in a new campaign.
38. Spent at `Relinked` on the pilot's own campaign (EX-8): one test each for a guest who leaves after a relink, the host leaving, a quit and a lost mission, and in each the spike is spent.
39. `CampaignCode` and `CampaignSave` round-trip the bit at the next versions; `PilotSet` carries it.

Feel tests (juicer): clock text, colour states and IMPOUND label, the add pop and MAX, the HOLDING line and the held ring, the CLAMPED chip, the bail card text and the pilot pips, the RELINK prompt; no per-frame allocation.

## 7. Files to claim

**The build waits.** The thread "Lock in op 2 and harder mobs" holds the RaidConvoy files right now. The Crackdown thread (GDD-D158) holds the Core campaign, Net, `HlGame*`, `OpFlow`, `SafehouseScreen` and `ReportScreen`. The hazards thread holds `MissionTune`, `HlEvents`, `HlFeel`, `FeelCues` and `HlBuild`. The work is split in two slices so the first can start sooner:

**Slice A, the Convoy race** (starts when the RaidConvoy files and `MissionTune`/`HlEvents` are free):
- Implementer: `unity/Assets/Hardlight/Sim/{RaidConvoy,RaidConvoyStops,RaidConvoyRace(new),MissionTune,HlEvents}.cs`, `Tests/{HardlightConvoyRaceTests(new),HardlightConvoyTests,HardlightConvoyStopTests,HardlightConvoyFixTests,HardlightMissionTuneTests,ConvoyBot}.cs`, `Dev/DevConsole.cs` (the `stop N` jump learns the five stops; a `race` read-out), `design/prototypes/{hardlight,hardlight-tdd}.md` (spec Convoy paragraph; TDD section 4). The bail's Sweep check reads a flag the op flow sets on `RaidSpec` (one field, set in `OpFlow.SpecFor` in Slice B's claim, or in A if `OpFlow` is free by then).
- Juicer: `Runtime/MissionViews/{ConvoyView,ConvoyRaceHud(new)}.cs`, `Runtime/Feel/ConvoyRaceFx(new).cs`, `Tests/HardlightConvoyViewTests.cs`.
- Not claimed: `Gen/**` (no generator change), `Sim/Raid.cs`.

**Slice B, the Relink spike** (starts when the Crackdown thread releases its Core, Net and Runtime files):
- Implementer: `unity/Assets/Core/Campaign/{Stops,Loadout,Campaign,CampaignSave,CampaignCode}.cs`, `Core/Profile/RulesProfile.cs`, `Core/Tests/{RelinkSpikeTests(new),CampaignCodeTests,StopsTests}.cs`, `Hardlight/Sim/{RaidRelink(new),RaidRevive}.cs`, one line in `Sim/Raid.cs` `lossCheck` (the spike before the loss), `Hardlight/Net/{NetMsg,NetHost,NetClient,HlBuild}.cs`, `Hardlight/Runtime/{OpFlow,HlGame.Ops,HlGame.Coop}.cs` (the spend at `Relinked`, EX-8; keep on loss), `Tests/{HardlightRelinkTests(new),HardlightNightBazaarTests,HardlightReviveTests}.cs`, `Tests/Net/NetCoreTests.cs`, `design/prototypes/hardlight-tdd.md` sections 7 and 8.
- Juicer: `Runtime/Ui/SafehouseScreen.cs` (the stall card), `Runtime/Spectate.cs` (downed banner), `Runtime/Feel/RelinkFx(new).cs`, `Runtime/Ui/ReportScreen.cs` (TRUCK IMPOUNDED title, TIME LEFT line).

Load `metr0niks-unity`; `unity:ui-ugui` for the HUD and card. No new package.

## 8. Verifier

- Pace runs (ConvoyBot timing model plus the playtester's ace, seeds 4 to 9, solo and pair, alert 2). Record: time left at each stop and the dock, overtime share, impound loss share, budget-out share, total minutes, solo clamp shoot-off time at alerts 2 and 5.
- Accept:
  - The solo ace finishes in 10 to 13 min.
  - The solo ace reaches overtime in 30 to 60% of runs and loses to the impound in at most 25%.
  - The solo ace dies on the stop 3 to 4 leg in at most 30% of runs (GF-2).
  - No stretch runs over 6 min without a stop, marker or calm.
  - A clamp takes at most 5 s to shoot off solo.
- `tuning-runs/2026-11-21-convoy-race.md`. Re-record `FoundryConvoyPair` and any Convoy golden on kr0-linux.

## 9. Player moment

Solo, 0:09 on the clock and 40 m from the dock, a walker bolts a clamp on the truck. I shoot it off as the clock hits zero, OVERTIME flashes, I stand on the truck with the budget draining while the alarm stays silent and the bar fills, and the cargo lands with seconds to spare. Two minutes earlier my armour broke at the barricade: the frame went dark, then the spike I paid Dao for kicked it back to life at half armour, and I knew I had no second one.

**Fun criteria (game-feel grades):**
- Solo: every stop clear is a relief you can hear (+1:45); the clock is never free (the 4:00 cap) and never hopeless at stop 1.
- Overtime happens often, feels winnable and always ends: the hold rule and the held ring read without a tutorial.
- A clamp is a short, clear beat (under 5 s solo to shoot off), never a stall the player cannot read.
- Bail-out is a real choice at the fork, not always-take or never-take (exploit-hunter: on a first run, take it when the chance to finish is under about 35%).
- The spike feels precious: a second life you planned for, not a routine heal.
- 10 to 12 minutes a sitting; no stretch over 6 minutes without a stop, marker or calm.

## 10. Specialists

- `game-feel` **build mode** after the verifier's pace runs (the fun gate). The plan review is done.
- `exploit-hunter` **build audit**: EX-1 (no bail on a Sweep), EX-2 (overtime budget), EX-6 (all-pilot bail), EX-8 (spend at `Relinked` on every leave path), EX-10 (clamper cap). Plan review done.
- `narrative-consistency` on the lore-writer's `term.kill-code` and `item.relink-spike` drafts and the clamp line on `enemy.police-walker`. Plan review done.
- `lore-writer`: those drafts in `lore/_proposed/`, the stall card text (no lost-mission lore: kr0 left it unexplained, Q4).

## 11. Risks

- **R1, the long last leg.** The two markers (with a clamper each, GF-9) carry the clock over 715 to 855 m. Game-feel prefers them to a faster truck.
- **R2, bail-out per minute** (measured by exploit-hunter). A bail pays 54 a minute against 36 for a full run, but a full run pays 2.9 times as much per run. In a first run the bail is a real choice; replays are closed by EX-1. `RaceTimePay` adds a push extra (at most 29 at alert 2).
- **R3, truck sustain.** The refuel's +30% and the loading hold's rest leave, so the truck now gets 15% at four stops only. If the verifier's runs lose the truck at the dock, raise `StopRepair` or put the repair pod on the fork calm. **Applied (implementer, 2026-11-21, after review round 1):** `RaceStopRepair` 0.25 replaces `StopRepair` 0.15 in the race, and the fork's clear lays a truck pod on its plaza (`RaceForkPod` 0.3, a pilot fetches it). Harness, scripted bot (no screening, slow kills), alert 2, seeds 4 to 9: solo delivers 6 of 6 (38 to 55% armour left); the pair delivers 3 of 6 and loses the truck during the dock's unloading on seeds 4 to 6 (it reaches the fork at 100%). The clock never ran out. Still open: the dock's last load against a pair is the wall; the verifier's ace runs decide (`DockContestFill`, the last load's size, or a dock pod).
- **R4, co-op overtime split.** One pilot must hold the truck while the other relinks or works a far control. That is the intended tension; the duo fuse (3 s) is a tunable.
- **R5, overlaps.** Three threads hold files this plan needs (section 7). Slice B also moves the save and code versions after Crackdown's bump. Protocol and code versions take the next free numbers at land.
- **R6, Crackdown cost of pushing on (EX-5, not this plan's to fix).** A full Convoy spends about 9 more minutes on the op's Crackdown meter than a bail (about 640 points), so in ops 4 to 6 meter-readers will bail. The clock never touches Crackdown (the brief's constraint). It is for the Crackdown thread and kr0: for example, the delivery takes points off the meter.
- **R7, lore.** "Kill-code" is a new proper noun: it needs a proposed lore entry before any line uses it (lore style). The lore-writer drafts it; kr0 makes it canon. The GDD's "destroyed" and "death" words (NC-8) are for the gdd-keeper once LORE-D9 is canon.

## 12. Answered by kr0 (decision cards, 2026-11-21)

- **Q1:** the bail pickup lights after the fork (stop 4), past the barricade leg.
- **Q2:** no free spike from Dao: buy only, at the Night Bazaar.
- **Q3:** only the downed pilot's own spike can revive them.
- **Q4:** the lost mission is left unexplained in the lore.

The rows GDD-D161, GDD-D162 and LORE-D9 still need kr0's accept before the build.

## 13. Review fold (round 1)

| Finding | Fold |
| --- | --- |
| GF-1 bail always-take solo | `RaceTimePay`; `BailPayShare` stays 0.5 (orchestrator: exploit-hunter's measure); bail timing to kr0 (Q1) |
| GF-2 act-2 leg wall | solo barricade 350, no solo leg-3 Bulwark, verifier bar 30% |
| GF-3 fuse vs shove | fuse 5 s solo, 3 s duo; frozen during the reboot |
| GF-4 two hold rules | the held ring lights, HOLDING line |
| GF-5, EX-9 slack, no cap | `RaceCap` 240; solo stop add 105; the dock add is counted in the pace check |
| GF-6 duo tighter | duo stop add 105; adds read pilots alive |
| GF-7 weak stand-up | solo 50% and 3 s; co-op 30% and 2 s |
| GF-8 no spike before the Convoy | Q2 |
| GF-9 markers free | a clamper leads the drop before each marker |
| GF-10 clamp at alert 5 | verifier logs it, cap at 5 s |
| EX-1 bail-leave-restart | no bail on a Sweep or paid replay |
| EX-2 endless overtime | `OvertimeBudget` 60 s |
| EX-3 / R2 | stop pay kept, 50% kept |
| EX-4 crate never banks | crate dropped from the bail and the push line |
| EX-5 Crackdown cost of pushing | R6, for the Crackdown thread and kr0 |
| EX-6 one pilot bails for both | every living pilot in the ring |
| EX-7 price ladder dodged | flat 200 |
| EX-8 spend timing | spent at `Relinked` on the pilot's own campaign; four leave-path tests |
| EX-10 clamper cap | counts only clampers still carrying; staggered ones retry |
| EX-11 wallet insurance | accepted as intended, said in 2.7 |
| NC-1 "sealed" | gone from the district and the cockpit |
| NC-2 two State meters | the clock is IMPOUND |
| NC-3, NC-4 kill-code source | local in every State-built core, salvaged ones too (LORE-D9) |
| NC-5 no garage mid-op | the team's fixer relinks a dark frame between missions (LORE-D9) |
| NC-6 lost mission | left unexplained (kr0, Q4) |
| NC-7 dark frame out | the Krew pickup tows it (LORE-D9) |
| NC-8 "destroyed" words | on screen DOWN or DARK; GDD text to the gdd-keeper once canon |
| NC-9 clamper lore | a job, not a unit; a fact line on `enemy.police-walker` for the lore-writer |
