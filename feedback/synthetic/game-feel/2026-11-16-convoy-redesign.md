# Game feel: Convoy redesign (GDD-D132), plan mode

**Verdict: concerns** (on paper only, so never `pass`). No rubric 0, so no block.
Grade basis: kr0's ask, "relatively long and interesting like overwatch escort ... 15-20 minutes with different stops" (2026-11-16).

## What holds up

- The arithmetic is right: 1,287 m at 3 m/s is 7:09, stops 9:40, hold 0:45, total 17:34 (strip says 17:30).
- Three acts, ten stops, a branch, two rests, checkpoints and 2 truck resumes are the right ingredients.
- Branch, crane hook, valves and barge dock are ours, not Overwatch's.

## Fix before build (high)

1. **GF-1 Branch is dominated.** No timer, so A saves only 47 s; B has lighter drops and a pod. Pay for A: +30 scrap per pilot and a 25 s lull; B: drops at 30 s, two sniper pings, pod gives truck +10%. First ring held 2 s locks the lane.
2. **GF-2 Dock.** The decision says pause "and no mech is near"; the build plan pauses on any enemy within 10 m. The second can stall the finale on one drone. Use a x0.33 fill while an enemy is within 10 m. `LastLoadAt` 0.8 to 0.6 (surge 18 s to 36 s); bar locks at 95% until the Elite dies.
3. **GF-3 Solo at 30 to 45 m.** Progress must persist when you step away; `SoloHoldScale` 0.67 (capture 15 to 10 s, signal box 30 to 20 s); stop half-waves enter 8 s apart; a 10 s truck shield when a timer starts. Check solo wave scaling.

## Concerns (medium)

4. **GF-4 Escalation.** Act 2 lands Bulwark, snipers and ticks at stop 4. One per stop (4, 5, 6). Stop 1 at 0.7 of wave 1.
5. **GF-5 Variety.** 5 of 10 stops are a ring and a bar. Loading as 3 wave-gated 25 s lifts; spill crust creeps 1 m/s; dock stays the one unbroken hold.
6. **GF-6 Long legs.** Driving is 41% of the time; the 332 m leg is 111 s, over the plan's own 90 s test. Six named ambush recipes, no repeat in a leg; a barricade at 150 m (8 s).
7. **GF-7 Rests.** First real breather is 12:15. Add a 25 s no-drop train-shunt beat with the act-2 card (5:00) and a 20 s calm at the fork (7:30); longest gap 11:30 down to 6:45.
8. **GF-8 Resumes.** Resume armour floor 40%; spend a resume only on a destroyed truck; checkpoints between loading lifts and at 50% unloaded so a dock loss replays about 60 s.
9. **GF-9 Rewards.** One payout in 17 minutes. +6 scrap per cleared stop (x alert scale), and make the truck visibly change (loaded after stop 6).
10. **GF-10 Readability.** Cyan is route, lamp, ring and open gate over orange. Shapes for kinds; a reason chip over the truck; edge truck bar and an under-fire bark for 30 to 45 m; route strip on the HUD.

## Low

11. **GF-11** A roof sniper or a hidden drone can freeze a ring: height cap 6 m, Trace at 45 s, 5 s credit at 90 s.
12. **GF-12** Capture-then-payload-then-overtime is Overwatch's hybrid, and "three waves" echoes First Light. Keep our verbs loud, avoid "overtime" in the UI, give stops 6 and 10 scripted mixes (kr0's call on how close to stay).

## Pacing card (good team, branch A)

| Span | Now | Try |
| --- | --- | --- |
| Longest no-rest stretch | 11:30 | 6:45 |
| Surge at the dock | 18 s, 1 drop | 36 s, 2 drops plus Elite gate |
| Payouts | 1 | 1 + 10 stamps + A bonus |
| Resume armour | as it was | at least 40% |

## Not checked

Mech speed, solo wave scaling, truck damage budget over 17 minutes (needs a sim run), exploit abuse (exploit-hunter), line wording (lore-writer), the open ops 3 to 6 Convoy length question.

Report: `feedback/synthetic/game-feel/2026-11-16-convoy-redesign.json`
