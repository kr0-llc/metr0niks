# Tech-artist build: mech skin and rooftop sniper (2026-11-07)

kr0, after a playthrough: (1) "Mech is just pink; give it a cooler cyberpunk skin (FrameMech skins work may help) and a more cyberpunk look overall." (4) "Sniper model looks stupid; redo using canon art." Mode: build. Files: the plan's claims on `BOARD.md` (Hardlight playthrough fixes).

Canon read: `art/characters/rooftop-sniper/canon/turnaround-v1.jpg` (ASSET-007), `art/characters/breaker/canon/turnaround-v1.jpg` (ASSET-013), `art/style/hardlight-ink.md` palette and faction rule (crew pink and cyan, government red, never crossed). FrameMech: `FmSkin.cs`, `FmLooks.cs`, `Editor/FmSkinTable.cs` (the "Krew Stolen" job: dark slate, pink marks, pink lights).

Sim hash (`git diff -- unity/Assets/Hardlight/Sim unity/Assets/Metr0niks/Sim | sha1sum`): `da39a3ee5e6b4b0d3255bfef95601890afd80709` before and after. They match.

## Layer table

| Layer | Canon | Before | After | Verdict |
| --- | --- | --- | --- | --- |
| Colour, mech | Breaker: pink plates over grey, cyan graffiti, pink lens | One pink-mauve tone everywhere (`mech-before-*.jpg`) | Graphite plates, near-black frame; the bake's tags and lens glow pink, lamps cyan, two cyan back vents (`mech-after-*.jpg`) | Closes kr0's ask. It leaves the canon sheet's pink plates on purpose: kr0 asked for a new look over the canon colour. The art director should write that into the Breaker spec. |
| Colour, co-op | not drawn | All mechs identical | Neon by pilot: P1 pink tags and cyan lamps, P2 cyan and pink, P3 all pink, P4 all cyan | Closed (tested). Not seen in a co-op capture. |
| Silhouette, sniper | Lanky biped, hammer head with red crest, wide hazard pauldrons, big red thighs, thin shins, rifle about 75% of height | A stick figure, a box head, a cylinder rifle longer than the body, a round pad (`sniper-before-*.jpg`) | Matches the sheet's parts and proportions; square pad hidden in the air; the rifle ports at rest and shoulders to aim (`sniper-after-*.jpg`) | Close. See finding S1. |
| Line | Ink silhouette on actors | Same | All new parts are on the actor layer through `EnemyView.MarkActorParts`. The vents are marked by hand | OK in the captures |
| Motion, sniper | Crouch before the hop, land | Whole-body scale squash | Knees bend (two-bone IK), feet tuck in the leap, hips sink on landing, slump when shut off | Built and tested in maths only. No video was captured. |

## Findings and choices

- **M1 Skin approach (shader, cheap).** `HlInkLit` gets `_SkinTag`, `_SkinLight`, `_SkinGlow`. The bake's saturated pink (r-g above 0.38 to 0.55) and cyan are read before the grade, repainted in the pilot's colour and added to emission. Alpha 0 is the default, so every other material keeps today's look exactly. Cost: about 10 ALU ops per pixel on InkLit, with no new pass, keyword or variant. GPU time is **unmeasured** (whole-frame timing was not taken). Risk: the thresholds come from a histogram of three bake textures (torso, thigh, housing). A future bake with paler pink loses its tags.
- **M2 Back vents.** The chase camera mostly sees the back, which had almost no neon. Two glow discs sit at fractions of the torso bounds (`TripoRig.VentL/VentR/VentSize`, public statics for nudging). The capture used size 0.34; the committed size is 0.28 and has not been recaptured.
- **M3 Krew pink kept.** `MechSkins.Selected = 1; TripoRig.RepaintAll()` brings back the old look live. There is no key, because every F key is taken, and no garage UI, as briefed. **Change request (Dev owner):** a `skin 0|1` dev command calling those two lines.
- **M4 Not covered.** The F1 primitive rig, `Ink/Kit/Breaker.cs` and `ActorViews.Decorate`, stays pink. It is a debug view, and `Breaker.cs` is not claimed.
- **S1 Sniper.** It is built from primitives because no Scenario run was authorised. The front lamps are four, as on the sheet (the spec text says three). The forearms are red ellipsoids and can read as floating ovals at some angles. A Tripo mesh later would be the real fix. The rig is 3.7 units tall, scaled to the sim's `SniperHeight` 5.04 m, which the sim owns.
- **S2 Hooks kept.** Hop, crouch, land, the laser tell from the muzzle (`Tip`), the lock ring, Blackout (generic `ShowOff`, plus a slump), death and Netsight marks (generic in `EnemyView`). The beam is disabled while shut off.

## Reviewer, please check

1. The front and side captures of the sniper against the canon sheet. Do the arm ellipsoids read as hands on the rifle?
2. Whether the graphite (`383346` to `8c86a2`) sits too close to government gunmetal at range. It has no red and is violet-leaning, but kr0 should judge.
3. The pink glow coverage on the left pauldron in `mech-after-front.jpg` (the bake has a large tag there).
4. The `HlAudio.cs:86` NullReferenceException that spammed the console during my Editor sessions. It is in Feel, not my files, and appeared with Run In Background on.

## Still needs kr0's PC or a later pass

- A video of the hop, crouch and landing, and of the Blackout slump. Neither was captured.
- A co-op capture with two pilots.
- A GPU timing.

## Round 2 (reviewer round 1, `feedback/synthetic/2026-11-07-hardlight-playthrough-fixes-review.md`; kr0 on the pad)

- **Mech, from behind (review 1).** The body is now graphite, not lavender: `2a2829` to `5f5b5c` over a `151416` to `38363a` frame. Tag glow went from 1.6 to 2.6. A new pilot-colour rim (`HlInkLit _SkinRim`, default 0) gives a two-step, hard-edged fresnel in the tag colour, so the silhouette edge reads neon from the chase camera. Both are recaptured unpaused with no PAUSED menu: `mech-after-front.jpg` and `mech-after-back.jpg`.
- **Bug found while recapturing.** `PInk.Glow` returns a shared cached material. The back vents painted it, which recoloured every other user of that cyan glow. Destroying it also blanked the vents of other rigs, which showed as magenta. The vents now own a copy.
- **Sniper head (review 3).** The gunmetal face is taller. The red crest sits on it with a seam and a swept tail, so it no longer floats like a hat. There are three big red eyes standing proud of the face at 4x emission, with a black socket round the centre eye. The twin barrels are 0.18 apart with a brake each. The forearm ovals are now a strut plus a red guard plate.
- **No pedestal (kr0 2026-11-08: "doesn't need to be on a pedestal").** The pad is removed and the feet stand on the roof: hips 1.83, ankles 0.09, rig height 3.6. Recaptured: `sniper-after-front.jpg` and `sniper-after-far.jpg`. `sniper-after-side.jpg` was taken before the last lobe-eye nudge, which changes only the side lobes of the front view.
- **Leaks (review 5).** `TripoRig` frees its Tripo materials and its vent material on `OnDestroy` and before a `Rebuild`. It uses `Destroy` in Play and `DestroyImmediate` in edit mode. There is no test for this, because `Hardlight.Tests` cannot see `Hardlight.InkKit.Breaker` without an asmdef change.
