using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The words the player reads for the raid's names, in one place (UI build S2 started it; S3 widens it to every screen). kr0 2026-11-16 (LORE-D8):
    // "Uplink" is the objective's one official name ("UPLINK" in caps), never "uplink node"; "Upl1nk" is occasional leet styling, always with
    // the 1 in crew pink like the brand's 0. The wave-5 boss is the Juggernaut (the Warden is a different, unbuilt boss). S3 (kr0 2026-11-16,
    // art-asset-056: "call them netsight powers not netsight hand"): the powers are Blackout, Decoy and Supply; Trace stays "Trace (R)" and is
    // not a power; the crew flag is Ping on the middle mouse; the code that carries a campaign is the save code. Cast keys follow the open
    // slots, never a fixed "1 to 3". Pure strings.
    public static class PlayerWords
    {
        public const string Uplink = "Uplink", UplinkCaps = "UPLINK";
        /// The leet styling, coloured: the 1 always carries the crew pink.
        public const string UplinkLeet = "Upl" + Brand.PinkTag + "1</color>nk";
        public const string Juggernaut = "JUGGERNAUT", Warden = "WARDEN";
        /// The boss's name on the bar, the banner and the beat: from the boss's own kind (release pass: the Warden was called JUGGERNAUT).
        public static string BossName(BossKind k) => k == BossKind.Warden ? Warden : Juggernaut;

        /// The mission type the drop splash names (GDD glossary, GDD-D151): UPLINK RAID, CONVOY, SABOTAGE (OpFlow.Name, in caps). Strike is the code name only.
        public static string MissionKindCaps(StepKind k) => OpFlow.Name(k).ToUpperInvariant();

        public static string Powers => Loc.T("pw.powers"); public static string PowersCaps => Loc.T("pw.powerscaps");
        public const string TraceCaps = "TRACE (R)";
        public static string Ping => Loc.T("pw.ping");   // the pause CONTROLS row and the map legend (S3 review S1)
        public static string SaveCode => Loc.T("pw.savecode"); public static string SaveCodeCaps => Loc.T("pw.savecodecaps");

        /// The slots a pilot can cast from: 2, or 3 once the third slot is open and holds a power. One rule for every screen (S3 review M2): an
        /// open but empty third slot casts nothing, so its key is not shown. From the save (garage, pause) ...
        public static int CastSlots(CampaignSave s) => s != null && s.HandOpen >= 3 && ThirdHolds(s.Hand) ? 3 : 2;
        /// ... or from the raid's loadout (a locked slot is always empty, CampaignSave.Validate).
        public static int CastSlots(Loadout l) => l != null && ThirdHolds(l.Hand) ? 3 : 2;
        static bool ThirdHolds(byte[] h) => h != null && h.Length >= 3 && h[2] != 0;
        static int Clamp(int n) => n >= 3 ? 3 : 2;

        /// "1 and 2" or "1 to 3", for a sentence: "1 and 2 cast at the map cursor".
        public static string CastKeys(int slots) => Loc.T(Clamp(slots) >= 3 ? "pw.keys3" : "pw.keys2");
        public static string CastKeys(Loadout l) => CastKeys(CastSlots(l));
        /// "1 2" or "1 2 3", for a hint strip of key names.
        public static string CastKeyRow(int slots) => Clamp(slots) >= 3 ? "1 2 3" : "1 2";
        /// "1-2" or "1-3", for one key cap (pause CONTROLS).
        public static string CastCap(int slots) => Clamp(slots) >= 3 ? "1-3" : "1-2";

        /// The garage's Netsight powers fold: one line, the keys from the open slots.
        public static string PowersHint(int slots) => Loc.T("pw.powershint", CastKeys(slots));
        /// The map's hint strip (kr0 2026-11-03: shorter; Tab is the only close).
        public static string MapHint(int slots) => Loc.T("pw.maphint", CastKeyRow(slots));
        /// The in-map nudge.
        public static string CastNudge(int slots) => Loc.T("pw.castnudge", CastKeys(slots));

        // ==== UI S4 (kr0's 11-16 canon): every new player string sits here so a wording fix is one edit.

        // ---- the report: the receipt (ASSET-061 a-receipt) and the destroyed card (ASSET-061 c)
        public static string Extracted => Loc.T("pw.extracted"); public static string ClimbComplete => Loc.T("pw.climbcomplete"); public static string MechDestroyed => Loc.T("pw.mechdestroyed"); public static string TruckLost => Loc.T("pw.trucklost"); public static string TruckImpounded => Loc.T("pw.truckimpounded"); public static string Delivered => Loc.T("pw.delivered"); public static string BailedOut => Loc.T("pw.bailedout");
        /// The receipt's sub line (LORE-D7: never "Chop Shop"; place.garage). kr0 2026-11-17: KREW GARAGE alone.
        public const string ReceiptFrom = "KREW GARAGE";
        public static string Banked => Loc.T("pw.banked"); public static string Failed => Loc.T("pw.failed"); public static string Lost => Loc.T("pw.lost"); public static string Kept => Loc.T("pw.kept");
        /// The receipt's stamp (kr0 2026-11-17: BANKED, not PAID).
        public static string ReceiptStamp => Banked;
        public static string BackToGarage => Loc.T("pw.backtogarage"); public static string ToCityMap => Loc.T("pw.tocitymap"); public static string ToStop => Loc.T("pw.tostop"); public static string NewClimb => Loc.T("pw.newclimb");
        public static string KillsLine(int n) => Loc.T("pw.kills", n);
        public static string SpansLine(int n) => n > 0 ? Loc.T("pw.spans", n) : Rubble;
        /// The receipt's collapse line when no span fell, only blocks (release pass: it read "Spans dropped ×0 ... 6").
        public static string Rubble => Loc.T("pw.rubble");
        public static string ContractLine(string name) => Loc.T("pw.contractline", name);
        public static string RevivesLine(int n) => n == 1 ? Loc.T("pw.revive") : Loc.T("pw.revives", n);
        public static string FloorLine => Loc.T("pw.floor");
        /// Review S3: a raid whose scrap the bank did not take (a dev raid).
        public static string NotBanked => Loc.T("pw.notbanked");
        /// Scrap the bank took that no other line holds (a Strike's charge and quiet-bonus pay).
        /// The destroyed card's op line: the mission is lost, the op stays at its last stop.
        public static string OpKept => Loc.T("pw.opkept");
        public const string OpLost = "OP LOST";   // GDD-D158: a wipe, quit or crash loses the op (it starts over at step 1)
        /// The shortfall of a Sweep (a replayed step pays Rules.SweepPay of the scrap) on a campaign that is not dev.
        public static string SweepShareLine => Loc.T("pw.sweepshare");
        public static string MissionPayLine => Loc.T("pw.missionpay");
        public static string CrateLine(string item) => Loc.T("pw.crate", item);
        /// NC-4: the crate item is named on the LOST line itself.
        public static string DestroyedLost(int scrap, int resetTo, string crateItem = null) => $"<b>LOST:</b> {scrap} mission scrap" + (crateItem != null ? $" and the salvage crate's {crateItem}" : "") + $" · the climb starts over";
        /// NC-4: what stays is said whole: owned parts, upgrades and unlocks, the bank.
        public static string DestroyedKept(int bank) => Loc.T("pw.destroyedkept", bank);
        public static string DestroyedReached(int level, int wave) => $"YOU REACHED WAVE {wave}";

        // ---- the garage (ASSET-056 garage-shelf-v1, garage-powers-v1): the crew are the tabs (char.spooky-j fits parts, char.dz33 installs
        // powers, char.dao-mandela buys and sells parts, GDD-D184)
        public static string TabParts => Loc.T("pw.tabparts"); public static string TabPowers => Loc.T("pw.tabpowers"); public static string TabNextRaid => Loc.T("pw.tabnext");
        /// The garage's loadout keys on PARTS (r4).
        public static string GarageKeys => Loc.T("pw.keysparts");
        public static string GarageKeysPowers => Loc.T("pw.keyspowers");
        public static string GarageKeysTabs => Loc.T("pw.keystabs");
        /// The action button on an empty slot that is already empty (r4 pass 2: not "FITTED").
        public static string EmptySlot => Loc.T("pw.emptyslot");
        public static string ScrapChip(int n) => Loc.T("pw.scrapchip", n);
        public static string Fit => Loc.T("pw.fit"); public static string Fitted => Loc.T("pw.fitted"); public static string Owned => Loc.T("pw.owned");
        /// GDD-D184 (5): a part not owned is bought at Dao's, so Spooky J's button says LOCKED.
        public static string Locked => Loc.T("pw.locked");
        /// GDD-D184 (5): PARTS with nothing owned to swap in: the key that opens Dao's shop.
        public static string DaoSellsMore => Loc.T("pw.daosellsmore");
        /// GDD-D184 (5): the list's line when nothing but the fitted part is owned for the slot.
        public static string DaoSellsLine => Loc.T("pw.daosellsline");
        public static string NeedMore(int n) => Loc.T("pw.needmore", n);
        /// A store row short of scrap: how much more, then the price (deep playtest 2026-11-23: rows showed no price).
        public static string NeedMoreFor(int n, int price) => Loc.T("pw.needmoreprice", n, price);

        // ---- Dao's shop (GDD-D184): inventory left, store right
        /// Mid-op the shop is shut (GDD-D184 (2): Dao trades under the refit rule).
        public static string DaoBetweenOps => Loc.T("pw.daobetweenops");
        public static string InventoryHead => Loc.T("pw.inventory");
        public static string StoreHead => Loc.T("pw.store");
        public static string NothingToSell => Loc.T("pw.nothingtosell");
        public static string StarterWord => Loc.T("pw.starter");
        public static string BuyFor(int price) => Loc.T("pw.buy", price);
        public static string SellFor(int price) => Loc.T("pw.sell", price);
        /// The second press of a sale (two presses, GDD-D184 (3)).
        public static string ConfirmSell(int price) => Loc.T("pw.confirmsell", price);
        public static string Sold(string name, int price) => Loc.T("pw.sold", name, price);
        /// A part on a row: its name, with Mk on an upgraded weapon and WORN n% on a worn part.
        public static string InventoryName(string name, int mk, int wornPct) => name + (mk > 1 ? " " + MkTag(mk) : "") + (wornPct > 0 ? " · " + WornTag(wornPct) : "");
        /// NC-7: where a locked Supply comes from.
        public static string SupplyLocked => Loc.T("pw.supplylocked");
        public static string TraceSub(int cost) => Loc.T("pw.tracesub", cost);
        public static string PowerSub(int mk, int cost) => $"Mk {Roman(mk)} · {cost}";
        /// The holo's hint (kr0 2026-11-23, 3fcfcd51: the slots are on the left, so: pick a slot, then a power): the slot count from the open slots (NC-7).
        public static string PowersHoloHint(int openSlots) => Loc.T(openSlots >= 3 ? "pw.holo3" : "pw.holo2");
        /// NC-11: the NEXT RAID card opens with the level.
        public static string NextRaidLevel(int level) => "NEXT RAID";   // GDD-D191: no alert number; the level argument stays for callers
        public static string Roman(int n) => n <= 1 ? "I" : n == 2 ? "II" : "III";

        // ---- the garage finish (BOARD.md "Garage finish: plan", kr0 2026-11-20): the frame tease, the card words, the success line
        public static string FrameHead => Loc.T("pw.frame"); public static string YourFrame => Loc.T("pw.yourframe"); public static string ComingSoon => Loc.T("pw.comingsoon");   // kr0 2026-11-20: match ASSET-082 r2 P2
        public const string BreakerCaps = "BREAKER", LongshotCaps = "LONGSHOT";
        public static string CollectionCaps => Loc.T("pw.collection");
        /// QA B1/B2: with no op picked, DROP IN opens the city map (or the rest stop), and Dao's card says so instead of a climb contract.
        public static string CityMapCaps => Loc.T("pw.citymap"); public static string RestStopCaps => Loc.T("pw.reststop");
        public static string PickAnOp => Loc.T("pw.pickanop"); public static string PickAnOpLine => Loc.T("pw.pickanopline"); public static string RestStopNext => Loc.T("pw.reststopnext");
        /// A card's rarity mark (the GDD sells the parts in three rarities).
        public static string RarityWord(Rarity r) => Loc.T(r == Rarity.Epic ? "pw.epic" : r == Rarity.Rare ? "pw.rare" : "pw.common");
        /// An owned weapon's level on its card.
        public static string MkTag(int mk) => $"Mk {Roman(mk)}";
        /// A worn part's chip: WORN 40%.
        public static string WornTag(int pct) => Loc.T("pw.worn", pct);
        /// The success line under the one button.
        public static string Bought(string name) => Loc.T("pw.bought", name);
        public static string FittedLine(string name) => Loc.T("pw.fittedline", name);
        public static string Emptied(string slot) => Loc.T("pw.emptied", slot);
        public static string Upgraded(int mk) => Loc.T("pw.upgraded", MkTag(mk));
        /// Repair names the part it fixed, or counts them (the line is one short row under the button).
        public static string Repaired(System.Collections.Generic.IList<string> names) =>
            names == null || names.Count == 0 ? Loc.T("pw.repaired") : names.Count == 1 ? Loc.T("pw.repaired1", names[0]) : Loc.T("pw.repairedn", names.Count);

        // ---- the HUD (ASSET-057 hud-v1): the beat under the JUGGERNAUT bar
        public const string UplinkCharged = UplinkCaps + " CHARGED";   // const: HlHud builds const strings from it (C2 converts them with the HUD)
        public static string UplinkCharging(int pct) => Loc.T("pw.uplinkcharging", pct);

        // ---- the Netsight map (ASSET-059 r2-a netsight-v1)
        public static string LegendCap => Loc.T("pw.legend");
        public static string NeedBandwidth => Loc.T("pw.needbw");
        /// The controls card bottom left: the cast keys follow the open slots.
        public static string MapControls(int slots) => Loc.T("pw.mapcontrols", CastKeyCaps(slots));
        /// "[1] [2]" or "[1] [2] [3]": each key in its own brackets, so the row never reads as "12" (release pass 2026-11-18).
        public static string CastKeyCaps(int slots) => Clamp(slots) >= 3 ? "[1] [2] [3]" : "[1] [2]";
        /// A power card's words: the name, the cost in cyan.
        public static string MapCardWords(string name, float cost) => $"{name} <color=#1a8fa0>{UnityEngine.Mathf.RoundToInt(cost)}</color>";
        /// "7 INSIDE": what the power would catch at the cursor (NetsightView.CatchCount).
        public static string Inside(int n) => Loc.T("pw.inside", n);
        /// The pilot marker's word: YOU in solo (never P1), P1 / P2 with (YOU) on mine in co-op.
        public static string MapPilot(int slot, bool mine, bool coop) => !coop ? Loc.T("pw.you") : mine ? Loc.T("pw.youmine", slot + 1) : $"P{slot + 1}";
    }
}
