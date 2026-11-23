# Convoy observer notes, round 1 (observer, read-only; seed 5 lost at stop 3, seed 6 ended by Editor crash)

Shots are in `art/hardlight/playtest/2026-11-23-agent-playtest/convoy-r1/`. Cause tags: (a) player judgement, (b) hands/tooling, (c) game.

## 1. What the player did well / badly

Well
- Read the objective banner correctly at once: `09-hold` red CONTESTED banner and red ring led to "back off, kill the Captain, re-enter". Bar kept progress. Right call (a).
- Learned the leash from the orange "GET BACK TO THE TRUCK" banner and used short Goto legs in attempt 2 (`r2-05`, `r2-09`). Kept the truck near full both attempts.
- Attempt 2 shot threats from the road instead of walking blind into the bay (`r2-17/18`): armour 72 at furnace gate vs 64 at the same point in attempt 1.
- Used the console dash at furnace gate (`31` to `33`): found the fastest stop clear, truck back to full, clock 4:10. Correct instinct, wrong state (armour 20).
- Wrote up every confusion at the moment it happened and flagged tooling limits honestly (logged hands that could not express a sidestep).
- Left Goto when something shot it and returned to fire at the rooftop drone (`r2-07`): killed it in two bursts.

Badly
- Stood still without firing for 8 s at furnace gate (`21-road`, armour 86 to 64, log t=91-100) and 6 s at the gantry. "stop" with no `fire` is the worst action in the hands. (a)+(b: its escort script only fired when a counter was above zero).
- Went into the Captain bay at 64 armour (`22`, `26`, `27`): two Riot Captains, the pink slab is the shield, the hit text in `27` says MISS. It shot into the shield. Should have flanked, used the pillar, or run the 4 s console hold first. (a)
- Fired `nearest` at 40+ m with the minigun: heat 64 at t=16, heat 92 before the first ring (`r2-07`), then LOCKED and NO DASH exactly when the Captain closed (`29`). Heat was spent on far, irrelevant targets. (a)+(b: aim assist has no range or kind filter)
- Ran ahead of the truck three times (`04`, `17`, `43`): ticks chewed the truck for 80 armour. The leash banner says the same thing the whole time. (a)
- Walked to the signal box at 6 armour with the guns locked (`44`, `45`): the correct play was to stay on the truck, wait for the guns, and let the ring come to the truck side. Then held a 20 s ring at 6 armour with a hostile diamond on screen (`45`: pink diamond and line at the top right, a rooftop shooter). Died next 5 s (`49`). (a)
- Misread the HUD twice: the log says the signal box ring is "visible only when close"; `44` shows the ring on screen at top right at 35 m, and `45` shows it 8 m away below the mech. The log also says "no directional damage indicator"; `42`/`45` show the pink diamond and line pointing at the shooter. (a, with a (c) clarity angle: the diamond is small and also marks things that are not shooting)
- Never used Netsight, Decoy, Trace, Blackout (attempt 1), jets or the heavy except once in the brawl. All three Netsight powers sat at 34 to 69 Bandwidth the whole run (`33`, `44`: BW 34 to 69). That is unspent resource while dying. (a)+(b)

## 2. Pointers for round 2 (truck invulnerable: `truckgod on`)

Use the run to see every beat, not to survive: stops 1 to 3, checkpoint 2, the two route markers, a clamper, overtime, the dock and the delivery. Use `stop N` only to skip dead road after you have seen it once; try `god on` as well to see content you cannot reach at 6 armour, but log the armour you would have had.

1. At every stop, before you hold the ring or console, look for enemies within 30 m. Kill or kite drones and Captains first; holding E with a drone on you costs ~30 armour (`r2-07`: drone cost 63 truck armour; `18`: drone cost 14 mech armour). Hold only on a clear screen or when the clock demands it.
2. Never use `stop` with no `fire`. If nothing is in range, do `back` or a Goto leg toward the truck. Reading a screenshot is free (turn-based), so never end an action in a standing position.
3. Fire only inside the gun's useful range: minigun inside ~25 m, bursts of 1.5 to 2 s, stop at heat 60. Never `fire nearest` at a target past 30 m. Check the heat bar before every action; at 70+ spend the action on movement.
4. Shoot by kind: rooftop and hover drones first (they hit you from out of cover), then clampers (act 2 on), then Captains last and only from the flank/back. Ticks last; they only chew the truck, and with `truckgod on` ignore them.
5. Treat the Captain shield (the pink slab, `27`) as a wall: orbit 90 degrees with `fl`/`fr` while firing until the pink slab is no longer between you and him; heavy when the slab is down. Use the gate pylon as cover (`27`, `29`). Never dash at him at heat over 60.
6. Spend Bandwidth every stop: Decoy (25) on a Captain pair before the ring, Blackout (40) on a gun line, Trace (20) before each drop to see the 5 s warning. Test one power per beat and write what it did. Wait for the crash repro first (section 4, item 5); cast with `netsight` off.
7. Escort at 8 to 10 m beside the truck, in the lane that faces the next stop; on a plaza or open leg stay on the truck's front quarter so the camera shows both truck and the road ahead. Stay within 12 m (the cyan ring). If the banner is orange, your next action is toward the truck, nothing else.
8. At a held ring (weigh-gate, signal box, checkpoint 2) go there with the truck, not ahead of it, kill everything inside the ring from outside it, then hold. At the signal box, the 20 s hold is the only dead time: fire at whatever walks in, do not stand.
9. Read the HUD in a fixed order every turn (section 3). In particular look for the pink diamond and line: it points at a hostile you cannot see; turn toward it and shoot it or break line of sight behind a building.
10. With `truckgod on`, deliberately test: let the clock run to 0:00 once (overtime banner, fuse, 60 s cap), stand 20 m from the truck to see the leash and the fuse, let a clamper bolt on (`clamp` 3 s solo) and shoot it off, and reach the dock. Write the banner text, the sound/radio line, and the clock at each.
11. Dash is a position tool, not an escape from heat: use it before heat passes 60, 8 to 12 m sideways to break a Captain's cone (the red wedge, `29`/`30`), never along the road.
12. If armour falls under 40, stop pushing: stay with the truck, kill only what is on the truck, and spend the next stop clear for armour (the clear repairs the truck, not you; so the real answer is not to take damage at stops 1 and 2).

## 3. Decision loop (each turn, in this order)

1. Banner: step name and colour (cyan ROLLING, orange GET BACK, red CONTESTED, cream HOLD). Pick the verb.
2. Top-left: armour, heat, lock text, Bandwidth, power costs. Heat over 60 or armour under 40 changes the plan.
3. Top centre: clock (and the progress strip pips), then the truck chip or ring. Is the truck on screen? No: next action is a Goto toward it.
4. Pink diamonds and lines on screen edges: where a hostile is. List them by kind (drone, Captain, tick, clamper).
5. Rings: orange/white ring or E glyph and its distance in the banner. Is it clear of enemies?
6. Choose the action: (a) enemies within 25 m, fire by priority, strafing (`fl`/`fr`) 1 to 3 s; (b) nothing within 25 m, move toward truck or ring, 3 to 8 s; (c) ring clear, hold E 4 s with `use`; (d) Bandwidth over 40 and 2+ enemies, cast one power.
7. Never hold position without fire; never act longer than 3 s with an enemy within 15 m.
8. After the action read `Log()`, note armour delta and heat delta. A loss over 10 armour in one action means the next action is retreat or a flank, not repeat.

## 4. Tooling changes (each under an hour in `QaLive`)

1. **Escort action `Escort(seconds, "fire kind")`**: keep within 8 m of the truck's front quarter on the road centre line (not behind the truck: a solid body, `r2-09`), fire at the highest priority enemy within 25 m. Uses `Raid.Truck` pos and dir (as `QaOpPilot.Convoy` does at `g.X = t.X - 4 * t.Dx`). Fixes: running ahead (`04`, `17`, `43`), standing behind the truck, 8 s idle at furnace gate. (b)
2. **Aim priority and range cap: `aim:drone`, `aim:captain`, `aim:clamper`, `aim:truckthreat`, plus `range:25` on `nearest`.** Reuse `QaOpPilot.TruckThreat(r)` for `truckthreat` (the enemy on the truck, truck-first targeting). Fixes: heat spent at 40+ m, ticks over drones (`03`, `r2-07`, `r2-14` rooftop drone). (b)
3. **Damage sources in `Log()`**: subscribe to `QaHitAttrib` (it names the source of every MechHit, per the header in `QaOpPilot.cs`) and append "armour -14: drone x3, captain x1, unseen sniper" and the truck's delta by source. Fixes: "could not see who hit me" (`42`, `49`). (b)
4. **Strafe and orbit: `Orbit(dir, seconds)`**: move perpendicular to the line to the nearest enemy (camera-independent), keep 12 to 18 m. Fixes: a `left`/`right` that moved along world z and took the mech 22 m from the fight; flanking the Captain shield. (b)
5. **Mid-action screenshot `ShotAt(seconds)`** (queue `ScreenCapture.CaptureScreenshot` at t seconds inside an action) and a Netsight crash guard: before casting, run the cast with `AutoHold=false` for the cast tick only. Log whether the crash needs the held 0-timeScale frame: the cast came while the game was held (`Time.timeScale = 0`). Fixes: no Netsight view in the run; the SIGSEGV is unexplained. (b)
6. **Objective reader `Objective()`**: returns the stop kind, the ring/console world pos, the distance and a camera-relative bearing ("ring 35 m, 11 o'clock"), plus the truck's bearing. Then `Goto(Objective)`. Fixes: the wrong signal-box coordinates twice, walking to guessed positions. (b)
7. **Pause guard**: every Act/Goto first checks for the pause menu (`Buttons()` contains RESUME) and clicks it; log "pause menu popped". Fixes: lost attempt-1 start and the second pause mid-run. (b)
8. **Auto-safety in actions: `guard:heat60` and `guard:armour40`**: end an action early when heat passes 60 or armour drops by 10, with the reason in `Log()`. Fixes: cooking the guns, the 8 s blind hold, 100 to 6 armour in 190 s. (b)

## 5. Game findings the player missed or got partly wrong

- (c) HIGH. Captain bay is unreadable: the covered bay roof is opaque (`25`: flat blue roof fills the left half), and in `27`/`22` two Captains and a pink slab share the frame with the mech; the shot text reads MISS. The new bay (GDD-D183 (4)) gives the truck a roof; the pilot's camera needs to see in. Fade the roof near the pilot or truck.
- (c) HIGH. The camera lens drops to ground level and sits in the Captain's legs (`29`, `30`): with the mech sprinting the camera pitch flattens. This was the real killer at furnace gate: the player could not see its own mech. Clamp pitch and distance in `CameraRig` with an enemy within 8 m. (Confirms the player's own note.)
- (c) HIGH. Armour is one-way and the stop clear repairs only the truck (`33`: truck 1200, mech 20). In a solo run with Captains at stop 2 the mech is at 20 by 2:45 on the clock with ~9 minutes to go. Needs an armour source (a pod, a repair on the checkpoint) or Captains with a lighter hit.
- (c) MEDIUM. Console hold clears the stop with both Captains alive and they then vanish (`33`, `34`): the best play is to ignore them. Also what a skilled player will do; make that a conscious design decision (kr0), e.g. console hold pauses while a Captain stands within 15 m.
- (c) MEDIUM. The route is a very open avenue after the gantry (`04`, `38`, `r2-05`): bollards only, no cover beside the truck, drops arrive from left and rear in the plaza (`38`). GDD-D183 (6) promises cover every 60 to 80 m; none is visible in these shots (the pink container at `r2-14` and the gantry pylons are the only cover). Check that the cover pass is in this build.
- (c) MEDIUM. Impound pace never bites: the clock read 2:00 to 4:10 the whole run and the player died of armour first (`13`, `33`, `38`, `45`). Overtime, the clamps and the dock were not reached in either attempt.
- (c) MEDIUM. None of the GDD-D169 layer is on the screen in any shot: no energy bar, no shield bubble, no turret, no cell, no alarm sirens, no clamper (the log also says no sirens phase). Either not built in this tree or not shown; the next round should say which (`Raid` has energy fields? grep) before blaming the player.
- (c) LOW. Hostile diamonds read as a long pink line to a small box (`45`, `r2-17`); the line is as long as the screen and looks like a laser, so players may read it as a shot, not a pointer. The same diamond appears for far drones that are not shooting. Make shooters pulse.
- (c) LOW. Kill count on the receipt: 21 vs 27 (`49`). "Dev mission: not banked -47" shows too: dev text on the player receipt only matters for kr0's QA, ignore.
- (c) LOW. The RMB pile-bunker tutorial bubble sits over the bottom of the screen during the Captain fight (`25`, `26`) and an empty Dz33 comms box shows (`r2-20`, text missing).
- (b) The overheat lock reads "LOCKED 0.5 S" at heat 16 (`29`): it is the lock timer, not the bar, but the bar looks nearly empty, so the dash refusal looks like a bug. Show the lock timer on the bar.
