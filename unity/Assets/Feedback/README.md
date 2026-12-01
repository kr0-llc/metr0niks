# Metr0niks feedback modal

One feedback widget for every Metr0niks Unity scene and prototype (kr0 2026-12-01), modelled on SailOut's card. Assembly `Metr0niks.Feedback` (`Runtime/`, references Unity packages only, auto-referenced), tests `Metr0niks.Feedback.Tests` (`Tests/`, EditMode).

## What the player gets

F2 on any keyboard (on every screen; a focused text field never blocks it) or a typed ? (not while typing) grabs the frame, then opens the card: the screenshot with an include toggle, pen marks in pink, cyan or yellow (CLEAR MARKS), INCLUDE LOGS (on by default), optional kind chips, a 500-character note, SEND and CANCEL. Esc, F2 or CANCEL close it. SEND says "Sent", or on desktop "Saved, sends when online" (the post waits in `persistentDataPath/feedback-outbox/` and retries every 5 minutes), or on the web "Not sent (text kept)". The line under the shot says what is sent and where it came from.

## Adopting it in a scene

```csharp
using Metr0niks.Feedback;

FeedbackSource.Register("myscene", level: () => CurrentLevelName, context: () => MyStateAsJson(),
    opened: () => Pause(true), closed: () => Pause(false), blocked: () => ConsoleOpen);
FeedbackModal.Ensure();
```

Add `"Metr0niks.Feedback"` to the scene's asmdef references. Every hook is optional: `build` (default `Application.version`), `level`, `context` (a raw JSON object), `kinds` (default bug, look, level, mech, idea), `blocked`, `textFocus` (your own IMGUI fields; uGUI InputFields are checked anyway), `opened`/`closed` (pause, free the cursor), `cameraFor` (the shot when the back buffer reads blank), `systemText`. Hide your own tool overlays while `FeedbackModal.Capturing`; skip your own Esc while `FeedbackModal.OwnsKeys`. A button opens it with `FeedbackModal.Begin()`; a console sends without the card with `FeedbackModal.SendNow(note, kind)`. uGUI EventSystems are switched off while the card is up, so nothing under it takes clicks or Enter.

One game holds the registration at a time; a scene that registers resets it on destroy, and Hardlight registers again on the next scene change when nothing holds it. Registered today: Hardlight (`Hardlight/Runtime/Diag/HardlightFeedback.cs`, game `hardlight`), Hardlight Lab (`Hardlight/Lab/LabFeedback.cs`, `hardlight-lab`), FoundryLab (`Hardlight/Lab/FoundryLabFeedback.cs`, `foundrylab`), SailOut (`SailOut/Runtime/SoFeedback.cs`, `sailout`).

## Where reports go, and who gets them

`FeedbackIntake` posts the body to `/api/feedback`: on desktop the Firestore `intake` collection (`firestore://metr0niks`, or an http(s) URL in `HL_FEEDBACK_URL` or the pref `hl.web.baseUrl`); Hardlight's web player through its page's fetch bridge. kr0-linux pulls them (`npm run firebase:pull`, `feedback:pull`, `feedback-push.sh`) into `feedback/human/web/<id>/report.md`, which the Review Desk shows.

Each body carries `surface` (the game id, so old filters keep working), `source {game, scene, build, level, platform}`, `kind`, `marked`, `includeShot`, `text`, `system`, `context` (the scene's JSON), `logs` and `shot` (base64 PNG, at most 1280 wide).

**Logs** (kr0 2026-12-01: every report arrives with its logs). `FeedbackLogs.Collect()` reads a desktop player's own `Player.log` (head with the device lines plus the newest tail); the Editor and the web player use a ring of this run's last 800 log lines, errors with their first stack lines. `FeedbackLogText` scrubs home folders, emails, key=value secrets and bearer tokens and fits it under 60 000 characters; if a body is still over the Firestore cap the logs are dropped before the report is. The intake scrubs again, keeps the log out of `report.json` (`feedback/<id>/logs.txt`, 200 KB cap), and `feedback:pull` copies it next to `report.md`, which gets a Logs section with the error lines. The Review Desk shows a log chip with the error count and a Logs button (error lines, the tail, the whole file) on each report, and the triage reads the error lines. `report.md` gets Game, Scene, Kind, Marked and a Context block. `feedback/routes.json` maps a game (and optionally a scene, which wins) to the thread that owns it; `npm run feedback:route` prints `[game/scene, build, level] kind -> owner` for each report not yet routed, and anything with no route goes to the coordinator. A new scene adds its row there.
