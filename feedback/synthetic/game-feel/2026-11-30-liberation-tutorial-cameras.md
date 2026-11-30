# Game feel: First Light tutorial (S6) and Liberation cameras (S7), plan mode

**Verdict: concerns** (on paper; nothing is built yet, so every finding is `on_paper`). No 0 on readable, responsive or fair.

The beats run in a good order: verbs from the cheapest to the dearest, safe (half damage, Crackdown clock frozen), solo first run only, and the junction box hands straight to the cameras. **Gate the start (a) is the right default over before LIBERATED (b):** under (b) a pilot leaves the zone mid-wave to hunt a camera, which pauses the fill, and a missed camera holds a block that is already won. The main gap is kr0's ask, "onboarded, including for heavy weapon use": as planned, the HEAVY beat can finish without the heavy ever being used well, or at all.

Rubric (whole plan): readable 1 · responsive 1 · satisfying 1 · on-theme 2 · fair 2.

## Findings

| Id | Sev | Level | Finding | Fix (knob) |
| --- | --- | --- | --- | --- |
| GF-1 | high | second | The HEAVY beat can end with no heavy hit. The minigun downs the 112 hp walker in 5.1 s (22 dps vs armour), and the second walker's fall ends the beat whatever kills it. The line names RMB but not hold-then-release; a click is a Miss (under 0.69 s). | The tutorial walker takes x0.25 from light guns until a heavy lands; the second walker needs a heavy hit too; strip line HOLD RMB · RELEASE ON RING (26 chars); Dz33 gives the 1 s count |
| GF-2 | med | second | The player moment is the first Perfect, but a Perfect does 90 and cannot down 112 hp. It knocks the walker 19 m away, then you plink it. A Miss passes the beat. A retry waits 1.5 s + 6 s. | Tutorial walker 80 hp (a Perfect kills it: double-scrap Perfect kill); pass on Good or better; ATB refill 2 s during the beat; a ring at the 7.3 m pile reach on the target marker |
| GF-3 | med | minute | "No beat waits over 45 s" is a criterion with no mechanism behind it; a stuck pilot gets one Dz33 line, then silence | A hint ladder per beat: re-prompt at 15 s, an explicit line at 30 s, an ease at 45 s (drones lower and closer, Perfect window widened to the Good band, box ring at 2x reach); seconds taken in `TutBeat` |
| GF-4 | med | minute | "Each pop says where a wave will come from" has no view behind it: the juicer list has the pop, the marker and the arrow, nothing linking a camera to its sector | A red arc on the zone ring per broken camera's sector, held until that wave lands; wave 1 from the last camera's sector (the break order is a choice); budget the pop (one 4-damage round breaks it) |
| GF-5 | med | raid | Every repeat, Sweep and co-op Liberation opens with 40 to 90 s of walking and three one-bullet pops, and nothing shoots back (Crackdown tier 1 needs 300 points, there is no trickle) | **kr0:** put all three cameras in sight of the approach or the near zone edge (target 30 to 60 s); option: on non-first runs, entering the zone with cameras standing calls wave 1 with +1 unit per standing camera |
| GF-6 | med | campaign | The first session grows: tutorial 2-4 min + cameras 0.5-1.5 + Liberation 5-9 + stop 1-2 = 8.5 to 16.5 min to the Uplink drop, against S3's under 15 min | `tut-*` marks in order along the insertion-to-zone street, junction box at the zone's near edge, beat path 90 m or less; re-check S3's criterion with the tutorial in |
| GF-7 | low | minute | "The only mech they've got" rests on five Dz33 lines; the street never changes | The splice flips nearby lamps to Krew pink (the relay lamp reused); the tutorial units come for the box; Dz33's last line counts her one mech (lore-writer, critic) |
| GF-8 | low | second | SKIP TRAINING is hidden in Esc; JET AND DASH puts two verbs in one beat | ESC · SKIP TRAINING under the strip for MOVE's first 10 s; a tick per verb on the JET/DASH line |

## Numbers behind it

| Item | Value |
| --- | --- |
| Walker hp, alert 1, tier 0 | 160 x 0.70 = 112 |
| Minigun vs walker | 11 x 4 x 0.5 = 22 dps, 5.1 s to kill (overheats about 7 s) |
| Pile Perfect / Good / Miss | 90 / 45 / 22.5; reach 7.3 m (`HlTune.PileReach`) |
| ATB refill at power 100 | 6 s; Miss retract 1.5 s |
| Drones, tier 0 | 42 hp each, about 1 s of minigun |
| Insertion to zone edge | 60-90 m, 7.5-11 s at 8 m/s |
| Camera to camera (120 degrees, 30-55 m) | 52-95 m, 6.5-12 s |
| First-timer beats (estimate) | 70-165 s + about 15 s of lines |

## What is good

- Verbs come cheap to dear and each beat ends on its own input; the dash-less legs case is handled.
- Half damage, a frozen clock and no wave calls make 0 deaths realistic; tutorial units pay as usual, so the beats are not dead time for the bank.
- The HOLD E beat revealing the cameras chains the tutorial into S7 with no seam.
- Co-op and the Sweep never train; the `Trained` bit is outside `SkipBits`, so a loss replays the plain Liberation.

## Routes

GF-1 to GF-4, GF-6 to GF-8 to the architect; GF-5 to kr0 (the gate's repeat-run shape). Build mode after S6: a playtester's per-beat times, captures of the HEAVY beat (grade stamp, kill) and a camera-to-wave-1 sweep on repeat runs.

Not checked: exploits (exploit-hunter), Dz33 text and canon (lore-writer, narrative-consistency), spot geometry (city-planner), co-op camera phase. RAG still wanted: `lore:ask "State security cameras street"`, `art:find "vault camera mesh"` (does it read at 30 to 55 m?).
