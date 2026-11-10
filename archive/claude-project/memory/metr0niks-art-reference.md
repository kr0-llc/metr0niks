---
name: metr0niks-art-reference
description: Hardlight Raid ink reference art (2026-11-02): style guide in RAG, 360 sheets for every crew and government unit, kr0's marks and open decisions, Scenario spend
metadata:
  type: project
  modified: 2026-11-02T05:23:11.337Z
---

kr0 (2026-11-02) asked for reference art for everything (enemy units, player units, level concepts) so the RAG keeps art consistent; goal is to define the art style, from the Hardlight ink boards and Tim-o's art.

- Style guide: `art/style/hardlight-ink.md`, indexed by the RAG as kind "style" together with `art/bible.md`. Hardlight Raid = ink look; government units and lasers are red (canon); pink/cyan crew only.
- 360 sheets (Tim-o layout: front, side, back, 3/4 front, 3/4 rear, cream paper): specs ASSET-005..016 (enemies riot drone, police walker, rooftop sniper, Scuttler, Bulwark, Warden, Enforcer; crew Tim-o ink, Breaker, Runner, support frame, Longshot). Drafts in `art/drafts/ASSET-NNN/`. Review artboard round 1: https://claude.ai/artifact/QJagHNsS4Ti134SE2f6ozT
- kr0's marks so far: ASSET-002 avenue = keep as concept art; others fix (police walker less van, sniper keeps two legs, Scuttler no gun, Bulwark wields shield, Warden more menacing). Marks are in each spec and `feedback/human/`.
- kr0 decided 2026-11-02 05:39Z: the crew support frame is called **Support** for now; mechs are **8 m** for now (was 10 m; Raid Lab walk rules and scale cues need updating); every unit sheet gets a little lore. Round 1 marks: keep police walker, rooftop sniper, Bulwark; fix Tim-o, Runner (more canine, can transform to sprint as a canine mech with boosters), riot drone (four rotors), Scuttler (one eye design, consistency), Warden (quadruped legs consistent across poses), avenue/plaza/interchange (crew at most 4, units must come from the reference sheets). LORE-D1 still open.
- Round 2 (2026-11-02 ~06:00Z): artboard https://claude.ai/artifact/7jrhJgdywMe5fuy18GAMpy; canon: police walker, rooftop sniper, Bulwark (`art/characters/<name>/`); unit lore proposed in `art/style/unit-lore.md` (RAG-indexed); lore id frame.warden kept, "Warden" is only an alias for Support; enemy heights scale with the 8 m mech (Warden 28 m); Raid Lab and voxel boards still at 10 m. Open for kr0: LORE-D1, LORE-D2 (lore bible 10 m -> 8 m), police walker back turret vs GDD, Warden claw arms; narrative concerns in `feedback/synthetic/narrative-consistency/2026-11-02-unit-codex.md`.
- kr0 06:39Z: canon = police walker (no turret), sniper, Scuttler, Bulwark, Enforcer, Warden (big-eye sheet), Tim-o; Runner reference = 3 boards (standing r2, transformed sprint form, transforming). Metro Lab scene = level only, no units.
- Scenario spend: ~1,060 CU over four rounds (2026-11-02). Gemini 3.1 Flash Image via Scenario, ~20 CU per 2K sheet; it still draws view labels; max 7 parallel jobs.
- Art runs happen on kr0's PC via Remote Control (Scenario MCP); the cloud thread relays.

**Why:** later threads must use the style guide and the canon sheets, and not regenerate what kr0 has marked.
**How to apply:** before any art prompt, `npm run lore:ask` the style guide; after kr0's keeps, move sheets to `art/characters/<name>/canon/` + `reference.html`. Related: [[metr0niks-raid-lab]], [[metr0niks-agent-crew-lore]].
- Metro Lab: paused 06:48Z, resumed 17:27Z (kr0). First version on main ~17:50Z: `unity/Assets/Scenes/MetroLab.unity`, worktree F:\Developer\Metr0niks-metrolab. kr0 (17:36Z) wants Metro Lab to be the ONE level lab: consolidate Raid Lab and City Lab into it (reuse their Gen as libraries, Hardlight depends on them; retire the old scenes to unity/Assets/_Archive/ after verify). Ink look + level design from the style guide. Controls: WASD fly, right-drag look, Q/E, Shift x4, 1-4 presets, [ ] or R seed, M mech marker, K skyline.
- PAUSED 2026-11-02 22:44Z (kr0, tokens): Metro Lab readability slice (city-planner's 5 Highs + trim dressing) paused mid-slice. Handoff: /mnt/project-files/handoffs/metro-lab-handoff-2026-11-02.md. POI/trim round 2 marks pending: https://claude.ai/artifact/FQUUu4HqWQ7qq7MTTmS3yD. Open lore: who leads the State.
