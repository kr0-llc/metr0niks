# Game feel: Juggernaut extraction boss (build, captures only)

**Verdict: concerns.** No block. The throw ring and the dodge window are readable and fair on paper. Three things need work before kr0 plays: the sky lags the boss (GF-2), the grab is not readable at 40 m (GF-6), and walk, gallop and charge look the same from the front (GF-1). Basis is stills and arithmetic, no play session. Rubric (build): readable 1, responsive 1, satisfying 1, on-theme 2, fair 2.

Not found: the implementer, tech-artist and juicer notes under the plan are not in this worktree's BOARD.md. I graded the plan's Player moment and criteria (a) to (h) from the images.

## Fun criteria

| | Result | Frame |
| --- | --- | --- |
| (a) day, then night 30 s later, signs after lamps | pass (stills) | r2-07-strip: 0 s day, 30 s night with lit rooms and signs, no pop in stills. The motion is unseen. |
| (b) 40 m in under 8 s, never outruns a mech | pass (paper) | 40 / 5.46 = 7.3 s; gallop is capped at 8.0 for a mech at 8.0 |
| (c) ring seen before it lands, rookie at most 2 hits | not checked | no scripted runs; on paper the ring is up 1.9 s before the hit |
| (d) shooting the held drone cancels the throw in 0.3 s | not checked | no capture |
| (e) autopilot rates | not graded | kr0's choice |
| (f) zone reads huge, fight inside 80% | not checked | no 07 zone capture; the strip shows a pad ring only |
| (g) walker, drone, Bulwark are three units, boss red | concern | 04-lob-in-flight: drone, walker and boss all red (GF-9) |
| (h) look cost night under 1 ms, day under 0.3 ms | concern | measured as no more than the old look (day 3.416, night 3.502, old 3.477 ms); no absolute look cost |

## Findings by severity

- **GF-2 (high), the sky lags the boss.** At 10 s the blend is 0.07 (day); dusk shows at 20 s. The boss lands at 2 s and first throws at about 6 s, both in full day. The Player moment says the sky dims as the giant drops. Fix: ease-out start of `NightBlend` or `NightTime` 30 s (Sim/HlTune.cs, Raid.cs). Route to the architect.
- **GF-1 (medium), gait at 40 m.** `sheet_walk_40m`, `sheet_gallop_40m` and `sheet_charge_40m` show the same upright frontal stride. Side view separates charge (fist forward, torso pitched) but not walk from gallop; no flight beat is visible. Fix: more lean and bob at gallop, dust per fist plant (JuggernautRig.cs).
- **GF-6 (medium), grab telegraph.** `real_raid_grab_throw_release.png` shows a boss a few pixels wide and no clear drone. `01-hold-side-40m` reads well (drone overhead, red dotted arc to a ring). Nothing shows the pluck or the sound. Fix: a red line boss to target and a sting at grab start (FeelCues.cs).
- **GF-4 (medium), ring.** Readable in day and night; locked is a thick solid ring, unlocked is thin pink rings (`02-` vs `03-` frames). The ring is gone during the lob (`04-lob-in-flight`), and it looks 3 to 4 m across while the 14 band reaches 7 m. Fix: keep the ring to impact and draw the 7 m band (LobView.cs).
- **GF-7 (medium), pose vs canon.** `sheet_walk_side` fist hangs at the knee, torso upright; canon `anim-lope-v1` plants the fist and stoops. Known mesh limit; the grab and hold arm-up poses match `anim-fight-v1`. Fix: more stoop, art thread for the longer arm.
- **GF-9 (medium), red on red** (see criterion g). Give the held drone a rim.
- **GF-5 (low), dodge window fair.** At 60 ticks/s: tell 54 ticks, lock at 33, lock to burst 69 to 111 ticks, leaving 7 m at 8 m/s takes about 53 ticks. About 1 s spare. Risk is too soft: 26 of 100 armour, a walker dodges it.
- **GF-8 (low), burst vs rim.** `05-impact-f0` pink-red burst with debris, `f3` dust ring: it reads as a hit. No frame beside the zone rim or a sniper ring.
- **GF-3 (low), day to night stills clean.** **GF-10 (low), kiting** pointless but not unfair on paper; under 10 s of calm after the landing.

## Top fixes (files)

1. `NightBlend` ease-out start or `NightTime` 30 s: `unity/Assets/Hardlight/Sim/HlTune.cs`, `Raid.cs`.
2. Grab cue and held-drone rim: `Runtime/Feel/FeelCues.cs`, `LobView.cs`.
3. Ring persists to impact and draws the 7 m band: `Runtime/Feel/LobView.cs`.
4. Gallop lean, bob and plant dust: `Runtime/EnemyViews/JuggernautRig.cs`.

## For kr0's manual test (only a human can judge)

- Does the first dodge feel tense or trivial (GF-5)? Does the ring edge feel honest against the 7 m band?
- When the sky dims relative to the landing; whether the sting and the blend feel like one beat or compete.
- Whether the gallop feels faster than the walk, and heavy rather than tall.
- Whether the oh no lands at the grab, at 40 m and at 20 m, with sound on.
- Cancel by shooting the held drone: does it read within 0.3 s and does the stagger feel good?
- Burst vs the zone rim and a sniper ring in one view.
- Kiting the 90 m zone as a sprinter: does it feel pointless or hopeless?
- Whether the opening under 10 s of calm is too tight.
