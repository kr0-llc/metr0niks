# QA: First Light onboarding, fresh save to the receipt (2026-12-06)

Build: dev Linux player of main a42bd2571 (`Metr0niks-qa-linux/.../Hardlight-Dev-Linux64`), Xephyr :81 1280x720, Vulkan, audio off, fresh `-hlsavedir`, kr0's save untouched. Input was synthetic XTest (aim and camera control are clumsier than a human's, noted where it matters). Captures: `2026-12-06-first-light-onboarding/*.jpg` (names below).

Route: title, NEW CAMPAIGN, intro reel, Dz33 contact, garage (EQUIP, both powers), city map, Undercity briefing, drop splash, training MOVE, JET AND DASH, SHOOT, HEAVY, HOLD E, SWITCH ON NETSIGHT (Tab), TRACE (R), LEAVE NETSIGHT, hunt (broke 1 camera by hand), waves, receipt, back to the garage. Not reached: the Unknown stop, the Uplink raid.

Dev skips used (each marks the campaign dev): `god on` at armour 9 in the SHOOT beat; `killall` to pass SHOOT; `tutorial beat 5` to pass HEAVY (see F2); `libcams break all` for the other three cameras; `win` for the three waves. Everything else is played.

## Findings, most important first

**F1 (blocker for a new pilot) The SHOOT beat still drains a fresh pilot.** Armour 100 to 9 in about 2 min (j8, k3, k13, k14). Dz33 says "Two riot drones ahead", but they engage from the left and behind: Dz33 line at j7, drones at the left edge, 42 M then 18 M (j8). The shoulder camera hides the left third behind the mech, the lone edge arrow is small, and the drone orbs are orange discs that hide among windows. I lost 91 armour, killed one drone by hand and never killed the second. Armour does not regen, so the pilot enters HEAVY at about 10 and Spooky J says "Plates are going" (e3). A death restarts training. Repro: new campaign, walk the MOVE mark, dash, then stand still 20 s. Code: the SHOOT spawn in `unity/Assets/Hardlight/Runtime/MissionViews/TutorialView.cs` and `Sim` RaidTutorial; smallest fix: spawn them 30 m dead ahead inside the view cone, and refill armour to 100 when the SHOOT beat ends (or make training drones deal 0 until the first has been hit).

**F2 (major) The HEAVY beat is hard to land and the walker piles onto the pilot.** The walker walks 78 M at 2 m/s (about 35 s of nothing, h2), then ends on top of the mech at 4 M, so the camera shows the walker's back and the mech is hidden (h5). Four heavies were all MISS (h13): the beat's heavy fires at the reticle and the reticle sat on a wall. Dz33's "Missed. One sec" count works. A new pilot would not know to back off and aim. I passed with `tutorial beat 5`. Code: walker spawn distance and speed in the training spec; smallest fix: spawn the walker 35 m ahead in view and let the heavy auto-aim assist (as the camera lock does) while it is the beat.

**F3 (major) The camera can sit inside a building and hide the mech.** After the walker fight the mech stood in an alley and the camera looked at a facade for the rest of the beat (b5b, also after pressing T through the views); the mech and the box were invisible, only a marker said where to walk. Code: chase/top-down camera collision in `unity/Assets/Hardlight/Runtime/` camera rig (grep `HlCamera`); smallest fix: push the camera out along the pitch when an obstruction sits between mech and lens.

**F4 (major) Briefing and splash say "six cameras"; First Light has four.** The step card, the drop splash line and the hologram label ("BREAK THE CAMERAS 4/6", d3, l2) say six; the HUD shows four pips. Code: First Light text in the briefing/loading card (grep "six cameras" in `unity/Assets/Hardlight/Runtime/Ui` and `content/text`); smallest fix: say four. The step card body is also cut at "When the slums are quiet" behind the hologram (d3).

**F5 (major) Training objective lines do not name the key.** SHOOT THE DRONES, LAND THE HEAVY, SPLICE THE BOX, TRACE THE CAMERAS and LEAVE NETSIGHT name no key (j8, k13). The GDD says each beat's objective names the key ("HOLD RMB · RELEASE ON RING"). Keys come only from the caps hint (6 s idle, e.g. LMB FIRE appears only once a drone is in view, k4) and a one-off Tab pill. MOVE shows only the T pill (l4) and no Dz33 line was on screen when I first looked. Hold E is clear (z "HOLD E 6 M"). LEAVE NETSIGHT never says Tab (n3, n4). Code: `unity/Assets/Hardlight/Runtime/Ui/ObjectiveStrip.cs`, `ControlHint.cs`; smallest fix: add "· LMB", "· HOLD RMB", "· HOLD E", "· TAB" to the strings.

**F6 (medium) World markers clutter the training.** VAULT n M (orange diamond) is on screen the whole training although the vault is sealed (spec: no vault in training; the Netsight tip "M · NETSIGHT SHOWS THE VAULT" popped mid-SHOOT with a drone firing, k4). The pill sat on the drone (k14) and on the ARMOUR/HEAT labels (b5b, z3). In waves the vault diamond sticks to an unrelated building 90 m away (z2, z4). Code: vault marker gate in `HlHud.cs`/`TrainingReveal.cs`; hide until the hunt, and keep it off the HUD rect.

**F7 (medium) Centre-of-screen stack.** After the splice the BESTIARY toast, Spooky J's line and the "TAB NETSIGHT VISION" pill stack over the reticle (e3). HOLD E sits on the mech's head. Fix: move toasts out of the reticle column or delay the pill until the toast ends (`ToastLane.cs`).

**F8 (medium) Trace shows no camera while you do it.** The scout says "find the cameras", Trace costs 20 Bandwidth and the view is a street-level wireframe with only a dashed cone and no markers or arrows (n3, n4); the cameras appear as edge arrows only when vision closes (hn1). Bandwidth drains 100 to 43 in 14 s while the pilot reads. Fix: show the four edge arrows on Trace (GDD-D267 says Trace lights them), pause the drain for the scout.

**F9 (medium) Drones attack from off-screen in the top-down and chase views.** In wave 1, orbs arrive from below the HUD with no visible shooter (z4, z5). The objective strip also fades to ghost when the reticle is under it (hn3, hn4), which reads as a bug. Fix: widen the edge arrows for shooters, exempt the strip from the reticle fade.

**F10 (minor) SECURE THE AREA bar has five segments with the third marked**, the GDD says three (z2). The dz33 line "Neighbourhood's quiet..." and the wave 1 line shrink to a tiny font when they wrap (z1, c wave line). Code: `ObjectiveStrip.cs`, `Comms.cs` auto-fit minimum.

**F11 (minor) Garage and map.** The transmission box covers the power cards and the mech (g1, g3); the mech stays hot magenta in the garage (g1); the city-map labels MINISTRY CORE / GLASS QUARTER still collide (c1). The first-line text no longer says "Uplink raid" ("we're going on a raid"): fixed.

## Previous report, status
- SHOOT beat killed a fresh pilot: **not fixed** (F1).
- Markers over transmission boxes: **fixed** (box draws over the pill, c1/n3); but markers still cover HUD and enemies (F6).
- Uplink hard to find: not reached.
- Loading card MISSION text overflow: **fixed** (l2). Receipt wording: now MISSION BOUNTY (x2); "Dev mission: not banked" shown for the dev run.

## What worked
Opening reel, Dz33 contact, EQUIP then POWERS flow and TO METR0NIKS gate, briefing hologram, the HUD revealing itself (ARMOUR, then HEAT, then radar and scrap, BANDWIDTH after), the "Missed. One sec" heavy retry, HOLD E prompt and bar, TAB then R then Tab beat chain with Dz33's lines, objective pips, hunt camera cones, REPAIR/OVERCLOCK pods, the zone ring and extract receipt.

## Verdict
Go for a quick fix pass before kr0 plays: F1 and F2 would stop a first-time human. Everything after training runs.
