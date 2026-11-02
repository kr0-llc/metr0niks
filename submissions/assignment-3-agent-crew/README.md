# Metr0niks agent crew (Assignment #3)

**Game:** Metr0niks, a co-op mech extraction game by kr0. Renegade hackers steal and rebuild 10 m war mechs, raid government districts together (one mech per player), tear the block down and get out with the Scrap.

**What this crew produces:** game-ready text for Metr0niks, grounded in the game's lore bible: item descriptions (salvage cards) and enemy radio barks. Every line cites the lore entries it relies on, passes the game's style rules and lore lint, and lands in the exact file format the game's content folder uses (`content/text/*.yaml`), marked `proposed` until kr0 accepts it.

## The crew

Four agents, run by a plain Node orchestrator (raw orchestration, no CrewAI). They talk only through hand-offs on one shared board, which is written out as `run-log.md`.

| Agent | Job | Reads | Hands off |
| --- | --- | --- | --- |
| Architect | Turns the brief into a plan: which lore entry each line is about, which ids ground it, what angle to take | Brief, lore search hits | Plan to the lore writer |
| Lore writer | Drafts the lines, then revises the ones the auditor flags | Plan, grounded lore entries, `lore/style.md`, findings | Draft to the narrative check |
| Narrative check | Read-only auditor. Code checks (length, unknown proper nouns, bad lore ids, banned words, duplicates) plus a model read (unsupported facts, voice, sameness) | Draft, lore, style | Findings back to the writer (at most 3 rounds), or a verdict to the verifier |
| Verifier | Last gate: runs the repo's own lore lint on the final lines and refuses a `block` verdict | Final lines, report | Writes the outputs; exit 1 and nothing published if it fails |

![Crew diagram](crew.png)

Diagram source: [`crew.mmd`](crew.mmd), repeated below so GitHub renders it live.

```mermaid
flowchart TD
    brief["Brief (YAML)<br/>kind, ask, count, types"] --> A

    subgraph lore["Lore bible"]
        bible[("lore/*.md<br/>18 entries")]
        styleDoc[("lore/style.md<br/>names, voice, lengths")]
        rag["BM25 search<br/>tools/rag"]
        bible --> rag
    end

    A["1 · Architect<br/>plans the lines"] -->|plan: target + grounding ids per line| W
    rag -->|ranked lore entries| A
    W["2 · Lore writer<br/>drafts the text"] -->|draft lines + grounded_in ids| N
    bible -->|grounded entries| W
    styleDoc --> W
    N["3 · Narrative check<br/>read-only auditor"] -->|findings: line, severity, fix<br/>at most 3 rounds| W
    styleDoc --> N
    bible --> N
    N -->|verdict pass or concerns| V["4 · Verifier<br/>lore lint gate"]
    V -->|lint errors or block: stop, exit 1| stop(["Stopped, nothing published"])
    V -->|clean| out

    subgraph out["Output in runs/"]
        yaml["request_id.yaml<br/>content/text format, status proposed"]
        report["narrative-check.json + .md<br/>specialist report schema"]
        log["run-log.md<br/>every hand-off"]
    end

    yaml -.->|publish flag| proposed["content/text/_proposed/<br/>kr0 accepts or rejects"]

    brain{{"Brain per call:<br/>Claude API, Gemini, or offline rules<br/>(a failed call falls back to offline)"}} -.-> A
    brain -.-> W
    brain -.-> N
```

### Brains

Each thinking agent (architect, writer, narrative check) asks a "brain" for JSON, using its role prompt in [`agents/`](agents/):

- `claude`: the Anthropic Messages API, when `ANTHROPIC_API_KEY` is set (model `claude-sonnet-5-5`, or `CREW_MODEL`).
- `gemini`: Gemini through the repo's client, when `GEMINI_API_KEY` is set.
- `offline`: deterministic rules built only from lore entry fields. No network, no key, same inputs and outputs.

`--brain auto` (the default) picks the first that is configured. If a model call fails, that one call falls back to the offline brain and the run log says so, so the crew never crashes on a bad key or a network error. Whatever a model returns is checked by code: plan targets must be real lore ids of the right type, `grounded_in` keeps only the ids the plan allowed, and the narrative check's code rules always run.

## One-file version

[`metr0niks-crew.mjs`](metr0niks-crew.mjs) is the same crew in one self-contained file (about 120 lines, with a lore excerpt built in) for the assignment hand-in: `node metr0niks-crew.mjs` runs it anywhere with Node 18+ and writes `salvage-items.json`.

## Run it

Needs Node 18 or later, nothing to install. From the repo root:

```bash
node submissions/assignment-3-agent-crew/crew.mjs --brief submissions/assignment-3-agent-crew/briefs/salvage-items.yaml
node submissions/assignment-3-agent-crew/crew.mjs --brief submissions/assignment-3-agent-crew/briefs/security-barks.yaml
# or: npm run crew:run -- --brief <brief.yaml> [--brain auto|claude|gemini|offline] [--out dir] [--publish]
```

Output goes to `runs/<request_id>/`:

| File | What |
| --- | --- |
| `<request_id>.yaml` | The lines, in the game's `content/text` format: id, kind, speaker, context, text, `grounded_in` lore ids, `status: proposed` |
| `plan.json` | The architect's plan |
| `narrative-check.json` / `.md` | The auditor's report, in the crew's specialist report schema (`tools/schemas/`) |
| `run-log.md` | Every hand-off between agents, with the drafts and findings of each round |

`--publish` copies the YAML into `content/text/_proposed/` for kr0 to review. `npm test` runs the crew end to end (`tests/crew/crew-demo-check.mjs`): both briefs with the offline brain, a mocked Claude brain, and a brain that fails every call.

## Sample output

Both runs are checked in under [`runs/`](runs/). They used the offline brain, because no model key reached the APIs from the cloud session that built this.

**Salvage items** (3 rounds). The first draft broke two rules: every card was over the 30-word limit, and the Bounty sniper card used "Hardlight", a name with no lore entry. The narrative check blocked it, the writer cut the lines, and round 3 passed:

- "Armour plate torn from an Enforcer. Government mechs that mirror the crew's own. Banked as Scrap only if you get out."
- "Fuse cap torn from a Scuttler. A small crawling bomb that comes in packs of four and blows up next to mechs. Banked as Scrap only if you get out."
- "Shield plate torn from a Bulwark. A slow walker behind a riot shield that blocks hits from the front. Banked as Scrap only if you get out."
- "Command relay torn from a Warden. A four-legged command walker carrying three Bounty snipers on its back. Banked as Scrap only if you get out."
- "Scope lens torn from a Bounty sniper. A sniper boss that fights from roof edges. Banked as Scrap only if you get out."

**Security barks** (1 round, passed first time), spoken by government security when a crew mech breaks line of sight:

- "Lost visual in Overpass Sector 4. Resume sweep."
- "All units: target dark in the city."
- "Enforcer team, widen the arc."
- "Thermal is cold. Scuttlers, fan out."
- "Bulwark unit, hold. Await thermal."
- "Command to Warden: report last contact."

## Where this comes from

This is the text route of the full Metr0niks crew, simplified to run as one script. The full crew is ten Claude subagents in [`.claude/agents/`](../../.claude/agents/) run by the [`metr0niks-crew`](../../.claude/skills/metr0niks-crew/SKILL.md) runbook: architect, implementer, juicer, reviewer and verifier build each game slice; exploit-hunter, narrative-consistency and game-feel audit it; lore-writer and art-director make text and art. Its route for written content is "lore writer, then narrative consistency", which is what this crew does, with an architect in front and a verifier behind. The lore bible ([`lore/`](../../lore/)) and its search ([`tools/rag/`](../../tools/rag/)) are the same ones the full crew uses.

## Files

| Path | What |
| --- | --- |
| `crew.mjs` | The orchestrator and the four agents |
| `lib/brains.mjs` | Claude, Gemini and offline brains |
| `lib/offline.mjs` | The offline brain's rules |
| `agents/*.md` | Role prompts (what each agent gets as its system prompt) |
| `briefs/*.yaml` | Two example briefs |
| `crew.mmd` | The Mermaid diagram |
| `runs/` | Sample output |
