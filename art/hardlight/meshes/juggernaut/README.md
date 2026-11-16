# Juggernaut part meshes (ASSET-048, v2 joints)

Six Tripo P2 parts for the Juggernaut boss. v1 (2026-11-13 morning) is in `_retired/v1/`: kr0 marked it fix ("the parts don't really line up. the shoulder sockets should be attached to upper arm. think pivot and socket joints"). v2 redraws five parts to one joint rule and seats them from measured geometry. Drafts until kr0 marks them on the Review Desk. Spec: `art/specs/ASSET-048-juggernaut-meshes.md`.

## Joint rule

Every joint is a ball and socket. The part nearer the body has an OPEN cup; the part further out has a solid gunmetal ball (on a short stem where it must clear armour). The shoulder pads belong to the arms and move with them. Chain: torso shoulder cups -> super upper arm ball (right) and small arm ball (left); super upper arm elbow cup -> super forearm ball; torso hip cups -> thigh ball; thigh knee cup -> shin ball.

| File | Part | Joints | Tris | Ref asset | Mesh asset |
| --- | --- | --- | --- | --- | --- |
| `juggernaut-torso.glb` | Torso and head, no pads | 2 shoulder cups, 2 hip cups | 15,250 | asset_BeyRL3KhFjoiC3SZcccJLyYL (r4) | asset_BgHN6z6wDjoJnHGK3gDERc3J |
| `juggernaut-super-upper-arm.glb` | Super-arm upper arm with its big dome pad (r9: matte red, yellow band) | shoulder ball on a side stem, elbow cup | 7,858 | asset_hTtK92Q25kqAHobfNYpJLG5V (r9) | asset_1SrKkk2vqLXFBQ3BCwnWtPVf |
| `juggernaut-super-forearm.glb` | Forearm sleeve, yellow hazard band and big fist (r9) | elbow ball on a stem | 7,982 | asset_7cpga48whYQM5T22qUzHWyku (r9) | asset_AxcH6bULkEEn4nCWUx6kt81Y |
| `juggernaut-small-arm.glb` | Small left arm with its pad, one piece | shoulder ball | 6,012 | asset_9n73azvToqzGqwD6VS8RPwvv (r3) | asset_aquQHBhASSSvFwxFQFaADYPn |
| `juggernaut-thigh.glb` | Thigh (mirror for the left) | hip ball, knee cup | 5,686 | asset_WPYSiivphVKeJDfuyYVw7wdD (r6) | asset_1TWtt9gPYcHhH7noi3ZLR8EA |
| `juggernaut-shin-short.glb` | M1 2026-11-16: r9 shin with the shank at 0.70 (0.41 torso units) for short gorilla legs | knee ball | 6,197 | (made from r9, 0 CU) | (made from r9) |
| `juggernaut-head.glb`, `juggernaut-torso-headless.glb` | M2 2026-11-16: the head as its own part (counter-pitch pivot at the collar) and the torso without it | neck pivot | 2,205 + 13,045 | (cut from the torso, 0 CU) | (cut from the torso) |
| `juggernaut-shin.glb` | Shin and foot (mirror for the left), r9: gunmetal frame, red knee cap and guard | knee ball | 6,197 | asset_eocevXek7WWd46kECtDWSNWz (r9) | asset_E2TWZP36QqB4kNWUsH9YF2mY |

The super arm was redrawn and remeshed as r8 after the canon comparison (bigger pad over the shoulder, canon-like forearm); the v2 super arm is in `_retired/v2/`. The polish pass (r9, after the tech-artist's in-game review) remeshed the super upper arm, super forearm and shin; the versions they replaced are in `_retired/pre-r9/`. Each file has `-ref.jpg` (the image Tripo saw) and `-thumb.jpg` (front, side, three-quarter, three.js, flat light).

## Rig data

`juggernaut.rig.json` (read its `_how`): per part the measured joints in the glb's scene frame (ball: sphere fit; cup: hollow-cylinder fit with `seat` where the ball centre goes, `mouth`, outward `axis`, radius), then `assembly`, the A-pose used for the previews in torso units: scale, ball position, rotation about the ball and the mirror flag for the left leg. Pivot every limb at its ball centre. The r8 shoulder ball sits 4.5 ball radii deep in its cup (`seat_depth_ball_radii`), which hides the long stem in the torso and puts the pad over the shoulder. Ball and cup radii match within 20% at every joint, hips and knees within 6% (`fit_torso_units`). Limb lengths follow the canon front view, nudged so balls fit cups: super upper arm 0.38, super forearm with fist 0.60, small arm 0.68, thigh 0.30, shin with foot 0.36 of torso height (short gorilla legs). The Juggernaut stands about 2.5 mech heights (RaidBoss.cs uses 2.5 x the 8 m mech).

`fit/` holds the scripts that measured and assembled them (`joints.py`, `measure.py`: Python with trimesh; `asm2.html`, `asm2.js`: three.js and Playwright, run from a folder with the glbs named `jv2-<part>.glb`). Use them for the next unit: the Unit mesh playbook step "check the joints" is now: fit, seat, render each joint with only its two parts, critic.

## Previews

`juggernaut-assembled-preview.jpg`: the whole body seated by the rig data (front, side, three-quarter, back). `juggernaut-vs-canon.jpg`: the assembled mesh in the canon turnaround's five views, under the canon sheet (`fit/turn.js` then `fit/cmp.py`). `juggernaut-joints-preview.jpg`: each joint with only its two parts (front, outer side, back, three-quarter from below).

## Open points (critic, `feedback/synthetic/critic/2026-11-13-asset-048-joints.md`)

- Super shoulder (r8): the pivot is deep inside the torso, so only a few degrees of swing are safe before the pad hits the chest or back; from below, the pad's inner rim sinks a little into the torso side plate.
- Elbow: the forearm lid is about three times the cup's width, so keep the elbow's bend range small or the plates collide.
- Super arm against canon (critic, r8): the dome texture is dark and smeared, the forearm hazard band shows no yellow, the barrel is about 30% too narrow and the fist too small, the shaft lacks canon's elbow block. Texture and scale notes for the next round.
- Knees: a back bend hits the thigh's rear plate; keep the range small.
- Thigh: a small open tube (the frame's back rail) still stands beside the hip ball; harmless, reads as a rail end.
- The super fist hangs at knee height close to the right thigh; the lope animation swings it forward anyway.

## Not done (needs kr0's PC or the lead thread's claimed files)

Unity import (playbook step 8: `TripoKit` part enum, Rebuild Mesh Refs), mount and three-point lope animation in `EnemyView` (step 9), grade and verify (step 10). The Sim boss (`RaidBoss.cs`) and GDD-D105's block belong to the lead thread.

## r12 and the shield (2026-11-16)

r12 parts (smaller pad, heavier legs, back panels, arm roll 0) and the five-plate fold-out shield on the super forearm: see `UNITY-HANDOFF.md` "r12 follow-ups and the shield", `rig.json` `assembly_r12`, `r12_parts` and `shield`, and `juggernaut-r12-preview.jpg`. Scripts: `fit/r12_bulk.py`, `fit/shield_plates.py`, `fit/shield_rig.py`.
