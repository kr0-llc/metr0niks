# Review: Ops Orbit city map, slice A (2026-11-30)

Reviewer, one round (kr0 2026-11-23). Branch `claude/zen-hopper-8e3463`, `origin/main...HEAD` (e120de794..2a7ee61a2). I checked it against the BOARD plan "Ops Orbit city map (2026-11-30): plan", GDD-D230, D232, TDD-D56, the old `CityMapScreen` (`origin/main`) and the captures in `art/hardlight/playtest/2026-11-30-ops-orbit-a/`. I did not run Unity; tests are as the hand-off reports them (simtest 16/16; utest `--changed` 1059/1059, run before the juicer's `StartOp` rename and ping tweak; recompile clean).

There is no change under `Sim/`, `Net/`, `Core/Rules` or `Core/Det`. `CityMapState` is engine-free: no floats, no clock, no Unity types. Determinism is clean.

## Must fix (back to the implementer, this round)

1. **Map keys fire under overlays.** `CityMapScreen.Update`, Enter and 1-6. The new Enter handler has no guard, so Enter or Space also acts on the map whenever something else is using the key:
   - **Transmission** (`Transmission.cs:127` advances on Enter). Dao's first greeting on the map (GDD-D222) is advanced with Enter, and the same press runs DIVE IN. Any transmission during the opening has the same problem: with the garage selected, Enter runs GO TO GARAGE and leaves the map.
   - **Credits** (`CreditsScreen.cs:196` skips on Enter, GDD-D223). Enter dives into the selected district, and the next Enter presses can SWEEP-deploy.
   - **Settings and the feedback form** (`SettingsScreen.Description` InputField). Typing Enter or a digit picks a district, dives or deploys.

   Fix: return early when `game.SettingsOpen`, `CreditsScreen.Up(game)`, `game.Transmission.Busy` (or its EscFrame), or an InputField is focused, which is the same gate `HlGame.MenuInput` uses for Esc. Also drop Enter when the EventSystem's selected object is an active button other than `Default`. Today a focused ORBIT or BACK TO GARAGE plus Enter either deploys or leaves, depending on whether the EventSystem or this Update runs first. Add tier-2 tests: Enter with a busy transmission, with credits up, and with Settings open leaves `Phase` and `Map.Phase` unchanged.

## Should fix (this round if cheap, else the next slice's plan)

2. **An op in progress that the map cannot dive into can never be left.** LEAVE OP now exists only in the district header (`FillDistrict`). `CanDive` is false for an in-progress op that `Viewless` marks (the release gate), so its pilot is stuck: one op at a time, with no button to leave it. This is latent today, because the shipped default builds every view. The test `ReleaseGate_AResumeIntoOp2_..._AndCanStillLeave` calls `map.PressLeave()` directly, so it passes while the button is unreachable. Fix: show LEAVE OP on the orbit card when the selected district is the op in progress, or let `CanDive` allow `InThisOp`. Then make the test check that the button is `activeInHierarchy` before it clicks.
3. **Resuming loses its cue in orbit.** The old card said `IN PROGRESS · STEP n OF m` (`SubLine`) and `RESUME · STEP n`. The new orbit card says `NEXT · ... · CURRENT · STATE UPLINK`, the same words as for a fresh op, and `SubLine` is now only used by a test. Put `SubLine`'s second line, or `IN PROGRESS · STEP n OF m`, on the orbit card's `Sub` when `InThisOp`.
4. **The Uplink step card says "Clear the waves"** (`JobLine`, then `SplashWords.Job`, then `TipText.BriefingFor`), against GDD-D228. Its own hologram caption says "SPLICE THE RELAYS · HACK IT · BEAT WHAT COMES", so the card now contradicts itself. The wording is in `FirstRaidTip.cs` and `SplashWords` (the Liberation thread's claim), so it goes to that owner or a quick fix, not this implementer. kr0 decides whether the card shows a local Uplink line until then. Also, `JobLine` maps every `OpBoss` other than the Warden to the Juggernaut, so op 3 and op 4 would say "drop the Juggernaut" over "AT THE UPLINK: a bigger sniper team". This is latent while those ops are locked.
5. **"NETSIGHT" is the map's title.** The top bar reads `NETSIGHT · METR0NIKS · ONE CITY, ONE PLANET`, but the GDD glossary (City map row, Retired column) lists "Netsight (that is the in-mission map)" as a name the city map must not use. GDD-D230 (1) asks for the Netsight look, not the name. Retitle the bar (CITY MAP, or kr0's word) or ask kr0.
6. **The hint overlaps the orbit card.** The hint at y -500 sits on the card's bottom edge (the card spans y -514 to -226), as `1-orbit.jpg` shows. `TheCards_FitThe1920x1080Reference` does not cover the hint. Move one of them and add the hint to the overlap test.
7. **The tests ran before the last edit.** The utest run predates the `Start(int)` to `StartOp` rename and the ping-size tweak. I checked the rename: `Start` was private and its three call sites were all renamed. Nothing else calls it: no test, PlayMode test (`MenuInputPlayTests` and `LoopPlayTests` only assert `Phase.CityMap`) or `DevConsole`. The verifier's run will cover it; no extra run is needed.

## Minor (fold into the next slice's plan)

- **Claim.** `HlGame.CameraFor` (one line, out of the "map keys only" claim) is correct and needed: without it the game camera renders under the map, a full URP pass wasted on web. Line 403 turns the camera back on for a raid. Add `CameraFor` to the claim row on BOARD. The Liberation thread's claim says "`CityMapScreen.cs` route-card line only", but the route card no longer exists. Tell that thread.
- **Things the old screen did that are gone:**
  - The district rule line ("Deck spans everywhere...", `RuleText`) is no longer shown.
  - SAVE CODE copy is reachable only after a dive. Neither is in GDD-D230 (6) and (7), but both were player information before.
  - The opening's pulsing KREW'S GARAGE node (GDD-D181) is now only the generic Krew breath. Check that it still draws the eye during the opening.
  - Bank, Crackdown plate, the Longshot COMING SOON line, the Sweep note and the release-gate note are all kept.
- **Core/view split.** "Coming soon" has two definitions: `CityMapScreen.NodeSoon` and `CityMapState.ComingSoon`/`Unplayable`. The district reset in `Refresh()` is also a rule that lives in the view. Move both into `CityMapState` before slice D, so the host and guest apply the same rule.
- **Co-op readiness for D:**
  - TDD-D56 says `Apply(slot, intent)` and a per-slot "where" byte. The code has `Apply(intent, arg)` with no slot, plus an `InGarage` mask and the extra intents Deploy, Cancel and Left. Align one or the other.
  - `Decode` accepts Phase District or Deploying with District = Garage; reject that.
  - The rows are read against the local `OpProgress`. Under D232 (3) a guest needs the host's step for DEPLOY, with their own marks as a note.
  - Co-op today does not reach the map: the co-op garage goes BACK TO LOBBY and the co-op report goes to the co-op garage. If `InCoop` does reach it (dev console), behaviour is as before: the Dao feed is hidden and `PickOp` goes to DropIn without the splash.
- **Web performance:**
  - `CityMapFx.Markers` calls `CityMapScreen.NodeSoon` five times a frame, and each call allocates a `CityMapState` and a delegate (`Words(p)`). Cache it per Refresh.
  - The planet is about 47k vertices with UInt32 indices (fine on WebGL2). It draws as 1 mesh plus 10 marker primitives plus the backdrop, about 12 draw calls, against the plan's "at most 3". The SRP batcher does not reduce the count. Measure on web at render scale 0.5. Also check whether the ink renderer features run on the map camera, which uses the default renderer.
- **Fun risks (for game-feel):**
  - On a fresh op, viewing the Uplink card shows a big START, which reads as "start the Uplink". Consider `START · STEP 1` when the viewed step is not the deploy step.
  - Esc during the rush commits the deploy. That follows GDD-D230 (8), but players expect Esc to cancel.
  - The step card has about 250 px of empty space between the hologram and DEPLOY.
- **Captures.** The Editor's FPS overlay covers the step card's job and waits text in `4-step-card-*.jpg`. Retake them without it before game-feel uses them as evidence.
- **Docs.** `design/gdd.md` Interface "City map" (l. 581) and The campaign "The city map" (l. 659) still describe the flat planet, the card per district and a route card with Start/Resume. That text is now false: GDD-D230 (1) to (5) are accepted, so this is a gdd-keeper fold. `hardlight.md` and `hardlight-tdd.md` s6 and s10 are updated.

## Open questions for kr0 (BOARD)

- Uplink job line (item 4): fix it in `FirstRaidTip`/`SplashWords` now as a quick fix, or wait for the Liberation thread?
- The "NETSIGHT" title on the city map (item 5): retire it or keep it?
