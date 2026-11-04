# Metr0niks lore bible

The single source of truth for the fiction: who, where, what and why. `design/gdd.md` says what the game does; this folder says what the world is. When the two meet, the GDD names lore by id instead of retelling it.

## Canon rules

1. Only `status: canon` entries are true. `proposed` entries can be read and used, but whoever uses one says it is proposed.
2. kr0 makes an entry canon, the same way kr0 accepts a GDD rule. The architect flips `status`, moves the file out of `_proposed/` if it was there, and adds a LORE-Dn row to `decisions/lore-decisions.md`.
3. Retired entries move to `_retired/` with `status: retired` and keep their id, so old references still resolve. Retired entries never come back from the RAG.
4. Art boards, mood images and image-model text are never canon. Names on them start as `proposed` entries.
5. Ids are stable once canon: never reuse or rename a canon id. Proposed ids may be renamed by the architect on kr0's yes, with every reference updated.

## Layout

| Folder | Holds |
| --- | --- |
| `bible.md` | One page: premise, tone, the city, the sides, the timeline |
| `style.md` | Voice and naming rules for everything written in the world |
| `factions/` `characters/` `places/` `frames/` `enemies/` `items/` `powers/` `events/` `terms/` | One file per entry, named `<id>.md` |
| `_proposed/` | Drafts from the lore writer, always `proposed` |
| `_retired/` | Retired entries |
| `_templates/entry.md` | Copy this to start an entry |

Ids are `<type>.<slug>`, except characters, which are `char.<slug>`. Types: faction, character, place, frame, enemy, item, power, event, term.

## Entry format

YAML front matter (`id`, `type`, `name`, `aliases`, `status`, `summary` of at most 200 characters, `relations`, `rules`, `source`, `updated`), then `## Facts` (one checkable claim per bullet), and where they apply `## Voice`, `## Backstory`, `## Wants and fears`, `## Open questions`. See `_templates/entry.md`.

### NPCs

Every character is an NPC the writers can voice:

- **Voice profile** in `## Voice`: `- Personality:`, `- Speech:` (pattern), `- Behavior:` (traits), then three quoted sample lines.
- **Backstory** in `## Backstory`: at most 150 words, each fact grounded in another entry.
- **Relationship flags**: each relation may carry `flag` and `note`, for example `{ rel: knows, id: char.dz33, flag: distrusts, note: "never says why" }`. Flags: ally, friend, family, mentor, protege, rival, distrusts, owes, fears, employer, employee, enemy, neutral, unknown. A flag says how *this* entry sees the other one; the other entry can see it differently (one-sided trust is allowed). Only ally or friend against enemy is flagged, as a warning for kr0.
- `npm run lore:npc -- <id>` prints the profile and every flag both ways; `--all` lists every character. `lore:check` warns when a profile is incomplete and when two entries flag each other in ways that cannot both be true (ally and enemy).

## Tools

- `npm run lore:ask -- "query"`: ranked chunks from lore, the GDD/TDD, design docs and `content/text/`, with `path:line`. `--canon` keeps canon lore and rules only; `--kind lore,rule` filters.
- `npm run lore:get -- <id>`: one entry and everything that links to it.
- `npm run rag:context -- "<task>"`: the block that goes at the top of every agent prompt (world rules, answering sections, art paths and image notes, NPC cards). See `tools/rag/README.md`.
- `npm run lore:npc -- <id>`: an NPC's voice profile, backstory and relationship flags.
- `npm run lore:critic -- <file>.candidates.yaml`: the deterministic critic for generate 5, keep 3.
- `npm run lore:check`: the lint, also run by `npm test`. Errors: bad front matter, duplicate ids, broken relations, a canon name used twice, Metr0niks or kr0 spelled without the zero, content lines that cite missing or retired ids. Warnings (for the narrative consistency agent): names shared by non-canon entries, canon entries leaning on proposed ones.

## Who writes here

kr0, and the architect when transcribing kr0's decisions. The `lore-writer` agent (the lore agent: writing, answering, curating) writes only in `_proposed/`. The critic and the other specialists never write here.
