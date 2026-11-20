# Garage finish: review (round 1)

Reviewer, 2026-11-20. Change: `git diff origin/main...HEAD` on `claude/project-thread-j9w4xb` (5 commits, bebb68b to b0b64ab), read cold against BOARD.md "Garage finish: plan" with the implementer and juicer notes, GDD "## Garage", and `design/prototypes/hardlight.md` Garage bullet. Binary art was not opened.

**Scope check.** Nothing under `Sim/`, `Core/` or `Net/` changed (`git diff --name-only` has no hit), so there is no rule, hash, golden, save or netcode change and no determinism risk. The Longshot cannot become selectable: `GarageFrames.Available` is a hard-coded `false` row, `FrameDeny` is an `IPointerClickHandler` and not a `Selectable`, `Click` writes nothing, and a test pins `CampaignCode` byte-identical. The co-op garage still works: `DropLabel` short-circuits to BACK TO LOBBY, COLLECTION is hidden, the no-op card skips co-op, and the intro fires only on Title to Garage.

**Compile pass, no Unity here.** I checked every new call against the codebase by name and signature and found no error. The checked calls: `HlUi.Img/Label/Button/Canvas`, `UiSfx.Play/Pick`, `UiCues.CountTick`, `UiMotion.Pop/CountPopFrom/CountPop`, `Krew.Portrait`, `SlotIcons.For`, `CollectionScreen.Open`, `Campaign.AtRestStop/Progress/Owned/RepairPrice/RepairAll`, `OwnedPart.Wear/Mk`, `PartDef.Rarity/IsWeapon`, `GarageStage.FrontPose/FrontPos/FrontLook/FrontFov`, `HlRunner.Instance.Cam`, `HlGame.DevConsoleOpen/SettingsOpen/NextRaidPreview/DropIn/EffectsVolume/Title`, `TitleBackdrop.Image`, `GarageMech.OnShown/SlotPoint/Mech`, `GarageKit` helpers and their optional params, `InkVolumeFactory.Blob`, `SignAtlas.ZhFonts`, `Brand.Kr0Caps/WordmarkCaps/Pink`, and the `HlSynth` helpers.

- The `Hardlight.Runtime` asmdef already references `Unity.InputSystem` and `UnityEngine.UI`. GarageScreen has no earlier `Update`.
- Adding `using Hardlight.Runtime.Feel` to GarageScreen adds no ambiguous type name. I intersected the top-level Feel types with Sim, Core, Ui and Garage.
- `GarageSound` has 6 values against `clips[8]`.
- The `Hardlight.Feel.Tests` asmdef lacks `UnityEngine.UI`, but seven Feel test files already reference GarageScreen or Ui types the same way.

The device compile is still the real gate. The items below are what I expect to break or read badly.

## Must-fix

1. **The scrap count-down plays a tick on almost every frame of a buy.** `Runtime/Feel/GarageFx.cs:325-329`.
   - `UiSfx.Play(UiCues.CountTick(progress))` fires each time the shown value changes. Over 0.45 s that is about one tick per frame, about 27 for a 110-scrap buy.
   - `UiSfx.Play(in Cue)` ignores `Cue.Gap` (0.11 s). `UiFeel` enforces the gap by hand (`UiFeel.cs:407-408`: `Time.unscaledTime - lastCount >= c.Gap`).
   - The flood also runs through the menus' only 4 voices, so it steals the button click and any UI cue in that window. The buy is the slice's main moment.
   - Fix: keep a `lastTick` and play only when the gap has passed, as UiFeel does.

2. **A scroll arrow can take the keyboard focus, then hide itself while focused.** `Runtime/Ui/GarageScreen.cs:141-145` and `:378-382` (`ShowArrows`).
   - `scrollLeft` and `scrollRight` are `HlUi.Button`s, so they are `Selectable`s on automatic navigation. Arrow keys can land on them.
   - Pressing a focused `>` to the end of the list runs `SetActive(false)` on the selected object. The EventSystem then holds an inactive selection, and the arrow keys stop moving.
   - This breaks the plan's fun gate: "the whole flow works on the keyboard alone." Scroll-to-focus (`ScrollTo`) already covers the keyboard.
   - Fix: give both arrows `navigation = Navigation.Mode.None`. Or, if one is selected when it hides, move the selection to the nearest card.

3. **The 15 new part cards have no `.meta` files.** `Resources/HlItemCards/{buster,composite,cryo,fusion,jets,magnet,minigun,mk1,mk3,pile,shotgun,slag,strider,treads,uplink}.jpg`.
   - The older cards (`mk2`, `mortar`, `nanite`, `plasma`, `rail`, `vent`, `winch`) each have one checked in.
   - Every machine that opens the project will mint its own GUIDs, which means churn and unstable references.
   - Fix: commit the metas the verifier's `unity recompile` generates. Use the same import settings as `rail.jpg.meta`.

4. **ASSET-043 art still in review ships in the build.** CLAUDE.md "Art"; plan (d): "nothing becomes canon without kr0".
   - `art/CANON.md` lists ASSET-043 as `review`, yet the 15 drafts sit in `Resources/HlItemCards/`. `GarageScreen.CardArt` loads them by id, so every player sees unmarked drafts as the cards.
   - Either kr0 says on the Review Desk that review art may ride in the build as a placeholder, or the files wait outside `Resources/` until marked, with the hatch as the fallback.
   - This is kr0's call, and it is open until asked.

## Should-fix

5. **The FRAME strip covers Dz33 at 16:10 and part of her rig at 16:9.** `Runtime/Ui/GarageFrames.cs:28` (x -920 to -720) against `GarageStage.Dz33At` (-8.4, 0, 4.6).
   - Projected from `FrontPos/FrontLook/FrontFov 46`, Dz33 lands at about x -680 px at 16:9, so the left of her screen frame (4.6 m wide) is under the strip.
   - At 16:10 (CanvasScaler Expand, so the view is horizontally narrower) she lands at about -755 px, square behind the strip.
   - PARTS is the default tab, so a named crew member is hidden on entry.
   - At 16:10, Dao (about +608 px, lower body around y -200 to 0) also sits under DROP IN (x 605 to 935, y -235 to -125).
   - Fix: move Dz33's rig toward the mech, or move or narrow the strip. Then confirm with the playtester's 3-aspect capture pass, which is already planned.

6. **The Longshot tease hides much of the art kr0 asked to see.** `GarageFrames.cs:111` and `:123-128`. kr0: "show the frame art in the selector".
   - The art is about 102 x 160 px. On top of it sit:
     - a 0.55 multiply, which darkens rather than desaturates, so it is not "grey";
     - full hatch lines at alpha 170;
     - a 172 x 80 stamp across the art's centre that covers its whole width.
   - The silhouette may not read in the 2 s the fun criteria allow.
   - Fix: put the stamp lower (across the foot or over the name), and grey the art with a desaturate. A grey-tinted copy of the texture, or a lighter veil, both work.
   - Nit: the stamp is pink. The plan says an ink stamp, and pink reads as "yours" or "act" everywhere else.

7. **Slice (b) is missing from the spec and the TDD.** `design/prototypes/hardlight.md` Garage bullet and `hardlight-tdd.md` section 10.
   - The bay paragraph still says only "Crew figures work in place or walk short lines (`GarageCrew`)."
   - Nothing describes the animated bay, the named crew at their stations, the 1.2 s push-in and title dissolve, the map fade, the ambient bed, the `GarageSound` voices, or the new wall tags.
   - Section 10 lists no `GarageFxTests` or `Hardlight.Feel.Tests` entry.
   - The plan put lines 128 and 129 on the implementer. The juicer owns that text, and nobody wrote it.

8. **Plan (d)'s test is missing.** "Every `Parts.All` id resolves to art or to the hatch, and a known-missing list must only shrink."
   - All 22 part ids now have a file, so the test can be the strict form: every id has art.

9. **The spare trolley runs into the gantry leg, and the hook may reach the mech.** `Runtime/Garage/GarageStage.cs:123-130`.
   - The trolley is 2.0 m wide and stops at B x 8.2, so its edge reaches x 9.2. The leg is at x ±9.4, 1.5 m wide, so its face is at 8.65. At y 11.4 to 12.6 the trolley body overlaps the leg top by 0.55 m.
   - The hook hangs to about y 6.9 at x 3.6 to 8.2 and z 1.5, inside the 8 m reach that QA B9 used to move the crew away from the swaying rail rifle.
   - Fix: end the run at about x 7.5, or shorten the hook. Then check a capture through a full turntable sway.

10. **The glint light stays enabled at intensity 0, forever, in DontDestroyOnLoad.** `GarageFx.cs:212-218`.
    - It follows the game into every raid. The raid's light budget is tight (`hardlight.md`, at most 12 spill lights).
    - Fix: turn `glint.enabled` off when `glintT` ends, and on in `PlaceGlint`.

11. **The title dissolve shows the poster, not the frame the player last saw.** `GarageFx.cs:253`.
    - `ShowGarage` runs `title.Show(false)`, then `Backdrop.End()`, which releases the loop's RenderTexture and sets `Image.texture` to the poster. GarageFx reads the texture later the same frame.
    - With the Loop backdrop, the screen jumps from the video frame to the poster, then dissolves.
    - Fix: have the title hand GarageFx its last frame (`Graphics.CopyTexture` before `End`), or accept the poster and say so in the spec.

12. **Q, E and 1 to 3 play two sounds.** `GarageScreen.cs:419`.
    - It plays `Sfx.UiClick`, then `OpenTab` runs `OnTab`, and `UiFeel.OnTab` plays `UiCues.Tab(t)` as well.
    - Fix: drop the extra `UiSfx.Play`.

## Nits

13. **The weld crackle's loop clicks.** `HlSynth.Garage(WeldCrackle)` (`HlSynth.cs`, the `GarageSound.WeldCrackle` case) is a 0.8 s one-shot used as the weld loop (`GarageFx.cs:397`). It is not made seamless (the beds use `MakeLoop`), so it clicks every 0.8 s while the arc burns.
14. **The success line can run past its box.** `GarageScreen.cs:163-164`: the line is 280 wide with Overflow. "BOUGHT · Ablative slag-plating" (30 characters at 22 px) is about 330 px, which spills about 25 px each side toward the REPAIR button (x 750 on, y -134 to -100). The test only checks `Length <= 32`. Fix: measure with `cachedTextGeneratorForLayout`, as the card-fit test does.
15. **The tab labels may hit the tab's edge.** `GarageScreen.cs:89-91`: "NEXT RAID · DAO" and "PARTS · SPOOKY J" at 28 px in a 212 px Overflow box, offset +32, run close to the tab's right edge. Check in the capture.
16. **The no-op card's header still says CONTRACT.** `GarageScreen.cs:578`: with no op picked, `NoteHead` says CONTRACT over "Pick an op at Dao's counter". Hide it, or say NEXT.
17. **The FRAME strip pops in while the shelf slides.** `UiFeel.OnTab` slides `garage.Panel` on PARTS; the strip, a sibling, just appears.
18. **The push-in is a fixed offset.** Its start is 9 m back and 2.4 m up from FrontPose. The plan says "from the title's framing". That is fine as a feel choice, but say so in the spec.
19. **Captures can catch the push.** A capture taken in the first 1.2 s after Title to Garage gets a pushed-back camera. The capture scripts should wait `GarageMotion.IntroTime`, or set reduced effects.
20. **The overlap test misses two pieces.** `Garage_TopPieces_NoOverlap...` leaves out `codeText` (y 403 to 433) and `DevChip`. Both are clear today: COLLECTION starts at x 670, `codeText` ends at 650.
21. **"WORN 100%" is tight.** At 22 px in a 112 px wrap box, it could wrap to two lines. The existing card-fit test will catch it in Unity if it does.

## Plan conformance

- (a) Frame tease: built as planned. Items 5 and 6 are the gaps.
- (c) UI polish:
  - Built: the card layout, rarity, Mk, WORN, the NEW chip, slot icons, the portraits, the keys, in-place refresh, the BOUGHT and FITTED lines, COLLECTION, the moved tip, `Initials` dropped, and the B1/B2 DROP IN fix.
  - "Repair lists the worn parts" is partial, as the note says. I accept that.
  - Enter on a focused card picks it and does not act. The plan says "Enter acts", so log it for the playtester.
- (b) Animated bay: built as listed, with 0 GC per frame (List `foreach`, EmitParams structs, one MaterialPropertyBlock, `new[]` only on a reduced toggle). Reduced effects zero every motion. Items 1, 7, 9, 10, 11 and 13 apply.
- (d) Card art: landed early. Items 3, 4 and 8 apply.
- **Scope creep:** none. Moving the REFIT BAY board (QA U14) and the B1/B2 DROP IN fix are view-only and in the audit.

## Open questions for kr0

- May ASSET-043 drafts ride in the build while in review (item 4)?
