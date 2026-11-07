# Metro Lab restart: handoff prompt (2026-11-07)

kr0, 2026-11-07: "we are going to kick this off again ... we want to explore metrolab as a prototype for level design, procedural maps (current), and for show casing different buildings and objects."

## Prompt for the new thread

> Restart Metro Lab as its own prototype. It has three jobs: (1) a level-design lab for Hardlight-scale spaces, (2) procedural maps (the current generator), and (3) a showcase for buildings and objects (building types, landmarks, points of interest, trim, signs and billboards from the canon art). Read this handoff first: `research/2026-11-07-metro-lab-handoff.md`. Run the work through the crew (`.claude/skills/metr0niks-crew/SKILL.md`). Use Sonnet for the implementer and juicer, and work in kr0's PC worktree `F:\Developer\Metr0niks-metrolab` through Remote Control with one Unity Editor (at most 3 across threads). Every review page saves kr0's marks in the page (`art/README.md` section 4).

## Where things are now

| What | Where |
| --- | --- |
| Code | `unity/Assets/Legacy/MetroLab/` (Gen, Rendering, Runtime, Tests). Moved under Legacy on 2026-11-03 and gated by the `METR0NIKS_LEGACY` define (`unity/Assets/Legacy/README.md`: `node tools/legacy.mjs on`/`off`, `npm run test:legacy`). It still depends on Legacy `CityLab/Gen` and `RaidLab/Gen`. |
| Scene | `unity/Assets/Legacy/Scenes/MetroLab.unity`. Play, F2 for live controls and presets (Legacy to Manhattan), M for the 8 m mech, 1 to 5 for camera shots, [ ] or R for the seed, overlays for zones and networks |
| City rules | `design/city-planning.md` (proposed), names in `design/proposals.md` |
| Architecture review | `research/2026-11-03-metro-lab-approach-review.md`: keep plan-then-chunks; next is districts first, networks as a graph, hybrid geometry (voxel massing plus an instanced prop and decal kit, shape-grammar landmarks), a POI pass, retire the Legacy byte-identical rule |
| Last reviews | `feedback/synthetic/city-planner/2026-11-02-metro-lab-captures.md` (5 High, 8 Medium, 3 Low); verifier and slice notes in `archive/board-2026-11-03.md` (sections "Metro Lab ..." from line 390, incl. the paused readability brief) |
| Captures | `art/metro-lab/` |
| Canon level art | `art/levels/megacity/canon/` and `reference.html`: avenue canyon, plaza siege, stacked interchange, city map, hospital, tech HQ, cyber factory, power and data, security base, drone port, mech hangar, junction station, crew garage, black market, uplink towers, shop signs, State propaganda, megacorp ads, building trim kit, street dressing. Specs `art/specs/ASSET-002..004`, `018..032` (status canon). `npm run art:find -- "<subject>"` finds them |
| Style | `art/style/hardlight-ink.md` (incl. Signs and lettering: Chinglish, red State posters, megacorp ads, crew tags, kr0 easter egg), `art/bible.md` |
| Lore (proposed) | the Krew, the State, megacorps (openly cronies of the State), Nutrient+, the Chop Shop, the Night Bazaar, Uplink Crowns, the fixer Dao Mandela. `lore/`; `npm run lore:ask` |
| kr0's marks | `feedback/human/2026-11-02-megacity-concepts-r1.md`, `feedback/human/2026-11-02-poi-trim-concepts-r1.md` |
| Agents | `.claude/agents/city-planner.md` plus the usual crew |

## State when paused (2026-11-02)

Done: F2 controls and presets, connected highways and El lines 1 to 4, metro and trams, zones, slums, security base, campuses, 12 building types, scale and density pass (2.5 km default, 24 to 40 m streets, mech guards), ink pass 2. 532/532 EditMode at the last verify, 236 to 329 fps at 1080p.

Not started: the city-planner's 5 Highs (network ends, district readability, a real slum, the security base landmark, colour roles), dressing with the trim kit and signs, the interchange underside, the city edge, F2 preset clipping, warning UAC1001.

## Decisions for the new thread to take first

1. **Out of Legacy?** Metro Lab is now a prototype again (kr0, 2026-11-07), so it likely moves to `unity/Assets/MetroLab/` with its own assemblies, a spec and TDD in `design/prototypes/` (`metrolab.md`, `metrolab-tdd.md`), and a row in `design/prototypes/README.md`. It must not depend on Legacy: copy what it needs from `CityLab/Gen` and `RaidLab/Gen` (as Hardlight did) or keep those as a shared library.
2. **Approach:** run the architecture review's spike (one district built districts-first with the prop and decal kit) before more rule patches on the grid.
3. **Showcase mode:** a gallery or "street of buildings" view that places each building type, landmark and POI (Chop Shop, Uplink Crown, Night Bazaar, security base) with its trim, signs and billboards, from the canon specs. This is the third job kr0 named.
4. **Level design:** how Metro Lab feeds Hardlight levels. Hardlight keeps a small hand-built map (kr0); Metro Lab is the place to design and test spaces at Hardlight scale and export them.

Open for kr0: who leads the State.
