# Review: extract carries the team (GDD-D114), 2026-11-15

Verdict: PASS with concerns. No code changed by the reviewer; Unity not run.

1. Advance path. HlGame.cs:229-246 now runs the normal extract for a downed local pilot. Campaign.Advance (Sim/CampaignExtensions.cs:16-26) reads m.Scrap, m.Taken, m.MaxArmor, m.CrateItem straight off the mech and never checks Dead, so scrap banks, wear applies, level+1 and the crate item is kept. Nothing in Sim clears Scrap or CrateItem when a mech goes down. Contract pay already skips downed mechs (RaidPods.cs:195), matching the GDD. Net effect: a downed carrier KEEPS the crate item. That fits "success for every pilot" but is not stated in the GDD (gdd.md:335 says "kept only if that pilot extracts"; read with D114 it now means the team extracts). Comment at Sim/Raid.cs:39 ("lost with a death") is still true only for a real death; fine.
2. Other paths. No remaining down=death assumption found: HlGame.Coop.cs has none, ReportScreen.cs:53 keys off LastWasDeath, so a downed pilot gets the EXTRACTED report. Sim extract trigger (Raid.cs:643) still needs a living presser, as intended. No test asserts down-at-extract = death (HardlightReviveTests, HardlightSpectateTests, NetPlayTests, DevRaidSavePlayTests checked by grep). Missing test: none covers the new rule (downed local pilot at OnExtracted banks, level+1, LastWasDeath false). Add one (PlayMode co-op, or an EditMode test of Campaign.Advance with a Dead mech).
3. Banner. No test or other file asserts the old string "YOUR SCRAP STILL BANKS" (grep clean). Spectate.cs:40 is the only change.
4. Compile risk: none; one deleted line, a block comment and a string.
5. Docs. gdd.md:80 and the Co-op "Down at extract" line match the code. Concerns:
   - Banner (Spectate.cs:40) promises extraction, but ReviveWhen.Never also holds when the partner may die too (team wipe is still a death). Suggest "NO REVIVE NOW: IF YOUR TEAM EXTRACTS, YOU GO WITH IT".
   - decisions/gdd-decisions.md GDD-D113 row still says "a pilot down at extract takes a death"; add "superseded by D114".
   - Add one GDD line on the crate item for a downed carrier.
6. Fun risk. A pilot downed in wave 5 now gets the full climb for free; revive price is moot late. Intended by kr0; watch in the sweep.
