# Review: campaign opening (GDD-D181), round 1, 2026-11-23

Read-only. Nothing compiled or run. Paths are under unity/Assets/. Ranked worst first.

## Findings

1. **Esc during the black second breaks the intro order and leaves the screen black** (Hardlight/Runtime/HlGame.Opening.cs:45-62, HlGame.cs:423).
   While `Black` is up no line is Busy, so MenuInput's Esc runs and `Phase.CityMap -> ShowGarage()`. That calls `OpeningOnGarage`, which queues Spooky J's NoMech *before* IntroTick queues Dz33's Contact, 1 s later.
   Failure: the player sees "No mech?" before "I'm patching you into the map", in the garage, over a black plate, because `EndIntro` is the only thing that clears `Black`.
   Fix: swallow Esc while `introRunning`, or clear Black and mark Intro when the map is left.

2. **Co-op and the StartOp gate** (Core/Campaign/Campaign.cs:387, Hardlight/Runtime/OpFlow.cs:234, :184).
   `OpeningActive` is false in co-op, but `StartOp` has no co-op exception.
   - A pilot with an unfinished opening who joins a room: `JoinRoomOp` calls `StartOp`, which now returns "get a mech..." and is ignored. The pilot plays the room's raid but `OwnStep` is false, so nothing moves for them.
   - The garage in co-op shows DROP IN live and the mech visible.
   Fix (kr0 to choose): block co-op entry until the opening is done, or have `JoinRoomOp` / the lobby treat the opening as skipped. Add a test either way.

3. **Tab skip wipes a player's refit** (Campaign.cs `SkipOpening` -> `EquipFirstFrame`).
   After EQUIP the player can buy and refit. Tab on the city map (CityMapScreen.cs, Update) then calls `EquipFirstFrame`, which resets every `Fitted[i]` to the starter and re-adds the starters.
   Fix: in `SkipOpening`, only equip if `FrameEquipped` is unset.

4. **Enter and Space press the focused button as well as closing a line** (Transmission.cs:116).
   uGUI Submit is not blocked by the Blocker. On the map, closing Contact with Enter also presses GO TO GARAGE (the default button). In the garage the default is a hidden DROP IN.
   Fix: eat the submit this frame, or read Enter in `OnGUI` / use `wasPressed` plus `EventSystem.current.SetSelectedGameObject(null)` while Busy.

5. **Restyle overrides GarageScreen state for every campaign, not only the opening** (HlGame.Opening.cs, `Restyle`).
   It sets `DropButton.interactable = done` (true), forces DROP IN's text, and forces `Rail` active from `g.Current`. Any other reason GarageScreen had to grey DROP IN is lost after each Refresh. `CloseFolds` and `ApplyTab` (GarageScreen.cs:803) show the Rail again before a frame is equipped, with no Restyle.
   Fix: only touch these while `Solo && !done`; leave them alone otherwise.

6. **Beat callbacks can duplicate** (HlGame.Opening.cs `OnShown`).
   NoMech sets `GarageMet` only when it closes. Leaving the garage (Esc, BACK to the title) with the line open and coming back queues it again.
   Fix: set the bit when the line is said, or guard with a "queued" flag.

7. **Dao pays before a frame is equipped** (`OnTab`, NextRaid).
   Nothing requires `FrameEquipped`, so Dao's 30 scrap can be taken first. Probably harmless; confirm it is intended.

8. **DROP IN with no op now opens the map for old saves** (GarageScreen.cs:705, `DropOpensMap`).
   A CONTINUE of an old save with op 1 not yet done used to auto-start First Light through `SoloDrop`. It now goes to the map. That matches D181 but is a change for old saves; say so in the GDD row.

9. **Code v16 refuses every saved v15 code** (CampaignCode.cs:26).
   This is policy (no migration, kr0 2026-11-18). Flag it for kr0 anyway. The file's header comment (lines 13-18) is not updated for v16.

## Checked and fine

- Code and save round trip: `OpeningBytes` is added to `OpBlockBytes`, `Opening.All` is 511 and fits the ushort, Decode rejects stray bits, and Validate and Migrate (`Version < 11` sets All) are consistent.
- A JSON save with no field keeps the initialiser (All).
- FreshSave, ResetBrokenSave, HlNetBoot and the dev console use `CampaignSave.NewCampaign`, which is All, so they are not gated. Dev `op N` never calls `StartOp`.
- The Esc ordering with `EscFrame` works in either Update order.
- Garage listeners are guarded by `Solo`, and `Calibrate` returns once the opening is done.
- CityMapScreen with `Selected == Garage`: FillCards, Rebuild, the digit keys and `PressStart` do not index by `Selected`. FillPanel returns first, so `Ops.Get(0)`, `Objectives[0]`, `NoteFor`, `Rule[]` and `Gives[]` are not reached.
- No determinism risk: nothing under `Sim/` changed.

## Missing tests

- `StartOp` refusal text.
- Esc and Transmission interplay (items 1 and 4).
- Co-op plus an unfinished opening (item 2).
- `DropPressed` / `DropOpensMap`.
- GarageOpening in co-op and after the opening.
- Tab skip after a refit (item 3).
