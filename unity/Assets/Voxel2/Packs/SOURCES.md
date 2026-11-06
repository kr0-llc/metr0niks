# Voxel2 pack sources

Voxel models by Max Parata (itch.io: maxparata, studio name monogon). Checked in so the exploration scene works from a clone. Each pack folder keeps the name and layout of the zip it came from. **Do not recolour, re-ink, remesh or edit any model or texture in these packs.** Import settings (scale, point filter) are applied by `Editor/Voxel2Import.cs` and change no file.

Date checked in: 2026-11-06 (kr0 decision).

## Licence status

- **Characters (the seven dystopian packs):** CC BY-ND 4.0 per the itch.io page https://maxparata.itch.io/voxel-dystopian-characters . Credit is required. No derivatives: no recolouring, no editing, no remixing of the models. Showing them as shipped is what Voxel2 does.
- **Mecha01_Deluxe and Extra Content:** no licence file ships in either zip. kr0 checked them in knowingly on 2026-11-06, after being warned that paid packs may forbid redistribution. **kr0 to confirm the licence text on the itch.io pages** and record it here. Until then do not push this folder to a public repo and treat it as private.
- No source URL is recorded for Mecha01_Deluxe or Extra Content (the staged zips carry none). kr0 to supply them.

## Credit line (for a credits screen when one exists)

> Voxel characters by Max Parata (monogon), CC BY-ND 4.0. Voxel mecha by monogon.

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
| Mecha01_Deluxe | not recorded (kr0 to supply) | monogon | none shipped; kr0 to confirm | `Mecha01_Deluxe.fbx` (skinned), 14 OBJ parts + PNG, Color / Emissive / Roughness textures, .vox, gif |
| Extra Content | not recorded (kr0 to supply) | monogon | none shipped; kr0 to confirm | 162 OBJ body-part kit (Arm, Bag, Body, Head, Leg, Other) + PNG, PBR maps, 11 .vox. Catalogue list only, never placed |

## Facts found by importing (2026-11-06, Unity 6000.6.5f1)

- **Mecha01_Deluxe.fbx animation clips: none.** The FBX imports with 0 `AnimationClip` assets and 0 default clips, so the animation picker shows "no clips" and Drive mode slides the mech with a small footfall bob.
- The FBX is one `SkinnedMeshRenderer` (10314 vertices, 25 bones) with a Mixamo-style skeleton: Hips, Spine, Spine1, Spine2, Neck, Head, Left/Right Shoulder, Arm, ForeArm, Hand, UpLeg, Leg, Foot, ToeBase. Drive mode twists the `Spine` bone for the torso. Rig type `Generic`; Humanoid was not tried (no clips to retarget).
- The FBX is authored Z-up with a 0.01 file scale; the scene stands it up with a -90 degree X rotation on the instance (the file is untouched). Faces +Z after that.
- Scale: Mecha01 OBJ assembly is 4.4 voxel units tall, imported at 1.48 so it stands 6.5 m (GDD-D72). FBX uses 1.48 x 100 (it carries 0.01), measured 5.92 m tall in the scene (its mesh bounds are looser than the OBJ build). The dystopian people and the Extra Content kit import at 0.43 (Dictators 4.2 units to 1.8 m). The mech voxel is therefore about 3.4 times larger than a person's voxel; both are from the plan, kr0 may want them equal.
- Textures are 256x1 palettes. Imported Point filter, no mipmaps, uncompressed. Mecha01 Roughness is imported as data (sRGB off) but is **not wired in**: URP Lit has no roughness input and inverting it needs a custom shader. The mech uses a flat smoothness of 0.15.
- Mecha01 Emissive is wired but **off by default**: switched on, the shipped map lights most of the body bright, so it is a toggle in the viewer panel.
