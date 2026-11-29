# Metr0niks index

Every document. Add a row when one is added; move retired ones to archive/.

| Path | Title |
| --- | --- |
| [.claude/agents/architect.md](.claude/agents/architect.md) | Core: architect (plans) |
| [.claude/agents/juicer.md](.claude/agents/juicer.md) | Juicer: feel layer in views only |
| [.claude/agents/exploit-hunter.md](.claude/agents/exploit-hunter.md) | Specialist: exploit hunter |
| [.claude/agents/gdd-keeper.md](.claude/agents/gdd-keeper.md) | Specialist: GDD keeper (folds accepted decisions, lands built rules, trims, lints; other agents delegate GDD edits to it) |
| [.claude/agents/anomaly-hunter.md](.claude/agents/anomaly-hunter.md) | Specialist: anomaly hunter (break-it QA in the style of EA's SEE; oracles, repro scenarios; play only on kr0's go). Its runbook is `design/prototypes/hardlight.md` Dev tools |
| [.claude/agents/narrative-consistency.md](.claude/agents/narrative-consistency.md) | Specialist: narrative consistency |
| [.claude/agents/game-feel.md](.claude/agents/game-feel.md) | Specialist: game feel (fun gate) |
| [.claude/agents/lore-writer.md](.claude/agents/lore-writer.md) | Specialist: lore writer |
| [.claude/agents/art-director.md](.claude/agents/art-director.md) | Specialist: art director (specs, drafts, review pages) |
| [.claude/agents/critic.md](.claude/agents/critic.md) | Specialist: critic (adversarial pass or fail on generated text and art; generate 5, keep 3) |
| [.claude/skills/rag-eval/SKILL.md](.claude/skills/rag-eval/SKILL.md) | RAG eval skill: local benchmark loop, golden-set rules, metrics |
| [review/README.md](review/README.md) | Review Desk: kr0's one page for marks and all art (art, lore, text, decisions, questions, canon, reference sheets, ink and originals, sounds, all-art gallery); sources, commands, how to read marks |
| [review/reference.json](review/reference.json) | The old Reference Sheets page folded into the Review Desk (sheets, ink and original boards, sounds, questions), made by tools/review/import-reference.mjs |
| [review/questions.json](review/questions.json) | Open questions for kr0 that have no other home (any agent adds) |
| [tools/SERVICES.md](tools/SERVICES.md) | Every background service on kr0-linux (systemd user units) and claude.ai scheduled task, and how to start, stop and check each |
| [tools/status/README.md](tools/status/README.md) | Project status dashboard data: thread snapshot, `build.mjs`, how to refresh the artifact |
| [tools/gap/README.md](tools/gap/README.md) | The gap agent (`npm run gap`): GDD and backlog against the code, `priority_score()`, claim check, build loop |
| [submissions/metr0niks-gap-agent/README.md](submissions/metr0niks-gap-agent/README.md) | Course write-up: the gap agent and the remappable keys it built |
| [art/hardlight/kit/foundry/README.md](art/hardlight/kit/foundry/README.md) | Foundry kit set f: Blender-scripted pieces and trim atlas (ASSET-081, review): rebuild steps, piece table with triangle counts, strip table, gaps against city-planning section 13 |
| [art/specs/ASSET-081-foundry-kit-pieces.md](art/specs/ASSET-081-foundry-kit-pieces.md) | Art spec ASSET-081: the Foundry kit pieces and trim atlas (Blender, 0 credits, review, not canon) |
| [art/hardlight/kit/kitbash/README.md](art/hardlight/kit/kitbash/README.md) | District kitbash (ASSET-102): kr0's 14 packs re-signed and recoloured in Blender (`resign.py`), rebuild steps, file map, contract |
| [art/specs/ASSET-102-undercity-kitbash-import.md](art/specs/ASSET-102-undercity-kitbash-import.md) | Art spec ASSET-102: Undercity kitbash import (provenance, signage replaced, reference buildings changed, material map, magenta proposal, kit mappings, triangles, review) |
| [feedback/agent/2026-11-23-deep-playtest-summary.md](feedback/agent/2026-11-23-deep-playtest-summary.md) | Deep agent playtest from the screen (first session, Undercity, Convoy with a coaching observer and truck god); links its player and observer reports; shots in `art/hardlight/playtest/2026-11-23-agent-playtest/` |
| [feedback/human/2026-11-22-kitbash-provenance.md](feedback/human/2026-11-22-kitbash-provenance.md) | kr0's words on the district kitbash: originals inspired by BigMediumSmall, change the signage, edit in Blender (2026-11-22) |
| [feedback/synthetic/reviewer/2026-11-22-undercity-kitbash-review.md](feedback/synthetic/reviewer/2026-11-22-undercity-kitbash-review.md) | Reviewer: ASSET-102 kitbash import, approve with small fixes |
| [art/hardlight/playtest/2026-11-20-foundry-kit/README.md](art/hardlight/playtest/2026-11-20-foundry-kit/README.md) | Foundry kit captures, kit off vs on from fixed cameras, with frame stats and memory: slice 1 (and round2/), slice 2 (slice2/, round 1 in s2r1/) |
| [art/hardlight/playtest/2026-11-21-breaker-quality/README.md](art/hardlight/playtest/2026-11-21-breaker-quality/README.md) | Breaker model quality pass: shoulder (mirrored pauldron) and knee and hip drums, before and after against the concept at equal height |
| [design/reports/2026-11-23-undercity-look-critique.md](design/reports/2026-11-23-undercity-look-critique.md) | Undercity look critique from the 2026-11-23 tour: verdict, scores per kr0 heading, findings with capture links, target look in words, 9 work streams with no shared files for a smaller-model swarm, 5 questions for kr0 |
| [design/reports/2026-11-25-undercity-look-swarm-report.md](design/reports/2026-11-25-undercity-look-swarm-report.md) | Undercity look swarm final report: what landed per stream with commits and capture folders, before and after numbers, what is parked, open decisions (float split, hologram, podium), tests red on purpose, what went wrong |
| [art/hardlight/playtest/undercity-tour-2026-11-23/tour-facts.md](art/hardlight/playtest/undercity-tour-2026-11-23/tour-facts.md) | Undercity look tour for kr0's critique: 30 chase-camera stations, night and rain, corner and street distance shots, close-ups, collision truth (kit off) with `collision.md` (mesh vs voxel, walkable roofs), floating check, lighting, materials, variety, State cameras, draws per station |
| [art/hardlight/playtest/undercity-retour-2026-11-24/retour-facts.md](art/hardlight/playtest/undercity-retour-2026-11-24/retour-facts.md) | Undercity re-tour after the look pass: the 30 tour stations plus 3 more, day and night, corner and street shots, close-ups, the hologram sightline, contact sheets and before/after sheets against the 2026-11-23 tour |
| [art/hardlight/playtest/undercity-screencast/notes.md](art/hardlight/playtest/undercity-screencast/notes.md) | Undercity screencast 2026-11-24 (79 s, night with rain, chase camera, five stretches) with the mp4 beside it, and what it falls short on |
| [art/hardlight/playtest/undercity-fix-2026-11-25/notes.md](art/hardlight/playtest/undercity-fix-2026-11-25/notes.md) | Undercity fixes 2026-11-25 with before and after frames: street lights that went out on a jump or a roof (cause and fix), ground marks and grime, podium blotches, street puddles |
| [art/specs/ASSET-104-undercity-state-kit.md](art/specs/ASSET-104-undercity-state-kit.md) | Art spec ASSET-104: the Undercity State kit (fortress, deck and surveillance pieces), built by `art/hardlight/kit/kitbash/blender/state/build_state.py` |
| [feedback/synthetic/2026-11-20-foundry-kit-slice-2-review.md](feedback/synthetic/2026-11-20-foundry-kit-slice-2-review.md) | Reviewer: Foundry kit slice 2 |
| [feedback/synthetic/tech-artist/2026-11-20-foundry-kit-slice-2-look.md](feedback/synthetic/tech-artist/2026-11-20-foundry-kit-slice-2-look.md) | Tech-artist look review: Foundry kit slice 2 (trim share, line hierarchy, glow, far match), ranked changes |
| [research/2026-11-20-quaternius-downtown-megakit.md](research/2026-11-20-quaternius-downtown-megakit.md) | Quaternius Downtown City MegaKit (CC0, kr0's download): contents, grid (2 m modules, 3 and 4 m floors), triangles, style, what fits the Foundry kit as clutter and housing, import rules |
| [research/2026-11-20-terminology-audit.md](research/2026-11-20-terminology-audit.md) | Terminology audit: what the GDD glossary was missing, six word questions for kr0, and the code and UI strings that disagree with the glossary |
| [research/2026-11-20-cyberpunk-metropolis-kit.md](research/2026-11-20-cyberpunk-metropolis-kit.md) | Real cyberpunk metropolises (Hong Kong, Kowloon, Chongqing, Shenzhen, Tokyo, Ruhr) and the three game directions, distilled into rules for the Foundry Belt modular kit |
| [research/2026-11-21-mech-map-camera-guide.md](research/2026-11-21-mech-map-camera-guide.md) | Mech map and camera best practice: kr0's pasted guide (verbatim) checked against Hardlight's scale, streets, camera and traversal; what we match, what we skip, five candidates for kr0 |
| [research/2026-11-21-bigmediumsmall-packs.md](research/2026-11-21-bigmediumsmall-packs.md) | BigMediumSmall Cyberpunk, Chiba City, Industrial Zone: prices, contents, license, fit with the ink look and web budget; buy at most Industrial Zone |
| [research/2026-11-16-project-desk-plan.md](research/2026-11-16-project-desk-plan.md) | Project Desk plan: the Review Desk as a web app on kr0's PC (Cloudflare Tunnel and Access), git as the marks' source of truth, notify chain, parity checklist, milestones M0 to M5, open questions |
| [tools/rag/README.md](tools/rag/README.md) | The RAG and lore system: corpus, retrieval, context packs, NPC profiles and flags, critic, eval |
| [tools/rag/eval/golden.json](tools/rag/eval/golden.json) | RAG golden queries (`npm run rag:eval`); baseline in `eval/baseline.json` |
| [tools/rag/synonyms.json](tools/rag/synonyms.json) | RAG query expansion groups |
| [.claude/skills/metr0niks-crew/SKILL.md](.claude/skills/metr0niks-crew/SKILL.md) | Metr0niks crew skill: which agents a request needs, run order, launching them locally and in cloud threads, hand-offs |
| [.claude/skills/metr0niks-unity/SKILL.md](.claude/skills/metr0niks-unity/SKILL.md) | Metr0niks Unity skill: folders, C# habits, tests, CLI recipes, which unity:* skill to load |
| [unity/Assets/Legacy/](unity/Assets/Legacy/) | The voxel game and the old labs (Metr0niks, ArtBoards, CityLab, RaidLab, InkPoc, NetPoc, `_Archive`, `Proof`, their scenes), frozen behind the `METR0NIKS_LEGACY` define (`npm run legacy on|off`, `npm run test:legacy`); TDD-D27 |
| [unity/Assets/Hardlight/Gen/](unity/Assets/Hardlight/Gen/) | Hardlight's own generator (`Hardlight.Gen`, copied from CityLab and RaidLab, golden hashes unchanged) and, in `Hardlight/Ink/`, the ink render and kit (`Hardlight.Ink`, namespace `Hardlight.InkKit`, copied from InkPoc); `Hardlight/Art/Meshes` holds the Tripo GLBs and `Resources/HlMeshRefs.asset` points at them |
| [unity/Assets/Voxel2/Drive/DriveControls.cs](unity/Assets/Voxel2/Drive/DriveControls.cs) | Voxel2 pure drive controls: input to intent mapping, tuning constants, jump body, one-shot clips, clip key order, help text |
| [unity/Assets/Voxel2/](unity/Assets/Voxel2/) | Voxel2 exploration scene (kr0 2026-11-06): viewer and drive toy for the voxel packs; `Voxel2.asmdef` references nothing of Hardlight, Core or Legacy; `Editor/` builds the catalogue and `Scenes/Voxel2.unity`; `Tests/` is EditMode |
| [unity/Assets/Voxel2/Packs/SOURCES.md](unity/Assets/Voxel2/Packs/SOURCES.md) | Voxel2 packs: source, author (Max Parata / monogon), licence status per pack, credit line, import facts (FBX has no clips, scale, Roughness not wired) |
| [unity/Assets/Voxel2/Parts/PartBuild.cs](unity/Assets/Voxel2/Parts/PartBuild.cs) | Voxel2 part catalogue: pure socket table (bone candidates, offsets, renderer tokens) and the build model for placing Dev Pack modules on robots |
| [unity/Assets/Voxel2/City/](unity/Assets/Voxel2/City/) | Voxel2 `CityPlan`: pure layout of the 98-piece street built from the city prefabs (C toggles it) |
| [unity/Assets/Voxel2/Packs/UnityPackages/](unity/Assets/Voxel2/Packs/UnityPackages/) | Voxel2: the Voxel Robots Dev Pack and VoxelCyberpunkCity unitypackages as shipped (monogon); licence and import facts in `Packs/SOURCES.md` |
| [art/voxel2/captures/](art/voxel2/captures/) | Voxel2 game-view captures: viewer (Neo Slavery plinth) and drive (FBX torso twist) |
| [unity/Assets/CircuitForms/](unity/Assets/CircuitForms/) | CircuitFormsPrototype scene (kr0 2026-11-06): drive toy on the Jimmys7777 Mech_00 and Env_00 packs with five palette looks; `Editor/` builds `Scenes/CircuitFormsPrototype.unity` from the pack layout |
| [unity/Assets/CircuitForms/Packs/SOURCES.md](unity/Assets/CircuitForms/Packs/SOURCES.md) | CircuitForms packs: source and licence (no redistribution; private repo only) |
| [art/circuitforms/captures/](art/circuitforms/captures/) | CircuitForms game-view captures, one per look |
| [unity/Assets/FrameMech/](unity/Assets/FrameMech/) | FrameMechPrototype scene (kr0 2026-11-06): the FRAME Project pack's mech, full control scheme, clip browser and five looks; `Editor/` builds `Scenes/FrameMechPrototype.unity` |
| [unity/Assets/FrameMech/SOURCES.md](unity/Assets/FrameMech/SOURCES.md) | FRAME Project: source, licence (store EULA, private only), and how to restore the pack, which is not in git |
| [unity/Assets/FrameMech/SKINS.md](unity/Assets/FrameMech/SKINS.md) | FrameMech skins (proposed): Breaker from Hardlight's crew palette plus five from the lore bible; colours, lore ids, how they are made |
| [tools/frame-skins/](tools/frame-skins/README.md) | Generator for the FrameMech skin textures: colour-blocked plates with graffiti, stencils or ad decals; the plate island map |
| [art/frame-mech/skins/](art/frame-mech/skins/) | FrameMech skin captures: a contact sheet and one frame per skin, ink and lit |
| [art/frame-mech/captures/](art/frame-mech/captures/) | FrameMech game-view captures, one per look |
| [unity/Assets/ProtofactorMech/](unity/Assets/ProtofactorMech/) | ProtofactorPrototype scene (kr0 2026-11-06): the SCI FI Quadraped Mech pack at 8 m, three weapons with swappable loadouts, clip browser, six looks (Ink first); `Editor/` builds `Scenes/ProtofactorPrototype.unity` |
| [unity/Assets/ProtofactorMech/CONTROLS.md](unity/Assets/ProtofactorMech/CONTROLS.md) | ProtofactorPrototype controls |
| [unity/Assets/ProtofactorMech/SOURCES.md](unity/Assets/ProtofactorMech/SOURCES.md) | Quadraped Mech pack: source, licence (store EULA, private only), and how to restore it, since it is not in git |
| [art/protofactor/captures/](art/protofactor/captures/) | ProtofactorPrototype game-view captures, one per look |
| [unity/Assets/Voxel2/Packs/SOURCES.md](unity/Assets/Voxel2/Packs/SOURCES.md) | Voxel2 packs incl. the two monogon unitypackages (robots, city), clip and parameter names: source, author (Max Parata / monogon), licence status per pack, credit line, import facts (FBX has no clips, scale, Roughness not wired) |
| [art/voxel2/captures/](art/voxel2/captures/) | Voxel2 game-view captures: viewer (Neo Slavery), drive (FBX torso twist), city street, robot clip, robot drive |
| [unity/Assets/MetroLab/](unity/Assets/MetroLab/) | Metro Lab: the generated megacity, 1.5 km to Manhattan size (avenue canyon, plaza siege, stacked interchanges, highways, El and metro, zones, slums, sites and building types, live F2 controls); Gen (settings, plan, networks, rail, zones, buildings, chunks, walk), Runtime (streaming, skyline, controls, overlays, fly camera), Tests; scene `unity/Assets/MetroLab/Scenes/MetroLab.unity`; compiled by default, own copy of the base generator in `Gen/Base` |
| [design/city-planning.md](design/city-planning.md) | City-planning rules for the generated megacity: networks, junctions, zoning, building types, checks (city-planner, proposed) |
| [design/jsr-influence-options.md](design/jsr-influence-options.md) | Jet Set Radio influence: six ranked options (look, tagging, pirate radio, Crackdown, rail-riding, tag editor), discussion only; questions `q-jsr-*` on the Review Desk |
| `unity/Assets/Legacy/_Archive/` | Retired Unity scenes and runners (Raid Lab and City Lab scenes, 2026-11-02); moved under Legacy the same day |
| [.claude/skills/game-feel/SKILL.md](.claude/skills/game-feel/SKILL.md) | Game feel skill (vendored, dm-game) |
| [.claude/skills/game-balance/SKILL.md](.claude/skills/game-balance/SKILL.md) | Game balance skill (vendored, dm-game) |
| [tools/schemas/README.md](tools/schemas/README.md) | Specialist briefs and reports |
| [tools/playtest/TESTERS.md](tools/playtest/TESTERS.md) | Metr0niks two-player net test (tester readme) |
| [lore/README.md](lore/README.md) | Metr0niks lore bible: canon rules, layout, tools |
| [lore/bible.md](lore/bible.md) | Metr0niks bible (one page, all proposed) |
| [lore/propaganda.md](lore/propaganda.md) | State and megacorp propaganda: slogans, posters, ads, barks, in-game text, look and concept art paths (proposed) |
| [lore/style.md](lore/style.md) | Metr0niks writing style |
| [content/text/README.md](content/text/README.md) | Written content: format and grounding |
| [tools/legacy.mjs](tools/legacy.mjs) | Switches the legacy code on or off (`npm run legacy on|off|status`) and runs its EditMode suites (`npm run test:legacy`) |
| [tools/gemini/cowrite.mjs](tools/gemini/cowrite.mjs) | Gemini co-writing for lore text (`npm run lore:cowrite`) and art drafts (`image.mjs`, `npm run art:gemini`) |
| [art/README.md](art/README.md) | Metr0niks art workflow: spec, generate, review, canon |
| [art/bible.md](art/bible.md) | Metr0niks art bible: Grime Micro style, palette, shapes, scale |
| [art/audio/music/canon/README.md](art/audio/music/canon/README.md) | Canon music: the twelve tracks kr0 kept 2026-11-20 (eleven game cues and music-eleven, not wired yet), where each plays |
| [art/audio/sfx/canon/README.md](art/audio/sfx/canon/README.md) | Canon sound effects: the sounds kr0 kept 2026-11-20; the game still synthesises them until a clip table is wired |
| [art/audio/music/bank/README.md](art/audio/music/bank/README.md) | Music bank: ink prototype tracks kr0 kept 2026-11-20 but held out of the game (candidates for ? nodes or a radio) |
| [art/hardlight/web-page/index.html](art/hardlight/web-page/index.html) | The Metr0niks web page and dashboard look (WebGL template, loading screen, phone message, error card, funnel): captures at 1280, 1920, 1024, 390 px |
| [art/hardlight/web-textures/index.html](art/hardlight/web-textures/index.html) | Web build texture shrink: WebGL-only 1024/512 px override, download 134.8 MB to 72.8 MB, before and after crops (script `tools/web/webgl-texture-sizes.py`) |
| [art/hardlight/meshes/MESH-RUNBOOK.md](art/hardlight/meshes/MESH-RUNBOOK.md) | Runbook: concept art to a jointed 3D mesh with pivots (ball and socket rule, critic gates, joint measuring, canon comparison loop); written for smaller or local models |
| [art/hardlight/meshes/juggernaut/UNITY-HANDOFF.md](art/hardlight/meshes/juggernaut/UNITY-HANDOFF.md) | Juggernaut meshes: what the Unity import needs (parts, rig file, pivots, height, bend limits) |
| [art/hardlight/meshes/breaker/README.md](art/hardlight/meshes/breaker/README.md) | Breaker thigh and shin in canon pink-slate (ASSET-051): meshes, rig file, joint fit, open points |
| [art/specs/_template.md](art/specs/_template.md) | Art spec template; specs are `art/specs/ASSET-NNN-*.md` |
| [art/specs/ASSET-002-megapolis-parade-axis.md](art/specs/ASSET-002-megapolis-parade-axis.md) | Art spec: megapolis battlefield, the avenue canyon (Hardlight Raid, ink) |
| [art/specs/ASSET-003-megapolis-deck-canyon.md](art/specs/ASSET-003-megapolis-deck-canyon.md) | Art spec: megapolis battlefield, the stacked interchange (Hardlight Raid, ink) |
| [art/specs/ASSET-004-megapolis-basin.md](art/specs/ASSET-004-megapolis-basin.md) | Art spec: megapolis battlefield, the plaza siege (Hardlight Raid, ink) |
| [art/reviews/ASSET-002-004-ink.html](art/reviews/ASSET-002-004-ink.html) | Review page: three ink megapolis battle concepts, keep/fix/drop (published https://claude.ai/artifact/Tq2wAWReQ1V4ac17y6g2Ro) |
| [art/reviews/ASSET-002-004-sketch.html](art/reviews/ASSET-002-004-sketch.html) | Review page: scale sketches in metres for the first megapolis directions |
| [art/specs/ASSET-005-riot-drone.md](art/specs/ASSET-005-riot-drone.md) | Art spec: Riot drone reference board (government unit, ink) |
| [art/specs/ASSET-006-police-walker.md](art/specs/ASSET-006-police-walker.md) | Art spec: Police walker reference board (government unit, ink) |
| [art/specs/ASSET-007-rooftop-sniper.md](art/specs/ASSET-007-rooftop-sniper.md) | Art spec: Rooftop sniper reference board (government unit, ink) |
| [art/specs/ASSET-008-scuttler-pack.md](art/specs/ASSET-008-scuttler-pack.md) | Art spec: Tick drone pack reference board (government unit, ink) |
| [art/specs/ASSET-009-bulwark.md](art/specs/ASSET-009-bulwark.md) | Art spec: Bulwark reference board (government unit, ink) |
| [art/specs/ASSET-010-warden.md](art/specs/ASSET-010-warden.md) | Art spec: Warden reference board (government unit, ink) |
| [art/reviews/ASSET-002-010-round2.html](art/reviews/ASSET-002-010-round2.html) | Review page, round 2: avenue fix, larger plaza and interchange, six government unit boards (published https://claude.ai/artifact/VzDeS6sy8ATqyL7iLDpgD4) |
| [art/style/hardlight-ink.md](art/style/hardlight-ink.md) | Hardlight ink style guide: line, wash, palette, shape language, scale, 360 sheet standard; indexed by the RAG |
| [art/style/unit-lore.md](art/style/unit-lore.md) | Short lore (codex) for every Hardlight unit, proposed; indexed by the RAG |
| [art/levels/megacity/reference.html](art/levels/megacity/reference.html) | Megacity level concepts: canon references (hospital, tech HQ, junction station) |
| [art/specs/ASSET-018-city-map.md](art/specs/ASSET-018-city-map.md) | Art spec: City map board (megacity concept) |
| [art/specs/ASSET-019-layer-cake.md](art/specs/ASSET-019-layer-cake.md) | Art spec: Street under highway and El (megacity concept) |
| [art/specs/ASSET-020-hospital.md](art/specs/ASSET-020-hospital.md) | Art spec: Hospital (megacity concept) |
| [art/specs/ASSET-021-tech-hq.md](art/specs/ASSET-021-tech-hq.md) | Art spec: Tech conglomerate HQ (megacity concept) |
| [art/specs/ASSET-022-cyber-factory.md](art/specs/ASSET-022-cyber-factory.md) | Art spec: Cybernetic factory (megacity concept) |
| [art/specs/ASSET-023-power-data.md](art/specs/ASSET-023-power-data.md) | Art spec: Power plant and data centre (megacity concept) |
| [art/specs/ASSET-024-precinct-spire.md](art/specs/ASSET-024-precinct-spire.md) | Art spec: Police precinct and surveillance spire (megacity concept) |
| [art/specs/ASSET-025-junction-station.md](art/specs/ASSET-025-junction-station.md) | Art spec: Junction station over the avenue (megacity concept) |
| [art/specs/ASSET-034-hardlight-items.md](art/specs/ASSET-034-hardlight-items.md) | Art spec: Hardlight Pack A items (7 cards, 4 mounted views); review page `art/hardlight/items/review.html` |
| [art/specs/ASSET-043-hardlight-part-cards.md](art/specs/ASSET-043-hardlight-part-cards.md) | Art spec: the other 14 Hardlight part cards for the garage rack (spec only, not run) |
| [art/specs/ASSET-026-renegade-garage.md](art/specs/ASSET-026-renegade-garage.md) | Art spec: Renegade crew garage (point of interest) |
| [art/specs/ASSET-027-uplink-towers.md](art/specs/ASSET-027-uplink-towers.md) | Art spec: Cloud uplink towers (point of interest) |
| [art/specs/ASSET-028-black-market.md](art/specs/ASSET-028-black-market.md) | Art spec: Black market under the El (point of interest) |
| [art/specs/ASSET-029-shop-signs.md](art/specs/ASSET-029-shop-signs.md) | Art spec: Shop signs and awnings (trim sheet) |
| [art/specs/ASSET-030-billboards.md](art/specs/ASSET-030-billboards.md) | Art spec: Billboards and propaganda (trim sheet) |
| [art/specs/ASSET-031-trim-kit.md](art/specs/ASSET-031-trim-kit.md) | Art spec: Building trim kit (prop sheet) |
| [art/specs/ASSET-032-street-dressing.md](art/specs/ASSET-032-street-dressing.md) | Art spec: Street dressing and crew tags (prop sheet) |
| [art/characters/runner/reference.html](art/characters/runner/reference.html) | Runner (standing, transforming, sprint): canon reference page |
| [art/characters/warden/reference.html](art/characters/warden/reference.html) | Warden: canon reference page |
| [art/reviews/hardlight-reference-r3.html](art/reviews/hardlight-reference-r3.html) | Tabbed artboard, round 3; the live page has since gained Concepts, Sounds, Ink and Originals tabs (published https://claude.ai/artifact/F8uDKj1rCLpBJydcgUmspU) |
| [art/specs/ASSET-040-ink-prototype-boards.md](art/specs/ASSET-040-ink-prototype-boards.md) | Art spec: ink prototype boards from the studio handoff (canon, tagged) |
| [art/specs/ASSET-041-tim-o-handoff-refs.md](art/specs/ASSET-041-tim-o-handoff-refs.md) | Art spec: Tim-o handoff references, sheet, poster and hero (canon, tagged) |
| [feedback/human/2026-11-03-handoff-art-marks.md](feedback/human/2026-11-03-handoff-art-marks.md) | kr0's marks on the handoff art and answers to the open questions |
| [feedback/human/web/](feedback/human/web/2026-11-22-triage.md) | Player feedback pulled from the game's feedback button (web and desktop, `npm run feedback:pull`), one folder per report; triages 2026-11-22, 2026-11-23 and [2026-11-23b](feedback/human/web/2026-11-23b-triage.md) |
| [art/CANON.md](art/CANON.md) | Generated map of every canon art file by asset and lore id: the front door for reference art |
| [lore/INDEX.md](lore/INDEX.md) | Generated index of every lore entry: id, name, status, summary |
| [tools/rag/index.mjs](tools/rag/index.mjs) | `npm run index:build` regenerates `art/CANON.md` and `lore/INDEX.md`; `index:check` flags stale |
| [archive/art/README.md](archive/art/README.md) | Art archived from `art/` on 2026-11-03: City Lab previews and early themes |
| [art/audits/2026-11-08-art-gap-audit.md](art/audits/2026-11-08-art-gap-audit.md) | Hardlight art gap audit (2026-11-08): pipeline spec to canon to mesh to view to clip, coverage matrix per unit, part, place and screen, ranked gaps, four questions for kr0 |
| [art/characters/tick-drone/reference.html](art/characters/tick-drone/reference.html) | Tick drone: canon reference page |
| [art/characters/enforcer/reference.html](art/characters/enforcer/reference.html) | Enforcer: canon reference page |
| [art/reviews/hardlight-reference-r2.html](art/reviews/hardlight-reference-r2.html) | Tabbed artboard, round 2: fixes, 8 m, lore per unit, canon keeps (published https://claude.ai/artifact/7jrhJgdywMe5fuy18GAMpy) |
| [art/characters/police-walker/reference.html](art/characters/police-walker/reference.html) | Police walker: canon reference page |
| [art/characters/rooftop-sniper/reference.html](art/characters/rooftop-sniper/reference.html) | Rooftop sniper: canon reference page |
| [art/characters/bulwark/reference.html](art/characters/bulwark/reference.html) | Bulwark: canon reference page |
| [content/text/codex/2026-11-02-unit-codex.yaml](content/text/codex/2026-11-02-unit-codex.yaml) | Unit codex, accepted by kr0 2026-11-06 (lines canon once their lore is) |
| [content/text/npc/2026-11-04-dz33-voice.yaml](content/text/npc/2026-11-04-dz33-voice.yaml) | Dz33's voice profile, three takes consolidated on kr0's word (2026-11-06) |
| [feedback/synthetic/narrative-consistency/2026-11-02-unit-codex.md](feedback/synthetic/narrative-consistency/2026-11-02-unit-codex.md) | Narrative-consistency report on the unit codex |
| [feedback/synthetic/qa/2026-11-03-playtester-run2.md](feedback/synthetic/qa/2026-11-03-playtester-run2.md) | Hardlight playtester run 2: kiter and ace bot runs (`runs2/`), hands-on screenshots (`art/hardlight/playtest/2026-11-03-run2/`), run-1 comparison, go/no-go for itch |
| [feedback/synthetic/qa/2026-11-20-garage-before.md](feedback/synthetic/qa/2026-11-20-garage-before.md) | Garage pass, before: 1080p captures of every garage tab, the city map, the title-to-garage cut and a 10 s bay clip (`art/hardlight/garage-pass/before/`), hands-on UX bugs and confusions |
| [feedback/synthetic/qa/2026-11-20-garage-after.md](feedback/synthetic/qa/2026-11-20-garage-after.md) | Garage pass, after: the same captures on the finished garage (`art/hardlight/garage-pass/after/`, plus 16:10, 21:9, the buy beat and the Longshot deny), what the verifier fixed, before-vs-after by id (before set on main, `art/hardlight/garage-pass/before/`), the keyboard pass, what still looks off |
| [feedback/synthetic/qa/2026-11-22-convoy-playtest-summary.md](feedback/synthetic/qa/2026-11-22-convoy-playtest-summary.md) | Convoy race playtest: ranked findings from solo, 2-player co-op, anomaly audit and game-feel passes; quick fixes shipped and tuning/view proposals (captures `art/hardlight/playtest/2026-11-22-convoy-playtest/`) |
| [feedback/synthetic/qa/2026-11-21-op2-hands-on.md](feedback/synthetic/qa/2026-11-21-op2-hands-on.md) | Op 2 hands-on pass after fix round W: the whole Convoy, the Defector stop and Sabotage by eye (`art/hardlight/playtest/2026-11-21-op2-hands-on/`), where a player gets lost, the comms and HUD fixes shipped, bugs left |
| [feedback/synthetic/qa/2026-11-25-undercity-solo-playtest.md](feedback/synthetic/qa/2026-11-25-undercity-solo-playtest.md) | Undercity op 1 solo playtest on main c4d605bf5: full loop to Extracted (autopilot, no god), under-deck, deck, lanes, roofs, old tour spot; one wedge candidate and the parked-enemy finding (captures `art/hardlight/playtest/undercity-play-2026-11-25/`) |
| [feedback/synthetic/qa/2026-11-21-unknown-stops-play.md](feedback/synthetic/qa/2026-11-21-unknown-stops-play.md) | Unknown stops in play at 1080p: the "?" route chips, Chapel, Night Bazaar and Defector loops, Plans two-press, FLAGGED and tier 2, the weak-point diamond (`art/hardlight/playtest/2026-11-21-unknown-stops/`); fixes: animated "?" chips, diamond drawn in front of the hull |
| [feedback/synthetic/qa/2026-11-24-undercity-pacing.md](feedback/synthetic/qa/2026-11-24-undercity-pacing.md) | Undercity pacing before and after the S6 map rework, one seed (33, level 3, two autopilots): wave clears, relay splices, terminal, boss, end and outcome, walk length, spawn distance; measurement only, with the probe script in `pacing-probe/` |
| [feedback/synthetic/qa/2026-11-24-golden-runtime-split.md](feedback/synthetic/qa/2026-11-24-golden-runtime-split.md) | Golden hashes differ between Unity (Mono) and the sim tier (.NET 8) on main: stable in each, first divergence at tick 152 of Level1Solo by 1 ulp (Mono keeps float intermediates wider); per-golden table of pin, Unity value and recording tier |
| [art/reviews/hardlight-reference-r1.html](art/reviews/hardlight-reference-r1.html) | Tabbed artboard: style, crew and enemy 360 sheets, level concepts (published https://claude.ai/artifact/QJagHNsS4Ti134SE2f6ozT) |
| [art/prompts/_turnaround-template.txt](art/prompts/_turnaround-template.txt) | Prompt template for 360 reference sheets |
| [art/specs/ASSET-011-enforcer.md](art/specs/ASSET-011-enforcer.md) | Art spec: Enforcer 360 reference sheet |
| [art/specs/ASSET-012-tim-o-ink.md](art/specs/ASSET-012-tim-o-ink.md) | Art spec: Tim-o ink 360 reference sheet |
| [art/specs/ASSET-013-breaker.md](art/specs/ASSET-013-breaker.md) | Art spec: Breaker 360 reference sheet |
| [art/specs/ASSET-014-runner.md](art/specs/ASSET-014-runner.md) | Art spec: Runner 360 reference sheet |
| [art/specs/ASSET-015-support-frame.md](art/specs/ASSET-015-support-frame.md) | Art spec: Crew support frame 360 reference sheet |
| [art/specs/ASSET-016-longshot.md](art/specs/ASSET-016-longshot.md) | Art spec: Longshot 360 reference sheet |
| [feedback/human/lab/](feedback/human/lab/README.md) | Hardlight Lab (arena, spawn, possess, live tuning) and the Showroom; kr0's presets (JSON), Showroom notes and screenshots |
| [tuning-runs/lab-presets.jsonl](tuning-runs/lab-presets.jsonl) | Sweep rows appended by the Lab's preset Save (persona kr0-hand, source lab); checked by `tests/tuning/lab-presets-check.mjs` |
| [feedback/human/2026-11-02-megapolis-battlefields.md](feedback/human/2026-11-02-megapolis-battlefields.md) | kr0's marks on the megapolis battlefields, round 1 |
| [decisions/lore-decisions.md](decisions/lore-decisions.md) | Metr0niks lore decision history |
| [.claude/agents/implementer.md](.claude/agents/implementer.md) | Core: implementer (builds with tests) |
| [.claude/agents/reviewer.md](.claude/agents/reviewer.md) | Core: reviewer (reads the change cold) |
| [.claude/agents/verifier.md](.claude/agents/verifier.md) | Core: verifier (tests, plays, pushes) |
| [.claude/skills/gdd-designer/SKILL.md](.claude/skills/gdd-designer/SKILL.md) | What a GDD is (and isn't) |
| [BOARD.md](BOARD.md) | Metr0niks board |
| [CLAUDE.md](CLAUDE.md) | Metr0niks |
| [archive/gdd-2026-10-20.md](archive/gdd-2026-10-20.md) | Metr0niks GDD |
| [archive/gdd-2026-10-25-draft.md](archive/gdd-2026-10-25-draft.md) | Metr0niks GDD |
| [archive/gdd-2026-10-26-draft.md](archive/gdd-2026-10-26-draft.md) | Metr0niks GDD |
| [archive/gdd-2026-10-26.md](archive/gdd-2026-10-26.md) | Metr0niks GDD |
| [archive/gdd-2026-10-27.md](archive/gdd-2026-10-27.md) | Metr0niks GDD |
| [archive/gdd-decisions-2026-10-31.md](archive/gdd-decisions-2026-10-31.md) | Metr0niks GDD decisions, archived 2026-10-31 |
| [archive/board-2026-11-03.md](archive/board-2026-11-03.md) | Metr0niks board, full detail archived 2026-11-03 |
| [archive/board-2026-11-08.md](archive/board-2026-11-08.md) | Metr0niks board, full detail archived 2026-11-08 (every plan and note before the one-page cut) |
| [archive/board-2026-11-19.md](archive/board-2026-11-19.md) | Metr0niks board, full detail archived 2026-11-19 (every plan, hand-off and verifier note of the 2026-11-08 to 11-19 sprint) |
| [archive/board-2026-11-21.md](archive/board-2026-11-21.md) | Metr0niks board, full detail archived 2026-11-21 (every plan, build note and verifier note up to main dd9a7d31) |
| [archive/board-2026-11-29.md](archive/board-2026-11-29.md) | Metr0niks board, full detail archived 2026-11-29 (plan sections and build notes trimmed from the board, main 06d42a18) |
| [archive/gdd-decisions-2026-11-03.md](archive/gdd-decisions-2026-11-03.md) | Metr0niks GDD decisions, archived 2026-11-03 |
| [archive/gdd-decisions-2026-11-21.md](archive/gdd-decisions-2026-11-21.md) | Metr0niks GDD decisions, archived 2026-11-21 (sprint start trim) |
| [archive/gdd-decisions-2026-11-22.md](archive/gdd-decisions-2026-11-22.md) | Metr0niks GDD decisions, archived 2026-11-22 (D173/D174 fold trim) |
| [archive/gdd-decisions-2026-11-29.md](archive/gdd-decisions-2026-11-29.md) | Metr0niks GDD decisions, archived 2026-11-29 (milestone trim) |
| [archive/tdd-decisions-2026-11-29.md](archive/tdd-decisions-2026-11-29.md) | Metr0niks TDD decisions D43 to D45, archived 2026-11-29 (milestone trim) |
| [archive/tdd-decisions-2026-11-21.md](archive/tdd-decisions-2026-11-21.md) | Metr0niks TDD decisions D32 to D42, archived 2026-11-21 (sprint start trim) |
| [archive/tuning-history-2026-11-21.md](archive/tuning-history-2026-11-21.md) | Tuning history up to 2026-11-19, archived 2026-11-21 (the old tuning-runs README) |
| [research/2026-11-21-branch-cleanup.md](research/2026-11-21-branch-cleanup.md) | Branch cleanup list for kr0 (merged, live, not merged by commit) |
| [archive/handoff-gdd-prompt-2026-10-25.md](archive/handoff-gdd-prompt-2026-10-25.md) | Handoff prompt: finalize the Metr0niks GDD |
| [archive/handoff-gdd-prompt.md](archive/handoff-gdd-prompt.md) | Handoff prompt: push the Metr0niks GDD branch and finish the GDD |
| [archive/level-design-ink.md](archive/level-design-ink.md) | Metr0niks level design: the ink prototype's five zones |
| [archive/tdd-2026-10-20.md](archive/tdd-2026-10-20.md) | Metr0niks TDD |
| [archive/tdd-2026-10-26.md](archive/tdd-2026-10-26.md) | Metr0niks TDD |
| [archive/tdd-2026-10-27.md](archive/tdd-2026-10-27.md) | Metr0niks TDD |
| [archive/tdd-decisions-2026-11-18.md](archive/tdd-decisions-2026-11-18.md) | Metr0niks TDD decisions D13 to D31, archived 2026-11-18 |
| [archive/tdd-decisions-2026-10-31.md](archive/tdd-decisions-2026-10-31.md) | Metr0niks TDD decisions, archived 2026-10-31 |
| [archive/tuning-history-2026-10-29.md](archive/tuning-history-2026-10-29.md) | Metr0niks tuning history |
| [decisions/2026-10-28-economy-options.md](decisions/2026-10-28-economy-options.md) | Metr0niks economy options, Oct 28 |
| [decisions/2026-10-28-fun-pass-implementation-plan.md](decisions/2026-10-28-fun-pass-implementation-plan.md) | Metr0niks fun pass implementation plan |
| [decisions/2026-10-28-fun-pass.md](decisions/2026-10-28-fun-pass.md) | Metr0niks fun pass, Oct 28 |
| [decisions/2026-10-31-unity-multiplayer-prototype-plan.md](decisions/2026-10-31-unity-multiplayer-prototype-plan.md) | Unity multiplayer prototype plan |
| [decisions/2026-11-02-shared-rules-core.md](decisions/2026-11-02-shared-rules-core.md) | One shared rules core across prototypes, Hardlight as the default (TDD-D26, Accepted, built through stage 6) |
| [design/prototypes/README.md](design/prototypes/README.md) | Metr0niks prototypes: how specs relate to the GDD |
| [design/prototypes/hardlight.md](design/prototypes/hardlight.md) | Hardlight prototype spec: stack, scale, controls, dev tools |
| [design/prototypes/hardlight-tdd.md](design/prototypes/hardlight-tdd.md) | Hardlight prototype TDD: assemblies, rules core, netcode, saves, tests |
| [design/prototypes/metrolab.md](design/prototypes/metrolab.md) | Metro Lab prototype spec: the level picker (Hardlight's level, FrameMech sandbox, procedural city, Showcase Street), scale, keys, F2 knobs, presets |
| [design/prototypes/metrolab-tdd.md](design/prototypes/metrolab-tdd.md) | Metro Lab prototype TDD: assemblies, the move out of Legacy, plan and determinism, levels and the Hardlight dependency, Showcase, prop and decal layer, tests, budgets |
| [design/prototypes/voxel2-tdd.md](design/prototypes/voxel2-tdd.md) | Voxel2 prototype TDD: import, materials, robots, drive, part kit, tests |
| [design/prototypes/voxel2.md](design/prototypes/voxel2.md) | Voxel2 prototype spec: the voxel exploration scene |
| [design/legacy/voxel-tdd.md](design/legacy/voxel-tdd.md) | Metr0niks voxel TDD (legacy browser build), frozen 2026-11-06 |
| [design/legacy/voxel-gdd.md](design/legacy/voxel-gdd.md) | Metr0niks voxel GDD (legacy), frozen 2026-11-03 |
| [decisions/gdd-decisions.md](decisions/gdd-decisions.md) | Metr0niks GDD decision history |
| [decisions/tdd-decisions.md](decisions/tdd-decisions.md) | Metr0niks TDD decision history |
| [design/gdd-template.md](design/gdd-template.md) | GDD template |
| [design/gdd.md](design/gdd.md) | Metr0niks GDD: the game (Hardlight) as it plays |
| [tools/web/README.md](tools/web/README.md) | Web stack: build.sh, serve.mjs and its API, the local-only dashboard, feedback:pull, the data folder and the surface field, auto deploy of main (autodeploy.sh, systemd units, releases, rollback) |
| [tools/editors/README.md](tools/editors/README.md) | Editor cap (6 Unity Editors, 3 utest runners, `npm run editor:slot`), memory sentinel (every minute: stale shm, orphaned and hung batch runs, pressure) and idle Editor closer (every 5 minutes) |
| [tools/watchdog/README.md](tools/watchdog/README.md) | Claude desktop watchdog: reopens the app when it is gone, logs why (every minute) |
| [tests/sim/README.md](tests/sim/README.md) | The test pyramid (kr0 2026-11-23): tiers 0 node, 1 sim (`npm run simtest`, engine-free EditMode tests under plain `dotnet test`, no Editor), 2 fast Unity (`npm run utest`), 3 nightly (`[Category("Nightly")]`, PlayMode); how the sim build picks files and installs .NET 8 |
| [tools/utest/README.md](tools/utest/README.md) | `npm run utest`: Unity tests for agents. Picks the classes a change needs (`--changed`), skips classes that already passed on the same unity/ tree (shared cache), runs the rest as a few batchmode shards in parallel in warm pool folders `~/Developer/Metr0niks-run-<n>` |
| [tools/desk/README.md](tools/desk/README.md) | Project Desk M1: the Review Desk read only at full size on kr0's PC (npm run desk, 127.0.0.1:4317), /media allowlist and thumbnails, Cloudflare Access JWT check, pull loop, systemd user unit |
| [webapp/README.md](webapp/README.md) | Firebase web app (TDD-D53): hosting config, guest and Google sign-in, Firestore cloud save rules, stage.mjs, console setup and deploy |
| [tools/web/systemd/](tools/web/systemd/) | systemd user units for the web server, dashboard and auto deploy timer (copies of what runs in ~/.config/systemd/user) |
| [tests/web/deploy-check.mjs](tests/web/deploy-check.mjs) | Auto deploy decisions: changed paths, retries, Editor cap, keep 3 releases, link swap |
| [design/plans/2026-11-20-foundry-city-kit.md](design/plans/2026-11-20-foundry-city-kit.md) | Foundry Belt city kit build plan: kit meshes as a view layer over the voxel district, the performance budget for desktop and WebGL, the Blender asset pipeline, five slices (slice 1 view only), risks, questions for kr0; TDD-D52 |
| [design/plans/2026-11-21-campaign-crackdown.md](design/plans/2026-11-21-campaign-crackdown.md) | Campaign Crackdown proposal: one meter for the whole campaign (Risk of Rain 2 clock), tier thresholds, death, Plans and Wipe; GDD-D154 |
| [design/plans/2026-11-22-undercity-improvement.md](design/plans/2026-11-22-undercity-improvement.md) | Undercity improvement plan (proposed, for kr0): massing, Kowloon stacks, favela terrace, neon sign kit, set dressing, light and mood, landmarks in 7 phases with costs against the web budget and 8 decisions; layout and look halves in feedback/synthetic/city-planner and tech-artist |
| [design/plans/2026-11-23-dao-shop-mission-modifiers.md](design/plans/2026-11-23-dao-shop-mission-modifiers.md) | Dao buys and sells, Spooky J fits (GDD-D184); contracts, conditions and twists roll per mission and show on the drop splash, the Esc menu and the city map (GDD-D185): slices A to F with claims, and the pool table of every built and design-only modifier by mission kind (both Proposed) |
| [design/plans/2026-11-23-mission-modifiers-overview.html](design/plans/2026-11-23-mission-modifiers-overview.html) | Overview page of every contract, condition and twist (effect, in-game line, mission kinds it rolls on under GDD-D185); published as the artifact https://claude.ai/artifact/AkTo36kTSguPLYnNnpCLGV |
| [design/handoffs/2026-11-23-test-pass.md](design/handoffs/2026-11-23-test-pass.md) | Handoff for the final full Unity test pass on main: how to run it, runner and sentinel notes, open reds by owner, the open BACK TO THE GARAGE item |
| [design/plans/2026-11-23-authored-maps.md](design/plans/2026-11-23-authored-maps.md) | Shared authored-map format (`Resources/Maps/<map>.json`, format 1) and loader contract (`Gen/Maps/AuthoredMap`: Parse, Build), kit-agnostic shape registry, view mesh naming, validation rules and versioning; the Undercity (pass C) and the Foundry author their maps in it |
| [design/plans/2026-11-23-convoy-fun-rounds.md](design/plans/2026-11-23-convoy-fun-rounds.md) | Convoy fun rounds after the 2026-11-22 playtest: round 1 (solo and duo tuning, clock shape, fork, left pilot, bail and Sweep fixes, race views and Krew radio), level questions for kr0, art suggestions; later rounds append; GDD-D175, GDD-D176 (Proposed) |
| [design/plans/2026-11-23-foundry-authored-map.md](design/plans/2026-11-23-foundry-authored-map.md) | Foundry Belt as one authored map (GDD-D194 Proposed): bake the best seed into the shared map file `foundry.json`, hand-edit a tight 24 m Convoy lane with chokes, pockets and six crew-fired hazards; slices M0 to M7 |
| [design/plans/2026-11-24-foundry-megafactory.md](design/plans/2026-11-24-foundry-megafactory.md) | The Foundry as a mega factory: why it reads as a town, which parts go inside (the casting hall first), and the work in hand-off slices S1-S11 with Blender packages (ASSET-106) and kr0's decisions |
| [design/plans/2026-11-25-shootable-hazards.md](design/plans/2026-11-25-shootable-hazards.md) | Shootable crew hazards in every mission (GDD-D206 Proposed): the Convoy's hazard rules generalized to the Uplink and Sabotage, Burst and Live built, Foundry and Undercity hazard spots (kind, trigger, rect), tests, views, claims; slices A (sim), B (Foundry), C (Undercity) |
| [design/plans/2026-11-24-foundry-casting-hall.md](design/plans/2026-11-24-foundry-casting-hall.md) | The first Foundry interior: the casting hall over the Convoy run (sizing, portals, bays, decks, cranes, what moves, the Convoy thread's 13 under-a-roof items, slices e, f, g) |
| [design/handoffs/2026-11-29-foundry-megafactory.md](design/handoffs/2026-11-29-foundry-megafactory.md) | Foundry mega factory on hold (kr0 2026-11-28): what is on main, what is on the WIP branch, next steps in order, open assumptions and kr0's unanswered calls |
| [art/drafts/ASSET-106/r1/](art/drafts/ASSET-106/r1/) | Foundry mega factory Blender drafts r1 (not canon): preview sheets `hall-sheet.png` (S6 hall shell, 40 m clear, ladle crane, mezzanines), `megaworks-sheet.png` (S3 pipe sea, giant pipes, 40 m pipe bridge, stoves, 90 m chimney), `ducts-sheet.png` (S11 duct walls, fume ducts, hood); GLBs in `meshes/`, scripts in `art/hardlight/kit/foundry/blender/{hall,megaworks,ducts}/` |
| [art/hardlight/playtest/2026-11-24-foundry-smog/](art/hardlight/playtest/2026-11-24-foundry-smog/) | Foundry `look smog` captures: rounds 1-3 of the smog sky (r1/, r2/, top level), F3 molten glow (f3/) and F4 smoke columns (f4/), each with a README, median luma and a verdict against the 2D mock |
| [design/plans/2026-11-21-convoy-race.md](design/plans/2026-11-21-convoy-race.md) | Convoy race and the Relink spike plan: lockdown clock, overtime, clamps, five stops, midpoint bail-out, after-delivery wipe; the Night Bazaar revive chip; tunables, HUD, co-op, 39 tests, review fold, claims in two slices; GDD-D161, GDD-D162, LORE-D9 (Proposed) |
| [design/plans/2026-11-21-district-crackdown.md](design/plans/2026-11-21-district-crackdown.md) | District Crackdown proposal: one meter per op run, a team wipe loses the op, endless tiers with a patrol director, a high score per district, saved games; GDD-D158 (Proposed) |
| [design/plans/2026-11-18-online-play-plan.md](design/plans/2026-11-18-online-play-plan.md) | Online play plan: WebGL on Firebase Hosting, guest and Google sign-in, telemetry and heat maps, feedback tool, web versus Steam; TDD-D44 |
| [design/plans/2026-11-16-foundry-belt-build-plan.md](design/plans/2026-11-16-foundry-belt-build-plan.md) | Foundry Belt and remaining mechanics build plan: slice order (ops and save, Foundry generator, raid kinds, Convoy, Strike, op flow, city map and Safehouse, sniper team, hazards, then campaign slices 3 to 6 and the backlog), tunables, TDD-D37 to D41, risks, open calls |
| [design/plans/2026-11-16-foundry-belt-district.md](design/plans/2026-11-16-foundry-belt-district.md) | Foundry Belt district design (op 2): layout, hazards, Convoy, Strike, uplink raid, look |
| [design/plans/2026-11-16-campaign-spec.md](design/plans/2026-11-16-campaign-spec.md) | Campaign spec (proposed): First Light, garage, city map, ops, frames, trees, mods, economy; GDD-D123 to D127 |
| [design/plans/2026-11-16-world-and-depth.md](design/plans/2026-11-16-world-and-depth.md) | World and depth pass: critique and proposal (city map, ops, frames, simpler loadout, First Light) |
| [design/backlog.md](design/backlog.md) | Metr0niks design backlog: designed content not yet in the game |
| [archive/gdd-2026-11-15.md](archive/gdd-2026-11-15.md) | Metr0niks GDD, archived 2026-11-15 (the last general-rules version, design units) |
| [design/level-design.md](design/level-design.md) | Metr0niks level design: Overpass Sector 4 (five sectors) |
| [design/open-questions.md](design/open-questions.md) | Metr0niks open questions |
| [design/proposals.md](design/proposals.md) | Metr0niks proposals |
| [design/tdd.md](design/tdd.md) | Metr0niks TDD: general technical design (every prototype follows it) |
| [feedback/human/2026-10-28-tim-o-animation-review.md](feedback/human/2026-10-28-tim-o-animation-review.md) | Tim-o animation review: kr0's comments |
| [feedback/synthetic/2026-10-26-gdd-critique.md](feedback/synthetic/2026-10-26-gdd-critique.md) | Metr0niks GDD critique, Oct 26 |
| [feedback/synthetic/2026-10-28-fun-pass-critique.md](feedback/synthetic/2026-10-28-fun-pass-critique.md) | Metr0niks fun pass critique, Oct 28 |
| [feedback/synthetic/2026-10-28-ink-enemy-animation-review.md](feedback/synthetic/2026-10-28-ink-enemy-animation-review.md) | Ink enemy animation review: first pass |
| [feedback/synthetic/2026-10-28-tim-o-animation-review.md](feedback/synthetic/2026-10-28-tim-o-animation-review.md) | Tim-o animation review |
| [feedback/synthetic/2026-10-29-mobile-ui-critique.md](feedback/synthetic/2026-10-29-mobile-ui-critique.md) | Mobile UI lab critique |
| [feedback/synthetic/2026-11-01-unity-scuttler-bulwark.md](feedback/synthetic/2026-11-01-unity-scuttler-bulwark.md) | Unity prototype: Tick drone packs and the Bulwark plan review |
| [feedback/synthetic/2026-10-29-tim-o-guided-run-review.md](feedback/synthetic/2026-10-29-tim-o-guided-run-review.md) | Tim-o guided run review |
| [feedback/synthetic/2026-10-29-tim-o-puppet-rig-review.md](feedback/synthetic/2026-10-29-tim-o-puppet-rig-review.md) | Tim-o puppet rig review, rounds 1 and 2 (29 October 2026) |
| [feedback/synthetic/gdd-review-2026-10-25/SYNTHESIS.md](feedback/synthetic/gdd-review-2026-10-25/SYNTHESIS.md) | Metr0niks GDD review: synthesis |
| [feedback/synthetic/gdd-review-2026-10-25/adversarial-qa.md](feedback/synthetic/gdd-review-2026-10-25/adversarial-qa.md) | Adversarial QA — Round 1 |
| [feedback/synthetic/gdd-review-2026-10-25/business-analyst.md](feedback/synthetic/gdd-review-2026-10-25/business-analyst.md) | Production/Business Analyst — Round 1 |
| [feedback/synthetic/gdd-review-2026-10-25/feasibility-lead.md](feedback/synthetic/gdd-review-2026-10-25/feasibility-lead.md) | Technical Feasibility Lead — Round 1 |
| [feedback/synthetic/gdd-review-2026-10-25/narrative-critic.md](feedback/synthetic/gdd-review-2026-10-25/narrative-critic.md) | Narrative Critic — Round 1 |
| [feedback/synthetic/gdd-review-2026-10-25/player-psychologist.md](feedback/synthetic/gdd-review-2026-10-25/player-psychologist.md) | Player Psychologist — Round 1 |
| [feedback/synthetic/gdd-review-2026-10-25/prototype-reconciliation.md](feedback/synthetic/gdd-review-2026-10-25/prototype-reconciliation.md) | Metr0niks GDD review: reconciliation with the prototype |
| [feedback/synthetic/gdd-review-2026-10-25/systems-designer.md](feedback/synthetic/gdd-review-2026-10-25/systems-designer.md) | Systems Designer — Round 1 |
| [research/2026-11-13-hardlight-ui-review/README.md](research/2026-11-13-hardlight-ui-review/README.md) | Hardlight UI review round 2: every screen critiqued on the current build, fixes, and the ASSET-052..061 mockups (`mockups.html`) |
| [research/2026-11-16-hardlight-code-review.md](research/2026-11-16-hardlight-code-review.md) | Hardlight code and architecture review (2026-11-16): prioritized findings, dead code, the `Separate()` grid, animation (all procedural today; hybrid clip plan), consolidation batches |
| [research/2026-11-04-asset-packs.md](research/2026-11-04-asset-packs.md) | Asset packs for the final art direction: isometric packs, modular and rigged mech packs, generate vs buy, shortlist |
| [research/2026-11-04-ink-shader-approach.md](research/2026-11-04-ink-shader-approach.md) | kr0's ink shader references: It's All Over recipe, Golus wide outlines, Jet Set Radio direction |
| [research/2026-10-29-action-sprite-studio-runs.md](research/2026-10-29-action-sprite-studio-runs.md) | Action Sprite Studio: what the Tim-o runs were given, and how to run it better |
| [research/2026-10-29-iso-sprite-workflows.md](research/2026-10-29-iso-sprite-workflows.md) | Frame-by-frame isometric sprites from AI: Scenario, the wider field, and the 3D route |
| [research/2026-10-29-puppet-rig-workflows.md](research/2026-10-29-puppet-rig-workflows.md) | From AI art to a rigged cut-out puppet: workflows, tools, and what Scenario offers |
| [research/mech-games-2026-10-26.md](research/mech-games-2026-10-26.md) | What makes mech games fun: research for Metr0niks |
| [research/mobile-mech-ux-2026-10-29.md](research/mobile-mech-ux-2026-10-29.md) | Mobile mech and shooter UX: what the mobile UI lab borrows |
| [tuning-runs/README.md](tuning-runs/README.md) | Metr0niks tuning history |
| [release/hardlight-2026-11-18-notes.md](release/hardlight-2026-11-18-notes.md) | Hardlight 2026-11-18 release notes (Crackdown, monsters harder GDD-D138, buildings, UI; protocol 15, no backcompat) |
| [release/hardlight-2026-11-18-ready.md](release/hardlight-2026-11-18-ready.md) | Hardlight 2026-11-18 ready-to-push report: build paths, preflight, tests, butler commands (kr0 runs them) |
| [release/hardlight-2026-11-21-notes.md](release/hardlight-2026-11-21-notes.md) | Hardlight 2026-11-21 release: build 2026-11-21.3231134e on windows-hardlight, linux-hardlight and web-hardlight; Mac dropped; checks, contents, what is parked |
| [tuning-runs/2026-11-18-monsters-harder.md](tuning-runs/2026-11-18-monsters-harder.md) | GDD-D138 monsters harder: before and after survival numbers |
| [tuning-runs/2026-11-19-smarter-mobs.md](tuning-runs/2026-11-19-smarter-mobs.md) | GDD-D145 to D147 smarter mobs: camper and ace against main, still-pilot probes, boss phase reach, the QA1 quiet gap |
| [tuning-runs/2026-11-21-convoy-gate-solo.md](tuning-runs/2026-11-21-convoy-gate-solo.md) | GDD-D169 tuning: the furnace gate solo sweep (R0 to R3, solo/duo, ace/kiter, seeds 1-40, staged and natural), the truck damage by source, R1 shipped; rows in the matching `.jsonl` |
| [tuning-runs/2026-11-21-op2-fixes.md](tuning-runs/2026-11-21-op2-fixes.md) | GDD-D156, D157 op 2 fixes: camp share by CampBox 8 to 12 (ace, camper, dash shuttle), the Convoy act-2 leg solo with no resume, QA-1 to 3 reruns; rows in the matching `.jsonl` |
| [art/characters/tim-o/reference.html](art/characters/tim-o/reference.html) | Tim-o reference (canon only) |
| [research/2026-10-31-procedural-voxel-cityscapes.md](research/2026-10-31-procedural-voxel-cityscapes.md) | Procedural voxel cityscapes: performant Unity approaches and five concepts |
| [research/2026-10-31-unity-prototype-findings.md](research/2026-10-31-unity-prototype-findings.md) | Unity prototype findings |
| [art/city-concepts/generate.py](art/city-concepts/generate.py) | Script that draws the five cityscape concept sketches (SVG, plus PNG previews) |
| [design/concepts/README.md](design/concepts/README.md) | Metr0niks: six design concepts (overview, comparison, backlog) |
| [design/concepts/01-hardlight-raid.md](design/concepts/01-hardlight-raid.md) | Concept 1: Hardlight Raid (third person) |
| [design/concepts/02-twin-seat.md](design/concepts/02-twin-seat.md) | Concept 2: Twin Seat (first-person cockpit) |
| [design/concepts/03-skyline-cut.md](design/concepts/03-skyline-cut.md) | Concept 3: Skyline Cut (2.5D side-on) |
| [design/concepts/04-netsight.md](design/concepts/04-netsight.md) | Concept 4: Netsight (asymmetric) |
| [design/concepts/05-redline-transit.md](design/concepts/05-redline-transit.md) | Concept 5: Redline Transit (chase camera, transforming mechs) |
| [design/concepts/06-cold-boot.md](design/concepts/06-cold-boot.md) | Concept 6: Cold Boot (tactical, cinematic camera) |
| [art/concepts/prompts.md](art/concepts/prompts.md) | Concept key art: prompts and settings |
| [art/voxel-boards/README.md](art/voxel-boards/README.md) | Metr0niks voxel art boards for a 10 m mech: A Street Block, B Grime Micro, C Hardlight and D Prototype One (the original prototype look); the four boards are the PNGs beside it, including d-prototype-one.png |
| [feedback/synthetic/2026-11-01-voxel-art-boards.md](feedback/synthetic/2026-11-01-voxel-art-boards.md) | Voxel art boards review |
| [feedback/synthetic/2026-11-02-grime-micro-look.md](feedback/synthetic/2026-11-02-grime-micro-look.md) | Unity prototype: Grime Micro look review |
| [art/unity-proto/](art/unity-proto/) | Unity prototype captures, including the Grime Micro set |
| [feedback/synthetic/2026-11-01-voxel-boards-round-2.md](feedback/synthetic/2026-11-01-voxel-boards-round-2.md) | Voxel boards round 2 review (board D, the 10 m rescale) |
| [feedback/synthetic/2026-11-01-six-concepts-review.md](feedback/synthetic/2026-11-01-six-concepts-review.md) | Six concepts review |
| [research/2026-11-01-design-workflow-notes.md](research/2026-11-01-design-workflow-notes.md) | Design workflow notes: the six-concepts round |
| [design/concepts/hardlight-netsight.md](design/concepts/hardlight-netsight.md) | Hardlight Raid with Netsight: the chosen direction |
| [art/boards-hardlight/README.md](art/boards-hardlight/README.md) | Hardlight Raid art boards |
| [art/boards-hardlight/index.html](art/boards-hardlight/index.html) | Hardlight Raid art boards: review page |
| [art/raid-lab/index.html](art/raid-lab/index.html) | Ink Raid Lab captures (procedural Hardlight Raid districts) |
| [art/metro-lab/](art/metro-lab/) | Metro Lab verifier captures (Unity, seed 4, 1920 x 1080): overview, avenue canyon, plaza siege, stacked interchange |
| [feedback/synthetic/2026-11-01-raid-lab.md](feedback/synthetic/2026-11-01-raid-lab.md) | Reviewer report: Raid Lab |
| [feedback/synthetic/2026-11-01-net-poc.md](feedback/synthetic/2026-11-01-net-poc.md) | Net POC review |
| [feedback/synthetic/2026-11-02-hardlight-m1-review.md](feedback/synthetic/2026-11-02-hardlight-m1-review.md) | Hardlight Raid M1 review, rounds 1 and 2 (implementer and juicer passes) |
| [level-concepts/ink-raid/index.html](level-concepts/ink-raid/index.html) | Ink Raid Lab (web twin of the Unity raid generator) |
| [research/2026-11-01-ink-poc-findings.md](research/2026-11-01-ink-poc-findings.md) | Ink proof of concept in Unity: findings, art workflow, do we need Blender |
| [research/2026-11-01-playtest-pipeline.md](research/2026-11-01-playtest-pipeline.md) | Two-player net test and playtest pipeline |
| [research/2026-11-02-hardlight-slice-gaps.md](research/2026-11-02-hardlight-slice-gaps.md) | Hardlight Raid slice (a separate prototype): GDD parts as a checklist, what exists, the POC per part, milestones M1 to M4 |
| [research/2026-11-03-metro-lab-approach-review.md](research/2026-11-03-metro-lab-approach-review.md) | Metro Lab architecture read: keep plan-then-chunks; districts first, graph networks, hybrid geometry, POI pass, retire Legacy |
| [research/2026-11-07-metro-lab-handoff.md](research/2026-11-07-metro-lab-handoff.md) | Metro Lab restart handoff (2026-11-07): prompt, where things live, state, first decisions (out of Legacy, spike, showcase, level design) |
| [research/2026-11-08-hardlight-next-steps.md](research/2026-11-08-hardlight-next-steps.md) | Hardlight state and ranked next steps (2026-11-08) from the reviewer and playtester reads |
| [design/plans/2026-11-08-hardlight-plan.md](design/plans/2026-11-08-hardlight-plan.md) | Hardlight master plan (2026-11-08): workstreams A to K (approved with changes 2026-11-10) with files, routes, tests and the Approve block |
| [design/plans/2026-11-11-revive-tandem-plan.md](design/plans/2026-11-11-revive-tandem-plan.md) | Workstream G plan (2026-11-11): co-op revive at wave clears and Tandem (GDD-D98); build after D and E; four open questions for kr0 |
| [HANDOFF.md](HANDOFF.md) | Start here in a fresh clone and session (2026-11-10): machine setup, first prompt, state, start order for workstreams A to K |
| [research/2026-11-10-machine-migration.md](research/2026-11-10-machine-migration.md) | Windows to Ubuntu move (2026-11-10): local-only work backed up as `backup/windows-2026-11-10/*` branches, what is not in git, new-machine checklist |
| [archive/claude-project/README.md](archive/claude-project/README.md) | Copy of the Claude project (memory files, project files) stored in git before the machine move |
| [research/2026-11-03-hardlight-ui-review/HANDOFF.md](research/2026-11-03-hardlight-ui-review/HANDOFF.md) | Hardlight UI review: critique, 3 options per screen, garage people; review page source and handoff |
| [art/ink-poc/captures/](art/ink-poc/captures/) | Ink PoC game view captures and board side-by-sides |
| [submissions/assignment-3-agent-crew/README.md](submissions/assignment-3-agent-crew/README.md) | Assignment #3 submission: a runnable four-agent crew (architect, lore writer, narrative check, verifier) that writes lore-grounded item and bark text; Mermaid diagram, sample runs |
| [submissions/assignment-6-style-guide-agent/README.md](submissions/assignment-6-style-guide-agent/README.md) | Assignment #6 submission: the Style Guide Agent, a Generator, Evaluator and Refiner loop that scores Metr0niks text against 18 cited rules ([tools/style/guide.md](tools/style/guide.md)); SUMMARY.md and logged runs |
| `design/plans/2026-11-23-undercity-look-swarm.md` | Undercity look swarm: shared rules and one brief per work stream (S1 to S9) of the look critique, with claims, steps, accept checks and what each waits on |
| `design/handoffs/2026-11-23-undercity.md` | Undercity thread handoff: pass C done (authored 768 x 512 map, whole kit buildings, 3 relays GDD-D197), open look streams from the critique, reds, kr0 rulings, key files |
| `design/handoffs/2026-11-23-foundry.md` | Foundry thread handoff: done, open reds, furnace read, key files, kr0 rulings |
| `design/reports/2026-11-24-foundry-megafactory-critique.md` | Foundry Belt mega factory critique (kr0 2026-11-24): why it reads as a town, the casting hall proposal, scope options A/B/C and the hand-off work breakdown; proposed |
| `design/reports/2026-11-24-foundry-interior-feasibility.md` | Architect's feasibility study of a roofed megahall on the Foundry map: world, camera, sky assumptions, slices |
| `feedback/synthetic/city-planner/2026-11-24-foundry-megafactory-critique.md` | City-planner layout critique and zone re-plan for the Foundry as one works |
| `feedback/synthetic/tech-artist/2026-11-24-foundry-megafactory-look.md` | Tech-artist look critique of the Foundry: smog grade, works palette, molten glow, packages F1 to F11 |
| `art/specs/ASSET-105-foundry-megafactory-gaps.md` | Foundry kit gap list for a megahall interior and megaworks exterior; Blender packages WP-A to WP-D; proposal |
