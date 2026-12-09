# Sandbox redesign (architect, 2026-12-09)

Thread "Redesign the Sandbox dev tool". kr0's ask (2026-12-09): "evaluate and redesign the sandbox. make every screen useful, do playtesting, switch between levels, look for better usability. define goals for the sandbox. make the sandbox experience consistent across levels, freeze combat by default. one of the goals is reviewing mobs and their animations amongst others for developers using the sandbox, try different shaders, tweak those shaders, selecting which to include with game, saving tuning profiles, loading tuning profiles, update game with tuning (after confirmation), garage item editors, power editors, etc."

Inputs: the Sandbox section of `design/prototypes/hardlight.md` (lines 242 to 250), the 2026-12-02 plan (`design/plans/2026-12-02-unity-scenes-sandbox.html`), the code in `unity/Assets/Sandbox/` and `unity/Assets/Hardlight/Lab/`, and the data the editors would touch (`Sim/HlTune.cs`, `Sim/HlMoveTune.cs`, `Runtime/Dressing/LookProfile.cs`, `Core/Campaign/{Parts,Loadout}.cs`, `Sim/Bandwidth.cs`, `Dev/DevConsole.cs`). This is a code read; the playtester's hands-on report on the current Sandbox folds in before slice 2 (see the end). The Sandbox is a dev tool: no GDD rule changes here, so no decision row. Build facts go in `hardlight.md` (Sandbox) and `hardlight-tdd.md` (Scenes, Lab live tuning row).

## (a) Evaluation of the Sandbox today

### Screens

| Screen | Useful | Not useful or wrong | Evidence |
| --- | --- | --- | --- |
| Top status bar | One line with the state tags and the last action | The state is a run of text; the map, mission and alert are only in the status text and vanish after the next action | `SandboxApp.cs:293-296` |
| Bottom key strip | Shows only live keys (good pattern) | Shows both F9 autopilot and F10 Watch, which do nearly the same; "F5 stop combat" is not a state but an action, so "combat stopped" is easy to miss | `SandboxKeys.cs:23-52` (F5 at :34, F9 at :50) |
| Panel header (every tab) | | A Sound on/off and Stop all sounds row on top of every tab, duplicating F12 and the Esc card | `SandboxApp.cs:325-327`, `:316` |
| World | Lists every map on disk, Open Arena cover toggle, SailOut levels with clear greyed reasons | Hardlight maps and SailOut scenes in one list (SailOut entries leave the scene, the rest rebuild a raid: two different kinds of action look the same); the doc still says First Light is greyed though it loads | `SandboxApp.cs:344-364`, `SandboxCatalogue.cs:52`, test `SandboxTests.cs:28`, stale text `hardlight.md:246` |
| Mission | Every RaidKind, greyed with the reason, restart | Split from World, so switching a level is two tabs; "Tuning 1 / 5" is the Alert level but is named like the Tuning tab; God mode and the whole Run control block (combat, freeze, watch, free cam) live here, so global switches are buried in one tab | `SandboxApp.cs:366-392` (tuning label :379, god :384, run control :385-391) |
| Spawn | Every LabUnit, count, ahead or at the aim, clear, possess | The aim flow (pick, close the panel, F3) is three steps; count tops out at 12; no "spawn one and frame it" for looking at a mob | `SandboxApp.cs:394-439`, `LabSpawner.cs:19-29` |
| Tuning | 84 live sliders, filter, fold groups, presets save and load (with a sweep row) | Stale text: "A slider that needs a restart is not here: use the Hardlight Lab for those" (no slider needs one, `RestartKeys` is empty, and the Lab is archived); the load status says "live sliders only until the next restart" but `Adopt` pushes them into every new raid; the "spawns" tag (a slider that only changes the next spawns, e.g. WalkerHp) is not shown, so moving it seems to do nothing; a preset's `level` and `wavesOn` are saved but the Sandbox ignores them (its own `level`); no diff against the game's defaults beyond a count, no export, no way to get a profile into the game | `SandboxApp.cs:441-458` (444, 457), `:140`, `:485-502`; `LabKnobs.cs:12-13, 25`; `LabSession.cs:17, 97`; `hardlight-tdd.md:526` (Lab archived) |
| Tools | Opens Showroom and Kitbash Preview; F6 there comes back (LabToolScene) | The garage text says the Sandbox runs without the garage and sends you to the Latest Game scene: the 2026-12-02 plan's "garage over the Sandbox with a dev bank" was never built; tools are scene jumps that drop the Sandbox state | `SandboxApp.cs:514-530` (526), plan 2026-12-02 task 9 |
| Esc card | Resume, Restart, Open panel, Sound, Quit | No Settings: the game's Settings > Display Shader dropdown and the Y look key (GDD-D279) live in `HlGame`, which the Sandbox scene does not have, so there is no in-Sandbox way to switch shader looks except a typed `look` command | `SandboxApp.cs:307-319`; `LookProfile.cs:197-215` |
| Showroom (tool scene) | Clip list, scrub, speed, turn, step frames, orbit cam, stats, screenshot, F2 | Only 4 rigs (Mech, Drone, Walker, Warden): no Sniper, Tick, Bulwark, Juggernaut V5 (whose gallop and dome wait on kr0's play check); its look is a hand-built copy of the ink look, not the look the game ships (Flat Kit Bold, GDD-D276), so animations are reviewed under a look players never see; different UI toolkit (UI Toolkit vs the Sandbox's IMGUI) | `LabAnim.cs:15`; `ShowroomApp.cs:77-125`; `ShowroomUi.cs:11-16` |

### Inconsistencies between levels (the core of kr0's "consistent")

1. **Combat on or off depends on the map:** `combatOn = arena || !m.Walk` (`SandboxApp.cs:131-133`). Arena and Open Arena start with combat running; a mission map starts running for a mission and frozen for Walk. Same key, different start.
2. **God carries over, everything else resets:** `god` is a field never reset by `Adopt` (`SandboxApp.cs:47, 247`), while `mode.Reset()` drops freeze, free cam and Watch (`SandboxMode.cs:21`). The start state is part reset, part inherited.
3. **"Walk" means different raids per map:** Walk on a Foundry map builds a Convoy spec, on the Undercity an Uplink spec, on First Light the First Light Liberation (`SandboxCatalogue.cs:150-156`), each with its own State asleep. Fine as a mechanism, but the mission name shown is "Walk" in all three and waves differ.
4. **Warden on an authored map teleports the mech and splices; elsewhere it does not** (`SandboxApp.cs:135-139`). The camera and position at start differ by map.
5. **Two fly cameras with different controls:** the Sandbox's free cam locks the mouse and looks without a button at fixed 30/120 m/s (`SandboxApp.cs:254-268`); the Kitbash Preview's `LabFlyCam` looks on right mouse, wheel sets speed, Home returns (`LabFlyCam.cs:10-75`).
6. **Keys differ by scene:** F12 is sound in the Sandbox (`SandboxKeys.cs:20`) and screenshot in the Showroom (`ShowroomApp.cs:289`); "back to Sandbox" is F10 in the Showroom (`ShowroomApp.cs:290`) and F6 in every other tool scene (`LabToolScene.cs:15`).
7. **"Tuning" means two things:** the alert level 1 to 5 (`SandboxApp.cs:379`, F2 context `SandboxFeedback.cs:34, 43`) and the slider tab.

### What the editors would edit (data map)

| Editor | Data today | Live in a raid? | Ships how |
| --- | --- | --- | --- |
| Tuning (movement, guns, enemies, rules) | `HlMoveTune` fields default to `HlTune` constants (`HlMoveTune.cs:16-31`); `RulesProfile` fields (Core) | Yes: `LabSession.PushLive` writes into the raid's own copies (`LabSession.cs:44-54`) | Changing a default changes `HlTune.cs` or `RulesProfile.Default`: every default raid's hash moves, so goldens re-record and the protocol bumps (`HardlightTuneDataTests.cs:56-60, 174-177`) |
| Netsight powers | `Power` enum (`Bandwidth.cs:8`); costs `HlTune.BlackoutCost`, `PingCost`, `DecoyCost`, `SupplyCost` and radii and times as `const` (`HlTune.cs:164-187`) through `NetsightRules.Cost` (`Bandwidth.cs:20-30`) | No: `const`, not in `HlMoveTune` | Source edit + protocol + goldens |
| Garage items | `Parts.All` in Core: cost, power, armour, speed, weight, heat, flags, turn, torso, dash, lanes, name, desc, verb (`Parts.cs:31-55`); weapon numbers as `HlTune` consts (shotgun, buster, plasma, rail, winch, mortar, vent, nanite: `HlTune.cs:190-213`) | Fitting any part is (`Raid.DevSetLoadout`, used by `PushLive`); its numbers are not | Source edit (Core and Sim) + protocol + goldens; item text is player text (lore-writer drafts, kr0 accepts) |
| Shader looks | `LookProfile` statics: shader, Flat Kit style, tunables (`celband`, `celline`, `celenemy`, `flatsteps`, `flatshadow`, `flatgrade`, `facadefade`, `sodium`, `roofvariety`, `grime`, `lineweight`, `kitwalls`, `statefleet`, night) and about 50 A/B switches; the Settings dropdown is a hard-coded `Menu` table (`LookProfile.cs:183-215`) | Yes, view only (`LookProfile.Changed`) | View only: no protocol, no golden; the shipped list is code today |

## (b) Goals for the Sandbox

Each goal has a "done when" test; slices below say which goal they close.

| # | Goal | Done when |
| --- | --- | --- |
| G1 | **One start state everywhere.** Every map, mission, restart and R starts the same way: combat frozen, god on, chase camera behind the mech at rest pitch, panel open on the tab you were on. | An EditMode test over every `WorldKind` x every mission entry gives the same `SandboxStart` (combat off, god on, free cam off, Watch off, frozen off); the top bar reads COMBAT FROZEN on every load; the playtester loads 5 maps and sees the same frame. |
| G2 | **Switch levels fast.** Any pickable map and mission in at most two clicks from any tab, without losing the tuning profile, look or spawn pick. | Map and mission pick live on one Play tab and in the top bar; a test that next/previous cycles only pickable Hardlight worlds; profile and look survive a switch (test on `LabSession.Rev` and `LookProfile` snapshot). |
| G3 | **Review every mob and its animations under the shipping look.** Spawn one, freeze it, play each clip, orbit, compare two side by side. | Every `LabUnit` (8 kinds) has a specimen with at least one clip; play, hold, scrub, speed, turn, step frame, orbit and compare work; F2 reports carry unit, clip, time and look; a test that every `LabUnit` maps to a rig with clips. |
| G4 | **Try, tweak and choose shader looks.** Pick any look, move its tunables live, save it as a look profile, mark which looks ship. | Every look in Settings is pickable in the Sandbox; tunables are sliders; a look profile saves and loads to the same `LookProfile.Describe()`; the shipped list is one data file the game's Settings dropdown reads, checked by `npm test`. |
| G5 | **Tuning profiles: save, load, diff, export, apply.** Apply to the game only after a confirmation, as a reviewed change with the protocol bump and goldens. | A profile round-trips; the diff lists every key that differs from the game's defaults (key, default, value, source file and symbol); Apply writes a request only after the confirm card; `npm run tune:apply -- --dry` prints the exact source edits; `npm test` checks requests. |
| G6 | **Edit garage items and Netsight powers with a live preview.** | Any part fits at any Mk live and any power casts on demand; after the seam slices their numbers move live in the running raid like the sliders, persist in the tuning profile and go through Apply. |
| G7 | **Playtest from the Sandbox.** One click turns the inspect state into the game's state for the loaded mission. | PLAYTEST sets combat on, god off, waves as the mission, HUD on; INSPECT returns to G1's state; F2 context carries profile hash, look and mode. |
| G8 | **The Sandbox holds no rule.** | `tests/unity/scenes-check.mjs` passes; every editor calls a game entry point (`LabSession.PushLive`, `Raid.DevSetLoadout`, `Raid.SpawnAt`, `LookProfile` setters, dev cast); no Sandbox file defines a number the sim reads. |

## (c) Redesigned information architecture

### Layout

- **Top bar (always, panel open or not):** `SANDBOX · <map> ▸ <mission> ▸ Alert <n>` · state chips (INSPECT or PLAYTEST, COMBAT FROZEN, GOD, WORLD FROZEN, WATCHING, SOUND OFF) · profile chip (`tuning: <name> (n changed)`, `look: <name>`) · buttons Restart, Inspect/Playtest. The status message sits under it and fades.
- **Left panel (F6), six tabs:**

| Tab | For | Holds |
| --- | --- | --- |
| **Play** | Where and what (World and Mission merged) | Hardlight maps (grouped), the missions the loaded map hosts (greyed with the reason), Alert 1 to 5, Open Arena cover, Restart, Inspect/Playtest; "Other scenes" (SailOut) at the bottom, marked as leaving the Sandbox |
| **Spawn** | Fights and crowds | As today, plus "at the aim" picks with one click and closes the panel; count up to 24; Possess |
| **Review** | Mobs and animations (G3) | Specimen list (8 units + the Breaker), clip list, transport, compare slot B, Live mode (spawn one real unit, possess) |
| **Look** | Shader looks (G4) | Look dropdown (the Settings list), tunables, A/B switches (folded), look profiles, Ship list |
| **Tune** | Numbers and profiles (G5, G6) | Sub-tabs: Numbers (today's sliders with LIVE/SPAWNS tags), Garage (parts), Powers, Profiles (save, load, diff, export, Apply) |
| **Tools** | Leaving the scene on purpose | Showroom (meshes and parts), Kitbash Preview, Latest Game |

- **Right column:** the slider list for Tune > Numbers, Look tunables, the Review inspector (clip, time, pose stats). One shared column, one width (420 px), so every tab with detail uses the same place.
- Sound buttons leave the tabs: F12 and the Esc card only.

### The one start state (G1)

`SandboxStart` (pure, in `SandboxMode.cs`) is the single source for what `Begin`/`Adopt` set on every load, restart and R:

| Field | Inspect (default) | Playtest |
| --- | --- | --- |
| Combat (`Dev.Freeze`) | frozen | running |
| God | on | off |
| Waves | off on Walk and the arenas; mission waves on (they land and hold still) | as the mission |
| World freeze (F4), Watch, free cam | off | off |
| Camera | chase, behind the mech, `ChaseCamera.RestPitch` | same |
| Panel | open, on the tab you were on | closed |
| Tuning profile, look, spawn pick | kept | kept |

The Warden-on-authored-map teleport stays (it is where that mission starts), and is listed in the status line so it is not a surprise.

### Keys (one table for the Sandbox and every tool scene)

| Key | Sandbox | Change |
| --- | --- | --- |
| F6 | Panel; in any tool scene, the back-to-Sandbox card | Showroom: F6 instead of F10 |
| F5 | Combat on/off | Strip shows the state ("combat FROZEN: F5 starts it") |
| F4, `.` | Freeze the world, step one tick | none |
| F3, F7 | Spawn again at the aim, clear enemies | none |
| F10 | Watch (AI plays) | F9 leaves the strip (still works) |
| F12 | Sound | Showroom screenshot moves to F11 |
| F2, Esc, P | Feedback, pause card, possess | none |
| Free cam | right mouse look, WASD, Q/E, Shift fast, wheel speed, Home back to the mech | the Sandbox uses `LabFlyCam`; its own fly code goes |

## (d) Feature designs

### Mob and animation review (Review tab, G3)

- **Where:** in the Sandbox on the Open Arena, under the raid's real look (`HlRunner`'s look and the Settings shader). This fixes the Showroom's hand-built look (`ShowroomApp.cs:77-125`). The Showroom stays for meshes and kit parts (static assets), and its Animations list points to the Review tab.
- **Specimen mode (posed, no AI):** reuse `LabAnim` (clips are named states driving the real view classes, `LabAnim.cs:9-12`) and its transport (`Play`, `Hold`, `Step`, `Speed`, `Turn`, `Loop`). Extend `LabAnim.RigKind` from Mech, Drone, Walker, Warden to every `LabUnit`: Sniper, Tick, Bulwark through `EnemyView` with their own state clips (aim, fire tell, recover; tick roll and burst; Bulwark shield up and shove), Juggernaut through its V5 view (walk, gallop charge, funny run, shield dome, plates, weak-point stagger; the same variants the `jug` console command selects). The specimen stands on a pedestal 25 m ahead of the mech, combat frozen.
- **Orbit camera:** reuse `ShowroomCamera` (orbit, zoom, refocus F, auto-rotate) on the Sandbox camera while Review is open (`runner.CameraFree`), the same hand-off the free cam uses.
- **Compare:** slot B places a second specimen 18 m to the side: another unit, the Elite variant, or the same unit under a different look profile (look swap is global, so compare-by-look alternates on a key rather than side by side).
- **Live mode:** "Spawn live" drops one real unit with `LabSpawner` (count 1) in front of the pedestal, combat on for the fight; Possess (P) drives it to trigger its real attacks. No new sim hook.
- **Report:** F2 context adds `review: {unit, elite, clip, time, speed, turn, look}`; a "Shot" button saves to `feedback/human/lab/shots/` as the Showroom does.

### Shader looks (Look tab, G4)

- **Pick:** a dropdown over `LookProfile.Menu` (the same entries and Loc names as Settings), calling `LookProfile.PickMenu` without saving PlayerPrefs (a Sandbox pick must not change kr0's game setting: use `SetShader` and `SetStyle`).
- **Tweak:** sliders for every tunable with its clamp (`SetCelValue`, `SetFlatValue`, `SetFacadeValue`, `SetLineWeight`, `SetStateFleet`, `SetKitWalls`, night `Fixed` blend), and the A/B switches folded under "Switches" (`LookProfile.Names` plus the by-name ones). A "Reset to look new" button (`SetAll(true)`).
- **Save as a look profile:** new partial `LookProfile.Snapshot.cs`: `Capture()` returns a plain serialisable object (shader, style, every tunable, every switch); `Apply(snapshot)` sets them and raises `Changed` once. Files: `feedback/human/sandbox/looks/<name>.json`. The look profile is view only: no protocol, no golden.
- **Choose what ships:** one data file, `unity/Assets/Hardlight/Resources/Looks/shipped-looks.json`: an ordered list of entries `{ id, name, look, style, profile (optional snapshot of tunables) }` and `default`. `LookProfile.Menu` is built from it at load (the code table stays as the fallback and the test oracle); an entry with a profile applies its tunables when picked in Settings. The Look tab has a Ship checkbox per entry and Up/Down order; Save writes the file (Editor only). `npm test` gains a node check: the JSON parses, ids are unique, the default is in the list, every entry has a Loc name. **The default entry is GDD-D276** (Flat Kit Bold): the Sandbox can show a "propose as default" button that writes a question to `review/questions.json`, never the default itself.

### Tuning profiles (Tune > Profiles, G5)

- **Profile v2** (replaces `LabPreset`, `LabSession.cs:14-19`): `{ name, note, build, protocol, base: "defaults", rulesHash, values: [{key, value}] }` with only the keys that differ from the game's defaults; `alert` and `wavesOn` leave (they are start state, not tuning). Old presets load (unknown fields are ignored; `level` dropped).
- **Where:** `feedback/human/sandbox/tuning/<name>.json` (move `feedback/human/lab/presets/` there with `git mv`, docs:renames in the same commit); each save still appends the sweep row to `tuning-runs/lab-presets.jsonl` (source `sandbox`).
- **Diff:** vs the game's defaults (every changed key: group, default, value, delta %, LIVE or SPAWNS tag, source symbol) and vs another profile (two-column). **Export:** the profile JSON plus a markdown table to the clipboard for a desk note or a plan.
- **Load in the game:** a console `tune profile <name>` in the Latest Game reads the same file and sets the next raid's `Rules` and `Tune` (the existing `tune` path, `HlMoveTune.TrySet`), so kr0 can play a profile in the real flow; it marks the campaign as `SoloRules` does today (TDD-D50).

### "Apply to game" (exactly)

1. Tune > Profiles > **Apply to game...** opens a confirmation card listing every change: key, `HlTune.X` or `RulesProfile.X` or `Parts[id].Field`, old, new, and the cost: "protocol bump, golden re-record, every default raid's hash moves". Buttons: **Write apply request** and Cancel. Nothing else writes source.
2. Confirm writes `tuning-runs/apply/<yyyy-mm-dd>-<name>.json`: `{ profile, build, protocol, rulesHash, changes: [{ key, file, symbol, old, new, literal: true|false }], requestedBy: "kr0 (Sandbox)" }`. `literal: false` marks a default that is an expression (e.g. `DroneSpeed = 2.4f * SpeedK`, `PileMult(Grade)`), which the tool will not rewrite.
3. `npm run tune:apply -- <request> [--dry]` (new, `tools/tune/apply.mjs`, node, no Unity): checks the request (the build's current defaults still equal `old`), rewrites each literal in `unity/Assets/Hardlight/Sim/HlTune.cs`, the `RulesProfile` defaults in Core, or the `Parts.All` initializer, and prints the expression keys for a human edit. `--dry` prints the diff only.
4. Landing is a **Full crew slice** run by a thread when kr0 says "apply tuning <name>": `npm run reserve` (protocol bump), move every `HlBuild.Protocol` pin (Known issues on BOARD), re-record the goldens in their own commit with the request named in the comment, `npm run simtest`, scoped `utest --changed`, a sweep row with source `sandbox-apply`, a line in `tuning-runs/README.md`, and game-feel on the change. A request that touches economy numbers (scrap, prices, part costs) also runs exploit-hunter.
5. The Sandbox never edits `.cs` files during Play (it would trigger a recompile mid-session) and never commits.

### Garage item editor (Tune > Garage, G6)

- **Today, no seam needed:** list `Parts.All` by slot; **Fit** any part at Mk I to III on the Sandbox mech (`Raid.DevSetLoadout` with a loadout copy, as `PushLive` does); show the derived numbers before and after (armour, speed, heat, weight, ability cooldown); "fit starter" resets. Text (name, desc, verb) shown read-only with word counts against `lore/style.md` (item description at most 30 words); "Propose text" writes a draft to `content/text/_proposed/` for the lore-writer and kr0.
- **After seam S8b and S8c:** part stats (`Cost`, `Power`, `Armor`, `Speed`, `Weight`, `Heat`, `Turn`, `Torso`, `DashMul`, `DashHeat`) and weapon numbers (`Shotgun*`, `Buster*`, `Plasma*`, `Rail*`, `Winch*`, `Mortar*`, `Vent*`, `Nanite*`) become sliders that push live; their values persist in the tuning profile (keys `part.<id>.<Field>` and the weapon field names) and ship through Apply.

### Power editor (Tune > Powers, G6)

- **Today:** list Blackout, Trace (R), Decoy, Supply with cost by Mk (`Bandwidth.Cost`) and the Uplink discount; **Cast** buttons at the aim through the dev cast path, a Bandwidth fill/empty button (dev `bandwidth`), and the hand on the mech (`Loadout.Hand`).
- **After seam S8a:** each power's numbers (`BlackoutCost`, `BlackoutRadius`, `BlackoutTime`, `PingCost`, `PingTime`, `PingDmg`, `DecoyCost`, `DecoyTime`, `DecoyRange`, `SupplyCost`, `BwStart`, `BwRegen`, `BwRegenDelay`, `VisionDrain`, `MapDrain`, `TraceRadius`, `TraceHold`) are live sliders, in the profile, shipped through Apply.

### The seams (why S8 is Full crew)

Live editing of power and item numbers needs them to be per-raid data, the way `HlMoveTune` already is (TDD-D28, D41: one home, hashed only when not the default, carried in Setup and InputLog). Each seam moves a block of `HlTune` constants into `HlMoveTune` fields (default = the constant, so default raids hash as before and no golden moves), switches the reading sites from `HlTune.X` to `raid.Move.X`, adds the keys to `LabKnobs`, and bumps the protocol (the wire field count and `WireHash` change, `HlMoveTune.cs:76-103`). Part stats need a per-raid parts override (a `PartsTune` beside `RulesProfile`, consulted where the loadout's stats are derived), hashed only when not default. These touch `Sim/`, `Net/` wire and Core: Full crew, exploit-hunter in plan mode, `hardlight-tdd.md` section 2 and the "Constants still const" risk row updated.

## (e) Slices in build order

Each is one implementer pass. Tests: Sandbox and Lab classes run in the fast Unity tier (`npm run utest -- --changed`); pure node tools in `npm test`; sim seams in `npm run simtest`.

| # | Slice | Claimed files | Tests | Track | Goals |
| --- | --- | --- | --- | --- | --- |
| **1** | **Consistent start state, combat frozen by default, screen cleanup.** `SandboxStart` (pure) drives `Begin`/`Adopt`; god resets to on; combat frozen on every load, restart and R; top bar shows map ▸ mission ▸ Alert and state chips; "Tuning 1/5" renamed Alert (also in F2 context `alert`); Sound row leaves the tabs; God and Run control move to the top bar; stale Tuning texts fixed (no "Hardlight Lab", load status true), LIVE/SPAWNS tag on each slider; strip says "combat FROZEN: F5 starts it" and drops F9; Tools garage text honest; `hardlight.md` Sandbox section rewritten (keys, start state, First Light loads). | `unity/Assets/Sandbox/SandboxApp.cs`, `unity/Assets/Sandbox/SandboxMode.cs`, `unity/Assets/Sandbox/SandboxKeys.cs`, `unity/Assets/Sandbox/SandboxFeedback.cs`, `unity/Assets/Sandbox/Tests/SandboxTests.cs`, `design/prototypes/hardlight.md` (Sandbox section only) | EditMode: `StartState_IsTheSameForEveryWorldAndMission` (every `WorldKind` x every `MissionEntry`: combat off, god on, no freeze, no Watch, no free cam), `Playtest_IsCombatOnGodOff`, strip shows FROZEN when combat is off and no F9, feedback context has `alert`. `utest --changed`. | Quick fix (views and tool text, no Sim) | G1, part of G2 |
| 2 (built 2026-12-09, see Slice 2 notes) | **Play tab and level switching, one fly cam, one key table.** World and Mission merge into Play; top-bar next/previous map; SailOut under "Other scenes"; Inspect/Playtest button; Sandbox free cam is `LabFlyCam` (RMB look, wheel speed, Home to the mech); Showroom back key F6, screenshot F11. Fold in the playtester's report. | `unity/Assets/Sandbox/SandboxApp.cs`, `unity/Assets/Sandbox/SandboxCatalogue.cs`, `unity/Assets/Sandbox/SandboxKeys.cs`, `unity/Assets/Hardlight/Lab/LabFlyCam.cs`, `unity/Assets/Hardlight/Lab/ShowroomApp.cs`, `unity/Assets/Sandbox/Tests/SandboxTests.cs` | Next/previous cycles pickable Hardlight worlds only; Playtest/Inspect round trip; `LabToolScene.Wants` unchanged; Showroom keys test | Quick fix | G2, G7 |
| 3 | **Review tab: every mob, its clips, orbit, compare, live.** `LabAnim` gains Sniper, Tick, Bulwark, Juggernaut rigs and clips; new `SandboxReview` hosts specimens A and B on the Open Arena under the real look, `ShowroomCamera` orbit, Live spawn + possess, F2 review context. | `unity/Assets/Hardlight/Lab/LabAnim.cs`, `unity/Assets/Sandbox/SandboxReview.cs` (new), `unity/Assets/Sandbox/SandboxApp.cs` (tab hook only), `unity/Assets/Sandbox/SandboxFeedback.cs`, `unity/Assets/Hardlight/Tests/LabAnimTests.cs` (new or existing Lab test class), `unity/Assets/Sandbox/Tests/SandboxTests.cs` | Every `LabUnit` maps to a rig with at least one clip; `Hold`/`Step` exact for exact clips; compare places B apart; review context JSON shape | Quick fix (views); visual-critic capture pass optional | G3 |
| 4 (built 2026-12-09, see Slice 4 notes) | **Look tab and look profiles.** Dropdown, tunables, switches, save/load look profiles; `LookProfile.Snapshot.cs` capture/apply. No PlayerPrefs write from the Sandbox. | `unity/Assets/Hardlight/Runtime/Dressing/LookProfile.Snapshot.cs` (new partial), `unity/Assets/Sandbox/SandboxLook.cs` (new), `unity/Assets/Sandbox/SandboxApp.cs` (tab hook), `unity/Assets/Hardlight/Tests/LookProfileSnapshotTests.cs` (new) | Capture then Apply restores `Describe()` exactly; Apply raises `Changed` once; a Sandbox pick leaves `PlayerPrefs` `hl.shaderLook6` untouched | Quick fix (view only); tech-artist reviews the slider ranges | G4 |
| 5 (built 2026-12-09, see Slice 5 notes) | **Shipped looks as data.** `Resources/Looks/shipped-looks.json`; `LookProfile.Menu` from it (code table fallback); Settings dropdown reads it; Look tab Ship checkboxes, order, Save; "propose as default" writes a desk question; node check in `npm test`. | `unity/Assets/Hardlight/Runtime/Dressing/LookProfile.cs`, `unity/Assets/Hardlight/Resources/Looks/shipped-looks.json` (new), `unity/Assets/Sandbox/SandboxLook.cs`, the Settings Display dropdown file in `Runtime/Ui` (ask the QA thread first, it owns `Runtime/Ui/*`), `tests/looks/shipped-looks-check.mjs` (new), `unity/Assets/Hardlight/Tests/LookProfileSnapshotTests.cs` | Menu from data equals the code table for today's file; a missing file falls back; node check (ids unique, default listed, Loc name per entry) | Full crew (touches the shipped Settings menu and a data contract): reviewer, tech-artist | G4 |
| 6 (built 2026-12-09, see Slice 6 notes) | **Tuning profiles v2.** Profile format, move presets to `feedback/human/sandbox/tuning/`, diff vs defaults and vs a profile, export, Tune tab split out of `SandboxApp` (Numbers, Profiles); console `tune profile <name>` in the game. | `unity/Assets/Hardlight/Lab/LabSession.cs`, `unity/Assets/Sandbox/SandboxTune.cs` (new), `unity/Assets/Sandbox/SandboxApp.cs` (tab hook), the `DevConsole` partial that holds `tune` (`unity/Assets/Hardlight/Dev/`), `tests/tuning/lab-presets-check.mjs`, `unity/Assets/Sandbox/Tests/SandboxTests.cs` | Round trip; old preset loads; diff lists exactly the changed knobs with defaults; `tune profile` sets the next raid's tune and marks the campaign `SoloRules` | Quick fix (tools); one Dev console file | G5 |
| 7 (built 2026-12-09, see Slice 7 notes) | **Apply to game.** Confirm card, request file, `npm run tune:apply` (dry and write) for literals in `HlTune.cs`, the `RulesProfile` defaults and `Parts.All`; README section in `tuning-runs/README.md`. | `unity/Assets/Sandbox/SandboxApply.cs` (new), `tools/tune/apply.mjs` (new), `tests/tune/apply-check.mjs` (new), `package.json` (script), `tuning-runs/README.md` (one section), `INDEX.md` (new tool row) | Node: rewrites a literal, refuses an expression, refuses a stale `old`, dry run writes nothing; EditMode: request JSON lists every changed knob with file and symbol | Quick fix for the tool; every real apply is its own Full crew landing (protocol bump, goldens, game-feel) | G5 |
| 8a | **Seam: Netsight power numbers per raid.** Power costs, radii, times and Bandwidth pacing move into `HlMoveTune` fields; readers switch; `LabKnobs` "Powers" group; protocol bump. | `unity/Assets/Hardlight/Sim/HlMoveTune.cs`, `unity/Assets/Hardlight/Sim/Bandwidth.cs`, the `Raid` partials that read the power constants, `unity/Assets/Hardlight/Lab/LabKnobs.cs`, `unity/Assets/Hardlight/Tests/HardlightTuneDataTests.cs`, `HlBuild.cs` protocol line (via `npm run reserve`) | Defaults equal the constants (no golden moves); each changed field moves the hash; Setup round-trips; live push equals a rebuild | Full crew (Sim, Net wire), exploit-hunter plan mode | G6 |
| 8b | **Seam: weapon and item numbers per raid.** Same pattern for shotgun, buster, plasma, rail, winch, mortar, vent, nanite. | as 8a with the weapon `Raid` partials | as 8a | Full crew | G6 |
| 8c | **Seam: part stats override per raid** (`PartsTune` beside `RulesProfile`, hashed only when not default). | Core loadout stat derivation, `Sim` raid setup, Net Setup, tests | as 8a; a default `PartsTune` hashes like none | Full crew, exploit-hunter (economy) | G6 |
| 9 | **Garage and Powers editors.** Tune > Garage (fit any part at any Mk, derived stats, text with word counts, propose text; sliders once 8b/8c land) and Tune > Powers (cast, Bandwidth, costs; sliders once 8a lands). | `unity/Assets/Sandbox/SandboxGarage.cs` (new), `unity/Assets/Sandbox/SandboxPowers.cs` (new), `unity/Assets/Sandbox/SandboxTune.cs`, `unity/Assets/Sandbox/Tests/SandboxTests.cs` | Fit sets the loadout through `DevSetLoadout` and keeps armour fraction; cast spends Bandwidth through the game path; propose text writes a draft with lore ids empty for the lore-writer | Quick fix (views) | G6 |

Order: 1, 2, then 3, 4, 6 in any order (independent files except the one-line tab hooks in `SandboxApp.cs`; run them one after another, not in parallel, because of that hook), then 5 and 7, then 8a to 8c only on kr0's yes (question 6), then 9. Slices 1 to 7 move no golden and bump no protocol.

## Slice 2 notes (implementer, 2026-12-09)

Built: Play tab (World and Mission merged: maps, the missions the loaded map hosts with greyed reasons, Alert, Open Arena cover, Restart, Inspect/Playtest, run control, "Other scenes (leave the Sandbox)" last); top-bar previous and next map (`SandboxCatalogue.Step`, pickable Hardlight maps only); a new map always starts as Walk (`MissionForNewMap`); `SandboxSetup` saved before any scene leave and restored in `SandboxApp.Awake` (world, mission, alert, playtest, tab, changed sliders; a static, cleared at Play start); a "Loading <map>..." card drawn for a frame before every map, mission and scene load; Warden status and Play tab say what happens per map (`WardenNote`); the left panel ends above the HUD's bottom-left vitals and power tiles (`SandboxLayout`, from `HlHud.VitalsBottom + VitalsH`), the slider column starts at 260 px of 1080 and can be hidden; the key strip wraps into whole-entry lines (150 characters) and "P back" shows once; the Sandbox free cam is `LabFlyCam` with a `HomePose` (12 m behind, 8 m above the mech); Showroom: back on F6 (F10 too), screenshot F11; spawn: an aim spawn under 4 m goes ahead, the chase camera turns to the new mob, the status names it and its distance.

Playtest findings fixed: 1 (setup kept, no mission carry-over), 6 (panels vs HUD, layout; long knob labels not touched), 7 (strip fits, one P, Showroom keys), 8 (spawn framing and distance; the boss card is the HUD), 9 (free cam start), 10 (one "Walk only" line on the arenas, spec text, a First Light that loads), 11 (loading card), 2 in part (Warden says what it does per map). Not in slice 2 (later slices): 3 below, 4 (Review and Look tabs, slices 3 to 5), 5 (presets folder, slice 6), 12, 13 (the Neon ad kit hint; not done).

Game-side gaps (no switch exists, so none was added; the Sandbox only calls the game's entry points):
- Walk is the loaded map's own raid asleep (`Dev.Freeze`, waves off). The game has no flag for "no objectives", "no comms" or "hide the objectives box", so Foundry Convoy Walk still shows DEPOT/TRUCK and HOLD E, Dao's radio ("Stay close. The truck only rolls with you.") and First Light shows GET IN THE ZONE; the arenas still run the alert timer, STAMP PENDING and GET READY. A real fix is a `RaidSpec`/Dev flag for a quiet Walk (Sim, Full crew).
- Starting Bandwidth differs by map (100 Open Arena, 59 Arena, 55 to 65 Foundry maps, 53 Undercity: the map's own start). `Dev.InfBandwidth` exists but would change what Netsight costs, so Walk leaves it alone.
- Warden on the Foundry kit maps lands the mech on a bare grey slab 40 m from the extract (a map-data matter at `ExtractX - 40`); the Undercity has no Warden skip (it is the Uplink with the Warden boss). Both are said in the status and the Play tab; no mission is greyed.
- The boss name card (Juggernaut, Warden) covers a third of the screen on spawn: HUD, `BossBanner`. Not changed.
- The left panel (top left) still covers the scrap plate and the comms card when open (the HUD's top-left column); Play hides the panel with F6.
- Unverified without Unity: everything compiles by reading only; IMGUI layout, the fly camera hand-off (cursor lock with RMB) and the load-card frame order need a play check.

## Slice 4 notes (implementer, 2026-12-09)

Built: Look tab (`SandboxLook.cs`): the ten `LookProfile.Menu` rows as selectable rows worded by the Settings Loc keys, picked with `SetShader`/`SetStyle` only (no PlayerPrefs); sliders for every console tunable with the console's clamp and a reset per row (flatsteps, flatshadow, flatgrade, celband, celline, celenemy, facadefade, sodium, roofvariety, grime, lineweight, statefleet), night mode buttons plus the fixed blend slider, kitwalls toggle, "look new" reset, the 50 A/B switches folded; A/B compare (Set A, Set B, Swap, whole-look snapshots, no key); look profiles as JSON in `Application.persistentDataPath/sandbox/looks/` (Save, Load, Delete with a confirm, Export to `tuning-runs/looks/` in the Editor only); "Save into a game look slot" (1 to 3) calls `LookProfile.SaveSlot` and is labelled as writing PlayerPrefs. `LookProfile.Snapshot.cs`: `LookSnapshot`, `Capture()`, `Apply(snapshot)` (one `Changed`, values clamped, unknown switches skipped), `ToJson`/`TryFromJson`. Not in slice 4: the Ship list and the shipped-looks data file (slice 5), the "Reset to look new" is `SetAll(true)` so it also resets switches.
- Unverified without Unity: compile (read only), IMGUI layout of the tab, that the raid's look follows `LookProfile.Changed` in the Sandbox scene, the new EditMode tests (`LookProfileSnapshotTests`, three `Look_*` tests in `SandboxTests`).

## Slice 5 notes (implementer, 2026-12-09)

Built: `unity/Assets/Hardlight/Resources/Looks/shipped-looks.json` (version 1; `looks`: `id`, `name` (Loc key), `look`, `style` (enum names), `hidden`; `defaultLook`), today exactly the ten code entries in today's order, none hidden, default `flatkit-bold`. `LookProfile.cs`: the old `Menu` table is now `CodeMenu` (with `CodeMenuIds`), the fallback and test oracle; `Menu` is a property (the shipped entries not hidden, or `CodeMenu`); `MenuKey(i)` and `MenuId(i)` give an entry's Loc key and id, so a reordered or hidden list keeps each look's own words; `InMenu`; `Saved` and `SavedStyle` fall back to the default when the saved pick is a look the list hides. `LoadShipped()` reads the file once at runtime (BeforeSceneLoad hook `BootShipped`, which also moves a hidden pick to the default, and on `SettingsScreen.Build` and the Sandbox Look tab); `UseShipped`/`UseShippedJson` (the Sandbox's Apply, the tests), `ValidateShipped` (the same rules as the node check), `MoveShipped`, `SetShippedHidden` (refuses the default). No static initialiser reads the file or another partial's statics. A bad file (bad JSON, version, duplicate id, missing Loc name, unknown look or style, two shipped entries with one look, a default that is missing, hidden or not `DefaultShader`/`DefaultStyle`) is refused whole and the code table stays, with a warning. `SettingsScreen`: `Shaders` and `Profiles` are sized in `Build` (no field initialiser reads `LookProfile`), entries worded by `MenuKey`. Sandbox Look tab: SHIP LIST (folded): a Ship checkbox per entry (the default greyed), Up/Dn, Apply (this run), Save (Editor only, writes the file and reimports it), Revert, and Propose per entry, which appends an open question `q-default-look-<id>-<date>` to `review/questions.json` (never the default itself; plan question 8). `tests/looks/shipped-looks-check.mjs` in `npm test`. Not built: the plan's optional per-entry `profile` (tunables applied on a Settings pick); no entry needs one yet.
- Follow-up outside this slice's claim: `HlGame.cs` line ~496 (the Y toast) still words entry i as `"set.look" + i`; with today's file it is the same, but once a look is hidden or moved it should read `Loc.T(LookProfile.MenuKey(i))`.
- Unverified without Unity: compile (read only), the four new EditMode tests in `LookProfileSnapshotTests`, the Ship list's IMGUI layout, `AssetDatabase.ImportAsset` after Save, and the player build's BeforeSceneLoad load.

## Playtester report

A playtester is evaluating the current Sandbox in Unity now. Its findings fold into slice 2 (or a slice 1 fix pass if one hits the start state); anything that contradicts this evaluation updates section (a).

## Questions for kr0

1. **Combat frozen also on every restart and mission change, not only the first load?** Recommended: yes, always frozen at start; F5 once to fight; PLAYTEST starts it running.
2. **God on in the inspect state, off in PLAYTEST?** Recommended: yes.
3. **"Update game with tuning": the Sandbox writes a confirmed apply request, and a crew thread lands it (protocol bump, goldens, game-feel), rather than the Sandbox editing C# while you play?** Recommended: the request; editing code in Play forces a recompile and skips the review.
4. **Profiles live in `feedback/human/sandbox/{tuning,looks}/`, and the old `feedback/human/lab/presets/` moves there?** Recommended: yes.
5. **Mob and animation review moves into the Sandbox (real game look); the Showroom stays for meshes and kit parts?** Recommended: yes; the Showroom's animation list later points to the Sandbox.
6. **Make Netsight power, weapon and part numbers per-raid data so they can be edited live (three Full crew slices, a protocol bump each, no golden moves)?** Recommended: yes, after slices 1 to 7.
7. **Item and power text edited in the Sandbox goes to `content/text/_proposed/` for the lore-writer and you, never straight into the game?** Recommended: yes.
8. **Shipped looks: the Sandbox may add, hide and order Settings looks (view only), but a new default look stays your call on the desk (GDD-D276)?** Recommended: yes.
9. **Tweaking the Flat Kit pack's own material parameters (third-party shaders) is out of scope; the Look tab edits our tunables only?** Recommended: yes, for now.
10. **Drop the 2026-12-02 plan's "game garage over the Sandbox with a dev bank" in favour of Tune > Garage (fit any part live)?** Recommended: yes; the real garage stays in the Latest Game.

## Out of scope

Co-op in the Sandbox; SailOut code; new GDD rules; new packages; porting the Sandbox panel to UI Toolkit (IMGUI `LabUi` stays, one style). Ideas outside the task (none yet) go to `design/proposals.md`.

## Slice 6 notes (implementer, 2026-12-09)

Built: Tune tab (renamed from Tuning; `SandboxTune.cs`) with sub-tabs Numbers, Profiles, and Garage and Powers placeholders ("coming in slice 9"); the slider column stays in `SandboxApp` and shows while Numbers is open. Profiles per the playtest (qa 2026-12-09 finding 5), which changes the plan text above: a save writes only to `Application.persistentDataPath/sandbox/tuning/<name>.json` (`LabPaths.ScratchProfiles`), never under `feedback/` (`LabSession.SaveProfile` throws on any path with a `feedback` folder), and appends no sweep row. Editor-only buttons: Export (copies to `tuning-runs/profiles/`) and Log sweep row (appends to `tuning-runs/lab-presets.jsonl`, source `sandbox`). The old `feedback/human/lab/presets/` still lists (read only, "legacy") and loads; the checked-in exports list as "repo". Delete asks a second click and only touches scratch files. Profile = `LabPreset` with new fields (created, alert, playtest, note, build, protocol, rulesHash); `wavesOn` and `level` stay for old presets and are not read by a profile load. Diff (default -> value, LIVE or SPAWNS), Compare (now vs a profile), diff table to the clipboard. `LabSession.LoadProfile` resets the knobs, loads the values and bumps `Rev`, so `PushLive` sends them into the running raid and every new raid until reset. Console: `tune profile NAME` (scratch, `tuning-runs/profiles/`, legacy; `none` clears) sets `run.Rules` and `run.Tune` through `DevConsole.ApplyProfile`, same `SoloRules` taint as `tune`. The Dev assembly does not reference Lab, so it reads the two JSON fields itself.

Not built (later): Apply to game (slice 7), a Tune "Export markdown to a desk note" beyond the clipboard table. Unverified (no Unity here): everything compiles only by reading; the EditMode tests (SandboxTests Profile_, OldPresetFormat_, Diff_, Compare_, SaveGoes...; DevConsoleTests Solo_TuneProfile_) have not run. `tests/tuning/lab-presets-check.mjs` passes.

## Slice 7 notes (implementer, 2026-12-09)

Built: `SandboxApply.cs` (pure: `SourceOf(knob)`, `Changes(session)`, `RequestJson`, `Write`), an "Apply to game..." card in Tune > Profiles (`SandboxTune.DrawApply`: each change as `key  file: symbol  old -> new`, the cost line, Cancel, Write request (Editor only)), `tools/tune/apply.mjs` (`npm run tune:apply`), `tests/tune/apply-check.mjs` in the `npm test` chain, a README section in `tuning-runs/README.md`. Differs from the plan text: the request has `name` (not `profile`), no `literal` flag (the tool decides from the source; a `manual` symbol marks knobs known to have no literal), `requestedBy` kept. Knob to symbol: an `HlMoveTune` field maps to `HlTune.<same name>` in `HlTune.cs` (HlMoveTune defaults read the constant), a `RulesProfile` field to `RulesProfile.<name>` in `Core/Profile/RulesProfile.cs`; manual up front: AirDash, every `WaveN.Col` cell, `PileMult*` and `PileKnock*` (methods per grade). The tool also lists as manual any symbol whose default is an expression (for example `DroneSpeed`, `WalkerSpeed`, `WalkerEngage`, `DroneSight`, `DroneRange`, `LegTurn`, `PileReach`, `WalkerChargeSpeed`). `Parts.All` is not wired (no Garage knobs until slice 9 and the seams). Unverified (no Unity here): the C# compiles only by reading; `SandboxTests` Apply_ tests have not run.
