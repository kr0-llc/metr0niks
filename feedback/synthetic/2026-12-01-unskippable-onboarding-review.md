# Review: unskippable onboarding (GDD-D249), 2026-12-01

One round. Read cold from the diff; no Unity run (not re-run by rule). Compile sweep over unity/Assets found no reference to a removed member (SkipOpeningNow, SkipTraining, SkipHint, SkipHintFor, SkipY, SkipHintShown, SkipTrainingShown, pz.skiptraining): clean. Opening.SkipBits, Campaign.SkipOpening and Raid.SkipTutorial stay for tests, QaCampaignRun and the dev console, as intended.

Paths checked and sound: OpenLobby callers (title via TryOpenLobby; HlNetBoot; LobbyScreen/Coop re-entry only inside a room that was entered gated); TryOpenLobby with Campaign == null is blocked (CoopOpen(null) false), so NewCampaign() inside OpenLobby is unreachable from the title; TutFinished is TutStage == Done, set by tutFinish(false) on the HOLD E beat (or by the dev `tutorial skip`), so TrainedTick sets the bit exactly once and cannot loop; PlayIntro from CONTINUE works (ShowCityMap builds on demand, Transmission is lazy, IntroTick drives EndIntro, which sets Intro).

## Findings (ranked)

1. MUST-FIX, stale GDD text. design/gdd.md:658 (The opening) still says "(a Tab skip still gets it)" in the Dao-greeting sentence, while the same paragraph now says nothing skips a beat. Fix: delete the parenthesis. Same stale wording in code comments: HlGame.Opening.cs:13 ("Tab at the ..."), :100 ("or Tab skipped it"), Campaign.cs:75 summary line ("Tab at the start: skip ...").

2. MUST-FIX, sticky toast. HlGame.TryOpenLobby / HlNetBoot.cs (held-link branch) set `game.Toast = CoopLockedNote`, and nothing clears Toast (only a save-failure recovery does, HlGame.cs:141). TitleScreen.cs:126 prints `game.Toast` on every Show, so "Finish First Light's training to unlock CO-OP." stays on the title after the pilot has trained, and on later returns to the title. Fix: in TrainedTick, after MarkOpening(Trained), `if (Toast == CoopLockedNote) Toast = null;`, and in TryOpenLobby's open branch the same clear. Or have TitleScreen show the note only while !CoopOpen.

3. MUST-FIX, missing test on the one rule that changed in the sim-adjacent path. Nothing tests TrainedTick: that Trained stays unset when a training raid is lost or abandoned before the HOLD E beat, and is set when tutFinish runs. HardlightOpeningTests covers CoopOpen and ResumePlaysIntro only. Fix: one EditMode test that drives a tutorial Raid to a loss (Trained stays 0) and one to TutFinished (bit set, saved). Also untested: TryOpenLobby's locked branch (stays on Title, Toast set) and the HlNetBoot held-link branch (FromUrl parse of `?join=`).

4. MINOR, web invite is dropped, not parked. HlNetBoot.cs: on a held ?join= link `started = true` and the code is discarded, so a pilot who finishes the onboarding must be sent the link again and the page reloaded. Acceptable under "no edge cases", but say it in the toast ("...then open the link again") or keep the code for the lobby's join field.

5. MINOR, a level-0 campaign mid-onboarding shows two NEW CAMPAIGN words on the title (PrimaryLabel is keyed on level > 0), though the pink one resumes. A pilot can read it as a restart. Existing quirk, now more visible because CONTINUE can replay the intro; fold into the next title slice.

6. MINOR, unrelated to D249 but now reachable: HlGame.NewCampaign() saves a campaign with Opening = All before StartNewCampaign zeroes it (HlGame.Opening.cs:47-48); a crash between the two writes leaves a fully onboarded fresh save. One-frame window; set Opening = 0 before the first Save if you touch it.

## GDD match
Pause row, title row, training "Once" bullet and the Co-op "Opens after the onboarding" bullet match the code (CO-OP and ?join= gated on Opening.Done = GarageDone && Trained; toast text identical). Only item 1 is out of step. No build-specific wording crept into gdd.md. No Sim/ rule change (RaidTutorial.cs only drops a view constant and edits comments), so no determinism risk. design/prototypes/hardlight-tdd.md was not in the diff; nothing in it was made false that I could see (grep it for "SKIP TRAINING" once).
