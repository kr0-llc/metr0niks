# Juggernaut: why it does not read as a gorilla (tech-artist review, 2026-11-16)

Mode: review, read-only on code. kr0 (2026-11-16, played by hand): the gallop feels faster than the walk, but it "still doesn't read as gorilla like". Earlier on the Review Desk: "I think [animations] are done in code rather than like part of the mesh". Sim hash before and after: `da39a3ee5e6b4b0d3255bfef95601890afd80709` (empty diff, no Sim edits). No Unity Editor was opened. Proportions were measured from the GLBs and `juggernaut.rig.json` in Blender (headless), heights given as a share of total height H = 1.72 torso units.

Evidence: `art/hardlight/playtest/2026-11-16-gorilla/canon-vs-game-lope.jpg` (canon `anim-lope-v1` frames 1 to 3 next to `r3-gallop-3q40` u = 0, 0.25, 0.5 and `r3-walk-side40` u = 0.25); `art/hardlight/playtest/2026-11-14-gait/{r3-*,sheet_*}`; canon `art/characters/juggernaut/canon/{anim-lope-v1,anim-fight-v1,turnaround-v1,concept-v1}.jpg`; `unity/Assets/Hardlight/Runtime/EnemyViews/JuggernautRig.cs` (`JuggernautPose`, lines 227-242 and 594-623), `BossView.cs:371-380`.

## Verdict in one paragraph

For about 70% of every cycle the Juggernaut is a man walking on two long, nearly straight legs with a heavy arm hanging beside him (capture u = 0.25 and 0.5). The fist touches down for only 30% of the walk and 18% of the gallop, and it lands together with the opposite foot. That makes it a cane tap on a two-beat trot, not a load-bearing front limb. The gallop is the same alternating biped run, sped up with a little more bob. Three things decide the gorilla read:
- The silhouette is taller than it is long. A gorilla's is longer than it is tall.
- The fist must be the front pillar for most of the cycle.
- In the bound, the legs must move as a pair.

All three are pose problems. They cost no credits. Two mesh faults (legs too long, head stacked on top of the torso) cap how far the pose can go, and both can be fixed in Blender for 0 CU. Only a hunched back would need a redraw.

## 1. Side by side: the body now vs a gorilla

| Point | Gorilla (knuckle-walk / bound) | Juggernaut now (code or capture) | Gap is |
| --- | --- | --- | --- |
| Silhouette | Longer than tall (body length about 1.3 x shoulder height); a wedge sloping down from shoulders to rump | Tall column, about 0.55 wide to 1 tall in `r3-walk-side40` | POSE + MESH |
| Arm vs leg | Forelimb about 1.15 to 1.2 x hindlimb | Super arm, shoulder ball to fist, 1.04 u (60% of H) vs leg, hip to sole, 0.78 u (45.5% of H): 1.33. **The arm is long enough** | none |
| Leg length | Short, bent hind legs tucked under the belly | Legs are 45.5% of H, a human ratio. The r9 shin is 0.52 torso units, up from 0.36; the README's own intent was "0.36, short gorilla legs" | MESH (0 CU) |
| Torso pitch | Trunk 40 to 60 degrees forward of vertical | `LeanW 35`, `LeanG 38`. The camera at 40 m and 3/4 foreshortens this; the capture at u = 0.25 reads about 20 to 25 degrees | POSE |
| Shoulder vs hip | Shoulders above the hips because the arm is long; the arm is a near-vertical column | Shoulder 1.19 u vs hip 0.75 u (1.6), because the trunk stands up. At lean 35 the arm cannot reach, which led to the `ForearmStretch 1.10` and `PlantSink` hacks | POSE |
| Arm stance | Hand lands about 15 to 20 degrees ahead of the shoulder, elbow locked, about 60 to 65% of the cycle on the ground; the body vaults over it | `PlantW 0.30`, `PlantG 0.18`; `PlantElbow 0` (good). The shoulder sinks mid-plant (`Sink` peaks at the plateau), which reads as a crutch dragging, not a vault | POSE |
| Walk sequence | Lateral sequence: right hind, right fore 0.25 later, left hind 0.5. The tripod drops the left fore | The fist plants with the LEFT foot at u = 0 (`JuggernautRig.cs:607`): a diagonal couplet, i.e. a trot | POSE |
| Gallop pattern | Bound: fore limb(s) reach and plant, the hind legs swing through as a pair and land near the hands, extended flight | The legs stay 0.5 apart (`Leg(ur = u + 0.5)` and `HipHeight` hard-code it); stance 0.38 each; the fist taps for 0.18. It is a biped run | POSE (structure) |
| Weight shift | Body rocks like a rocking horse (about ±8 to 10 degrees of pitch), shoulder rise about 5% of H in the bound, rolls onto the planted side | Nod 1 to 1.5 degrees, `BobG 0.30` m (1.5% of a 20 m body), roll 4 to 4.5 degrees | POSE |
| Head | Low and forward of the shoulder hump; the face stays level while the trunk pitches (neck extension) | Head is 89 to 100% of H, centred over the chest (z −0.19 to 0.16), 12% of H above the pad top. It is part of the torso mesh, so at lean 35 the face stares 35 degrees down | MESH (0 CU split) |
| Free arm | n/a; lore says "the small left arm stays tucked" | `SmallArmSwing 12` sine: a human arm swing | POSE |
| Timing and scale | At Froude 0.33 (our walk: 5.46 m/s, hip 9.1 m) quadrupeds take a stride of about 1.4 to 2 hip heights | `StrideW 7` m = 0.77 hip heights at 0.78 Hz. Short, quick steps: it scurries like a person-sized thing, not a 20 m ape | POSE (view constants) |

## 2. What is POSE, MESH, or PIPELINE

**POSE (no credits, `JuggernautRig.cs` `JuggernautPose` only).**
1. Lean: walk 50, gallop 52 (±9 pitch rock), charge 60. Drop `ForearmStretch` to 1.04 and remove the mid-plant sink; at lean 50 the shoulder sits at about 1.10 u and the 1.04 u arm reaches.
2. Walk in lateral sequence: offset the knuckle phase to u − 0.75 (the fist lands 0.25 after the right foot), `PlantW 0.62`.
3. Gallop as a tripod half-bound:
   - Per-foot phase offset: 0.5 at the walk, blending to 0.06 at the gallop.
   - `HipHeight` takes the offset instead of the hard-coded 0.5.
   - Fist 0 to 0.28, gathered flight 0.28 to 0.40, feet 0.40 to 0.78, extended flight 0.78 to 1.
4. Stride and cadence:
   - Walk: `StrideW 11` m, 0.50 Hz (120 ticks).
   - Gallop: `StrideG 14` m at 7.4 m/s, 0.53 Hz.
   - Charge: 18 m, 0.71 Hz.
   - `HipFront 30` and `HipBack 18`; check `HipBack` with `fit/rom.py`, since the rig note allows −15.
5. Bob: the gallop gets 1.2 m, the walk vaults 0.4 m over the locked arm.
6. Small arm tucked: (−35, 0, −15) with ±4 sway.
7. `StrideIn` for the upper body goes from 12 to 24 ticks, because 50 degrees of lean in 0.2 s would snap.

**MESH (the art thread; about 1,400 CU left of kr0's 3,000).**
- M1, 0 CU. **Shin.** The r9 shin made the legs human-length. Either shorten the r9 shin in Blender (scale the shank above the ankle to 0.70 and keep the foot), or test the `_retired/pre-r9` shin (0.36). Re-measure `rig.json`. Critic: knee fit.
- M2, 0 CU. **Head split.** In Blender, cut the head from `juggernaut-torso.glb` at the collar ring (88% of H, where the width drops from 0.40 to 0.32) and cap the hole; the ring hides the cut. Add a `Head` part (ball at the collar) so the pose can counter-pitch it about 0.7 x lean and keep the gaze level. This makes 9 parts; tests and the rig follow.
- M3, about 13 + 240 CU, plus a critic round of about 100 (spec from the art director; never canon without kr0). **Back hump.** Redraw the torso with the shoulder line raised behind a lower head: a trapezius and back hump, and the collar moved forward. Do this only if captures after the POSE items and M1 to M2 still read "man bending over". Keep about 1,000 CU in reserve.
- Arms: no redraw. The super arm is already longer than a gorilla's ratio.

Note for the art director: canon `turnaround-v1` is an upright humanoid robot, and `anim-lope-v1` hunches only about 25 degrees. The game can go past canon's hunch only if kr0 says yes. Proposed wording for the style guide: "lope: trunk 45 to 55 degrees, head no higher than the pad tops, fist down for two thirds of the stride".

**PIPELINE (kr0's "done in code").** The motion is sums of sines on rigid parts, and that is what kr0 sees: every joint eases evenly, with no holds, no overlap and no arcs. Moving the same sines into a clip would not fix it. Only a pose drawn by eye, with holds, fixes it.

Recommendation: author the three gait cycles (walk, gallop, charge) in Blender on an armature generated from the `rig.json` ball centres (one bone per part, rigid parenting, legs and arms in the same chains as `JuggernautBody`). Bake each action at 32 samples per cycle into a pose table (`juggernaut-gait.json`, per sample: Lean, Roll, Lift, Hip/Knee L/R, Shoulder, Elbow, Small, Head). `JuggernautPose` reads it, interpolating linearly between samples at the phase u it already computes. This is the same data as an AnimationClip, but:
- no Animator and no new package;
- the `Pose` struct, the overlays (block, slam, grab) and the tests stay as they are;
- the existing plant-lock maths becomes a correction pass that removes residual skate.

Determinism: u = tick x cadence / 60, computed from the sim tick and the Enemy state as today (`Phase(e, tick)`). Never `Time.time`, never `Animator.Update(dt)`, no root motion (the sim owns position). Two clients on the same tick sample the same row.

The rejected alternative: glTFast animation clips sampled with `AnimationClip.SampleAnimation(go, u * length)`. It is equally deterministic, but it forces bone names to match the part hierarchy, and the overlays would have to write after it every frame.

Cost: CPU only, 8 to 9 transforms, about 0.01 ms; 0 GPU. Risk: if an agent types the Blender keys as numbers, it is code again. The keys need posing by eye (kr0 or an animator pass), rendered next to canon on a review page before import.

## 3. Target key-pose sheet

Units and conventions are `JuggernautPose`'s:
- Lean is degrees forward; Lift is BodyLiftM in metres at 20 m.
- Shoulder.x is negative forward, relative to the torso. Arm vertical in the world is −Lean.
- Hip is world-frame flex (legs hang from the root), Knee is bend.
- Small is the small arm's euler (x, y, z).

The table assumes the current mesh plus M1. Phases are u, with u = 0 the left foot's contact.

| Key | u | Lean | Lift | Roll | Shoulder.x | Elbow | Small | Hip L / Knee L | Hip R / Knee R | Head (after M2) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Walk contact (L foot lands, fist mid-stance) | 0.00 | 50 | +0.2 | −2 | −50 | 0 | −35, 0, −15 | 28 / 22 | −14 / 34 | −35 |
| Walk passing (L mid-stance, R swing, fist leaving) | 0.25 | 50 | +0.4 | −3 | −34 | 0 then 10 | −33, 0, −15 | 2 / 32 | 20 / 62 | −35 |
| Walk fist swing (R lands) | 0.50 | 51 | 0 | +1 | −62 | 22 | −37, 0, −15 | −14 / 34 | 28 / 22 | −36 |
| Walk fist contact (absorb) | 0.75 | 53 | −0.4 | +4 | −68 | 0 | −35, 0, −15 | 20 / 62 | 2 / 32 | −37 |
| Gallop reach (extended flight) | 0.92 | 52 | +0.6 | 0 | −95 | 10 | −45, 0, −25 | −25 / 20 | −28 / 18 | −36 |
| Gallop strike (fist lands, hold 4 ticks) | 0.00 | 60 | −0.3 | +5 | −82 | 0 | −45, 0, −25 | −18 / 35 | −20 / 35 | −42 |
| Gallop vault (arm vertical, legs swing under) | 0.14 | 55 | +0.5 | +3 | −55 | 0 | −45, 0, −25 | 30 / 75 | 28 / 75 | −38 |
| Gallop gather (gathered flight, top) | 0.36 | 45 | +1.2 | 0 | −25 | 25 | −50, 0, −25 | 45 / 50 | 42 / 50 | −31 |
| Gallop feet land (front highest) | 0.42 | 40 | +0.1 | −2 | −40 | 30 | −45, 0, −25 | 38 / 35 | 40 / 30 | −28 |
| Charge (stride peak; tell keeps `TellDraw`) | 0.92 | 62 | +0.8 | 0 | −100 | 5 | −60, 0, −30 | −28 / 18 | −30 / 16 | −44 |

Holds:
- 4 ticks on the gallop strike and on the walk fist contact: the drawn beat.
- The pad lags the shoulder by 2 ticks.
- The fist drags 15 degrees behind the elbow when it leaves the ground (overlap).

## 4. Plan for the architect (view only, Sim untouched)

1. Art thread first, 0 CU: M1 shin shortening and M2 head split in Blender; re-measure `juggernaut.rig.json`; critic on knee and collar. Claim: `art/hardlight/meshes/juggernaut/*`.
2. Tech-artist: re-seat the 9 parts and add the `Head` pivot. Claim: `Runtime/EnemyViews/JuggernautRig.cs` (`JuggernautBody`), `Runtime/TripoKit.cs`, the GLBs under `unity/Assets/Hardlight/Art/Meshes/`.
3. Tech-artist: POSE items 1 to 7 behind `BossView.GorillaGait` (A/B toggle). Claim: `JuggernautPose` and `BossView.cs`.
4. Implementer: tests for gait sequence order, fist duty of at least 0.6 at the walk, foot pair offset of at most 0.08 at the gallop, skate under 10%, two rigs from one snapshot equal, head counter-pitch clamp. Claim: `Tests/HardlightJuggernautViewTests.cs`.
5. Verifier: side and 3/4 captures at 40 m and 14 m against `canon-vs-game-lope.jpg`. Game-feel grades whether the silhouette reads longer than tall.
6. Keep the core visible: at lean 50 the chest faces the ground, so the core window (Drop, Impact) must rear the body up to lean 20 or less (a chest-beat display). Test it.
7. Pipeline step, if 5 still reads mechanical: a Blender armature script from `rig.json`, three hand-posed cycles, and a `juggernaut-gait.json` bake sampled by phase. Add a review page in `art/characters/juggernaut/reviews/` for kr0's marks before import.
8. Only then, and only if the read still fails: the M3 hump redraw (spec by the art director, about 350 CU with the critic round).
9. Update `design/prototypes/hardlight-tdd.md` (gait table, head part) and `hardlight.md` (look decision) in the same commits.
10. Unity work needs kr0's PC or a free Editor slot. Nothing here was run in Unity.
