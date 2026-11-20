using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // The drop splash (ASSET-053 panels, ASSET-055 b without the route map; kr0 2026-11-03 "briefing A, drop splash"): it replaces the
    // mission briefing. DROP IN shows the district's comic panel full-bleed, the op line (ASSET-055 r5, kr0 2026-11-20: "OP 2 · STEP 3 OF 5 ·
    // SABOTAGE"; no alert number, the alert rises over time on its own meter, kr0 2026-11-20) and the district's real name huge top-left (UNDERCITY, FOUNDRY BELT), the contract and
    // the condition as two stickers and the one-line job under them; after Hold seconds (unscaled) or any key after SkipAfter, HlGame.DropIn runs (it writes the in-raid
    // mark, as before; nothing is written here). Esc goes back to the garage (HlGame.MenuInput). Solo only: co-op starts from the lobby.
    public sealed class DropSplash : MonoBehaviour
    {
        // The old per-level place names; only the pause screen's "LEVEL n · place" still reads them (the splash names the district).
        public static readonly string[] Districts = { "Underpass", "Freight Yard", "Smelter Row", "Glass Quarter", "Terminus Yard" };
        // The comic panels per district in the game (Resources/Ui/Splash, the kept ASSET-053 panels; ASSET-055 r5). Planned districts have none
        // (glass-quarter is not used); a district without panels shows the Undercity's.
        public static readonly string[] UndercityPanels = { "underpass", "terminus-yard" };
        public static readonly string[] FoundryPanels = { "smelter-row", "freight-yard" };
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

        /// The district the raid plays in: the op's (OpFlow.DistrictPlayed), or the Undercity outside an op (the dev climb, a co-op climb room).
        public static DistrictId DistrictOf(OpStamp s) { var op = s.IsOp ? Ops.Get(s.OpId) : null; return op != null ? OpFlow.DistrictPlayed(op.District) : DistrictId.Undercity; }

        /// The huge title: the district's real name in caps (UNDERCITY, FOUNDRY BELT).
        public static string Title(OpStamp s) => OpFlow.Name(DistrictOf(s)).ToUpperInvariant();

        public static string[] PanelsOf(DistrictId d) => d == DistrictId.FoundryBelt ? FoundryPanels : UndercityPanels;

        /// The panel for a raid: the district's panels in turn along the op's raid steps (Foundry Belt: Convoy smelter-row, Sabotage freight-yard,
        /// Uplink raid smelter-row); an op with one raid (First Light) or no op picks by the seed, so a retry of the same step keeps its panel.
        public static string PanelName(OpStamp s, int seed)
        {
            var set = PanelsOf(DistrictOf(s)); var op = s.IsOp ? Ops.Get(s.OpId) : null;
            int raids = 0, before = 0;
            if (op != null) for (int i = 0; i < op.Route.Length; i++) if (Ops.IsRaid(op.Route[i])) { raids++; if (i < s.Step) before++; }
            int pick = raids > 1 ? before : seed;
            return set[((pick % set.Length) + set.Length) % set.Length];
        }

        public static Texture2D Panel(string name) => Resources.Load<Texture2D>("Ui/Splash/" + name);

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
            // ASSET-055 r5: the op line in amber over the district's name; both shrink to fit their box (OP 2 · STEP 5 OF 5 · UPLINK RAID, FOUNDRY BELT).
            Level = Fit(HlUi.Label(Root, "", 52, OpLineAmber, new Vector2(-200, 440), new Vector2(1500, 70), TextAnchor.MiddleLeft, true, 3f), 30);
            District = Fit(HlUi.Label(Root, "", 170, HlUi.Paper, new Vector2(-200, 320), new Vector2(1500, 200), TextAnchor.MiddleLeft, true, 6f), 96);
            Contract = Sticker(new Vector2(-520, -350), -3f, "CONTRACT");
            Condition = Sticker(new Vector2(60, -360), 2.5f, "CONDITION");
            Job = HlUi.Label(Root, TipText.BriefingLine, 36, HlUi.Paper, new Vector2(-230, -488), new Vector2(1420, 56), TextAnchor.MiddleLeft, false, 2.5f);
        }

        public static readonly Color OpLineAmber = PInk.Hex("ffb340");   // the city map's amber (CityMapScreen), the r5 mockups' op line
        static Text Fit(Text t, int min) { t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; return t; }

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
            var s = next.HasValue && next.Value.what != null ? game.NextRaidStamp() : OpStamp.None;
            Fill(s, seed, LevelPlan.For(seed, lvl));
        }

        /// The amber line over the district (ASSET-055 r5, GDD glossary): the op, its name when it has its own (FIRST LIGHT), the step on a route
        /// of more than one and the mission type: "OP 1 · FIRST LIGHT · UPLINK RAID", "OP 2 · STEP 3 OF 5 · SABOTAGE". No alert and no level: the
        /// alert rises over time on its own meter (kr0 2026-11-20). Outside an op (the dev climb, a co-op climb room): empty, the district alone.
        public static string OpLine(OpStamp s)
        {
            var op = s.IsOp ? Ops.Get(s.OpId) : null;
            if (op == null) return "";
            string line = $"OP {s.OpId}";
            string name = OpFlow.OpName(s.OpId);
            if (name != OpFlow.Name(op.District)) line += " · " + name.ToUpperInvariant();   // the Foundry op has no name of its own: the title already says it
            if (op.Route.Length > 1) line += $" · STEP {s.Step + 1} OF {op.Route.Length}";
            return line + " · " + PlayerWords.MissionKindCaps(s.Kind);
        }

        /// Letters the splash for a raid (its op stamp and seed) and its plan.
        public void Fill(OpStamp s, int seed, LevelPlan p)
        {
            var tex = Panel(PanelName(s, seed));
            panel.texture = tex; panel.color = tex != null ? Color.white : new Color(0, 0, 0, 0);
            if (tex != null) fit.aspectRatio = tex.width / (float)Mathf.Max(1, tex.height);
            Level.text = OpLine(s);
            District.text = Title(s);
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
