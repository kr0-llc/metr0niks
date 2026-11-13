# Review: Review Desk submit flow (e2ca77f, 176937b)

Reviewer, 2026-11-13. Scope: tools/review/{build,apply}.mjs, page.html, review/README.md, review/desk.json, crew SKILL.md.
Run: `npm test` passes (review check: 364 items, no duplicate ids). `npm run review:build` ok (13.8 MB page, 19 models, 68.6 MB). Both inline scripts parse. Not run: the page in a browser signed in to claude.ai, so db, mcp and model-viewer behavior below is read from code, not observed.

## Verdict: pass with fixes

The core design holds: drafts stage in `drafts`, Submit copies them into `marks` unchanged in shape (plus `submission`, `submitted_at`, `title`, `kind`, `parent`), so threads reading `marks` (ASSET-045/046) keep working. Existing marks docs keep ids and `rev` (lore and text parent ids and revs are unchanged). `isOpen`, sticky and tag add/remove behave as intended. Three issues should be fixed before kr0 relies on it.

## Must-fix

1. **Submit can run twice.** page.html:509-522 and 464-468. Each `col.doc().set` triggers the `marks` snapshot, whose `redraw()` calls `trayButton()`, which calls `trayRender()` while the tray is open. That rebuilds the Submit button enabled (line 487) while `drafts` still holds the ids, so a second click mid-submit writes a second submissions doc and fires a second ping. Fix: a module-level `submitting` flag that `trayRender` honors (disable the button and skip `redraw` for the tray), cleared in `finally`.
2. **The ping needs the `mcp` capability, and nothing in the repo declares it.** page.html:499-508, review/README.md:53 ("Omit `capabilities` to keep `db` and `mcp`"). Omitting `capabilities` only keeps what the live artifact already has. If the desk was published with `db` only, the first republish of this page must pass `capabilities` with `db` and an `mcp` entry for Claude Code Remote `fire_trigger`. Otherwise every Submit saves but ends with "connector not available" or "you did not allow it". Put the exact capabilities JSON in the README, or in `review/desk.json`, and say it must be passed once. Also confirm `fire_trigger` accepts a `text` argument (page.html:503); I could not load its schema, and an unknown arg may be rejected.
3. **Edits made while Submit runs are lost or half-sent.** page.html:512-517. Two cases. (a) A note still inside its 700 ms debounce (lines 374, 404) is not in `drafts` when Submit reads it, then stages a stray new draft on an item that was just sent. Fix: flush pending timers on Submit. (b) The loop deletes `drafts[id]` after the awaits, so a draft edited during the submit is deleted unsent. Fix: snapshot `{id, at}` pairs and delete only if `drafts[id].at` is unchanged.

## Should-fix

4. **apply.mjs cannot record "clear".** apply.mjs:~55 (`!m.mark && !m.note && !keep && !tags -> continue`). If kr0 submits an emptied mark or removes the last tag from a sent item, apply skips it, so `review/marks.json` keeps the old mark and tags. The feedback log also misses it. Write the clear (set `mark: ''`, tags `[]`), or record it as "cleared by kr0". Tag removal with other fields intact does work.
5. **Redraw destroys an open 3D viewer.** page.html:439-461, 612-613. Every snapshot, mark click, tag change and `render(true)` rebuilds all cards, so the open `<model-viewer>` reverts to the "View 3D" button and the old WebGL context is dropped. Marking a model while looking at it resets the view. Fix: cache viewer elements by path and re-append them, or skip rebuilding cards whose draft did not change.
6. **The model-viewer error text is misleading.** page.html:455 says the file "is not published" for any `error` event. Draco or KTX2 decoders (fetched from gstatic) or a CDN or CSP block give the same message. Show the event detail. Also run it once on a real Meshy `.glb` in the published artifact; the relative `src` and decoder fetches are unverified.
7. **Partial submit leaves orphan marks.** page.html:514-516. Marks are written before the `submissions` doc. If that write fails, `marks` holds docs with a `submission` id that has no doc and no ping, and the page says "Nothing was lost" while threads can already see them. Write the submissions doc first (status `new`) and the marks after, or say so in the error.
8. **Model hash is not a content hash.** build.mjs, `models.json` line: `hash(fs.readFileSync(...))` goes through `String(buffer)`, which turns invalid UTF-8 into U+FFFD, so two different binaries can hash the same and a changed model would not be flagged for republish. Hash the Buffer directly.
9. **Size limits are close.** The page is 13.8 MB against the 16 MB cap, and the models total 68.6 MB against 64 MB per publish. The README mentions batching; add a build warning when the page passes about 14 MB.
10. **Duplicate model listing.** build.mjs: `modelsUnder('art')` includes `art/drafts/ASSET-NNN/*.glb`, which also appear on the art item. The same model shows as an art-item viewer and a `mesh` card. Skip `art/drafts/<asset>` in `meshItems` or accept it knowingly.
11. **Ids are content hashes for lore facts.** build.mjs loreItems: editing a bullet changes its id, so its old mark orphans silently. Identical bullets in one section collide, which `check` would catch. The text-line id uses the slugged line id (48-char cap), so a line renamed in the YAML orphans its mark. Acceptable, but say it in the README.
12. **Minor.** `keydown` Enter in the tag input ignores `e.isComposing` (IME). The tag filter is a prefix match (`#lo` matches lore). `marks` snapshot never removes deleted docs. The status line is overwritten by the marks snapshot, hiding "Staged".

## Checked and fine

- `save()` unstages when the draft equals the sent mark, or when everything is empty and nothing was sent. `current()` ignores drafts and marks whose `rev` differs from the item.
- Sticky: set on save for the item and its parent, cleared by `go()`, honored in `todoShown` and in the filtered lists. Staging never hides an item. `isOpen` closes a parent only when it, or all of its parts, has a sent `mark`.
- Tags: `normTag` output matches the `check` regex and apply's sanitizer. Tags are stored on top-level items only; `tags_suggested` is only on non-parts. Suggestions reappear after removal.
- apply.mjs: handles `tags`, `parent`, `submission`; NEXT covers every kind; the feedback table prints tags. ids are stable across `build` runs; `check` validates tags, desk.json `trig_` id and duplicate ids.
- Dialog, tray and status element ids exist in the HTML.
