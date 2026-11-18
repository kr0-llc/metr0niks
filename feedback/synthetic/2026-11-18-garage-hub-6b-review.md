# Review: garage hub slice 6b (fdc6184e, b6119a85), 2026-11-18

Verdict: CONCERNS (no rule mismatch; one repo-hygiene blocker; gaps in tests). Unity not run; canon art not compared pixel by pixel.

Clean: no diff under Sim/Gen/Net/HlHud/Core; no disk-save change (PersistCampaign untouched in the diff, resume code unchanged); IMGUI placeholders gone (OpGui keeps only the stand-in banner, HlGame.Ops.cs:241); locked Select returns false with no message (CityMapScreen.cs:231); Esc on the map goes to the garage (HlGame.cs:319); co-op garage hides the counter and status (GarageScreen RefreshCounter); Phase setter null-guards screens built later (HlGame.Ops.cs:235).

## Items
1. BLOCKER hygiene: unity/mono_crash.mem.3933556.1.blob (10 MB crash dump) is committed in fdc6184e and not ignored. git rm it, add `unity/mono_crash.*` to .gitignore. It stays in history unless rewritten; ask kr0.
2. Unlocked-stay-unlocked (GDD-D127) is shown via p.IsUnlocked (CityMapScreen.cs:62), which is right, but the test (CityMapViewTests:31-41) compares against Ops.Unlockable(id, Done), so it only proves the monotone case. Add a case with the Unlocked bit set while Requires is no longer met (or a Done set that skips a step) to pin D127.
3. Tilted hit areas are the bounding boxes of the rhombi (CityMapScreen.cs:416-419). Neighbouring districts (1/3, 4/6) overlap, so a click in the overlap goes to the later id. Hit-test the polygon, or shrink to the inner box. Locked districts also keep a raycast Button (harmless, but it blocks clicks to a district under it).
4. Untested: co-op garage hides the counter (no coop test); Esc from map and rest stop; null/destroy on phase change (Phase setter before Start; Show(false) while Campaign null); PressStart/PressLeave calling HlGame (PickOp, LeaveCurrentOp) end to end; Safehouse Quit and Continue. Tests are mostly state and layout, not tautologies; the layout tests check only the 1920x1080 and 1280x720 rects, not 16:10.
5. Esc on Phase.RestStop does nothing (HlGame.cs:316-320). Probably intended (checkpoint, Quit here exists); say so in the plan or add a hint line. The Safehouse screen has no key legend.
6. Refresh runs twice on a phase change (Phase setter Show, then HlGame.cs:170-171); each Rebuild regenerates all quads. Cheap now; drop one call.
7. SafehouseScreen.Refresh indexes op.Route[p.Step + 1] (line 82); safe only if no route ends on a rest stop. Core guarantees that today; add a guard.
8. Map data (Rects, Dark, Gives text) is duplicated from the mockup in the view; Gives text is copy that is not in a lore or content file. Fine for now; flag for lore-writer.
9. Visual canon match and fun (map readability, beacon blink at 4 Hz for the State) need the verifier's screenshots and a game-feel pass; not judged here.
