# Web build paused (metr0niks.web.app)

kr0 2026-12-08: the browser game is taken down. While it is down, `metr0niks.web.app` serves only this folder: every path redirects (302) to `https://play.kr0.space/metr0niks/?from=web`, and the landing page shows a short "the browser version is taking a break" modal to visitors who arrive with `?from=web`, pointing them to itch.io.

Deploy (hosting only, Firestore untouched):

```bash
cd webapp/paused && npx firebase-tools deploy --only hosting:metr0niks --project metr0niks
```

A real web release (`npm run web:deploy -- --go`, `tools/web/README.md`) replaces this redirect. Run one only when kr0 asks to bring the web build back.
