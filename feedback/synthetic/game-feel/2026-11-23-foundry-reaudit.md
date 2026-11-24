# Game feel: Foundry re-audit (audit mode, basis: played + on paper)

**Verdict: block.** The solo Warden scores 0 on fair (GF-1). Everything up to the terminal is at most `concerns`. The relay tour moved from 265 to 203 s on the autopilot, and GF-1's signs read well in hand. But the tour is still about 1.7x the 120 s solo budget. Evidence: the playtester's solo run (main 5920c5ca, GF-1 in), its captures 02 to 09, the orchestrator's pre-GF-1 autopilot legs, and the Warden probe in `tuning-runs/2026-11-23-foundry-warden.md`.

## The answers

1. **Relay tour vs budget: not within, not near.** Autopilot: 203 s (1.7x 120 s), measured before GF-1. Hand run: 283 s from wave 4's clear to the terminal, about 223 s without a 60 s nav snag, with the roof relay already spliced in wave 3. **Biggest lever: a breather that waits for a called relay** (GF-5). The breather is 8 s, not 5: the capture caught the countdown at 5. At 8 m/s that covers 64 m, but the roof and the smelter yard sit 94 and 118 m off the waves' path, so GF-1 points to relays the player cannot reach in time. Hold the breather up to 25 s while a pilot closes on an unspliced called relay, and the walk after wave 4 drops to about 132 m direct (about 20 to 30 s). A shorter splice hold saves at most 9 s and is not a lever. Without a rule change, the fallback is to move the smelter-yard relay within about 50 m of the x 130 leg (GF-6): about 60 to 70 s after wave 4.
2. **Solo Warden: yes, a fun-gate block.** The pilot died 3 of 3 times, after 6, 30 and 20 s. The fight needs about 185 s: the probe's op-2 kit is 182.7 s, the starter 185.0 s, so a better build does not rescue it. Incoming damage is 3.3 to 4.6 armour/s, so the fight needs 600 to 850 armour; a solo has 100 to 185. **None of the three suggested knobs clears it alone.** Legs 918 to 600 still needs about 500 armour. The 0.8 s lock only helps once you know where to stand. The bar fix is readability. **Smallest fix: teach the designed safe spot** (GF-2). Under the hull the riders cannot see you, the barrage cannot reach under 18 m, the claws only hit 4 to 12 m past the front edge, and the stomp waits for half hull health, which leg damage never brings. No Krew line or ground mark says so. The fix is view and text only. Then re-run with no god. If it still fails, solo riders 3 s apart with a 0.8 s Warden-only lock, then legs about 700 solo.
3. **Foundry as a playthrough: block** until GF-1 passes its bar: a no-god solo with a real step-5 build wins 2 of 3, with no death in the first 60 s.

## Top fixes, ranked

1. **GF-1 + GF-2 (high): make the solo Warden survivable.** First a Krew landing line plus a cyan under-hull shade while riders ride (quick fix). Then the solo knobs if needed: `HlWarden.RiderGap` 1.5 to 3.0 s and a Warden-only rider lock 0.5 to 0.8 s. Legs last.
2. **GF-3 (high): the boss bar shows the parts.** Add 4 leg and 2 platform pips that drain and crack, and flash the bar's edge on part hits. Capture 09: 77 s in, legs at 17% and 25%, bar full.
3. **GF-5 (high, kr0 rule): the breather holds for a called relay** (cap 25 s). GF-6 (move the smelter yard) is the no-rule fallback.

## Other findings

- **GF-4 (high):** budget miss, with numbers. A pair run and a post-GF-1 autopilot run are still needed.
- **GF-7 (medium, campaign):** 452 s to the terminal, then a 6 to 30 s death, loses more than 10 minutes. Target: drop to extract in 10 minutes or less solo.
- **GF-8 (low):** keep the 3 s splice under fire. It is the run's best beat (05). If new pilots die there, delay the first response drone instead.
- **GF-9 (low):** one queued toast lane. The wave call sits over OVERHEATED (06), and the JET chip sits under the RELAY label (04).
- **GF-10 (medium, carried):** each co-op pilot still gets the same NEXT RELAY.

## Rubric (worst per area)

| Area | readable | responsive | satisfying | on-theme | fair |
| --- | --- | --- | --- | --- | --- |
| Relay tour (GF-4, 5) | 2 | 2 | 1 | 2 | 1 |
| Warden solo (GF-1, 2, 3) | 0 | 1 | 0 | 2 | 0 |

## Numbers

| Measure | Value | Budget |
| --- | --- | --- |
| Autopilot, wave-4 clear to activation (pre-GF-1) | 203 s (roof 33, smelter 69, gantry 37, terminal 65) | 120 s solo |
| Hand, wave-4 clear to terminal | 283 s (about 223 s less the snag) | 120 s solo |
| Breather reach at 8 m/s | 64 m | relays 94 / 118 / 40 m off the path |
| Warden solo kill (probe, god, no adds) | 185.0 s starter / 182.7 s op-2 | GDD: about 4 min |
| Warden solo survival (hand) | 6 / 30 / 20 s | 2 of 3 wins wanted |

## Not checked

A Warden fight from under the hull (GF-2 is on paper), the pair budget, a post-GF-1 autopilot run, a real step-5 build, whether the zone reads as 55 m or as the terminal pad, the gantry nav snag for a human, and Convoy and Sabotage. RAG queries still needed: `lore:ask` "Warden riders blind spot under the hull" and `art:find` "Warden boss bar part pips".
