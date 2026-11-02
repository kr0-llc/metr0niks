# Game feel: Hardlight Raid slice, M1 plan

2026-11-02 · game-feel · `plan` mode · basis: on paper (no capture, play log or sweep yet)

## Verdict: concerns

M1 is the right slice, and the Player moment is a good target. The 10 m conversion is only half done, though. The plan scales lengths and sets the mech's speed, but leaves every other speed, the dash and the walker charge to chance. The 8 m/s figure was felt on InkPoc's 3.4 m mech. The chase camera has no room under the 11 m deck where the Player moment happens. The span drop rule is written three different ways. And nothing in M1 makes the district a climb. None of this blocks the plan; all of it is cheap to fix before the implementer starts.

Rubric (plan as written): readable 1 · responsive 1 · satisfying 1 · on-theme 2 · fair 1.

## Answers to the architect's questions

- **Speed, about 8 m/s:** a sensible start for 10 m (29 km/h), but not "InkPoc's feel". InkPoc moved 1.9 mech heights a second; this moves 0.8. Sweep 6, 8 and 10 m/s, and set acceleration to 0.4 to 0.6 s to top speed (GF-2). Every other speed needs one factor, 8/4.4 = 1.82, plus a check that each length-and-speed pair still lands (GF-1).
- **Chunks, about 8 m:** right for facades (one chunk is about the mech's torso), wrong in two places. Ground chunks need to be 12 m tall so a breach is walkable (GF-10). Pillars need a health value set on purpose, not taken from volume (GF-4). Damage stages are required (GF-9).
- **District, 192 x 192 x 96 m:** the size is fine. That is 19 mech lengths across, about 24 s to cross in a straight line at 8 m/s: compact and close-quarters. The risks are downtime from far spawns and stragglers (GF-7) and no reason to climb (GF-6), not the size.
- **Player moment:** good, but two rules are missing: a knocked walker damaging a pillar, and a span falling after 2 pillars (GF-5, GF-4). It is also staged where the camera has the least room (GF-3).
- **Fun criteria:** "reads as 10 m" and "feels like a climb" cannot be graded yet. Suggested measures: time to top speed, no foot sliding, share of wave time spent in band N. Add an HlRunner log for first contact and for the longest gap with no enemy in view.

## Findings

### High
- **GF-1 Only lengths and the mech's speed are scaled.** At 6.25x, a drone runs 15 m/s against the mech's 8. The GDD dash is 1.8 m unscaled, or a 75 m/s teleport at 6.25x. At 1.82x the walker's charge reaches 9.1 m from a 13.75 m stop. Fix: SpeedScale 1.82, dash 22 m/s for 0.4 s, walker charge 1.8 s. (`BOARD.md:32`, `gdd.md:217,412,413`)
- **GF-2 8 m/s comes from a 3.4 m mech.** InkPoc: 6.5 m/s, accel 18, height 3.4 (`MechPilot.cs:54,105`). Treat 8 m/s as a value to sweep; the weight cues (stride locked to ground speed, footfall dip, accel 14 to 20) carry the 10 m read.
- **GF-3 The chase camera cannot fit.** The street is 12 m wide; the deck cap beams leave 11 m of clearance over a 10 m mech (`raidgen.js:75`). InkPoc's rig scaled up sits about 17 m back. Fade occluders instead of pulling in, keep a minimum distance, widen the FOV under the deck, mark shooters off screen or on another level, and capture the Player moment staged in the verifier pass.
- **GF-4 Span drop rules conflict.** The BOARD test breaks 4 pillars, the research doc 2, the Player moment "one more" (`BOARD.md:51,56`, research `:31`). By volume a pillar (44 voxels) is about 12 times weaker than a facade block (512), so stray minigun fire drops the deck in wave 1. Suggested: a span falls when either end pair is gone; one pillar takes about 1 Perfect or 6 to 8 s of minigun.
- **GF-5 No rule for a knocked walker hitting a pillar.** Pillars are 2 m wide and the knock is 18.75 m, so a hit is luck. Add structural damage on a knock impact, aim the knock along the torso, give it an 8 to 10 degree pull toward a pillar, and test it.
- **GF-6 Nothing in M1 makes it a climb.** Spawns use "far nav nodes"; the route only matters from M2 on. Anchor wave N to band N (Undercity to podium) in M1, or drop the criterion.

### Medium
- **GF-7 Downtime.** A minimum of 60 m sits at the edge of drone sight (62.5 m), and GDD bots patrol until they see the mech. Spawn 60 to 100 m away along the nav path, drop in hunting, have the last 2 enemies of a wave hunt with a HUD mark, and log the criterion.
- **GF-8 Boss slots left empty.** Waves run 3, 5, 4, 8, 6 and end on a dip. Fill the slot with an Elite walker (GDD Elite numbers) until M4.
- **GF-9 Chunks give no feedback before they break.** Add ink crack hatching at 33 and 66 percent, chips per hit and a crack sound (juicer list).
- **GF-10 8 m ground chunks leave holes the mech cannot fit through** (11 m headroom). Make street-level chunks 12 m tall.
- **GF-12 Campaign repetition (M2).** Death resets to level 1 on the same seed 4. Move the insertion up a band per level, or rotate seeds. Routed to kr0.

### Low
- **GF-11 Ring clock.** Draw the ring from the press tick plus render time, not from interpolated state; stamp and sound go off on the input frame. InkPoc's Perfect was at 0.62 s; Hardlight's is 1.0 s.

## Not checked

Armour recovery with no pods across 5 waves; projectile speeds and torso turn rate (not in the plan); minigun heat and time to kill at scale; the scrap sink (M2); Netsight, Bandwidth and powers (M3); the 60 fps measurement (verifier); ink look fidelity; names (narrative-consistency); audio mix.

## Next for game-feel

`build` mode on M1 needs: a capture of the staged Player moment from the chase camera, an autopilot log (first contact, longest gap with no enemy in view, route time), a 6/8/10 m/s sweep, and a span drop capture.

Files: `feedback/synthetic/game-feel/2026-11-02-hardlight-slice-plan.json`, brief in `briefs/2026-11-02-hardlight-slice-plan.yaml`.
