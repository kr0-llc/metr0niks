# QA: today's main, Hardlight and the SailOut Foundry Uplink (2026-12-07)

Build: dev Linux player of main `33583f92b` (`Metr0niks-qa-linux`, Neon ad kit baked), Xephyr :77 at 1920x1080, Vulkan, fresh save, audio left alone. SailOut: the same checkout's Editor (OpenGL in Xephyr, llvmpipe), `Build Foundry Uplink Scene` then `Play Foundry Uplink` on the shared Foundry v2 level (built 03:19 today, round 7); the level itself was not rebuilt.
Captures: `art/hardlight/playtest/2026-12-07-main-playtest/NN-*.jpg` (numbers below).

## How it was played (honest scope)
- Input is synthetic XTest; dev console for jumps: `op 1` (First Light), `next` x2 to the op's real Uplink step, the city map and DIVE IN, `god on`, `relays splice all`, `wave 5`, `killall`, `tp` to the terminal, a real E hold to the extract.
- Not checked by hand: the Good heavy stun (GDD-D264; it needs a Good-graded heavy, which synthetic input cannot aim for; its EditMode tests cover it), vaults reopening after the boss (no vault in reach on the route), co-op, the jump/dash rows (they did not show on the op 1 First Light I got, so I could not judge them).
- SailOut: teleports plus overhead captures by a script camera; no full walk of the route (the scripted Uplink check already passes it).

## Works as intended
- **Uplink ending (GDD-D265):** after the Juggernaut dies nothing lands (watched 40 s), the Uplink marker points to the terminal (690 M), HOLD E shows at the terminal, the ring and the box bar fill over 3 s, EXTRACTING 5..1 counts in the OBJECTIVES box, then EXTRACTED (04, 05, 06). No UPLINK READY or zone charge, as the rule says.
- **HUD layout A:** scrap top left, Alert Level 400 wide with the OBJECTIVES box under it, done rows fold to "n DONE", the Juggernaut row red, EXTRACT pink, Juggernaut bar top centre, power tiles under the bars, Krew comms under the scrap (01, 03).
- **Netsight hotkeys:** R opens vision and casts Trace at once; the lock-on brackets draw on the walkers (02). Tiles show the Bandwidth cost in place of the name when you cannot afford the power.
- **City map:** locked districts open their card, DIVE IN reads LOCKED, the card says which Uplink opens it (08).
- **Neon ads:** blade stacks and boards read well along the boss street (03).
- **Foundry v2 floors:** steel plate, grates and lit pads read well on the Warden floor, the war works apron and the stove deck at play distance (14).

## Findings, ranked
**Q1 major, SailOut Foundry: the two war works spark emitters draw as pink squares.** `sparks crane` (645, 8, 358) and `sparks fitting` (699, 6, 355) have a null material in the built level, so their particles render magenta across the red colossus (13, also bottom left of 14). Likely cause: `FoundryBuilder.ParticleMat` deletes and recreates `Fv2_Spark.mat` with `AssetDatabase.CreateAsset` on every call ("replaces any old file"); the mat was rewritten at 03:22, after the level scene was saved at 03:19, so the scene's reference broke. Fix: load the material if it exists (as `InkMat` does), then rebuild the level. `SailOut/Foundry/Editor/FoundryBuilder.cs:805`, `FoundryWarWorks.cs:134,145`.

**Q2 major, release tooling: a player build fails on a checkout with `_DLNK` linked.** `npm run packs:link` links every pack, `_DLNK` included; `_DLNK/.../Tools/PrefabSelector.cs` uses `CustomEditor` outside an Editor folder, so `HardlightBuild.Linux` stops with CS0246. The board says every release build checkout must run `packs:link` and the Neon kit bake, which would break the next cut. Workaround used here: bake, then unlink `_DLNK` for the build. Fix: `packs:link -- --only` the packs the build needs in `tools/release` / `build.sh`, or put the `_DLNK` editor scripts behind an Editor asmdef in the master. Related: `unity run` refuses `-batchmode` and `-quit` after `--`; the bake runs as `unity run . -- -executeMethod Hardlight.Runtime.NeonAdKitBake.Bake`.

**Q3 minor-major, text: the Uplink step card still says "hold the zone".** The city map's step card reads "Splice the relays, hack the Uplink, drop the Juggernaut, hold the zone." (09). Since GDD-D265 there is no zone hold in an Uplink: you hold E at the Uplink. `Runtime/FirstRaidTip.cs:13-14` (`BriefingZone`, `BriefingWarden`) and `Art/Splash/underpass/sequence.json:39`.

**Q4 minor, SailOut HUD: edge markers pile up.** Off-screen relay and Uplink markers clamp onto the same spot and overlap each other and the ARMOUR/ROCKETS bars: "UPLINK · LOCKED" on top of "RELAY WAR WORKS FLOOR", a doubled "RRELAY CONVEYOR BRIDGE TOP" (12). Same family as U1 of 2026-12-06 in Hardlight.

**Q5 minor, UI overlap: the garage's refit refusal covers the part stats.** In the garage during an op, "No refits during an op: finish or leave it first (a Chapel offers repair)" sits over the COMMON tag and the ARMOUR value of the part panel (07). Text `Core/Campaign/Campaign.cs:102` (`RefitRefused`); the box is placed by the garage screen.

**Q6 minor, text: the city map's current-op card.** The head reads "NEXT · 3 STEPS" while the right side says "IN PROGRESS · STEP 3 OF 3" (`CityMapScreen.cs:558`), and "What it gives: the garage and the city map" shows while you already have both.

**Q7 check, camera: a dark slab covers the lower third at the Uplink insertion in top-down.** In the top-down view at the drop, a flat dark plane with a curved ink line fills the bottom of the screen under the mech (10); it looks like a near roof or deck between the camera and the street. Not seen in the chase view.

**Q8 check, difficulty: First Light opening.** From `op 1` the mech lost 66 of 100 armour in about 12 s standing at the insertion (6 drones, 3 walkers alive), with Spooky J's "Hull can't take much more" (11). The dev drop may skip the training; worth one look on a real NEW CAMPAIGN start.

**Q9 info, SailOut close floor.** The 4K concrete under the mech reads soft and smeared at chase distance (15). This Editor ran on llvmpipe, so judge it on kr0's GPU before acting.

**Q10 info, dev tools.** `uplinkboss` leaves the relays unspliced, so after `killall` the terminal stays locked and the run cannot extract; splice first (`relays splice all`, then `wave 5`). A dev run ended with `next` shows MECH DESTROYED on the receipt.

## Go/no-go
Today's Hardlight landings play: the Uplink ending, HUD layout A, the Netsight keys and the locked district cards work end to end with no softlock or console error. Fix Q1 (pink sparks, a rebuild) and Q2 (before the next cut), and Q3 (a text line); the rest can fold into the next slices.
