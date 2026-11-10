---
name: metr0niks-agent-crew-lore
description: kr0's 2026-11-02 ask for three specialist agents, a lore bible as single source of truth, RAG, and CrewAI; proposal status
metadata:
  type: project
  modified: 2026-11-02T01:12:41.703Z
---

kr0 (2026-11-02) wants three more specialist agents: exploit hunter, narrative consistency, game feel (should use the "game-feel-optimization" skill from mcpmarket). Each needs an input format, output schema and hard limits. Also a shared lore bible as the single source of truth for all agents, with GDD + lore + docs as a RAG source for dialogue, quest/item descriptions, NPC backstories. And adopt the CrewAI plugin; review the game-build-team skill.

Built and pushed to main 2026-11-02 (TDD-D25, accepted): four specialists in .claude/agents (exploit-hunter, narrative-consistency, game-feel, lore-writer), read-only/proposal-only; reports are JSON validated by tests/crew/report-check.mjs against tools/schemas/specialist-report.schema.json. lore/ is the fiction's source of truth (18 proposed entries, none canon; kr0 makes canon via LORE-Dn rows in decisions/lore-decisions.md). RAG: tools/rag BM25, npm run lore:ask / lore:get / lore:check, in npm test.

kr0 decided (2026-11-02): no CrewAI; Claude orchestrates subagents. Lore writer wanted. kr0 installed the CrewAI plugin and opened mcpmarket anyway.
game-feel-optimization = rbergman/dark-matter-marketplace plugin dm-game, skill game-feel; vendored with game-balance into .claude/skills/. mcpmarket now reachable; skillsdirectory.com still not; raw.githubusercontent.com works.

**Why:** kr0 wants the crew to help build the game, not add process.
**How to apply:** architect plans end with a Specialists line; gameplay slices need game-feel not `block` to be Done. Related: [[metr0niks-six-concepts]].

Update 2026-11-02 (doc comments): kr0 said the project is past the prototype phase and wants the final workflow tested now, so the logic-then-juice split was added: `juicer` agent (views/shaders only, proves Sim/ untouched by diff hash). Pipeline: architect, implementer, juicer, reviewer, verifier, then game-feel fun gate. kr0 asked whether to convert game-build-team to Unity; answered no literal port, the verifier already has the Unity equivalents.

The only crew doc (the proposal doc was deleted at kr0's request, 2026-11-02): https://claude.ai/artifact/3173kjZxjXU1HQSHaoYS9E. kr0 wants next steps in the thread, not in the doc.

Crew is the default (kr0, 2026-11-02, commit 0dfd980): CLAUDE.md step 3 sends every change to the game through `.claude/skills/metr0niks-crew/SKILL.md` (route table, hand-offs). Cloud threads cannot call `.claude/agents` by name (confirmed twice; repo skills not listed either): launch `general-purpose` with the agent body + "Your tools are limited to: ..." + task; Read skills by path. npm test keeps CLAUDE.md, runbook and agents in step.

Update 2026-11-02 (kr0 added the Unity plugin skills): `.claude/skills/metr0niks-unity` (own text from akiojin unity-development + official unity:* routing), `art-director` agent, art workflow `art/README.md` + `art/bible.md` + `art/specs/ASSET-NNN`, Gemini scripts `npm run lore:cowrite` / `art:gemini` (tools/gemini). kr0 said Gemini is for lore co-writing and the key is provided, but in the cloud thread the proxy answered `injection failed` for generativelanguage.googleapis.com and no GEMINI_API_KEY env exists, so no live Gemini call yet. Still `injection failed` in a fresh thread after kr0 replaced the secret (2026-11-02 03:12Z). Scenario injection works.


RAG art (2026-11-02 ~20:10Z, main a854af2/d076191): `npm run art:find -- "<subject>"` returns every art/specs ASSET with status (canon = kr0 approved), canon paths, reference page, drafts. Before 2026-11-02 agents barely used the RAG (only narrative-consistency ran lore:check; architect/city-planner/game-feel have no Bash). Now the crew skill makes the orchestrator paste a `RAG context:` (lore:ask + art:find hits) into every agent prompt; tests/tools/rag-art-check.mjs enforces it.
