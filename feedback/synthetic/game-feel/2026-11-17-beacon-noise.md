# Beacon noise at the Uplink (game-feel audit, 2026-11-17)

**Verdict: concerns.** kr0 is right. At the Uplink peak the screen carries about 20 position marks for 4 places (the zone, two pods, the Juggernaut). Most of them repeat each other. Nothing scores 0, so nothing blocks. Readability and on-theme are the weak scores: canon `hud-v1` shows the charge with no light columns at all, and the pods only as ground arrows with distances. Basis: captures (S4 24 to 32, 11-13 16/28/31) plus code. Motion claims (ladder scroll, breath rates) are on paper: no video. The S4 boss frames are top-down because of the Xephyr pitch bug.

## What is on screen at the peak (wave 5, charging, 2 pods, me in the zone)

| Mark | Count | Needed now? |
| --- | --- | --- |
| Uplink column, 260 m, 3.2 m + 0.014 m/m wide, uncapped, scrolling ladder, 0.6 Hz breath, ghost through walls | 1 (+ghost) | **No.** I am standing in its zone; the dome, the edge line and the beat say the same thing |
| Pod columns, 70 m, ≤4 m, scrolling ladder, 0.7 Hz (2.4 Hz warning), ghosts | 2 (+2) | Partly: a pod needs one mark, not a skyscraper |
| Zone floor: dashed ring, thin inner line, **hatched disc** (the diagonal stripes in 28/31), edge line, fill arc, dome foot | 6 | Edge + fill only |
| Pod floor rings | 2 | Yes (pickup radius) |
| Pod HUD tags (LoopHud ring + REPAIR/OVERCLOCK) | 2 | **Duplicate** of the arrows below |
| Pod edge arrows with metres (HlPodFx) | 2 | Yes, one per pod |
| Uplink edge arrow (only when I am out) | 0-1 | Yes |
| Text: JUGGERNAUT, beat line, pod line "(n enemies left)", pod labels, distances | 6+ | Beat line yes; the pod line's count is noise until the warning |

Two of the symptoms are bugs. Two pointer systems for the same pod collide ("12136 M" in 24, "79 M / 70 M" in 30), and a pod label draws over the beat ("HOLD TREPAIRE", 28). In 11-13/31 the Uplink column is an opaque cyan pillar right of centre while you fight inside the zone. A Repair pod column uses the same cyan, the same shader and the same ladder as the Uplink, and it is drawn 2.2x brighter.

## Recommendations, ranked

1. **DO FIRST: the Uplink column steps down once the zone is up** (`DistrictView.TickExtract`, views only, cost S, about 20 lines + 1 test).
   - From activation (`ZoneR > 0`), ease the height 260 → 40 m over 1 s.
   - Cap the width at 4 m and drop the distance widening.
   - Stop the ladder scroll and hold the pulse at 0.8.
   - Turn the ghost off while I am inside the zone.
   - The existing edge arrow already says "come back" when I am out.
   - At UPLINK READY, flare it once: full height in ReadyColour for 1 s, then back to 40 m. That is the payoff.
   - **Keep** the full 260 m beacon in the approach. The GDD wants it "seen from anywhere".
2. **One pointer per pod** (LoopHud + HlPodFx, cost M).
   - Off screen: one arrow in the pod colour reading `REPAIR 70 M`.
   - On screen: the ring tag + label, no arrow.
   - Two pods closer than 80 px merge into `2 PODS · 70 M`.
   - Add the boss bar band (bar + beat) to `PodTagLayout`'s keep-outs (fixes F5).
3. **Clean the zone floor** (DistrictView.Extract / PodBeacon shader, cost S).
   - The zone's ring quad draws the pod recipe: a dashed band, a thin line and a 0.22 hatched disc, scaled to 45 m.
   - Drop the hatch and the thin line for the zone (pods keep them).
   - Keep the edge line, the fill arc and the dome. That is 3 marks, not 6.
4. **Pods shorter and quieter** (PodWatch, cost XS).
   - Height 70 → 24 m and width cap 4 → 2 m.
   - Show the column only when the pod is over 25 m away or behind a wall (LOD). Keep the floor ring.
5. **Shape tells the Uplink from a Repair pod, not colour** (shader flag, cost S).
   - Both stay crew cyan. Pink is Overclock; red is the State.
   - Uplink: a steady column with ink rails and no ladder.
   - Pods: the climbing ladder.
   - Later (M, needs art-director): the canon `uplink-one-name-v1` radio rings at the tower top instead of a column.
6. **Pod line says less** (PodWatch.Line, cost XS).
   - Show `PODS 2` through wave 5.
   - Show the "expire at wave clear (n left)" wording only at the 2-enemy Warning, with its flash and tick. Today the count changes on every kill for the whole boss fight.
7. **Reduced effects hold the motion** (cost XS). The ladder scroll (`_Time.y * 0.45`) and the ring dash spin ignore F8. Give them the wall's `_Drift` switch.

Untouched: Sim, the rules, the beat line, the JUGGERNAUT bar and banner (State red), the dome.

Files: `unity/Assets/Hardlight/Runtime/DistrictView.Extract.cs`, `Feel/HlPodFx.cs`, `Feel/PodWatch.cs`, `Ui/LoopHud.cs`, `Shaders/HlPodBeacon.shader`.
