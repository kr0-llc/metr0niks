# Critic: ASSET-049 tick drone part references (pre-Tripo)

Date 2026-11-13. Canon: art/characters/tick-drone/canon/turnaround-v1.jpg. Style: art/style/hardlight-ink.md:35,47 (government red on gunmetal, no pink or cyan). Posture rule: .claude/agents/critic.md:28. The ASSET-049 spec file was not found in the repo; checks use the brief and the canon sheet.

Both images: one object, plain white, no shadow, no lettering, no pink or cyan. The hull's one eye is red.

| Image | Verdict | Reason |
| --- | --- | --- |
| art/drafts/ASSET-049/r1/hull.jpg | fail | Only two leg sockets read, low at the front; six are not visible. The hex hatch is a small shoulder vent on the upper right, not the large back hatch of the canon back view (turnaround-v1.jpg, views 3 and 5). One eye, band, colours and bare shell are right. |
| art/drafts/ASSET-049/r1/leg.jpg | fail | Pose is a bent L, not a relaxed straight hang (critic.md:28). The hip ball sits off the leg axis, so a swing at the hip would arc wrongly; the elbow cylinder tucks behind the red plate, and the whole part is tilted. Canon legs are a short hip joint into a straight red blade with a grey spike. Ends are bare, colours right. |

## Fixes

- Hull: regenerate in a view (low three-quarter or from below) showing six clear bare sockets, three per side, round and evenly spaced on the underside ring. Keep one eye and the band. Put the hex hatch on the back, large, as in canon. Keep plain white and no shadow.
- Leg: regenerate hanging straight, side-on and upright: bare ball at the top on the leg's own axis, short stub into the straight red blade with the triangle mark, grey spike foot. Nothing overlaps the joint; no tilt.

## Regenerate

Hull and leg both. Avoid: hidden or fewer than six sockets, a tiny shoulder vent in place of the back hatch, a bent or tilted leg, a hip ball off the leg axis, overlapping segments.

## r2 (art/drafts/ASSET-049/r2/)

Both: one object, plain white, no shadow, no lettering, no pink or cyan.

| Image | Verdict | Reason |
| --- | --- | --- |
| hull.jpg | pass | Side view from slightly below: one red eye at the front edge, band, large hex back hatch as in canon, three bare sockets on the near underside (the far three are hidden, which is fine by symmetry). Red on gunmetal. |
| leg.jpg | pass (watch) | Straight and vertical, bare ball on the leg axis, bare grey foot tip, nothing crosses. Watch: the red plate bulges a little to the left and sits slightly off the axis, and the knee ring is a side axle; keep it straight in code. |
