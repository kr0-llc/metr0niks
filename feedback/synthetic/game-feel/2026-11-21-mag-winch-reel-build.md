# Game feel: mag-winch latch and reel pulses (build)

**Verdict: concerns** (not block; the fun gate is open). Rubric: readable 1, responsive 2, satisfying 1, on-theme 2, fair 1. Basis: PlayMode harness stills plus `pulse-log.txt` (scripted input, no audio, solo only).

The drone moment, the core of the Player moment, works. A pulse starts 1 tick after the release (log 13 to 14). Reel home lands a 39 m drone at 7.00 m with 1.18 s of stun left (36 m run: 0.78 s), which beats the plan's 0.5 s target, and three pulses take 1.45 to 1.75 s of the 3 s latch. The latched HUD (cyan arc over the crosshair, three pink pips, "CLICK RMB · REEL") looks nothing like the timing ring. The taut cyan cable and the yellow stun halo read well in the side shots. Plan findings GF-1, GF-2, GF-4, GF-5, GF-6, GF-9 and GF-10 are addressed in code.

## High

- **GF-1 Sniper perch yank fails in the scene.** From the street the launch bites the roof edge and latches the wall (log 109), dragging the pilot under the sniper's gun. Latched by hand on the 16 m roof, the drum locks ("home", B 5) at 7 m flat while the sniper is still 15 m up, so it never falls (log 118, 120). GDD Parts promises "yanks a sniper off its perch". Fix: skip the perch's own edge on the launch ray, and do not count home until the sniper is off its ledge.

## Medium

- **GF-2 Mech pulls: no reel home, twitch finisher.** On a walker at 22 m the third pulse is 2.6 m in 5 ticks (log 81) under the biggest widen, push and drum turn. Past about 28 m a walker latch leaves you 5 to 13 m short, never "in its face". kr0: should pulse 3 reel a mech home too, mirroring GDD-D170 (1)? View-only fallback: scale the final widen and push by the yank's length.
- **GF-3 40 m Perfect lands at the frame edge.** At the latch the drone is a diamond at the left edge with no halo visible (`drone-perfect-39m-latched.png`). "It freezes stunned" happens off-screen. Add an edge-clamped stun mark at the cable end, or a short camera lead toward the anchor.
- **GF-4 No sound evidence.** Stills only. The clutch tick, the ratchet climb, the final clank, the arrival thump and the six release voices are unproven, and only B 0 and B 5 releases were logged. Capture one video with audio covering home, timeout, target killed mid-latch, and a wall pull.

## Low

- **GF-5 Walker pull ends inside its silhouette.** The slide after release ends 4.16 m from centre (log 84). From the top camera the mech and the walker read as one blob. Damp the slide or add 1 m to the heavy stop.
- **GF-6 Drone drifts past the stop.** Released at 7.00 m and stunned, the drone ends at 1.47 m (log 42, 44). Log the distance per tick after the release; if the yank's velocity carries, zero it at home.
- **GF-7 Idle cable reads like the aim line.** The slack cable is a thin pink line. Use dim cyan at 2 to 3 px so the street shows the latch, not only the HUD.
- **GF-8 Two wordings.** "CLICK RMB · REEL" (hint) and "REEL: CLICK RMB" (heavy line) show at once on the first latch. Use one string.

## Fun criteria (plan, BOARD.md 97)

| Criterion | Result |
| --- | --- |
| Each pulse its own hit within 1 tick | Motion yes (1 tick). Sound unproven (GF-4) |
| 3 pulses fit in 3 s | Yes: 1.45 to 1.75 s |
| Stun left at the last yank and drone distance logged | 1.18 s / 7 m (39 m), 0.78 s / 7 m (36 m) |
| Good or Miss still useful | Good at 31 m reels to 7 m. Miss latch not captured |
| Wall pulse a hook, not a teleport | Taut cable and 8 m yanks over 0.27 s. Motion feel not seen in stills |
| No click eats a ring or says DENIED | EditMode tests only, not seen in a capture |

## For sign-off

Fix GF-1 (or get kr0 to accept that sniper yanks only work from roof height) and capture GF-4's video. A co-op capture is still owed (plan brief). Not checked: co-op, Miss latch, the other release reasons, buffered chaining, the roof wall. Full list in the JSON.

Report: `feedback/synthetic/game-feel/2026-11-21-mag-winch-reel-build.json`.
