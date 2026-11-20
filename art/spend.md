# Scenario spend ledger

Every Scenario run (images, 3D, audio) appends one row here in the same commit that uses the credits. `npm test` checks the rows and the weekly cap (`tests/art/spend-check.mjs`). kr0 adopted this on 2026-11-03 (`feedback/human/2026-11-04-scenario-spend-marks.md`).

cap_starts: 2026-11-07
weekly_cap_cu: 2000

kr0 top-up 2026-11-16 (project chat, 03:32Z): "we have 4000 more scenario credit. let threads use it." Rows charged to it start `kr0-ok: 4,000 CU top-up 2026-11-16` and give the thread's running total of the 4,000.

Weeks run Monday to Sunday (UTC). To go over the cap, kr0 says so in the thread and the row's note starts with `kr0-ok:` and quotes where. Spec is an `ASSET-NNN` id, `bakeoff`, `soundtrack` or `backfill`.

| date | thread | spec | model | CU | note |
| --- | --- | --- | --- | --- | --- |
| 2026-11-01 | ink proof of concept | backfill | Gemini 3.1 + Tripo P2 | 560 | from the Scenario usage report |
| 2026-11-02 | hardlight lead, art, bake-off, soundtrack | backfill | all | 5862 | usage report total for the day (105 CU refunded) |
| 2026-11-03 | props v3, garage sheets, items | backfill | Gemini 3.1 + Tripo P2 | 1104 | usage report total for the day |
| 2026-11-12 | Create Juggernaut concept art and model | ASSET-045 | Gemini 3.1 | 84 | concept round 1, four directions (21 CU each) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-046 | Gemini 3.1 | 42 | turnaround r1 and concept refresh from kr0's keep of C |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-046 | Gemini 3.1 | 20 | turnaround r2 from the critic's notes |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-046 | Gemini 3.1 | 120 | turnaround r3, r4, r5 (posture fix, 2 images each) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-047 | Gemini 3.1 | 60 | animation sheets: locomotion, action (one blocked by the safety filter, 20 CU) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-046 | Gemini 3.1 | 20 | turnaround r6 (emblem removed) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-047 | Gemini 3.1 | 40 | animation sheets r2 |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-047 | Gemini 3.1 | 20 | three-point lope walk sheet (kr0's gait pick) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-048 | Gemini 3.1 | 105 | kr0-ok: thread 2026-11-13 "continue with the meshes i have bought top-up. there is 4122 CU now in scenario." Part refs: 6 first tries, upper arm and shin redraws |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-048 | Tripo P2 | 1440 | kr0-ok: same top-up go. Six part meshes at 240 each |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-049 | Gemini 3.1 | 52 | kr0-ok: thread 2026-11-13 "continue with the meshes i have bought top-up." Tick drone part refs, 2 + 2 redraws |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-049 | Tripo P2 | 720 | kr0-ok: same top-up go. Tick hull (twice, first retired) and leg |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-048 | Gemini 3.1 | 156 | kr0-ok: desk fix mark 2026-11-13 "think pivot and socket joints ... use critic to review the joints" on the top-up go. Joint redraws r3 to r6 (12 images) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-048 | Tripo P2 | 1200 | kr0-ok: same fix mark. Five v2 part meshes at 240 each |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-048 | Gemini 3.1 | 54 | kr0-ok: thread 2026-11-13 "i've bought more credits. continue with your work." Super arm r7 and r8 refs (4 images) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-048 | Tripo P2 | 480 | kr0-ok: same. Super arm r8 meshes (2) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-048 | Gemini 3.1 | 40 | kr0-ok: kr0's 3,000 CU cap for the polish pass (relayed by the coordinator), requests from "Polish Hardlight visuals and ship to itch". r9 refs: super forearm, super upper arm, shin |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-048 | Tripo P2 | 720 | kr0-ok: same polish cap. r9 meshes (3) |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-051 | Gemini 3.1 | 52 | kr0-ok: kr0's 3,000 CU polish cap (relayed by the coordinator), request from "Polish Hardlight visuals and ship to itch". Breaker thigh and shin refs, 2 rounds |
| 2026-11-13 | Create Juggernaut concept art and model | ASSET-051 | Tripo P2 | 480 | kr0-ok: same polish cap. Breaker thigh and shin meshes |
| 2026-11-14 | Create Juggernaut concept art and model | ASSET-062 | Gemini 3.1 | 110 | kr0-ok: kr0's 3,000 CU polish cap, 300 CU for this study (relayed by the coordinator, request from "Polish Hardlight visuals and ship to itch"). State fleet colour study A, B, C plus 2 rerolls |
| 2026-11-14 | Create Juggernaut concept art and model | ASSET-063 | Gemini 3.1 | 104 | kr0-ok: kr0's 3,000 CU polish cap, 150 CU for these views (relayed by the coordinator, request from "Polish Hardlight visuals and ship to itch"). Megacity day and dusk views, 3 plus 2 rerolls |
| 2026-11-15 | Create Juggernaut concept art and model | ASSET-062 | Gemini 3.1 | 63 | kr0-ok: same 300 CU study cap inside kr0's 3,000 CU polish cap; round r3 for kr0's fix mark (sub-20261114234916-167), 2 sheets plus 1 reroll (63 CU) |
| 2026-11-16 | Create Juggernaut concept art and model | ASSET-051 | Gemini 3.1 + Tripo P2 | 253 | kr0-ok: kr0's 3,000 CU polish cap; r3 for kr0's fix mark (sub-20261115232120-854, missing hips): Breaker pelvis ref 13 CU and mesh 240 CU |
| 2026-11-16 | Create Juggernaut concept art and model | ASSET-048 | Gemini 3.1 + Tripo P2 | 521 | kr0-ok: kr0's 3,000 CU polish cap; r10 for kr0's fix mark (sub-20261116014841-427, dangling super arm): 3 refs 41 CU, 2 meshes 480 CU (the first, run without the runbook settings, retired) |
| 2026-11-16 | Create Juggernaut concept art and model | ASSET-048 | Gemini 3.1 + Tripo P2 | 268 | kr0-ok: polish cap, 400 CU for M3 (polish thread request relayed by the coordinator): hunched torso, 2 refs 28 CU, mesh 240 CU |
| 2026-11-16 | Create Juggernaut concept art and model | ASSET-050 | Gemini 3.1 + Trellis 2 | 383 | kr0-ok: 4,000 CU top-up 2026-11-16; polish batch: street kit, Trellis test 55, metroliner car ref 13, seven meshes 315. Running total 506 of 4,000 |
| 2026-11-16 | Create Juggernaut concept art and model | ASSET-048 | Gemini 3.1 + Trellis 2 | 143 | kr0-ok: 4,000 CU top-up 2026-11-16; shield request (coordinator, 300 CU cap): 2 shield sheets 40, eye-stencil edit 13, two plate meshes 90. r12 follow-ups were local, 0 CU. Running total 649 of 4,000 |
| 2026-11-16 | Create Juggernaut concept art and model | ASSET-065 | Gemini 3.1 | 123 | kr0-ok: 4,000 CU top-up 2026-11-16; polish batch (relayed by the coordinator, 1,900 CU cap): uplink podium station and breakables sheets, r1 2+2 at 2K (82), r2 1+1 (41). Running total 123 of 4,000 |
| 2026-11-17 | Metr0niks Warden boss | ASSET-068 | Gemini 3.1 | 91 | kr0-ok: under the 100 CU no-card limit; 700 CU card pending. Warden part images r1: 6 parts at 13 plus 1 pincer redraw |
| 2026-11-17 | Metr0niks Warden boss | ASSET-068 | Gemini 3.1 | 52 | kr0-ok: 700 CU decision card in thread "Build Warden boss, concept to animated mesh", 2026-11-17. Warden part images r2: 4 redraws (hull, upper leg, claw arm, claw palm) at 13. Running total 143 of 700 |
| 2026-11-17 | Metr0niks Warden boss | ASSET-068 | Trellis 2 | 135 | kr0-ok: 700 CU decision card in thread "Build Warden boss, concept to animated mesh", 2026-11-17. Warden meshes m1: hull, lower leg, pincer at 45. Running total 278 of 700 |
| 2026-11-17 | Metr0niks Warden boss | ASSET-068 | Gemini 3.1 | 65 | kr0-ok: 700 CU decision card in thread "Build Warden boss, concept to animated mesh", 2026-11-17. Warden part images r3: upper leg 1, claw arm 2, claw palm 2 at 13 (one blocked send not billed). Running total 343 of 700 |
| 2026-11-17 | Metr0niks Warden boss | ASSET-068 | Gemini 3.1 | 39 | kr0-ok: 700 CU decision card in thread "Build Warden boss, concept to animated mesh", 2026-11-17. Warden claw palm r4: 3 images at 13, none within 15% on ball/block. Running total 382 of 700 |
| 2026-11-17 | Metr0niks Warden boss | ASSET-068 | Trellis 2 | 135 | kr0-ok: 700 CU decision card in thread "Build Warden boss, concept to animated mesh", 2026-11-17. Warden meshes m2: upper leg, claw arm, claw palm at 45; wrist carve, palm ball scale and assembly local at 0 CU. Running total 517 of 700 |
| 2026-11-18 | Rework street kit to grimy dystopian look | ASSET-050 | Gemini 3.1 | 84 | kr0-ok: 1,100 CU decision card for ASSET-050, 2026-11-16, and fix mark sub-20261118024131-609 (2026-11-18); r3 vehicles sheet, 4 at 2K (patrol vehicle, ambulance, metroliner car). Running total 467 of 1,100 |
| 2026-11-18 | Rework street kit to grimy dystopian look | ASSET-050 | Gemini 3.1 | 84 | kr0-ok: 1,100 CU decision card for ASSET-050, 2026-11-16, and fix mark sub-20261118024131-609 (2026-11-18); r3 street furniture sheet, 4 at 2K (mast, kiosk, vending machine, barricade). Running total 551 of 1,100 |
| 2026-11-18 | Rework street kit to grimy dystopian look | ASSET-050 | Gemini 3.1 | 56 | kr0-ok: 1,100 CU decision card for ASSET-050, 2026-11-16, and fix mark sub-20261118024131-609 (2026-11-18); r3 ambulance redo, 4 at 1K; derelict variants local at 0 CU. Running total 607 of 1,100 |
| 2026-11-18 | Rework street kit to grimy dystopian look | ASSET-050 | Gemini 3.1 | 56 | kr0-ok: 1,100 CU decision card for ASSET-050, 2026-11-16, and fix mark sub-20261118024131-609 (2026-11-18); r3 metroliner redraw after the critic, 4 at 1K. Running total 663 of 1,100 |
| 2026-11-18 | Rework street kit to grimy dystopian look | ASSET-050 | Trellis 2 | 360 | kr0-ok: 1,100 CU decision card for ASSET-050, 2026-11-16, and keep mark on the r3 refs (submissions sub-20261118031838-270, sub-20261118032816-784); m3 meshes, 8 at 45 (mast, kiosk, vending, barricade, patrol, ambulance, metroliner b and c). Running total 1,023 of 1,100 |
| 2026-11-18 | Better Elite walker | ASSET-075 | Gemini 3.1 | 80 | kr0-ok: 4,000 CU extra budget for the Elite walker redesign (relayed by the coordinator, 2026-11-18). Concept r1, 4 turnaround sheets at 2K (20 each). Running total 80 of 4,000 |
| 2026-11-18 | Better Elite walker | ASSET-075 | Gemini 3.1 | 91 | kr0-ok: 4,000 CU extra budget for the Elite walker (coordinator, 2026-11-18) and kr0's concept pick (thread, "go with centaur"). Riot Captain part images r1, 6 at 13, and the forearm redraw after the critic, 13. Running total 171 of 4,000 |
| 2026-11-18 | Better Elite walker | ASSET-075 | Trellis 2 | 270 | kr0-ok: same budget and pick. Six part meshes at 45 (base, torso, upper arm, forearm r2, thigh, shin); decimation, ball fixes and assembly local at 0 CU. Running total 441 of 4,000 |
| 2026-11-19 | Better Elite walker | ASSET-076 | Gemini 3.1 + Trellis 2 | 136 | kr0-ok: 4,000 CU top-up for the Elite (2026-11-18) and kr0's ask "equip our centaur with a police spear and a machine gun" (thread, 2026-11-19). Loadout sheet 20, gun and spear part images 26, two meshes 90. Running total 577 of 4,000 |
| 2026-11-20 | Concept the Enforcer enemy | ASSET-078 | Gemini 3.1 | 60 | kr0-ok: kr0's Review Desk mark on GDD-D141 (2026-11-20) "Start with concept art 3 different concepts"; under the 100 CU no-card limit. Concept r1, 3 turnaround sheets at 2K (20 each) |
| 2026-11-20 | Finish the garage experience | ASSET-043 | Gemini 3.1 | 198 | kr0-ok: 250 CU decision card, thread Finish the garage experience, 2026-11-20. Part cards r1, 15 at 1K (13 each, 14 with three refs). Running total 198 of 250 |
| 2026-11-20 | Finish the garage experience | ASSET-043 | Gemini 3.1 | 39 | kr0-ok: 250 CU decision card, thread Finish the garage experience, 2026-11-20. Part cards r2, 3 rerolls of clear failures (shotgun, pile, mk3) at 13. Running total 237 of 250 |
| 2026-11-20 | Make animated Safehouse chapel art | ASSET-077 | Gemini 3.1 | 60 | kr0-ok: kr0's Review Desk answer on q-safehouse-vows and GDD-D144 (2026-11-20) "The art of the safe house is important. It's full screen and animated like the start screen", relayed by the coordinator; under the 100 CU no-card limit. Run r1, 3 people-free chapel plates at 2K (20 each); animation is hand compositing at 0 CU |
| 2026-11-20 | Concept the Enforcer enemy | ASSET-080 | Gemini 3.1 | 173 | kr0-ok: 600 CU decision card in thread "Concept the Enforcer enemy", 2026-11-20 03:05Z. Part images r1, 8 at 13-14 (107), and r2 redraws after the critic, 5 (66). Running total 173 of 600 |
| 2026-11-20 | Concept the Enforcer enemy | ASSET-080 | Trellis 2 | 360 | kr0-ok: same 600 CU card. Eight part meshes at 45; decimation, recolour, ball resizing and assembly local at 0 CU. Running total 533 of 600 |
| 2026-11-20 | Make animated Safehouse chapel art | ASSET-077 | Gemini 3.1 | 40 | kr0-ok: same ask as the r1 row (q-safehouse-vows, 2026-11-20); the critic's r1 fixes, two plate edits at 2K (20 each). Running total 100 for ASSET-077, at the 100 CU no-card limit |
| 2026-11-20 | Garage UI rework | ASSET-082 | Gemini 3.1 | 90 | kr0-ok: under the 100 CU no-card limit; kr0's Review Desk answer on q-garage-finish 2026-11-20 'This ui needs major rework'. Concept r1, 6 full-screen mockups at 1K (15 each with six refs; 9 at 2K would have been 198) |
| 2026-11-20 | Make animated Safehouse chapel art | ASSET-083 | Scenario Nano Banana 2.1 | 26 | kr0-ok: kr0's Review Desk answer on q-unknown-nodes 2026-11-20 "Chapel, Night bazaar, Meet Defector. Build each of them", relayed by the coordinator; under the 100 CU no-card limit. Night Bazaar stall r1, 2 plates at 2K (13 each); the Gemini API had no credits left |
| 2026-11-20 | Make animated Safehouse chapel art | ASSET-084 | Scenario Nano Banana 2.1 | 26 | kr0-ok: same answer as the ASSET-083 row. Meet the Defector back alley r1, 2 plates at 2K (13 each); loops are hand compositing at 0 CU |
