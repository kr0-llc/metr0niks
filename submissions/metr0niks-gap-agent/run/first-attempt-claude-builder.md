# Gap agent run 2026-11-16T03-36-12

## Scan 0

Scanned 358 C# files; 134 paths claimed on BOARD.md, 229 changed on other branches.

| # | Gap | Status | Score | Why |
| --- | --- | --- | --- | --- |
| 1 | Settings: remappable keys (`players-and-interface-settings-remappable-keys`) | missing | 30 | clear |
| 2 | Netsight Mk III effects (`pods-call-ins-and-netsight-netsight-mk-iii-effects`) | missing | 0.75 | in flight elsewhere: Core/Campaign/NetsightRules.cs (consolidate-verify); Hardlight/Sim (held (--avoid)); claimed on BOARD.md: Core/Campaign/NetsightRules.cs; touches the sim (goldens re-record) |
| 3 | Elite pod drop (`pods-call-ins-and-netsight-elite-pod-drop`) | missing | 0.6 | in flight elsewhere: Hardlight/Sim/RaidEnemies.cs (event2); Hardlight/Sim (held (--avoid)); Hardlight/Sim/HlEvents.cs (event2); claimed on BOARD.md: Hardlight/Sim/RaidEnemies.cs, Hardlight/Sim/HlEvents.cs; touches the sim (goldens re-record) |
| 4 | Overdrive core (Core) (`parts-overdrive-core`) | missing | 0.45 | in flight elsewhere: Hardlight/Sim/RaidCombat.cs (event2); Hardlight/Sim (held (--avoid)); claimed on BOARD.md: Core/Campaign/Parts.cs, Hardlight/Sim/RaidCombat.cs; touches the sim (goldens re-record) |
| 5 | Arc caster (Arm-R) (`parts-arc-caster`) | missing | 0.4 | in flight elsewhere: Hardlight/Sim/RaidCombat.cs (event2); Hardlight/Sim (held (--avoid)); claimed on BOARD.md: Core/Campaign/Parts.cs, Hardlight/Sim/RaidCombat.cs; touches the sim (goldens re-record) |
| 6 | Scrap cache pod (`pods-call-ins-and-netsight-scrap-cache-pod`) | missing | 0.34 | in flight elsewhere: Hardlight/Sim (held (--avoid)); Hardlight/Sim/HlEvents.cs (event2); claimed on BOARD.md: Core/Rules/PodRules.cs, Hardlight/Sim/HlEvents.cs; touches the sim (goldens re-record) |
| 7 | Strike beacon pod (`pods-call-ins-and-netsight-strike-beacon-pod`) | missing | 0.34 | in flight elsewhere: Hardlight/Sim (held (--avoid)); Hardlight/Sim/HlEvents.cs (event2); claimed on BOARD.md: Core/Rules/PodRules.cs, Hardlight/Sim/HlEvents.cs; touches the sim (goldens re-record) |
| 8 | Grav-skids (Legs) (`parts-grav-skids`) | missing | 0.3 | in flight elsewhere: Hardlight/Sim/Raid.cs (event2); Hardlight/Sim (held (--avoid)); claimed on BOARD.md: Core/Campaign/Parts.cs, Hardlight/Sim/Raid.cs; touches the sim (goldens re-record) |
| 9 | Contracts (`contracts-and-sector-conditions-contracts`) | partial | 0.28 | in flight elsewhere: Hardlight/Sim (held (--avoid)); Hardlight/Sim/RaidStats.cs (consolidate-verify); Hardlight/Runtime/Ui/PauseScreen.cs (ui-redesign); claimed on BOARD.md: Core/Rules/Levels.cs, Hardlight/Sim/RaidStats.cs; touches the sim (goldens re-record) |
| 10 | Call-in supplies (`pods-call-ins-and-netsight-call-in-supplies`) | missing | 0.26 | in flight elsewhere: Hardlight/Sim (held (--avoid)); claimed on BOARD.md: Core/Campaign/CampaignSave.cs; touches the sim (goldens re-record) |
| 11 | Tick drone blast on death (`bosses-and-enemies-tick-drone-blast-on-death`) | missing | 0.23 | in flight elsewhere: Hardlight/Sim (held (--avoid)); Hardlight/Sim/RaidCombat.cs (event2); Hardlight/Sim/HlRoster.cs (event2); claimed on BOARD.md: Hardlight/Sim/RaidTick.cs, Hardlight/Sim/RaidCombat.cs, Hardlight/Sim/HlRoster.cs; touches the sim (goldens re-record) |
| 12 | Redline vent (Shoulder) (`parts-redline-vent`) | missing | 0.23 | in flight elsewhere: Hardlight/Sim/RaidCombat.cs (event2); Hardlight/Sim (held (--avoid)); claimed on BOARD.md: Core/Campaign/Parts.cs, Core/Rules/Heat.cs, Hardlight/Sim/RaidCombat.cs; touches the sim (goldens re-record) |
| 13 | Wrecker (`bosses-and-enemies-wrecker`) | missing | 0.2 | in flight elsewhere: Hardlight/Sim/Raid.cs (event2); Hardlight/Sim (held (--avoid)); Hardlight/Sim/RaidEnemies.cs (event2); claimed on BOARD.md: Hardlight/Sim/Raid.cs, Hardlight/Sim/RaidEnemies.cs, Hardlight/Sim/HlRoster.cs, Hardlight/Runtime/EnemyViews/EnemyViewRoster.cs; touches the sim (goldens re-record) |
| 14 | Seismic hammer (Arm-L) (`parts-seismic-hammer`) | missing | 0.2 | in flight elsewhere: Hardlight/Sim/RaidCombat.cs (event2); Hardlight/Sim (held (--avoid)); claimed on BOARD.md: Core/Campaign/Parts.cs, Hardlight/Sim/RaidCombat.cs, Hardlight/Sim/RaidSniper.cs; touches the sim (goldens re-record) |
| 15 | Breach charges (Shoulder) (`parts-breach-charges`) | missing | 0.2 | in flight elsewhere: Hardlight/Sim/RaidWorld.cs (consolidate-verify); Hardlight/Sim (held (--avoid)); Hardlight/Sim/District.cs (plaza); claimed on BOARD.md: Core/Campaign/Parts.cs, Hardlight/Sim/RaidWorld.cs, Hardlight/Sim/District.cs; touches the sim (goldens re-record) |
| 16 | Sector conditions (`contracts-and-sector-conditions-sector-conditions`) | partial | 0.19 | in flight elsewhere: Hardlight/Sim/Raid.cs (event2); Hardlight/Sim (held (--avoid)); Hardlight/Gen/RaidGen.cs (plaza); claimed on BOARD.md: Core/Rules/Levels.cs, Hardlight/Sim/Raid.cs, Hardlight/Gen/RaidGen.cs; touches the sim (goldens re-record) |
| 17 | Three and four pilots (`players-and-interface-three-and-four-pilots`) | missing | 0.16 | in flight elsewhere: Hardlight/Net/NetHost.cs (consolidate-verify); Hardlight/Sim/Raid.cs (event2); Hardlight/Sim (held (--avoid)); claimed on BOARD.md: Hardlight/Net/NetHost.cs, Hardlight/Sim/Raid.cs; touches the sim (goldens re-record) |
| 18 | The Warden (`bosses-and-enemies-the-warden`) | missing | 0.15 | in flight elsewhere: Hardlight/Sim/Raid.cs (event2); Hardlight/Sim (held (--avoid)); Hardlight/Sim/RaidBoss.cs (event2); claimed on BOARD.md: Hardlight/Sim/Raid.cs, Hardlight/Sim/RaidBoss.cs, Hardlight/Sim/HlRoster.cs, Hardlight/Gen/RaidGen.cs, Hardlight/Runtime/EnemyViews/BossView.cs; touches the sim (goldens re-record) |
| 19 | Rooftop sniper boss (`bosses-and-enemies-rooftop-sniper-boss`) | missing | 0.15 | in flight elsewhere: Hardlight/Sim (held (--avoid)); Hardlight/Sim/RaidBoss.cs (event2); Core/Profile/RulesProfile.cs (consolidate-verify); claimed on BOARD.md: Hardlight/Sim/RaidSniper.cs, Hardlight/Sim/RaidBoss.cs, Core/Profile/RulesProfile.cs; touches the sim (goldens re-record) |
| 20 | Match stats in full (`players-and-interface-match-stats-in-full`) | missing | 0.15 | in flight elsewhere: Hardlight/Sim/RaidStats.cs (consolidate-verify); Hardlight/Sim (held (--avoid)); Hardlight/Runtime/Ui/ReportScreen.cs (ui-redesign); claimed on BOARD.md: Hardlight/Sim/RaidStats.cs; touches the sim (goldens re-record) |
| 21 | Generator marks (`city-and-world-generator-marks`) | partial | 0.13 | in flight elsewhere: Hardlight/Gen/RaidGen.cs (plaza); Hardlight/Gen (held (--avoid)); Hardlight/Sim/Raid.cs (event2); claimed on BOARD.md: Hardlight/Gen/RaidGen.cs, Hardlight/Sim/Raid.cs; touches the sim (goldens re-record) |
| 22 | Hazard props (`city-and-world-hazard-props`) | missing | 0.12 | in flight elsewhere: Hardlight/Sim/District.cs (plaza); Hardlight/Sim (held (--avoid)); Hardlight/Gen/RaidGen.cs (plaza); claimed on BOARD.md: Hardlight/Sim/District.cs, Hardlight/Gen/RaidGen.cs, Hardlight/Runtime/DistrictView.cs; touches the sim (goldens re-record) |
| 23 | Sniper pair (`bosses-and-enemies-sniper-pair`) | missing | 0 | blocked by bosses-and-enemies-rooftop-sniper-boss; in flight elsewhere: Hardlight/Sim (held (--avoid)); Core/Profile/RulesProfile.cs (consolidate-verify); claimed on BOARD.md: Hardlight/Sim/RaidSniper.cs, Core/Profile/RulesProfile.cs; touches the sim (goldens re-record) |
| 24 | Wave-3 boss slot (`bosses-and-enemies-wave-3-boss-slot`) | missing | 0 | blocked by bosses-and-enemies-rooftop-sniper-boss; in flight elsewhere: Core/Profile/RulesProfile.cs (consolidate-verify); Hardlight/Gen/RaidGen.cs (plaza); Hardlight/Gen (held (--avoid)); claimed on BOARD.md: Core/Profile/RulesProfile.cs, Hardlight/Gen/RaidGen.cs; touches the sim (goldens re-record) |
| 25 | Music (`players-and-interface-music`) | missing | 0 | blocked by bosses-and-enemies-the-warden; in flight elsewhere: Hardlight/Runtime/Feel/HlMusic.cs (ui-redesign) |

**Backlog rows the code already has** (move them back into the GDD):
- Saving to disk: unity/Assets/Hardlight/Runtime/HlSaveStore.cs:12, unity/Assets/Hardlight/Runtime/HlSaveStore.cs:51
- Settings: Reduced effects: unity/Assets/Hardlight/Runtime/EnemyViews/BossView.cs:310

## Goal 1: Settings: remappable keys

Picked `players-and-interface-settings-remappable-keys` at score 30 ({"value":3,"effort":1,"readiness":1,"partial":1,"deps":1,"sim":1,"inFlight":1,"claimed":1,"known":1}): clear.

Builder (claude -p, sonnet) exit 1. Its report:

Not logged in · Please run /login

### Check 1

Probes: missing (not met: a key map with defaults, rebind, labels and a saved file; the raid input reads every remappable key through the key map; bindings load from and save to persistentDataPath/hardlight/keys.json; EditMode tests for the key map). Unity: 0 tests: 0 passed, 0 failed, 0 skipped.

Builder (claude -p, sonnet) exit 1. Its report:

Not logged in · Please run /login

### Check 2

Probes: missing (not met: a key map with defaults, rebind, labels and a saved file; the raid input reads every remappable key through the key map; bindings load from and save to persistentDataPath/hardlight/keys.json; EditMode tests for the key map). Unity: 0 tests: 0 passed, 0 failed, 0 skipped.

Builder (claude -p, sonnet) exit 1. Its report:

Not logged in · Please run /login
