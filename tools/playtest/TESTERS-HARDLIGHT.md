Metr0niks: co-op test
====================================

Two pilots, one raid. Each of you keeps your own garage and save; the host's seed
and level pick decide the raid, and the lower Highest of the two caps the level.

Start
-----
1. Unzip the folder anywhere and run Metr0niks-Hardlight.exe.
   Windows may warn that the app is unrecognised: More info, then Run anyway.
   Mac: unzip, then open "Metr0niks.app". The app is not signed by Apple, so the
   first time macOS refuses it ("can't be opened" or "is damaged"). Either right-click the app and
   choose Open (on macOS 15 and later: System Settings > Privacy & Security > Open Anyway), or in
   Terminal run once:  xattr -dr com.apple.quarantine "/path/to/Metr0niks.app"
   It runs natively on both Apple Silicon and Intel Macs.
2. HOST: press CO-OP · HOST OR JOIN, then HOST A RAID. A 6-character room code appears.
   Press COPY INVITE and send the line to your friend (chat, mail, anywhere).
3. JOIN: press CO-OP · HOST OR JOIN, paste the invite (or just the code) into the field, press Enter.
   Capitals, spaces and a zero for an O do not matter.
4. In the lobby press GARAGE to refit if you like, then READY. When both are ready the
   host presses START; a 3 second countdown follows (anyone can cancel by pressing NOT READY).

Same house or office? On the CO-OP screen, HOST ON LAN shows this PC's address; the
other person types it in the LAN box and presses JOIN LAN. No internet needed.

Both of you need the internet and nothing else: no port forwarding, no account.
A new pilot starts at level 1, and the lower of your two levels caps the raid.

Controls
--------
WASD: walk. Mouse: aim the torso. Left mouse: light gun (hold).
Right mouse: heavy weapon. Hold to charge, release on the timing ring.
Shift: dash. Space: jump-jet. Q: shoulder part, if one is fitted.
R: Trace. Middle mouse: Ping (a marker for your partner). Tab: Netsight map; keys 1 and 2 cast there, at the map cursor.

If something goes wrong
-----------------------
- "The host runs build X, you have Y": you have different zips. Get the new one.
- "Can't reach the online service": the screen offers to play on this network instead.
- Dropped mid-raid? Press REJOIN within 60 seconds; the game catches up by itself.
- The host leaving ends the raid for both of you; you keep your save and lose nothing.
- Leaving a raid on purpose counts as a death for you.

Tell us
-------
- Did it connect? How long did it take? What did the ms number (top right) say?
- Did your partner's mech move smoothly? Did you feel the delay on the heavy ring?
- Any "drifted apart" warning (the games disagreed)? There is a desync-*.json next to the log.
- The log: %USERPROFILE%\AppData\LocalLow\kr0\Metr0niks\Player.log
  (Mac: ~/Library/Logs/kr0/Metr0niks/Player.log)

## Ubuntu (for kr0 and the crew, not testers)

The `.ps1` scripts are Windows-only; the bash equivalents live beside them. The preflight and smoke run a **Linux** build of the same commit; the **Windows** zip is what gets pushed.

```
bash tools/playtest/build.sh --only linux            # Linux player: unity/Builds/Hardlight-Linux64
bash tools/playtest/preflight.sh [--seconds 60]      # go/no-go report: unity/Builds/preflight/report.md
bash tools/playtest/smoke.sh --lan                   # host + guest copies, equal StateHash (add --chaos for rejoin / host-left)
bash tools/playtest/build.sh                         # Windows build + zip: unity/Builds/Metr0niks-Hardlight-win64.zip
bash tools/playtest/build.sh --push USER/GAME[:CHANNEL]   # builds Linux, runs the preflight, refuses on NO-GO, then butler push
```

Builds and the preflight Editor checks go through the Unity CLI (`unity build`, `unity test`, `unity run`; the command is `unity`, override with `UNITY=`, and it picks the Editor from `ProjectSettings/ProjectVersion.txt`); butler from `BUTLER=` or PATH, key from `BUTLER_API_KEY` or a prior `butler login`. The player needs a display: the scripts use `xvfb-run -a` when `DISPLAY` is unset. Runs are muted by pointing PulseAudio at nothing (they never set `METR0NIKS_AUDIO`). Close the Editor on the worktree first.

Runs with `-autopilot` or `-hlpreflight` are muted unless `-audio` (or `METR0NIKS_AUDIO=1`) is also passed.
