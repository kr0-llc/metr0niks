# Convoy race break plan (anomaly hunter, `plan` mode, 2026-11-22)

Scope: the Convoy race as built on main 14e693c6 (GDD-D161 Slice A, protocol 38+; op 2, Foundry Belt). No play was run; this is for the hands-on tester (solo) and the co-op tester. Audit findings are in `2026-11-22-convoy-race-anomaly-audit.md` (ids F1 to F16). GDD-D169 items (shield generator, energy cells, hackable turrets, Convoy Netsight layer, Krew radio, three acts, 3 s generator start) are **not built**: do not file them as bugs.

## What the tools can and cannot do (read first)
- `convoy [SEED]` starts the mission (solo now; in the co-op lobby the host sets it for the next mission). `stop N [a|b]` jumps the truck (1 to 9, **solo only**, NetPolicy Off; a jump to 5 to 8 still begins that skipped stop). `god`, `freeze`, `killall`, `clear`, `spawn KIND` are host-only in co-op. `timescale X` is solo only. `log state` and `check watch on` work anywhere but know nothing of the race (F6).
- **There is no console command for the clock** (`Raid.DevRace` exists, only tests call it) and `tune` reaches HlMoveTune only, not the race block. To reach overtime you must burn the clock: solo `convoy 1; god on; timescale 8`, leave the depot (hold E at the cab or wait 30 s), then do not clear stop 1 for 180 s of sim time (22 s real). Ask the implementer for `race SECONDS` (calls `DevRace`) before the long runs; marked **[race]** below.
- Co-op cannot jump: the co-op tester plays the real route with the host's `god on` and `killall` between stops. Stop N times: weigh-gate 15 s capture, furnace gate 3 s hold after its garrison dies, rail crossing 30 s hold, fork 2 s on a lane ring, dock unload 90 s.
- Numbers (MissionTune): clock 180 start, +105 per stop 1 to 4 and dock arrival, +60 solo / +45 duo at markers (stop 5 and 7 spots, branch only), cap 240, fuse 5 s solo / 3 s duo, overtime budget 60 s, stay-near 12 m, clamp 150 HP x walker scale (x0.7 solo), bolt 2 s within 5 m, bail 30 s, ring 6 m, E 2 s, half of 80 x scrap scale.

## Solo scenarios
| id | Setup | Abuse | Oracle and pass line |
| --- | --- | --- | --- |
| S1 | `convoy 1` | Idle at the depot, never press E. Then hold E 1.9 s, release, hold again | `softlock`: clock stays 3:00 until the truck leaves (auto at 30 s); gateT resets on release. `sequence`: clock must not start before the truck leaves |
| S2 | `convoy 1; god on; timescale 8` **[race]** | Leave depot, clear nothing, let 0:00 pass at the truck, then step 13 m away and back at 4 s | `sequence`: OVERTIME shown, fuse 5.0 refills on return, impound at 5.0 s away (IMPOUNDED event, why 0). HUD: expect "OVERTIME", budget and fuse; report title (F2) |
| S3 | as S2, stay within 12 m | Stand on the truck 60 s | Impound at 60 s budget (why 1) though held; `exploit`: none by design |
| S4 | `convoy 1; stop 2` then clear 2 in overtime | Clear stop 1 or 2 while OVERTIME | Overtime ends, clock = 105 (not 105+old), next overtime starts with full fuse and budget (T09). Check `RaceAdd` event V (lost seconds) |
| S5 | `stop 4`, clear gates fast | Clear 1, 2, 3, 4 back to back with `god` | Clock caps at 240; each add past it reports lost seconds; HUD never shows more than 4:00 |
| S6 | `convoy 1; stop 4` | Stand in lane A ring 1 s, in lane B ring 1 s, back to A 1 s | F9: fork locks A on the second visit (cumulative). Expect an unwanted branch |
| S7 | `stop 4`, clear fork, `Branch` a then repeat on b | Run the leg to the dock on each branch with `god on` | Marker adds at stop 5 and 7 arcs once each (60), no stop work at 5 to 8, no quay garrison; `sequence`: marker passed twice never |
| S8 | `stop 4` then clear the fork by hand | Walk into the bail ring at once vs at 29 s vs 31 s; hold E 1.9 s and release; hold with a walker adjacent | `sequence`: bail extracts at half pay 40 x scale once; dark after 30 s; no second light. Check ring height (F8): note if the ring sits on a roof or over a drop |
| S9 | S8, then push on | Ignore the pickup; reach the dock | Bail goes dark, full pay + time-left pay; `BailDark` at delivery; no bail after the delivery |
| S10 | `stop 4` + `spawn walker 5 ahead` ... clear fork; light the bail; `god off`, let mech die in the ring | Solo death while BailLit | `sequence`: Lost, Banked 0, no BailOut |
| S11 | `stop 9` (dock jump) | Let the last load come; stand near, shoot nothing for 120 s | F4: unload 90 s x 0.33 while contested; log fill rate, clock, overtime. `softlock`/impound timing is the oracle |
| S12 | `stop 9`, `spawn walker` close to the truck 10 s before it finishes | Clamp at the dock (last load brings a clamper): do not shoot the clamp | Unload pauses; clock burns; impound by budget. Then shoot it off: unload resumes. Aim at the truck +2 m high. `softlock` only if the clamp cannot be hit (cover, Los) |
| S13 | `stop 6` .. `stop 8` jumps | Jump to a skipped stop (5, 6, 7, 8) and clear it | `sequence`: dev-only begins work; stopDone adds 105 and moves NextStop to 9; marker 5/7 not paid twice (T12) |
| S14 | `stop 9`, finish the dock, then **do not go to the exit** | Stay at the dock with enemies alive; let them hit the truck | F1: truck dies after DELIVERED. `sequence`: expect a Lost report with cargo delivered |
| S15 | `stop 9`, deliver, stand in the exit ring 6 m, hold E 1.9 s / 2 s / dead mid-hold | Exit hold with a second pilot dead | `sequence`: extract at 2 s; scrap banked; no double reward |
| S16 | any, `god off`, walk the mech into the pit/edge, jet at the map edge during overtime | Fall or die while the truck rolls | `nan`: position inside the district box; wipe = Lost (MaxResumes 0), no checkpoint resume |
| S17 | `convoy 1; timescale 8; check watch on` | Run a full clean solo route | `check` false positives (F6): note any FAIL softlock during a 30 s rail hold or clamp shoot-off, and any FAIL sequence at extract |
| S18 | `convoy 1; stop 3` then `stop 1`, `stop 4`, `stop 2` (backward jumps) | Jump backward and forward | `sequence`: markers and bail flags do not reset (dev only; expect no crash, record the clock) |

## Co-op scenarios (host `convoy` in the lobby, guest joins, host starts; both `god on` is host-only and covers both)
| id | Setup | Abuse | Oracle |
| --- | --- | --- | --- |
| C1 | Duo at depot | Host holds E at cab, guest far away; then guest holds, host far | `desync`: `log state` hash equal on both at the same tick after the truck leaves; clock starts once |
| C2 | Duo, clear stops 1 and 2 | One pilot down (let it die), partner clears stop 3 (rail) alone | Add reads alive count (105 either way); the fuse still duo 3 s (F7); `desync` hash compare at each stop clear |
| C3 | Duo to the fork | Guest on lane B ring, host on lane A ring, then swap | F9: lane A wins ties, cumulative time; both clients must show the same branch (`BranchLocked`) |
| C4 | Duo, fork cleared, bail lit | Host in ring holding E, guest 15 m off; then guest in ring, host dead | `sequence`: bail needs every **living** pilot in the ring; downed partner banks nothing (GDD-D136). Both clients extract on the same tick |
| C5 | Duo, bail lit | Guest quits (pause menu Leave) or kills the network during the 30 s | F3: partner's mech idles alive; does the bail still need it? Does the window pass? `desync`: host ends with a 60 s rejoin slot |
| C6 | Duo mid-race | Guest drops (kill the process), rejoin inside 60 s, rejoin after | Rejoin rebuilds from the host log (`StartNetRaid`); `log state` hash at the rejoin tick equal; clock and overtime fields identical |
| C7 | Duo in overtime **[race]** | One pilot holds, the other walks 50 m; the holder dies | `sequence`: fuse 3 s (duo) burns once nobody holds; downed pilot never holds (Holds checks Dead); idle guest mech counts as holding if within 12 m (F3) |
| C8 | Duo at the dock | Both pilots shoot the clamp at once; one pilot dead | Clamp HP full (not x0.7) with `Mechs.Count` 2 even if one is down; hash equal; unload resumes once |
| C9 | Duo, delivered | Both pilots die after DELIVERED (wipe) | T24: Lost, Banked 0. Then one dies, one extracts at the exit: team banks the living pilot's scrap only |
| C10 | Duo, any stop | Host `timescale`, `stop`, `restart`: all must refuse in co-op | `crash`: refusals say "off in co-op", none reaches the sim |
| C11 | Duo, pause | Host pauses with the clock under 0:10 and during overtime | Clock and fuse frozen on both machines; hashes equal after resume |
| C12 | Duo, solo-vs-duo numbers | Compare the same seed solo and duo: barricade HP 350 vs 700, truck armour x1.25 solo, clamp x0.7 solo, hold x0.67 solo, bulwark leg 3 only with two | Numbers read off `log state` and the HUD match MissionTune; a duo with one down keeps duo numbers |

## Invariants to watch in every run
Clock never above 240 unless dev-set; never negative; overtime never with RaceT > 0; BailLit only after stop 4 and never twice; ClamperId and ClampOn never both set; at most one clamper alive; truck arc never decreases; Delivered never undone; State changes once (Playing to Lost/Extracted); no `error:` in the log after an impound or a bail.
