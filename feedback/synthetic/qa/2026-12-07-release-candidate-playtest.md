# QA: release candidate 2026-12-07.c6223e89a (protocol 150), solo to the Uplink and LAN co-op

Build: the RC Linux player `~/Developer/Metr0niks-build-linux/unity/Builds/Hardlight-Linux64` (commit `c6223e89a`; its provenance file says `dirty: true`, expected from the pack links and baked kits, worth a glance before upload). Not rebuilt or touched.
Dev build for the skips: `build.sh --dev --only linux` in a separate worktree `~/Developer/Metr0niks-rc-dev` at the same commit (Neon kit copied in; it lacks the droid kit, so its droids are orbs: dev-only).
Harness: Xephyr :77 and :78 at 1280x720, `-force-vulkan`, fresh `-hlsavedir` per run, XTest input, autorepeat off, audio left alone. Input was a screen-reading aim bot plus scripted moves, not a human.
Captures: `art/hardlight/playtest/2026-12-07-release-candidate/NN-*.jpg` (numbers below).

## Verdict
**GO for upload.** No crash, no softlock, no exception or error line in any of the five player logs (2 solo, host, guest, dev with `check watch on`: no FAIL). Co-op over LAN works end to end. The Uplink raid, the Juggernaut V5 and the quiet Uplink ending work.
**Not verified: the credits roll.** I could not reach it honestly (see "Solo, honest scope"), and a dev build cannot reach it by design. If kr0 wants the credits proven before upload, one hand-played op 1 on the RC is the only way.

## Solo, honest scope
- **Real play on the RC (3 tries):** NEW CAMPAIGN, intro, garage (Spooky J frame, DZ33 powers), city map with Dao, First Light. The training (walk, jump, dash, shoot drones, land the heavy, splice the box, Tab, Trace) all worked and read well. Then:
  - Try 1: died at 8:17 in the camera phase (drones from off screen, 02). Op lost, back to step 1.
  - Try 2: 1 camera broken, then armour 100 to 5 in about 25 s near a camera, died at 2:27 (03).
  - Try 3 (a moving, dashing, heat-disciplined bot): training cost only 5 armour, 1 of 4 cameras in 5:30, then stuck shooting walls with no line of sight. Stopped there.
- **Dev build (skips, exactly):** loaded the RC campaign by save code, `god on`, `check watch on`, `libcams break 0..3` (the cameras), then the three zone waves were fought by the bot in god mode to LIBERATED +30, ENTER extract (15). `op next` to the ? stop: CHAPEL, took Still Water (16). CONTINUE: UPLINK RAID. In the Uplink: `relays splice all`, `wave 5`; the Juggernaut V5 dropped and the bot killed it with the minigun in about 2 min (god on); EXTRACT, `tp 660 262`, HOLD E, EXTRACTING 3..1 (14), receipt "Dev mission: not banked" (25). No credits: a dev campaign banks nothing and never advances the op, so `CreditsScreen.TakeDue` never fires. Skipped by dev: cameras, damage in the waves and boss fight, the relays, the walk to the terminal.

## What changed in this build, checked
| Item | Result |
| --- | --- |
| Netsight map on M, vision on Tab | Works. Map legend, power costs, WASD/wheel hints readable (17). Tab, R Trace fine. |
| HUD objectives box under Alert Level | Works; done rows fold to "2 DONE"/"3 DONE", EXTRACTING counts in the box. Overlaps below (U2, U3). |
| Field repair droids | REPAIR markers and "FIELD REPAIR +40%" pads show; guest saw a REPAIR 1.6 hold ring (21). Tap-E send and State theft not seen. |
| Shift run after dash | Dash fine; the held run was not isolated. Not checked. |
| Bold default, Y cycles looks | Bold is the drop default; Y cycles 12 looks with a banner. Works. |
| Quiet Uplink ending | Works: HOLD E, countdown in the box, receipt. Prompt off the terminal (U5). |
| Juggernaut V5 | Drops at stage 5, killable by minigun; close up it fills the screen (11, 12). |
| ? stop cards | Chapel shows three vows, picking one then CONTINUE works (16). |
| Bell-E coming soon, hazards on 3 hits, Uplink zone 70 m | Not checked (Longshot showed COMING SOON in the frame list). |

## Co-op (two RC copies, HOST ON LAN / JOIN LAN 127.0.0.1)
- Lobby: room code 192.168.86.166:7777 with fallbacks, guest joined at 67 ms. CO-OP is locked on a new campaign ("Finish First Light's training to unlock CO-OP"): the guest got in by loading the host's save code on the title (PASTE, LOAD) — a first-time friend must play the training solo or use a code.
- Shared city map with both pointers, DEPLOY vote 0/2 to 2/2, both dropped together (18, 19). HUD shows HOST · DELAY 133 MS and the guest's ping.
- Same world: positions, enemies and the raid clock matched on both screens (00:33.18 on both at the pause).
- Pause: guest Esc paused both, host saw "PAUSED BY GUEST"; host RESUME gave the guest a "RESUMING 1" countdown (20).
- Holds for the guest: the guest cracked a vault with a held E (+10 scrap) (21). Overheat said "Overheated: guns locked".
- Leave: guest ABANDON MISSION, the guest got its receipt and op loss; the host played on alone, no hang, log `HLNET note PilotLeft Guest` (23).
- About 2 min 40 s of raid together. Pods inbound for both; a guest pod pickup and a droid send were not isolated.

## Findings, ranked (no blockers)
**Combat and difficulty**
1. **Medium, First Light's camera phase kills a new player fast.** Two deaths, one losing 95 armour in about 25 s while the threat was off screen or behind the alert box (02, 03, 07). Moving and dashing cut damage to almost nothing (try 3), which matches kr0's "a moving player avoids everything", but a first-timer who stands to shoot a camera dies, and dying sends the whole op back to step 1. Fix to weigh: fewer patrol drones per camera on op 1, or a louder off-screen tell (edge arrows pulse, a hit-direction flash). `Sim/HlTune` camera patrol counts; HUD edge markers in `Runtime/Ui`.
2. **Medium, cameras behind walls.** The camera markers point at targets with no line of sight from the street; a player shoots walls (try 3). A Trace or Netsight cue that a camera is reachable from a roof, or markers that sit on the lens, would help.

**UI and UX**
- U1 **Low-medium, garage order trap** (04, 05): opening POWERS before EQUIP lets you fit both powers but shows no TO METR0NIKS and no hint; then EQUIP clears the fitted powers silently and the exit says "Open POWERS and equip your Netsight powers first." Fix: keep powers through the frame equip, or hint "Equip a frame first" on the powers tab. Garage screen, `Runtime/Ui`.
- U2 **Low, enemies and pods hide under the HUD boxes**: a drone under the alert box (07), a pod ring under the armour bars (08), the zone marker drawn over the objectives box (09). Clamp world markers out of HUD rects.
- U3 **Low, "STAMP PENDING" is dark red on red**, unreadable at play size (22).
- U4 **Low, co-op map names both pilots GUEST**: header "P1 GUEST · P2 GUEST" and the host's pointer label read GUEST on both screens (24); the lobby said Pilot 1.
- U5 **Low, known: HOLD E floats left of the Uplink terminal** (13), and the Juggernaut's fists fill the view at close range (11, 12). Both seen on 2026-12-06 too.
- U6 **Low, abandon reads "MECH DESTROYED"** on the receipt (06), solo and co-op guest. "MISSION ABANDONED" would match what happened.
- U7 **Check, the Uplink insertion dark slab**: the lower third of the screen is a flat dark plane at the drop (10), as Q7 on 2026-12-07.
- U8 **Check, training camera**: after the training walker dies the camera sits high and top-down until T is pressed; fine if meant, odd if not.

## Best and worst moment
- Best: the co-op drop. Both mechs land side by side, the pause names who paused, and the resume counts down on the other screen.
- Worst: First Light try 2, armour gone in seconds to something I could not see, and the op back to step 1.

## Resume code
Fresh RC campaign at op 1 step 1 (clean, not dev): `HL1-FAEBAAAAAF3d4ScAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQUACxEEAAABBAABCgABEAABAQQAAQEBAQACAAABAQAAAQAAAAAAZAAAAGQAAAAtjcAYk9zEBwEAAAAAAAAAAgACAAEAAAAAAAAAAAAAAAAAAAAAAAAA_wMAAAAAAAAAAAAAAAAAAAAAAAAAAC_0x4M`

## Not checked
The credits roll and the UNDERCITY TAKEN card; Bell-E in the garage; hazards blowing on 3 hits; the held Shift run's heat cost; tap-E droid send and drone theft; guest pod pickup; online co-op by room code (only LAN was played); rejoin after a drop.
