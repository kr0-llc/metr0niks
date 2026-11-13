# Hardlight prototype spec

Updated Nov 6, 2026 · @kr0 · The main playable build of [the GDD](../gdd.md). Rules live in the GDD; this file holds what is specific to Hardlight. Why a choice was made is in the [decision history](../../decisions/gdd-decisions.md) and the [TDD](../tdd.md). What is built right now is on `BOARD.md`.

## Stack and layout

The engine, assemblies, determinism, save and net protocol are in [hardlight-tdd.md](hardlight-tdd.md) (sections 2, 3, 7 and 8).

- **Scenes** (`unity/Assets/Scenes/`): `HardlightRaid` (the game; menu Hardlight > Play Raid), `HardlightLab` (the combat sandbox with sliders and a spawn tool; Hardlight > Play Combat Sandbox), `HardlightShowroom` (assets and animations, no raid; Hardlight > Play Lab).
- **Look:** the ink look (heavy brush outlines, hatching, neon on indigo, government units in red). Crew mechs wear the Night Krew skin by default (kr0 2026-11-07, "a cooler cyberpunk skin"): graphite plates, glowing neon tags and lamps in each pilot's pink or cyan (P1 pink tags and cyan lamps, P2 the reverse, P3 all pink, P4 all cyan), a neon edge line in the tag colour, two glowing back vents; the old dusty pink is kept as Krew pink (code only, no garage UI). Working values until kr0 marks them. Shader checks: Hardlight > Build > Preflight Shader Check.

## Scale and units

The GDD's numbers are design units; Hardlight scales them in one file, `Hardlight/Sim/HlTune.cs`.

| Quantity | Hardlight value |
| --- | --- |
| Length scale | design length × 6.25 (`LenK`) |
| Speed scale | design speed × 1.82 (`SpeedK`, 8 ÷ 4.4) |
| Mech size | 6.5 m tall (`MechScale` 0.65 of the first frame; a per-raid tune field, Lab slider 0.4 to 1.0, dev command `tune MechScale X`). Body radius 1.56 m, so the world blocks a 3x3-cell footprint (0.4 is 1x1, 0.84 and up is 5x5) and 7 cells of height; enemies keep their size |
| Nav sizes | The nav (2 m nodes, `NavClear` 11, `NavFoot` 2) is sized for the walker (5x5 cells, 7 high) and Bulwark (5x5, 8 high); an Elite walker is 7x7 and 10 high and the boss is wider and taller: each follows a flow field over nodes it fits (`FitElite`, `FitBoss`, 9x9 with a cell of slack). The mech is not limited by the nav: it fits 3 m gaps and 7 m ceilings |
| Mech top speed | about 8 m/s, reached in 0.4 to 0.6 s |
| Dash | 22 m/s for 0.4 s, about 8.8 m, 10 heat |
| Jump-jet | one per airtime, 10 heat |
| District | 400 × 336 × 96 m (`RaidGen`), 20 m streets |
| Block | one 1 m voxel; the GDD's blocks, chunks and holes are counted in them |
| Chunks | street level 12 m so a breach fits the mech, upper walls 8 m (`StreetChunk`, `UpperChunk`) |
| Tick climbing (GDD-D104) | up or down a wall face at `TickClimbSpeed` 5.46 m/s (`TickClimbMul` 0.5 of the 10.9 m/s run); pathing as before (straight at a mech it sees within `TickChaseNear` 30 m, the flow field otherwise), climbing only where that way is blocked; climbs down an edge over `TickClimbDrop` 3 m, drops off a lower one (`HlRoster`). The tick view lies flat on the face and skitters at the climb's rate; `TickView.Climbing` and `SurfaceNormal` are the hooks for the new spider meshes |

## Generated district

- The district is generated from the climb's seed by the Raid generator in `Hardlight/Gen/`, meshed at 1 m voxels, with a nav layer baked for enemy flow fields.
- Five bands from the Undercity up to the podium plaza; wave N lands in band N, 60 to 100 m from the mechs along the nav path. Wave 1 lands in sight of the insertion.
- Checks every district passes: a walk from insertion to podium, at least 75% of the street in a clear square for two mechs, a clear arena at the top.
- The extraction point (GDD-D101, D103) is the Route's end on the podium's far corner (`RaidLevel.Extract`), the uplink terminal's spot. Its reserve is `2 x ExtractR + 4` = 64 m square (was the 36 m helipad), 4 m in from the district's east edge and 6 m from the north or south edge, so the whole 30 m zone (`RaidGen.ExtractR`, was 16) sits on clear podium floor with 10 m of air (tested for seeds 1, 2, 3, 4, 5, 6, 7, 8, 42 and 1234; the generator can hold the full 30 m, so no smaller radius was needed). No ring is painted any more: a 5 m ring (`TerminalPadR`) marks the terminal's pad, and the four cyan posts are gone. The terminal itself is the view's (no voxels, no collision). It is at least 0.7 of the longer side (400 m) from the insertion, and at least 0.5 from the Deeper insertion, for seeds 1 to 50 (tests).
- After wave 4: the approach trickle drops a drone 40 to 80 m ahead along the Route every 8 s (at most 3 alive, one more a drop per 30 s waited) and a trail of 3 to 5 scrap cubes lies on each Route point ahead. Wave 5's boss or Elite lands on the point's node, the rest 45 to 90 m around it (`AroundLo` = zone + 15 m; GDD-D103, was 40 to 80); the charge trickle lands 70 to 110 m from the terminal (GDD-D103, was 30 to 60) every 8 s (at most 4 alive, one more a drop per 20 s, a walker joins from 30 s; GDD-D102, was 6 s and 6). With no node in either band, the far edge widens x2 once (`OutsideWiden`), never the near edge, so neither lands in the zone. The Wave5Elsewhere twist (saved id kept) now moves wave 4 to the deck.

## Controls (default keyboard and mouse)

| Input | Action |
| --- | --- |
| WASD / arrows | Legs, camera-relative |
| Mouse | Torso aim; the torso lags the crosshair and a diamond shows where it points. Camera pitch -35 to +55 degrees in the open, -35 to +30 under a deck, so the floor and the deck's underside are both in reach |
| Left mouse (hold) | Right-arm light gun |
| Right mouse (press, hold, release) | Left-arm heavy: timing ring at the crosshair |
| Q | Shoulder active |
| Shift | Dash (ground or air) |
| Space | Jump-jet (one per airtime) |
| Tab | Toggle the Netsight map (0.06 s in, 0.04 s out, real time; the camera cuts to the overview, no fly-over); the map cursor starts on your mech; keys 1 and 2 cast the hand abilities at the map cursor |
| R | Trace (reveal and mark; was Ping before GDD-D100) |
| Middle mouse | Ping (GDD-D91 Proposed, named Ping by GDD-D100; not the R Trace): marks what the crosshair is on, or with the map open what the map cursor is on (an enemy, a pod or the salvage crate within 4 m), else the spot. The Ping follows its target, lasts 8 s, at most 3 per pilot (the oldest goes), and middle-clicking within 3 m of your own Ping takes it off. Shows at once on your screen; the partner sees it on the same tick. No sim effect Verified 2026-11-08 in solo play and by loopback tests; no two-build run yet, the chirp is not yet heard by kr0, and the desync report JSON does not list the flag bytes. |
| 1, 2 (outside the map) | Call in a supply |
| Esc | Pause (single-player; co-op shows it and keeps running) or close the map. The pause shows the shared contract (name, what to do, progress, pay, done), level, condition, twist, seed and the fitted parts' keys |
| E (hold) | At the uplink terminal after wave 4: hold 2 s within 4 m of it (standing within 8 m of its floor, or in the air over it up to 24 m) to drop wave 5 and its boss there and grow the zone (GDD-D101, D103); the HUD says "E · ACTIVATE UPLINK" in reach, "UPLINK · n m" out of it; a let-go or a step out of reach starts it over |
| Enter / R | Main button of an overlay; at 100% charge, extract |

## Camera and settings

- **Camera:** chase camera. Settings picks the view: Chase (default), Far chase, Shoulder or Top-down, saved as `hl.camera`. Walls between the lens and the mech fade to a stipple; damage never moves or zooms the camera. In co-op, while my mech is down the camera follows my living partner (spectate) under a banner that says what brings me back and how far their wallet is from it; it returns to me the moment I am revived.
- **Tips:** `TipSettings` keeps `hl.tips` (Show tips, default on; the pause has a "Show tips" switch and "Reset tips"; also a row in the Settings drawer) and `hl.tips.seen` (tip ids shown, or features used, on this device). No first-raid cards (GDD-D106): `TipNudges` (`Runtime/TipNudges.cs`) shows training nudges when a feature goes unused (move after 8 s still; jets and dash after 25 s of play; fire after 8 s and heavy after 12 s with an enemy in view; Trace after 10 s with no enemy in view and Trace ready, wiggling the R chip; Netsight after 8 s with a castable power and the map never opened, wiggling the TAB hint; cast after 6 s in the map with a castable power), plus the moment tips (first overheat, Elite, crate, boss, zone charge). One at a time, 4 s apart, none within 3 s of a hit; a nudge is 5 s, a moment tip 6 s. H hides the tips for the rest of the raid. Texts that depend on the extraction zone sit in `TipText`.
- **Settings:** camera view, music volume, effects volume, `hl.music`, saved on this device. There is no reduced-effects setting and no remapping in this build.

## Garage and pause screens

- **Garage** (concept ASSET-044 r1 #1, kr0 2026-11-08): one bay; the mech stands large on the left and wears the selected part before it is bought (`GarageMech`, six built mechs cached). Scrap top left with two small links, "Netsight hand" and "Replay a seed" (seed field, twist, resume code), each opening one small panel. One cream panel on the right: six slot tabs with drawn icons, a short scrolling part list (name, owned or price), three bars (Armour, Speed, Heat; `GarageScreen.Bars`) with the change as + or -, Power and Weight chips under the part line only when the part changes them, one button that says what it does (FIT, BUY 79, NEED 30 MORE, LOCKED, FITTED), upgrade and repair small under it. A pinned note: "CONTRACT · SHARED", name, one plain line, 0/goal, "+N scrap each", level and condition; in co-op it reads the lobby's seed and raid level. The pause in co-op dims less and says the raid keeps running. DROP IN big, bottom right. Crew figures walk short lines behind the mech or work in place (`GarageCrew`). Card art for seven parts in `Resources/HlItemCards/` (ASSET-034, 336 x 450); the rest show initials until ASSET-043.
- **Raid HUD:** no contract card (GDD-D86 built at kr0's word); a top-centre strip shows for 3 s at each contract step and when it is done; the condition is a small chip.

## Dev tools

Backquote (`` ` ``) opens the dev console in the Editor or a development build; it holds the raid while open. `help` lists the commands. Commonly used: `level N`, `wave N`, `seed S`, `restart`, `scrap N`, `bandwidth N`, `give PART`, `fit SLOT PART`, `loadout PRESET`, `hand A B`, `unlock supply|slot3`, `cast ABILITY`, `god`, `noclip`, `freeze`, `infinite heat|bandwidth|ammo`, `timescale X`, `tune [FIELD VALUE | reset]` (sets a tune field for the next restart), `spawn KIND [elite] [n]`, `clear`, `killall`, `boss`, `tp`, `cam VIEW`, `netsight open|close`.

**In co-op** the console works too (kr0, 2026-11-08). It cannot hold a co-op raid: while it is open my mech stands still and the world keeps running. Each command has a co-op rule. **Anyone, any time:** `help`, `cam`, `netsight`, `hud`, `screenshot`, `log state`, `code`. **My own save, in the co-op lobby or garage only:** `level`, `scrap`, `give`, `fit`, `loadout`, `hand`, `unlock`, `resume` (the room sees the new build at once). **Host only, in the co-op raid:** `god`, `freeze`, `infinite heat|bandwidth|ammo`, `wave N`, `spawn KIND [elite] [n]` (25 m ahead of the host, a boss 40 m; no `at` or `ahead`), `boss`, `clear [queue]`, `killall`; they land for every pilot on the same tick and the flags cover every mech. **Host only, in the lobby:** `tune`. **Off in co-op:** `noclip`, `restart`, `seed`, `timescale`, `tp`, `heat`, `armor`, `atb`, `rscrap`, `bandwidth`, `cast`, `scenario`. A guest gets "host only in co-op"; the host's switches start off each co-op raid. Every pilot sees a toast when the host's command lands ("Host: god on, 5 walkers"). **A dev raid banks nothing** (default pending kr0): once a host command has landed, that raid is a dev raid on every machine, release builds too. It ends with no scrap, no climb, no wear and no death for anyone, so neither the save nor the resume code carries it, and the game says "Dev raid: nothing banked". If saving to disk is on, the save it started on only loses its in-raid mark, and every later write of the session goes to a temp folder. While the console is open in a co-op raid, nothing you type reaches your mech, and closing it drops any press still pending. Verified 2026-11-08 by the loopback tests (`NetCoreTests`, `NetPlayTests`, `DevPlayTests`, `DevRaidSavePlayTests`); no two-build run yet. Known gaps: the desync report JSON leaves out the dev bytes, and in the Editor the dev-raid temp save folder lasts until the next domain reload.

## Tests and Unity from WSL

The test suites, how to run them from WSL through the Unity CLI, and the golden-hash re-record procedure are in [hardlight-tdd.md](hardlight-tdd.md) section 10.
Performance budgets and the preflight check are in section 11 of the same file.

## Next

Accepted by kr0 on 2026-11-10, in the GDD (master plan `design/plans/2026-11-08-hardlight-plan.md`). **Built (2026-11-12, GDD-D103, kr0's playtest):** the uplink terminal (hold E 2 s within 4 m), no zone before it, the zone growing out of it to 30 m over 6 s as wave 5 drops, the charge trickle 70 to 110 m out and the rest of wave 5 45 to 90 m out; the terminal is a stand-in from primitives in the ink kit's materials (`DistrictView.Terminal.cs`: plinth, console, slanted screen, mast and dish, about 8 m), waiting on the art thread for a real model (spec note: a State console on a plinth with a mast and dish, the screen turned to the approach, crew cyan once lit). The autopilot walks to the terminal and extracts on 9 of 20 level-1 solo seeds (was 1 of 20). **Built (2026-11-11, workstream D):** GDD-D101 activate the boss, then hold the extraction zone (E hold to start wave 5, 16 m zone since kr0's 2026-11-11 play (was 12), 60 s charge); GDD-D97 the combo drains in 8 s while the mech stands still, with no Bandwidth penalty. **Built (2026-11-11, workstream E):** GDD-D99's Bandwidth gains x1.5 (no cast meter), GDD-D100 the R ability is Trace and the middle-click marker is Ping. D's sim, HUD and feel are built: the extraction point, E to start the boss, the charge and both trickles, floor cubes lost at extract (the report says "Left on the floor: N"), GDD-D97's standing-still combo drain, the extraction strip, hold ring, edge arrow and combo drain bar, the beacon column, zone ring and floor arc, the Netsight point, and the beacon, hold, charge and boss sounds.

## Known gaps against the GDD

Check `BOARD.md` for the current state (the master plan is `design/plans/2026-11-08-hardlight-plan.md`). Open at the time of writing (2026-11-08): the Night sector condition is defined in the GDD and not built; the hand has three slots with Supply and the third slot locked until a salvage crate gives them (GDD-D88: the Elite's crate gives one random item the pilot lacks, a part, Supply or the third slot; one crate item per climb, GDD-D92; the crate on the Elite's back, the antenna model and the open cue are built, the Uplink antenna's Bandwidth totals are not swept yet); the sim does not enforce ability locks (they live in the save); only two pod types of the GDD's four are built; the level growth, waves and roster now match the GDD (GDD-D93), but `tests/reference-sim/sim.js` still follows the old text; extraction follows GDD-D101 (sim, HUD and feel; see Next); co-op revive at the wave clear and Tandem are in the sim (workstream G, 2026-11-11), but a down pilot's camera still follows their own wreck (the spectate follow of the survivor, the revive and short-wallet cues and the TANDEM stamp are the juicer's next step); the wave-3 and wave-5 boss is one Juggernaut-style walker with no sheet (no Sniper pair, no Warden, no Wrecker); only three of the GDD's ten contracts are built (Bring it down, Full combo, Wrecking crew; the other seven are parked on `hold/contracts-3b`, a local branch on one machine, to be pushed), so "no two levels of a climb share one" is not met over five levels; the contract draw changed in this build, so a seed from before it plays a different climb; Wrecking crew counts health lost as blocks (Hardlight chunks lose health, not voxels); not every sector condition, pod type, call-in or hazard prop in the GDD is implemented yet; the Bandwidth totals need a re-sweep with Mk III ability costs. Co-op after a raid (verified 2026-11-07, loopback): the room returns to its lobby; a guest who gives up after a late resync banks nothing even when the team extracted (kr0 2026-11-08: they get nothing, by design), and leaving from the Dropped overlay after the room ended still counts as a death. Dev `tp X Z` lands on the highest floor, so it cannot put a mech on the street under the transit deck.
