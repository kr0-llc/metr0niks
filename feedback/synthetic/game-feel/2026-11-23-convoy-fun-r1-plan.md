# Game-feel plan review: Convoy fun round 1 (2026-11-23)

**Verdict: concerns** (plan mode, on paper only; cannot pass a build). No block: the plan is aimed at the right causes and its views answer the earlier readable 0 and fair 0. Fix the items below before the sweep.

Graded against: Player moment and Fun criteria in `design/plans/2026-11-23-convoy-fun-rounds.md`, and the 2026-11-22 playtest summary.

## Will the knobs and views hit the criteria?

- Winnable: likely yes. Armour 1.5, solo aggro 1.0, gate response end and the dock changes all attack the melt at the furnace gate (summary P1). Views 1 to 5 cover every item in criterion 5.
- Too easy: this is the main risk. Nine solo levers move together and none has a ceiling (GF-1). Solo ends up stronger than duo on armour and dock pay. Criteria are floors only.
- Clock: the plan's own check is off by about a minute (GF-2): 3:59 + 2:30 - 6:00 = 0:29, not 1:30. At 0:29 one slow clamp breaks criterion 3.

## Findings by severity

| Id | Sev | What | Route |
| --- | --- | --- | --- |
| GF-1 | high | Solo levers stack, no ceiling; solo can beat duo on ease | architect |
| GF-2 | high | Dock-arrival arithmetic wrong (1:30 vs 0:29) | architect |
| GF-3 | high | D175 unbuilt; a post-DELIVERED loss is a fair 0, yet criterion 7 needs fair at least 1 | kr0 |
| GF-4 | medium | "Pull enemies off the truck" conflicts with the 12 m stay-near rule; aggro 1.0 may do little | architect |
| GF-5 | medium | Bot-only, 3-of-5 criteria are noisy and say nothing on fun; add seeds, a weak bot, one human run | architect |
| GF-6 | medium | Clean runs may never feel the clock; add a 0:30 to 1:30 dock margin ceiling | architect |
| GF-7 | medium | Clamp target is solo only; duo has no target; solo could become a non-event | architect |
| GF-8 | medium | Radio may slip whole, but the Player moment promises Dao's fork line | architect |
| GF-9 | medium | The 985 m last leg stays dull; add a "no 90 s without a beat" criterion | kr0 |
| GF-10 | low | Readable captures should be mid-fight, with fork-split and left-pilot cases | implementer |

## Are the criteria measurable?

- Measurable now: 1, 2, 3, 4, 6 (counts from the sweep and `ClampTell` and `ClampOn` events).
- Needs a rule: 5 and 7 are judgement. Define "visible" as seen in a capture with 8 or more enemies on screen, and give a pass line for "clock meaning on the first roll".
- Missing: ceilings (too easy), a weaker bot, a human run, a duo clamp target, a dock-margin band.

## Suggested changes to the criteria

1. Criterion 1: add "and at most 4 of 5 deliver"; seeds 4 to 13.
2. Criterion 3: add "dock arrival 0:30 to 1:30 for the ace".
3. Criterion 6: add "at most 80 percent solo; pair kills in at least a third".
4. Add 8: one hand-played solo and one duo run by kr0 or the playtester.
5. Add 9: no 90 s of act 3 without a stop, clamp, add or radio line.

## Not checked

Overheat and truck speed feel, fork reasons, left-pilot exploits (exploit-hunter), and any real feel: no captures or sweep were supplied.

JSON: `feedback/synthetic/game-feel/2026-11-23-convoy-fun-r1-plan.json`
