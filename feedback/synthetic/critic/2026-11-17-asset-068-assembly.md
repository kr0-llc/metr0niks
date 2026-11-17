# Critic: ASSET-068 Warden assembled mesh (runbook steps 10 and 11)

Date 2026-11-17. Looked at: `warden-joints-preview.jpg`, `warden-assembled-preview.jpg`, `warden-vs-canon.jpg`, canon `art/characters/warden/canon/turnaround-v1.jpg`, `warden.rig.json`, spec Mesh notes. Previews only; I did not open the GLB in a viewer, so "could rotate" is judged from the renders and the rig numbers.

## Verdict: fix first

Not ready for kr0's marks as is. The assembly holds together (no part intersects the hull, no limb crosses the body, stance is natural) and the numbers are in range. But it reads as a different, spindlier machine than the canon: thin tube legs, flat blades, blue-grey metal, a dark toothed hole on the back, and a few joints that visibly do not seat. kr0 rejected the Juggernaut meshes on "parts don't line up" and "doesn't look like reference" (RAG context, 2026-11-13); this would draw the same marks. Five of the fixes below cost 0 CU and are worth doing before kr0 sees it.

## Step 10: joints

Ratios are from the rig; the pass/fail is from what the renders show.

| Joint | Ratio (rig) | Result | Why |
| --- | --- | --- | --- |
| Hip front (x2) | 0.94 | fail (visual) | The hull's hex hip stub sits beside the leg; the leg starts just under the belly and the ball is not seen entering the stub (joints preview rows 1, 3, all four views). Reads as a strut stuck under the hull with an empty stub next to it. Strut to hull clearance is 0.004 W, so it touches the belly. No clipping through the hull seen. |
| Hip rear (x2) | 1.05 | fail (visual) | Same as the front hip: stub empty, leg offset from it. |
| Knee (x4) | 1.05 | pass, with a note | The upper-leg tube mouth meets the lower-leg stem block and the bend reads. The ball is hidden, so no gap shows. The tube meets the block at an angle with a visible kink; it could rotate about the ball. |
| Shoulder (x2) | 1.04 | pass | The arm comes out of the belly stub, collar visible, no float. The hull texture here is badly pixelated (grey stub, stair-stepped texels), so it reads rough. |
| Wrist (x2) | 0.97 | fail (marginal) | A bare blue-grey ball shows between the arm end and the palm in the front and side views. The arm's carved cup is not seen holding it; about half a ball radius shows. Reads as a floating palm on a pin. Palm is blue-grey, not the arm's gunmetal. |
| Pincer a (x2) | 0.96 | pass, with a note | The hook's stem enters the palm's cup. A hairline gap shows in the front view. The two hooks bulge outward with tips curling inward, so they read as one open ring. |
| Pincer b (x2) | 0.96 | pass, with a note | As pincer a. |

Nothing passes through anything except the upper-leg rim against the belly (0.004 to 0.012 W) and the claw arm clearance of 0.03 W. A bore about 1.2 ball radii deep (wrist) and 0.7 of the raw length (knee) means the balls could rotate a fair way before bottoming. The hips and wrist are the joints kr0 will notice.

**Fix for the three failing joints (0 CU):** in `assemble.py`, raise `seat` from 0.9 to about 1.3 ball radii for the hips and wrist (it sinks the ball further into its bore along the cup axis). Re-render and check from below that the stub rim wraps the leg. If the stubs still stand empty, move the leg origin onto the stub axis rather than the fitted mouth.

## Posture (art posture rule, kr0 2026-11-13)

Pass. Legs splay on the diagonals, clear of the body and of each other. The claw arms hang forward and below the face with the palms near upright. Nothing crosses in front of the hull, and the stance is natural and neutral. The closest approach is the upper legs grazing under the belly stub. In the 3/4 front view a claw arm overlaps a front blade, but that is camera angle, not contact. Canon has the same pose.

## Step 11: differences from canon, one action each

Reads at 40 m means a silhouette or large colour block. Close means only on a close camera.

| # | Part | Difference vs canon | Reads at 40 m? | Action | Cost |
| --- | --- | --- | --- | --- | --- |
| 1 | Back panel (hull) | Invented black toothed mouth-like vent with red glyphs ("TUT"-like text) in the rear panel; canon is a plain recessed red panel with a dark pad. The glyphs break the no-text rule. | Yes, from behind (high contrast dark hole on red) | Local texture paint-out plus a flat recess. Texture edit, mesh untouched. | 0 |
| 2 | Legs: knee and thickness | Canon: thick jointed struts with a round hub knee, the upper strut rising out and the knee high at hull level. Mesh: one thin tube nearly level out to the blade, no hub. | Yes, silhouette (spindly crab vs heavy walker) | Rig first: raise the upper-leg direction (`leg_front`/`leg_rear` y from -0.25 toward +0.1) and add a knee collar by non-uniform scale of the upper-leg cross-section to about 1.4x, ends excluded. If the bone edit distorts the balls, redraw the upper leg and lower leg thicker and re-mesh. | 0 first; redraw path about 58 CU per leg part |
| 3 | Lower leg blade | Canon's blades are broad, curved and rise above the knee. Mesh: thin, flat, edge-on from the front, starting at knee height. | Yes | Scale the blade width about 1.5x across (local mesh edit). Redraw only if it tears. | 0, or about 58 CU |
| 4 | Metal colour (legs, palms, pincers) | Cool blue-grey vs canon's warm brown-grey gunmetal (`#3b4048` on the style sheet is dark gunmetal). Pincers read black. | Yes, a large colour block against the red | Texture hue and value shift to gunmetal; lighten pincers to canon's pale gunmetal. | 0 |
| 5 | Side splay fore and aft | Canon's front and rear legs reach well past the nose and tail. Mesh legs splay less. | Yes, footprint | Rig param: `leg_front` and `leg_rear` x/z; re-check ground contact. | 0 |
| 6 | Claw arms | Canon's are thicker, with red rings, the pincers pale and close under the face. Mesh arms are thin, palms plain boxes, hooks large dark C shapes. | Partly (they are small and low) | Non-uniform scale arm cross-section 1.3x; tint the palm and pincers (as 4). Do not redraw the palm; it already cost 91 CU of rerolls. | 0 |
| 7 | Hull face block | Mesh is taller and boxier than canon's rounded face. Eye cluster, teeth, wings, hazard bands and four perforated stacks match. Eye layout is a big grey eye with four small ones vs canon's white ring eyes. | Mostly up close; the boxy face block shows at the front 3/4 | Note for the Unity ink shader and emissive eye mask pass. | 0 |
| 8 | Belly stubs, cup interiors | Grey and low-res; canon belly is dark gunmetal. Pixelated texels at the shoulder stub. | Close only | Texture darken and a blur pass on the stub area. | 0 |
| 9 | Platforms and rails | Recessed floors and thin rails; canon has railed consoles with seated pilots. Riders are sockets only (planned). | Barely (rails are fine detail); the pilots' absence matters once the Rooftop sniper is parented | Note: kr0's open question on riders stands. | 0 |
| 10 | Rear and side panels | Side grille and rear vent are not on canon (canon has a seat and a plain panel). The grille is plausible but invented. | Close | Note for the shader pass; keep or paint out with item 1. | 0 |
| 11 | Ink look | Flat texture, no lines; Unity draws them. The red reads glossy and saturated against the washed canon. | Yes (colour and finish) | Note for the Unity ink shader and material pass. | 0 |
| 12 | Hull proportions | Wings and body width match canon; height ground to stacks 0.88 W vs 0.87 canon. | n/a | none | 0 |

## Ranked actions

1. Seat the hips and the wrist: raise `seat`, check from below, re-render. 0 CU. Fixes the three failed joints kr0 will check first.
2. Paint out the dark back vent and its red glyphs (item 1). 0 CU. Fixes the one invented detail and the text on the image.
3. Re-colour the metal to warm gunmetal and pale pincers (items 4 and 6). 0 CU. The biggest visible colour mismatch.
4. Rework leg pose and thickness (items 2 and 5): rig params, then local cross-section scale. 0 CU. Largest silhouette gain.
5. Widen the blades (item 3). 0 CU local; 58 CU if a redraw is needed.
6. Thicken the claw arms and darken the stubs (items 6 and 8). 0 CU.
7. Leave to the Unity ink and material pass: items 7, 9, 10, 11.
8. Only if 2, 4 and 5 fail locally: redraw and re-mesh the upper leg and lower leg, about 116 CU total. Remaining budget is 183 CU of the 700 CU card (517 spent per the spec), so this is the one affordable redo; I would not spend it before the local fixes are tried.

## What is fine

No limb crosses the body; the stance is natural and the rig can start from it. Nothing intersects. The stacks, eye cluster, teeth, wings and hazard bands match canon. The shoulder joint seats. The count of the legs and claws is right.
