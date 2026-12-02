# Review: minimap radar "Krew Ears" (GDD-D253), 2026-12-02

Reviewer, one round (kr0 2026-11-23). Diff `origin/main...HEAD` on `claude/distracted-lamarr-fe877f` (7 commits, views only). Read against the BOARD plan "Minimap radar Krew Ears: plan (2026-12-02)" and its implementer note, the GDD-D253 row, `design/plans/2026-12-02-minimap-radar.md` (option B), and `EnemyCover`, `HlHud`, `TipCard`, `PodWatch` and the sim event emitters. Unity was not run: the sim tier passed (18) and so did `npm test`. I read the Unity-tier tests for things that would fail.

**Verdict: pass with fixes.** No `Sim/`, `Net/`, save or protocol change. `RadarRules.Sees` is `EnemyCover.Hidden` ray for ray: same EndPad 0.5, side share 0.85, side min radius 1, the bad-eye guard and the reach. Every noise event keys on the right id: `EnemyShot`, `EnemySpawn`, `EnemyLanded`, `WalkerStompTell`, `Shockwave` and `WardenStomp` carry the enemy id in A, and `SiteAlert` carries `Garrison.Id`, which matches `Enemy.Site`. Camera-up maths is right (`Mech.Aim` and the camera yaw share 0 = +z, pi/2 = +x; the map turns counter-clockwise by yaw; the top-down pitch is at most 82 deg, so there is no Euler gimbal). The only allocations are per mission (outline, `camSeen` growth) and the relay number text when the relay count changes. `Enemies` and `Mechs` are `List<T>`, so `foreach` does not allocate. The clock is sim ticks (`r.Tick / Hz`), so a pause freezes it. All numbers match the plan: Period 2.4, Range 60, NoiseWindow 3, ChevronLife 2, MaxBlips 48, RedFrom 5, Size 285, Margin 30.

## Must-fix (back to the implementer, once)

1. **The tip card's lowest place now covers the TAB cap, and with free aim the bars or the radar.** Where: `Runtime/HlHud.cs:1538` (`floorY`) and `Ui/TipCard.Place` (x = `cross.x`).
   - The card is 900 x 96 and centred on the crosshair's x. At its floor (`TipLow`: inside a Liberation zone, so all of First Light) it spans y 120..216.
   - With the crosshair centred, that is x 510..1410. The TAB cap is at x 464..528, y 146..176 (`VitalsX + CapX`, `RowBw`), so the card overlaps it by 18 px.
   - In Top-down, kr0's view, the crosshair follows the cursor. Aiming low-left lays the card over the bars, and aiming low-right lays it over the radar (x >= 1605, y 30..315).
   - Before this slice the bottom band held only the pod chip (y <= 58), so this overlap is new.
   - Fix: when the card's foot is under `VitalsRect.yMax` or `MinimapRadar.RectIn.yMax`, clamp the card's centre x so it clears `VitalsRect` and `RectIn` (plus a gap). At 1920 the centre must stay within about 988..1147 canvas px; the slack is wider at 21:9. Another option is to pass those rects into `TipCard.Place`.
   - Test (`HardlightTipCardTests`): at the low place, with the crosshair at the centre, far left and far right, the card's rect never overlaps `VitalsRect`, `CastRect` or `RectIn` at 16:9, 16:10 and 21:9.

2. **A Heard ring is timed by where the enemy is now, not by the spot heard.** Where: `Runtime/Ui/MinimapRadar.cs:206-213`.
   - `Swept` takes the enemy's live distance, but the ring is painted at the noise spot. The hollow ring therefore pops in when the pulse is somewhere else: a walker or drone can move up to about 18 m in the 3 s window.
   - The moment the ring appears also tells you the hidden enemy's current distance. That is a small reveal leak against Cover hides, and it breaks "paints what it crosses".
   - Fix: test the sweep twice, which is cheap and needs no extra raycast:
     - with the live distance, and paint only if `Judge` gives Seen or Traced;
     - with the distance of `noise.Heard(...)`'s spot, and paint only if `Judge` gives Heard.
   - Rules test: a hidden enemy heard at 50 m that now stands at 10 m paints when the pulse crosses 50 m, not 10 m. Put the "which distance" choice in `RadarRules` (for example `RadarRules.SweepDist(mark, ...)`) so the sim tier can test it.

3. **The GDD now contradicts the build. This goes to gdd-keeper, not the implementer.** `design/gdd.md:588` (Mission HUD) still says the bars are "top left" and "In solo the bottom of the screen holds nothing but tips and pods". It does not mention the radar. D253 is Accepted, so the fold is owed in the same push or right after it. When it is folded, list the noises as built; `EnemySpawn` is in the code but not in the D253 row's list (see minor 3).

## Minor (fold into the next slice's plan)

1. **The cast strip has no width cap.** `HlHud.cs:1458` advances x by each row's `preferredWidth` (up to 258 px) with no total cap. In Bangers 30 pt the current names come to about 920 px, which fits. Five long rows could reach about x 1650 and run under the radar, and `CastRect`/`HudKeepOut` assume 860. Either clamp the total to `CastStripW` (and shrink the word size if it overflows) or assert the real right edge in `Hud_TopLeftColumnAndBottomLeftBlockBound`. That test's `xMin <= VitalsX + CastStripW` check on the Q row has about 100 px of slack with today's words; watch it in utest.
2. **Missing rules tests (sim tier).**
   - `NoiseLog` + `SiteAlert`: only that garrison's living guards, at the site centre.
   - `EnemyLanded`: the enemy's spot at that moment, and a later move does not move it.
   - A Heard blip keeps its spot across a repaint.
   - Liberation zone ring vs rim pip.
   - The camera latch: a camera behind a wall is not drawn; once one mech sees it, it stays.
   - `RadarSettings` default on.
   - The juicer's `HardlightRadarFeelTests` is still owed, as noted.
3. **`EnemySpawn` counts as noise.** The plan has it; the GDD-D253 row lists "a shot, a landing, a stomp, a guard site waking". A spawn is close to a landing, but approach-trickle and response spawns behind cover will ring often. game-feel should judge it on the Undercity capture; if it is noisy, drop it, or make the gdd-keeper fold say "a spawn or landing".
4. **Canvas rebuild cost.** Up to 48 blips, rings and pips change colour, size and position every frame on the combat canvas, which re-batches the whole combat HUD each frame. Add a nested `Canvas` (and `GraphicRaycaster` off) on `MinimapRadar.Root` to isolate it, then check with the perf log.
5. **Outline texture format.** It is `RGBA32` (4 bytes a cell). The plan said R8; `Alpha8` works with the UI default shader and a white tint, which is a quarter of the memory on large districts. The spec text says RGBA, so update it if this changes.
6. **Pulse stroke.** `RadarArt.ThinRing` is a ring at a fixed fraction of a 256 px texture, so its stroke scales with the diameter: close to 0 px at the centre and about 4 px at the rim. `RadarFeel.RingWidth`/`GlowWidth`/`RippleWidth` are unused. This is the juicer's: a sliced ring or a constant-width ring.
7. **SiteAlert stacks blips.** It writes every guard of the site at one spot, so n blips stack on one point and take n of the 48 slots. Collapse them to one ring per spot, or accept it.
8. **Solo gap top left.** In solo the partner card slot (y 30..180) stays empty, and the effects and comms start at 196. Consider moving the column up when `Partner` is null (`EffectChips`/`CommsCard.At` need a solo value; the boss-band clearance holds).
9. **Housekeeping.**
   - `MinimapRadar.cs` is 422 lines; split `RadarSettings` out.
   - The `udt` parameter of `Tick` is unused.
   - `MinimapRadar.Blocked` is a mutable static that only `HlGame`'s raid branch writes. It stays true after an end card until the next raid frame; that is harmless, but reset it in the menu branch too.
10. **Small test notes.** `PodArrowOnTopEdgeSitsBelowThePartnerCard` now passes through the top-left-column rule before the partner rule (the arrow lands at y 560), so it no longer proves the partner keep-out. Pick a point right of `HudTopLeftW` and over the card's span, or drop the test now that the card is inside the column.

## Not issues (checked)

- `LibCameras` calls `initVaults` from the view. This is deterministic (from `Level.Marks`, no RNG), and `LiberationZoneView` and `Comms` already do it.
- The Settings DISPLAY page moves 76 px lower. REPORT A BUG and OPEN LOGS end at y -295, still clear of the tabs and BACK at -345.
- The view tests that should hold:
  - `AtMost48Blips` comes to 48 at t = 3.0 s (the 48 newest paints are all under 2.4 s old).
  - `TheOutline` builds again on a new `District`; each Raid has its own grid.
  - `FirstLight` (SHOOT mask = Heat | Scrap).
  - `RadarSees_AgreesWithEnemyCover`.
  - The `HudKeepOut` points, the PodWatch `HudTopLeftH` test (ArrowRoom 32), and `ShipCheck`'s settings-modal-vs-vitals test (the modal is at x >= 732).

## Open questions for kr0 (if they are left after the fix pass)

- Is a spawn behind cover a "noise" (minor 3)?
- Size 285 vs 176 after the first play on main (the plan's one constant).
