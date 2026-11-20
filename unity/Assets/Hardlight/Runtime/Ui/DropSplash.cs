using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // The drop splash (ASSET-053 panels, ASSET-055 b without the route map; kr0 2026-11-03 "briefing A, drop splash"): it replaces the
    // mission briefing. DROP IN shows the level's comic panel full-bleed, LEVEL n OF 5 and the district huge top-left, the contract and
    // the condition as two stickers and the one-line job under them; after Hold seconds (unscaled) or any key after SkipAfter, HlGame.DropIn runs (it writes the in-raid
    // mark, as before; nothing is written here). Esc goes back to the garage (HlGame.MenuInput). Solo only: co-op starts from the lobby.
    public sealed class DropSplash : MonoBehaviour
    {
        // The district names the game has shown since the briefing (one per level of the climb); the panel art is picked per level too.
        public static readonly string[] Districts = { "Underpass", "Freight Yard", "Smelter Row", "Glass Quarter", "Terminus Yard" };
        static readonly string[] PanelFiles = { "underpass", "freight-yard", "smelter-row", "glass-quarter", "terminus-yard" };
        public const float Hold = 2.5f, SkipAfter = 1f;

        HlGame game; RawImage panel; AspectRatioFitter fit;
        public Text Level { get; private set; }
        public Text District { get; private set; }
        public Text Contract { get; private set; }
        public Text Condition { get; private set; }
        public Text Job { get; private set; }                         // the one-line job (TipText.BriefingLine), under the stickers
        public RectTransform Root { get; private set; }             // the juicer scales this in
        public float T { get; private set; }

        public static DropSplash Create(HlGame g)
        {
            var c = HlUi.Canvas("HlSplash", 35); if (g != null) c.transform.SetParent(g.transform, false);
            var s = c.gameObject.AddComponent<DropSplash>(); s.game = g; s.Build(); s.gameObject.SetActive(false); return s;
        }

        public static string DistrictName(int level) => Districts[Mathf.Clamp(level, 1, Districts.Length) - 1];

        /// The comic panel for a level (Resources/Ui/Splash, the kept ASSET-053 panels).
        public static Texture2D Panel(int level) => Resources.Load<Texture2D>("Ui/Splash/" + PanelFiles[Mathf.Clamp(level, 1, PanelFiles.Length) - 1]);

        public enum Step { Wait, Drop }
        /// The splash's clock: drop at Hold seconds, or on a key once SkipAfter has passed.
        public static Step Next(float t, bool key) => t >= Hold || (key && t >= SkipAfter) ? Step.Drop : Step.Wait;

        void Build()
        {
            Root = HlUi.Node(transform, "Splash");
            HlUi.Img(Root, "Ink", null, HlUi.Ink0, Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var go = new GameObject("Panel", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(Root, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            panel = go.GetComponent<RawImage>(); panel.raycastTarget = false;
            fit = go.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            Level = HlUi.Label(Root, "", 56, PInk.Pink, new Vector2(-480, 440), new Vector2(940, 70), TextAnchor.MiddleLeft, true, 3f);
            District = HlUi.Label(Root, "", 170, HlUi.Paper, new Vector2(-330, 320), new Vector2(1240, 200), TextAnchor.MiddleLeft, true, 6f);
            Contract = Sticker(new Vector2(-520, -350), -3f, "CONTRACT");
            Condition = Sticker(new Vector2(60, -360), 2.5f, "CONDITION");
            Job = HlUi.Label(Root, TipText.BriefingLine, 36, HlUi.Paper, new Vector2(-230, -488), new Vector2(1420, 56), TextAnchor.MiddleLeft, false, 2.5f);
        }

        Text Sticker(Vector2 pos, float tilt, string head)
        {
            var card = HlUi.Img(Root, head, HlUi.Panel, HlUi.Paper, pos, new Vector2(560, 150), new Vector2(0.5f, 0.5f)).rectTransform;
            card.localRotation = Quaternion.Euler(0, 0, tilt);
            HlUi.Label(card, head, 32, PInk.Pink, new Vector2(0, 38), new Vector2(500, 44), TextAnchor.MiddleLeft, true);
            return HlUi.Label(card, "", 44, HlUi.Ink0, new Vector2(0, -22), new Vector2(500, 70), TextAnchor.MiddleLeft, true);
        }

        public void Show(bool on) { gameObject.SetActive(on); if (on) { T = 0; Refresh(); } }

        void Refresh()
        {
            var c = game != null ? game.Campaign : null; if (c == null) return;
            int lvl = c.Save.Level; int seed = game.ChosenSeed;
            var next = game.NextRaidPreview();   // Foundry 6a review M6: an op step plays its own seed at the op's alert
            if (next.HasValue) { seed = next.Value.seed; lvl = next.Value.level; }
            var p = LevelPlan.For(seed, lvl);
            Fill(lvl, p, next.HasValue && next.Value.what != null ? OpTitle(c.Progress) : null);
        }

        /// The splash's head for an op step (release pass 2026-11-18: First Light said LEVEL 1 OF 5): FIRST LIGHT, or the op's name and step.
        /// Null outside an op (the dev climb keeps LEVEL n OF 5).
        public static string OpTitle(OpProgress p)
        {
            if (p == null) return null;
            if (p.InOp) { var op = Ops.Get(p.Op); string n = OpFlow.OpName(p.Op).ToUpperInvariant(); return op != null && op.Route.Length > 1 ? $"{n} · STEP {p.Step + 1} OF {op.Route.Length}" : n; }
            return p.IsDone(Ops.FirstLight) ? null : OpFlow.OpName(Ops.FirstLight).ToUpperInvariant();
        }

        /// Letters the splash for a level and its plan.
        public void Fill(int lvl, LevelPlan p, string title = null)
        {
            var tex = Panel(lvl);
            panel.texture = tex; panel.color = tex != null ? Color.white : new Color(0, 0, 0, 0);
            if (tex != null) fit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
            Level.text = title ?? $"ALERT {lvl} OF {Districts.Length}";
            District.text = DistrictName(lvl).ToUpperInvariant();
            Contract.text = p != null ? LevelPlan.Name(p.Contract) : "None";
            Condition.text = p != null ? LevelPlan.Name(p.Condition) : "None";
            Job.text = TipText.BriefingLine;
        }

        void Update()
        {
            if (game == null || game.Phase != Phase.Splash) return;
            T += Time.unscaledDeltaTime;
            var k = Keyboard.current; var m = Mouse.current;
            bool key = (k != null && k.anyKey.wasPressedThisFrame && !k.escapeKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
            if (Next(T, key) == Step.Drop) game.DropIn();
        }
    }
}
