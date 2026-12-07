# Field repair droids play check (2026-12-07, GDD-D278)

Editor play on kr0-linux, Game view 1998x1482, Undercity Uplink (op 1 step 2 via `op 1`, `op next`), dev `god on`, `freeze on` (off for the steal), `cam topdown`. No autopilot: E and aim came from `HlRunner.ScriptedInput`, timed in an Editor update callback; the sim state of each frame is logged beside it.

| Capture | What it shows | Sim state at the frame |
| --- | --- | --- |
| droids-01-broken | Broken Overclock droid lying on the street, orange reach ring, tag OVERCLOCK 22 S / BROKEN / HOLD E · FIX DROID | Broken |
| droids-02-fixing | 1.1 s into the hold: FIXING, the floor disc filling, the notched hold ring | Broken, hold 67 ticks by pilot 0 |
| droids-03-rising | Let go after 2.5 s: the rise puff | Working (fixed at 2 s) |
| droids-03-ready | Risen, READY / E · USE DROID | Working |
| droids-06a/b/c | Tap E: the droid flies to the mech (WORKING), hack sparks, then gone | Bound, then Spent at about 1.3 s; Overclock 21 s on the mech |
| droids-05-armour-full | A risen repair droid at full armour: ARMOUR FULL, no use prompt | Working; a tap does not bind it |
| droids-08-repair-ready-hurt | Same droid after `armor 35`: READY / E · USE DROID | Working |
| droids-04a/b/c | Repair droid used at 35 armour: flies over, weld flash at the mech, done | Bound, then Spent; armour 35 to 75 (+40) within 1.6 s of the tap |
| droids-07d/e | Steal: three drones set to 30% health fly at two working droids; both gone a beat later | Spent, stolen by enemies 9 and 10, each healed 13 to 29 |

Earlier frame (chase camera, before the tag fix) not kept: the toast "Armour is full: the repair droid waits for you." shows on the refused tap.

Findings
- Fixed here: the tag measured its 60 m / 20 m bands from the camera, so with the top-down camera (about 40 m up) the state line and the hold ring never showed. It now measures from the pilot's mech.
- Fixed here: the bake threw on FlyNormal (Orb 01's clip, not the Maintenance Orb's); the droid flies on its Idle.
- The model's tint is dark at night: the ring, the tag and the sparks carry green and orange, the body barely does.
- In top-down the mech can hide a droid behind it when the droid is up-screen of it.
- The steal reads only in part: the drones come in at the frame edge and the fizzle falls between the two frames.
- Walkers take a droid only within 4.4 m; two walkers passing at about 5 m left it alone.
