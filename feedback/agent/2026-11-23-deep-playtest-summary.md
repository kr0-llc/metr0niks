# Deep agent playtest, 2026-11-23 (main 35a7abf8)

kr0: "start a deep play test of the game with a focus on undercity, convoy, and the garage to first mission experience. use information on the screen like a player would ... have an agent observe their behaviour and give them pointers ... have them try out playing convoy where the truck takes no damage." Agent players (Sonnet) played from screenshots in one Editor on kr0-linux, audio off, sandbox save, through `QaLive` (new, below). The Undercity is being rebuilt by the thread "Expand first district and Uplink exploration"; everything here is main as of 35a7abf8. The Convoy is the route before the authored Foundry map of GDD-D194/D195.

| File | What |
| --- | --- |
| [2026-11-23-first-session.md](2026-11-23-first-session.md) ([log](2026-11-23-first-session-playlog.md)) | Title, opening, garage, first Undercity Uplink |
| [2026-11-23-convoy-r1.md](2026-11-23-convoy-r1.md) ([log](2026-11-23-convoy-r1-playlog.md)) | Convoy, truck damage on, seeds 5 and 6 |
| [2026-11-23-convoy-observer-r1.md](2026-11-23-convoy-observer-r1.md) | Observer: coaching, decision loop, tooling specs |
| [2026-11-23-convoy-r2.md](2026-11-23-convoy-r2.md) ([log](2026-11-23-convoy-r2-playlog.md)) | Convoy, `truckgod on`, with the pointers |
| [2026-11-23-convoy-observer-r2.md](2026-11-23-convoy-observer-r2.md) | Observer: what helped, the **playbook** for the next Convoy agent, Convoy verdict and 5 map changes |

Screenshots: `art/hardlight/playtest/2026-11-23-agent-playtest/first-session/` and `.../convoy/` (round 1 shots are `r1-NN-*.jpg`, round 2 `r2-NN-*.jpg`; a report that cites `NN-name` means its own round).

## Blockers

1. **New campaign soft-lock.** On a NEW CAMPAIGN's first garage visit `DaoMenu.Refresh` throws a NullReferenceException (DaoMenu.cs:245, inventory loop; from `GarageScreen.Refresh`:916 in `HlGame.ShowGarage`:116). `ShowGarage` aborts before `OpeningOnGarage`, so the GDD-D181 beats (EQUIP, calibrate, Spooky J, Dao's 30 scrap) never run, the mech shows anyway, and DROP IN lands on a map with every district locked. Reproduced on a fresh Editor domain. It throws again after the Tab skip (the scrap chip and top bar stay empty). Only Tab at the start gets a new player into a mission. Relayed to the Dao shop thread.
2. **Netsight crashes the Editor in a Convoy.** Twice, inside an action holding Netsight open (`convoy 5`), SIGSEGV in `Shader::GetShaderLabShader()` under `ScriptableBatchRenderer::ApplyShaderPass` (URP `RenderSingleCamera`, SRP batcher): a material or renderer feature drawing with a null shader while the overlay is up. A 1 s hold once survived. Needs a by-hand repro (Tab in `convoy 5`) and a check in a player build. Netsight, its powers and the Bandwidth HUD stay unjudged in the Convoy.

## Garage to first mission (first-session.md)

- No drop splash on the map's START or RESUME path, so the GDD-D185 contract, condition and twist were never shown (shots 19, 20, 24).
- Part stat bars read ARMOUR 100, SPEED 100, HEAT 100 on every part, EMPTY included. Show deltas or hide them.
- Dao's shop lists names and "NEED N MORE", with no price, stats or blurb. Use the Spooky J detail card.
- The report's BACK TO THE GARAGE goes to the city map.
- One Dz33 line on pure black, then the map; "Uplink raid" is never explained. DROP IN has no key.
- Best screen: the DZ33 powers tab.

## Undercity (main 35a7abf8, being rebuilt)

- In streets the near wall hides the mech; only the reticle shows (27, 29, 31). Armour went 42 to 0 in 8 s with no attacker on screen (33). The camera needs a wall fade or a pull-out, and off-screen threats need arrows.
- Open intersections fight and read well (37, 38). The streets between are long one-lane corridors, and the start is a dead end facing a flat void (19, 28).
- Markers point to REPAIR, OVERCLOCK and VAULT. Nothing points to the Uplink from wave 1.

## Convoy (r1, r2, observer r2)

kr0's read holds. The route is one wide avenue with real terrain only at the weigh-gate, the furnace bay, checkpoint 2 and the dock. The 100 to 200 m between them is bare asphalt, and no hazard acts.

- **The pilot is the weak point, not the truck.** With truck damage on, the truck never fell below 987/1200, because every stop repairs it. The mech died at stop 3 (clock 193) and at the furnace gate. Mech armour never comes back: a Captain ram costs 22 of 100 and drone orbs 7 to 21, and the only repair pod is at the dock. With `truckgod on` the tension is the same, because the pilot still dies.
- **Stops reward running past the garrison.** A stop cleared while two Captains stood by the console.
- **Waits carry the pace, and the clock never bites.** The barricade wait was 36 s ("BLOCKED · SHOOT THE BARRICADE", with nothing marking the target), the unload 70 s and the signal box 20 s. IMPOUND never fell below about 1:45 in a clean run. Overtime reads well (BUDGET 59 · FUSE 5.0).
- **The strip looks like a fork.** The progress strip draws 10 pips, but stops 5 to 8 are skipped stops the truck rolls past (the player's "four-stop fork" claim is wrong).
- **The camera fails at gates.** It sits inside a Captain's legs or at ground level, and the furnace bay roof hides the truck.
- **Observer's five map changes** (as edits to the one authored map): a repair pod at each checkpoint about 15 m off the truck; one 8 to 10 m pinch at x 300 to 340, with the barricade in it and cover beside it; cut the dormant stops from the strip, or make the PlateStore alley a real stop (the best terrain in the build); a flank catwalk, a roof fade and a steam-vent pair that hurts enemies at the furnace bay; cover walls every 60 to 80 m (GDD-D183), plus a sweeping crane arm at the gantry as the first hazard that acts.

## Playtest agent AI: what improved

| Change | Effect |
| --- | --- |
| Observer pointer: kite bursts (back-fire, then fwd-cool) | Same stop and seed: 100 to 20 and dead in r1; 100 to 93 in r2 |
| `Hits()` damage by source | Named the killers (`walker-ram=22`, `drone-orb=21`) |
| Stop bearings in `State()` | Found every ring and console; r1 walked to the wrong spot twice |
| `Escort` | Kept the truck in range, but walked into Captain rams twice (needs stop conditions) |
| Heat and armour guards | Deadlocked when already past the threshold. Fixed: they fire only when crossed during the action |
| Turn-based hold | Fixed r1's "died standing still while thinking" |

The next Convoy agent should start from the playbook in [observer-r2](2026-11-23-convoy-observer-r2.md) section 3. Still missing: `Cool(s)`, Hits() inside every `Log()`, a barricade target word, and Escort that stops on a Captain within 12 m.

## Tooling: `QaLive`

`unity/Assets/Hardlight/Tests/QA/QaLive.cs` (Editor only, read-only on game code) gives an agent hands over `unity command script eval`:
- **Menus:** `Keys`, `Click(label)`, `Buttons()`.
- **Moves:** `Act` (camera-relative moves, aim assist, fire, use, dash, jet, heavy, Netsight, casts), `Goto`, `Escort`, `orbitl` and `orbitr`.
- **Aim:** priority by kind (`aim threat>clamper>drone>captain`).
- **Readouts:** heat and armour guards, `State` (with stop controls as distance and screen bearing), `Hits`, `ShotDuring`, `Shot` (ScreenCapture into `unity/Temp`, so no asset imports).
- **Turn-based hold:** the mission holds while no action runs.

Harness lessons:
- The Editor was lost three times: once closed under the first player, cause unknown, and twice by the Netsight crash.
- After a crash, Unity's "Scene Backup Detected" dialog hangs the reopen. Delete `unity/Temp/__Backupscenes` before `unity open`.
- `capture game_view --save_path` writes into `Assets/` and triggers imports during Play; avoid it.
