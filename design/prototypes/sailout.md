# SailOut prototype spec

Started 2026-11-29 · for kr0 · A prototype of Metr0niks next to Hardlight (kr0, 2026-11-29). Step 1 explores kr0's Asset Store library for a new look: Daelonik's Neon City world with Neon Ads, toon shading from Flat Kit, and the FRAME pack's mech. Not a build of the GDD's rules yet: no combat, no raid, no Netsight. Technical design: [sailout-tdd.md](sailout-tdd.md). Packs and how to restore them: `unity/Assets/SailOut/SOURCES.md`.

**Neon Undercity (2026-11-30, kr0: "remake undercity but with our new assets").** Level 1 is Hardlight's own Undercity map (`undercity.json` through Hardlight's engine-free generator, read only): the streets, avenue, transit deck, podium and mound are the game's voxels meshed as one walkable ground at night tones; every building lot (and every big filler box) is a Neon premade building fitted to the lot; street faces carry Neon Ads. Built by Metr0niks/SailOut/Build Neon Undercity (`Editor/SoUndercity.cs`). Dressing pass (2026-11-30): wet asphalt streets, 192 coloured street lights, parked cars and two lanes of flying traffic per street, screens along the transit deck, the hospital and vault tower as Neon buildings, and at the Uplink a giant hologram, a pink light and six sky beams. Each building type is baked to one mesh (3 to 35 fps in the Editor); the packs' own lights and cable lines are off. Round 2 (kr0: streets, light, life, High City vertical play): moving traffic (`SoTraffic`: two ground and two air lanes per street, air lanes over the cross streets), glowing kerb lines, dashed centre lines and zebra crossings, stronger street lights plus a coloured light at most signs and a brighter level grade, and a High City route: a sky-bridge ramp off the middle street and floating islands climbing toward the podium, joined by bridges (walkable; the steep steps take a jump, now about 8 m). Performance pass (2026-11-30): buildings draw near / far (the pack's low LODs) / a lit-window box, the far clip is 700 m, half the lamps carry a light, ads and lamp poles are baked: street level 24,000 draws and 17 M triangles down to 6,300 and 4.3 M, 2,700 from above. Lore ads (2026-11-30): about two screens in three show ASSET-107 (art-director drafts in review: State, megacorp and Krew propaganda from `lore/propaganda.md`, `unity/Assets/SailOut/Ads/`), lit in their own glow colour; the Uplink hologram is the State's eye. Open: the podium slab and deck are still the game's plain voxel shapes; buildings are stretched to fit lots (at most a third in height). **Status (2026-11-29, evening).** All four Neon City packs are in kr0's My Assets and imported with Daelonik's URP add-ons; the level list holds 14 levels: Neon City 1 to 3, Neon Buildings, Neon High City, Neon Underground, the two pack showrooms, the Neon Ads street and catalogue, and four galleries (city basics, deco, premade, Neon Ads). L swaps Flat Kit toon and the packs' own URP Lit (glowing materials stay Lit). Level scenes are generated and not in git. **Earlier (2026-11-29).** Steps 1 and 2 built in the Editor: the Neon Ads demo street in URP, Flat Kit toon shading on the mech and the plain pack materials, a free cam and a drivable Frame_M_BW, T to swap, controls always on screen. **Open:** the Neon City packs are not in kr0's My Assets yet (the bundle is a 1 MB pointer; each of its four packs must be added from the bundle's store page), so the demo street's buildings and floor are missing and a flat toon street plane stands in.

## Uplink run (2026-11-30)

`unity/Assets/SailOut/Scenes/SailOutUplink.unity` (kr0: "play uplink in the new SailOut Undercity, no monsters"): the Neon Undercity alone with `SoUplinkMission`. The 3 relays sit on the game's own relay spots (cyan beams; hold E within 12 m to splice); then the Uplink terminal on the podium opens (pink beam; hold E to start the hack). For 60 s every screen within 220 m of the terminal flickers and cuts to Krew pirate content (ASSET-107 Krew ads), more often as the hack climbs, and the zone's lights stutter; then UPL1NK TAKEN and every screen there stays Krew. R runs it again. A ring of 14 big State and megacorp screens on poles round the fight floor carries the takeover. No enemies, no rules from Hardlight's Sim.

## What it is

| Item | Fact |
| --- | --- |
| Scene | `unity/Assets/SailOut/Scenes/SailOutLab.unity` (Metr0niks/SailOut/Play SailOutLab; Play SailOut Uplink for the run) holds the mech, cameras, post and level list; each level is its own scene in `Levels/`, loaded additively (number keys 1 to 9). All built by Metr0niks/SailOut/Build Scene. Editor only, not in Build Settings |
| Levels | Every demo scene in the Daelonik packs (found by search, so the Neon City packs join when imported), the Neon Ads street, the Neon Ads catalogue (the pack's showroom), and the Gallery: an empty floor with every pack prefab in labelled rows by folder. The mech lands under the demo camera's spot, or hovers when nothing is below |
| Stack | Unity 6000.6.5f1, URP 17.6 (the packs agree on URP: Flat Kit ships URP, Neon Ads' shaders are swapped to a URP stand-in), Input System, IMGUI HUD |
| Look | SailOut's own URP asset (a copy of Flat Kit's example: per-object outline feature), Flat Kit Stylized Surface (one cel band, pink rim on the mech), the ads as emissive screens with bloom, violet moon, violet fog, gradient night sky |
| Unit | The FRAME mech scaled to **4 m** (kr0 2026-11-30); walk and run keep the clips' speeds at that scale, flight keeps full speed |
| Who plays it | kr0, in the Editor |

## Tools (2026-11-30)

Three tools, all in `unity/Assets/SailOut/Runtime`, wired into the rig by `SoSceneBuilder.Build()` (SoMenu, SoFeedback, SoConsole) and styled like the HUD and Hardlight's paper panels (`SoUi`). While any of them is open `SoInput.Blocked` is true: SoDirector stops the mech reading keys, the free cam, level keys, L and R skip their input.

- **Pause menu (Esc)**, laid out like Hardlight's pause: PAUSED card with RESUME, LEVELS (pick any level), LOOK (lit / toon), SETTINGS (mouse speed, invert Y, field of view, volume, VSync, fullscreen, resolution; kept in PlayerPrefs `so.*`), SEND FEEDBACK, QUIT TO DESKTOP (asks once; stops Play in the Editor); a yellow where-you-are note; CONTROLS from the HUD's own key list plus the tool keys. Esc pauses time and frees the mouse; Esc again, or RESUME, closes it (inside LEVELS or SETTINGS it goes back one step).
- **Feedback (F2, a typed ?, or the menu)**: the shared feedback modal (`unity/Assets/Feedback`, kr0 2026-12-01; `SoFeedback` is now its registrar). It grabs the frame first (HUD in, tool overlays out while `FeedbackModal.Capturing`), then the card: the shot with an include toggle and pen marks (pink, cyan, yellow, CLEAR MARKS), a kind (look, level, mech, bug, idea) and a note (500 characters). SEND posts to the feedback intake (Firestore by default; queued in the outbox when offline) as game `sailout`, with the level, look, free cam, camera and mech pose and fps as context, so it lands in `feedback/human/web/` and on the Review Desk, routed by `feedback/routes.json`. The console's `feedback [kind] <note>` and `shot` send the same way without the card. Items saved locally before stay readable with `npm run sailout:feedback`.
- **Dev console (backquote)**: IMGUI overlay, always-on autocomplete: the matching commands, or the arguments of the command being typed (level names, lit/toon, on/off, component and field names), list under the input; Tab completes and cycles, Shift+Tab goes back, Up and Down walk the history, Enter runs, Esc or backquote closes. Errors and warnings from the Unity log show in it too. Commands: `help [cmd]`, `clear`, `quit`, `menu`, `levels`, `level <name|index>`, `look lit|toon`, `pos`, `tp <x y z>` / `tp <x z>` (lands on the ground) / `tp spawn`, `fly`, `freecam on|off`, `timescale <x>`, `fps on|off` (fps, ms, draws, triangles in the Editor), `traffic on|off`, `fog on|off`, `lights shadows on|off` / `lights on|off`, `shot [note]`, `feedback [kind] <note>`, `fov`, `sens`, `uplink relays|start|win|reset` (`win` and `charge 1` also kill the boss), `boss kill|hp <n>|stagger|status` (the Juggernaut), and `get` / `set <Component.field> <value>` for any public field or property of a SailOut component (and Camera, Light) in the scene, such as `set SoMech.WalkSpeed 5`. Other scripts add commands with `[SoCommand("name", "help", Args = "on|off;@levels")]` on a static `string Name(string[] args)`, or `SoCmd.Register`.

- **Look Lab (K)**: the toon look's sliders in game (shade, rim and shine, sign glow, toon bloom, street light pools, Flat Kit outline and fog) and Flat Kit's own presets to try on the whole city; the mouse is free while it is open. Nothing saves by itself (kr0 2026-12-01): sliders and presets are a live preview, **Save look** keeps the sliders in `Rendering/SoToonProfile.asset`, **Revert** goes back to the saved look, **Reset to default** to the built-in look. Every Play start and every return to Edit mode loads the saved look. The asset's Inspector has the same three buttons. The default is dark, ink-outlined and neon: the kit's own colours and textures, a violet shadow side, a thin cyan rim, the street lights' real colours in soft pools, and bloom on the signs.

- **Live code reload (2026-12-01)**: Pipeline's MethodReload swaps a method's body in a running Play session with no domain reload. Tagged `[MethodReload]`: `SoMech.Update`, `SoBellE.Update`, `SoChaseCam.LateUpdate`, `SoDrone.Update`, `SoDrones.Update`, `SoMaintDroid.Update`. Edit one, save, then `unity command script.methodreload reload_editor <absolute path to the .cs>` (private members fine; no new fields, no new scripts, no `try`/`catch` or LINQ query syntax in the edited body), or Project Settings > Pipeline > Editor > Method Reload Interpreter Watch > Start Watching to apply on every save. It needs Project Settings > Pipeline > Runtime > Enable in Development & Profiled Builds, which adds the scripting define `ENABLE_RUNTIME_PIPELINE_DEV`: set it in your own Editor only, never commit ProjectSettings. Without it the tags do nothing. Script changes outside tagged methods still wait for Play to end (Preferences: recompile after finished playing).

- **Update banner (2026-12-01)**: while a SailOut scene plays, saving any `.cs` under `Assets/SailOut` or rebuilding a level shows "Update available · Shift+F6 to restart" at the top (F6 alone is the Sandbox panel since 2026-12-02). Shift+F6 stops Play, lets the deferred recompile run, plays the same scene again and puts Bell-E back where it stood (`Runtime/SoUpdate.cs`, `Editor/SoUpdateWatch.cs`).

## Juggernaut, the Uplink boss (U-1, 2026-12-02)

`SoJuggernaut` (rules in `SoJuggernautRules`, tests in `SailOut/Tests`): the GDD's Juggernaut at tuning 1, solo. The activation puts a red streak and a 9 m ring 18 m from the terminal, away from the pilot; it lands 8 s later (18 stomp within 9 m) and the zone's charge starts then; at 100% with it alive the run holds (CHARGED · KILL THE BOSS); Extract opens when it is dead. 450 health, phases at 2/3 and 1/3 (enraged), walk 6 / gallop 8.1 (cap 8.4 and the mech's run speed), charge (red lane), shield block every 12 s (9 enraged; every second a ricochet block, red plates, the saw's stopped shots spray back as 3 red bolts), chest core windows (1.5 s after a block, 1.8 s after a smash: double damage, armour ignored), ground smash, grab and throw of a drone, rubble hurl (tracking red rings that lock for the last 0.35 s), 2 called riot drones every 16 s (red tethers, at most 4, they die with it), shoulder bash (a 9.5 m ring round its feet). Armour 60%, light guns (Bell-E's saw) half again. A Perfect rocket lock that lands on it staggers it. Body: Hardlight's ASSET-048 r12 parts baked into `Enemies/so_juggernaut.prefab` (menu Metr0niks/SailOut/Build Juggernaut Prefab; Wire Juggernaut Into Uplink Scene), about 2.5 Bell-E heights. Not in SailOut: the pillar slam, the enraged tick packs (riot drones are the only State unit), Blackout and the camper rules.

## Controls

Always on screen top left; H hides them.

| Mech | | Free cam | |
| --- | --- | --- | --- |
| W A S D | walk, strafe, back up | W A S D | fly along the view |
| Shift | run | Q / E | down / up |
| Mouse | look around | Mouse | look around |
| Wheel | zoom | Shift / Ctrl | 4x / slow |
| Space | jump; climb while flying | Wheel | base speed |
| F | fly on and off | T | back to the mech |
| Ctrl | descend while flying | | |
| Left click | melee swing | | |
| T | free cam | | |
| 1 to 0, [ ] | switch level (list top right) | 1 to 0, [ ] | switch level |
| L | toon (the start look, "Current bright") or the packs' own lit look, lifted with a night sun and ambient so the two compare fairly | L | same |

Esc frees the mouse; a click grabs it again. Walk 2.7 m/s and run 12.6 m/s are the clips' own speeds, so the feet plant.

## Bell-E (2026-11-30)

The FRAME mech is named Bell-E and moves like the Breaker (feel numbers ported into `SoMech`; no Hardlight code is referenced).

| Key | Action |
| --- | --- |
| WASD | Walk (4.5 m/s) |
| Shift | Hold to run (8 m/s); pressed in the air: air dash |
| Q or Ctrl | Dash (Ctrl descends while flying) |
| Space | Jump; a second press in the air is a jet burst |
| Left mouse | Saw gun (hold) |
| Right mouse | Heavy weapon (hold): rocket salvo or artillery lob |
| X | Switch the heavy weapon |
| V | Melee swing (was left mouse) |
| B | Rebuild the target row ahead (it also rebuilds after a warp) |
| F, T, H, L, 1-0, [ ] | Unchanged |

Feel numbers: ground accel 0.4 s to top speed, braking 1.6x faster, air control 0.45x; dash 22 m/s for 0.4 s (8.8 m), cooldown 1.2 s, one flat air dash per airtime; jump 15 m/s, gravity 30, fall 1.5x, short hop 1.8x when Space is released; jet 17 m/s, 1.2 s cooldown, once per airtime (jump plus jet reaches about 5 m). The camera kicks and widens on dash, jump, landing and every shot (`SoChaseCam.Punch/Shake/Fov`).

Weapons (`SoBellE`): muzzles come from the model's bones (`Saw_barrel`, `Arty_barrel`) and its 16 rocket pods (a fired pod hides until the salvo reloads); shots are the pack's `BW_Saw_Bullet`, `BW_MRL_Roket` and `BW_Arty_Shell` prefabs, pooled, swept with sphere casts against the level. Saw: 12 shots/s, 150 m/s. Rockets: salvo of 4, 0.09 s apart, 2.4 s cooldown, 28 to 85 m/s, 5.5 m blast. Artillery: one ballistic lob onto the aim point, 3.2 s cooldown, 10 m blast. Explosions are pooled flashes (fire, sparks, light) that push `SoTarget` dummies and physics bodies. Aim is the camera centre; the mech turns to face it while firing. Animator clips used: Slide_* (dash), Jump_Idle_Fall_*, SAW_Shot, Arty_Shot_F/U, Melee_1. Scripted checks use the `TestMove/TestDash/TestJump` and `TestSaw/TestHeavy/TestSwitch/TestTargets` fields.

Bell-E, round 2 (2026-11-30): walk by default, Shift runs, Shift pressed while airborne is the air dash (Q or Ctrl is the ground dash). Clips from the pack: Walk/Run/strafe Start-loop-End (a stop plays its End clip and a new move cancels it), Idle_rot_L/R turn in place (camera more than 65 degrees off the body), Dodge_1_L/R and Slide_F/B for the ground dash, Fly_Dodge_L/R and Fly_F for the air dash, Jump_Idle_Fall Start/loop/End, SAW_Shot, Arty_Shot_F/U, Melee_1. Juice (`SoMoveFx`, adapted from Hardlight's feel code): dust plume and ring bursts, twin hot/cool dash streaks, jet plume, dash speed lines, footfall puffs/thumps synced to the stride clip, landing thump scaled by fall speed, squash and stretch, lens FOV spring, strafe roll lean, shake, and a short hold (hit-stop without touching Time.timeScale) on hard landings and explosion hits; procedural sounds. Bell-E follows the look switch through `SoMechLook` (toon copies in toon, the pack's own materials in lit) fed by `SoLook.OnLook`.
