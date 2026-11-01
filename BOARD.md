# Metr0niks board

Read first, update last. Keep it to one page; trim it with the decision logs.

## Goal

Start the new build in `game/` from scratch, using `design/gdd.md` as the rules and `tests/reference-sim/` as the reference.

## In flight

| Thread | Owns files | Status |
| --- | --- | --- |
| Voxel cityscape exploration | `research/2026-10-31-procedural-voxel-cityscapes.md`, `art/city-concepts/` | Concepts delivered, awaiting kr0's pick |
| Six design concepts | `design/concepts/`, `research/2026-11-01-design-workflow-notes.md`, `feedback/synthetic/2026-11-01-six-concepts-review.md`, `art/concepts/` | In progress. Plan: six concepts that each change the camera (third person, first-person cockpit, 2.5D side-on, asymmetric net view, chase, tactical), set in the cyberpunk theme (hacker crew vs. a dystopian government; story slots flagged for kr0's story thread). Each keeps the five GDD pillars as shared DNA and names the URP features it leans on. Then a reviewer pass, a process note (limitations first) and a backlog. Ideas only: no GDD rule changes, nothing in `unity/` |
| Unity prototype | `unity/`, `art/unity-proto/`, `decisions/2026-10-31-unity-multiplayer-prototype-plan.md` | Core loop playable in Unity with four looks; findings in `research/2026-10-31-unity-prototype-findings.md`, awaiting kr0's pick |

## Open questions for kr0

- Level concepts are to be redone in `level-concepts/`.
- Still open from tuning pass 1: Overtime at levels 1 and 2, the spawn ring, the Redline cost, the Warden's rider damage.
- GDD-D58 (phones as an exploration) is Proposed.
- Move the build to Unity with client-hosted co-op over Relay? Proposed TDD-D22 to D24 in `decisions/2026-10-31-unity-multiplayer-prototype-plan.md`; M3 also needs the project linked to Unity Cloud.
- Which cityscape concepts (A to E in `art/city-concepts/`) should become proposals? Suggested: A base, C for Glass Quarter, D for Terminus Yard.

## Last 5 decisions

- 2026-10-31: New Metr0niks-only project: four agents, trunk-based, decision logs trimmed to 10, all art checked in, Tim-o canon is the v4 hero frame + exploded sheet.
- GDD-D57 (2026-10-29): tuning pass 1 (Bulwark wave 5 on level 3, Warden 1,000 hp, combo decay 16 s).
- GDD-D56 (2026-10-28): Overpass Sector 4, five districts, 216 x 48 x 8 m.
- GDD-D55 (2026-10-28): rerolls removed, income trimmed, GDD is rules only.
- GDD-D46 (2026-10-28): voxel first, renderer swappable, rules in the sim.
