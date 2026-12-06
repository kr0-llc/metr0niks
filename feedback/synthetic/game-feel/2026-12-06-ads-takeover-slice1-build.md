# Game feel: Undercity ads takeover, slice 1 (build)

**Verdict: concerns** (not block). Rubric: readable 1, responsive 2, satisfying 1, on-theme 2, fair 2.
No zero on readable, responsive or fair. The takeover has no effect on gameplay, so it cannot be unfair.

Basis: the verifier's straight-on captures (`art/hardlight/playtest/2026-12-06-ad-takeover/`, strip.jpg, raw/, gifs) plus the code's numbers. There is no chase or top-down frame, no audio and no reduced run.

## What works (capture)
- Every face shows whole on the dark glass. The State red poster and the robot LOYAL read as the State; the Krew faces (THINGS ARE NOT OK, EAT REAL FOOD, BE FREE) pop in pink and cyan. The flip is an unmistakable change.
- In front-3s, 4 of 4 captured screens are Krew, and the taken column is 4 of 4 Krew. No strobe and no bloom past the screen in any frame.
- The quiet window is set right for the boss: the front is done by 6.95 s, nothing moves from 7 to 10 s, and the boss lands at 8 s.

## Findings
**GF-1 (high, minute) The State wins the first half of the hold.** Share = raw `Charge`, and `ChargeTime` is 90 s. All screens are Krew at 7 s, then about 85% go back to SIGNAL RESTORED between 10 and 16 s. The Krew hold the majority only after about 45 s, and later still if the squad steps out of the zone. The hold capture shows 3 of 4 screens RESTORED, at a synthetic charge of 0.5 that a real raid reaches only at about 45 s. That is not "losing ground as the zone charges"; it reads as "the hack failed".

| t after activation | 10 s | 15 s | 30 s | 45 s | 60 s | 90 s |
| --- | --- | --- | --- | --- | --- | --- |
| Krew share now | 11% | 17% | 33% | 50% | 67% | 100% |
| try: min(0.85, 0.5 + 0.5 Charge) | 56% | 58% | 67% | 75% | 83% | 85% (taken: 100%) |

Knobs:
- Apply that share formula in `KrewTakeoverView`.
- Show RESTORED for at most 2 s of a 3 to 6 s slot, then a 0.4 s mosh back to Krew: the State cuts in but never settles.
- Set the capture ramp to secs/90, with hold frames at 15 s and 45 s.

**GF-2 (medium, minute) No splice tease in evidence.** The splice-flash frames (0.55 s) equal the front-1.5 s frames on all 4 screens. A screen in reach would show a tear of 0.63 to 0.9, so these screens are all past 80 m from every relay: the tease is unproven, not broken. The Krew frame lasts only 0.4 s (`SpliceFlashFrom` 0.35 to `SpliceFlashTo` 0.75), and the player is mid-fight with the splice responses.
Knobs:
- `SpliceFlashTo` 0.75 to 1.25 s (0.9 s of Krew face, still 2 changes).
- `SpliceRadius` 80 to 120 m, or a slice 2 test that puts at least 1 screen within 80 m of each relay.
- Recapture with a screen in reach.

**GF-3 (medium, minute) SIGNAL RESTORED on vertical glass.** Only `w-state-restored` (Wide) was built; the plan said `v-state-restored`. In hold--s9 the card fills about 28% of the glass height and the rest is black, so from top-down it reads as "screen off", not "State back". 3 of the 4 captured screens are vertical.
Knob: add Vertical and Square restored faces at the r2 fix (art-director, kr0 marks), covering at least 70% of the glass. Until then, fill the letterbox with the State scan backdrop.

**GF-4 (medium, raid) The big moment is unproven from the player's camera.** Seen per screen, the flip is strong. The fun criterion (one wave of pink from the terminal, at least 3 screens flipping in frame within 3 s) needs chase and top-down frames at 0, 1, 2 and 3 s from the terminal. It also needs the plaza eye tearing into the slashed 0, and a listen to the 0.6 s sting. The front reaches 60 m at 1 s, 90 m at 1.5 s and 180 m at 3 s. If fewer than 3 screens sit within 180 m of the terminal in the chase view, that goes to slice 2's placement work.

**GF-5 (low) Hold flips are hard cuts** (`Blend = 0`), so they read as an ad rotation, not a fight. Knob: a 0.4 s tear and mosh on every hold side change (none when reduced; still under 3 a second).

**GF-6 (low) Restores land mid-boss.** The first slots fall between 10 and 16 s, during the boss's opening attacks, where nobody looks. Knob: `QuietTo` 10 to 14 s (keep `QuietFrom` 7). Mirror it in `HlKrew.hlsl` and the test.

**GF-7 (low, raid) Payoff gaps.**
- (a) With share heading to 1.0, the UPLINK TAKEN lock has almost nothing left to flip. The 0.85 cap from GF-1 leaves about 15% of screens for the lock to snap within its 0.8 s spread.
- (b) UPLINK HACKED, the line that names the event, exists only as a Wide face, and 0 of the 4 captured screens show it. Knob: add a Vertical variant (r2 draft).

## Answers to the brief
- **Big Krew moment:** yes, screen by screen. From the player's camera it is not yet shown (GF-4).
- **Splice tease:** not seen in any capture, and too short on paper (GF-2).
- **Hold as a Krew win:** no. The State wins until about 45 s (GF-1, GF-5).
- **Quiet window round the 8 s boss:** right at 7 to 10 s. Push the first restores to 14 s (GF-6).
- **SIGNAL RESTORED on vertical screens:** readable up close, a dark panel from afar (GF-3).
- **What a player will miss:** the splice flash, the mid-boss restores, and UPLINK HACKED on non-wide screens.

## Not checked
- Audio by ear.
- The reduced-effects run.
- A moving, chase or top-down camera.
- The plaza figure and the bloom on the slashed 0 (reviewer m7).
- The lamp stutter.
- A guest peer, and a Krew-held revisit by play.
- The real-raid hold timing (the capture's charge ramp is synthetic).

Brief: `feedback/synthetic/game-feel/briefs/2026-12-06-ads-takeover-slice1-build.yaml`.
