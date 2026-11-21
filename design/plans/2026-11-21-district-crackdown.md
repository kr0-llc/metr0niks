# District Crackdown: one meter per op run, and a wipe loses the op

> **Superseded 2026-11-21:** kr0 accepted a simpler version. The rule is the [GDD-D158](../../decisions/gdd-decisions.md) row: a per-op Risk of Rain clock, no record, no crash retry, Stolen plans +1,250 to this op only, waves and sites scale too, the save code only. This page is kept as the brainstorm record.

Proposal, 2026-11-21. Decision row: [GDD-D158](../../decisions/gdd-decisions.md) (Proposed). It amends [GDD-D154](../../decisions/gdd-decisions.md) (one meter per campaign) and [GDD-D153](../../decisions/gdd-decisions.md) (2) (every stop is the checkpoint).

Source: kr0's Review Desk answers of 2026-11-21 ([marks](../../feedback/human/2026-11-21-review-desk-marks.md)):

- `q-crack-coop`: the highest meter in the room.
- `q-crack-late`: "Keep climbing like in risk of rain. It never stops. Be smart with mob spawning and scaling. It should feel harder and harder and eventually overwhelming. But not ridiculous spam."
- `q-crack-retry`: "If you lose a mission you lose the op... You always start a district at fresh crackdown. We can a high score crackdown per district."
- `q-crack-savecode`: "...We might want to start having saved games."

Reviews folded (round 2, 2026-11-21):

- [game-feel](../../feedback/synthetic/game-feel/2026-11-21-district-crackdown-plan.md): it blocked on the crash rule; GF-1 to 9 are folded here.
- [exploit-hunter](../../feedback/synthetic/exploit-hunter/2026-11-21-district-crackdown-plan.md): concerns; EX-1 to 6 are folded here.

Recommended answers are in bold. Open calls list their options. The numbers are estimates until the verifier's pace run.

## 1. One meter per op run

**An op run is one attempt at an op: from its start (a first run, a Sweep or a restart) to its Uplink extract or its loss. The run has one Crackdown meter. It starts fresh and climbs only through that run's missions, by today's rules** (1 point a second, 2 once wave 4 is clear, the same noise). The campaign has no meter. Unknown stops, the garage, the city map and pause add nothing.

Estimates at pace: an Uplink adds about 600, a Sabotage about 600 (assumed), a Convoy about 1,300.

| Op | Missions | Points at pace | Tier at the end (@750) |
| --- | --- | --- | --- |
| 1 First Light | Uplink | ~600 | 1 |
| 2, 3, 5 | Convoy, Sabotage, Uplink (route order) | ~2,500 | 3 |
| 4, 6 | 2 Sabotages, Convoy, Uplink | ~3,100 | 4 |

**Tier spacing, `q-crack-step`:** **300, then every 750 without end (recommended).** Options: every 600 (op 2 ends at tier 4 on an Uplink with no resume) or every 1,250 (the meter is decoration). Each run climbs from tier 0 to tier 3 or 4. Tiers 5 and up become an opt-in ladder: linger, take Stolen plans, chase the record. Every op opens quiet, so the alerts carry the ramp across ops; the verifier checks the alert 3 to 5 openers.

## 2. A team wipe loses the op

**A mission is lost when the whole team is down. A lost mission loses the op run:** it starts again from mission 1 with a fresh meter, full armour and a new stop draw. First Light plays as before.

- **Kept:** the bank, parts and wear, vows, Bazaar goods, Stolen plans markers, unlocks and taken nodes, the paid-step marks (a replay pays at Sweep rates, as now), records.
- **Lost:** the mission's scrap and crate, op progress, carried armour, this run's stop choices, the run's meter.
- **Unchanged:**
  - A raid any pilot extracts from is a win (GDD-D136).
  - A Convoy's in-mission resumes ([GDD-D156](../../decisions/gdd-decisions.md), at most 3) play out first.
  - Unknown stops stop being death checkpoints (D153 (2)), but stay places to save and quit.
- **A restart is also a free full repair** (EX-4). Rerolling stops costs a short mission at 60% pay, and the stop rewards are finite (10 vows, 9 goods, 8 Plans), so this is accepted.
- **Stakes UI (GF-3):**
  - The drop splash and each stop's CONTINUE say "A WIPE LOSES THE OP".
  - The loss report lists what is kept (bank, parts, vows, goods, Plans, unlocks) above OP LOST.
  - The verifier logs the solo Uplink loss rate (the Uplink has no resume). Above about 1 in 3, ease the Uplink, not the rule.

**Quit and crash, `q-crack-quit` (GF-2, EX-2):**

- **Quitting mid-mission is a wipe** (the quitter's op is lost).
- **A crash** (the in-raid mark left on reload) **retries that mission once per run, at the meter and armour it started with. A second crash in the same run is a wipe.** Losing an op to our bug would be unfair, and "once a run" caps alt-F4.
- **Quitting at a stop or the map keeps the run.**
- **Co-op:**
  - The pilot who quits (or whose link drops) loses their own run.
  - A pilot whose mission someone else ended (the host left) keeps their run as it stood at that mission's start, with that start's meter.
  - A pilot who crashes while the team extracts falls under the crash rule (a retry, not a loss).

Options:
- (a) A crash is a wipe too.
- (b) As recommended above.
- (c) A quit is a death that keeps the run (today's rule).

## 3. Never ends, never spam: the patrol director

**Tiers never end** (`q-crack-late`). Each patrol has credits.

- **Units:** at most 3 a patrol. It buys the strongest units its credits and the Elite cap allow; spare credits upgrade units (drone to walker 2, walker to Bulwark 1, walker or Bulwark to Elite 3, an Elite gets the affix below) and never add a fourth unit.
- **Unit costs:** drone 1, walker 3, Bulwark 4, Elite 6. Snipers stay out until a sniper that hunts exists.
- **Draws:** from the raid Rng in tick order.
- **The one-Elite rule** holds to tier 6. Two Elites may be alive from tier 7, three from tier 10.
- **Scaling past tier 5 leans to damage and aggression,** so it never reads as "my guns got weaker". Per tier above 5: +6% health, +8% damage, +4% move speed and fire rate, and the catch-up range shrinks 10 m (they close in sooner).
- **One affix from tier 7: Fast.** The patrol's lead unit gets +35% speed and turn rate and a visible tag. It is cheap, readable and needs no new unit. More affixes (shielded, mortar) are later proposals.

| Tier | Points | Credits | Units a patrol | Interval | Alive cap | Before the Uplink | Elites alive | Stats (health / damage / speed) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 300 | 1 | 1 drone | 40 s | 2 | 2 | 0 | base |
| 2 | 1,050 | 4 | walker, drone | 30 s | 3 | 2 | 0 | base |
| 3 | 1,800 | 5 | walker, 2 drones | 24 s | 4 | 2 | 0 | base |
| 4 | 2,550 | 10 | Elite, walker, drone | 18 s | 5 | 2 | 1 | base |
| 5 | 3,300 | 12 | Elite, walker, walker | 12 s | 6 | 2 | 1 | base |
| 6 | 4,050 | 15 | Elite, 2 Bulwarks | 10 s | 6 | 3 | 1 | +6 / +8 / +4% |
| 7 | 4,800 | 18 | 2 Elites (lead Fast), Bulwark | 10 s | 7 | 3 | 2 | +12 / +16 / +8% |
| 8 | 5,550 | 21 | as 7, 2 Fast | 10 s | 7 | 4 | 2 | +18 / +24 / +12% |
| 9 | 6,300 | 24 | as 8 | 10 s | 8 | 4 | 2 | +24 / +32 / +16% |
| 10 | 7,050 | 27 | 3 Elites, lead Fast | 10 s | 8 | 5 | 3 | +30 / +40 / +20% |
| 11 | 7,800 | 30 | 3 Elites, 2 Fast | 10 s | 8 | 5 | 3 | +36 / +48 / +24% |
| 12 | 8,550 | 33 | 3 Elites, all Fast | 10 s | 8 | 5 | 3 | +42 / +56 / +28% |

Credits are 1, 4, 5, 10 and 12 to tier 5 (today's patrols), then +3 a tier. The interval floors at 10 s. The alive cap stops at a hard 8, and Fast stops at all three units; past tier 12 only the stats grow.

- **"Before the Uplink"** is the GDD-D155 cap of 2. It grows with tier above 5 (EX-3 (a); kr0 asked for "harder and harder").
- **Open call `q-crack-scale`:** do waves and site units get the stat scale too? **Recommended: patrols only first**; waves are the district's designed fight.

**Proposal, not built (GF-7):** the same cap of 2 alive for Convoy and Sabotage until their final act. A Convoy is now the meter's main source.

## 4. A high score per district

**The record is the meter at a won run's Uplink extract** (Expunge lowers it, so Expunge trades ease against the score). Sweeps can set it. A dev campaign sets none. **Only pilots whose own run is this op record** (EX-5), each in their own save.

- **Seeing it (GF-5):**
  - The city map's district card shows BEST TIER n · points.
  - The HUD bar has a BEST tick and a silent PAST BEST pulse.
  - The report shows "NEW RECORD · TIER 7 (was TIER 6)".
- **Stalling (EX-3):** besides the growing pre-Uplink cap, **the cap lifts when no wave unit has died for 120 s** (`CrackStallLift`), so kiting a wave's last unit brings the full table.
- **Open call `q-crack-record`:** end value (recommended) or the peak; and the stalling fix: (a) the cap grows above tier 5 plus the 120 s lift (recommended), (b) the record counts only points earned past wave 4 and in Convoy and Sabotage, (c) a held-open wave calls reinforcements.

## 5. HUD and report (GF-6)

- **HUD:**
  - A TIER n numeral that grows without end.
  - The bar to the next tier, with the BEST tick.
  - A stronger tier-up pulse from tier 6.
  - A bark for each new tier past 5.
  - A State procedure label per band (lore-writer, `faction.government`: for example ROUTINE, ESCALATED, LOCKDOWN, PURGE).
- **Report:** "+N CRACKDOWN · TIER a -> b", NEW RECORD (or "was TIER n" against the best), and OP LOST with the kept list.

## 6. Stolen plans and Expunge records

- **Stolen plans, `q-crack-plans2`:** **(b), recommended: "the State has your face".** Every solo op run starts at +`PlansFace` (375) per Plans held, for good.
  - The card says it in tiers: "WARNING: every op now starts at TIER 1 (+750 Crackdown), for good."
  - **The markers roll only where that start applies** (EX-6): a solo op run. They never roll in co-op, the climb or a free raid; a test pins it.
  - Options: (a) +1,250 to this run only; (c) both.
- **Expunge records:** -1,000 on this run's meter, never below 0.

## 7. Co-op

**The room plays at the highest meter among the pilots whose own run is this op**, without any Plans start (no markers roll in co-op). With nobody mid-run, it starts fresh. After the mission, each such pilot takes the room's end meter. A guest outside the run plays a free raid: no meter, no record. The quit rules are in section 2.

## 8. The climb

**A climb is one run, fresh at alert 1.** It closes `q-crack-climb`.

## 9. Saved games, `q-saves`

**Recommended (c), from EX-1:**

- **The disk autosave is on by default:** one file per campaign, written at today's points, with a loss written before anything else. The title gets CONTINUE and NEW CAMPAIGN, and 3 slots later.
- **A save code exported mid-run resumes at that op's start:** fresh meter, full armour, a new run. So a kept code can never undo a loss.
- **No automatic copy** when quitting at a stop, and no SAVE CODE button on the stop screen. The garage and the title keep it, for moving machines.

Options:
- (a) Autosave, with a code that resumes at the last stop (a kept code makes a wipe free).
- (b) The code only, as today.

## Questions for kr0

- `q-crack-step`
- `q-crack-quit`
- `q-crack-scale`
- `q-crack-plans2`
- `q-crack-record`
- `q-saves`

`q-crack-climb` closes with section 8.

## What the paused build keeps and redoes

- **Keeps:**
  - `RulesProfile.CrackStart`, the silent start tier and the 30 s first patrol, and `CrackdownGained`.
  - The bank call at extract and death, the report's +N, and the HUD bar.
  - The Stolen plans and Expunge records names and the two-press confirm.
  - The co-op wire and `RoomCrack` (now filtered to this op's run).
  - The protocol bump.
- **Redoes:**
  - `CampaignSave.Crackdown` becomes the run's meter (`OpProgress.Crack`, plus the climb's).
  - The tier arrays become the formula and the director.
  - Plans become `PlansFace`.
  - `LoseRaid` becomes "lose the op", with the crash retry.
  - The code resumes at the op's start.
  - Records, the HUD numeral, the BEST tick and the stakes lines are new.
  - The save and code versions bump.
- **Goes:** `StepCrack`, `CrackHold`, `RetryHold`, the 60 s `InRaidCrack` writes, and the checkpoint rewind.
