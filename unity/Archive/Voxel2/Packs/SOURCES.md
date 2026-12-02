# Voxel2 pack sources

Voxel models by Max Parata (itch.io: maxparata, studio name monogon). Checked in so the exploration scene works from a clone. Each pack folder keeps the name and layout of the zip it came from. **Do not recolour, re-ink, remesh or edit any model or texture in these packs.** Import settings (scale, point filter) are applied by `Editor/Voxel2Import.cs` and change no file.

Date checked in: 2026-11-06 (kr0 decision).

## Licence status

Read from the itch.io pages on 2026-11-06 (the collection https://itch.io/c/8448883/metr0niks-voxel, curated by kr0nies, and each pack page below). The licence is the same on every page we use.

- **Asset licence: Creative Commons Attribution-NoDerivatives 4.0 International (CC BY-ND 4.0)** on every pack: the dystopian characters, Skinned Voxel Robot (Mecha01 Deluxe), Voxel Robots (Free, Extra Content and Dev Pack tiers) and Voxel Cyberpunk City. The Voxel Robots page also lists **Code licence: Mozilla Public License 2.0**, which covers `ToggleLights.cs` (kept) and the two scripts we removed.
- **Page text** (Voxel Robots and Cyberpunk City pages, and the characters page): "You can use it for any kind of project that you have (commercial or not): game, movies, sceneries, 3D printing etc..." and "My name (Max Parata) in your credits would be highly appreciated". The Mecha Deluxe page has no prose, only the licence field.
- **Attribution is required** by CC BY-ND itself, whatever the prose calls it. Use the credit line below wherever the models are shown or shipped.
- **No derivatives:** we do not edit, recolour, remesh or remix the model, texture or prefab files; they stay byte-exact. Our reading (not legal advice): showing and driving the models as shipped is allowed; swapping to URP Lit copies at runtime, scaling and rotating the instances and playing the packs' own animations are not edits of the works. **Recombining parts into new robots (Place and Swap in the part kit) makes an adapted work.** The licence limits *sharing* adapted material, so a private exploration is fine, but a build, video or capture that is shared publicly and shows a recombined robot is not covered. Keep that in mind before showing Voxel2 outside the team.
- **Redistribution of the raw files:** the licence field allows sharing unmodified copies with attribution, but the packs are sold (Mecha Deluxe 3 EUR, Extra Content 10, Voxel Robots Dev Pack 39.90, City Dev Pack 49.90). Keep this repository private; do not publish the packs or a build that lets people extract them.
- kr0 checked all of it in knowingly on 2026-11-06.

## Credit line (for a credits screen when one exists)

> Voxel models by Max Parata (monogon), CC BY-ND 4.0: Voxel Dystopian Characters, Skinned Voxel Robot (Mecha01 Deluxe), Voxel Robots, Voxel Cyberpunk City. https://maxparata.itch.io

## Packs

| Pack | Source | Author | Licence | Contents |
| --- | --- | --- | --- | --- |
| Dictators | https://maxparata.itch.io/voxel-dystopian-characters | Max Parata (monogon) | CC BY-ND 4.0, credit, no edits | 3 OBJ + PNG palette, .vox, thumbnail gif |
| Gestapo | https://maxparata.itch.io/voxel-dystopian-characters | Max Parata (monogon) | CC BY-ND 4.0, credit, no edits | 2 OBJ + PNG, .vox, gif |
| Neo Slavery | https://maxparata.itch.io/voxel-dystopian-characters | Max Parata (monogon) | CC BY-ND 4.0, credit, no edits | 3 OBJ + PNG, .vox, gif |
| Phone Addict | https://maxparata.itch.io/voxel-dystopian-characters | Max Parata (monogon) | CC BY-ND 4.0, credit, no edits | 2 OBJ + PNG, .vox |
| Poor Worker | https://maxparata.itch.io/voxel-dystopian-characters | Max Parata (monogon) | CC BY-ND 4.0, credit, no edits | 2 OBJ + PNG, .vox, gif |
| Ugly Hoes | https://maxparata.itch.io/voxel-dystopian-characters | Max Parata (monogon) | CC BY-ND 4.0, credit, no edits | 3 OBJ + PNG, .vox, gif |
| VR Addict | https://maxparata.itch.io/voxel-dystopian-characters | Max Parata (monogon) | CC BY-ND 4.0, credit, no edits | 2 OBJ + PNG, .vox, gif |
| Mecha01_Deluxe | https://maxparata.itch.io/voxel-mecha-deluxe ("Skinned Voxel Robot - Mixamo compatible", 3 EUR) | monogon | CC BY-ND 4.0, credit, no edits | `Mecha01_Deluxe.fbx` (skinned), 14 OBJ parts + PNG, Color / Emissive / Roughness textures, .vox, gif |
| Extra Content | https://maxparata.itch.io/voxel-mechas (the "Extra Content" tier, 10 EUR: modular robots, PBR maps) | monogon | CC BY-ND 4.0, credit, no edits | 162 OBJ body-part kit (Arm, Bag, Body, Head, Leg, Other) + PNG, PBR maps, 11 .vox. Catalogue list only, never placed |
| UnityPackages | Voxel Robots Dev Pack (39.90 EUR): https://maxparata.itch.io/voxel-mechas ; Voxel Cyberpunk City Dev Pack (49.90 EUR): https://maxparata.itch.io/cyberpunkcity-monogon | monogon / Max Parata | CC BY-ND 4.0 (assets), MPL 2.0 (scripts), credit, no edits | The two `.unitypackage` imports (see below), moved to `UnityPackages/` with `AssetDatabase.MoveAsset` so GUIDs hold |

## Facts found by importing (2026-11-06, Unity 6000.6.5f1)

- **Mecha01_Deluxe.fbx animation clips: none.** The FBX imports with 0 `AnimationClip` assets and 0 default clips, so the animation picker shows "no clips" and Drive mode slides the mech with a small footfall bob.
- The FBX is one `SkinnedMeshRenderer` (10314 vertices, 25 bones) with a Mixamo-style skeleton: Hips, Spine, Spine1, Spine2, Neck, Head, Left/Right Shoulder, Arm, ForeArm, Hand, UpLeg, Leg, Foot, ToeBase. Drive mode twists the `Spine` bone for the torso. Rig type `Generic`; Humanoid was not tried (no clips to retarget).
- The FBX is authored Z-up with a 0.01 file scale; the scene stands it up with a -90 degree X rotation on the instance (the file is untouched). Faces +Z after that.
- Scale: Mecha01 OBJ assembly is 4.4 voxel units tall, imported at 1.48 so it stands 6.5 m (GDD-D72). FBX uses 1.48 x 100 (it carries 0.01), measured 5.92 m tall in the scene (its mesh bounds are looser than the OBJ build). The dystopian people and the Extra Content kit import at 0.43 (Dictators 4.2 units to 1.8 m). The mech voxel is therefore about 3.4 times larger than a person's voxel; both are from the plan, kr0 may want them equal.
- Textures are 256x1 palettes. Imported Point filter, no mipmaps, uncompressed. Mecha01 Roughness is imported as data (sRGB off) but is **not wired in**: URP Lit has no roughness input and inverting it needs a custom shader. The mech uses a flat smoothness of 0.15.
- Mecha01 Emissive is wired but **off by default**: switched on, the shipped map lights most of the body bright, so it is a toggle in the viewer panel.

## Unity packages (round 2, 2026-11-06)

Downloaded by kr0 into `G:\My Drive\Metr0niks`, imported with `AssetDatabase.ImportPackage` and moved to `UnityPackages/`. Licence: CC BY-ND 4.0 for the assets and MPL 2.0 for the scripts, per the itch.io pages (see Licence status). The pages advertise five animations per robot (Idle, Walk, Attack, Hit, Death); the clip table below is what the imported FBXs actually contain.

- `UnityPackages/VoxelRobots` (Voxel Robots - Dev Pack): `Game Ready Robots/<Name>/` prefab, `<Name>_Animator.controller`, `Demo_<Name>.controller`, model FBX; `FreeContent/StaticRobots`; `ExtraContent` (98 module FBX, 99 prefabs).
- `UnityPackages/VoxelCyberpunkCity`: Buildings, Props, Billboards, RoadModules, FullBuildings, each FBX + prefab + materials.
- `UnityPackages/Monogon_Common`: grid material and texture and `ToggleLights.cs` only (the robot prefabs reference it).
- **Left out on import (deleted, not used):** `FollowPlayer.cs` and `ThirdPerson.cs` (legacy `UnityEngine.Input`, throws in an Input-System-only project), `PostProcess_monogon.asset`, `LightingSetting_monogon.lighting`, the three demo scenes (robots `Showcase`, `DemoPlayer`, city `Showcase`), the nine `Player_*` demo prefabs. Nothing instantiates the three remaining Monogon pieces; `ToggleLights` is inert.
- 107 of the fbx/obj `.meta` files differ from the package's own metas because Unity re-serialised the importer settings on import; no pack asset (fbx, png, prefab) or `.mat` differs from the package.
- All 30 pack materials use the Built-in `Standard` shader. The viewer removes the prefabs' point lights on its instances (they would also crowd URP's per-object light limit).
- The robot prefabs ship with **no controller assigned** on their Animator; Voxel2 assigns `<Name>_Animator` at runtime.

### Robot animation (found through Unity, 2026-11-06)

Every `<Name>_Animator.controller` has the parameters **`Walk` (bool), `WalkSpeed` (float, the walk or run state's speed multiplier), `Attack` (trigger)**. Drive mode sets `Walk` when moving and `WalkSpeed` 0.8 to 1.4 with speed. Robot heights, measured from the prefabs' renderer bounds in Unity (m): Arachnodroid 1.17, MobileStorage 1.37, QuadrupedTank 1.72, ReconBot 1.76, FieldFighter 1.77, MechaTrooper 1.78, CompanionBot 1.85, Mecha01 1.87, MechaGolem 1.94.

| Robot | Clips in its FBX |
| --- | --- |
| Arachnodroid | Attack, Death, Hit, Idle, Walk |
| CompanionBot | Attack, Death, Hit, Idle, Walk |
| FieldFighter | Attack, Death, Hit, Idle, Run |
| Mecha01 | Attack, Death, Hit, Idle, Run |
| MechaGolem | Attack, Death, Hit, Idle, Run |
| MechaTrooper | Attack, Death, Hit, Idle, Walk |
| MobileStorage | Attack, Death, Hit, Idle, Walk |
| QuadrupedTank | Attack, Death, Hit, Idle, Jump, Walk |
| ReconBot | Attack, Death, Hit, Idle, Walk |

The viewer lists these (plus the controller itself) and plays a clip through a playable. The Mecha01_Deluxe FBX still has none.

### City street

`CityPlan` lays out 98 pieces from the shipped prefabs: 60 `Road_Chunk` (3 lanes by 20), 20 `Sidewalk_Tile`, 4 `BuildingBlock`, 3 `Building_`, 1 `FullBuildings` piece, 4 billboards, 6 props. The road runs along X through the origin; press C to show it. The prefabs hold their meshes at showcase offsets, so each piece is grounded by its renderer bounds.

## Controls (Drive mode, round 3)

Rewritten in our own Input System code from the behaviour of the package scripts `ThirdPerson.cs` and `FollowPlayer.cs` (the originals are not restored). All numbers live in `Drive/DriveControls.cs` (`DriveTuning`); speeds, jump velocity and gravity scale with the unit's height (`height / 1.8 m`, clamped 0.6 to 2). Default scheme: **third person**; **T** switches to the twin-stick (legs and torso) scheme.

| Input | Third person (default) | Twin stick |
| --- | --- | --- |
| WASD | move relative to the camera, body turns toward the movement (Slerp factor 10 per second) | legs follow, mouse X twists the torso |
| Mouse | orbit camera, pitch -45 to 89, damped 10, cursor locked | torso twist |
| Shift | sprint: speed 4 becomes 12 (times scale), Animator `WalkSpeed` 1.5, otherwise 1 | same |
| Space | jump on the flat floor: velocity 5, gravity 9.81 (scaled), only when grounded, apex 1.27 m at scale 1; plays the `Jump` clip if the unit has one (QuadrupedTank), else only the body moves | same |
| Left mouse or F | `Attack` trigger; movement pauses for the clip, then resumes (left mouse only while the cursor is locked) | same |
| 1 to 9 | play a clip once over the locomotion, in the order Idle, Walk, Run, Attack, Hit, Death, Jump, then others by name (only clips the unit has); returns to locomotion; Hit and Attack pause movement | same |
| Death | holds its last frame, all input ignored until **R** | same |
| R | respawn after Death | same |
| Esc | releases or re-grabs the cursor (stay in Drive; click the on-screen clip list while released) | same |
| H | help panel with the controls and the unit's real clips | same |
| Tab | back to the viewer | same |

Scale example (walk, sprint m/s): 1.17 m Arachnodroid 2.6 and 7.8; 1.87 m robots 4.2 and 12.5; 6.5 m Deluxe mech 8 and 24 (scale capped at 2). The dystopian character packs have no rig: they stay static and are not driveable (the panel says so). The Deluxe mech has no clips, so only movement, sprint and jump apply to it.

### Default scene (round 4)

The animated robots are the stars: the scene starts focused on the game-ready Mecha01 robot, nine robots stand on plinths along the road (x spacing 4.5 m), the character plinths are in a row 16 m north of it. The Mecha01 **Deluxe** mech (no clips) is hidden by default: **D** shows it (at 0, 0, 8) and only then do the part toggles and **M** (OBJ or FBX build) exist. **Tab** drives the focused robot; from a character plinth it goes to the nearest robot (never the Deluxe); a shown and focused Deluxe can be driven with a note that it has no clips. **[ ]** skip the Deluxe while it is hidden, **R** jumps to the next robot. Third person stays the default; **T** twin stick works for any robot (the torso twist needs a `Spine` bone, Mecha01 robot has one).

### Part catalogue and building (round 5)

The main catalogue is the Dev Pack ExtraContent (`UnityPackages/VoxelRobots/ExtraContent/Modules Prefab`): 98 module prefabs sharing one material, read from Unity: **Arm 18, Bag 10, Body 14, Head 8, Leg 34, Other 14**. The zip `Extra Content` (162 OBJ parts) stays a separate secondary list in the viewer panel and is not mixed in.

| Input | Action |
| --- | --- |
| X (viewer) or the panel button | catalogue by itself: category tabs with counts, a scrolling list with vertex counts, the selected module alone on an auto-rotating turntable far from the scene, name, vertices and bounds on screen; orbit with RMB, F reframes; X or Esc returns to the viewer on the same robot |
| Viewer, robot focused: Parts panel | pick a module, Left or Right (Arm and Leg only), **Place** (P), **Swap**, **Restore**, **x** removes one, **Clear all**; Backspace removes the last part |
| Nudge buttons | X-, X+, Up, Down, Fwd, Back (2 percent of the robot's height each), Turn -/+ (15 degrees), Smaller and Bigger (10 percent) on the selected placed part |

- **Sockets** (`Parts/PartBuild.cs`, `PartSockets`): Head goes to `Head` (else `Cabin`, `Neck`); Arm to `LeftArm` or `L_Arm` (then `L_Shoulder`, `LeftShoulder`) and the right equivalents; Leg to `LeftUpLeg`, `L_Thigh`, `LF_Leg_1`, `L_Leg_1` and the right equivalents; Body and Bag to the spine chain (`Spine2`, `Spine_2`, `Spine1`, `Spine`, `Body`, `Cabin`, `Hips`, `Hip`, `Root`); Other to `Spine`, `Spine_1`, `Body`, `Hips`. Offsets from the bone are fractions of the robot's height, the module centre sits on the socket, and the module is parented to the bone so it follows every animation. A test resolves every category and side on all nine robots.
- **Scale:** modules are on one voxel grid (about 30 to 180 units); they are scaled by `0.0125 * robotHeight / 1.87` (fitted by eye on the Mecha01 robot). Pack modules are never edited; views use URP Lit copies.
- **Swap support: all nine robots**, each prefab has 13 to 25 separate `SkinnedMeshRenderer`s (read in Unity): Arachnodroid 20, CompanionBot 18, FieldFighter 14, Mecha01 14, MechaGolem 25, MechaTrooper 16, MobileStorage 14, QuadrupedTank 18, ReconBot 13. Swap hides the renderers whose names match the category (and side) and Restore shows them again. Other has no counterpart: Place only. MobileStorage has no Head bone and QuadrupedTank no Arm bones, so Head and Arm fall back to the body bone.
- **Reset rule:** changing robot (focus change, `[ ]`, R, Tab to another unit, Deluxe toggle) destroys every placed part on the robot you leave and restores its renderers. Tab to drive and Esc back keep the build on the robot (the drive copy gets the same parts and is cleared when you leave Drive). Opening the catalogue keeps it too.

### Part thumbnails (round 6)

Every list where a part is clicked shows a 64 px thumbnail beside the name (placed parts 56 px), and a 128 px preview of the hovered, else selected, module sits above the list: the catalogue list (all 98 modules by tab), the Parts panel (picker and the placed-parts list beside Remove and nudge) and the zip Extra Content list (162 OBJ parts, rendered only for the rows in view). Nothing is saved; there are no new binary assets. `PartThumbnails` renders each part once into a 128 px `RenderTexture` and caches it by name: lazily, at most 3 per frame within 4 ms, only for visible rows. Each render uses a throwaway orthographic camera that sees only layer 31 and the same 3/4 view for every part (`ThumbFraming`, pure and tested); the scene camera's culling mask excludes layer 31, so thumbnails never reach the scene or the turntable. The camera and the temporary model are destroyed straight after each render; the textures are freed on leaving the catalogue and on destroy. Part builds are not saved or loaded (kr0: not for now).

## Other packs in the collection (not imported)

The kr0nies collection also lists, by monogon: Voxel Hover Bike Assets (https://maxparata.itch.io/hover-bike), Voxel Cyberpunk Characters (https://maxparata.itch.io/cyberpunkcharacters), Voxel Megabuilding (https://maxparata.itch.io/voxelmegabuilding), Voxel Cyberpunk Buildings (https://maxparata.itch.io/voxelcyberpunkbuildings) and Voxel Cyberpunk Street (https://maxparata.itch.io/voxelcyberpunkstreet), all sold in the Voxel Cyberpunk Bundle; plus a free synthwave music pack (https://alkakrab.itch.io/free-shooter-synthwave-music-pack) and a pixel-art icon pack (https://pixel-banner.itch.io/sci-fi-tools-and-resources-icons-pixel-art). The Drive also holds `Loops.zip` and `Voxel_CyberpunkCity.vox`. Licences for those are not recorded here until they are used.
