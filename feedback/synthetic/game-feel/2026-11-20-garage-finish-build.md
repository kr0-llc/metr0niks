# Game feel: Garage finish (build) — verdict: concerns

game-feel, 2026-11-20, build mode. Graded against BOARD.md "Garage finish: plan" (Player moment, Fun criteria). Evidence: before/after captures in `art/hardlight/garage-pass/` (02, 03, 10, 12b, 13, 16, 17, 17a, 30, 31, 60, 80, 81, 82), the QA before/after notes, the review. Record: `2026-11-20-garage-finish-build.json`.

**Verdict: concerns.** Nothing scores 0 on readable, responsive or fair, so this is not a block. Against the before set, this is a different room: Spooky J, Dz33 and Dao stand at their stations with portraits on their tabs; every card has art, a rarity chip, a price or OWNED/FITTED, and Mk; the Longshot reads "coming" at a glance; the dissolve and push-in replace the hard cut. It falls short of pass because every capture is muted and still. The sound half of the buy beat and the "moves in every quarter" gate rest on paper, and the buy's visible payoff is thin.

**Rubric (slice):** readable 2 · responsive 1 · satisfying 1 · on-theme 1 · fair 2.

## Fun criteria

| Criterion | Grade | Basis |
| --- | --- | --- |
| Buy and fit have a felt beat within 0.1 s, sound and motion | Partly. The register (0 ms) and the drop (60 ms) are in time on paper. The clamp is at 120 ms. Sound is unheard; sparks don't show in 17a | capture + paper (GF-1, GF-2) |
| Something moves in every quarter, nothing faster than the eye-path | Unproven. The stills can't show it and I could not view the mp4. The bottom-right floor is the weak quarter | paper (GF-7) |
| Every card reads part, price, rarity, state without hover | **Met.** 16, 17 and 13 show the rarity chip, pink price, OWNED/FITTED in teal, Mk, and a scroll arrow on overflow | capture |
| Longshot reads "coming" < 2 s, never clickable | Half met. The grey, the hatch and the stamp read at once (12b). The click plays the button click with no visual, inside the same frame as the Breaker card | capture (GF-6) |
| Whole flow on keyboard alone | **Met**, per the verifier's hands-on (after.md 64-69). Enter on a card picks it, never buys: safe | QA notes |

## Findings

**Medium**
- **GF-1. The buy beat is unheard.** All captures are muted. The clamp (`ThenAfter 0.12`) misses the 0.1 s gate. Try 0.08. Verifier: take one unmuted buy/fit clip.
- **GF-2. The buy payoff is thin.** In 17a the mech dips, but no spark burst or glint shows. The BOUGHT line is small teal text at the panel's foot. The bought rifle appears on the mech as the raid's disc-bar stand-in, nothing like its card. Try Sparks 26→40, GlintTime 0.35→0.5, a bigger success line with a pop. Real fix: a rail rifle mesh.
- **GF-3. The dissolve shows two garages.** At 0.5 s (03), the title illustration's crew layout (Spooky J on the gantry, Dz33 at a holo table in front) sits over a 3D bay with everyone elsewhere. Line up the bay with the diorama, or cover the switch with an ink wipe.
- **GF-4. Dao is hidden on Dao's tab.** The mostly empty no-op NEXT RAID card (31) covers Dao and the counter, so the tab's beat plays unseen. Fit the card to its 3 lines, or reframe.
- **GF-6. The Longshot deny reads as a dead button.** It plays `Sfx.UiClick`, and nothing listens to `OnDenied`. Add a stamp wiggle and a locked thunk, and thin the card frame.

**Low**
- **GF-5. POWERS covers the room.** The holo hides the weld station and the counter (30). Make it see-through (about 0.75).
- **GF-7. Motion is unproven.** The verifier should give a frame sheet (0.5 s × 8 s). Add a floor ripple or splash bottom-right.
- **GF-8. The crew are silent.** One bark (≤ 8 words) on a buy from Dao, a fit from Spooky J and a power from Dz33, as an ink tag for 1.5 s. Proposed: lore-writer drafts, kr0 accepts.

## Loop walk

- **Second (click):** the hooks fire on the press frame. The count-down tick flood is fixed (review 1), and so are the double tab sounds (12). Responsive on paper.
- **Minute (shop a slot):** pick, then compare the stat deltas (16), then buy, then FITTED and UPGRADE · 105 appear. The cadence is clean, and NEED n MORE fits its button now.
- **Campaign (between raids):** the garage now reads as the Krew's place, not a menu. Wall tags are on-theme (KREW 自由, SCRAP TO MECH). The standees are flat cards that turn to the lens on slot cameras (after.md 95).

## Top 3 to raise immersion next

1. **Make the part on the mech match its card:** a rail rifle mesh first, then the other primitive weapons. Do it with a stronger fit beat (GF-2). The buy is the hub's core moment, and right now its payoff is a pipe.
2. **Give the crew voices:** short barks on buy, fit and power, and keep each owner in shot on their own tab (GF-8, GF-4, GF-5).
3. **Make the title and the bay one room:** line up the 3D bay's crew places and the mech's scale with the title diorama, so the dissolve reads as stepping in (GF-3). Prove the ambient motion with an unmuted frame-sheet capture (GF-1, GF-7).

## Not checked

Audio of any cue. The mp4 idle clips. Reduced effects. The co-op garage. RAG queries still wanted: `lore:ask "Dao bark scrap"`, `art:find "rail rifle"`.
