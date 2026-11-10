---
name: metr0niks-rag-system
description: RAG and lore system as of 2026-11-04: rag:context packs, rag:eval benchmark, NPC profiles and flags, critic agent and generate-5-keep-3
metadata:
  type: project
  modified: 2026-11-04T03:06:40.006Z
---

Built 2026-11-04 on main (43746b5), doc `tools/rag/README.md` (copy in /mnt/project-files/rag/).
- Every agent prompt starts with `npm run rag:context -- "<task>" --for <agent>` (world rules, sections, art paths, NPC cards).
- `npm run rag:eval` in npm test against `tools/rag/eval/baseline.json`; 8 `heldout` queries never used for tuning. Skill `.claude/skills/rag-eval`.
- NPC format: Voice with Personality/Speech/Behavior, Backstory, relation `flag` + `note`; `npm run lore:npc`. Flags may be one-sided (default chosen, kr0 not yet asked to confirm).
- Generate 5, keep 3: lore-writer `generate` mode, `critic` agent, `npm run lore:critic`. Art-director per-run cap is 4 images (not raised).
- Open for kr0: pick Dz33 voice 1, 3 or 5 (`content/text/_proposed/2026-11-04-dz33-voice.yaml`); Dz33 vs char.crew-hacker share name/alias.

**Why:** kr0 wants the lore DB as single source of truth with a lore agent and adversarial critic.
**How to apply:** route text/NPC work through generate-5-keep-3; run rag:eval before/after retrieval changes. Related: [[metr0niks-agent-crew-lore]].
