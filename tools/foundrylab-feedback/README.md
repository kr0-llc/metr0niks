# FoundryLab feedback reader

`npm run foundrylab:feedback` lists what kr0 sent from the FoundryLab scene with F2: newest first, each with its note, kind, map (foundry or foundry2), mission, tuning, screenshot path (`<id>.png`, drawn on when `marked`) and mech and camera poses, read from `~/.local/share/metr0niks-foundrylab/feedback/` (env `FOUNDRYLAB_FEEDBACK_DIR`). `-- --mark <id> done` marks one read, `-- --all` shows read ones too. The form is `unity/Assets/Hardlight/Lab/FoundryLabFeedback.cs`; nothing is sent over the network.
