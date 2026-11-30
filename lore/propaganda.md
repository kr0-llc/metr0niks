# Metr0niks propaganda

The State's and the megacorps' public voice: slogans, posters, ads, signs, unit barks, in-game text and the look of each. Everything here is **proposed** unless it says canon; kr0 owns every decision. Faction facts live in `faction.government`, `faction.megacorps` (canon), `term.nutrient-plus` (canon) and `place.extraction-point`; this page collects the propaganda itself. Written 2026-11-22 from the repo (thread "Build State and megacorp propaganda artifact"; published dossier https://claude.ai/artifact/FEribNjBgKSiKU8bpEmtQS).

## Rules

- Write kr0 and Metr0niks with a zero; where styled the 0 is pink `#ff4f9a`. Krew is the faction, team means the pilots in one mission, never "BOSS" in player text (`lore/style.md`).
- No real brands, companies, products, people or cities. A new proper noun needs a lore entry first.
- State propaganda (red constructivist, smiles) and megacorp ads (glossy cyan and magenta) are two families: never on one face, board or building. Megacorp magenta stays at least 20 degrees of hue off Krew pink.
- Signs are Chinglish: an English line and a Chinese line, puns welcome. The Chinese lines are unchecked by a native reader.
- Image-model lettering on art is reference only, never canon. Captions under items on the art sheets are sheet labels, not ad copy. Final sign text is set in engine from `unity/Assets/Hardlight/Runtime/Dressing/SignWords.cs`.
- Names on the art sheets with no lore entry must not be used: Life-Secure, Health-Link, Neuro-Happy, Safe-Home, Helper-Bot-5000, Titan-Flex, Metro-Fuel, Corporate Conformity. Nutrient+ is the one canon product name.

## The State's voice

- Pseudo-communist: cooperation is mandatory. A dystopia hiding behind a smile and an illusion of diversity and inclusion (kr0, 2026-11-02). Cheerful and paternal; the threat sits under the smile (an eye over the crowd, drones over the kind officer, a hug for reporting a neighbour).
- Look: red constructivist propaganda on cream paper (rays, marching labour, gears, many hands, the eye). Districts are clinical white, blue and sodium orange; units are red with red lights and lasers on dark gunmetal (LORE-D1, canon). Game palette: red, gunmetal, white, grey, sodium orange.
- Radio voice: clipped procedure, form and file words.

## The megacorps' voice

- Commerce, not ideology: glossy promises of safety, health, vitality, service and happiness. Open cronies of the State (kr0, 2026-11-02); their Uplinks and ads are separate from the State's.
- Look: glossy cyan `#38e1ff` and magenta `#d23cff`, grinning faces, pastel pills, chrome helper robots, holograms.
- kr0 2026-11-20: megacorp ads are propaganda and join the Poster collection with the State's (14 cuts: 8 State, 6 megacorp).

## State slogans in game (SignWords.cs, proposed)

| English | Chinese |
| --- | --- |
| UNITY IS MANDATORY | 团结是义务 |
| SMILE, YOU ARE SAFE | 微笑，你很安全 |
| A TIDY STREET IS A HAPPY STREET | 整洁街道，快乐街道 |
| REPORT A NEIGHBOUR, EARN A HUG | 举报邻居，获得拥抱 |
| SAFETY IS EVERYONE'S DUTY | 安全人人有责 |
| THE STATE LOVES YOU | 国家爱你 |
| QUEUE CALMLY, LIVE LONGER | 排队冷静，活得更久 |
| MANY FACES, ONE STATE | 万人一心 |
| STATE ANNEX 7 · AUTHORISED SMILES ONLY (State Annex buildings only) | 国家附楼七号 |

Open: does the State reward informers (the "earn a hug" line)?

## Lines drawn on the State poster art (reference, not canon)

`art/levels/megacity/canon/state-propaganda-v1.jpg` (ASSET-030):

- UNITY IS MANDATORY. / 團結是必須的 (eye over a smiling, diverse crowd)
- THE STATE FEEDS ALL. / 國家哺育全體 (a hand gives Nutrient+ to a happy family)
- COOPERATION IS SECURITY. / 合作就是安全 (kind officer, child, camera drones)
- LABOR IS GLORY. / 勞動是光榮的 (marching workers under a ray-lit tower)
- ONE HEART, ONE MECHANISM. / 一心一德 (heart of gears)
- MANY HANDS, ONE BUILD. / 眾手共建 (hands meeting; hands laying bricks)
- SCREEN RESERVED FOR RE-EDUCATION. / 屏幕預留用於再教育 (blank public screen)

## Megacorp lines

- In game: SKY GLOW 天光, tag LIVE BRIGHTER 更亮生活, on megacorp ad faces only. Flagged NC-10: it names a megacorp product with no lore entry.
- Drawn on `art/levels/megacity/canon/megacorp-ads-v1.jpg` (reference): PURE NUTRITION. TOTAL VITALITY. (Nutrient+) / YOUR FAMILY'S FUTURE SECURED. (family under an umbrella) / CERTIFIED CARE. (hologram doctor) / EMOTION CONTROL. (smiling pill pack) / EFFICIENT. SILENT. LOYAL. and UNWAVERING SERVICE. (helper robot) / TOTAL VIGILANCE. ALWAYS HOME. and LIVE 24/7 SECURE STREAM. (home camera) / HAPPINESS IS MANDATORY. SERVE THE CITY. (grinning executive; flagged NC-6, it is State voice in a megacorp ad).

## The 14 poster cuts in game

Canon cuts (ASSET-042) in `art/levels/megacity/canon/kit/cuts/`. State (8): a-eye-crowd, a-brick-hands, a-many-hands, a-gear-heart, a-labor-tower, a-officer-drones, a-feeds-all, f-eye-truss. Megacorp (6): b-exec-smile, b-grin, b-helper-bot, b-holo-doctor, b-pill-pack, b-umbrella-family. Game rules: GDD-D135 and GDD-D140 (Dao pays 1 scrap per torn board, 10 for a new cut) and GDD-D158 (a torn board adds 2 to Crackdown).

Kept out of the game: a-not-ours ("Not ours. We remember.", no lore source, NC-1), a-re-education, f-torn-fist, b-nutrient, b-metro-fuel-a and b-metro-fuel-b (brand risk, NC-2), b-titan-flex (NC-3), b-hacked-skull (the Krew's pirate broadcast, for hacked panels only).

## State security barks (proposed, `content/text/_proposed/2026-11-06-state-bot-catchphrases.yaml`)

- Riot drone: "Disperse. This assembly is unlicensed." / "Cooperation is mandatory. You will comply." / "Contact lost. Resuming search pattern."
- Police walker: "Obstruction detected. Clearing." / "Plow engaged. Do not resist."
- Rooftop sniper: "Target marked." / "Beam on target. Stay still." / "Use of lethal force has been authorized."
- The Warden (unbuilt boss): "District sealed. Nobody leaves." / "All units, the Warden has the block." / "Sentence is passed. Carrying it out."

## In-game text about the State

- Alert Level (the State's answer clock for one op): `ALERT LEVEL n`, `ALERT LEVEL · MAX`, `FLAGGED`; comms "State is waking up. Keep it moving." and "Alert Level is climbing. Heavies are coming."
- Strike HUD: RESPONSE INBOUND, SECOND ALERT · DOUBLE RESPONSE, CHARGE DISARMED. Vaults: STATE VAULT NEARBY · CHECK NETSIGHT AFTER THIS WAVE. City map: "The State hits back: hold the Uplinks."

## Concept art (canon, repo paths)

- Propaganda sheets: `art/levels/megacity/canon/state-propaganda-v1.jpg`, `megacorp-ads-v1.jpg`, `billboards-v1.jpg`.
- State places: `security-base-v1.jpg` (precinct and spire), `tech-hq-v1.jpg`, `uplink-tower-v1.jpg`, `avenue-canyon-v4.jpg`, `plaza-siege-v3.jpg` (all in `art/levels/megacity/canon/`); the Defector: `art/ui/canon/defector-poster-v1.jpg`.
- Security units: `art/characters/{riot-drone,police-walker,enforcer,elite,juggernaut}/canon/`.

## Open questions

- Who leads the State, and does it have a face?
- Megacorp names: none exist; any product name needs an entry first.
- Is any megacorp friendly to the Krew? Is the units' maker a State factory or a megacorp?
- A native check of every Chinese line, one script for all of them.
