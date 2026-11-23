# Review: slice A, modifiers on splash and Esc menu (e8342823), GDD-D185 (6)

Scope check: diff touches only Hardlight/Runtime/Ui and Hardlight tests. No Sim, Net or Core change; no clock or float risk. No ported rule (reference-sim not relevant).

## Must-fix
None.

## Minor (go to the next slice)
1. PauseScreen.Fill decides the twist row from `game.RaidOp`, not from the raid. A dev-room or lab Convoy/Sabotage (RaidOp None, Spec.Kind != Uplink; see HlGame.cs:312 devConvoy) shows a twist row; the splash has the same inference. Prefer `r.Spec.Kind` when set. HlGame.cs:629 never passes `kind`, so the new parameter is only used by tests.
2. Esc layout: contract card spans y -10..420, Modifiers panel -246..-10 (touching, no gap), Code panel -409..-259. With the twist row hidden the panel keeps its full 236 height (half empty). Add a 6-10 px gap and shrink the panel to one row when the twist is hidden. Not looked at in an Editor; take a capture.
3. Pause desc box is 64 high for two 26 px lines (Full combo line is about 70 chars, wraps to 2 at 530 wide); tight and Text truncates vertically. Add best-fit (min 20) as the splash does, or make the box 72.
4. Splash card line: best-fit 16..24 in a 38 px box, 680 wide. Full combo line (about 70 chars) wraps and shrinks to roughly 18 px; fits, but small. Consider CardW 800 or a 2-line box.
5. Splash text widths otherwise fine: header 26 px, name 38 px (longest "Deeper insertion" in 680), twist card bottom 960 < Job at 990.
6. No-contract branch of the pause shows "TWIST None" on an Uplink raid; hide the row when the plan is null.
7. `HlHud.ConditionTop` is dead (comment still says "then the condition tag"); delete or fix the comment.
8. Tests: no layout test for the new Modifiers panel (the removed chip test had one for the chip). Add a rect-overlap check for Card / Modifiers / Code. Removed chip asserts are legit (feature removed); the new tests cover every contract x condition x twist on the splash and the Convoy/Strike/Uplink pause rows, so they are not weakened.
9. Co-op lobby panel and the city-map read-only panel (GDD-D185 (6) third place) are slice B; implementer notes agree.

## Checks that passed
- Wording: contract header shows pay "CONTRACT · +N SCRAP" via LevelPlan.Pay at plan level; Esc keeps progress, pay and DONE status, adds condition and twist with lines; chip removed from LoopHud; condition dropped from LevelLine (no duplicate).
- Twist hidden on Convoy and Sabotage in both places (SplashWords.TwistShown, Uplink only); condition shows on every kind; climb/no op counts as Uplink.
- Splash `rules` default null falls back to RulesProfile.Default; Refresh passes run.Rules.
