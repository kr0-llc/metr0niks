using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // Workstream C1: the card that draws TipNudges.Current. The timing (TipCardState) and the placement (TipCard.Place) are plain and tested;
    // the HUD builds the rect, the text and a CanvasGroup and hands them in. View only: reads the tip, never the sim.
    //
    // Feel: a late-90s console text box in the Hardlight palette. A cyan scanline draws across, the box opens, the text types on with a
    // pink block cursor, a brief colour-split jitter rides the entry, and the exit is a clean cut. Fixed times from dt only (no randomness,
    // no luminance flashing). Reduced effects: no wipe, no jitter, no typing, a steady cursor.
    public sealed class TipCardState
    {
        public const float Wipe = 0.16f, WipeLine = 0.6f, LineThin = 0.06f, JitterTime = 0.2f, JitterAmp = 6f, JitterHz = 20f, CursorHz = 2.5f;
        public const float CharsPerSec = 60f;
        public const float FadeIn = Wipe;                // the reveal time
        public string Text { get; private set; } = "";
        public float Alpha { get; private set; }         // reveal progress 0..1 (the wipe); 1 once the box is open
        public bool Chime { get; private set; }          // true for the one Step in which a new tip became visible
        public int Typed { get; private set; }           // characters shown so far
        public float JitterLeft { get; private set; }
        public bool Reduced { get; private set; }
        float typedF, clock; string chimed;

        /// Seconds from the first frame until the whole text is up.
        public static float Duration(int chars, bool reduced) => reduced ? 0f : Wipe + chars / CharsPerSec;
        public bool Done => Alpha >= 1f && Typed >= Text.Length;
        /// Block cursor: solid while typing, then blinks (steady under reduced effects).
        public bool CursorOn => Visible && (Reduced || !Done || ((int)(clock * CursorHz * 2f) & 1) == 0);

        /// Box scale while the wipe runs: a thin scanline widens across, then the box opens vertically.
        public static Vector2 WipeScale(float p)
        {
            p = Mathf.Clamp01(p);
            if (p >= 1f) return Vector2.one;
            float x = Mathf.Clamp01(p / WipeLine); x = 1f - (1f - x) * (1f - x);
            float y = p < WipeLine ? LineThin : Mathf.Lerp(LineThin, 1f, (p - WipeLine) / (1f - WipeLine));
            return new Vector2(x, y);
        }

        /// Horizontal offset of the colour-split ghosts: a stepped swing that decays to nothing.
        public float JitterOffset()
        {
            if (JitterLeft <= 0f) return 0f;
            int step = (int)((JitterTime - JitterLeft) * JitterHz);
            return ((step & 1) == 0 ? 1f : -1f) * JitterAmp * (JitterLeft / JitterTime);
        }

        /// current: the tip now up (null: none). suppressed: the Netsight map is open, tips are off or hidden: the card is gone at once.
        /// reduced: no jitter, no typing, no wipe: the whole card at once.
        public void Step(string current, bool suppressed, float dt, bool reduced = false)
        {
            Chime = false; Reduced = reduced; clock += dt;
            if (suppressed) { Alpha = 0f; Typed = 0; JitterLeft = 0f; if (current == null) Text = ""; return; }
            if (current != null)
            {
                if (current != Text) { Text = current; Alpha = 0f; typedF = 0f; Typed = 0; JitterLeft = reduced ? 0f : JitterTime; clock = 0f; }
                if (reduced) { Alpha = 1f; typedF = Text.Length; JitterLeft = 0f; }
                else
                {
                    bool wasOpen = Alpha >= 1f;   // typing starts the frame after the box is open
                    Alpha = Mathf.MoveTowards(Alpha, 1f, dt / Wipe);
                    JitterLeft = Mathf.Max(0f, JitterLeft - dt);
                    if (wasOpen) typedF = Mathf.Min(Text.Length, typedF + dt * CharsPerSec);
                }
                Typed = Mathf.Min(Text.Length, (int)typedF);
                if (chimed != current) { chimed = current; Chime = true; }
            }
            else
            {
                Alpha = 0f; Text = ""; Typed = 0; JitterLeft = 0f; chimed = null;   // the clean cut-out
            }
        }

        public bool Visible => Alpha > 0.001f && Text.Length > 0;
    }

    public sealed class TipCard
    {
        public const float Width = 900f, Height = 96f, BelowGap = 170f, AbovePad = 90f, EnemyPad = 40f;
        readonly RectTransform root; readonly Text text; readonly CanvasGroup group;
        public readonly TipCardState State = new TipCardState();
        Image frame, cursor, ghostA, ghostB; RectTransform ghostARt, ghostBRt;
        Color framePaper = new Color(0.98f, 0.96f, 0.92f);
        string[] frames; string framesFor = "";
        static readonly Color FrameFlash = new Color(0.22f, 0.88f, 1f);
        public TipCard(RectTransform root, Text text, CanvasGroup group) { this.root = root; this.text = text; this.group = group; }

        /// The dressing: the frame image (tinted cyan while the scanline draws), a block cursor, and two colour-split ghosts behind the card.
        public void Dress(Image frame, Image cursor, Image ghostA, Image ghostB, Color paper)
        {
            this.frame = frame; this.cursor = cursor; this.ghostA = ghostA; this.ghostB = ghostB; framePaper = paper;
            ghostARt = ghostA.rectTransform; ghostBRt = ghostB.rectTransform;
        }
        /// The card's centre from the canvas centre (its anchor), for the HUD's busy rects.
        public Vector2 At => root.anchoredPosition;
        public bool CursorShown => cursor != null && cursor.gameObject.activeSelf;
        public bool GhostsShown => ghostA != null && ghostA.gameObject.activeSelf;
        public int TypedChars => State.Typed;
        public string TextShown => text.text;

        // Typed frames are built once per tip (the untyped tail is clear, so the wrap never jumps); per frame we only pick one.
        void BuildFrames(string full)
        {
            framesFor = full;
            if (full.IndexOf('<') >= 0) { frames = null; return; }
            frames = new string[full.Length + 1];
            for (int i = 0; i < full.Length; i++) frames[i] = full.Substring(0, i) + "<color=#00000000>" + full.Substring(i) + "</color>";
            frames[full.Length] = full;
        }

        static float Spot(int i, Vector2 cross)
        {
            float half = Height * 0.5f;
            return i == 0 ? cross.y - BelowGap - half : i == 1 ? cross.y - BelowGap - half - 36f : cross.y + AbovePad + half + 60f;
        }

        // A circle (x, y = canvas centre, z = radius with its margin) against the card's rectangle centred at (cross.x, y).
        static bool Hits(Vector3 c, float cx, float cy)
        {
            float dx = Mathf.Max(Mathf.Abs(c.x - cx) - Width * 0.5f, 0f), dy = Mathf.Max(Mathf.Abs(c.y - cy) - Height * 0.5f, 0f);
            return dx * dx + dy * dy < c.z * c.z;
        }

        /// Centre of the card for a crosshair at `cross` (canvas units, y up): under the grade text, or above the ring when an enemy is
        /// under the lower spots. `enemies` are projected body circles (x, y, radius with margin). `floorY` is the lowest centre allowed
        /// (the hand's strip). Never over the crosshair. `blocked` is true when every spot is covered: the card is then held back, not drawn over an enemy.
        public static Vector2 Place(Vector2 cross, IList<Vector3> enemies, float floorY, out bool blocked) => Place(cross, enemies, floorY, false, out blocked);

        /// low (P2, GF-7): the pilot stands in a Liberation's zone, the fight round them: the card goes to the floor of the screen (floorY), off
        /// the zone's centre and the crosshair, unless an enemy stands there (then the usual spots).
        public static Vector2 Place(Vector2 cross, IList<Vector3> enemies, float floorY, bool low, out bool blocked)
        {
            if (low)
            {
                bool hit = false;
                if (enemies != null) for (int k = 0; k < enemies.Count && !hit; k++) hit = Hits(enemies[k], cross.x, floorY);
                if (!hit) { blocked = false; return new Vector2(cross.x, floorY); }
            }
            int best = -1;
            for (int i = 0; i < 3 && best < 0; i++)
            {
                float y = Spot(i, cross);
                if (i < 2 && y < floorY) continue;
                bool hit = false;
                if (enemies != null) for (int k = 0; k < enemies.Count && !hit; k++) hit = Hits(enemies[k], cross.x, y);
                if (!hit) best = i;
            }
            blocked = best < 0;
            return new Vector2(cross.x, Spot(best < 0 ? 0 : best, cross));
        }

        public static Vector2 Place(Vector2 cross, IList<Vector3> enemies, float floorY) => Place(cross, enemies, floorY, out _);

        public const float CornerGap = 10f;
        /// GDD-D253: the bars (with the TAB cap) sit bottom left and the minimap radar bottom right. A card whose foot comes down beside either
        /// (centred canvas units, y up; `canvas` the HUD canvas size) slides sideways clear of it; between both it centres in the gap left.
        public static Vector2 ClearCorners(Vector2 at, Vector2 canvas)
        {
            if (canvas.x <= 0f || canvas.y <= 0f) return at;
            float foot = canvas.y * 0.5f + at.y - Height * 0.5f, half = canvas.x * 0.5f;
            var v = HlHud.VitalsRect(canvas); var r = MinimapRadar.RectIn(canvas);
            float lo = float.MinValue, hi = float.MaxValue;
            if (foot < v.yMax + CornerGap) lo = v.xMax + CornerGap + Width * 0.5f - half;
            if (foot < r.yMax + CornerGap) hi = r.xMin - CornerGap - Width * 0.5f - half;
            if (lo > hi) return new Vector2((lo + hi) * 0.5f, at.y);
            return new Vector2(Mathf.Clamp(at.x, lo, hi), at.y);
        }

        public bool Visible => State.Visible && root.gameObject.activeSelf;
        public string Shown => State.Text;

        /// Returns true on the frame a tip appeared (the HUD plays the chime).
        public bool Tick(string current, bool suppressed, float dt, Vector2 cross, IList<Vector3> enemies, float floorY, bool reduced = false, bool low = false, Vector2 canvas = default)
        {
            var at = ClearCorners(Place(cross, enemies, floorY, low, out bool blocked), canvas);
            State.Step(current, suppressed || blocked, dt, reduced);
            bool on = State.Visible;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on)
            {
                SetGhosts(false);
                if (cursor != null && cursor.gameObject.activeSelf) cursor.gameObject.SetActive(false);
                return State.Chime;
            }
            if (framesFor != State.Text) BuildFrames(State.Text);
            string shown = frames == null || State.Typed >= State.Text.Length ? State.Text : frames[State.Typed];
            if (text.text != shown) text.text = shown;
            group.alpha = 1f;
            root.anchoredPosition = at;
            var sc = State.Reduced ? Vector2.one : TipCardState.WipeScale(State.Alpha);
            root.localScale = new Vector3(sc.x, sc.y, 1f);
            bool open = State.Alpha >= 1f;
            if (text.enabled != open) text.enabled = open;
            if (frame != null)
                frame.color = open ? framePaper : Color.Lerp(FrameFlash, framePaper, Mathf.Clamp01((State.Alpha - TipCardState.WipeLine) / (1f - TipCardState.WipeLine)));
            if (cursor != null)
            {
                bool c = open && State.CursorOn;
                if (cursor.gameObject.activeSelf != c) cursor.gameObject.SetActive(c);
            }
            float j = State.JitterOffset();
            bool g = j != 0f && ghostA != null;
            SetGhosts(g);
            if (g)
            {
                ghostARt.anchoredPosition = at + new Vector2(j, 0f); ghostBRt.anchoredPosition = at - new Vector2(j, 0f);
                ghostARt.localScale = ghostBRt.localScale = root.localScale;
            }
            return State.Chime;
        }

        void SetGhosts(bool on)
        {
            if (ghostA == null || ghostA.gameObject.activeSelf == on) return;
            ghostA.gameObject.SetActive(on); ghostB.gameObject.SetActive(on);
        }
    }
}
