# Review Desk round 2: reviewer report (2026-11-13)

Scope: uncommitted diff of `tools/review/build.mjs`, `tools/review/page.html`, `review/README.md`, `review/desk.json`, new `review/threads.json`. Read cold; nothing was run in a browser. Routing was checked against `.cache/review/items.json`, and the `sample` and `mcp` call shapes against the runtime 0.2.96 type definitions. Static review only: the importmap and CSP behaviour could not be tested.

Verified OK:
- Routing: `art-asset-047`, `art-asset-046`, `canon-asset-045` and all `lore-enemy-juggernaut--*` parts go to the Juggernaut thread. `art-asset-043/044`, `q-lore-contradictions`, the 4 questions that match and the 60 sound cues go to the Hardlight master plan thread. Parts inherit the parent's owner. Everything else (262 items) goes to the coordinator.
- GLB rebuild: chunk padding, lengths and the total are correct. The JSON chunk is padded with spaces and the BIN chunk with zeros. Every model under `art/` uses embedded bufferView images, a single buffer and no required extensions, so none needs Draco or meshopt.
- The `createImageBitmap` hide works. The GLTFParser constructor picks its texture loader synchronously inside `parse()`, before `finally` restores the function.
- XSS: no `innerHTML` anywhere. `md()` and `inline()` build DOM nodes. Link hrefs are either `http(s)` or prefixed with the `GH` constant, so `javascript:` cannot get through.
- The `sample` call shape (`tools[].execute`, `onText({text})`, no `cache` alongside `tools`) and `mcp.callTool(server, tool, input)` match the type definitions.

## Findings, ranked

### 1. [High] Ask the lore agent sends a malformed conversation on every turn
`page.html:758` and `:776`.
The send handler pushes the user's question into `chat` (`:776`) before calling `askAgent`. `askAgent` then builds `history = chat.slice(-8)` (`:758`), which already contains that question. It appends `{role:'user', content:q}` again, so the question is sent twice, as two consecutive user turns.

When the history is full (8 entries), `slice(-8)` also starts on an `agent` entry. That puts two consecutive assistant turns after the fake "Understood" assistant ack.

If the sampler enforces alternating roles, Ask fails on every question with `invalid_request` and kr0 sees "Could not answer". If it tolerates the turns, it still pays double tokens and may confuse the model.

Fix: `const history = chat.slice(0, -1).slice(-8)`. Drop leading `assistant` entries until the first one is a `user` turn. Better, drop the fake ack pair and put `ASK_RULES` into the first user turn.

### 2. [High] A routine redraw wipes an in-flight answer
`page.html:776-781`, `:844-858`, `render()`.
The `col`, `dcol` and `scol` snapshots call `render(true)` whenever no text field has focus. After clicking Ask, focus moves to the button, so the next snapshot rebuilds `askPage()`. That happens on load, on an echo of any write, and on another tab's activity.

The "Searching…" bubble and the streaming `body` node are then detached. `ans.replaceWith` is a no-op on a detached node, and the finished answer goes into `chat` but is not on screen until kr0 navigates away and back. The new page also builds a fresh Ask button, which `asking` guards, so it looks like nothing is happening.

Fix: skip `render()` in the snapshot handlers when `view === 'ask'`, or when `asking` is true. Better, have `askPage` draw from `chat` plus a module-level `inflight` node that it re-attaches.

### 3. [Medium] Failed submit leaves a phantom submission and half-written marks
`page.html:610-614`, catch at `:616`.
The order is submission doc, then marks one by one, then draft deletes. If any `col.doc(id).set` rejects (rate limit, offline), the catch tells kr0 "your staged marks are still here" and the drafts are kept, which is correct. But:
- The `submissions/<sid>` doc stays at `status: new` and lists ids whose marks were only partly written.
- `lastSent` is set before the marks loop, so the page shows a "Sent N marks" box after the failure.
- The retry makes a second submission with a new sid. The "Submit run" sees two `new` submissions, the first listing marks that now carry the second's sid, so the same marks are transcribed or routed twice.

Fix: keep the order (submission before marks) but, in the catch, `scol.doc(sid).delete()` or set `status:'failed'`, and set `lastSent = null`. Set `lastSent` only after the marks loop succeeds. Have the submit run ignore `failed`.

### 4. [Medium] WebGL contexts leak and the model reloads on every redraw
`page.html:519`, `:536` (the `openModels` auto-reopen in `modelBox`).
The tick loop calls `renderer.dispose()` when the canvas leaves the DOM, but that does not release the GL context. Every `render()` rebuilds the card, so each snapshot echo, mark or tag re-creates the 3-5 MB model: a refetch, a base64 decode and a new `WebGLRenderer`. Browsers cap live contexts at roughly 16 and then silently kill the oldest, so with a few models open kr0 sees blank canvases.

Fix: call `renderer.forceContextLoss()` after `dispose()`. Cache the parsed gltf scene per path (a `Map`), or keep the canvas wrapper and re-attach it across redraws.

### 5. [Medium] Retry button vanishes if the WebGL setup fails
`page.html:503`.
`box.replaceChildren(canvas, cap)` runs before `new THREE.WebGLRenderer`. If renderer creation throws (no WebGL, context limit from finding 4), the catch sets `btn.disabled = false` and writes `cap`, but `btn` was already removed from the DOM. kr0 sees an error caption and no "Try again" control.

Fix: build the renderer first, then swap the DOM. Or re-append `btn` in the catch.

### 6. [Medium] "Game UI now" also lists older capture sets
`build.mjs:290-301`.
`ui: g === 'ui' || screenSets.includes(dir)` sets `ui:'game'` for every playtest folder that looks like a screen walk, not only `newest`. The `ui/game` view therefore mixes old walks under the "Game UI now" heading. They sort after the current one, but each is still a card with a Fix mark attached to it.

Fix: `screenSets.includes(dir) && dir === newest`. Other sets stay in Captures > Playtest.

### 7. [Medium] The desk's published capabilities must include `sample`, and the corpus and shots must be published
`review/README.md:59`.
The README says "Omit `capabilities` to keep what the desk declares". The desk URL in `desk.json` was published before this round, so it declares no `sample`. If the publish omits `capabilities`, Ask shows "only works with the desk open signed in to claude.ai", which is misleading. The very first publish of this round must pass `{"db":{}, "mcp":{...}, "sample":{}}`.

`rag/chunks.json` and `shots/**` are not in `.cache/review/models.json`, so a publish driven by that manifest omits them. Ask then fails with "HTTP 404" and the Game UI images are broken.

Fix: reword the README step to "pass capabilities (including `sample`) on this round's first publish". Have `build` print or write the full `files` map (models, `rag/chunks.json`, `shots/*`) so nothing is forgotten. Remove stale `shots/` files from older sets when the newest set changes.

### 8. [Low] The Submit button in the header has lost its styling
`page.html:187`.
The diff deleted the `#trayb` and `#trayb.has` CSS along with the modal's `#tray` CSS, but the button remains and `trayButton()` still toggles `.has`. It renders as a default browser button on the dark bar, and the "staged" highlight is gone.

Fix: restore the two `#trayb` rules.

### 9. [Low] `hardlight` tag is applied broadly
`build.mjs:353`.
Every `sound`, `sheet` and `board` item is tagged unconditionally (116 of the 180 tagged items). The keyword regex also uses the `i` flag with `\bHl[A-Z]`, so it matches any word starting with "hl". That is harmless, but the tag is blanket rather than "when appropriate". The goal in `BOARD.md` makes the whole live project Hardlight, so this is acceptable. Tighten it only if Voxel2 or Metro Lab items are expected on the desk.

### 10. [Low] Minor `md()` limits
`page.html:~686-702`.
- Numbered lists render as paragraphs.
- A heading directly under a paragraph with no blank line merges into the paragraph.
- Table cells containing `|` inside code split into extra cells.

None of these is dangerous. They show up only if BOARD.md uses those forms.

### 11. [Low] Typed question is lost on Ask failure
`page.html:777`.
`ta.value = ''` runs before the call. On error the question is popped from `chat` and the textarea stays empty. Restore `ta.value = q` in the catch.

## Not found / checked and fine
- Draft edited during submit: the `drafts[id].at === snap[id].at` check correctly keeps it staged.
- `save()` unstage logic (`same`/`empty`) does not drop a mark kr0 cleared after a previous submit.
- `check()` validates `threads.json` ids and regex syntax.
- README table rows match the nav and the build, apart from finding 7.
