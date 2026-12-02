# FoundryLab feedback reader

New reports (2026-12-01 on) go through the shared feedback modal to the intake, `feedback/human/web/` and the Review Desk (`unity/Assets/Feedback/README.md`); this lists the old local items.

`npm run foundrylab:feedback` lists what kr0 sent from the FoundryLab scene with F2: newest first, each with its note, kind, map (foundry or foundry2), mission, tuning, screenshot path (`<id>.png`, drawn on when `marked`) and mech and camera poses, read from `~/.local/share/metr0niks-foundrylab/feedback/` (env `FOUNDRYLAB_FEEDBACK_DIR`). `-- --mark <id> done` marks one read, `-- --all` shows read ones too. The old form saved locally and sent nothing over the network; the scene and its registrar (`FoundryLabFeedback.cs`) were archived 2026-12-02 (`unity/Archive/Lab/`).
