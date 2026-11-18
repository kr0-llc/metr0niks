using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // Crew comms on the extraction (kr0's 2026-11-13 play: "make the communications like 'Get to the Upl1nk...'"). Short radio lines on the
    // HUD, typed on like the tip card, the brand's glitched digits in pink. Not tips: always on, whatever Show tips says. One line at a time,
    // left of the screen under the pilot panel, never over the crosshair. View only: reads sim events and the local mech, never writes.
    public enum CommsBeat : byte { None, GetToUplink, InReach, Activated, Grown, ChargeDone }

    // Every comms string in one place (content-ready: a later pass can move them to content/text with lore ids). Barks: at most 8 words each
    // (lore/style.md), the objective named as the player sees it (Uplink, LORE-D8; "Upl1nk" is the allowed leet styling), its 1 always printed
    // in the crew pink like the brand's 0 (Styled).
    public static class CommsLines
    {
        public const string Tag = "COMMS";
        public const string GetToUplink = "Get to the Upl1nk...";
        public const string InReach = "Hold E. Patch us in.";
        public const string Activated = "Upl1nk is ours. Something big inbound.";   // no apostrophes: the HUD's letter font has none
        public const string Grown = "Hold the field.";
        public const string ChargeDone = "Signal is clean. Go.";

        public static string For(CommsBeat b)
        {
            switch (b)
            {
                case CommsBeat.GetToUplink: return GetToUplink;
                case CommsBeat.InReach: return InReach;
                case CommsBeat.Activated: return Activated;
                case CommsBeat.Grown: return Grown;
                case CommsBeat.ChargeDone: return ChargeDone;
                default: return null;
            }
        }

        /// The line as the card prints it: each glitched digit (a 0 or a 1 inside a word) in the brand pink. Built once per line, never per frame.
        public static string Styled(string s, int upTo)
        {
            var sb = new System.Text.StringBuilder(s.Length + 64);
            for (int i = 0; i < upTo; i++)
            {
                char c = s[i];
                if ((c == '0' || c == '1') && Glitched(s, i)) sb.Append(Brand.PinkTag).Append(c).Append("</color>");
                else sb.Append(c);
            }
            if (upTo < s.Length) sb.Append("<color=#00000000>").Append(s, upTo, s.Length - upTo).Append("</color>");   // the untyped tail is clear, so the wrap never jumps
            return sb.ToString();
        }

        static bool Glitched(string s, int i) => (i > 0 && char.IsLetter(s[i - 1])) || (i + 1 < s.Length && char.IsLetter(s[i + 1]));
    }

    // Which beat an event or a moment is, each at most once per raid: the point lighting (wave 4 cleared), the local pilot first in the
    // terminal's reach, the activation, the zone grown, the charge done.
    public sealed class CommsPicker
    {
        int said;   // a bit per beat
        public bool Said(CommsBeat b) => (said & (1 << (int)b)) != 0;

        public CommsBeat Note(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.ExtractOpen: return Once(CommsBeat.GetToUplink);
                case HlEv.Activated: return Once(CommsBeat.Activated);
                case HlEv.ZoneGrown: return Once(CommsBeat.Grown);
                case HlEv.ChargeDone: return Once(CommsBeat.ChargeDone);
                default: return CommsBeat.None;
            }
        }

        /// The local pilot's moment: the first frame they stand in the terminal's reach while it waits.
        public CommsBeat Watch(Raid r, Mech m)
        {
            if (r == null || m == null || r.Phase != ExtractPhase.Approach || Said(CommsBeat.Activated)) return CommsBeat.None;
            return r.InReach(m) ? Once(CommsBeat.InReach) : CommsBeat.None;
        }

        CommsBeat Once(CommsBeat b) { if (Said(b)) return CommsBeat.None; said |= 1 << (int)b; return b; }
        public void Clear() => said = 0;
    }

    // One line at a time: a line stays up until it has typed on and been read (Hold seconds), or, once it has been up MinShow, until a later
    // beat arrives. Beats run in story order, so a waiting beat is dropped when a later one comes (no "patch us in" after the uplink is ours).
    public sealed class CommsQueue
    {
        public const float Hold = 3.2f, MinShow = 1.1f;
        public CommsBeat Current { get; private set; }
        public CommsBeat Waiting { get; private set; }
        public float Shown { get; private set; }
        float life;

        public void Push(CommsBeat b, bool reduced)
        {
            if (b == CommsBeat.None) return;
            if (Current == CommsBeat.None) { Start(b, reduced); return; }
            if (b > Waiting) Waiting = b;
        }

        public void Step(float dt, bool reduced)
        {
            if (Current == CommsBeat.None) return;
            Shown += dt;
            bool done = Shown >= life || (Waiting != CommsBeat.None && Shown >= MinShow);
            if (!done) return;
            var next = Waiting; Waiting = CommsBeat.None;
            if (next != CommsBeat.None && next > Current) Start(next, reduced);
            else { Current = CommsBeat.None; Shown = 0f; }
        }

        void Start(CommsBeat b, bool reduced)
        {
            Current = b; Shown = 0f;
            life = TipCardState.Duration(CommsLines.For(b).Length, reduced) + Hold;
            if (Waiting <= b) Waiting = CommsBeat.None;
        }

        public void Clear() { Current = CommsBeat.None; Waiting = CommsBeat.None; Shown = 0f; }
    }

    // The card: a paper strip with a pink COMMS tag, the line typed on (TipCardState's wipe and typing), a block cursor. Frames are built once
    // per line; per frame it only picks one. Reduced effects: no wipe, no typing (TipCardState).
    public sealed class CommsCard
    {
        public const float Width = 640f, Height = 76f;
        /// The lowest the card goes (UI S4): top left under the cast list (to -376), the condition tag (to -414) and both active-effects chips
        /// (EffectChips, to -526); the keep-outs (PodWatch) use it. The card rides up under what is shown (TopFor).
        public static readonly Vector2 At = new Vector2(40f, -530f);
        /// The card's top for the effect chips that are up (UI S4: with one effect the top-left stack ends above y 560).
        public static float TopFor(int effects) => effects <= 0 ? -420f : effects == 1 ? -476f : At.y;
        readonly RectTransform root; readonly Text text; readonly Image cursor;
        readonly TipCardState state = new TipCardState();
        public readonly CommsQueue Queue = new CommsQueue();
        public readonly CommsPicker Picker = new CommsPicker();
        string[] frames; CommsBeat framesFor;
        Raid raid;

        public CommsCard(RectTransform root, Text text, Image cursor) { this.root = root; this.text = text; this.cursor = cursor; root.gameObject.SetActive(false); }

        public string TextShown => text.text;
        public bool Visible => root.gameObject.activeSelf;
        public CommsBeat Showing => Queue.Current;

        /// Feed every sim event (before any partner filter: the comms are the crew's, not one pilot's).
        public void Feed(in HlEvent e, bool reduced) => Queue.Push(Picker.Note(e), reduced);

        /// Returns true on the frame a new line starts (the HUD plays the radio click).
        public bool Tick(Raid r, Mech m, float dt, bool reduced)
        {
            if (!ReferenceEquals(r, raid)) { raid = r; Picker.Clear(); Queue.Clear(); }
            var before = Queue.Current;
            Queue.Push(Picker.Watch(r, m), reduced);
            Queue.Step(dt, reduced);
            var now = Queue.Current;
            bool started = now != CommsBeat.None && now != before;
            string line = CommsLines.For(now);
            state.Step(line, false, started ? 0f : dt, reduced);
            bool on = line != null && state.Visible;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) return started;
            if (framesFor != now || frames == null)
            {
                framesFor = now; frames = new string[line.Length + 1];
                for (int i = 0; i <= line.Length; i++) frames[i] = CommsLines.Styled(line, i);
            }
            var sc = state.Reduced ? Vector2.one : TipCardState.WipeScale(state.Alpha);
            root.localScale = new Vector3(sc.x, sc.y, 1f);
            bool open = state.Alpha >= 1f;
            if (text.enabled != open) text.enabled = open;
            var shown = frames[Mathf.Clamp(state.Typed, 0, line.Length)];
            if (!ReferenceEquals(text.text, shown)) text.text = shown;
            bool c = open && state.CursorOn;
            if (cursor.gameObject.activeSelf != c) cursor.gameObject.SetActive(c);
            return started;
        }
    }
}
