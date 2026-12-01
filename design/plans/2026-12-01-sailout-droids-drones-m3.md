# SailOut: maintenance droids, Orb drones, M3 megablock row

Plan, 2026-12-01 · kr0's brief: "add repair pods and overdrive except we will use the maintenance orb from Protofactor's SCI FI ROBOTS PACK VOL 1. This bot will idle around the map or be broken. Players fix them by activating; once fixed players activate them to get repair or overdrive. TintBlue orb is repair, Army is overdrive. Once used the droids are used up. Add Orb_01 around the map as the drones of Hardlight Uplink. Continue building out the level, keeping the learnings so far. Make a plan and distribute to Sonnet agents." Also two F2 feedback items (2026-11-30): Bell-E's back gun as an ability, and the mech cannot walk under a billboard in the slums.

kr0 is playtesting in the same Editor while this is built: see Shared Editor below.

## The pack

SCI FI ROBOTS PACK VOL 1 (Protofactor, store 137467, kr0's My Assets). Only two folders are imported, into `unity/Assets/Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 1/Sci Fi Robots Vol 1/` (gitignored with the rest of `Assets/Protofactor/`, never committed):

- `Maintenance Orb/`: `SK_MaintenanceOrb.FBX`, prefabs `MaintenanceOrb_TintBlue` (repair) and `MaintenanceOrb_Army` (overdrive), `MaintenanceOrb_Controller`, clips Idle, IdleLookAround, FlyNormal, FlyCombat, Death, GetHit*, UsePliers1/2, UseWeldingDevice, UseScrewDriver, UseCircularSaw, UseElectronicHackingDevice, UseSandingDevice, UseWireCutters, IdleToPliersUp, PliersUpToIdle.
- `Orb 01/`: `SK_Orb_01.FBX`, `SM_Missile.FBX`, prefab `Orb_01`, `Orb_01_Controller`, its own clips.

The full package is in `~/.local/share/unity3d/Asset Store-5.x/PROTOFACTOR INC/3D ModelsCharactersRobots/` if more is needed (a .unitypackage is a tar.gz of guid folders; copy `asset`/`asset.meta` to `pathname`; never call `AssetDatabase.ImportPackage`, it hung the Editor). Their materials are Standard/URP Lit: run them through `SoMaterials` so toon and L work like every other pack material.

## Shared API (written by Claude, on disk now)

- `Runtime/SoHealth.cs`: Bell-E's armour. `SoHealth.Player`, `Max` 300, `Hp`, `Damage(amount, from)`, `Heal(amount)`, events `OnDamage`, `OnHeal`. Drones call Damage, a repair droid calls Heal.
- `Runtime/SoOverdrive.cs`: the game's Overclock pod as static multipliers: `Start(15)`, `On`, `Left`, `FireRate` (1.5), `Damage` (1.25), `Speed` (1, a hook). SoBellE multiplies its fire rate and damage by them.

## Workstreams (one Sonnet agent each; never touch another stream's files)

### A. Orb drones and Bell-E combat (agent "drones")

Files: new `Runtime/SoDrone.cs`, `Runtime/SoDrones.cs` (spawner/manager), `Runtime/SoHealth.cs` (may extend), `Runtime/SoBellE.cs`, `Runtime/SoHud.cs` (armour bar only), new `Editor/SoDronePrefab.cs` if needed.

- Orb_01 is Hardlight's Uplink drone. Read the GDD (`design/gdd.md`: the roster, drones, "First shots", Uplink raid; the Uplink has **no waves**: a steady stream plus splice responses, see memory) and copy the drone's rules in game metres: hover height, keep-away 2.5 m, strafe, shots and damage, health, hold fire 4 s after arriving. Uplink stream: a steady trickle that grows after each relay splice; a response burst at each splice; drones hunt the mech.
- Bell-E's saw, rockets and artillery damage drones (they already hit `SoTarget`; add drones). Multiply fire rate and damage by `SoOverdrive`.
- Drones shoot Bell-E through `SoHealth.Player.Damage`. Armour bar top left in the HUD (GDD Mission HUD: ARMOUR as an outlined bar), plus OVERDRIVE with seconds while on. At 0 armour: Bell-E is down, the Uplink run fails with a banner and R restarts (`SoUplinkMission` has R restart; add only a `Fail(string)` hook there if needed and say so).
- The Orb's own animations (fly, combat, hit, death) and its missile mesh for shots; juice like Hardlight (hit flash, death pop).
- Feedback item: Bell-E's back gun as an ability (kr0: "is there an animation available from frame project for the gun on the back of the mech? i want to be able to use that ability"). Look in `Assets/Frame_M_BW` for the back weapon's clips and wire it as an ability on a free key, listed in Bell-E's controls panel.
- Drones only in the Uplink run (`SoUplinkMission` present), and a console command `drones on|off|spawn <n>`.

### B. Maintenance droids: repair and overdrive (agent "droids")

Files: new `Runtime/SoMaintDroid.cs`, `Runtime/SoOverdrive.cs` (may extend), new `Editor/SoDroidPrefab.cs` if needed, `Runtime/SoMech.cs` (only the line that multiplies speed by `SoOverdrive.Speed`).

- Two kinds: **TintBlue = repair** (restores 40% of max armour, the game's Field repair), **Army = overdrive** (the game's Overclock: `SoOverdrive.Start(15)`).
- Each droid starts **broken** (slumped on the ground, sparks, Death or GetHit pose held, dim lights) or **idle** (floating and wandering slowly round its spot: Idle, IdleLookAround, FlyNormal). Broken ones must be **fixed** first: hold E within reach (same feel as the relays' hold in `SoUplinkMission`: ring progress, 2 s), the droid plays a Use* repair animation and rises. A fixed or idle droid is then **activated** with E: it flies to Bell-E, plays its tool animation (welding for repair, hacking device for overdrive), applies the effect, and is **used up** (powers down, sinks and fades, or flies off; never usable again this run).
- World label over each droid (REPAIR / OVERDRIVE, BROKEN: HOLD E TO FIX / E TO USE), the same paper style as the relay beacons; a toast when used. Mixed counts: about 2 repair to 1 overdrive.
- Console: `droids list|reset|fix`.
- Drones (stream A) never take a droid in this slice.

### C. Level: M3 megablock row and the billboard (agent "level")

Files: `Editor/SoRebuild.cs`, the plan `design/plans/2026-11-30-sailout-undercity-rebuild.md` (Progress), `Levels/` (generated).

- Build **M3, the megablock row** east of the avenue per the rebuild plan: NeonBuildings00's Buildings Decorative and Showroom (plaza, concert hall, big billboards), connected to the avenue with kit road and ground, traffic on its streets, readable as corporate. Keep every learning in `SoRebuild.cs`: lift whole subtrees with `Section`, merge per 80 m cell (LOD keep set, mirrored pieces flipped, open meshes back-faced), drop floating DECO props, no interiors, no underground, placed lights without shadows, the city floor, the reflection probe, ground and road from the kit. `M3()` calls `M2()` first, ends with `SoUplinkScene.Build()`.
- Add spots: `SoRebuild.DroidSpots()` (about 9 street or roof spots spread over slums, avenue and megablock row, each with kind repair or overdrive and broken or idle) and `SoRebuild.DroneSpots()` (about 8 spawn spots in the air over streets). Move one relay to the megablock plaza (keep 5 relays).
- Feedback: the mech cannot walk under the billboard at mech (1.24, 0, -15.7) in the slums. Find what blocks it (collider lower than the sign, or the sign's own collider) and give 4 m Bell-E (capsule about 4.5 m with the head) clearance: lift or trim the collider, don't shrink the mech.
- Check with the visual-critic method (free-cam captures, probes) before handing back; fix holes and floats it finds in M3.

### D. Wiring (Claude, after A to C)

`Editor/SoUplinkScene.cs` and `SoSceneBuilder.cs`: put droids and drones from the spots into the Uplink run; rebuild; play it; one review pass; push.

## Shared Editor (kr0 is playtesting)

- One Unity Editor (this worktree, `unity/`) is shared with kr0 and the other agents. Script compiles during Play are deferred to Play's end (EditorPrefs set).
- **Never** enter Play mode, open or build scenes, or call `AssetDatabase.Refresh` while `EditorApplication.isPlaying` is true: wait (poll every 30 s) until it is false. Hold `flock /tmp/claude-1000/so-editor.lock` for any eval sequence that opens scenes or plays. After a scene build, leave `Assets/SailOut/Scenes/SailOutUplink.unity` open (kr0 plays it).
- Agents A and B test in Play only briefly with the lock held, audio off, and stop Play before releasing it. Never lock the screen. Never start another Editor.
- Do not commit or push (three agents share one working tree): edit only your own files and list them in your report; Claude reviews, commits and pushes. Never touch `unity/Packages/*`, `unity/ProjectSettings/*` or any pack folder in git.
