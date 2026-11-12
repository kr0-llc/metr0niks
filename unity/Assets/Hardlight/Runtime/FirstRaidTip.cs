using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The first-raid tip card (QA fix round 1): shown on drop-in until the player's first extract, then never again.
    // The flag lives in the settings (PlayerPrefs, like hl.camera), not in the campaign save, so a new campaign does not bring the card back.
    // TipSequence (below) is the staged version: six first-raid cards one at a time, plus once-per-device moment tips (GDD-D90
    // "Teaching"). It is a plain model; the HUD feeds it sim events and draws `Current` (Ui/TipCard.cs).
    public static class FirstRaidTip
    {
        public const string Key = "hl.firstExtractDone";
        public static bool Done => PlayerPrefs.GetInt(Key, 0) == 1;
        public static void MarkDone() { PlayerPrefs.SetInt(Key, 1); PlayerPrefs.Save(); }
        public static void Reset() { PlayerPrefs.DeleteKey(Key); ResetRaids(); }

        /// The six first-raid cards show in the first CardRaids raids started on this device, or until the first extract. hl.tips.raids counts the raids started.
        public const string RaidsKey = "hl.tips.raids"; public const int CardRaids = 3;
        public static int Raids => PlayerPrefs.GetInt(RaidsKey, 0);
        /// Counts a raid as started; returns true while the cards still show for it (raid 1 to CardRaids, first extract not done).
        public static bool RaidStarted() { int n = Raids + 1; PlayerPrefs.SetInt(RaidsKey, n); PlayerPrefs.Save(); return !Done && n <= CardRaids; }
        public static void ResetRaids() { PlayerPrefs.DeleteKey(RaidsKey); }
    }

    // Every tip string that depends on workstream D (the extraction zone, GDD-D101) lives here, so switching is one line.
    public static class TipText
    {
        /// Workstream D (the extraction zone, GDD-D101) has landed: every D-dependent text below follows this.
        public const bool ExtractionZone = true;

        public const string ExtractCardOld = "ENTER extracts";
        public const string ExtractCardZone = "GET TO THE EXTRACTION POINT";
        public const string ZoneHoldCard = "HOLD E · START THE BOSS";
        public const string ZoneChargeTip = "Stay in the ring to charge it";
        public const string BriefingOld = "Clear five waves, then extract.";
        public const string BriefingZone = "Clear four waves, start the boss at the far point, hold the zone to extract.";

        public static string ExtractCard => ExtractionZone ? ExtractCardZone : ExtractCardOld;
        /// The extract card at the point: what E does there.
        public static string ExtractCardAt(bool atPoint) => ExtractionZone && atPoint ? ZoneHoldCard : ExtractCard;
        public static string BriefingLine => ExtractionZone ? BriefingZone : BriefingOld;
    }

    public enum TipId { Move, Fire, Heavy, Netsight, Pod, Extract, Overheat, Elite, Crate, Boss, ZoneCharge, Overtime }

    // Six first-raid cards, one at a time, each gone when done or after CardSeconds; none once the first extract is done. Then moment
    // tips, each shown once per device the first time its event fires, never while a card is up, never two at once. With tips off
    // nothing shows and nothing is marked seen. No engine types: the HUD owns the clock, the persistence and the drawing (under the
    // crosshair, never over an enemy).
    public sealed class TipSequence
    {
        public const float CardSeconds = 8f, MomentSeconds = 6f, MoveMetres = 10f;
        public const int ExtractWave = 5;

        public static bool IsCard(TipId id) => id <= TipId.Extract;
        public static string IdName(TipId id) => id.ToString().ToLowerInvariant();

        readonly int me; readonly bool canDash, hasHeavy; readonly string moveText, fireText, heavyText;
        readonly HashSet<string> seen; readonly System.Action<string> markSeen;
        readonly HashSet<TipId> triggered = new HashSet<TipId>(), done = new HashSet<TipId>();
        readonly Queue<TipId> cards = new Queue<TipId>(), moments = new Queue<TipId>();
        float moved, left; int drones; bool dashed, confirmed, atPoint;
        TipId? current;

        public bool Enabled = true, FirstRaidDone, Hidden;
        public TipId? CurrentId => Hidden || !Enabled ? null : current;
        public string Current => CurrentId.HasValue ? TextOf(current.Value) : null;
        /// True while the Elite moment tip can still happen: the HUD looks for an Elite in view only then.
        public bool NeedsElite => Enabled && !Hidden && !triggered.Contains(TipId.Elite) && !seen.Contains(IdName(TipId.Elite));
        public bool CurrentIsCard => CurrentId.HasValue && IsCard(current.Value);

        /// seen: the persisted moment-tip ids (TipSettings); markSeen is called by ConfirmShown, once the HUD has drawn a moment tip.
        public TipSequence(Loadout loadout, int localMech = 0, bool enabled = true, bool firstRaidDone = false, ICollection<string> seen = null, System.Action<string> markSeen = null)
        {
            me = localMech; Enabled = enabled; FirstRaidDone = firstRaidDone;
            this.seen = seen != null ? new HashSet<string>(seen) : new HashSet<string>(); this.markSeen = markSeen;
            var legs = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.Legs]);
            var gun = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.ArmR]);
            var heavy = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.ArmL]);
            canDash = ControlsLine.Dashes(legs); hasHeavy = loadout == null || heavy != null;
            moveText = "WASD: walk, mouse: aim" + (canDash ? "  ·  SHIFT: dash" : "");
            fireText = "LMB: fire" + (gun != null ? " (" + gun.Name + ")" : "");
            heavyText = heavy == null ? "" : heavy.Heavy == HeavyKind.Plasma ? "RMB: hold to cut (" + heavy.Name + ")" : "RMB: hold, let go on the ring (" + heavy.Name + ")";
            Trigger(TipId.Move);        // the first card shows at drop-in
        }

        public string TextOf(TipId id)
        {
            switch (id)
            {
                case TipId.Move: return moveText;
                case TipId.Fire: return fireText;
                case TipId.Heavy: return heavyText;
                case TipId.Netsight: return "TAB: Netsight  ·  1 to 3 cast your hand";
                case TipId.Pod: return "A pod: get it before they do";
                case TipId.Extract: return TipText.ExtractCardAt(atPoint);
                case TipId.Overheat: return "Heat 100: locked 3 s. Ease off the trigger";
                case TipId.Elite: return "Gold trim: an Elite. It may carry a crate";
                case TipId.Crate: return "The Elite dropped a crate: walk into it";
                case TipId.Boss: return "A boss. Aim for the glowing weak points";
                case TipId.ZoneCharge: return TipText.ZoneChargeTip;
                case TipId.Overtime: return "Overtime: one more wave for more scrap. ENTER extracts instead";
            }
            return "";
        }

        // ---- feeds: the HUD calls these

        /// Metres walked this frame (the Move card is done at MoveMetres and, when the legs dash, one dash).
        public void Moved(float metres) { moved += metres; CheckDone(); }
        public void NetsightOpened() => Finish(TipId.Netsight);
        /// Moment tips the sim has no event for: an Elite in view; the zone charge (D).
        public void EliteSeen() => Trigger(TipId.Elite);
        public void ZoneChargeStarted() => Trigger(TipId.ZoneCharge);     // the HUD calls this from ChargeStart
        /// The local mech stands in the extraction zone before the boss: the extract card then says what E does.
        public void AtPoint(bool at) => atPoint = at;

        public void Feed(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.Dash: if (e.A == me) { dashed = true; CheckDone(); } break;
                case HlEv.Shot: if (e.A == me) Finish(TipId.Fire); break;
                case HlEv.DroneTell: Trigger(TipId.Fire); break;
                case HlEv.EnemySpawn:
                    if (e.B == (int)EnemyKind.Drone && ++drones == 2 && hasHeavy) Trigger(TipId.Heavy);
                    if (e.B == (int)EnemyKind.Boss) Trigger(TipId.Boss);
                    break;
                case HlEv.Heavy: case HlEv.RingStart: if (e.A == me) Finish(TipId.Heavy); break;
                case HlEv.WaveCleared: if (e.A == 1) Trigger(TipId.Netsight); if (!TipText.ExtractionZone && e.A >= ExtractWave) Trigger(TipId.Extract); break;
                case HlEv.ExtractOpen: if (TipText.ExtractionZone) Trigger(TipId.Extract); break;      // the point lights at the wave-4 clear
                case HlEv.Activated: Finish(TipId.Extract); break;                                       // E held: the card has done its job
                case HlEv.PodMarker: Trigger(TipId.Pod); break;
                case HlEv.PodTaken: Finish(TipId.Pod); break;
                case HlEv.ChooseStart: Finish(TipId.Extract); Trigger(TipId.Overtime); break;
                case HlEv.ChooseEnd: case HlEv.Extracted: Finish(TipId.Extract); break;
                case HlEv.Overheat: if (e.A == me) Trigger(TipId.Overheat); break;
                case HlEv.CrateDropped: Trigger(TipId.Crate); break;
            }
        }

        public void Tick(float dt)
        {
            if (current.HasValue && Enabled && !Hidden) { left -= dt; if (left <= 0) End(); }
            if (!current.HasValue) Next();
        }

        /// The HUD calls this once it has drawn the current tip: a moment tip is marked seen only now, never while it sat behind the map.
        public void ConfirmShown()
        {
            if (!current.HasValue || confirmed || IsCard(current.Value) || Hidden || !Enabled) return;
            confirmed = true; var id = IdName(current.Value); seen.Add(id); markSeen?.Invoke(id);
        }

        /// "Reset tips" in the pause: the moment tips seen so far can show again, in the raid that is running too.
        public void ResetSeen() => seen.Clear();

        /// H hides the tips for the rest of the raid (a tip now up goes, nothing queued comes).
        public void Hide() { Hidden = true; current = null; cards.Clear(); moments.Clear(); }

        // ---- internals

        void Trigger(TipId id)
        {
            if (!Enabled || Hidden || !triggered.Add(id)) return;
            if (IsCard(id)) { if (FirstRaidDone || done.Contains(id)) return; cards.Enqueue(id); }
            else { if (seen.Contains(IdName(id))) return; moments.Enqueue(id); }
            if (!current.HasValue) Next();
        }

        // A card whose action the player already did is skipped: never shown, never chimed.
        void Finish(TipId id) { if (!IsCard(id) || !done.Add(id)) return; if (current == id) End(); }
        void CheckDone() { if (moved >= MoveMetres && (!canDash || dashed)) Finish(TipId.Move); }
        void End() { current = null; Next(); }

        void Next()
        {
            if (current.HasValue || Hidden) return;
            while (cards.Count > 0)
            {
                var c = cards.Dequeue(); if (done.Contains(c)) continue;
                current = c; left = CardSeconds; confirmed = false; return;
            }
            // a moment tip waits behind every first-raid card
            if (moments.Count > 0)
            {
                var id = moments.Dequeue(); if (!Enabled) return;
                current = id; left = MomentSeconds; confirmed = false;
            }
        }
    }
}
