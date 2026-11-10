# Handoff: Metro Lab and megacity concepts (paused 2026-11-02 22:44Z)

kr0 paused this workflow to save tokens. Everything below is on main unless noted.

## How to restart

Paste this into a new thread (or say "continue Metro Lab" here):

> resume Metro Lab readability. Use the handoff at /mnt/project-files/handoffs/metro-lab-handoff-2026-11-02.md. Run it through the crew with a Sonnet implementer and juicer, on kr0's PC (worktree F:\Developer\Metr0niks-metrolab, one Unity Editor).

1. Pull main in the worktree `F:\Developer\Metr0niks-metrolab`. No WIP branch exists.
2. Read `BOARD.md` (Metro Lab row and plans), `design/city-planning.md`, and `feedback/synthetic/city-planner/2026-11-02-metro-lab-captures.md`.
3. Continue the readability slice (below). Then run the reviewer, the verifier with before/after captures, and a city-planner re-review.

## Where things are

| What | Where |
| --- | --- |
| Scene | `unity/Assets/Scenes/MetroLab.unity`. Play, then F2 for controls, M for the 8 m mech, 1-5 for camera shots, [ ] or R for seed |
| Code | `unity/Assets/MetroLab/` (Gen, Runtime, Tests). RaidLab/CityLab Gen are shared libraries; their old scenes are in `_Archive/` |
| City rules | `design/city-planning.md` (proposed), names in `design/proposals.md` |
| Captures | `art/metro-lab/` (unity-seed4-default-*.png, ink-pass2-before/after-*.png) |
| Reviews | `feedback/synthetic/city-planner/`, reviewer and verifier notes on `BOARD.md` |
| kr0's marks | `feedback/human/2026-11-02-megacity-concepts-r1.md`, `feedback/human/2026-11-02-poi-trim-concepts-r1.md` |
| Canon level concepts | `art/levels/megacity/canon/` and its reference page (hospital, tech HQ, junction station, 9 round-2 concepts, Chop Shop exterior, trim kit) |
| Agent | `.claude/agents/city-planner.md` (new specialist) |

## Done

- Metro Lab is the only level lab. It has F2 live controls with a settings string and 7 presets (Legacy to Manhattan, up to 6144 x 2560 m). It has connected highways, El Lines 1 to 4 with stations and a depot, a metro, trams, zones, the slum, the security base, Xenu Spire, campuses and 12 building types.
- Scale and density: the default city is 2.5 km. Arterials are 40 m, local streets 24 m, alleys 8 m. Buildings cover about 30% of the ground. F2 has sliders with mech-scale guards.
- Ink pass 2: outlines, washes, hatching, sparse windows and haze.
- Verifier: 532/532 EditMode tests, `npm test` green, 236 to 329 fps at 1080p, Legacy identical.
- Concept art: megacity rounds 1 and 2, with 12 canon level concepts. POI and trim round 1 is marked. POI and trim round 2 is waiting for kr0's marks: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD
- Lore (proposed, none canon): the Krew, the State, megacorps (independent but openly cronies of the State), Nutrient+, the Chop Shop, the Night Bazaar, Uplink Crowns, the fixer Dao Mandela, and a Chinglish signs rule in `art/style/hardlight-ink.md`.
- Standing rule: every review page saves marks in the page (db, collection `marks`). Claude reads them with ArtifactData.

## Paused mid-slice: readability (started about 22:00Z)

The aim is to fix the city-planner's 5 Highs:

1. Network ends become fog run-outs, tunnel portals or red State checkpoints.
2. Per-zone height caps and roof/wall palettes.
3. A real slum: 8 to 24 m shacks and 8 m alleys, against the core.
4. Security base: a clear ring, the spire 64 m or more above its neighbours, walls, turrets and red floodlights.
5. Colour roles: pink for crew tags only, cyan for holograms and transit, magenta for megacorp ads, red State propaganda.

After that comes per-zone dressing with the canon trim kit, signs and billboards. It also covers the interchange underside, the city edge, F2 preset clipping and one serialization warning.

State at pause: **not started.** The implementer was stopped before it changed any file, so there is no WIP branch. Main is green (npm test, 532/532 EditMode). The brief is on `BOARD.md`, section "Metro Lab city readability: PAUSED" (commit 766451b). To-do in order: H1 to H5, then dressing with the trim kit, signs, billboards and the kr0 sign, then the interchange underside market and the city edge, then F2 preset clipping at 1080p and serialization warning UAC1001.

## Open for kr0

- Mark POI and trim round 2 (link above).
- Lore: who leads the State?
- Next look pass after readability: cloud-wash sky, layered skyline, line wobble, and fixing the voxel steps on near facades.

## Budget notes

- Scenario so far: about 1,700 CU across all rounds (POI 220 + 160 in this slice).
- Implementer and juicer run on Sonnet (kr0's ask). Use one Unity Editor. Use at most 3 Editors across threads.
