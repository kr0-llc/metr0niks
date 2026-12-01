# Landing site (play.kr0.space)

Static site on Firebase Hosting site `metr0niks-landing` (project `metr0niks`). The game web app stays on `metr0niks.web.app`.

- `metr0niks/index.html`: home, a single itch.io button and a browser-version link.
- `metr0niks/about/index.html` (/metr0niks/about/): what the game is, credits. Old /readme redirects here.
- `metr0niks/about/making.html` (/metr0niks/about/making): The Making of Metr0niks (timeline of art and prototypes; images in `metr0niks/assets/making/`, WebP, from `art/`).
- `/` redirects to `/metr0niks/`. Links are absolute (`/metr0niks/...`) because `/metr0niks` serves without a trailing slash.
- DNS: Cloudflare CNAME `play` to `metr0niks-landing.web.app`, DNS only. Bare `kr0.space` has no records (kr0's portfolio later, separate project).

Deploy by hand: `cd landing && npx firebase-tools deploy --only hosting:metr0niks-landing --project metr0niks`
