# Review: Undercity ads takeover, slice 1 (faces, takeover glitch, spill)

Reviewer, 2026-12-06. Branch `claude/gifted-haibt-5c549e`, `git diff origin/main...HEAD` (6 commits: atlas packer, takeover timeline and view, two metas, BOARD note, juicer `KrewTakeoverFeel`). Read against the BOARD plan "Undercity ads takeover, slice 1", GDD Feel "Krew screens" (GDD-D269), LORE-D15 and kr0's 2026-12-05 rulings. One review round (kr0 2026-11-23): must-fix goes back to the implementer (or the named agent) once; minor folds into the next slice. Unity tests not re-run; I read the reported utest results (KrewTakeover 18/18, KrewTakeoverFeel 5/5, HoloAds 16/16, UndercityLandmark 10/10, UndercityAdLogic 7/7, npm test pass). No capture exists yet.

## View-only boundary and determinism

- No file under `Sim/`, `Gen/`, `Net/` or `Core/` changed; no protocol bump and no hashed field. The juicer's Sim/Core diff hash is the empty-diff sha.
- Time is `Raid.Tick x Dt`. Relays, `ActivatedAt`, `Charge`, `Phase` and `Level.Extract` are lockstep state, so every peer computes the same takeover. Exceptions: see M2 (guest Held) and m1 (taken time).
- CPU twin (`KrewTakeover.cs`) and GPU twin (`HlKrew.hlsl`) match line for line: the same integer hash, the same constants and the same branch order. The seed travels in uv6 as `nointerpolation`, so there is no per-pixel seed drift.
- Plan numbers check out: splice 80 m and 1.5 s, front 60 m/s, mosh 0.4 s, quiet window 7 to 10 s (the front is capped at 6.4 + 0.15 jitter + 0.4 mosh = 6.95 s, before 7), lamp 0.6 s, reduced 0.5 s cross-fade, at most 3 face changes per second (tested). The extra view numbers (flash 0.35 to 0.75 s, splice jitter 0.4, splice gap 1.5, hold slots 3 to 6 s, taken spread 0.8) are not in the plan. They are view tuning only.
- Atlas: 24 faces, State and megacorp tiles remapped by `commerce_safe`. Megacorp magenta `#d23cff` is about 46° from `#ff4f9a`. The SIGNAL RESTORED glow is remapped to `#e04428`. Paper boards still use the commerce atlas. The Chinese is traditional. Both r2 faces are flagged `draft: true`.

## Must-fix (newest problem first)

**M1. Screen tear flickers at 14 Hz** (both shaders, `HlScreen.shader` and `HlKrew.hlsl`; implementer)
- The tear's row offsets and the pirate-frame blocks re-roll on `floor(_KrewNow * 14)`. The blocks are `_PirateCol * 1.4` pink, covering up to 28% of the face.
- They flicker for the whole 1.5 s of a splice tear and the 0.4 s mosh, on every screen within 80 m.
- That breaks kr0's "at most 3 flashes a second". `FullRun_ChangesAFaceAtMostThreeTimesInAnyOneSecond` only counts face changes, so it cannot see this.
- Fix:
  - Re-roll the pirate blocks (the luminance change) at 3 Hz at most; the row shift is positional and may stay fast.
  - Or keep the blocks' peak near the face's mean brightness.
  - Add a test that samples the block mask per row over a tear and counts on/off changes, at most 3 in any 1 s.

**M2. Lamp stutter flashes about 9 times a second** (`KrewTakeover.Lamp`, `HlKrew.hlsl KrewLamp`, `HlInkLit.shader KrewLampK`; implementer)
- `floor(u * 18) % 2` drops each road lamp pool from 1 to 0.15 and back every 1/18 s across the 0.6 s window. That is about 5 dark beats in 0.6 s, a clear break of the 3-a-second cap.
- `Lamps_StutterOnceAsTheFrontPasses_SixTenthsOfASecond` asserts `dark > 5` samples but never counts transitions, so it does not catch this.
- Fix:
  - Use at most 2 dark beats in the 0.6 s (for example `floor(u * 5) % 2`, or one dip and recover) in all three places.
  - Make the test count lit/dark transitions, at most 3 in any 1 s.

**M3. Per-frame allocation on every co-op guest** (`KrewTakeoverView.Held`; implementer)
- On a guest, `Held()` runs `new CityMapState()` and `Decode(g.Link.Client.MapBytes)` in every `LateUpdate`. That breaks the zero per-frame allocation rule and decodes the room state at frame rate.
- `View_TickAllocatesNothing_OnAFakeRaid` calls `Step(raid, held, ...)` directly, so it never runs `Held()`.
- Fix:
  - Cache the decoded result by `MapBytes` reference and decode only when the reference changes. The same goes for the host's `Campaign.Progress` read, which is cheap.
  - Add a test that drives `Held` twice on the same bytes with no allocation.

**M4. The takeover may play in raids that are not the Uplink raid** (`KrewTakeoverView.Fill`, `KrewTakeoverFeel.OnEvent`; implementer)
- Neither the front nor the taken state checks the raid kind. Any raid on the Undercity screens' map that reaches `openExtract` → terminal `activate()` sets `ActivatedAt` and later `Phase = Choose`. That includes the wave path, First Light or Liberation if they mount `UndercityLandmark`.
- Such a raid would play UPLINK HACKED, flip every screen Krew at the extract, then show State screens again in the Uplink raid that follows.
- GDD-D269 and the GDD's op 1 text tie the flip to the Uplink raid. Only the Uplink raid's extract takes the node.
- Fix:
  - Confirm which raids mount the screens and can reach `activate()`.
  - If any besides `RaidKind.Uplink` can, set `Activated` and `Taken` to -1 unless the raid is an Uplink raid, and gate the Feel's sting and lock the same way.
  - Add a test that a non-Uplink raid past activation leaves the frame at -1.

**M5. Two draft faces ship in the build with no review path** (art-director, not the implementer)
- `v-krew-food` and `w-state-restored` (ASSET-107 r2) are in the shipping atlas. The plan's art-director step is missing from this diff: the spec's r2 row, the review page, the Review Desk item, and the Chinese lines marked native-reader-needed.
- Fix: before landing, the art-director adds them so kr0 can keep or fix the two faces. The `draft: true` flag is already in the json.

## Minor (fold into the next slice)

- **m1. Taken time depends on when a peer's view sees it** (`KrewTakeoverView.Fill`). `takenAt` is the render frame's `Now` when a peer first sees `Choose`, so with catch-up steps peers can differ by a few ticks. Use `r.PhaseTick * Dt` while `Phase == Choose`. That is exact on every peer and also removes the `wasChoose` and `seenFirst` state and the `- 1000f` late-join hack.
- **m2. A guest with no `MapBytes` reads its own campaign** for Krew-held. That can disagree with the host. Treat "no room state yet" as not held, or wait for the bytes.
- **m3. Krew-held revisit still plays front effects** (`KrewTakeoverFeel`, `HlInkLit`):
  - The Feel calls `Fill(..., held: false, ...)`, so glitch sounds play as the front passes while every screen is already Krew and still. Pass the view's Held.
  - `_HlKrewLamp` ignores Held, so the lamps stutter on a revisit too. Set z to -1 when held.
- **m4. Feel housekeeping** (`KrewTakeoverFeel`):
  - The 4 clips from `AudioClip.Create` are never destroyed: about 140 KB leak per Undercity mount. Add `OnDestroy`.
  - The glitch gap uses `Time.unscaledTime` while everything else uses the raid clock. Use `frame.Now`, so a pause or catch-up does not cluster glitches.
  - The static `rng` makes each mount's clips slightly different. That is harmless; a fixed seed per Init would make them repeatable.
- **m5. Fun risk: the hold undoes the front fast.** Share is the raw `Charge`, and the charge only starts when the boss lands. So from 10 s, about 80 to 95% of screens go back to SIGNAL RESTORED within one 3 to 6 s slot. The pink payoff is mostly gone by about 15 s. Ask game-feel to judge it on the hold capture; a floor such as `0.4 + 0.6 * Charge` is one option for kr0.
- **m6. State words under Krew faces.** The word band and vertical word keep the State and megacorp sign-font words under a Krew face; for example, a State slogan scrolls under THINGS ARE NOT OK. The plan said the faces carry the words, and the implementer declared the deviation. Next slice: hide the band, or swap it to the Krew face's words, while the face is Krew.
- **m7. The pink slashed 0 may bloom** (`HlHolo`). It is built with `Rim = 1`, so `_CoreCap` lets it reach 2.2x, the edge ring's bloom level. The plan said peak under the bloom knee. Check on the capture; use Rim 0 if it halos.
- **m8. Extra slogan on `v-krew-food`.** The face also prints "SIGNAL CUT IN", which is English only and not in LORE-D15. Narrative-consistency should check it, or drop it at r2 fix.
- **m9. Global defaults before any view runs.** Until a `KrewTakeoverView` has run, `_KrewUplink`, `_KrewFrontT0` and `_HlKrewLamp` are 0, not -1. They are safe today only because `_KrewNow` is also 0. Set the `Off()` values once at load (a static init), so a future shader user on another map cannot see a "taken at 0".
- **m10. State reds shift toward orange** (`pack_hardlight.py`). The 36° pink gap also applies to State red (hue about 352 → about 8). That follows the runtime `CommercePink` precedent, but it shifts canon ASSET-107's State red. On the capture, check that the State faces still read red as kr0 kept them; kr0 may want the gap on magenta only.
- **m11. Duplicated lamp constants.** `HlInkLit.KrewLampK` hard-codes 60, 6.4, 0.6 and 0.12212 instead of including `HlKrew.hlsl`. The constants test pins them, which is fine, but M2's change must touch three places.
- **m12. GDD wording** (gdd-keeper). "The State eye over the Uplink" does not match the build: the figure stands on the plaza about 100 m west. The plan already notes this.

## Missing tests

- Flash rate of the tear blocks and the lamps (M1, M2).
- Zero allocation through `Held()` on a guest (M3).
- A non-Uplink raid leaves the takeover off (M4).
- `PhaseTick`-based taken time agrees across two Fill sequences that start at different frames (m1).

## Not checked (verifier)

No capture exists. The fun criteria need the `UndercityHoloAdCapture` frames:
- at least 3 screens flip in frame in the first 3 s;
- every screen still in the quiet window;
- no bloom past the HUD;
- the reduced run shows no tear;
- after the take, every screen is Krew.

Audio has had no listening pass. Draw calls are flat by test (renderer count) but have not been measured in a frame.
