using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    /// <summary>GDD-D272 (HUD layout A): what a row of the OBJECTIVES box is. Current: the step to do now (shout type, its readout); Next: the
    /// step after it (dim); Done: a finished step (struck, grey); State: the State's own row (the Juggernaut or the Warden, a down partner) in red;
    /// Extract: the way out (pink, the run-out bar); Fold: "n DONE", the finished steps folded into one line.</summary>
    public enum RowKind : byte { Current, Next, Done, State, Extract, Fold }

    /// <summary>One row of the box.</summary>
    public struct ObjectiveRow
    {
        public RowKind Kind;
        public string Text;            // the game's own words, at most ObjectiveStrip.MaxChars, no key names
        public StripReadout Readout;   // segments, pips or a bar under the line (Kind None: no readout)
        public string Sub;             // an optional small line under it (Convoy's held reason), or null
        public string StampWord;       // the mini stamp the juicer lands on the row when it turns Done (SPLICED, HACKED...), or null
    }

    /// <summary>GDD-D272: the rows of the OBJECTIVES box, per mission kind and phase. Pure: it reads a Raid (and, for the Convoy, the stop's
    /// progress the view hears in events) and the tests call it directly. The words are ObjectiveStrip's and the mission strips' own; no new
    /// rule read beyond what the strip read before. kr0 report db45382b: First Light's JUMP and DASH beats are rows too.</summary>
    public static class ObjectiveRows
    {
        public const int MaxRows = 3;                    // visible step rows; the done ones past it fold into one "n DONE" row
        public const string Extract = "EXTRACT", Truck = "TRUCK", Revive = "REVIVE ", HoldPickup = "HOLD THE PICKUP", GetToPickup = "GET TO THE PICKUP",
            GetClear = "GET CLEAR";
        // the mini stamps (the juicer's ObjectivesBoxFeel shows StampWord on the row as it turns Done)
        public const string Spliced = "SPLICED", Hacked = "HACKED", Held = "HELD", Broken = "BROKEN", Cleared = "CLEARED", Secured = "SECURED", Delivered = "DELIVERED",
            Planted = "PLANTED", DoneWord = "DONE", Down = "DOWN", StopDisarm = "STOP THE DISARM";
        public const int TutCamsMax = 6;

        static readonly string[] folds = new string[16];
        /// <summary>"n DONE", cached (no string per frame).</summary>
        public static string FoldText(int n) { n = Mathf.Clamp(n, 0, folds.Length - 1); return folds[n] ??= n + " " + DoneWord; }
        static readonly string[] extracting = new string[10];
        /// <summary>GDD-D265's shared countdown, "EXTRACTING n" (1 to 9), cached (review M1: ExtractHud.ExtractingText builds a string per call).</summary>
        public static string ExtractingLine(Raid r)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(r.ExtractLingerLeft - 1e-3f), 1, extracting.Length - 1);
            return extracting[n] ??= ExtractHud.Extracting + n;
        }

        static StripReadout None => new StripReadout { Cams = -1 };

        static void Add(List<ObjectiveRow> into, RowKind kind, string text, StripReadout readout, string stamp = null, string sub = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (kind == RowKind.Done || kind == RowKind.Next || kind == RowKind.Fold) readout = None;   // review M4: a short row has no room for a readout
            into.Add(new ObjectiveRow { Kind = kind, Text = text, Readout = readout, StampWord = stamp, Sub = sub });
        }
        static void Add(List<ObjectiveRow> into, RowKind kind, string text, string stamp = null) => Add(into, kind, text, None, stamp);

        /// <summary>The rows for this raid and the local mech into `into` (cleared first). convoyProg: the Convoy stop's progress share the view
        /// heard (HlEv.StopProgress), -1 for none. names: the pilots' names (co-op) for the REVIVE row, or null. Returns how many done rows folded.</summary>
        public static int Build(Raid r, Mech local, List<ObjectiveRow> into, float convoyProg = -1f, string[] names = null)
        {
            into.Clear();
            if (r == null || r.Spec == null || r.State != RaidState.Playing) return 0;
            switch (r.Spec.Kind)
            {
                case RaidKind.Uplink: Uplink(r, into); break;
                case RaidKind.Liberation: if (r.FlOn) FirstLight(r, into); else Liberation(r, into); break;
                case RaidKind.Convoy: Convoy(r, into, convoyProg); break;
                case RaidKind.Strike: Strike(r, local, into); break;
            }
            ReviveRow(r, local, into, names);   // review M6: before the fold, so the 3-row cap counts it
            return Fold(into, r.Spec.Kind == RaidKind.Uplink && (r.Phase == ExtractPhase.Boss || r.Phase == ExtractPhase.Secure) && !r.Choosing);
        }

        // ---- per kind

        static void Uplink(Raid r, List<ObjectiveRow> into)
        {
            if (r.Choosing) { Add(into, RowKind.Extract, Extract, ObjectiveStrip.Readout(r)); return; }
            bool relays = r.RelaysPlaced > 0;
            var ro = ObjectiveStrip.Readout(r);
            switch (r.Phase)
            {
                case ExtractPhase.Approach:
                    if (r.RelaysShown) { Add(into, RowKind.Current, ObjectiveStrip.Splice, ro, Spliced); Add(into, RowKind.Next, ObjectiveStrip.Hack); }
                    else
                    {
                        if (relays) Add(into, RowKind.Done, ObjectiveStrip.Splice, Spliced);
                        Add(into, RowKind.Current, ObjectiveStrip.Hack, None, Hacked);
                        Add(into, RowKind.Next, r.QuietEnd ? ExtractHud.DropBossFor(r) : ObjectiveStrip.HoldZone);   // review M1: GDD-D265 has no zone
                    }
                    break;
                case ExtractPhase.Charge:
                    if (relays) Add(into, RowKind.Done, ObjectiveStrip.Splice, Spliced);
                    Add(into, RowKind.Done, ObjectiveStrip.Hack, Hacked);
                    Add(into, RowKind.Current, r.InsideCount() == 0 ? ObjectiveStrip.GetIn : ObjectiveStrip.HoldZone, ro, Held);
                    break;
                case ExtractPhase.Boss:
                    if (relays) Add(into, RowKind.Done, ObjectiveStrip.Splice, Spliced);
                    Add(into, RowKind.Done, ObjectiveStrip.Hack, Hacked);
                    Add(into, RowKind.State, ExtractHud.DropBossFor(r));   // KILL THE JUGGERNAUT / KILL THE WARDEN
                    if (r.QuietEnd) break;   // review M1: GDD-D265, no zone to stand in
                    Add(into, RowKind.Current, r.InsideCount() == 0 && !r.ChargedHold ? ObjectiveStrip.GetIn : ObjectiveStrip.HoldZone, ro, Held);   // the zone bar moved out of the boss bar
                    break;
                case ExtractPhase.Secure:   // GDD-D265 (review M1): the boss is down; the done rows fold, then EXTRACT over the pink hold bar, EXTRACTING n through the shared countdown
                    if (relays) Add(into, RowKind.Done, ObjectiveStrip.Splice, Spliced);
                    Add(into, RowKind.Done, ObjectiveStrip.Hack, Hacked);
                    Add(into, RowKind.Done, ExtractHud.DropBossFor(r), Down);
                    Add(into, RowKind.Extract, r.ExtractLingerAt >= 0 ? ExtractingLine(r) : Extract, ro);
                    break;
                default:
                    if (r.RelaysShown) { Add(into, RowKind.Current, ObjectiveStrip.Splice, ro, Spliced); Add(into, RowKind.Next, ObjectiveStrip.Hack); }
                    else Add(into, RowKind.Current, r.Wave <= 0 ? ObjectiveStrip.GetReady : ObjectiveStrip.ClearWave, None, Cleared);   // the old counted waves
                    break;
            }
        }

        /// <summary>A Liberation's hold line without the camera count (GDD-D272: the cameras have their own row).</summary>
        public static string LibHoldLine(Raid r)
        {
            if (!r.LibStarted) return ObjectiveStrip.GetIn;
            if (r.LibHeld) return ObjectiveStrip.StateIn;
            if (ObjectiveStrip.LibCapped(r)) return ObjectiveStrip.ClearWave;
            if (r.LibInside == 0 && r.Breather <= 0f) return ObjectiveStrip.GetIn;
            return ObjectiveStrip.HoldBlock;
        }

        static void Liberation(Raid r, List<ObjectiveRow> into)
        {
            if (r.TutActive) { Training(r, into); return; }
            if (r.Liberated) { Add(into, RowKind.Extract, Extract, r.Choosing ? ObjectiveStrip.Readout(r) : None); return; }
            var ro = ObjectiveStrip.Readout(r); int cams = ro.Cams; ro.Cams = -1;   // the cameras get their own row
            if (r.LibCamsWait) Add(into, RowKind.Done, ObjectiveStrip.HoldBlock, Secured);
            else Add(into, RowKind.Current, LibHoldLine(r), ro, Secured);
            if (cams > 0)
            {
                int total = Mathf.Max(3, cams);
                Add(into, RowKind.Current, ObjectiveStrip.BreakCams, new StripReadout { Kind = ReadoutKind.Pips, Count = total, Lit = total - cams, Cams = -1 }, Broken);
            }
        }

        static void Training(Raid r, List<ObjectiveRow> into)
        {
            switch (r.TutStage)
            {
                case TutStep.Move: Add(into, RowKind.Current, ObjectiveStrip.TutMove); break;
                case TutStep.JetDash:   // kr0 report db45382b: the two verbs as rows, each struck once done; the key stays on the key pill
                    Add(into, r.TutJetDone ? RowKind.Done : RowKind.Current, ObjectiveStrip.TutJet, DoneWord);
                    Add(into, r.TutDashDone ? RowKind.Done : RowKind.Current, ObjectiveStrip.TutDash, DoneWord);
                    if (r.TutWantsAirDash) Add(into, r.TutAirDashDone ? RowKind.Done : RowKind.Current, ObjectiveStrip.TutAirDash, DoneWord);   // GDD-D279: a dash while airborne
                    break;
                case TutStep.Shoot: Add(into, RowKind.Current, ObjectiveStrip.TutShoot, ObjectiveStrip.Readout(r), DoneWord); break;
                case TutStep.Heavy: Add(into, RowKind.Current, ObjectiveStrip.TutLine(r) ?? ObjectiveStrip.TutHeavy, DoneWord); break;
                case TutStep.Box: Add(into, RowKind.Current, ObjectiveStrip.TutBox, ObjectiveStrip.Readout(r), Spliced); break;
            }
        }

        static void FirstLight(Raid r, List<ObjectiveRow> into)
        {
            if (r.TutActive) { Training(r, into); return; }
            if (r.Liberated) { Add(into, RowKind.Extract, Extract, r.Choosing ? ObjectiveStrip.Readout(r) : None); return; }
            switch (r.FlPhase)
            {
                case FlPhase.Scout:
                    Add(into, RowKind.Current, ObjectiveStrip.FirstLightText(r)); Add(into, RowKind.Next, ObjectiveStrip.DestroyCameras); break;
                case FlPhase.Hunt:
                    Add(into, RowKind.Current, ObjectiveStrip.DestroyCameras, ObjectiveStrip.Readout(r), Broken); Add(into, RowKind.Next, ObjectiveStrip.SecureArea); break;
                case FlPhase.Waves:
                    Add(into, RowKind.Done, ObjectiveStrip.DestroyCameras, Broken);
                    Add(into, RowKind.Current, ObjectiveStrip.FirstLightText(r) ?? ObjectiveStrip.SecureArea, ObjectiveStrip.Readout(r), Secured);   // QA F10: three segments
                    break;
                default:
                    Add(into, RowKind.Current, ObjectiveStrip.Line(r)); break;
            }
        }

        static object stopsFor; static string[] stopNames;
        static string StopName(Raid r, int i)
        {
            var stops = r.Level.Mission.Stops;
            if (!ReferenceEquals(stopsFor, stops)) { stopsFor = stops; stopNames = new string[stops.Length]; }
            if (i < 0 || i >= stops.Length) return null;
            return stopNames[i] ??= (stops[i].Name ?? "STOP").ToUpperInvariant();
        }

        static void Convoy(Raid r, List<ObjectiveRow> into, float prog)
        {
            if (r.Truck == null || r.Level == null || r.Level.Mission == null || r.Level.Mission.Stops == null) return;
            var stops = r.Level.Mission.Stops;
            float p = r.Delivered ? 1f : r.CurStop >= 0 && stops[r.CurStop].Kind == StopKind.Dock ? r.DockFill : Mathf.Max(0f, prog);
            var bar = new StripReadout { Kind = r.CurStop >= 0 || r.Delivered ? ReadoutKind.Bar : ReadoutKind.None, Part = Mathf.Clamp01(p), Cams = -1, Paused = r.StopWhy == 3 && !r.Truck.Rolling };
            string title = r.CurStop >= 0 && !r.Delivered && !r.LastLoadOn ? StopName(r, r.CurStop) : MissionHudText.Title(r);   // review M3: the cached stop name, not a new string a frame
            Add(into, r.Delivered ? RowKind.Extract : RowKind.Current, title, bar, Delivered, r.Delivered ? null : MissionHudText.Chip(r));
            if (r.Delivered) return;
            float share = r.Truck.MaxArmor > 0f ? Mathf.Clamp01(r.Truck.Armor / r.Truck.MaxArmor) : 0f;
            Add(into, share < MissionHudText.LowArmour ? RowKind.State : RowKind.Current, Truck, new StripReadout { Kind = ReadoutKind.Bar, Part = share, Cams = -1 });
            int next = r.CurStop >= 0 ? r.CurStop + 1 : r.NextStop + 1;
            while (next < stops.Length && r.StopSkipped(next)) next++;
            if (r.CurStop < 0 && r.NextStop >= 0 && r.NextStop < stops.Length && !r.Truck.Rolling) next = r.NextStop;
            if (next >= 0 && next < stops.Length && !ReferenceEquals(StopName(r, next), title)) Add(into, RowKind.Next, StopName(r, next));
        }

        /// <summary>The Strike's line for the box: StrikeHudText.Title's words without the key name or the metres.</summary>
        public static string StrikeLine(Raid r, Mech m)
        {
            if (r.PickupOn) return m != null && r.PickupShare(m.Idx) > 0f ? HoldPickup : GetToPickup;
            if (StrikeHudText.ChargeNear(r, m) != null) return GetClear;
            if (m != null && !m.Dead && r.PlantAbove(m) != null) return StrikeHudText.DropDown;
            return StrikeHudText.Plant;
        }

        static void Strike(Raid r, Mech m, List<ObjectiveRow> into)
        {
            if (r.Strikes.Count == 0) return;
            int n = Mathf.Min(6, r.Strikes.Count);
            var pips = new StripReadout { Kind = ReadoutKind.Pips, Count = n, Lit = Mathf.Min(n, StrikeHudText.Placed(r)), Cams = -1 };
            if (r.PickupOn)
            {
                Add(into, RowKind.Done, StrikeHudText.Plant, pips, Planted);
                Add(into, RowKind.Extract, StrikeLine(r, m), new StripReadout { Kind = m != null && r.PickupShare(m.Idx) > 0f ? ReadoutKind.Bar : ReadoutKind.None, Part = m != null ? r.PickupShare(m.Idx) : 0f, Pink = true, Cams = -1 });
                return;
            }
            foreach (var s in r.Strikes) if (s.State == StrikeSite.Planted && s.Disarm > 0f) { Add(into, RowKind.State, StopDisarm); break; }   // review S1: a site being disarmed
            Add(into, RowKind.Current, StrikeLine(r, m), pips, Planted);
            Add(into, RowKind.Next, GetToPickup);
        }

        // ---- folding and the revive row

        /// <summary>More step rows than MaxRows (or the boss phase, `always`): the done rows fold into one "n DONE" row at the top. Returns the
        /// count folded. Past MaxRows of live rows the Next rows drop.</summary>
        static int Fold(List<ObjectiveRow> rows, bool always)
        {
            int done = 0; foreach (var x in rows) if (x.Kind == RowKind.Done) done++;
            int folded = 0;
            if (done > 0 && (always || rows.Count > MaxRows))
            {
                for (int i = rows.Count - 1; i >= 0; i--) if (rows[i].Kind == RowKind.Done) rows.RemoveAt(i);
                rows.Insert(0, new ObjectiveRow { Kind = RowKind.Fold, Text = FoldText(done), Readout = None });
                folded = done;
            }
            for (int i = rows.Count - 1; i >= 0 && Live(rows) > MaxRows; i--) if (rows[i].Kind == RowKind.Next) rows.RemoveAt(i);
            return folded;
        }
        static int Live(List<ObjectiveRow> rows) { int n = 0; foreach (var x in rows) if (x.Kind != RowKind.Fold) n++; return n; }

        static string reviveName, reviveText;
        /// <summary>"REVIVE NAME", at most ObjectiveStrip.MaxChars (the name cut to fit), cached while the name holds.</summary>
        public static string ReviveLine(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "PILOT";
            if (ReferenceEquals(name, reviveName) && reviveText != null) return reviveText;
            reviveName = name;
            var up = name.ToUpperInvariant(); int room = ObjectiveStrip.MaxChars - Revive.Length;
            if (up.Length > room) up = up.Substring(0, room);
            return reviveText = Revive + up;
        }

        static readonly string[] pilots = { "PILOT 1", "PILOT 2", "PILOT 3", "PILOT 4" };
        /// <summary>Co-op (item 8, the partner card is gone): a down partner is a State row at the top, REVIVE {NAME}.</summary>
        static void ReviveRow(Raid r, Mech local, List<ObjectiveRow> into, string[] names)
        {
            if (r.Mechs.Count < 2 || local == null) return;
            for (int i = 0; i < r.Mechs.Count; i++)
            {
                if (i == local.Idx || !r.Mechs[i].Dead) continue;
                string nm = names != null && i < names.Length && !string.IsNullOrEmpty(names[i]) ? names[i] : pilots[Mathf.Min(i, pilots.Length - 1)];
                into.Insert(0, new ObjectiveRow { Kind = RowKind.State, Text = ReviveLine(nm), Readout = None });
                return;
            }
        }
    }

    /// <summary>
    /// GDD-D272 (HUD layout A, kr0 2026-12-07): the OBJECTIVES box, one paper box under the Alert Level panel at the top right, the same width,
    /// for every mission kind (RoR2's Objectives under its difficulty bar). An ink head reading OBJECTIVES, then the rows (ObjectiveRows): the
    /// current step in shout type with its readout (relay pips, wave segments with Elite and lock marks, camera pips, a zone or run-out bar), the
    /// next step dim, done steps struck and grey, a State row red, the Extract row pink. Hidden with no rows. Plain view: reads the raid, writes
    /// nothing; strings only change when a row's words change (the words are the strip's constants, compared by reference).
    /// Juicer hooks (read-only to views; HudDealFeel, ObjectivesBoxFeel): Root, RowBody(i), RowGroup(i), MiniStamp(i), Check(i), EdgeRed,
    /// RowsKey, DoneSerial, FoldCount, BottomNow, Kind(i), RowCount.
    /// </summary>
    public sealed class ObjectivesBox
    {
        // layout, canvas px at the 1920 x 1080 reference (top-right anchored)
        public const float Right = 40f, Top = CrackdownStrip.Top + CrackdownStrip.PlateH + CrackdownStrip.Gap, W = CrackdownStrip.W, MaxH = 300f;   // top 190
        public const float HeadH = 40f, PadX = 16f, PadY = 8f, Border = 4f, Shadow = 6f;
        public const float CheckD = 30f, TextX = PadX + CheckD + 10f, InnerW = W - 2f * PadX, TextW = W - TextX - PadX;   // inner 368, text 328
        public const float CurrentH = 44f, ReadoutH = 26f, SubH = 22f, NextH = 36f, DoneH = 30f, StrikeH = 3f;
        public const int HeadSize = 26, CurrentMax = 32, CurrentMin = 24, NextSize = 26, DoneSize = 22, SubSize = 22, StampSize = 26;
        public const float NextAlpha = 0.5f, DoneAlpha = 0.55f, StampTilt = -7f, EdgeW = 6f;
        public const int Slots = 6;
        public const string Head = "OBJECTIVES";
        public static readonly Color Paper = PInk.Hex("fbf6ea"), Cream = PInk.Hex("fbf6ea"), ExtractPink = PInk.Hex("ff4f9a"), StampCyan = PInk.Hex("38e1ff");
        public static Color StateRed => Feel.HlPalette.GovRed;
        /// <summary>The bottom of the column at its tallest, px down from the top (the keep-outs and the combo use it).</summary>
        public const float MaxBottom = Top + MaxH;

        /// <summary>A row's height for its kind and contents.</summary>
        public static float RowH(in ObjectiveRow row)
        {
            switch (row.Kind)
            {
                case RowKind.Next: return NextH;
                case RowKind.Done: case RowKind.Fold: return DoneH;
                default: return CurrentH + (row.Readout.Kind != ReadoutKind.None ? ReadoutH : 0f) + (row.Sub != null ? SubH : 0f);
            }
        }
        /// <summary>The box's height for these rows (head, padding, rows), capped at MaxH; 0 with no rows.</summary>
        public static float HeightFor(List<ObjectiveRow> rows)
        {
            if (rows == null || rows.Count == 0) return 0f;
            float h = HeadH + 2f * PadY; foreach (var r in rows) h += RowH(r);
            return Mathf.Min(MaxH, h);
        }
        /// <summary>The box in canvas px (bottom-left origin) for a canvas this size and a box this tall.</summary>
        public static Rect RectIn(Vector2 canvas, float height) => new Rect(canvas.x - Right - W, canvas.y - Top - height, W, height);
        /// <summary>The colour of a row's words.</summary>
        public static Color TextColour(RowKind k) => k == RowKind.State ? StateRed : k == RowKind.Extract ? ExtractPink : (Color)PInk.Ink0;
        public static float AlphaOf(RowKind k) => k == RowKind.Next ? NextAlpha : k == RowKind.Done || k == RowKind.Fold ? DoneAlpha : 1f;

        sealed class Slot
        {
            public RectTransform Body; public CanvasGroup Group; public Image Check, CheckFill, Strike, Edge; public Text Line, Sub, Stamp; public RectTransform StampRoot;
            public RectTransform Readout, Bar; public Image BarFill;
            public readonly Image[] SegTrack = new Image[5], SegFill = new Image[5], SegElite = new Image[5], SegLock = new Image[5], Pip = new Image[6];
            public string Text; public RowKind Kind = (RowKind)255; public bool HasSub, HasReadout;
        }

        RectTransform root, body; Image shadow, edge; Text head;
        readonly Slot[] slots = new Slot[Slots];
        readonly List<ObjectiveRow> rows = new List<ObjectiveRow>(Slots + 2);
        int shown = -1, doneSeen = -1; Raid raidFor; float lockPulse, height;
        /// <summary>The Convoy stop's progress share from the sim's events (HlHud forwards them through OnSim); -1 before any.</summary>
        public float ConvoyProgress = -1f;
        /// <summary>The pilots' names (co-op): the REVIVE row names the partner. Set by the HUD from the net feed.</summary>
        public string[] Names;

        public RectTransform Root => root;
        public bool Visible => root != null && root.gameObject.activeSelf;
        public int RowCount => shown < 0 ? 0 : shown;
        public RectTransform RowBody(int i) => slots[i].Body;
        public CanvasGroup RowGroup(int i) => slots[i].Group;
        /// <summary>The row's mini stamp (hidden Text in StampCyan, a 4 px border behind it, tilted StampTilt); the juicer shows StampWord(i) in it.</summary>
        public Text MiniStamp(int i) => slots[i].Stamp;
        public Image Check(int i) => slots[i].Check;
        public string StampWord(int i) => i < rows.Count ? rows[i].StampWord : null;
        public RowKind Kind(int i) => i < rows.Count ? rows[i].Kind : RowKind.Current;
        public string RowText(int i) => i < rows.Count ? rows[i].Text : null;
        public StripReadout RowReadout(int i) => i < rows.Count ? rows[i].Readout : default;
        /// <summary>The red edge down the box's left side (alpha 0; the juicer runs it on an Alert Level up).</summary>
        public Image EdgeRed => edge;
        /// <summary>The rows' words joined by "|" (rebuilt only when a row changes).</summary>
        public string RowsKey { get; private set; } = "";
        /// <summary>+1 each time a row turns Done (a fold counts its rows); never on a new raid.</summary>
        public int DoneSerial { get; private set; }
        /// <summary>How many done rows the "n DONE" row holds now (0: none folded).</summary>
        public int FoldCount { get; private set; }
        /// <summary>The box's bottom now, px down from the canvas top (Top with no rows).</summary>
        public float BottomNow => Visible ? Top + height : Top;
        public float HeightNow => Visible ? height : 0f;
        public string HeadText => head != null ? head.text : null;
        public Color RowColour(int i) => slots[i].Line.color;

        // tests and the HUD's old readers: the step line (the first Current or Extract row) and its readout
        public string CurrentText { get { for (int i = 0; i < RowCount; i++) if (rows[i].Kind == RowKind.Current || rows[i].Kind == RowKind.Extract) return rows[i].Text; return null; } }
        public ReadoutKind CurrentReadout { get { for (int i = 0; i < RowCount; i++) if (rows[i].Kind == RowKind.Current || rows[i].Kind == RowKind.Extract) return rows[i].Readout.Kind; return ReadoutKind.None; } }
        public int CamPipsShown { get { for (int i = 0; i < RowCount; i++) if (ReferenceEquals(rows[i].Text, ObjectiveStrip.BreakCams) && rows[i].Readout.Kind == ReadoutKind.Pips) return rows[i].Readout.Count; return 0; } }
        public bool LockTickShown { get { for (int i = 0; i < RowCount; i++) foreach (var l in slots[i].SegLock) if (l.gameObject.activeInHierarchy) return true; return false; } }

        Font shout, letter;

        public void Build(RectTransform parent, Font shout, Font letter)
        {
            this.shout = shout; this.letter = letter;
            root = HlUi.Node(parent, "Objectives");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 1f);
            root.anchoredPosition = new Vector2(-Right, -Top); root.sizeDelta = new Vector2(W, HeadH);
            var ink = (Color)PInk.Ink0;
            var sh = ink; sh.a = 0.9f;
            shadow = HlUi.Img(root, "Shadow", null, sh, new Vector2(Shadow, -Shadow), new Vector2(W, HeadH), new Vector2(0f, 1f));
            body = HlUi.Img(root, "Body", null, Paper, Vector2.zero, new Vector2(W, HeadH), new Vector2(0f, 1f)).rectTransform;
            var frame = HlUi.Img(body, "Frame", HlUi.Border, ink, Vector2.zero, Vector2.zero, new Vector2(0f, 0f));
            { var f = frame.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(-Border * 0.5f, -Border * 0.5f); f.offsetMax = new Vector2(Border * 0.5f, Border * 0.5f); }
            var hd = HlUi.Img(root, "Head", null, ink, Vector2.zero, new Vector2(W, HeadH), new Vector2(0f, 1f));
            head = HlUi.Label(hd.rectTransform, Head, HeadSize, Cream, Vector2.zero, new Vector2(W - 2f * PadX, HeadH), TextAnchor.MiddleLeft, true);
            if (shout != null) head.font = shout;
            for (int i = 0; i < Slots; i++) slots[i] = BuildSlot(i);
            edge = HlUi.Img(root, "EdgeRed", null, new Color(StateRed.r, StateRed.g, StateRed.b, 0f), Vector2.zero, new Vector2(EdgeW, HeadH), new Vector2(0f, 1f));
            root.gameObject.SetActive(false);
        }

        Text Words(RectTransform parent, int size, bool shoutFont, TextAnchor a, Vector2 box)
        {
            var t = HlUi.Label(parent, "", size, PInk.Ink0, Vector2.zero, box, a, shoutFont);
            if (shoutFont && shout != null) t.font = shout; else if (!shoutFont && letter != null) t.font = letter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        static void TopLeft(RectTransform rt, float x, float y) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f); rt.anchoredPosition = new Vector2(x, y); }

        Slot BuildSlot(int i)
        {
            var s = new Slot();
            s.Body = HlUi.Node(root, "Row" + (i + 1));
            TopLeft(s.Body, 0f, 0f); s.Body.sizeDelta = new Vector2(W, CurrentH);
            s.Group = s.Body.gameObject.AddComponent<CanvasGroup>(); s.Group.interactable = false; s.Group.blocksRaycasts = false;
            var ink = (Color)PInk.Ink0;
            s.Check = HlUi.Img(s.Body, "Check", HlUi.Border, ink, Vector2.zero, new Vector2(CheckD, CheckD), new Vector2(0f, 1f));
            TopLeft(s.Check.rectTransform, PadX, -(CurrentH - CheckD) * 0.5f);
            s.CheckFill = HlUi.Img(s.Check.rectTransform, "Fill", null, ink, Vector2.zero, new Vector2(CheckD - 12f, CheckD - 12f), new Vector2(0.5f, 0.5f));
            s.CheckFill.gameObject.SetActive(false);
            s.Line = Words(s.Body, CurrentMax, true, TextAnchor.MiddleLeft, new Vector2(TextW, CurrentH));
            TopLeft(s.Line.rectTransform, TextX, 0f);
            s.Strike = HlUi.Img(s.Body, "Strike", null, ink, Vector2.zero, new Vector2(TextW, StrikeH), new Vector2(0f, 1f));
            s.Strike.gameObject.SetActive(false);
            s.Sub = Words(s.Body, SubSize, false, TextAnchor.MiddleLeft, new Vector2(TextW, SubH));
            s.Sub.resizeTextForBestFit = true; s.Sub.resizeTextMinSize = 16; s.Sub.resizeTextMaxSize = SubSize;
            s.Sub.gameObject.SetActive(false);
            // the readout, centred in the inner width under the line
            s.Readout = HlUi.Node(s.Body, "Readout");
            s.Readout.anchorMin = s.Readout.anchorMax = s.Readout.pivot = new Vector2(0.5f, 1f); s.Readout.sizeDelta = new Vector2(InnerW, ObjectiveStrip.ReadoutH);
            var dim = new Color(0.08f, 0.07f, 0.12f, 0.6f);
            for (int k = 0; k < 5; k++)
            {
                s.SegTrack[k] = HlUi.Img(s.Readout, "Seg" + (k + 1), null, dim, Vector2.zero, new Vector2(ObjectiveStrip.SegW, ObjectiveStrip.ReadoutH), new Vector2(0.5f, 0.5f));
                s.SegTrack[k].gameObject.AddComponent<Outline>().effectColor = ink;
                s.SegFill[k] = HlUi.Img(s.SegTrack[k].rectTransform, "Fill", HlUi.Fill, PInk.Cyan, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                { var f = s.SegFill[k].rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(2, 2); f.offsetMax = new Vector2(-2, -2); s.SegFill[k].type = Image.Type.Filled; s.SegFill[k].fillMethod = Image.FillMethod.Horizontal; }
                s.SegElite[k] = HlUi.Img(s.SegTrack[k].rectTransform, "Elite", null, HlHud.Hazard, new Vector2(0f, ObjectiveStrip.ReadoutH * 0.5f + 4f), new Vector2(ObjectiveStrip.SegW - 12f, 5f), new Vector2(0.5f, 0.5f));
                s.SegLock[k] = HlUi.Img(s.SegTrack[k].rectTransform, "Lock", null, Color.white, new Vector2(ObjectiveStrip.SegW * 0.5f - 5f, 0f), new Vector2(6f, ObjectiveStrip.ReadoutH + 8f), new Vector2(0.5f, 0.5f));
                s.SegLock[k].gameObject.AddComponent<Outline>().effectColor = ink;
            }
            for (int k = 0; k < 6; k++)
            {
                s.Pip[k] = HlUi.Img(s.Readout, "Pip" + (k + 1), NetsightArt.Disc(), dim, Vector2.zero, new Vector2(ObjectiveStrip.PipD, ObjectiveStrip.PipD), new Vector2(0.5f, 0.5f));
                var po = s.Pip[k].gameObject.AddComponent<Outline>(); po.effectColor = ink; po.effectDistance = new Vector2(2f, -2f);
            }
            var bt = HlUi.Img(s.Readout, "Bar", null, dim, Vector2.zero, new Vector2(ObjectiveStrip.BarW, ObjectiveStrip.ReadoutH), new Vector2(0.5f, 0.5f)); s.Bar = bt.rectTransform;
            bt.gameObject.AddComponent<Outline>().effectColor = ink;
            s.BarFill = HlUi.Img(s.Bar, "Fill", HlUi.Fill, PInk.Cyan, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            { var f = s.BarFill.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(2, 2); f.offsetMax = new Vector2(-2, -2); s.BarFill.type = Image.Type.Filled; s.BarFill.fillMethod = Image.FillMethod.Horizontal; }
            s.Readout.gameObject.SetActive(false);
            // the mini stamp: hidden; the juicer writes the row's StampWord into it as the row turns Done
            var st = HlUi.Img(s.Body, "MiniStamp", HlUi.Border, StampCyan, Vector2.zero, new Vector2(130f, 34f), new Vector2(1f, 1f));
            s.StampRoot = st.rectTransform; s.StampRoot.anchoredPosition = new Vector2(-PadX, -(CurrentH - 34f) * 0.5f); s.StampRoot.localRotation = Quaternion.Euler(0f, 0f, StampTilt);
            s.Stamp = Words(s.StampRoot, StampSize, true, TextAnchor.MiddleCenter, new Vector2(130f, 34f)); s.Stamp.color = StampCyan;
            s.StampRoot.gameObject.SetActive(false);
            s.Body.gameObject.SetActive(false);
            return s;
        }

        /// <summary>The Convoy's stop progress lives in events (as MissionHud heard it): the HUD forwards every sim event here.</summary>
        public void OnSim(in HlEvent e, Raid r)
        {
            switch (e.Type)
            {
                case HlEv.StopStart: case HlEv.StopDone: ConvoyProgress = 0f; break;
                case HlEv.StopProgress: if (r == null || e.A == r.CurStop) ConvoyProgress = e.V; break;
                case HlEv.DockProgress: ConvoyProgress = e.V; break;
            }
        }

        /// <summary>One frame: rows from the raid, the box sized to them, readouts filled.</summary>
        public void Tick(Raid r, Mech local, float dt, bool show = true)
        {
            if (!ReferenceEquals(r, raidFor)) { raidFor = r; doneSeen = -1; ConvoyProgress = -1f; shown = -1; }
            FoldCount = show ? ObjectiveRows.Build(r, local, rows, ConvoyProgress, Names) : 0;
            if (!show) rows.Clear();
            int n = Mathf.Min(rows.Count, Slots);
            if (n == 0)
            {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
                shown = 0; if (RowsKey.Length > 0) RowsKey = "";
                return;
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            // a row turned Done: DoneSerial (the juicer's step-done beat)
            int done = FoldCount; for (int i = 0; i < n; i++) if (rows[i].Kind == RowKind.Done) done++;
            if (doneSeen >= 0 && done > doneSeen) DoneSerial += done - doneSeen;
            doneSeen = done;
            bool changed = n != shown;
            for (int i = 0; i < n && !changed; i++) changed = !ReferenceEquals(slots[i].Text, rows[i].Text) || slots[i].Kind != rows[i].Kind
                || slots[i].HasSub != (rows[i].Sub != null) || slots[i].HasReadout != (rows[i].Readout.Kind != ReadoutKind.None);
            if (changed) Layout(n);
            for (int i = 0; i < n; i++) if (rows[i].Sub != null && !ReferenceEquals(slots[i].Sub.text, rows[i].Sub)) slots[i].Sub.text = rows[i].Sub;
            lockPulse = (lockPulse + dt) % 1f;
            for (int i = 0; i < n; i++) TickReadout(slots[i], rows[i]);
        }

        void Layout(int n)
        {
            shown = n;
            var sb = new System.Text.StringBuilder();
            float y = -(HeadH + PadY);
            for (int i = 0; i < Slots; i++)
            {
                var s = slots[i]; bool on = i < n;
                if (s.Body.gameObject.activeSelf != on) s.Body.gameObject.SetActive(on);
                if (!on) { s.Text = null; s.Kind = (RowKind)255; continue; }
                var row = rows[i];
                if (i > 0) sb.Append('|'); sb.Append(row.Text);
                s.Text = row.Text; s.Kind = row.Kind; s.HasSub = row.Sub != null; s.HasReadout = row.Readout.Kind != ReadoutKind.None;
                float h = RowH(row);
                if (-y + h > MaxH) { s.Body.gameObject.SetActive(false); continue; }   // never past MaxH (the box's floor at 490)
                s.Body.anchoredPosition = new Vector2(0f, y); s.Body.sizeDelta = new Vector2(W, h);
                bool big = row.Kind == RowKind.Current || row.Kind == RowKind.State || row.Kind == RowKind.Extract;
                float lineH = big ? CurrentH : row.Kind == RowKind.Next ? NextH : DoneH;
                s.Line.text = row.Text;
                s.Line.rectTransform.sizeDelta = new Vector2(TextW, lineH);
                s.Line.resizeTextForBestFit = big; s.Line.resizeTextMinSize = CurrentMin; s.Line.resizeTextMaxSize = CurrentMax;
                s.Line.fontSize = big ? CurrentMax : row.Kind == RowKind.Next ? NextSize : DoneSize;
                var col = TextColour(row.Kind);
                s.Line.color = col; s.Check.color = row.Kind == RowKind.State ? StateRed : row.Kind == RowKind.Extract ? ExtractPink : (Color)PInk.Ink0;
                float cd = big ? CheckD : CheckD * 0.75f;
                s.Check.rectTransform.sizeDelta = new Vector2(cd, cd); s.Check.rectTransform.anchoredPosition = new Vector2(PadX + (CheckD - cd) * 0.5f, -(lineH - cd) * 0.5f);
                bool ticked = row.Kind == RowKind.Done || row.Kind == RowKind.Fold;
                if (s.CheckFill.gameObject.activeSelf != ticked) s.CheckFill.gameObject.SetActive(ticked);
                s.CheckFill.rectTransform.sizeDelta = new Vector2(cd - 12f, cd - 12f);
                bool strike = row.Kind == RowKind.Done;
                if (s.Strike.gameObject.activeSelf != strike) s.Strike.gameObject.SetActive(strike);
                if (strike) { s.Strike.rectTransform.sizeDelta = new Vector2(Mathf.Min(TextW, s.Line.preferredWidth + 4f), StrikeH); s.Strike.rectTransform.anchoredPosition = new Vector2(TextX - 2f, -(lineH - StrikeH) * 0.5f); }
                s.Group.alpha = AlphaOf(row.Kind);
                bool ro = row.Readout.Kind != ReadoutKind.None;
                if (s.Readout.gameObject.activeSelf != ro) s.Readout.gameObject.SetActive(ro);
                if (ro) s.Readout.anchoredPosition = new Vector2(0f, -(CurrentH + (ReadoutH - ObjectiveStrip.ReadoutH) * 0.5f));
                bool sub = row.Sub != null;
                if (s.Sub.gameObject.activeSelf != sub) s.Sub.gameObject.SetActive(sub);
                if (sub) { TopLeft(s.Sub.rectTransform, TextX, -(CurrentH + (ro ? ReadoutH : 0f))); s.Sub.text = row.Sub; }
                y -= h;
            }
            height = Mathf.Min(MaxH, -y + PadY);
            root.sizeDelta = new Vector2(W, height);
            body.sizeDelta = new Vector2(W, height); shadow.rectTransform.sizeDelta = new Vector2(W, height);
            edge.rectTransform.sizeDelta = new Vector2(EdgeW, height);
            RowsKey = sb.ToString();
        }

        void TickReadout(Slot s, in ObjectiveRow row)
        {
            var o = row.Readout;
            if (o.Kind == ReadoutKind.None) return;
            bool seg = o.Kind == ReadoutKind.Segments, pips = o.Kind == ReadoutKind.Pips, bar = o.Kind == ReadoutKind.Bar;
            bool calm = Feel.FeelSettings.Reduced;
            for (int i = 0; i < 5; i++)
            {
                bool segOn = seg && i < o.Count;
                if (s.SegTrack[i].gameObject.activeSelf != segOn) s.SegTrack[i].gameObject.SetActive(segOn);
                if (!segOn) continue;
                s.SegTrack[i].rectTransform.anchoredPosition = new Vector2(ObjectiveStrip.SegX(i, o.Count) + ObjectiveStrip.SegW * 0.5f, 0f);
                bool full = i < o.Lit, filling = i == o.Lit;
                s.SegFill[i].fillAmount = full ? 1f : filling ? o.Part : 0f;
                s.SegFill[i].color = full ? PInk.Pink : PInk.Cyan;
                bool elite = (o.EliteMask & (1 << i)) != 0;
                if (s.SegElite[i].gameObject.activeSelf != elite) s.SegElite[i].gameObject.SetActive(elite);
                bool lockHere = o.Capped && i == o.Lit - 1;   // the full segment of the wave in play: its kills are left (GF-2)
                if (s.SegLock[i].gameObject.activeSelf != lockHere) s.SegLock[i].gameObject.SetActive(lockHere);
                if (lockHere) s.SegLock[i].rectTransform.localScale = Vector3.one * (o.Pulse && !calm ? 1f + 0.35f * (0.5f + 0.5f * Mathf.Sin(lockPulse * 2f * Mathf.PI * 2f)) : 1f);
            }
            bool cams = ReferenceEquals(row.Text, ObjectiveStrip.BreakCams);
            for (int i = 0; i < 6; i++)
            {
                bool pipOn = pips && i < o.Count;
                if (s.Pip[i].gameObject.activeSelf != pipOn) s.Pip[i].gameObject.SetActive(pipOn);
                if (!pipOn) continue;
                s.Pip[i].rectTransform.anchoredPosition = new Vector2(ObjectiveStrip.PipX(i, o.Count), 0f);
                // relay, drone and camera pips: lit once done; a standing State camera is red (GDD-D214 (5))
                s.Pip[i].color = i < o.Lit ? (Color)PInk.Cyan : cams ? StateRed : HlHud.PipUnlit;
            }
            if (s.Bar.gameObject.activeSelf != bar) s.Bar.gameObject.SetActive(bar);
            if (bar)
            {
                s.BarFill.fillAmount = Mathf.Clamp01(o.Part);
                s.BarFill.color = o.Pink || row.Kind == RowKind.Extract ? ExtractPink : row.Kind == RowKind.State ? StateRed
                    : o.Paused ? Color.Lerp(PInk.Hex("a39d93"), PInk.Cyan, calm ? 0f : 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI)) : (Color)PInk.Cyan;
            }
        }
    }
}
