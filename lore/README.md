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

YAML front matter (`id`, `type`, `name`, `aliases`, `status`, `summary` of at most 200 characters, `relations`, `rules`, `source`, `updated`), then `## Facts` (one checkable claim per bullet), and where they apply `## Voice`, `## Wants and fears`, `## Open questions`. See `_templates/entry.md`.

## Tools

- `npm run lore:ask -- "query"`: ranked chunks from lore, the GDD/TDD, design docs and `content/text/`, with `path:line`. `--canon` keeps canon lore and rules only; `--kind lore,rule` filters.
- `npm run lore:get -- <id>`: one entry and everything that links to it.
- `npm run lore:check`: the lint, also run by `npm test`. Errors: bad front matter, duplicate ids, broken relations, a canon name used twice, Metr0niks or kr0 spelled without the zero, content lines that cite missing or retired ids. Warnings (for the narrative consistency agent): names shared by non-canon entries, canon entries leaning on proposed ones.

## Who writes here

kr0, and the architect when transcribing kr0's decisions. The `lore-writer` agent writes only in `_proposed/`. The specialists never write here.
