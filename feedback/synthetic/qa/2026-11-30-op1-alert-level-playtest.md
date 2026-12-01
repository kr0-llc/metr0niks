# Playtest: Undercity op 1, Alert Level panel, Uplink director (2026-11-30)

- **Build:** Unity Editor play mode on `/home/kr0/Developer/Metr0niks-alert/unity`, branch at `98b7f41b6` (Merge origin/main (Ops Orbit A) into alert-level). Not a player build.
- **Setup:** save sandboxed (`HlGame.SaveDirOverride` to a temp folder, `PersistCampaign` off), Editor audio muted, FPS overlay object hidden (kr0's PlayerPrefs left alone). Editor started with `editor:slot` and closed at the end. kr0's Editor was not touched.
- **How I played:** observe-act loops. Each loop set a hand-written per-tick input script (`HlRunner.BeforeStep` -> `ScriptedInput`) for 3 to 6 s: kite and strafe the nearest threat, aimed light fire under a heat cap, Perfect-timed heavies (release at the ring target +-60 ms), dash across incoming orbs and walker charges, jet onto roofs, walk to repair pods when hurt, Tab plus a cast for Netsight. Then a status read and a capture, and the next input. No `HlAutopilot` and no F9.
- **Captures:** `art/hardlight/playtest/2026-11-30-op1-pass/` (59 numbered shots, 48 `beat-setN-fNN.png` frame grabs taken every 4 frames from the level-up frame, and contact sheets 62 to 66).
- **Dev tools:** none until the third Uplink attempt. The honest run was: new campaign, First Light (lost once, then won twice), the ? stop (Night Bazaar, then Chapel), and the Uplink twice (lost at relay 1, then lost at the third splice). To see the hack and the boss I then used `op next` x2, `relays splice all`, `tp 640 262`, and later `god on`, `killall` and `crackdown N`. From shot 48 on, every capture is on a **dev campaign**.

## Verdict
- **First Light (Liberation):** about right to easy for a moving pilot: 100 armour after waves 1 to 4 on the replay, with quiet gaps between small waves. A new pilot who stands in Netsight gets punished: my first death came braced in the map with 20 armour.
- **Uplink:** clearly harder than First Light. Drones chip you all the way there, patrols start at Alert 1, and the boss stage stacks the Juggernaut, a walker, a sniper, 4 drones and 6 ticks. My scripted pilot died at both honest attempts and on the first boss try. The jump from the tutorial to the Uplink is steep for a new pilot.

## Checks
| Check | Result | Evidence |
| --- | --- | --- |
| Alert panel readable in 1 s | **Yes** for the level and the timer. **Partly** for the strip: the next level's name shows 1 to 3 letters ("PAT", "LOC") | 12, 18, 65, 64 |
| Bar, level and name move as points rise | Bar fills (0.05 to 0.97). The name under the pointer changes only on a level up (ROUTINE WATCH -> NOTICE FILED), as built | 18, 25, 62 |
| x2 shows | Yes, Liberation after wave 4 and the Uplink after the last splice. Small and pink on dark | 19, 25, 50 |
| Level-up beat | Reads: panel flashes red, red glow along the top edge, the strip slides one name, Dao's line follows. Over in about 0.45 s. I could not see the number punch at about 17 fps in the Editor | 62, 63, 66 |
| Level 5 | Bone title on a dark red plate, HEAVY UNITS CLEARED fits | 64 |
| No "Crackdown" on screen | Pass on every screen I saw (HUD, city map "OP 1 · ALERT LEVEL 0", death card "its Alert Level 1", report "ALERT LEVEL RESET") | 22, 23, 26 |
| No wave text in the Uplink | Pass: strip, comms, Netsight title ("NETSIGHT · SPLICE THE RELAYS"), pod line ("expire when the Uplink charges"), death card ("at relay 1 of 3", "at the hack"), report | 30, 33, 42, 52, 53, 34, 47, 59 |
| Director: 2-drone opener about 15 s in | **Pass**: 2 drones landed at 15.0 s, 52 and 60 m away, both runs | spawn log below |
| Director: groups, not single units | **Mixed**: before the first splice, mostly **single drones** (17.2, 31.0, 37.0, 47.0, 75.0, 81.0 s). Pairs and threes only later (155 s: 3, 171 s: 2, 187 s: 2) | spawn log |
| A response at each splice | **Pass**: splice 1: 3 ticks, a walker, 2 drones (+1.7 to +6.5 s). Splice 2: an Elite walker, 2 drones, 2 ticks. Splice 3: response landed | 42, 44 |
| Stream pauses during a response | **Pass**: `StreamHeld` true from 86.5 to about 120 s and from 200.5 to about 238 s, with no stream spawns in those windows | log |
| Boss stage starts at the hack | **Pass**: hold E, then stage 5, `Phase=Boss`, `StreamOn=false`, strip "INCOMING", then the JUGGERNAUT bar | 51, 52, 53 |
| Losing a mission ends the op | **Pass** for both mission kinds: First Light lost -> "OP LOST · BACK TO STEP 1 LIBERATION". Uplink lost after the stop -> the same, op map at step 1, Alert reset to 0, bank kept. No retry offered | 22, 23, 34, 35, 47 |
| Crash, softlock, stuck objective | None seen; `check watch on` stayed quiet in the dev runs | |

## Clear bugs (with repro)
1. **Off-screen markers sit on top of the Alert panel and scrap counter (Medium, UI).** Repro: First Light, after the box, look away from a camera so its edge marker clamps top right. Expected: markers keep clear of the HUD plates. Seen: "CAMERA 39 M" over the "ALERT LEVEL" title (16), "CAMERA 21 M" over the scrap gear (17), "REPAIR" over the scrap count (66). Likely fix: an edge-clamp inset for the top-right plate in the edge-marker layout (`Runtime/HlHud.cs` or the marker view near `MissionHud.cs`).
2. **"ALERT LEVEL RESET" stamp is drawn over the new-poster thumbnails (Medium, UI).** Repro: win First Light with Alert at level 1 and new posters torn. Expected: a readable stamp. Seen: the red stamp sits on the poster cards, so "AL" is lost (26). Likely file: `Runtime/Ui/ReportScreen.cs` (`crackBox` at (560, 250)).
3. **Death card grammar when you carried a crate item (Low, text).** Repro: pick up the Elite's crate in the Uplink, then die. Seen: "LOST: 102 mission scrap and the salvage crate's the third Netsight slot, the op's route..." (47). Expected something like "...and the salvage crate's item (the third Netsight slot)". Likely file: the LOST line builder in `Runtime/Ui/ReportScreen.cs`.
4. **The ? stop says "Checkpoint saved here" and "QUIT HERE (the op resumes at this stop)", but dying in the Uplink sends you back to step 1 (Medium, text vs rule).** Repro: reach the stop, continue, die. Expected: the stop never suggests that death returns you there. Seen: 27 and 38, then 34. Suggest "Quit here: the op waits at this stop. Lose a mission and the op starts over." Likely file: the RestStop screen (`Runtime/Ui/` safehouse screen).
5. **Two labels collide on the right edge (Low, UI).** "1 POD LOST" lands on "COMBO X4" (58), and "5 PODS LOST" lands near the combo stack (25). Likely file: `Runtime/Feel/HlPodHud.cs` and the combo stack position.
6. **The mech disappears inside the Uplink terminal's cyan column during the hack and the boss's opening seconds (Medium, readability).** Seen in 51, 52 and 56: the player cannot see their mech while the boss lands. Likely fix: fade the column while a mech stands inside, in `Runtime/DistrictView.Terminal.cs`.
7. **Dz33's first line promises "we're going on an Uplink raid", but the first mission is a Liberation (Low, onboarding text).** Seen in 02. File: `Runtime/HlGame.Opening.cs` `OpeningLines.Contact` (a lore-writer line).
8. **Dev only, Low:** the co-op host toast says "crackdown N" (`HlHud.cs:1062`), and the console help still says "Crackdown meter". No player sees these.

## Tuning and taste calls for kr0
- **Director before the first splice lands single drones**, every 6 to 16 s, under an alive cap of 2. It reads as a trickle, not as Risk of Rain packs. If "groups" is the intent, raise `DirTune.StartA1` (5) or `BaseMilli` at alert 1, or add a minimum group of 2 for the drone card (`HlTune.cs` `DirTune`).
- **The stream lands toward your next goal**, so a pilot who stops to fight never advances. Fighting at 1/3 of the way took about 2 minutes and won nothing; just walking past the drones is the better plan. Decide whether the Uplink should reward fighting.
- **Boss stage density at Alert 1, op 1:** Juggernaut, walker, sniper, 4 drones and up to 6 ticks, and 9 to 17 enemies alive in the god-mode run. My scripted pilot (Perfect heavies, combo x4) took 83 armour in 30 s. For a new pilot's first boss, consider fewer ticks at alert 1.
- **First Light's waves 1 and 2 are tiny** (2 to 3 units) with 8 s breathers, so there are long quiet gaps. Fine for a tutorial; just know that skilled players get bored.
- **First Light reset its Alert on LIBERATED** (GDD-D208), so the Uplink starts at level 0 again. The "ALERT LEVEL RESET 1 -> 0" stamp is the only place a player learns this; consider a comms line.
- **The next-level name in the strip is cut to 1 to 3 letters** ("PAT", "LOC"). Either show it whole or drop it; a cut red word reads as a glitch.
- **x2 tag** is small pink-red on gunmetal; consider a bone colour or a short pulse when it turns on.
- **The level-up beat is short (0.45 s).** At low frame rates it is 2 to 3 frames. Consider holding the flash about 0.6 s at level 1, the first one a player meets.
- **The Netsight map is blown out**: roofs are flat saturated cyan, so units and relays are hard to pick out (20, 33). Darken the roof tops (tech-artist).
- **Night Bazaar** offered a 384-scrap rifle with 218 in the bank, so the stop had nothing to buy on a first run. **Chapel vow "Swarm"** says "Waves hold 2 more drones", which is wave wording that also applies to the wave-free Uplink.
- **Labels:** the op map button says "START" on the first visit and "DEPLOY · STEP 1" later; the city map says "BACK TO GARAGE" before you have ever been to the garage.

## Uplink spawn log (honest run 2, clock seconds)
`15.0 drone x2 (opener, 52/60 m) · 17.2 drone · 22.4 relay guard · 31.0 drone · 37.0 drone · 52.4 guard · 53.0 drone x2 · 69.0 · 75.0 · 81.0 (singles) · 86.5 SPLICE 1 -> 88.2 tick x3, 90.0 walker, 91.5/93.0 drone x2 · [stream held to about 120] · 127.0 · 133.0 · 139.0 (singles) · 155.0 drone x3 · 164.9 guard · 171.0 drone x2 · 187.0 drone x2 · 200.5 SPLICE 2 -> 202.3 Elite walker, 203.8/205.3 drones, 206.8 tick x2 · [held to about 238] · 243.0 drone x2.`

## Damage notes
Almost every hit before the boss was a drone orb for 5.3 (I dodge those well only when dash is not cooling). A walker charge did 16.5 through a dash, and the boss hit for 12, 15 and 22.5. I lost about 84 armour while my input sat idle for about 15 s at the first Uplink drop; that death is mine, not the game's.

Resume code (clean campaign, after First Light won, at the Night Bazaar): `HL1-EwEB2gAAAPLtxSwBAAAAAQAAAAMAAAAAAAAAAAAAAL8AAAAAAQUACxEEAAABBAABCgABEAABAQQAAQEBAQACAAABAQEBAQABAAAAOgAAADoAAACuAJIW3kV3DQIAAAADAAAABwAAAA8AAAAAAAAAAAAAAAAAAAAAAAAA_wMAAAAAAAAAAAAAAAAAAAAAt0nfXQ`

**Go/no-go for itch:** no-go on this branch until bugs 1, 4 and 6 are fixed (HUD collisions on the new panel, the stop's misleading checkpoint text, the mech hidden in the terminal). The Alert Level rename and the Uplink director rules check out.
