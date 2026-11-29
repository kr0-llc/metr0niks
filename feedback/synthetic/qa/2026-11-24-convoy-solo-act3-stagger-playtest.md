# Convoy solo act 3 with SoloAct3Stagger 30 and H5 on the pack path (playtester, 2026-11-24)

Build: main (merge was already up to date), Editor Play mode, sandbox save `/tmp/hl-playtest-solo2`, audio muted, Editor closed after. Console: `mtune SoloAct3Stagger 30`, `convoy 4242`, `truckgod off`, then `stop 4`, `clear`, `tp 200 150`, hold the checkpoint ring, roll. Captures: `art/hardlight/playtest/2026-11-24-convoy-solo-act3-stagger/` (8 PNG). Clock times below are raid seconds; "leg" = from the truck rolling out of checkpoint 2.
Caveat: my hands are coarse (QaLive steps of 3 to 6 s, `Escort` with fire priority, no cover, roofs or jets). A real player reacts faster; this bounds a careful but slow pilot. All three attempts used the dev jump to checkpoint 2 (garrison removed, armour a clean 100).

## Verdict
Fairer than 2026-11-24 morning: the pieces now arrive in separate groups and the pilot lived to the dock in 3 of 3 attempts (last time 0 of 3 reached it, dead at about 76 to 150 s into the leg). Still 0 of 3 delivered: every death is at or near the dock, to a four-walker or Captain group that arrives while the pilot is already low. H5 never fired and I could not make it fire: the lamp cannot be shot from the lane.

## Attempts
| # | Delivered | Died where and why | Walkers alive at worst | Truck at end | Clock |
| --- | --- | --- | --- | --- | --- |
| 1 | No | Dock unload (truck x 532): standing in the ring on `use` with drones orbing me, then a Captain ram 31 and a tick pair; armour 80 to 0 in 20 s | 1 Captain + 1 walker + 5 drones + 2 ticks (8 enemies) | 464 | died 396, 28 kills |
| 2 | No | Truck x 416 z 231, 193 s into the leg: 4 walkers at 5 to 10 m, armour 90 to 0 in under 4 s, heat 80 so I could not answer | 4 walkers | 636 | died 226 |
| 3 | No | Dock, 288 s into the leg: entered the dock with 30 armour (took 70 on the lane at clock 142 to 187, 4 walkers), unload on `use`, Captain walker came in at clock 300 | 4 walkers at once (clock 172 to 187), Captain at the dock | 566 | died 315, 27 kills |
| 4 (probe) | No | Walker pack at door 6 while I tried the lamp: armour 34 at clock 145, dead 5 s later | 3 walkers on me + 1 at the door | 1077 | died 152, 1 kill |

## Did the pieces arrive spaced? Yes, mostly
Leg start 33 (attempt 2). Groups seen (first sighting, clock; leg seconds in brackets):
- A: 1 walker + 3 drones (door 6, 172,316): 73 (+40). Attempt 3: 62 (+35). Attempt 1: 109 (+33, 2 walkers + drone).
- B: 2 snipers + 2 walkers from doors 7 and 8: 99 (+66) in attempt 2, 94 (+61) in attempt 3.
- Ticks (4) at 140, clamper at 150, 4 walkers + clamp at 205 to 217 (+172 to +184); a second 4-walker group with 2 drones at the dock lane at 162 (attempt 3).
- Attempt 1 (first): A 109, B 158, ticks 184, sniper + 2 drones 216, walkers 246 and 276.
Gaps between groups were 25 to 50 s, never the 20-in-8-bodies spike of the morning run. The exception: attempt 3 clock 162 to 187 the dock-lane group (3 walkers + 2 drones) overlapped a leftover walker and a clamper, 6 enemies in 10 s. Truck loss in the open leg is small now (1200 to 1076 in attempt 2 at clock 130; 1200 to 944 at clock 150 in attempt 3). The truck is no longer the limit; the pilot's armour is.

## H5 (slag pour at x 168-190, z 304-316)
- Fired 0 times in 4 plays, killed 0.
- The pack does cross the band: group A's walker comes out of door 6 at (173,313), is at (177,308) one second later and (189,299) four seconds later (attempt 2 t=82 to 86; attempt 3 t=78 to 86). That is the right place. The problem is where the pilot is: the walker is in the band at truck z 230 to 245 (leg +35), and the lamp is 70 m ahead of the truck, so the pilot (who must stay within 12 m of it or stall the clock) is not in range. In attempt 4 a walker stood in the band at clock 145 (truck z 285) and I was at (189,272), 43 m south.
- The lamp is behind a wall. Standing in the lane at (198,308), 12 m from it, minigun fire at (186, 8, 315) strikes the building wall at the lane's west edge and wrecks blocks (screenshot `a4-lamp3.png`); trigger hit stayed 0. There is no lamp glow or marker visible from the lane. The brief says it is "visible from the truck at the rejoin": I did not see it in any frame from the lane or the truck.
- Tool note: QaLive aims `fire X Z` at eye height, so for the lamp I fed `ScriptedInput` with y = 8 by hand; same result, wall.

## Fair compared with this morning?
Better, not fair yet. The stagger gives a quiet gap (25 to 40 s with nothing alive at clock 100 to 140 in attempt 2) and a pilot with full armour can clear A and B. What kills now:
1. Dock-lane group of 4 walkers + clamper (clock 205 to 217, leg +172): ram 22 and stomp 14 each, 90 armour in under 4 s with heat 80, no pod in reach.
2. The dock unload: standing on `use` for 70 s with drones and a Captain arriving in waves; no repair pod on the route after the checkpoint pair (the `REPAIR 128 M` pointer was always behind me).
3. Armour never comes back between groups (attempt 3: 100 to 56 to 30 over three groups; one pod pickup at clock 118 in attempt 2 restored it, I did not choose it).

## Findings
1. **High, combat.** H5's lamp cannot be shot from where a pilot stands; it sits behind the lane wall and no tell shows. Feel principle: no agency (the rule exists, the player cannot reach it). Fix: move the lamp onto the lane-facing wall at x 190 to 196, z 296 to 304, or open a window in the wall; add the ConvoyHazardTells lit lamp in the lane's view (foundry.json H5 trigger, `Runtime/Feel/ConvoyHazardTells.cs`).
2. **High, combat.** Even then the timing is wrong: the door 6 walker is in the band at truck z 225 to 245, about 70 m before the pilot is near. Fix: arm H5 for the second door-6 walker (clock +45 to +50, truck z about 280) or move the door drop to when the truck is at z 275 (RaidConvoyDoors RouteM 764 to about 820).
3. **High, combat.** The dock lane's 4-walker group arrives at the moment the pilot is lowest; 90 armour in under 4 s is a dodge-less death for my slow hands. Fix: split it into 2 + 2 across 20 s, or lay a repair pod 40 m before the dock lane (solo pods at route markers, GDD-D195 (10)).
4. **Medium, combat.** Dock unload is a stand-and-hold: 70 s in a ring while drones orb and a Captain walks in. Feel principle: no recovery window. Fix: drones are the killer; move the dock's last-load Captain 20 s later or let the unload bar keep progress when the pilot steps out for 6 s (it does for rings; check the dock ring).
5. **Medium, UI.** `GET BACK TO THE TRUCK 12 M` at exactly 12 m while strafing stalls the truck and the clock keeps draining (impound 164 at clock 226): I lost 10 to 15 s in each run to ring edge stalls. Fix: a 2 m hysteresis on the roll ring (`ConvoyNearR`) or show the ring on the ground.
6. **Medium, UI.** Pause menu opens by itself when the Editor loses focus (4 times): in a build this is probably the right pause-on-blur, but it silently held the clock during my steps. Not a player issue; noted for tooling (QaLive needed a RESUME click each call).
7. **Medium, UI.** A pile-up still hides the mech and reticle under red walkers and drone discs (`a1-approach.png`: walker and a Captain cover the ring, mech readable only by its crosshair). Fix: ChaseCamera pull-back with 3+ enemies within 8 m (juicer).
8. **Low, UI.** The dock `CLAMPED - SHOOT IT OFF` and `SHOOT THE CLAMP` tell work (`a1-dock.png`), but the pilot at 13 m from the truck stalls it again after the clamp is gone (attempt 2, clock 205 to 214: truck 966 to 878 while I stood 13 m off).
9. **Low, UI.** Report receipt says `Kills x28` on a dev run with `Dev mission: not banked -124`; the minus sign next to scrap reads as a loss. Fix: show 0 or a muted `not banked`.
10. **Low, text.** Death at the dock reads `MECH DESTROYED / KREW GARAGE` with no mention of the truck's state or how far it was from delivery (a1-death.png). A line `Truck 464 / 1200, dock 60 percent` would tell the player they were close.

Best moment: attempt 2 at clock 100 to 140: nothing alive, a pod pointer, a quiet walk beside a truck at 1076 armour, then ticks and a clamper as separate small beats (the stagger doing its job). Worst moment: attempt 3 at the dock, 30 armour, truck 566, unload bar creeping while a Captain walks across 40 m of open ground (`a3-unload.png` is the receipt: the death hit while I stood in the ring).

## What to tune (proposals, none applied)
- Keep `SoloAct3Stagger` 30; it gives the quiet gaps (leg +40, +66, then 25 to 50 s steps).
- Dock lane group: 4 walkers at once (+172 s) to 2 + 2 spaced 15 s, or a pod there.
- `TruckRunShare` can stay 0.5: truck loss was small in all runs.
- H5 lamp position and trigger timing (above); this is a `foundry.json` change for the Kit thread, plus the RouteM of door 6.
- Roll ring hysteresis (`ConvoyNearR` 12 to 14 for the stall, 12 for the start).

## Not checked
H4, H6, H8 and the other hazards; Netsight casts; cover and roof play; a twitch pilot's dodges; a real checkpoint arrival (garrison and honest armour); delivery and the exit ring (never reached). The delivery screen was not seen. Go/no-go for an itch push: no-go until a pilot can both trip H5 and survive the dock lane (blockers 1, 2, 3).

## Not touched
No game code edited, no commits, kr0's save untouched, one Editor, closed.
