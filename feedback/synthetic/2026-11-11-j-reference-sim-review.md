# Review: J, reference sim to GDD-D93 (255a01d8)

Checked against GDD-D93, design/gdd.md line 44 (Levels), sim.js. `node tests/reference-sim/rules-check.js`: 0 FAIL.

## Constants (sim.js:149) match D93
count .15 (drone count), hp .1 (drone hp), wcount .35, whp .2, dmg .08, scrap .2, pay .1. All seven agree with the GDD text.

## Where each is applied
- Drone count: sim.js:900 `nb` uses count; zoneSlots:1984 uses count for take:"bot" (pack, Wrecker) and for `give` (packs). OK.
- Walker count: :900 `nl` uses wcount; :1984 uses wcount for take:"loader" (Bulwark take and give). OK, "snipers and Bulwarks follow it".
- Walker hp: newLoader :879 uses whp. OK. Elite loader multiplies that (x2), fine.
- Drone hp: newBot :873 uses hp (.1). OK.
- Enemy damage: every mech-damaging site already used "dmg" (.08). OK.
- Scrap: drop payout :1168, cache pod :1522 use scrap (.2). OK.
- Pay: contractDone :2341, revive :2374, callinPrice :2693 use pay (.1). Matches "contract pay and the revive price keep 10%". Call-in price is not named in D93 or the GDD sentence; the plan text says it too, so keep, but kr0 has not ruled on it.

## Tests: changed to the rule, not the output
Hand check of each new expectation:
- patrol bot hp L3: 60 x (1+.1x2) = 72. OK.
- drop L3: 10 x 1.4 (scrap +20%/level) x ...: both forms correct.
- L2 wave 2 queue = 5: loaders round(1x1.35)=1, bots round(4x1.15)=5, pack takes round(2x1.15)=2 and gives round(1x1.15)=1: 1+5-2+1 = 5. OK.
- cache pod 8 x 1.4 = 11. Strike 40 x 1.2, Sniper pair and Juggernaut x1.2: all drone/"hp" step, consistent with the code.
- REW, revive price use `T.level.pay` (the constant, not the literal 1.1). Acceptable, but it is slightly circular; a literal would be sturdier.

## Must-fix
None for the stated scope (constants and where applied).

## Should-fix / open (not blocking)
1. Missing test: nothing asserts walker count (wcount, e.g. L3 loaders = round(n x 1.7)), walker hp (whp: loader hp L3 = 160 x 1.4 = 224), or enemy damage +8% (dmg). The botHp and queue tests only reach the drone steps; the loader hp change at :879 is untested. Add one case each in rules-check.js.
2. Ambiguity D93 does not settle: which health step the snipers, Bulwarks, Wrecker, Juggernaut, Warden and other bosses take. Code gives all of them "hp" (drone .1) via newUnit :2015 and the boss sites. D93 says only that snipers and Bulwarks follow the walker count. Ask kr0 or state it in the plan; do not guess.
3. Stale comment sim.js:176 and :2692 still say `T.level.scrap` for the call-in price (now `T.level.pay`).
4. Out of this slice, still unported from D93: the wave list (sim.js:134 waves are {3},{4+1},{4+boss},{6+2},{5+1+boss}, not 3 / 3+1 walker / 3+Elite / 4+1 / 4+1+Elite), and zone gating (roster all from level 1). The commit does not claim these; make sure BOARD.md keeps them listed.

## Determinism
No new floats of note: lvm is the same pure function, rounding points unchanged. No clock or iteration-order change.

## Verdict
Pass, with should-fix item 1 (add tests for walker count, walker hp, damage) strongly recommended and item 2 sent to kr0.
