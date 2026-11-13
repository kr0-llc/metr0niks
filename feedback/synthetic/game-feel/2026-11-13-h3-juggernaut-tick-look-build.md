# Game-feel: H3 Juggernaut and tick, animation and look (build)

Verdict: concerns. No 0 on readable, responsive or fair, so no block.
Basis: capture (stills only; no video, strip or play log). Motion claims are on paper.

Rubric (whole slice): readable 1, responsive 2, satisfying 1, on-theme 2, fair 2.

## What works (after captures)

- Block tell and hold at 40 m: a big red slab, unmistakable. Tell is 30 ticks (0.5 s), spread full at tick 21, pop-out 6 ticks. Early enough to react.
- Colour: boss reads government red, not pink, in every after frame I saw; the core lens is amber, where before it was cream.
- Boss line is heavy against the walkers; the tick pack keeps the lighter line.
- Close-range lope pose (lope-shoulder-1) shows the lean, hanging super arm and low fist: a gorilla stance in one frame.
- Sim hash unchanged and tests green per the notes; the fight rules are untouched, so fairness did not regress.

## Findings

| Id | Sev | Beat | What |
| --- | --- | --- | --- |
| GF-1 | medium | slam tell | At 40 m the slam is told by the red line, not the body: no visible crouch or overhead fist. Hold is 56 ticks (0.93 s), drop 4 ticks (67 ms): the pose must carry it. |
| GF-2 | medium | ricochet | `block-ricochet-40m` is identical to the held block; plate glow was cut 1.2 to 0.35 to stay red, so a hit may show nothing. Add a short pulse. |
| GF-3 | medium | core window | Amber lens about 20 px at 59 m. Visible and the right colour, but the only cue for the damage window. Pulse and vent slide not judgeable in a still. |
| GF-4 | medium | lope | Knuckle never touches the ground (1.2 m arc); skate 9.7 % passes on paper. Floating risk against "never floaty". Needs a motion strip or kr0 watching it. |
| GF-5 | medium | ticks | Six distinct bodies, but at range they are black domes with eyes; legs barely read, and on the wall they look airborne. 10.9 m/s still makes any step unreadable (open for kr0). |
| GF-6 | low | capture set | After set is not a like-for-like pair; `slam-contact-40m` shows no impact pose. |
| GF-7 | low | block | Flat box hides the head; fair, but thin on character until the shield part. |

## Plan criteria

- "Three-point with no visible skate, the plant beats named": not shown. Numbers pass (stride 7.0 m, cycle 3.2 s, plant share 0.72); motion unseen.
- "Block tell, slam hold, core window each a drawn held pose in a 40 m frame": block yes, core partly, slam no (GF-1).
- "No pink or orange on the boss": red throughout. The core lens is amber by design (the plan's lens `ff6a3a`), the only orange; keep it.
- "Six ticks read as six bodies, each with a step at 14 m": bodies yes, step not shown.

## Asks

1. Verifier: a slam strip (tell 0, 18, 40, 74, impact 78, 100) and one lope stride strip at 40 m from one fixed camera, before and after.
2. Implementer: GF-1 torso anticipation, GF-2 ricochet pulse, GF-3 lens size, in the view only.
3. kr0: watch the lope and slam in motion; decide the tick speed (BOARD open item).

## Not checked

Motion, land, roar, charge and stagger frames one by one, outline weight on a shared frame, reaction under real input. No Bash here: `report-check.mjs` and the commit were not run; the caller must run them.
