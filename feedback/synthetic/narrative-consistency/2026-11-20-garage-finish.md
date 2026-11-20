# Narrative consistency: garage finish (2026-11-20, audit)

**Verdict: concerns. No blocking item.** Brief: `briefs/2026-11-20-garage-finish.yaml`. Record: `2026-11-20-garage-finish.json`.

The wall tags are grounded in the bible, the named crew match their canon sheets and lore stations, and the part cards follow the lore colour rules. There is one reachable mismatch the player will see: the city map promises the Longshot at op 2, but the garage tease never lifts its stamp. There are four lows.

## Medium

- **NC-1 (ludonarrative): "Longshot unlocks" vs NOT YET AVAILABLE.** `CityMapScreen.cs:46` lists op 2's reward as "Longshot unlocks", and GDD line 556 says the Longshot unlocks with Uplink nodes. The new tease (`PlayerWords.cs:95`, `GarageFrames`) stamps NOT YET AVAILABLE with no condition, on every save. A pilot who takes op 2 is promised the frame on Dao's map and then denied it at the bay. kr0 chose the stamp words, so this goes to kr0. Options:
  1. Keep the stamp and mark the op 2 reward line as coming (proposed).
  2. Put the GDD's condition on the stamp (TAKE 2 NODES), then NOT YET AVAILABLE once that is met (proposed).
  3. Accept the gap until the frames slice lands.

## Low

- **NC-2 (lore vs lore):** BREAKER and LONGSHOT are new stamped strings, but `frame.longshot` still says "Placeholder from the image model's board text; not a decided name". `style.md` bans board text. GDD-D125 (accepted) and the city map already use the names, so the lore lags the rule. kr0 or the lore-writer settles the entries.
- **NC-3 (uncited fact):** `GarageCrew.cs` gives Dao "he/his". The canon entry says "never raises their voice" and states no gender. These are comments only, but future text prompts will copy them. Ask kr0, as was done for Spooky J.
- **NC-4 (tone):** the left wall's big pink METR0NIKS wordmark (`GarageStage.cs:272`) replaces NEO-SCRAP. In the fiction, Metr0niks is the State-run world-city, so the Krew spraying its name reads as civic pride. Options: keep it as a brand easter egg like KR0, or use a crew line there and keep the wordmark on the REFIT BAY board.
- **NC-5 (tone):** the "AUTHORISED SCRAPPERS ONLY" shutter sign (`GarageStage.cs:224`, older than this diff) is in State procedure voice and now sits next to KREW ONLY / 自己人. Options: make it a stolen sign the Krew has tagged over, or drop it.

## What passes

- **Wall tags:**
  - KREW comes from LORE-D6.
  - FREE / 自由 comes from the bible: "want people to be free".
  - SCRAP TO MECH / 废铁变机甲 comes from the bible: "scrap mechs out of what the city throws away".
  - KREW ONLY / 自己人 is new.
  - The tags add no new proper noun, the Chinese is correct, and English and Chinese are paired per the proposed Chinglish rule. Tags are in crew pink and cyan, and KR0 is the allowed easter egg.
  - HACK THE PLANET (a film line) and the unloreed NEO-SCRAP and THE SCRAPYARD are gone.
  - Caveat: with no CJK font, only pillar 1 falls back to English (FREE). The other two tags drop their Chinese line, so the bay shows no Chinglish at all.
- **Crew at their stations** (`place.garage`: "Spooky J's bench, Dz33's rig and Dao's counter"):
  - Spooky J is "he". He has a grey afro, goggles up, a khaki apron, a pink rag and the torch in his right hand, all as on his sheet.
  - Dz33 is "she". She has a blonde bob, a headset with a mic, a green hoodie and the cyan rig on her left wrist, and the laptop on her back carries a pink sticker. The code rightly leaves out the real-brand logo on her canon sheet's laptop.
  - Dao has cornrows, a headlamp, an olive jacket with pink patches and a satchel. The register and parts crate fit "buys scrap, sells parts".
- **PlayerWords:** YOUR FRAME, COLLECTION, CITY MAP, REST STOP, "Pick an op at Dao's counter", COMMON/RARE/EPIC (the GDD's three rarities), Mk, WORN, and BOUGHT/FITTED/UPGRADED/REPAIRED. None of them adds a proper noun or breaks tone.
- **ASSET-043 cards** (from the contact sheet): no words, no red, crew tan and rust with pink and cyan, and the Breaker as the only corner frame. The Uplink antenna fits the Krew's hacker side.

## For the art-director (not lore)

- The bought parts (shotgun, buster, cryo, strider, treads, slag) look as rust-stained as the starters, so the spec's "bought parts look cleaner" does not read.
- Reactor Mk1's dial carries a small glyph that may read as a numeral.

## Not checked

- No play capture: positions and the CJK fallback were checked from code only.
- I did not run git. Per my hard limits I read the orchestrator's diff copy and the working tree.
