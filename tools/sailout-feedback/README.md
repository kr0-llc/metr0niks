# SailOut feedback reader

New reports (2026-12-01 on) go through the shared feedback modal to the intake, `feedback/human/web/` and the Review Desk (`unity/Assets/Feedback/README.md`); this lists the old local items.

`npm run sailout:feedback` lists what kr0 sent from the game with F2 (or the pause menu's Send feedback): newest first, each with its note, level, screenshot path (`<id>.png`) and poses, read from `~/.local/share/metr0niks-sailout/feedback/`; `-- --mark <id> done` marks one read, `-- --all` shows read ones too.
