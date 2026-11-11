using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // Workstream C1: the card that draws TipSequence.Current. The fade and chime logic (TipCardState) and the placement (TipCard.Place)
    // are plain and tested; the HUD builds the rect, the text and a CanvasGroup and hands them in. View only: reads the tip, never the sim.
    public sealed class TipCardState
    {
        public const float FadeIn = 0.25f, FadeOut = 0.35f;
        public string Text { get; private set; } = "";
        public float Alpha { get; private set; }
        public bool Chime { get; private set; }          // true for the one Step in which a new tip became visible
        string chimed;

        /// current: the tip now up (null: none). suppressed: the Netsight map is open, tips are off or hidden: the card is gone at once.
        public void Step(string current, bool suppressed, float dt)
        {
            Chime = false;
            if (suppressed) { Alpha = 0f; if (current == null) Text = ""; return; }
            if (current != null)
            {
                if (current != Text) { Text = current; Alpha = 0f; }
                Alpha = Mathf.MoveTowards(Alpha, 1f, dt / FadeIn);
                if (chimed != current) { chimed = current; Chime = true; }
            }
            else
            {
                Alpha = Mathf.MoveTowards(Alpha, 0f, dt / FadeOut);
                if (Alpha <= 0f) Text = "";
                chimed = null;
            }
        }

        public bool Visible => Alpha > 0.001f && Text.Length > 0;
    }

    public sealed class TipCard
    {
        public const float Width = 900f, Height = 96f, BelowGap = 170f, AbovePad = 90f, EnemyPad = 40f;
        readonly RectTransform root; readonly Text text; readonly CanvasGroup group;
        public readonly TipCardState State = new TipCardState();
        public TipCard(RectTransform root, Text text, CanvasGroup group) { this.root = root; this.text = text; this.group = group; }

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
        public static Vector2 Place(Vector2 cross, IList<Vector3> enemies, float floorY, out bool blocked)
        {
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

        public bool Visible => State.Visible && root.gameObject.activeSelf;
        public string Shown => State.Text;

        /// Returns true on the frame a tip appeared (the HUD plays the chime).
        public bool Tick(string current, bool suppressed, float dt, Vector2 cross, IList<Vector3> enemies, float floorY)
        {
            var at = Place(cross, enemies, floorY, out bool blocked);
            State.Step(current, suppressed || blocked, dt);
            bool on = State.Visible;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (on)
            {
                if (text.text != State.Text) text.text = State.Text;
                group.alpha = State.Alpha;
                root.anchoredPosition = at;
            }
            return State.Chime;
        }
    }
}
