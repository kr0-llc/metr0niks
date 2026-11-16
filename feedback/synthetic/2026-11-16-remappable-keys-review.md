# Review: remappable keys, slice 1 (2026-11-16)

Verdict: PASS with changes requested (no blocker; two items should land before the Settings row ships).

Checked: defaults vs the old keys in Poll and Read (identical except the intended arrow keys), Set swap, Parse, Save/Load, Key indexer safety (Input System 1.x: index = key-1, throws only for None or above KeyCount=OEM5; Allowed rejects both, and F13 to F24 sit above OEM5 so they are refused), collisions, GDD, tests. No Sim, Gen, Core or HUD file touched; PilotInput bits are unchanged, so no determinism risk.

## Findings (newest first)

1. HlHud.cs:615 (outside this slice) still reads leftShiftKey/spaceKey for the "legs cannot dash" refusal toast. After a rebind, the old keys toast (even when Space now means Ability) and the new Dash/Jet keys never do. Fix in the follow-up that fixes prompts: pass `Hit(Act.Dash)`/`Hit(Act.Jet)` (expose a `KeyMap.Current` read or a HlInput helper) into `KeyRefused`. Same follow-up as the prompt text.
2. design/gdd.md:24 Non-goals still says "no remappable keys ... yet". Code now has them (no UI). Rule/scope wording is kr0's call: ask kr0 to change it when the Settings row lands, or record a GDD decision row now. Controls table (gdd.md ~130) is not contradicted: arrows are now read, matching "WASD or arrows".
3. design/prototypes/hardlight-tdd.md has no line for keys.json (saves section ~174 lists player-<n>.json only). Add a one-line entry: path, JsonUtility wrapper `{map}`, tmp+replace, never throws, bad entries keep defaults. Spec (hardlight.md:61) is already updated.
4. KeyMap.cs:60 Allowed lets through keys that are poor bindings: LeftMeta/RightMeta (OS menu), ContextMenu, CapsLock, NumLock, PrintScreen, ScrollLock, Pause, LeftAlt/RightAlt (Alt-Tab/menu focus), Backspace/Delete. None throw. Fix: refuse Meta, ContextMenu, PrintScreen, Pause, ScrollLock at least; leave the rest or decide with kr0.
5. KeyMap.cs:60 Allowed vs other readers of the keyboard: Ctrl keys are read by DevHost.cs:40 (fly down) and Space by the same (fly up); dev-only, so only a note. In-raid reads of Tab/Enter/Space/R in HlGame.cs:295 and HlRunner.cs:262-263 are menu/title/ended-state only (Poll is gated by HlRunner Paused/Held), so no double fire during play. HlRunner.cs:262 restarts on a fixed R when the raid is not Playing, whatever R is bound to; acceptable, note it in the follow-up.
6. KeyMap.cs:113 Parse uses `Enum.TryParse<Key>` which accepts numeric text ("Jet=5" binds Key 5). Harmless (Allowed + IsDefined still gate it), but a hand-edited file can bind by number. Fix: reject when `kn` starts with a digit or `-`, or leave.
7. Tests missing (HardlightKeyMapTests.cs):
   - Uniqueness invariant: after many random `Set` calls every action has a distinct key (guards the swap code at KeyMap.cs:75).
   - Every Key Allowed() returns true for lies in 1..Key.OEM5 (documents the indexer-safety claim; no device needed).
   - `Set(a, sameKeyAlreadyOnA)` returns true and changes nothing.
   - Partial file: `Parse("Jet=Q;")` gives Jet=Q and Ability=Space (swap through Parse), and a corrupt keys.json (not JSON, and `{"map":null}`) loads defaults.
   - Allowed names for F13..F24 and IMESelected refused (casts: `(Key)111`).
   - Hit/Held/Axis in HlInput are not covered (needs an Input System test device); fine for slice 1, flag for the Settings slice.
8. Behaviour for a player who never rebinds: Poll and Read read the same keys as before, including Right Shift and Numpad Enter extras and the Tab toggle, WASD pan and 1 to 3 in the map. Only change is the intended one: arrows now steer the legs and pan the map. Pass.
9. Known follow-up, brief note: HlHud/PauseScreen/Comms/GarageScreen prompts still name fixed keys.

## Not problems (checked)

- Set swap: `old = IndexOf(k)` after the `keys[i]==k` guard; swap keeps keys unique; refused key changes nothing (tested).
- Parse order: a swapped pair written in either order reads back as written; duplicates keep the first entry; never throws.
- Save: temp then File.Replace/Move in the same folder; never throws. JsonUtility on a private nested [Serializable] class with a public field works.
- `Current` is cached for the session; hand edits to keys.json need a restart (note for the Settings slice: call `Save` after `Set`, no reload needed).
