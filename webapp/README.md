# Metr0niks web app on Firebase (TDD-D53)

The browser game hosted on Firebase (project `metr0niks`), with two ways to play:

- **Guest** (no login): exactly today's web game. The save lives in this browser (IndexedDB). No Firebase call is made.
- **Google sign-in**: Firebase Auth. The save is also kept in Firestore at `users/{uid}/saves/player-0`, so it follows the player to any browser.

The self-hosted build on kr0-linux (`tools/web/`, TDD-D51) keeps running; this folder is a second home for the same build.

| File | What |
| --- | --- |
| `firebase.json` | Hosting (`public/`, content types, long cache on hashed `Build/` files, `/version` rewrite) and Firestore rules. No `Content-Encoding` headers: Firebase drops or rewrites them, so `stage.mjs` decodes the `.br` files and the CDN compresses on the wire |
| `.firebaserc` | Project id `metr0niks`. Live at https://metr0niks.web.app (web app `Metr0niks web`) |
| `firestore.rules` | Owner-only save slots `player-0` to `player-9`, JSON up to 900 KB, server timestamp; everything else closed |
| `shell/account.js`, `account.css` | The account layer: the landing modal (Sign in with Google or Play as guest, once per tab for a signed-out visitor, game loads behind it), the header chip (Guest / Sign in with Google / Sign out) and `window.HlAccount` for the game |
| `shell/firebase-config.js` | The web app config (public by design). With `apiKey` set to `REPLACE_ME` the page is guest only |
| `stage.mjs` | Builds `public/` from a WebGL build: copies it, adds `account/`, links it in `index.html`, writes `version.json` |
| `public/` | Generated, git-ignored |

## Deploy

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

## Not built yet

- **The game side of cloud save**: a jslib bridge so `HlSaveStore` on WebGL takes `HlAccount.pending` when it is newer than the browser save and calls `writeSave` after each write. Until then a signed-in player's save is still browser-only.
- **Feedback and usage on Firebase**: the page and the game post `/api/*` to the same origin, which Firebase Hosting does not answer; those posts fail quietly. Options: point them at the self-hosted intake (CORS), or Firestore plus Storage.
- A Content-Security-Policy header for the Firebase page.
