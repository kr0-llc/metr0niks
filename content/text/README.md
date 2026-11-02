# Metr0niks written content

Dialogue, barks, quest, item and codex text. Every line is grounded in the lore bible (`lore/`).

## Format

One YAML file per batch, a list of lines:

```yaml
- id: bark.drone-barks.1
  kind: bark
  speaker: "Security"
  context: "Raid, after the crew breaks line of sight"
  text: "Lost visual. Sweep the overpass."
  grounded_in: [faction.government]
  status: proposed
  source: "lore-writer, 2026-11-02, 2026-11-02-drone-barks"
```

- `kind`: `dialogue`, `bark`, `quest`, `item`, `codex`, `npc_backstory`. Lengths in `lore/style.md`.
- `grounded_in`: at least one lore id. A canon line may cite only canon entries.
- `status`: `proposed` until kr0 accepts it, then `canon`.

## Folders

- `_proposed/`: drafts from the lore-writer and Gemini (`npm run lore:cowrite`). Briefs in `_proposed/briefs/`.
- Accepted batches move up to `content/text/<kind>/` when kr0 says so.

`npm run lore:check` (and `npm test`) checks every line.
