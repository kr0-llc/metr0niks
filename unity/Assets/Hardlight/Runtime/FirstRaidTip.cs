using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The first-raid tip card (QA fix round 1): shown on drop-in until the player's first extract, then never again.
    // The flag lives in the settings (PlayerPrefs, like hl.camera), not in the campaign save, so a new campaign does not bring the card back.
    // The static members below are what HlHud still reads. TipSequence (below) is the staged version: six first-raid cards one at a time,
    // plus once-per-device moment tips (GDD-D90 "Teaching"). It is a plain model; the HUD feeds it sim events and draws `Current`.
    public static class FirstRaidTip
    {
        public const string Key = "hl.firstExtractDone";
        public const float ShowSeconds = 12f;                       // the card fades after this long into a raid, or at the first kill (H toggles it)
        public static bool Done => PlayerPrefs.GetInt(Key, 0) == 1;
        public static void MarkDone() { PlayerPrefs.SetInt(Key, 1); PlayerPrefs.Save(); }
        public static void Reset() { PlayerPrefs.DeleteKey(Key); }
        public static bool ShouldShow(bool dismissed, float raidClock, bool killed = false) => !Done && !dismissed && !killed && raidClock < ShowSeconds;

        public const string Text = "FIRST RAID" + Nl + "WASD walk  ·  mouse aim  ·  LMB minigun" + Nl + "RMB hold, let go on the ring: heavy" + Nl + "SHIFT dash  ·  SPACE jets  ·  TAB Netsight" + Nl + "Clear 5 waves, then ENTER extracts." + Nl + "H hides this";
        const string Nl = "\n";
    }

    // Every tip string that depends on workstream D (the extraction zone, GDD-D101) lives here, so switching is one line.
    public static class TipText
    {
        /// TODO(D): set true when workstream D (extraction zone) lands on main; every D-dependent text below follows.
        public const bool ExtractionZone = false;

        public const string ExtractCardOld = "ENTER extracts";
        public const string ExtractCardZone = "GET TO THE EXTRACTION POINT";
        public const string ZoneHoldCard = "HOLD E · START THE BOSS";
        public const string ZoneChargeTip = "Stand in the ring to charge it";
        public const string BriefingOld = "Clear five waves, then extract.";
        public const string BriefingZone = "Clear four waves, start the boss at the far point, hold the zone to extract.";

        public static string ExtractCard => ExtractionZone ? ExtractCardZone : ExtractCardOld;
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

        readonly int me; readonly bool canDash, hasHeavy; readonly string fireText, heavyText;
        readonly HashSet<string> seen; readonly System.Action<string> markSeen;
        readonly HashSet<TipId> triggered = new HashSet<TipId>();
        readonly Queue<TipId> cards = new Queue<TipId>(), moments = new Queue<TipId>();
        float moved, left; int drones; bool dashed;
        TipId? current;

        public bool Enabled = true, FirstRaidDone, Hidden;
        public TipId? CurrentId => Hidden || !Enabled ? null : current;
        public string Current => CurrentId.HasValue ? TextOf(current.Value) : null;
        public bool CurrentIsCard => CurrentId.HasValue && IsCard(current.Value);

        /// seen: the persisted moment-tip ids (TipSettings); markSeen is called when a moment tip appears.
        public TipSequence(Loadout loadout, int localMech = 0, bool enabled = true, bool firstRaidDone = false, ICollection<string> seen = null, System.Action<string> markSeen = null)
        {
            me = localMech; Enabled = enabled; FirstRaidDone = firstRaidDone;
            this.seen = seen != null ? new HashSet<string>(seen) : new HashSet<string>(); this.markSeen = markSeen;
            var legs = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.Legs]);
            var gun = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.ArmR]);
            var heavy = loadout == null ? null : Parts.Get(loadout.Fitted[(int)Slot.ArmL]);
            canDash = ControlsLine.Dashes(legs); hasHeavy = loadout == null || heavy != null;
            fireText = "LMB: fire" + (gun != null ? " (" + gun.Name + ")" : "");
            heavyText = heavy == null ? "" : heavy.Heavy == HeavyKind.Plasma ? "RMB: hold to cut (" + heavy.Name + ")" : "RMB: hold, let go on the ring (" + heavy.Name + ")";
            Trigger(TipId.Move);        // the first card shows at drop-in
        }

        public string TextOf(TipId id)
        {
            switch (id)
            {
                case TipId.Move: return "WASD: walk, mouse: aim" + (canDash ? "  ·  SHIFT: dash" : "");
                case TipId.Fire: return fireText;
                case TipId.Heavy: return heavyText;
                case TipId.Netsight: return "TAB: Netsight  ·  1 casts Blackout";
                case TipId.Pod: return "A pod: get it before they do";
                case TipId.Extract: return TipText.ExtractCard;
                case TipId.Overheat: return "Heat 100: locked 3 s. Ease off the trigger";
                case TipId.Elite: return "Gold trim: an Elite. It carries the crate";
                case TipId.Crate: return "The Elite dropped a crate: walk into it";
                case TipId.Boss: return "A boss. Aim for the glowing weak points";
                case TipId.ZoneCharge: return TipText.ZoneChargeTip;
                case TipId.Overtime: return "Overtime: one more wave for more scrap. ENTER extracts instead";
            }
            return "";
        }

        // ---- feeds: the HUD calls these

        /// Metres walked this frame (the Move card is done at MoveMetres and, when the legs dash, one dash).
        public void Moved(float metres) { moved += metres; if (current == TipId.Move) CheckDone(); }
        public void NetsightOpened() { if (current == TipId.Netsight) End(); }
        /// Moment tips the sim has no event for: an Elite in view; the zone charge (D).
        public void EliteSeen() => Trigger(TipId.Elite);
        public void ZoneChargeStarted() => Trigger(TipId.ZoneCharge);     // TODO(D): the HUD calls this from ChargeStart when D lands

        public void Feed(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.Dash: if (e.A == me) { dashed = true; if (current == TipId.Move) CheckDone(); } break;
                case HlEv.Shot: if (e.A == me && current == TipId.Fire) End(); break;
                case HlEv.DroneTell: Trigger(TipId.Fire); break;
                case HlEv.EnemySpawn:
                    if (e.B == (int)EnemyKind.Drone && ++drones == 2 && hasHeavy) Trigger(TipId.Heavy);
                    if (e.B == (int)EnemyKind.Boss) Trigger(TipId.Boss);
                    break;
                case HlEv.Heavy: case HlEv.RingStart: if (e.A == me && current == TipId.Heavy) End(); break;
                case HlEv.WaveCleared: if (e.A == 1) Trigger(TipId.Netsight); if (e.A >= ExtractWave) Trigger(TipId.Extract); break;
                case HlEv.PodMarker: Trigger(TipId.Pod); break;
                case HlEv.PodTaken: if (current == TipId.Pod) End(); break;
                case HlEv.ChooseStart: if (current == TipId.Extract) End(); Trigger(TipId.Overtime); break;
                case HlEv.ChooseEnd: case HlEv.Extracted: if (current == TipId.Extract) End(); break;
                case HlEv.Overheat: if (e.A == me) Trigger(TipId.Overheat); break;
                case HlEv.CrateDropped: Trigger(TipId.Crate); break;
            }
        }

        public void Tick(float dt)
        {
            if (current.HasValue && Enabled && !Hidden) { left -= dt; if (left <= 0) End(); }
            if (!current.HasValue) Next();
        }

        /// H hides the tips for the rest of the raid (a tip now up goes, nothing queued comes).
        public void Hide() { Hidden = true; current = null; cards.Clear(); moments.Clear(); }

        // ---- internals

        void Trigger(TipId id)
        {
            if (!Enabled || Hidden || !triggered.Add(id)) return;
            if (IsCard(id)) { if (FirstRaidDone) return; cards.Enqueue(id); }
            else { if (seen.Contains(IdName(id))) return; moments.Enqueue(id); }
            if (!current.HasValue) Next();
        }

        void CheckDone() { if (moved >= MoveMetres && (!canDash || dashed)) End(); }
        void End() { current = null; Next(); }

        void Next()
        {
            if (current.HasValue || Hidden) return;
            if (cards.Count > 0) { current = cards.Dequeue(); left = CardSeconds; if (current == TipId.Move) CheckDone(); return; }
            // a moment tip waits behind every first-raid card
            if (moments.Count > 0)
            {
                var id = moments.Dequeue(); if (!Enabled) return;
                current = id; left = MomentSeconds; seen.Add(IdName(id)); markSeen?.Invoke(IdName(id));
            }
        }
    }
}
