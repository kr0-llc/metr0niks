# Convoy playtest: 2-player co-op pass (2026-11-22)

Build: `unity/Builds/Hardlight-Dev-Linux64/Metr0niks-Hardlight.x86_64` (dev build, main tip 14e693c6). Two copies on one PC over LAN (127.0.0.1), audio muted, saves in temp folders. Tester: QA agent (autopilot plus a few scripted keys), read-only on code. Captures: `art/hardlight/playtest/2026-11-22-convoy-playtest/coop-01..17-*.jpg`. Logs and raw frames: `/tmp/claude-1000/-home-kr0-Developer-Metr0niks--claude-worktrees-cool-chaum-08ed39/78dfadda-5a08-466f-8467-ad894a544d5b/scratchpad/coop/{s1,s2,s3}/`.

## What I ran

- Two nested X servers so the dev console could be typed into without touching kr0's desktop: `Xephyr :11|:12 -screen 960x540 -no-host-grab -glamor`. Players forced to Vulkan (`-force-vulkan`, NVIDIA, about 60 fps); the default GL path fell to llvmpipe at 1 fps under Xephyr.
- Host: `PULSE_SERVER=unix:/nonexistent/none DISPLAY=:11 Metr0niks-Hardlight.x86_64 -force-vulkan -screen-fullscreen 0 -screen-width 960 -screen-height 540 -autopilot -hlplayers 2 -hlhostlan -name Host -profile qahost -hlsavedir <tmp>/save-host -hlshots <tmp>/devshots-host -logFile <tmp>/host.log -quitafter 480`
- Guest: same with `-hlip 127.0.0.1 -name Guest -profile qaguest -hlsavedir <tmp>/save-guest -logFile <tmp>/guest.log`. Rejoin: the same line again with `guest2.log`.
- Console keys sent with XTest (`xtype.py` in the scratch dir): backquote, a line, Return. Screens grabbed every 12 to 15 s with `ffmpeg -f x11grab`.
- **Getting a co-op Convoy:** `convoy 4242` in the host's lobby did not work (finding H1). Workaround: a throwaway copy ran `op 2` then `code`; the host typed `resume HL1-...` in its lobby, so the room played op 2 step 1 (Convoy, alert 2) through the real op path. Two codes, two seeds: s1 (code 1) and s2 (code 2, raid seed 415686481 in the solo probe).
- s1: about 3.5 min of race, both on autopilot, to the impound. s2: about 2.5 min, guest killed at tick 3000 and rejoined about 25 s later, then host `spawn walker elite 6` to get a pilot down (host died, then the guest: a wipe). s3: a short manual try (F9 off, hold E at the cab); abandoned.

## What worked

- **No desync.** StateHash equal at every shared tick: s1 21 of 21 (ticks 600 to 12600), s2 host vs first guest 5 of 5, host vs rejoined guest 13 of 13 (to 7800, rebuilt from tick 0). No exception in any of the 5 logs.
- **The Convoy starts for both** with the same objective strip (DEPOT · HOLD E AT THE CAB, then ESCORT THE TRUCK), the same IMPOUND clock to the second on both screens (2:35, 2:04, 1:03, 0:32, 0:02; coop-05 to coop-08) and the same stop track.
- **Rejoin:** host logs `HLNET note PilotLeft Guest` then `PilotRejoined Guest`; toast "Guest left. Their mech stands idle; they can rejoin for 60 s." (coop-11); the rejoined guest lands on the same clock (2:01 on both).
- **Krew call-outs land on both screens at the same moment** (DAO "Strip that walker, I will price it.", coop-13; Spooky J on the guest, coop-15).
- **Host-only dev raid commands** reach both pilots on one tick (`spawn walker elite 6` -> "co-op: every pilot, on the next frame").
- Partner card shows the partner's armour, heat and heavy, and DOWN when they fall (coop-15); the receipt names the partner's state and scrap (coop-09/10/16).

## Findings

### Blocker
- None for co-op stability: no crash, softlock or desync in about 9 minutes of shared race.

### High
- **H1. `convoy [SEED]` in a co-op lobby is silently ignored on any campaign that is in an op (every new campaign is, in op 1).** The console answers "convoy: the host's next mission is a Convoy (start it from the lobby)", then the room plays the plain Uplink raid (WAVE 1/4 in the Undercity). Cause: `HlGame.NetTick` calls `PushRoomOp()` every lobby frame, and `HlGame.Ops.cs` line 291 sets `run.Spec = OpFlow.SpecFor(s)` whenever the host's op is live, overwriting the dev spec before `NetHost` reads `SpecSource`. The runbook's co-op Convoy route and the break plan's C1 to C12 setup both depend on it. Fix: in `PushRoomOp`, leave a dev spec alone (a `run.SpecIsDev` flag set by `DevConsole.DevSpecRaid`), or have `DevSpecRaid` say "leave the op first" when `RoomOp().IsOp`. Test: lobby `convoy` on an op-1 campaign -> Setup carries `RaidKind.Convoy`.
- **H2. An impound ends both pilots' raid on a MECH DESTROYED receipt with both mechs at 100 armour** (coop-09, coop-10; the clock hit 0:00 with nobody near the truck). `ReportScreen.Snapshot` sets `TruckLost` only when `!r.Truck.Alive`, so an impounded (alive) truck falls through to `PlayerWords.MechDestroyed`. Both players are told the wrong reason for losing. Fix: carry the impound in the snapshot (`Raid` already emits `HlEv.Impounded`) and add `PlayerWords.TruckImpounded` ("TRUCK IMPOUNDED"); `ReportScreen.DestroyedWordFor` picks it.
- **H3. The same receipt says the partner is "still in the mission · 18 scrap carried"** although the raid is over for both (coop-09/10). `ReportScreen.cs` line 350 only knows Down / Extracted / else. Fix: when `r.State == RaidState.Lost`, write "lost with the truck" (or nothing).
- **H4 (QA tooling). The autopilot does not play the Convoy.** `HlAutopilot` walks `Level.Route` and fights; it never holds E at the cab, stays by the truck, stands in a stop ring or shoots a clamp. In both seeds the pilots ran ahead to x 500 while the truck sat on NO PILOT NEAR, so no stop was ever worked in co-op and the clock ran out (s1). Every co-op smoke or soak of the Convoy is blind to stops, clamps, the fork and the bail until it does. Fix: a Convoy branch in `Sim/HlAutopilot.cs` that reuses the test `ConvoyBot` goals (stay within 12 m of `Truck`, the stop's control spot, E on console/cab, aim at `ClamperId` or the clamp).

### Medium
- **M1. Neither lobby names the mission** (coop-01, coop-02): only "ALERT 2" and a DEV tag. A guest cannot tell they are joining a Convoy (or op 2 at all) until the splash. `Ui/LobbyScreen.cs` has no op or step line. Fix: a line under ALERT from `RoomOp()` ("OP 2 · FOUNDRY BELT · CONVOY"), sent to guests with the Lobby message as `SetOp` already does.
- **M2. The down banner runs through the partner card and under the Convoy objective panel** (coop-14: "DOWN · WATCHING GUEST · IF YOU..." is cut off behind ESCORT THE TRUCK). Its last clause, from `Spectate.cs`, is "IF YOUR TEAM EXTRACTS, YOU GO WITH IT": a Convoy delivers, it does not extract, so the line is wrong for this mission as well as unreadable. Fix: move the banner below the mission strip when `ConvoyView` is active and give it a Convoy line ("IF THE TRUCK IS DELIVERED, YOU GO WITH IT" or whatever the GDD's rule for a downed duo pilot is).
- **M3. A rejoined guest sees the host as "Pilot 1"** on the partner card and on the receipt ("Pilot 1 went down", coop-12, coop-16); the first join showed "Host". The rejoin path does not carry pilot names (likely `Net/NetClient` rejoin welcome or `PartnerCard` name lookup). Fix: send the roster names in the rejoin snapshot.
- **M4. Toasts sit on the IMPOUND clock on both screens** ("Heavy n[3:00]charged" on the host, coop-03; "OVERHEA[1:23]NO DASH" on the guest, coop-15). Already on BOARD's juicer list for the OVERHEATED toast; it hits co-op pilots as often and covers the one number both must read.
- **M5. The objective strip says "NO PILOT NEAR · GET IN THE RING" but no ring is drawn round the rolling truck in any frame** (coop-05 to coop-08), and from the default chase view the truck is off screen with only an edge arrow. Two pilots chasing kills both lose it. `MissionHud.Chip` case 0: say "GET BACK TO THE TRUCK · 12 M" and give the off-screen arrow a distance, as the pod marker has.

### Low
- **L1. Uplink contracts show on Convoy receipts** ("Contract: Full combo FAILED", "Wrecking crew FAILED"; coop-09, coop-16): `snap.ContractName` comes from `LevelPlan` whatever the raid kind. Hide it outside Uplink, or give Convoy its own.
- **L2. The partner card keeps full bars and a ping after the guest has left** (coop-11); only the toast says so. Grey the card with "LEFT · REJOIN 0:54".
- **L3. Ping shows 255 to 840 ms on a loopback link during load and the first seconds** (coop-03, coop-17), then 40 to 60 ms. A frame-time artefact; worth a floor or "--" until the first raid second.
- **L4. At the depot the truck reads as a flat dark slab under a steep camera** (coop-17; my mouse input pitched the host camera, so treat this one as weak).

## Co-op balance (from MissionTune, RaidConvoy*, and the pair tests; not measured in play)

- What a duo gets compared with solo: truck armour x1.0 (solo x1.25 and a 20 s shield when each stop timer starts), full garrisons (solo x0.7 and response x0.5), barricade 700 (350), clamp 150 (105), stop holds x1 (x0.67), the first Bulwark on the stop 3 to 4 leg (solo none), marker add +45 (solo +60), overtime fuse 3 s (5 s); stop add +105 for both. Every lever goes against the duo, on the idea that two guns kill twice as fast.
- The pair tests say that idea does not hold for the truck: `HardlightConvoyTests.AScriptedTeamThatNeverFumbles...` pins seed 4 pair as **Lost at the dock on armour** (about 10:30, never to the clock), and BOARD's R3 note says pair seeds 4 to 6 lose the truck while unloading (7 to 9 deliver). `T14d` shows clampers happen for both sizes. The pair bot kills slowly and never screens the truck, but a human duo will often split up as my autopilots did, and then nobody screens it either. Half of the seeds lost by a "never fumbles" team is too hard for a duo. Suggest a duo dock pass before the D169 shield generator lands: duo `TruckArmor` x1.15, or the dock's contest damage scaled by living pilots, then rerun the pair seeds 4 to 9 (`FoundryConvoyPair` stays pinned).
- The fuse (3 s duo) and marker add (45 duo) are fair only if the duo stays together. Nothing in the HUD tells a split duo who is "holding"; with D169's Krew radio and Convoy Netsight layer unbuilt, the only cues are the strip and the edge arrow (M5). That absence hurts co-op more than solo: a duo naturally splits (one on the stop, one by the truck), and D169's three acts and shield generator were the planned answer.
- Bail (both living pilots in the 6 m ring for 2 s) and a downed partner not counting: not reached in play (see limits); code reads `aliveCount` as the plan says.

## Break plan co-op scenarios (`feedback/synthetic/qa/plans/2026-11-22-convoy-race-break-plan.md`)

- Runnable from a build only after the H1 workaround. C6 (drop and rejoin inside 60 s): **pass** (hash equal 13/13, clock equal). C10 partial: `stop` is NetPolicy Off by design; not typed. C1 (clock starts once, hash equal after the truck leaves): **pass** in both seeds. C7 (overtime with nobody near): the impound came, but the frames missed the overtime strip; the receipt is wrong (H2). C2 to C5, C8, C9, C11, C12 need pilots that work stops and the fork: **not run** (H4).

## Limits of the method

- Autopilot is not a human: it does not escort, so stops, clamps, the fork, the bail and the dock were never reached in co-op. Feel and fairness notes above come from code and tests, not from play.
- Both copies ran on one PC over loopback; no real latency or packet loss. Xephyr windows; the host camera pitch in s2 and s3 was changed by my test mouse input.
- Only two op-2 seeds, both on dev-marked campaigns (the code came from `op 2`), so every receipt says "Dev mission: not banked"; banking and the partner pay lines were not checked on a clean campaign.
