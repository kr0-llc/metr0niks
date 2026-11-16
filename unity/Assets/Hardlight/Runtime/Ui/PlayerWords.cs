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
        public const string Juggernaut = "JUGGERNAUT";

        public const string Powers = "Netsight powers", PowersCaps = "NETSIGHT POWERS";
        public const string TraceCaps = "TRACE (R)";
        public const string Ping = "Ping (middle mouse)";   // the pause CONTROLS row and the map legend (S3 review S1)
        public const string SaveCode = "save code", SaveCodeCaps = "SAVE CODE";

        /// The slots a pilot can cast from: 2, or 3 once the third slot is open and holds a power. One rule for every screen (S3 review M2): an
        /// open but empty third slot casts nothing, so its key is not shown. From the save (garage, pause) ...
        public static int CastSlots(CampaignSave s) => s != null && s.HandOpen >= 3 && ThirdHolds(s.Hand) ? 3 : 2;
        /// ... or from the raid's loadout (a locked slot is always empty, CampaignSave.Validate).
        public static int CastSlots(Loadout l) => l != null && ThirdHolds(l.Hand) ? 3 : 2;
        static bool ThirdHolds(byte[] h) => h != null && h.Length >= 3 && h[2] != 0;
        static int Clamp(int n) => n >= 3 ? 3 : 2;

        /// "1 and 2" or "1 to 3", for a sentence: "1 and 2 cast at the map cursor".
        public static string CastKeys(int slots) => Clamp(slots) >= 3 ? "1 to 3" : "1 and 2";
        public static string CastKeys(Loadout l) => CastKeys(CastSlots(l));
        /// "1 2" or "1 2 3", for a hint strip of key names.
        public static string CastKeyRow(int slots) => Clamp(slots) >= 3 ? "1 2 3" : "1 2";
        /// "1-2" or "1-3", for one key cap (pause CONTROLS).
        public static string CastCap(int slots) => Clamp(slots) >= 3 ? "1-3" : "1-2";

        /// The garage's Netsight powers fold: one line, the keys from the open slots.
        public static string PowersHint(int slots) => $"<b>{PowersCaps}</b>: pick a slot, then a power. {CastKeys(slots)} cast at the map cursor.";
        /// The map's hint strip (kr0 2026-11-03: shorter; Tab is the only close).
        public static string MapHint(int slots) => $"<b>TAB</b> CLOSE  ·  <b>{CastKeyRow(slots)}</b> CAST  ·  <b>WHEEL</b> ZOOM";
        /// The in-map nudge.
        public static string CastNudge(int slots) => $"{CastKeys(slots)} cast a power at the map cursor";

        // ==== UI S4 (kr0's 11-16 canon): every new player string sits here so a wording fix is one edit.

        // ---- the report: the receipt (ASSET-061 a-receipt) and the destroyed card (ASSET-061 c)
        public const string Extracted = "EXTRACTED", ClimbComplete = "CLIMB COMPLETE", MechDestroyed = "MECH DESTROYED";
        /// The receipt's sub line: the garage under the viaduct (LORE-D7: never "Chop Shop"; place.garage).
        public const string ReceiptFrom = "KREW GARAGE · UNDER THE VIADUCT";
        public const string Banked = "BANKED", Paid = "PAID", Failed = "FAILED", Lost = "LOST", Kept = "KEPT";
        public const string BackToGarage = "BACK TO THE GARAGE", NewClimb = "NEW CLIMB";
        public static string KillsLine(int n) => $"Kills ×{n}";
        public static string SpansLine(int n) => $"Spans dropped ×{n}";
        public static string ContractLine(string name) => $"Contract: {name}";
        public static string RevivesLine(int n) => n == 1 ? "Revive" : $"Revives ×{n}";
        public const string FloorLine = "Left on the floor";
        public static string CrateLine(string item) => $"Salvage crate: {item}";
        /// NC-4: the crate item is named on the LOST line itself.
        public static string DestroyedLost(int scrap, int resetTo, string crateItem = null) => $"<b>LOST:</b> {scrap} raid scrap" + (crateItem != null ? $" and the salvage crate's {crateItem}" : "") + $" · the climb goes back to level {resetTo}";
        /// NC-4: what stays is said whole: owned parts, upgrades and unlocks, the bank.
        public static string DestroyedKept(int bank) => $"<b>KEPT:</b> every part you owned, every upgrade and unlock, {bank} banked scrap";
        public static string DestroyedReached(int level, int wave) => $"YOU REACHED LEVEL {level} · WAVE {wave}";
    }
}
