# Game feel: Hardlight playthrough fixes (build)

**Verdict: concerns. No block.** The slice is Done by the gate (no 0 on readable, responsive or fair).

Request `2026-11-07-hardlight-playthrough-fixes-build`, change `2ab1f1e`. Graded against the brief's player moment and five fun criteria, the BOARD plan, `hardlight.md` Controls, the three verifier captures and the play log.

## Fun criteria

| Criterion | Status | Basis |
| --- | --- | --- |
| Map toggle instant both ways, any time scale | Likely. Blend 0.12/0.08 s unscaled, paper map the same, SetOpen 1.7 to 4.4 ms. Not timed by hand, and the test lets one long frame through (GF-2) | on_paper + test |
| Cursor starts on my mech | Met. `netsight-open.png`: cursor at the mech's feet (9, 1, 278). The first frame is cluttered (GF-7) | capture |
| Under a deck: down hits the floor, up hits the underside | Met. Street 12.6 m ahead at pitch 30; underside at y 13 at pitch -35. The torso diamond sits off the crosshair (GF-1) | capture |
| Second raid one Ready away, nobody to the title | Host side met in loopback PlayMode; guest side unproven (GF-4) | on_paper + test |
| Only my own heavy on my HUD | Scoping is thorough in code and EditMode tests; nothing captured (GF-3) | on_paper + test |

## Rubric (slice)

readable 1, responsive 1, satisfying 1, on_theme 2, fair 1.
Responsive and fair are 1 for lack of hand play and co-op evidence, not because of a defect we saw.

## Findings

- **GF-1 (medium, second, readability, capture).** Under the deck the torso diamond does not sit on the crosshair even when the torso has settled: about 110 px below at pitch -35, about 45 px left at 30. `HlFeel.TorsoScreen` draws the eye-based `AimPitch` (Raid.cs:220) from the muzzle, which is 1.2 x scale lower and offset (RaidCombat.cs:17). Rounds go from the muzzle to the aim point, so the crosshair is right and the diamond is wrong. The close, steep aims this slice opens make the gap large. Fix: draw along muzzle-to-aim, turned by the remaining yaw lag; test that a settled torso puts the diamond at the screen centre.
- **GF-2 (medium, second, feedback_juice, on_paper).** `NetsightPlayTests.cs:74` passes with `|| frames <= 1`, a frame of any length. That is how a 0.8 s close stall once passed. The eval check had 0.69 s of latency. Fix: assert every toggle frame is under 50 ms, and have someone press Tab by hand mid-fight and during hit-stop with a frame-time log.
- **GF-3 (medium, second, feedback_juice, on_paper).** A partner's heavy is cut to shards and a sting at falloff (35 to 100% volume). Correct by the plan, but nothing shows the "I see the burst over there" half. Capture a two-build Perfect at 20 m and 60 m. If it does not read, enlarge the partner Perfect's world burst, still nothing on my HUD.
- **GF-4 (medium, campaign, downtime, on_paper).** The guest is the pilot kr0 saw dropped. Report, then Continue, then the co-op garage, then Ready, then a second Setup is untested on the guest side (R2-5). The host's double toast also reads as a glitch.
- **GF-5 (low, raid, fairness, to kr0).** R2-1 and R2-3: a guest can lose an extract the team made, or take a death for leaving a room that has already ended. Label the Dropped overlay's Leave; kr0 to decide on a protocol bump.
- **GF-6 (low, second, agency, capture).** The nearest floor reachable under the deck is 12.6 m from the feet, and the lens is 0.7 m under the underside. The criterion is met, but "at my feet" is not. If wanted, ease the lens in at steep pitch rather than raising `DeckPitchHi`.
- **GF-7 (low, minute, readability, capture).** At map open, "P1 (YOU)", "0 M" and the cursor ring stack on my icon. The pods show "REPAIR" over "REPAIR READY". Hide the distance under 2 m and show one pod label.
- **GF-8 (low, minute, readability, capture).** The "PODS 2" band is a dark bar across the right half of all three captures (`HlPodHud`/`PodWatch`, pre-existing). Size the backing to its text.
- **GF-9 (low, second, readability, capture).** Pitched up under the deck the lens drops to 2.7 m and my mech covers the left third of the frame. Stipple the local mech below its eye, or widen the shoulder.

## Loop walk

- Second: Tab and both aims are delivered. The diamond's lie (GF-1) is the one thing a player will notice on the first trip under the overpass.
- Minute: map open is fast, but its first frame is cluttered (GF-7, GF-8).
- Raid: no new loops; edge losses for the guest (GF-5).
- Campaign: going again is a real win for co-op retention once the guest path is proven (GF-4).

## Not checked

Hand-pressed Tab; any two-build session; closing the map after a collapse, in play; leaving the deck with pitch held at 30; the idle 22 s death (outside the slice); R2-2; partner audio levels.
