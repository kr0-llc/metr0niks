# Foundry mega factory: handoff (stream on hold, 2026-11-29)

kr0 (2026-11-28 21:42 ET): "Let's hold off on this work stream for now." Nothing below is in progress. No Editor or agent from this stream is running.

Plans: `design/plans/2026-11-24-foundry-megafactory.md` (S1-S11), `design/plans/2026-11-24-foundry-casting-hall.md` (the first hall, sizing and as-built table in section 9), `design/reports/2026-11-24-foundry-megafactory-critique.md` (the merged list), `design/reports/2026-11-24-foundry-interior-feasibility.md`.

## On main

| What | Commit | Notes |
| --- | --- | --- |
| Smog look (rounds 1-3), F3 molten glow, F4 smoke columns | ee9afd55, a4280af8 | All behind `look smog`, still **off** by default on main. Captures: `art/hardlight/playtest/2026-11-24-foundry-smog/` |
| Blender kit drafts (hall, megaworks, ducts) | fb3bb6eb, e55740f1, b466ecba | `art/drafts/ASSET-106/` (first sheets; the fixed sheets are on the WIP branch) |
| Convoy hazards H5/H7 on the pack paths; H5 and H1 lamps shootable | 7ceba132, c4d605bf | Protocol 102, 105. L13 lint now fires the sim's own muzzle shot in the sim's grid frame |
| Interior record `ext.interiors` (TDD-D55, Proposed) | c4d605bf | No record in `foundry.json` on main |
| Slice f: hall Sim rules (CapDropY, roof nav bar, immune shell, no roof perches) | 3bd436a6 | Protocol 108. Gated on `Level.Interiors.Any`, so nothing changes in play until a map carries a hall. GDD-D202 to D204 Proposed |

## On `claude/foundry-megafactory-wip` (tip 71c4c953, not on main)

Main at 3bd436a6 plus three slices; protocol 109 and its 7 pins on the branch only. Sim tier builds; Unity tier not run on the merged branch.
- **Slice e, the casting hall** (from 97ad6b5e): voxels and the `ext.interiors` record in `foundry.json` (x 244-316, z 40-104, 40 m clear, W/E 24 x 16 portals, N gap, two lane bays, DS8 with a ramp, DN8, DN16 perch, runway girders), D3/H2b/H8/ambush moves, Foundry GridHash re-recorded, lint and Convoy tests green in the sim tier. **Not run in Unity**; FoundryConvoyPair not checked. No kit meshes placed (voxels only).
- **Slice b, the works palette and smog default on** (from 6bc02075): `FoundryPalette.cs`, `look works`, smog default ON on the Foundry, bible section PROPOSED, a `review/questions.json` item (desk not synced; its README link is dead until the captures exist). **Not re-run after the last edit; no captures.**
- **Slice d, the kit in Unity** (from 9c6ea05e): Blender seal and role fixes (clean sheets), 108 GLBs under `Art/Meshes/FoundryKit/{Hall,Megaworks,Ducts}`, `KitCatalog.Mega.cs`, drafts kept out of `HlMeshRefs` (a `Placed` flag) so the 13 MiB cap holds. **The cap test was not re-run after the skip.**

## Next, in order (when kr0 resumes)

1. On the WIP branch: `utest --changed` for b, d and e together, fix reds, then the palette captures (stations 01, 03, 05, 07, 08) and their README.
2. Land b and d on main; then land e (send the Convoy thread the as-built coordinates first; they hold spawn and lane retuning for it).
3. Slice g (interior view: multi-rect roof cut, interior blend, rain off indoors), then h (outside pass: pipe bridges, stove row, works faces, housing as works).
4. Wave 3: the Uplink canyon hall, the rolling-mill aisle, audits (exploit-hunter, game-feel, playtester, anomaly nav at portals).

## Open assumptions (Proposed rows, for kr0)

40 m clear under the trusses; an immune shell with a breakable interior; enemies enter through open roof bays and portals only; rain off indoors (GDD-D202 to D205, TDD-D55). No deck holds the truck (NearR 12 m). Known gaps from slice f's review: hatch drones re-raised after the cap in `RaidConvoyDoors.cs:194` (keep HatchY under the ceiling), the boss landing marker and `AddGuard` ignore the cap, ticks might climb the 42 m wall.

## Not answered by kr0

- 300 Scenario credits for the three reference sheets (megahall interior, arc furnace and slag, mill and barracks), so no gasholder, flare stack or arc-furnace pieces yet.
- The art bible wording for the Foundry works palette (PROPOSED section on the WIP branch).
- Whether smog becomes the Foundry's base look on main (the WIP branch turns it on).
- The ladle glow before its hazard fires; the chimney ember's rust edge; the `HlInkLit` day-gain exemption.
