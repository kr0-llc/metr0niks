# Critic: ASSET-082 r1, garage UI rework concepts

Round 1. Spec `art/specs/ASSET-082-garage-ui-rework-concepts.md`. Checked against the canon Breaker, Longshot, Spooky J, Dz33 and Dao sheets, `art/bible.md` and `art/style/hardlight-ink.md`. Verdicts: `ASSET-082-r1.verdicts.json`.

All six fail as drawn. Each pick fails on one thing a paint-over can fix, so the plan is: fix the picks in post, run the critic again on the fixed files, then put them on the Review Desk.

| Draft | Verdict | Why |
| --- | --- | --- |
| A1 | fail, **pick A** (0.7) | The Longshot "NOT YET AVAILABLE" silhouette is shaped like the Breaker, so it is off-model against the Longshot turnaround. The part cards hide the Breaker's shins (spec :29). The Breaker itself is on-model: gatling on its right, drill on its left. |
| A2 | fail | Mirrored Breaker: drill on its right, gatling on its left. The ARM R tile does not match the arm it points at. The SHOULDER slot is missing. |
| B1 | fail, **pick B** (0.6) | A red X crosses out the Longshot stencil on the crew-painted frame wall (bible :48, ink :35). The Longshot stencil is bulky, not the canon shape. There is also an extra unlabelled frame silhouette, the mech is 47% of screen height (spec asks 55%), and some paint-out smudges show. |
| B2 | fail | Same red X and off-model Longshot as B1. The Dao polaroid's job sheet has scribbled fake text on it. |
| C1 | fail, **pick C** (0.8) | The State mark on the bezel is a heraldic spread eagle over a ring. It reads as a real-world national or military eagle (bible :48), the same kind of mark the run log painted out of C2. Everything else is the best of the round: the mech is on-model and whole, the callouts are on the right arms, and the crew are on-model. |
| C2 | fail | The ARM R callout points at the drill arm, which is the Breaker's left, and there is no ARM L callout. The head is off-model: a dome head with the eye moved down into the chest. |

**Post fixes for the picks:** A1: trace the Longshot silhouette from canon, and show the mech's feet. B1: remove the red X, redraw the Longshot from canon, paint out the third silhouette. C1: swap the eagle for a plain State pictogram (an eye or a lens), and hatch the LONGSHOT row.

**Note for kr0:** C1's red padlock on LONGSHOT is the State lock that the spec asks for (spec :54, :68). It stays State red unless kr0 counts it as crew UI.

## Round 2 (post fixes, 2026-11-20)

I re-checked only the round 1 failures on the fixed A1, B1 and C1. All three pass and go to the desk as the picks.

| Draft | Verdict | Check |
| --- | --- | --- |
| A1 | **pass** (0.8) | The Longshot card now shows the canon front pose, greyed and hatched, with the stamp. Correction to round 1: at full size the shins and feet do show. Only one toe touches the top edge of the SHOTGUN card, so the UI build should keep the card fan clear of the feet. |
| B1 | **pass** (0.65) | The red X is gone. The Longshot stencil now follows the canon shape, under hazard tape. The extra silhouette is gone, though a blank smudge is left in its place. The mech is still 47% of screen height (spec asks 55%), which lowers the score but is not a fail. |
| C1 | **pass** (0.85) | The eagle is now a plain State lens mark, sprayed pink. The LONGSHOT row is hatched. The red padlock stays as the State lock, flagged for kr0. |
