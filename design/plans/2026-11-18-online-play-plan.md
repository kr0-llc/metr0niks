# Online play plan: Hardlight in the browser

2026-11-18 · thread "Make Metr0niks playable online" · decision rows [TDD-D44](../../decisions/tdd-decisions.md) (Rejected: the Firebase design below) and [TDD-D51](../../decisions/tdd-decisions.md) (the self-hosted stack that was built)

> **Superseded 2026-11-20:** kr0 rejected the Firebase hosting, auth and storage parts ("I think we go local"). What was built is self-hosted on kr0-linux with guest-only play; see TDD-D51 and `tools/web/README.md`. The browser, telemetry, feedback and heat-map design below still holds; the Firebase pieces do not.

kr0's ask: a hosted place to play the latest dev build, usage tracking, playtest telemetry for heat maps, in-game feedback with a marked screenshot that reaches Claude, Google sign-in plus guest mode. This supersedes the old "no WebGL guest needed" note.

## 1. What the repo already has

| Need | State today |
| --- | --- |
| WebGL build method | `HardlightBuild.WebGL` exists (`Runtime/Editor/HardlightBuild.cs`), sets Gzip and restores every player setting afterwards. Never run on kr0-linux: Web Build Support was not installed (installing 2026-11-18, 1.5 GB). |
| Co-op transport in a browser | `NetSession` already runs Unity Relay over WebSockets (`RelayProtocol.WSS`) so a browser can join or host by code. LAN UDP cannot work in a browser and is hidden there. |
| Determinism | wasm floats are strict IEEE with no FMA, and the `MathTag` fingerprint already refuses a mismatched machine at the door (TDD-D36). Browser to desktop co-op is unverified. |
| Threads | The game code starts no threads. `async`/`Task` in `NetSession` runs on the main thread in WebGL. Fine. |
| Saves | `HlSaveStore` writes files under `persistentDataPath`, which is IndexedDB in a browser. `File.Replace` needs a check on wasm. |
| Feedback | `BugReportPanel` already grabs a screenshot and a 500-character description into a local zip. The web tool reuses the capture and the form and adds the box and an upload. |
| Compute shaders | None in Hardlight or Core, so WebGL2 is enough. The ink, cel, jump-flood outline, SSAO and bloom passes are the GPU risk; measured after the first build. |

Unknown until the first build: download size (desktop zip is 239 MB, mostly art and the Mono runtime; a Brotli web build is a guess at 60 to 120 MB), frame rate in Chrome and Firefox, memory (cap is 2 GB).

## 2. Architecture

```
main (GitHub) --> kr0-linux timer: build WebGL in its own worktree --> firebase deploy
                                                                         |
browser: Firebase Hosting page  (index.html + Firebase JS SDK + Unity loader)
   |  hl-web.jslib bridge (Unity C# <-> page JS)
   +-- Auth: anonymous at load (guest); "Sign in with Google" links the same account
   +-- Firestore: players/{uid} profile and cloud save, raids/{id} summary, feedback/{id}
   +-- Storage:   telemetry/{build}/{raidId}.json.gz, feedback/{id}/shot.png
   +-- Analytics (GA4): session, raid_start, raid_end, extract, death, feedback_sent
kr0-linux: npm run feedback:pull --> feedback/human/web/ --> Claude triage --> Review Desk, BOARD
heat page (/heat, admin only): reads telemetry blobs, draws on the district top-down
```

**Hosting: Firebase Hosting, on the Blaze plan.** The free plan allows 360 MB of transfer a day, which is three or four first loads of the game. Blaze costs about $0.15 per GB after the free 10 GB a month, so 100 first-time players at 100 MB is about $1.50. A budget alert at $10 guards it. Unity's `.br` files are served with `Content-Encoding` headers from `firebase.json`; hashed file names get a one-year cache so returning players download nothing. Alternatives considered: itch.io HTML5 (free, but its iframe breaks Google sign-in popups and caps a file at 200 MB; still good as a second door later), Cloudflare Pages or R2 (free egress, but a second vendor and no auth, database or rules in one place), a Cloud Storage bucket behind Cloud CDN (more setup for the same price). If transfer ever costs real money, move only the big data files to R2 and keep the page on Firebase.

**Auto-deploy: kr0-linux builds, not GitHub Actions.** The project has no CI yet and a Unity WebGL build on a free Actions runner takes 30 to 40 minutes and needs a licence secret. A systemd user timer on kr0-linux checks `origin/main` every 15 minutes; when the commit under `unity/` changed it builds in a dedicated worktree (`~/Developer/Metr0niks-web`, batch mode, counted as one of the 5 Editors while it runs) and deploys. The page shows the build id (date.commit). `tools/web/deploy.sh --channel NAME` makes a preview URL for a branch. GameCI on Actions is the later step when CI lands.

**Auth: Firebase Auth JS SDK in the page, not the Firebase Unity SDK** (that SDK does not support WebGL). Every visitor is signed in anonymously at load, so guest mode is the default and costs no click. "Sign in with Google" links the guest account to Google (`linkWithPopup`), so guest progress is kept. The Unity side sees only `uid`, display name and `isGuest` through the jslib bridge. Relay keeps its own anonymous Unity sign-in; the two do not touch.

**Cloud save:** the `CampaignSave` JSON is mirrored to `players/{uid}/saves/0` on each write point, newest wins by its own counter; IndexedDB stays the local copy so the game plays offline.

**Usage tracking: Google Analytics for Firebase (GA4)** from the page. Free, no server, and it exports to BigQuery when deeper queries are wanted.

**Telemetry for heat maps: one blob per raid, not a database row per sample.** A view-layer recorder (`Hardlight/Web`, never `Sim/`) samples at 1 Hz: each mech's position, enemy positions folded into a 4 m grid count, and events (item pickup, kill, death, down, revive, extract, uplink, chunk, propaganda board) with position and tick. At raid end it gzips one JSON (about 20 to 100 KB) to Storage and writes a small `raids/{id}` summary to Firestore (build, level, raid seed, kind, uid, duration, outcome). The district layout is fixed per level (`HlTune.Seed`), so raids of one level stack on one map. Firestore per-sample writes were rejected: 600 writes per raid per player is the expensive path and nothing reads them live. BigQuery is a later step (an external table over the blobs) when SQL is wanted. A replay-based path (upload seed plus inputs, re-run the sim headless for perfect data) is tempting because the sim is deterministic, but with "no backwards compatibility" each replay dies with its build; kept as an idea.

**Heat map page:** `/heat` on the same site, readable only by kr0's uid. Pick build, level and layer (players, enemies, pickups, deaths); it draws the grid over a top-down capture of the district that the build exports.

**Feedback tool:** F8 (and the existing Settings button) freezes a frame, shows it, the player drags one box on it and types up to 500 characters. On web it uploads the PNG to Storage and a `feedback/{id}` doc (text, box, build, uid, system text, level, raid seed, tick, mech position, status `new`). On desktop the box is added to the same zip; nothing is uploaded from itch builds in this plan.

**How feedback reaches Claude:** `npm run feedback:pull` on kr0-linux (Firebase Admin with kr0's login, no key in the repo) copies new items to `feedback/human/web/<id>/` as `report.md` and `shot.png` and marks them `pulled`. A Claude triage pass reads them (the picture included), dedupes, labels each bug, balance, UX or feature idea, links the heat map of that raid, and writes a summary with proposed backlog rows to the Review Desk. It can run on a daily schedule once kr0 wants it.

**Security:** Firestore and Storage rules allow a signed-in user (guest included) to create only their own docs with size limits and to read only their own profile and save; telemetry and feedback are write-only for players and readable by kr0. App Check comes before the URL is shared widely. The Firebase web config is public by design and is committed; service account keys and tokens never are.

**Isolation from itch builds:** web lives in `web/` (page template, `firebase.json`, rules, heat page), `unity/Assets/Hardlight/Web/` (its own asmdef; the jslib is WebGL-only; off-web the bridge is a no-op) and `tools/web/` (build and deploy scripts). `tools/playtest/build.sh` and the Windows and Mac paths are not edited.

## 3. Slices, in order

1. **WebGL build runs locally, guest, single player.** Brotli build via `tools/web/build.sh`, served locally, played in Chrome; size, load time and frame rate recorded; save survives a reload. No Firebase needed.
2. **Deployed.** `web/firebase.json`, deploy script, the timer. Needs kr0's Firebase project.
3. **Auth.** Anonymous at load, Google link, profile doc, cloud save, name on the title screen.
4. **Usage events** (GA4) and the **raid telemetry recorder**.
5. **Heat map page.**
6. **Feedback tool** with the box, upload, and `feedback:pull` plus the triage pass.
7. Later: browser co-op check against a desktop host, App Check, itch HTML5 door, BigQuery, GameCI.

## 4. What kr0 must do once

1. Open <https://console.firebase.google.com>, Add project, name it (suggest `metr0niks-dev`; you can attach it to an existing GCP project), keep Google Analytics on.
2. In that project: Upgrade to Blaze (bottom left) and pick your billing account. In Google Cloud Billing, add a budget alert of $10.
3. Build > Authentication > Get started > Sign-in method: enable Anonymous and Google.
4. On kr0-linux run `npx firebase-tools login` and finish the browser sign-in.
5. Tell the thread the project id. Firestore, Storage, Hosting, rules and the web app are then set up from the CLI.

## 5. Web release versus Steam, as marketing

| | Web (own URL, later itch HTML5) | Steam |
| --- | --- | --- |
| Friction | One link, playing in under a minute, no install, no account. Best conversion from a post, a Discord message or a QR code. | Store page, client, download. Higher intent, fewer casual tries. |
| Discovery | None built in. Every player comes from a link you placed (social posts, Reddit, Discord, creators, web game portals). | The store itself: wishlists, tags, Next Fest, discovery queue, the algorithm rewarding early velocity. Wishlists are the currency. |
| Money | Hard to charge. Fits a free demo, a dev build, a funnel. Portals pay through ads or licence fees. | Players expect to pay. $100 fee, 30 percent cut, refunds, regional pricing handled. |
| Audience expectation | Short sessions, forgiving of rough builds, wide range of hardware including weak laptops. | Expect depth, polish, controller support, achievements, cloud saves; reviews are public and permanent. |
| Data and iteration | You own everything: analytics, heat maps, feedback, deploy many times a day, A/B freely. | Limited store analytics; each build is a visible update; in-game telemetry is still yours to add. |
| Community | You must build it (Discord, mailing list). Sign-in gives you an email list. | Hub, reviews, friends and invites, co-op through the friends list, creators browse it. |
| Technical ceiling | Download size, 2 GB memory, one thread, WebGL2 graphics, browser input quirks. | Full native performance. |

They are not rivals. The usual path for a co-op game like this: the web build is the open playtest and the top of the funnel (shareable, measurable, updated daily), and every web session ends with a "Wishlist on Steam" button once a Steam page exists. Put the Steam page up early as a wishlist collector, run the web build as the demo, and launch the full game on Steam when the wishlist count and the heat maps say it is ready.
