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

- Six rigid Tripo parts, cut at every joint the lope and the slam need: torso with head (no pads), super upper arm with its shoulder pad, super forearm and fist, small arm with its pad (one piece, it stays tucked), thigh and shin with foot (both reused for the left leg, mirrored).
- Joint rule (v2, from kr0's fix mark): every joint is a ball and socket; the part nearer the body has an open cup, the part further out has the ball. Pads move with their arms.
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

## v2: joints (kr0's fix, 2026-11-13)

kr0 marked v1 fix: "the parts and style are looking good. however, the parts don't really line up. the shoulder sockets should be attached to upper arm. think pivot and socket joints. assembled the juggernaut parts don't quite fit into each other. use critic to review the joints between the parts." v1 had balls on both sides of the shoulders and hips, the pads on the torso, no elbow ball and a knee roller against a knee ball. v1 is in `art/hardlight/meshes/juggernaut/_retired/v1/`.

| Run | Date | Tool / model | Asset ids (ref, mesh) | Credits | Result |
| --- | --- | --- | --- | --- | --- |
| r3 refs (5) | 2026-11-13 | Gemini 3.1 1K | torso asset_XX3ZnoPHiPs4HTpot5tJX3to, upper arm asset_ihfBmo7oJHrck7MjF6GkzR69, forearm asset_hT6oMK9Wa4818T9qaBjgYDBR, small arm asset_9n73azvToqzGqwD6VS8RPwvv, thigh asset_gwde9NPuHDvHzFsgUBRU3XPS | 65 | Small arm kept; torso kept its pads, thigh kept its roller |
| r4 refs (2) | 2026-11-13 | Gemini 3.1 1K | torso asset_BeyRL3KhFjoiC3SZcccJLyYL, thigh asset_hf5KohRmJNxjKMeQL6pmGoF4 | 26 | Torso kept (no pads, four open cups). Critic: upper arm ball half its cup, forearm ball twice, thigh tube and stripes |
| r5 refs (3) | 2026-11-13 | Gemini 3.1 1K | upper arm asset_5i6eKD39X2zpcZoZEGfKbPjB, forearm asset_DiC5hy1WDfHNWBzpSwhcp7HU, thigh asset_gyPBhTsE3yYAjTZURSCXQxgx | 39 | Upper arm kept (ball on a stem clear of the pad) |
| r6 refs (2) | 2026-11-13 | Gemini 3.1 1K | forearm asset_Xev7EondjGhKGSiJJuZ3AMxf, thigh asset_WPYSiivphVKeJDfuyYVw7wdD | 26 | Both kept (forearm ball halved; thigh tube remains) |
| v2 meshes (5) | 2026-11-13 | Tripo P2 | torso asset_BgHN6z6wDjoJnHGK3gDERc3J, upper arm asset_fwpa9YCrxPnj3bNGzaD93KhZ, forearm asset_5nD1FfoWdgygDNZQ7U4fk1SF, small arm asset_aquQHBhASSSvFwxFQFaADYPn, thigh asset_1TWtt9gPYcHhH7noi3ZLR8EA | 1,200 | Shin kept from v1. Balls and cups measured from the geometry, each ball seated in its cup (`juggernaut.rig.json`, `fit/`) |
| r7 refs (2) | 2026-11-13 | Gemini 3.1 1K, canon crops as reference (front asset_PQRYY96rNgWxtoLd4uBS6NLW, side asset_JCXTai129txPbmUencWLk8JB) | upper arm asset_KSw4n6RtXLFzjHqFVXWUcmmb, forearm asset_fZu28RZir9ABayXjLU6WAR9s | 28 | Canon gap from `juggernaut-vs-canon.jpg`. Upper arm pad too small; forearm had a cup on top (breaks the joint rule) |
| r8 refs (2) | 2026-11-13 | Gemini 3.1 1K, edits of r7 | upper arm asset_koWCBezfSB5bE7a5bB62Hk8i, forearm asset_bqfw556SjT76jhF79h5WegTo | 26 | Both passed the critic on look and joints |
| r8 meshes (2) | 2026-11-13 | Tripo P2 | upper arm asset_5jgjaLghh589ae4Jp9BySAsT, forearm asset_wiZR5qi39Enn4tGjPXRMMTRz | 480 | Kept over v2 (critic: closer to canon, pad over the shoulder, arm attached). Shoulder ball seated 4.5 radii deep. v2 super arm in `_retired/v2/` |
| r9 polish (3 refs, 3 meshes) | 2026-11-13 | Gemini 3.1 1K edits with canon crops (legs asset_u2KcLzvVxHXVMijxvVa1ahfi), Tripo P2 | forearm asset_7cpga48whYQM5T22qUzHWyku / asset_AxcH6bULkEEn4nCWUx6kt81Y, upper arm asset_hTtK92Q25kqAHobfNYpJLG5V / asset_1SrKkk2vqLXFBQ3BCwnWtPVf, shin asset_eocevXek7WWd46kECtDWSNWz / asset_E2TWZP36QqB4kNWUsH9YF2mY | 40 + 720 | Requested by the polish thread from the tech-artist's in-game review (kr0's 3,000 CU polish cap). Forearm: bigger fist, yellow band, rolled 180 degrees; pad: matte red, yellow band; shin: gunmetal with red knee cap and guard. Critic: ship (shoulder and elbow watch, knee pass). Old parts in `_retired/pre-r9/` |
| r9 assembled | 2026-11-16 | no generation (three.js assembler, rig r9 params) | none | 0 | kr0's fix mark: "To judge this we need a picture of it assembled in 2d and if possible in 3d". `art/drafts/ASSET-048/r9-assembled/`: the five-view sheet (front, front 3/4, side, back 3/4, back) and `juggernaut-assembled.glb` (all eight parts in their rig places, one file, View 3D on the desk) |
| M1 + M2 | 2026-11-16 | no generation (trimesh, `fit/m1_m2_split.py`) | none | 0 | Polish thread, from the tech-artist's gorilla-read review: shorter shin (`juggernaut-shin-short.glb`, 0.41 torso units) and the head split off as a 9th part (`juggernaut-head.glb` + `juggernaut-torso-headless.glb`). New files beside the old, reversible. Preview `art/hardlight/meshes/juggernaut/juggernaut-m1-m2-preview.jpg` |
| r10 super upper arm | 2026-11-16 | Gemini 3.1 1K (2 + 1 edit), Tripo P2 (2) | refs asset_5P1Vw3YFQkQbvAK6idEVTwG3 (retired, two cups), asset_WiL6vhJb7UcPno4tu7huEXfj, edit asset_4cuBtgPGcHcN1G7s7YwdavLC; mesh asset_hwcuezeUBPEqSPRA4i3uk6Ak (first mesh asset_Fy3ToyD2Ve7CGpPRt6ar1QhU retired: run without the runbook settings, lost the ink texture) | 41 + 480 | kr0's fix mark (dangling super arm). `juggernaut-r10-super-upper-arm.glb`. Critic: better, still reads hung on the upright torso |
| r11 hunched torso (M3) | 2026-11-16 | Gemini 3.1 1K (2), Tripo P2 | refs asset_iad1stY2GFtSTjRtULmcewuv (retired, smooth dome), asset_vAii1qJiynEnWKaAbh2inU8L; lope crop asset_SFxfWGbdAJXenpxJDcTsak4f; mesh asset_SVaYEkF2GBLFUccPoF1rocVm | 28 + 240 | `juggernaut-torso-hump.glb`, headless, M2 head in the collar. `art/drafts/ASSET-048/r11/`. Critic: ship as a direction check; the arm hang is pose work |
| r12 follow-ups | 2026-11-16 | local (`fit/r12_bulk.py`, trimesh), no generation | none | 0 | Polish batch follow-ups from the r11 critic plus kr0's 'the arm looks rotated': super upper arm roll 0 (was 45, critic pick), pad dome 28% smaller, thigh and short shin bulked, two seams and a hazard band painted on the hump back. Same seats (`assembly_r12`). Critic `2026-11-16-asset-048-r12-shield.md`: roll, legs, back pass; the pad still reads as a separate dome (open for kr0) |
| r12 views | 2026-11-16 | no generation | none | 0 | `art/drafts/ASSET-048/r12/`: r11 above r12 in five views, `juggernaut-r12-assembled.glb` (View 3D on the desk; the shield is in the five-view image of the preview, not in this glb) |
| shield | 2026-11-16 | Gemini 3.1 2K (2 sheets) + 1K edit, Trellis 2 (2) | sheets in `art/drafts/ASSET-048/shield/`; plate crops asset_Q8SLMZ7pdNUQThcAREbrVnwC (skull, retired) / eye edit asset_PVdE7QFpMkZ1LrGVN8kg3cJZ, side asset_X2MhXY2kKtPoSwCeCBvdARhR; meshes asset_jpwsejcW8DeMxMM5k6fpvJNT, asset_wPzqzX18uPDD7Zsrtg4VY8Ji | 53 + 90 | Coordinator request (fold-out shield on the super forearm). `juggernaut-shield-centre.glb` and `-side.glb` (about 3,000 tris each), 5 plates, hinge rig in `rig.json` `shield`, emissive ricochet mask. The skull stencil became a State eye (critic: pirate imagery is Krew). Critic: folded pass, deployed wall pass after a rebuild; open for kr0: the eye is not in the lore yet, and the striped side plates differ from canon's plain red slabs |

v2 total 1,356 CU; the r8 super arm 534 CU more. Critic: `feedback/synthetic/critic/2026-11-13-asset-048-joints.md` (refs, two redraw rounds, then the assembled joints: none fail; hips and the left shoulder fixed by scale and seat; elbow and knee ranges must stay small). Previews: `juggernaut-assembled-preview.jpg` (whole body) and `juggernaut-joints-preview.jpg` (each joint with only its two parts).

## kr0's marks

| Date | Run | Mark | kr0's words |
| --- | --- | --- | --- |
| 2026-11-15 | r9 | fix | To judge this we need a picture of it assembled in 2d and if possible in 3d |
| 2026-11-13 | v1 meshes | fix | the parts and style are looking good. however, the parts don't really line up. the shoulder sockets should be attached to upper arm. think pivot and socket joints. assembled the juggernaut parts don't quite fit into each other. use critic to review the joints between the parts. |
| 2026-11-16 | r9 assembled | fix | The super arm looks like it is dangling instead of being held up by the body strong. Like the shoulder and arm of super need to looks stronger for gorilla movement we are looking for animation like Winston from overwatch. (answered by r10 arm + r11 hunched torso) |
| 2026-11-16 | r12 | keep | "lets keep it r12 for now." (the starred image was the r9 assembled sheet, an older render, so I did not make it canon: the kept round is r12, the current meshes in `art/hardlight/meshes/juggernaut/` and `assembly_r12`; the status stays review while the pad and the Unity import are open) |
| 2026-11-16 | shield | keep eye (question) | Keep eye: the State eye stays on the shield's centre plate |
