# Metr0niks board

Read first, update last. Keep it to one page; trim it with the decision logs.

## Goal

Start the new build in `game/` from scratch, using `design/gdd.md` as the rules and `tests/reference-sim/` as the reference.

## In flight

| Thread | Owns files | Status |
| --- | --- | --- |
| Voxel cityscape exploration | `research/2026-10-31-procedural-voxel-cityscapes.md`, `art/city-concepts/` | Concepts delivered, awaiting kr0's pick |
| Ink proof of concept | `unity/Assets/InkPoc/`, `unity/Assets/Scenes/InkPoc.unity`, `art/ink-poc/`, `research/2026-11-01-ink-poc-findings.md` | In progress. Plan: a third-person Unity 6.6 URP scene that matches `art/boards-hardlight/ink-*.jpg`: toon ramp + watercolour wash + paper grain shader, screen-space ink outline (Render Graph feature), hatching in shadow, a mech from Scenario image-to-3D (Tripo P2) with a procedural fallback, walk/aim/jump-jet animation, comic-panel HUD (armor, heat, timing ring, combo), a Netsight hologram toggle. Captures to `art/ink-poc/`, findings answer "which art workflow, do we need Blender". The cloud thread generates the mesh and writes the summary; a Remote Control session on kr0's PC builds and captures. Nothing in `Metr0niks/Sim` changes |
| Six design concepts | `design/concepts/`, `research/2026-11-01-design-workflow-notes.md`, `feedback/synthetic/2026-11-01-six-concepts-review.md`, `art/concepts/`, `art/boards-hardlight/` | kr0 picked Hardlight Raid with a Netsight overview map for powers, one mech per co-op player (`design/concepts/hardlight-netsight.md`). 19 art boards in three looks (neon noir, ink, painterly cel) in `art/boards-hardlight/`. Awaiting kr0's look and map-way pick |
| Unity prototype | `unity/`, `art/unity-proto/`, `decisions/2026-10-31-unity-multiplayer-prototype-plan.md` | Scuttler packs and the Bulwark: Done (2026-11-01), files released. Core loop playable with four looks; findings in `research/2026-10-31-unity-prototype-findings.md`, awaiting kr0's pick |

### Unity prototype: next slice plan (architect, 2026-10-31): Scuttler packs and the Bulwark (GDD-D40, D48)

- **Claims (Unity thread):** `unity/Assets/Metr0niks/Sim/{Match,Entities,Tune}.cs`, `unity/Assets/Metr0niks/Tests/SimTests.cs`, `unity/Assets/Metr0niks/Runtime/{EntityViews,Models}.cs`. Port source: sim.js `scuttlerAI/scuttlerBlast/scuttlerBump/enemyBlast`, `bulwarkAI/bulwarkBlocks`, `zoneSlots/spawnZone/newUnit/zoneMove/wander`, hitEnemy `frail` line, knockBot bump. About 250 lines of sim.
- **Sim:** add `EnemyKind.Scuttler/Bulwark` (+ queue-only `Pack`), `EState.Flash`, `Src.Blast`; `Enemy` gets `Frail, NoPods, ShieldEnd, BashT, Blown`. `UpdateBot` hands both kinds to new `ScuttlerAI/BulwarkAI` after the stagger and drop-in code; `HitEnemy` runs `BulwarkBlocks` first and the Perfect-kills-frail line after rounding; `KnockBot` calls `ScuttlerBump`; `KillBot` fires the Scuttler blast and uses per-kind scrap and colour; `PodFor` skips Scuttlers. Mortar hits pass the shell centre as x,y so a blast is blocked from the front.
- **Numbers (Tune.cs, from T.scuttler / T.bulwark):** Scuttler hp 18, speed 5, r .3, h .55, sight 12, pack 4, spread 1.2, trigger 1.2, flash .4, blast 1.5, dmg 10, hole 1000 (one voxel), scrap 1; turn 10, patrol speed x.5, LOS height .4, engage goes straight at the mech under 3 m. Bulwark hp 220, speed 1.6, r .6, h 1.4, sight 10, turn 1.2, arc 60 deg, bash 3 m for 15 plus 2 m shove every 2 s (bashT .3), shield broken 5 s, patrol x.7, scrap 10 to 12, armored (x0.5 vs the minigun), LOS height .8, loses the mech after 3 s. Shield never blocks Collapse or non-blast Hazard hits.
- **Waves:** Unity has no zones or levels, so both zones count as open: wave 2, 4, 5 each swap 2 bots for 1 pack; waves 4, 5 swap 1 loader for 1 Bulwark (sim.js level 3 uses wave 5 only, TUNE-1; the Unity slice takes the base text, waves 4 and 5). Queue order stays boss, loader and Bulwark, bot, pack. No zone-home spawn: `PickSpawn` (more than 10 m from mechs).
- **Tests (one per rule):** a Perfect kills a full-health Scuttler; a Scuttler flashes .4 s within 1.2 m then deals 10 to a mech and to a bot within 1.5 m and credits nobody; a knocked Scuttler blows on contact with another enemy; the shield blocks a minigun hit inside 60 deg and lets one from behind through; a Perfect breaks the shield for 5 s and the hit lands; the Bulwark bashes 15 plus a 2 m shove at 3 m, then waits 2 s; wave 4 of seed 5 queues 1 Bulwark and a pack; the same seed still gives the same state hash.
- **View (small):** Scuttler = small amber body that flashes red in `Flash`; Bulwark = loader body plus a shield slab on the front arc, hidden while `ShieldEnd` is live. Reuse `Models.Loader` rig; no new look work.
- **Out of scope:** Wrecker, charge, Elites, Juggernaut, Warden, Arc caster (the Scuttler counter), zone-home spawns, levels and `firstWaves`, net snapshots, tuning. No rule change; the only judgement call (Bulwark waves 4 and 5 versus 5 only) is in the Open questions below.

- **Implementer note (2026-10-31):** built to the plan; 14/14 EditMode tests and `npm test` pass, `unity recompile` shows no errors. Not done / differences: (1) the Scuttler "flashes red" is the shared white `_Flash` pulse (no red tint path in the Voxel shader), plus a red eye and charge block on the model; (2) Not played in the Editor, only the sim and views compile and are tested; (3) `CreditOf` now returns nobody for a `Src.Blast` hit (sim.js gives `by: -1` that meaning; the C# `-1` also means "fall, use last hitter"); (4) the Bulwark's patrol stagger/Slow (vent) lines are omitted, there are no vents in Unity.

- **Implementer, review pass (2026-11-01):** fixed M1 to M5, L1 to L3 from `feedback/synthetic/2026-11-01-unity-scuttler-bulwark.md`; 22/22 EditMode tests. `StateHash` now mixes kind, state, shield end and blown. Hit rounding is half up like JS; Scuttler scrap draws `Rnd()` like sim.js. Deferred: L4 (a TODO comment marks the missing rail pass-through in `BulwarkBlocks`), L5 (view pulse readability, check in a play session), and the fun risks (early packs without the Arc caster, Bulwark in both waves 4 and 5, pack chain reactions) for kr0 and the verifier.

- **Verifier (2026-11-01):** Done. `npm test` passes, `unity recompile` clean, 22/22 EditMode tests. Played waves 1 to 5 in the Editor: Scuttler packs of 4 (waves 2, 4, 5) and the Bulwark (waves 4, 5) spawn and fight, no console errors from the run. The autopilot alone died on wave 2 to a pack (seed 4); the rest of the run had the mech armor topped up by eval. Captures in `art/unity-proto/scuttler-bulwark-*.png`. L5 (Scuttler flash readability) still unconfirmed: no flash was on screen in either capture.

## Open questions for kr0

- Hardlight Raid direction: which look (neon noir, ink, painterly cel), and which way the Netsight map works (tactical overlay, uplink nodes, quick-cast minimap)?

- Level concepts are to be redone in `level-concepts/`.
- Still open from tuning pass 1: Overtime at levels 1 and 2, the spawn ring, the Redline cost, the Warden's rider damage.
- GDD-D58 (phones as an exploration) is Proposed.
- Unity prototype: should the Bulwark appear in waves 4 and 5 (GDD base text) or wave 5 only (the level 3 tuning, GDD-D57)? The plan assumes 4 and 5; it is one constant.
- Move the build to Unity with client-hosted co-op over Relay? Proposed TDD-D22 to D24 in `decisions/2026-10-31-unity-multiplayer-prototype-plan.md`; M3 also needs the project linked to Unity Cloud.
- Which cityscape concepts (A to E in `art/city-concepts/`) should become proposals? Suggested: A base, C for Glass Quarter, D for Terminus Yard.

## Last 5 decisions

- 2026-10-31: New Metr0niks-only project: four agents, trunk-based, decision logs trimmed to 10, all art checked in, Tim-o canon is the v4 hero frame + exploded sheet.
- GDD-D57 (2026-10-29): tuning pass 1 (Bulwark wave 5 on level 3, Warden 1,000 hp, combo decay 16 s).
- GDD-D56 (2026-10-28): Overpass Sector 4, five districts, 216 x 48 x 8 m.
- GDD-D55 (2026-10-28): rerolls removed, income trimmed, GDD is rules only.
- GDD-D46 (2026-10-28): voxel first, renderer swappable, rules in the sim.
