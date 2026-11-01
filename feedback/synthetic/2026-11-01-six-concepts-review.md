# Six concepts review

2026-11-01 · reviewer pass · synthetic feedback

Scope: `design/concepts/README.md` and concepts 01 to 06, read against the GDD's Overview, Core loop, Controls and camera, Combat intro and Destruction sections, and against kr0's brief. Items are ordered by severity within each section. Each item says where and what to do. Nothing here edits the concepts.

## Verdict in short

The set answers the brief: six views, a cyberpunk crew against a government, URP named in every concept, story kept light and tagged **[Story]**. The biggest problems are not in any one concept. The set never says it overturns TDD-D18 (browser JavaScript ships, Unity is a later port), every concept claims "Lose the run, keep the garage: Kept" while dropping the climb reset, and three of the six share one third-person shooter core.

## 1. Brief and distinctness

1. **High. Engine and platform change is unflagged.** The GDD Scope says single-player runs in the browser on keyboard and mouse, and TDD-D18 makes browser JavaScript the shipping technology. All six assume Unity 6.6 URP on desktop, and several assume a controller (README "hold a controller", 03 "right stick", 02 hot-seat split screen). In README, add a "What this set assumes" box: engine moves to Unity (reverses TDD-D18), target is desktop not browser, input adds controllers. Add a backlog row for the TDD decision before any slice starts.
2. **High. 01, 04 and 05 overlap.** 04's pilot is "a little higher and wider than Hardlight Raid" and 05's walk mode is "as in Hardlight Raid". All three are the same over-the-shoulder shooter with a different second layer. In README's "The six" table, add a column "Core camera in combat" so kr0 sees that three concepts fight in the same view, and say plainly that 04 is 01 plus an asymmetric role, which the README pick already treats it as.
3. **Medium. 02 and 04 are both "pilot plus hacker" asymmetric co-op.** The camera differs, but the product question (co-op only, solo needs an AI partner) is the same one twice. In README, group them as one product bet with two camera answers.
4. **Medium. No concept is the GDD's own view in URP.** The brief says vary the view, but kr0 has no control option to compare against: a high isometric or top-down camera with the same URP treatment. Add one line in README saying this was left out on purpose and that the existing Unity prototype (`research/2026-10-31-unity-prototype-findings.md`) is that baseline.
5. **Low. Player count drifts past the GDD.** 01, 02, 04 and 05 add four-player play; the GDD Scope is one or two. Mark four players as a stretch in each Co-op section or drop it.

## 2. Fun risks and design holes

1. **High. 06 Cold Boot mixes real time with turns.** Its loop is "real time with pause", yet enemies show "what they plan to do next turn, as in Into the Breach" and "the span falls on the patrol next turn". There are no turns. In 06, define intent on a timer (for example "fires in 3 s") or make the game turn-based, and say whether the timing ring and the action cam run in slowed time or frozen time.
2. **High. 02 Twin Seat drops the GDD's core control.** The GDD's twin-stick (legs and torso separate, retreat while aiming forward) is not addressed in first person. In 02, say how the pilot steers legs and torso from the cockpit (torso on the mouse, legs on WASD with a leg-heading gauge, for example). Also, hot-seat split screen on one keyboard and mouse is not possible; say the slice needs two controllers or two machines.
3. **High. 01 Hardlight Raid is marked solo "Yes" but its hacking needs two.** "Bigger systems need a pilot to hold position near the node while the other covers them." In 01, state what a solo player does at a big node (a hold-and-defend timer, a drone that covers, or smaller nodes solo). The README pick rests on "it works solo".
4. **High. 05 Redline Transit asks for two timing tasks at speed.** Steering at highway speed while holding a timing ring for a ram or harpoon is an attention conflict, and the GDD's 0.9 s collapse warning means little at 30 m a second. Dropping a span needs two broken pillars, which a pursuit gives no time for. In 05, say how collapses happen at speed (pre-weakened spans, a one-shot hack) and whether the ring auto-fires while driving.
5. **Medium. 04 Netsight's van is undefined.** It "has to get out too" and can be "found", but nothing says where it is, whether it moves, or what the hacker does while the pilot defends it. In 04, add two lines on the van's place in the world and its fail state.
6. **Medium. Differentiation is asserted, not shown.** Only 01 names its crowded field and only 03 and 06 name comparables (Contra, Broforce, Into the Breach). In each concept's Risks, name the two nearest existing games and the one thing this concept does that they don't (likely comps: Armored Core VI and MechWarrior 5 for 01 and 02, Broforce for 03, Watch Dogs for 04 and 05, Into the Breach and Valkyria Chronicles for 06).
7. **Medium. "Infiltrate" with an 8 m mech (01).** The raid starts with infiltration but there is no stealth verb. In 01, either cut "infiltrate" or say what quiet play means for a mech.
8. **Medium. 03 Skyline Cut's lanes and aim.** Three depth lanes plus free aim on one plane: say whether shots cross lanes and how a gunship "in the background lane" is hit. Otherwise it is scenery that hurts you.
9. **Low. 02's hacker may watch screens, not the fight.** Name the moment-to-moment link that makes the hacker feel the combat (shared beat, threat call-outs scored, something).
10. **Low. 06 hacker unit "can't fight" and "some missions are solved entirely by hacking".** Say whether that is one mission type or a general option, since it decides how much the mechs matter.

## 3. Rendering claims (URP 17.6 on Unity 6000.6, as in `unity/`)

1. **High, confident. Baked lighting versus destruction.** 01 (APV power-on and power-cut scenarios) and 06 (APV and baked lighting for the diorama) bake light into geometry that the player then destroys. A fallen span leaves its baked shadow and bounce behind. In 01 and 06, say that destructible pieces are lit as dynamic objects, or that APV only bakes the indestructible shell, and list the cost in the URP spike (backlog item 3).
2. **High, confident. Rendering Layers do not decide what a camera sees.** 02 says "Rendering Layers decide what each feed sees" and 04 uses them for the second look. Camera visibility is the camera's culling mask over GameObject Layers. Rendering Layers filter lights, decals and Render Objects features. In 02, say "camera culling masks (Layers)"; in 04, say "a per-camera renderer from the URP asset's renderer list, with culling masks and Render Objects features".
3. **High, confident. Compute-only features and the browser.** GPU Resident Drawer, GPU occlusion culling, STP, VFX Graph and APV scenario blending all need compute shaders and do not run on WebGL. That only matters if the browser target survives, which item 1.1 must settle; note it in README.
4. **Medium, fairly confident. 02's stacked cockpit camera.** Post-processing in a URP camera stack runs once on the final output, so "depth of field that racks focus between the glass and the street" will not see the world camera's depth the way 02 implies, and an overlay camera cannot sample the base camera's Opaque Texture for canopy refraction. In 02, either render the cockpit in the base camera with a separate field of view trick, or drop refraction and do the focus rack as a canopy-material blur.
5. **Medium, confident. Forward+ is not unlimited.** 01's "hundreds of small neon lights in one view" sits near Forward+'s per-camera visible light cap (256 on desktop, as I recall; verify in the spike). In 01, say most signage is emissive with bloom and only nearby lights are real.
6. **Medium, confident. 05's "screen-space" road reflections.** URP 17 has no built-in screen-space reflections; 05 correctly says "to verify". Change it to "a custom SSR renderer feature or planar reflections (both custom work)", and write "URP 17.6 on Unity 6.6" instead of "URP 6.6", which is not a version.
7. **Medium, fairly confident. 05 "a big city that streams".** GPU Resident Drawer and occlusion culling draw what is loaded; they do not stream. In 05, add scene or Addressables streaming as its own line and cost.
8. **Low, fairly confident. 06 tilt-shift.** URP's Bokeh depth of field focuses on a distance band, not a screen band; on a tilted camera it approximates tilt-shift, but the existing prototype already found the effect weak. Say a custom full-screen pass may be needed.
9. **Low, confident. Packages.** VFX Graph and Cinemachine are not in `unity/Packages/manifest.json`. 06 says Cinemachine is to be added; say the same for VFX Graph in 01 to 06.
10. Claims I checked and found right: Forward+, GPU Resident Drawer, GPU occlusion culling, APV with lighting scenarios, URP decals, screen-space lens flare, SSAO, camera stacking, render textures, Shader Graph full-screen effects, Render Graph renderer features, STP, and "URP has no built-in volumetric fog" (03 is right to plan a custom pass). Object motion blur in 05 exists in URP 17 as a camera-and-objects mode as far as I know; low confidence, confirm in the spike.

## 4. Consistency with the GDD pillars

1. **High. "Lose the run, keep the garage" is not kept in 01 to 05.** The GDD rule is a roguelite climb: dying sends the campaign to level 1 on a new seed. 01 to 05 only say dying loses the haul, and their campaigns are persistent city maps where each mission changes the next. That drops the climb reset. In each pillar table, write "Changed: losing a mission loses the haul; the campaign does not reset" or design the reset back in.
2. **High. 05's own table contradicts README.** README says "Far: speed is a new pillar" and Question 4 says Redline changes a pillar; 05's table marks all five "Kept" and its pitch says "Speed is the new pillar". In 05, add a sixth row for speed and say which pillar it bends (drive in real time becomes drive at speed).
3. **Medium. "Scrap only counts if you get out" loses its second half.** The GDD pillar includes "enemies race you for the drop pods that keep you alive", and the core loop's extract-or-Overtime choice is the push-your-luck moment. No concept keeps pods or a push-your-luck choice except 01's escalating lockdown. In each table, say what replaces the pod race and whether players can choose to stay for more.
4. **Medium. "The city is a weapon" moves from voxels to pre-fractured meshes in 01, 03 and 05** without saying that the GDD's support rule (4x4x4 chunks, 20% loss) becomes hand-authored. Say so in each, and point to backlog item 10.
5. **Medium. "Hit on the beat" means two things.** In the GDD it is the ATB timing ring (release 1.0 s after the press). 01, 02 and 04 use "beat rhythm" and "match a pulse to the beat", which reads as music sync. In README's shared DNA, define "the beat" as the timing ring and say whether any concept syncs to music.
6. **Low. 04 and 02 keep the real-time pillar for only one of two players.** Say so in their tables ("Kept for the pilot; the hacker plays a different pillar").
7. **Low. 02 adds a seventh slot (the deck).** Good fit for the tradeoff pillar, but list it in the "Keeps and changes" table as a change.

## 5. What kr0 is missing to choose

1. **Engine, platform and input**, as in 1.1. This decides whether the C# sim port in `unity/Assets/Metr0niks/Sim` and its determinism (fixed 60 Hz, one seed) carry over. Physics-driven pre-fractured collapses (01, 03, 05) break the sim-and-view split of GDD-D46 unless the sim owns collapse outcomes; each concept should say which.
2. **What carries over.** Add a row to README's comparison: how much of the GDD's rules, the reference sim and the Unity prototype each concept reuses. "Distance from the GDD" is a label, not a count.
3. **One picture per concept.** Six camera pitches are hard to judge in prose. Backlog item 2 (key art) should come before item 1, not after.
4. **Session length against the GDD match.** Concepts give 8 to 30 minutes per mission; the README table should list it next to the GDD's five-wave match.
5. **Evidence for the estimates.** Only 01 gives a slice length in its own file; README's 2 to 4 weeks and art and code scores are stated as estimates but with no basis. Say what each slice excludes (netcode, AI partner, vehicle physics) so the numbers can be compared. 04 at 3 weeks for two whole games and 05 at 3 to 4 weeks for walking, driving, transforming and pursuit both look optimistic.
6. **The AI-partner cost for 02 and 04**, stated once in README as its own line, since it decides whether either can ship solo.

## 6. Writing problems

1. **Medium. Dead links and missing index rows.** README links `research/2026-11-01-design-workflow-notes.md`, which does not exist yet, and BOARD names `art/concepts/`, which does not exist. `INDEX.md` has no row for `design/concepts/`. Write or remove the note, and add the INDEX rows (CLAUDE.md requires one per new document).
2. **Medium. 06 says "the roguelite reset is optional"** in its pillar table but nowhere in the body. State the rule in the Campaign line or remove it.
3. **Medium. README "Hacking as a real verb: Yes" for all six** tells kr0 nothing. Replace with what the hacker does each minute, or drop the row.
4. **Low. Hedges.** 01 "two players, with room for four"; 05 "to verify which works best"; 04 "maybe later a tablet". Pick a position or move each to a backlog row.
5. **Low. 04's title is a sentence.** Shorten to "Concept 4: Netsight (asymmetric)" and keep the detail in View and camera.
6. **Low. README restates the brief without "URP" or "6.6".** Quote the brief as kr0 gave it so the rendering sections are judged against the right target.
