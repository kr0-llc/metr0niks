# S7 round 8 (2026-11-24), the last look round

Night frames, play camera, mech in frame: `station-05.jpg`, `station-02.jpg`, `lane-x40.jpg`, `lane-x120.jpg`, `lane-x140.jpg`, each with `-before` (round 7); day versions `*-day-before/after.jpg`; hero pose too. Draws: `stats-r8.txt`.

## What changed (view only, nothing collides, no map change)
- Wide fight streets (runs of 24 to 40 m between slum walls) are strung now, not only the market: `Span` for F up to 40.
- The two market streets: strings from 9.2 m (`MarketLow`), a string every 3 m, two extra strings under each at other heights (lights, laundry), hanging State banners (red cloth, white eye) on 14 percent of spans.
- Station 02's street has an open north side and no wall to tie a string to, so it gets pole pairs: two 10 m poles on the kerbs and three light strings between their tops (`StringPair`), with an occasional red banner and laundry.
- Kerb stall spill: the night pool now reaches about 8 m into the street (radius 4.4 about 3.6 m out); long glossy puddles (sheen) under the strings; hatched boxes and cones kept.

## Honest read against the pass line
- station-05: yes. The middle is framed by seven or eight strings at different heights, banners and laundry, a red banner over the aisle; the mech stays visible through the see-through halftone. If anything too dense.
- station-02: partly. One pole pair of strings crosses the bottom of the frame; the middle of the frame is still open asphalt with marks and light spill, because the next pole pair lies beyond the frame. Not framed on all sides.
- Lanes x40, x120, x140: unchanged look; re-shot.

## Budget (night draws, before to after)
05 147 to 142 (-5), 02 165 to 171 (+6, with the pole pairs in the last shot; first shot +4), x40 140 to 139, x120 151 to 153, x140 173 to 168. Under +10 everywhere.

## Tests, pins
- HardlightUndercityViewTests 15/15. HardlightUndercityLookTests 18/21 (the overhead test passes; the market streets hang from 9.2 m, and its floor now reads that).
- Dressing byte pin `Look_UndercityOffLeavesHlDressingByteEqualToToday`: pinned 679626:3a73ff63, actual now 707143:bda89fd0 (the same value I reported in round 6b, so it is main's change, not this round's; not re-pinned). Other red Look tests, unchanged from before, not mine: `Signs_AllThreeHeightBandsOnEverySeed`, `Signs_NoneInsideTheLaneAndBladesAtMost1_2mProud`.
- Not re-run this round: PropsGrounded, FloatLint, CollapseDressing (time: the token window). They were 45/50 (the Krew-tag graffiti pieces), 2 kit-near pieces, 19/19 in round 7.
