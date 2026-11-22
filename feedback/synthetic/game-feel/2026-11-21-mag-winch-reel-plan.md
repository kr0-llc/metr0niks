# Game feel: mag-winch latch and reel pulses (plan)

**Verdict: concerns** (plan mode, every finding on paper). Rubric for the plan: readable 1, responsive 2, satisfying 1, on-theme 2, fair 1.

The core is right: the pulse lands on the release tick with no ring and no ATB, the halo already lasts exactly as long as the stun, and three clanks with a rising ratchet fit the Breaker. Four things break the plan's own Player moment and Fun criteria and should change before build (GF-1 to GF-4).

## High

- **GF-1 Reach.** 3 x 8 m = 24 m. A drone latched at 40 m ends at 16 m (at 33 m: 9 m); today's one-shot yank lands it at 7 m. Try: the 3rd pulse reels home to `WinchStandoff`, or `WinchPulseDist` 11.
- **GF-2 Stun runs out.** 1.5 s from the latch. At the plan's own relaxed 0.4 s a pulse, the last yank ends at 1.47 s: 0.03 s left (criterion asks 0.5). Brisk 0.27 s: 0.45 s. Try: `WinchStun` 2.0, or pause the stun clock during a pulse's `KnockT`.
- **GF-3 No pile follow-up.** Winch and pile share Arm-L (`Parts.cs` 9). Rewrite the walker moment: gap-closer for a light-gun or shotgun burst on a staggered walker, or the partner's pile in co-op.
- **GF-4 DENIED after the reel.** After the cable lets go, a 4th mash click hits `RaidCombat.cs` 71 and emits `HeavyDenied` (ATB empty; a Miss latch also sets `Retract`). Swallow RMB for about 0.5 s after `WinchRelease` and through a Miss retract.

## Medium

- **GF-5 Same gesture as the ring.** Ring-trained 1 s holds give releases at 1.05, 2.1, 3.15 s: the 3rd is lost. A button still held from an auto-Miss launch may fire a stray pulse: count only presses that begin after the latch. Make the latched HUD look nothing like the ring (draining arc, other colour, pips), give the press a clutch tick, and show "CLICK RMB · REEL" on the first latch.
- **GF-6 Dead pulses.** A drone at 7 m standoff: further clicks move nothing (latch at 12 m = 1 live pulse). Release at once with a "home" reason and a drum-lock clunk.
- **GF-7 Self-pull motion.** Mech pulses are 30 m/s (dash 22 m/s) in three stop-start jerks with random trauma. Use a directional push and FOV widen for mech pulls, trauma only for enemy arrivals; make pulse 3 the biggest; chain a buffered pulse without a zero-speed tick; try 24 to 26 m/s or an ease-out for mech pulls.
- **GF-8 High anchors.** GDD promises "yanks a sniper off its perch"; the plan may keep a perched sniper heavy, which drags the pilot into its tower's base. Decide before build; show a ground stop tick under wall anchors.
- **GF-9 Sound slots.** The cue table holds 127 of 128 RateGate slots (`StunFx.cs` 39). Build the clank and snap as HlSynth voices like the stun crackle, or name the freed slot.

## Low

- **GF-10 Release reasons.** One "cable snap" for all. Spent = drum lock, timeout = slack sag and low fizzle, target gone = whip free, snap or overheat = twang. Hold the Miss retract view until release.

## Feedback each beat needs

| Beat | Mechanical | Audiovisual | Emotion |
| --- | --- | --- | --- |
| Launch release | latch, 20 x grade, stun on Perfect | grade stamp, cable shot and bite; Perfect: big stun halo plus the 5-frame hold | "got you" |
| Latched, idle | 3 s arc, 3 pips | cable slack and swaying, arc drains (not a ring) | invitation to act |
| Press | none | clutch tick, cable creaks taut | wind-up |
| Release (pulse) | yank 8 m, same tick | taut snap, clank plus ratchet, pip spent; enemy pull: arrival thump; mech pull: directional push and FOV | each pulse its own hit |
| 3rd pulse | last yank | biggest clank, drum lock, pips flash | finisher |
| Release | cable off; grace swallows clicks | distinct sound per reason | clear end, never DENIED |
| Punish | stun left 0.5 s or more | halo shrinks over its last 0.2 s | "now" |

## For build mode

Captures needed: a drone at 35 to 41 m (Perfect and Good), a walker, a wall at street and roof height, a sniper on a perch; solo and co-op; plus a log of release times per pulse and the stun left at the last yank's end.

Not checked: co-op readability and Tandem stun chains, balance against pile and Buster, ATB refill during a latch on high-power builds, campaign effects. Full list in the JSON.

Report: `feedback/synthetic/game-feel/2026-11-21-mag-winch-reel-plan.json`.
