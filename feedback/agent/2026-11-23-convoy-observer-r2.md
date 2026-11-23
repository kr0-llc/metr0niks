# Convoy observer notes, round 2 (read-only; r2 log and report, 14 shots viewed in convoy-r2/)

Causes: (a) player judgement, (b) hands/tooling, (c) game.

## 0. Is there a fork? No. Checked.
- `Gen/ConvoyLevel.cs` and `HardlightConvoyFunR1bTests.cs` (NoFork_TheTruckAlwaysTakesBranchA...) say the route is branch A from the start. The stop list still holds 10 entries (Depot, Capture, CraneGate, RailCrossing, Checkpoint, PlateStore, Refuel, SlagSpill, QuayGate, Dock). Stops 5 to 8 (PlateStore, Refuel, SlagSpill, QuayGate) are "skipped stops": the truck rolls past their spots (`StopSkipped`, "the skipped stops' spots are road: GDD-D161").
- What the player saw were dev jumps (`stop 5..8`) into those dormant stops, plus the progress strip, which draws all 10 pips (see `84-dock1`: pips after checkpoint 2 are listed). In a live run checkpoint 2 goes straight to the dock. So the claim "four-stop fork" is wrong for play; it is a (c) clarity issue only for the strip, which shows stops that never happen, and for testers who `stop N`. Do not repeat it. `77-plate` (PlateStore, "DEFEND THE LIFT") is dev-only terrain.

## 1. Which pointers changed the outcome (player numbers)
- Kite at the furnace gate (P5/P3/P11: back 2 s firing, fwd 2 s cooling, 8 cycles, clock 16-43): enemies 5 to 1, armour 100 to 93 (`32-kite`). Round 1 same stop: 100 to 20 and dead. Biggest win.
- Hits() (my spec 3): named every loss (walker-ram 22, walker-stomp 14, drone-orb 21/7/7). Diagnosis went from "unseen shots" to a list. The two worst deaths lost it only to `| head` in the player's own wrapper.
- Escort (spec 1): zero idle and zero running ahead on legs (28 s of road, armour 100, `04`/`05`); did not stop deaths (below).
- State() bearings (spec 6): found every ring and console; the console "GATE SHUT - CLEAR THE GUARDS" step was finally read (`29-approach`, `34-near`).
- "Never hold still without fire" (P2) and "go to the ring with the truck" (P8): the weigh-gate cost 22 armour, not 36; stop 3 cleared at 65.
- Did not help: heat guards (deadlock, section 2), `aim captain` (fixed since), Escort fire priority.

## 2. What the player still does badly
- Standing in a held ring with a drone orbing it (signal box: 100 to 65 over 22 s, drone-orb 21 then 7, 7; `48-hold2` shows the white drone beam from the right and the pink diamond at the bottom right). The hold is the one place the pointer "kill drones first" was skipped. (a)+(b: hold hands only fired inside range).
- Escort into a garrison: `Escort` sat 8 m behind the truck in the bay mouth, armour 78 to 34 to 0 (clock 75-115), and again 71 to 0 in about 3 s on the open leg. A 12 s leg is too long when two Captains are near. (a)+(b)
- Let the barricade bleed 36 s of impound (2:38 to 2:03, `56-stuck`) because State() has no word for BLOCKED and the barricade is not an enemy. Wasted 4 aim tries on the road rather than the wall. (b)
- Spent about 25 calls on heat guard deadlocks (guards fire at once while the held world is not cooling). The coordinator has fixed the trigger rule. (b)
- Used `stop N` and `god on` to reach everything after clock 99. That is right for coverage (the task), wrong as a read on difficulty; keep the log honest about it.
- Left overtime by 12 m and was impounded in 7 s with Captains on the truck (`72-fuse`, `73`): correct as a test, but the player did not test the other half: holding inside 12 m with enemies on the truck (`70-overtime`).
- Never saw the delivery or the exit; stopped at LAST LOAD with the cap (`93-unl3`).

New pointers for next time
1. Before a ring hold, scan for drones (white beam, red orb on a rooftop or hovering). Orbit, kill drones, then hold. If a drone orb lands during the hold, step out of the ring, kill it, step back (the bar keeps progress).
2. Escort legs of 4 s with a Hits() check between them; after any single hit of 20+ armour, stop escorting and kite from 20 m.
3. At a BLOCKED banner, stand beside the barricade (not behind the truck), `fire x z` at the wall, 3 bursts, and watch the bar. Write down how long it took.
4. At the dock, first kill the clamper from outside the ring, then count the unload bar every call; the last load has two Captains and an arm-shield walker (`93-unl3`): kite them from the gate side, never from the middle.
5. Use the dock repair pod (cyan "REPAIR 129 M", `84-dock1`): go to it as soon as armour is under 60 and log what it gives. It is the one armour source in the mission and nobody has used it.
6. After checkpoint 2, `stop 9` directly (not 5 to 8) and finish the delivery and the exit with `god on`, to see DELIVERED, the exit ring and the receipt.

## 3. Playbook for the next agent (paste as the default prompt)
You play the Metr0niks Convoy turn by turn from screenshots. The world only moves during your actions, so think freely and act in short steps.
Every turn, in this order: (1) banner colour and text: cyan ROLLING keep with the truck; orange GET BACK go to the truck now; red CONTESTED or GATE SHUT or BLOCKED an enemy or wall is the job; cream HOLD the ring is clear, hold E. (2) Top left: heat over 60 means no fire this turn; armour under 40 means stop pushing and fight only from 20 m. (3) Clock and truck: is the truck on screen? (4) Pink diamonds and lines point at hostiles, white beams are drone shots: turn toward them. (5) State() bearing to the next ring. (6) Choose one action: enemies within 25 m, fire by kind, 1 to 3 s, strafing; nothing near, Escort 4 s or Goto; ring clear, `use` 4 s; barricade, shoot the wall from beside it.
Rules: never stand still without fire; never hold a ring with a drone alive; never fire past 25 m; stop at heat 60 and cool with a move, not a wait; kite Captains from 20 m with back-fire then fwd-cool, circling so the slab is not in front; target order drone, clamper, walker/Captain, tick; stay within 12 m of the truck except to hold a ring; read Hits() after every action and change plan after a 20+ loss; use `aim walker` for Captains until `captain` is verified. In a truckgod run, visit every beat once: stops 1 to 3, barricade, checkpoint 2, overtime, a clamp, the dock unload, last load, delivery, exit; log banner text and clock at each.

## 4. Tooling still missing (ranked)
1. `Cool(s)`: no-fire stand-in that advances game time until heat is under 30 (or 4 s). Fixes the deadlock workaround and the 25 wasted calls.
2. `Hits()` in the same return as every action's `Log()` line (not a separate call), so a pipe cannot drop it. Fixes the lost sources on the two worst deaths.
3. `ShootWall()` / `fire barricade`: aim at `Raid` barricade centre (`Level.Mission.Barricade`) with a standoff point beside the truck, and State() word `BLOCKED barricade 350`. Fixes 36 s lost.
4. `Escort` with a stop condition: end when an enemy comes within 20 m or a 15+ armour hit lands, and never park inside a garrison bay (stay 12 m back while `stop` is Crane/Checkpoint). Fixes 78 to 0.
5. `Hold` verb: `use` that auto-targets drones within 40 m (aim drone, no range cap on height). Fixes the signal box 100 to 65.
6. `Exit/Deliver()` and State() fields for the dock bar (unload %, clamp, `lastLoad`), pod bearing, `stopSkipped`. Fixes the unseen delivery and the strip confusion.
7. A Netsight crash repro, and `Shot` queued after the held frame. The two SIGSEGVs both followed a render with the Netsight overlay on while the time scale was 0; try `Go()` for one frame before the overlay. (Not for the player; for kr0.)

## 5. Verdict for kr0 (both rounds)
- Route: too open between the set pieces, not everywhere. Real terrain exists at the weigh-gate gantry, the furnace bay (when the roof and the gate-shut step are readable), checkpoint 2's barrier street (`68-cp2`) and the dock bay; the 100 to 200 m between (`04`, `54-bend`, `75-trek`) are bare asphalt, bollards and one container. Fights happen where there is no cover: drops arrive from three sides (`32-kite`, `54-bend`).
- Hazards: none act. Bollards, the overpass slab and the pink container do nothing; the barricade (`56-stuck`) and the gate-shut console are the only rules in the terrain, and they work.
- Pace: carried by waiting (barricade 36 s, unload 70 s with no bar sound, signal box 20 s). Clock was never short in a clean run (2:00 to 4:10); overtime and the fuse read well.
- Difficulty: with the truck damaged, the truck survives; the pilot is the weak point (armour never regenerates; a Captain ram is 22 of 100). With the truck invulnerable, the same: armour 100 to 0 in 99 s on the road at seed 5. Only the dock pod repairs, 200 m off the route; nobody found it in a live run.
- Clarity: banners and bearings good; weak points are the camera at gates (`29`, `71`), the strip showing 10 pips with 4 never played, no arrow to the barricade, and the pink line looking like a shot.

Five changes to the one authored map (Resources/Maps/foundry.json):
1. Put a repair pod at each checkpoint (furnace gate, checkpoint 2) 15 m beside the truck, not only at the dock. The mech's armour is the whole run.
2. Add one 8 to 10 m pinch (two container stacks or jersey barriers, like `68-cp2`) at x about 300 to 340 on the plaza, and move the barricade into it with a cover spot beside it.
3. Cut the strip pips and the skipped stops from the HUD and shrink the plaza stops, or keep the PlateStore alley (`77-plate`) as a real stop: it is the best terrain in the build.
4. Give the furnace bay one flank catwalk and fade the bay roof (`25-close` in round 1) so the pilot can see the Captains; add one steam vent pair in the bay that hits enemies too.
5. Add a 20 m wall pair on each open leg every 60 to 80 m (GDD-D183 (6) promises it; not seen in these shots), with one sweeping crane arm at the gantry as the first hazard that acts.
