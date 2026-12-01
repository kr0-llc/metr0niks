# Metr0niks web app on Firebase (TDD-D53)

The browser game hosted on Firebase (project `metr0niks`), with two ways to play:

- **Guest** (no login): today's web game. Progress moves as the resume code (no disk save, the 2026-11-18 choice). Its reports still go to Firestore (below), with no account.
- **Google sign-in**: Firebase Auth. The game saves to disk for the session and the save is also kept in Firestore at `users/{uid}/saves/player-0`, so it follows the player to any browser.

The self-hosted build on kr0-linux (`tools/web/`, TDD-D51) keeps running; this folder is a second home for the same build.

| File | What |
| --- | --- |
| `firebase.json` | Hosting (`public/`, content types, long cache on hashed `Build/` files, `/version` rewrite) and Firestore rules. No `Content-Encoding` headers: Firebase drops or rewrites them, so `stage.mjs` decodes the `.br` files and the CDN compresses on the wire |
| `.firebaserc` | Project id `metr0niks`. Live at https://metr0niks.web.app (web app `Metr0niks web`) |
| `firestore.rules` | Owner-only save slots `player-0` to `player-9`, JSON up to 900 KB, server timestamp; everything else closed |
| `shell/account.js`, `account.css` | The account layer: the landing modal (Sign in with Google or Play as guest, once per tab for a signed-out visitor, game loads behind it), the header chip (Guest / Sign in with Google / Sign out; signing out deletes this browser's copy of the save and reloads into guest mode) and `window.HlAccount` for the game |
| `shell/firebase-config.js` | The web app config (public by design). With `apiKey` set to `REPLACE_ME` the page is guest only |
| `stage.mjs` | Builds `public/` from a WebGL build: copies it, adds `account/`, links it in `index.html`, writes `version.json` |
| `public/` | Generated, git-ignored |

## Deploy

By hand only, on kr0's go (kr0 2026-12-01): `npm run web:deploy` builds main and stages it, `npm run web:deploy -- --no-build --go` deploys it (`tools/web/README.md` "Web release"); the itch auto deploy no longer deploys here. Players see an **UPDATE** button in the header when `/version` names a newer build (checked every 2 minutes and when the tab comes back); it reloads the page, asking first once the game runs. Rules or a one-off stage by hand:

```bash
node webapp/stage.mjs                 # from the live self-hosted release; or: node webapp/stage.mjs unity/Builds/Hardlight-WebGL
cd webapp && npx firebase-tools deploy --only hosting,firestore:rules
```

`npx firebase-tools login` once on kr0-linux (opens a browser).

## One-time console setup (kr0)

1. Authentication > Sign-in method: enable **Google**. Authentication > Settings > Authorized domains: the hosting domains are there by default; add any custom domain.
2. Firestore Database: create it (production mode; the rules here replace the defaults on deploy).
3. Project settings > Your apps: add a **Web app**, copy its config into `shell/firebase-config.js` (or `npx firebase-tools apps:sdkconfig web` after login).
4. Billing: one first load is about 200 MB. The free Spark plan allows 360 MB of hosting transfer a day (one or two players); Blaze charges about $0.15 a GB after that (about 3 cents a new player; returning players load from cache). Set a budget alert.

## HlAccount (for the game)

`ready` (Promise), `state()` `{mode, uid, name}`, `pending` (the cloud save fetched during loading: `{json, savedAt, build}` or null), `loadSave(slot)`, `writeSave(slot, json, build)` (coalesced, at most one write per 5 s per slot), `signIn()`, `signOut()`, `onChange(fn)`, `gameStarted()`.

## What the Firebase site collects

The same things the self-hosted server takes at `/api/*`: usage events (page load funnel, sessions, raids), one telemetry record per raid (tracks and enemy grid for the heat maps) and F2 feedback with its screenshot (redrawn smaller to fit a 1 MB document). `shell/intake.js` catches those posts before the page's scripts run, and `account.js` writes each one to Firestore `intake/{auto id}` as `{route, body, uid, received}` with `surface: "firebase"` in the body. Guests included, no account needed; the rules make `intake` create-only with size caps, unreadable from a browser.

`npm run firebase:pull` (kr0-linux, with the firebase-tools login) copies new `intake` records into `~/.local/share/metr0niks-web` through `serve.mjs`'s `store()`, so the dashboard (filter by surface) and `npm run feedback:pull` show Firebase players next to the self-hosted ones. Its cursor is `firebase-pull.json` in that folder; nothing is deleted in Firestore. Signed-in players also leave their Google name and email in Firebase Auth.

## Cloud save

The game side (`hl-web-account.jslib`, `HlCloud`, `HlSaveStore.TryAdoptCloud`, `HlGame.Cloud.cs`) is built and checked by kr0 on the live site 2026-11-23 (save on one browser, load on another). Known limits: two tabs on one account are last write wins; the newer-than check trusts the client clock within 30 s.

## Not built yet

- A Content-Security-Policy header for the Firebase page.
