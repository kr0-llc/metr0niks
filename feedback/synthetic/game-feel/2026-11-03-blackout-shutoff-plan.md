# Game feel: Blackout shutoff plan (2026-11-03-blackout-shutoff-plan)

**Verdict: concerns.** Mode plan, basis on paper, so no better than concerns. No block: the rule is readable in intent, responsive (instant cast) and fair in design. Rubric (readable / responsive / satisfying / on_theme / fair): 1 / 2 / 2 / 2 / 1 at the weakest finding, none at 0.

## Short answers

- **Clear payoff, not trivial?** Yes on paper. 10 s is about 2 walker kills or 6 to 7 drone kills with the minigun (44 dps, 160 HP walker, 60 HP drone). The kills refund +10 to +14 Bandwidth, so the net cost is about 26 to 30 of 40. With 2 to 4 casts a raid it is a wave skip once, not a spam (GF-3).
- **Boss 3 s shrug?** It reads as resistance only with its own cue: a boss stagger pose, a different note, a resist segment on the boss bar, and a first-boss hint (GF-2). Without that it reads as a bug.
- **Cues the player must get:** same off glyph on every kind and a ring that lasts the whole window (GF-1); a 2 s reboot warning (GF-1); a drone fall long enough to be seen after the map closes (GF-7); music duck for the quiet (GF-8); card text on bosses and out-of-range snipers (GF-6).

## Answers to the plan's questions

- (a) Late entrant: keep "time left" (GF-4). Add a 0.5 s floor so nothing flickers.
- (b) Latched tick: release and disable it (GF-6).
- (c) Night: not a feel question; no opinion.
- (d) Sniper stays perched while off: yes, and mark it on the card (GF-6).

## Findings (8 of 10 used)

| Id | Sev | Level | Dimension | Point | Routes to |
| --- | --- | --- | --- | --- | --- |
| GF-1 | high | second | readability | Off state needs a glyph on all kinds, a lasting ring and a reboot warning; dim emissive alone is thin | juicer |
| GF-2 | high | raid | feedback_juice | Boss 3 s needs a resist cue and a bar segment or it looks like a bug | juicer |
| GF-3 | medium | minute | reward_cadence | Net cost about 26 to 30 after refunds; fine, sweep casts per raid | architect |
| GF-4 | medium | second | readability | Entrant time-left rule is right; add a 0.5 s floor | architect |
| GF-5 | medium | minute | fairness | Reboot spike beside the player; add about 0.6 s grace and reset wind-up | architect |
| GF-6 | medium | minute | readability | Tick release and sniper perch need cues and card text | architect |
| GF-7 | medium | second | pacing | 0.4 s map hold can hide the drone fall; make it 1.2 to 1.8 s | juicer |
| GF-8 | low | second | pacing | Keep 10 s; duck the music; upgrades cut cost only | juicer |

## Top risks in the player's words

- "The walkers stopped and I was not sure whether the game froze." (GF-1)
- "I spent 40 and the boss moved after three seconds." (GF-2)
- "The Blackout ended and a walker I was standing next to hit me at once." (GF-5)

## Knobs suggested (architect decides; nothing was changed)

- `BossBlackoutFrac` 0.3: keep. `BlackoutCost` 40 and `BlackoutRadius` 24: keep, sweep after the autopilot logs.
- New: reboot grace about 0.6 s, entrant floor 0.5 s, drone fall 1.2 to 1.8 s.

## Not checked

No capture, play log or sweep. Verifier should log per raid: Blackout casts, kills inside the window, net Bandwidth per cast, damage taken in the 2 s after reboot. Also unchecked: co-op overlapping circles, exploit angles (exploit-hunter), Mk II and III cost steps.

Files: `/home/kr0/development/metr0niks/feedback/synthetic/game-feel/2026-11-03-blackout-shutoff-plan.json`
