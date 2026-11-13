---
id: ASSET-048
name: "Juggernaut (boss) Tripo part meshes"
category: enemy
status: review
owner: art-director
lore_ids: [faction.government, enemy.juggernaut]
target: mesh
size: 1024x1024
format: glb
tool: scenario
model: model_tripo-p2-image-to-3d
credit_budget: 100
reference_images: [art/drafts/ASSET-046/r6/ASSET-046-turn-r6.jpg, art/boards-hardlight/ink-enemies.jpg]
reference_approved_by: kr0
canon: []
tags: [ink, enemies, boss, juggernaut, mesh, tripo, hardlight]
canon_tags: []
updated: 2026-11-13
---

## Why

BOARD H2 and the Unit mesh playbook (steps 3 to 6): the Juggernaut boss needs an animatable mesh. kr0, 2026-11-13, in the thread: "continue with the meshes i have bought top-up. there is 4122 CU now in scenario." The source is kr0's canon turnaround (ASSET-046, `turnaround-v1.jpg`; part crops taken from turn-r6, the same sheet without the back emblem). The gait is the three-point lope (ASSET-047 canon), so the super-arm is split at the elbow.

## Look

- Six rigid Tripo parts, cut at every joint the lope and the slam need: torso with head and shoulder pads (bare arm and hip balls), super upper arm, super forearm and fist, small arm (one piece, it stays tucked), thigh and shin with foot (both reused for the left leg, mirrored).
- Red armour on dark gunmetal, black and yellow hazard bands, red chest core, round bald deadpan head; no pink or cyan.
- Ink shading painted into the texture (delight off); Unity supplies the lines.
- Natural posture: each part straight, no limb across another (kr0, 2026-11-13).

## Prompt

Part prompt template from the playbook, one file per part: `art/prompts/ASSET-048-<part>-r1.txt` (torso, super-upper-arm, super-forearm, small-arm, thigh, shin), redraws `-r2` (super-upper-arm: r1 too thin for a super-arm; shin: critic fail, an extra socket ring, a hazard band canon lacks and a mark that could bake in as lettering). References: the part crop from the turnaround (`art/hardlight/meshes/juggernaut/crops/`), then the ink enemies board; the upper arm r2 also had the forearm ref for thickness. Tripo P2 settings as the playbook: texture detailed, alignment original image, delight off, orientation align image, PBR off, auto size on; face limits torso 14,000, forearm 8,000, upper arm and shin 6,000, small arm and thigh 5,000.

## Runs

| Run | Date | Tool / model | Asset ids (ref, mesh) | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| torso | 2026-11-13 | Gemini 3.1 1K, Tripo P2 | asset_oEH19SPVT9VRHVU7kcJ38cSi, asset_B5tPuEvo7PdAyJghqvtScNGk | 13 + 240 | `juggernaut-torso.glb`, 14,063 tris. Critic pass |
| super-upper-arm | 2026-11-13 | Gemini 3.1 1K (x2), Tripo P2 | asset_4SGh695rKLoqXiFGbZDuH8ZJ (r1 asset_GYzc3KxsuXFdk8RFfPHXxtsE retired), asset_eiYa9S94dU6D4Ku9eXVCi3jT | 13 + 14 + 240 | `juggernaut-super-upper-arm.glb`, 5,844 tris; Tripo laid it diagonally (axis in the rig file) |
| super-forearm | 2026-11-13 | Gemini 3.1 1K, Tripo P2 | asset_e7ESCB8LyXWGYeRFD3tJoF9d, asset_GYuoJ5qRwbzAscMz5emio9rk | 13 + 240 | `juggernaut-super-forearm.glb`, 7,994 tris |
| small-arm | 2026-11-13 | Gemini 3.1 1K, Tripo P2 | asset_U9VJAT5uLiHMTJTvBDq6gmaq, asset_83F9kzoaS3HWe8AGLw3K4Emd | 13 + 240 | `juggernaut-small-arm.glb`, 4,950 tris |
| thigh | 2026-11-13 | Gemini 3.1 1K, Tripo P2 | asset_APA2xLDw6BBAuF5YgQ9Jw4Kh, asset_Y8eHSeUSqZEWcUMurxr8K2ig | 13 + 240 | `juggernaut-thigh.glb`, 4,805 tris |
| shin | 2026-11-13 | Gemini 3.1 1K (x2), Tripo P2 | asset_qfWBE8HRrNfJHWYWeKWtDVbF (r1 asset_X3UWeTokUsQG6NhSR8m5pQw9 retired), asset_AkE7vmym3ee1ACuRroXCDkrG | 13 + 13 + 240 | `juggernaut-shin.glb`, 6,004 tris |

Total 1,545 CU (105 images, 1,440 meshes), over this spec's nominal 100 on kr0's top-up go. Critic: `feedback/synthetic/critic/2026-11-13-asset-048-part-refs.md` (5 pass, shin fail then redrawn). Rig data: `art/hardlight/meshes/juggernaut/README.md` and `juggernaut.rig.json`. Assembled preview (rough, not a rig): `art/hardlight/meshes/juggernaut/juggernaut-assembled-preview.jpg`.

## kr0's marks

None yet.
