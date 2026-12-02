using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // The drop splash (ASSET-055, kr0 2026-11-21 10:04Z "build the splash"): DROP IN plays the district's animated drop for Hold seconds
    // (unscaled): the empty plate in the dark with its lamps lit, the Breaker falls in (stretch, afterimages, shadow), the impact (squash
    // spring, the painted dust bursting from the feet, puffs and chips, plate shake, white and lens flash, the darkness cut away), the canon
    // painting back under it after the landing, then the cream frame, the op line, the district's name, the MISSION card (kr0 2026-12-01: mission info where the contract was, GDD-D236), the condition and twist
    // cards, the one-line job for the mission type and DROP IN · <MISSION> with its skip bar. Every beat comes from the scene's sequence.json
    // (Art/Splash/<scene>, through Resources/Ui/Splash/Scenes/<scene>.asset): Undercity r10 underpass, Foundry Belt r12 smelter-row (Convoy,
    // Uplink raid) and freight-yard (Sabotage). Reduced effects: no shake, flash or afterimages; the layers just fade. Any key after SkipAfter
    // shows the end state and drops in (HlGame.DropIn writes the in-raid mark, as before; nothing is written here); Esc goes back to the garage
    // (HlGame.MenuInput). Nothing here blocks input. Solo only: co-op starts from the lobby.
    public sealed class DropSplash : MonoBehaviour
    {
        // The old per-level place names; only the pause screen's "LEVEL n · place" still reads them (the splash names the district).
        public static readonly string[] Districts = { "Underpass", "Freight Yard", "Smelter Row", "Glass Quarter", "Terminus Yard" };
        // The animated scenes per district (Art/Splash): the Undercity plays the underpass (r10, kr0 kept it 2026-11-21); the Foundry Belt the
        // smelter row and the freight yard (r12). Planned districts have none and show the Undercity's.
        public static readonly string[] UndercityPanels = { "underpass" };
        public static readonly string[] FoundryPanels = { "smelter-row", "freight-yard" };
        public const float Hold = 2.5f, SkipAfter = 1f;

        HlGame game; RectTransform ui; Image barFill; string loaded;
        public Text Level { get; private set; }                     // the op line (OP 1 · FIRST LIGHT · LIBERATION)
        public Text District { get; private set; }                  // the district's name, huge
        public Text Mission { get; private set; }                   // the MISSION card: the mission type, and its line (kr0 2026-12-01)
        public Text MissionLine { get; private set; }
        public Text Condition { get; private set; }
        public Text Twist { get; private set; }
        /// The cards' header and line texts (GDD-D185 (6)): each card shows its modifier's name and what it does.
        public Text ConditionLine { get; private set; }
        public Text TwistLine { get; private set; }
        /// The twist card is hidden on a Convoy or a Sabotage (SplashWords.TwistShown).
        public bool TwistShown => LayerNodes[5] != null && LayerNodes[5].gameObject.activeSelf;
        public bool ConditionShown => LayerNodes[4] != null && LayerNodes[4].gameObject.activeSelf;
        public Text Job { get; private set; }                       // the one-line job for the mission type
        public Text DropLabel { get; private set; }                 // DROP IN · <MISSION>
        public RectTransform Root { get; private set; }
        public SplashStage Picture { get; private set; }
        public SplashFrame Frame { get; private set; }
        public float T { get; private set; }
        /// The UI layers by SplashPlayer.Layers index (frame, op, name, card1..3, job, drop).
        public readonly RectTransform[] LayerNodes = new RectTransform[8];
        readonly CanvasGroup[] layerGroups = new CanvasGroup[8]; readonly Vector2[] layerAt = new Vector2[8];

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

        /// The scene for a raid: the Foundry Belt's by mission type (Sabotage the freight yard, Convoy and the Uplink raid the smelter row, as
        /// the r12 animatics); the Undercity's underpass for everything else (First Light, no op).
        public static string PanelName(OpStamp s, int seed)
        {
            var set = PanelsOf(DistrictOf(s));
            if (set == FoundryPanels) return s.Kind == StepKind.Strike ? "freight-yard" : "smelter-row";
            return set[((seed % set.Length) + set.Length) % set.Length];
        }

        /// The scene's layers through its refs asset (null when the asset is missing).
        public static SplashScene Scene(string name) => SplashScene.Get(name);

        public enum Step { Wait, Drop }
        /// The splash's clock: drop at Hold seconds, or on a key once SkipAfter has passed.
        public static Step Next(float t, bool key) => t >= Hold || (key && t >= SkipAfter) ? Step.Drop : Step.Wait;

        static readonly Color Amber = PInk.Hex("ffb340"), Teal = PInk.Hex("0e8fa6");
        public static readonly Color OpLineAmber = Amber;   // the city map's amber (CityMapScreen), the op line

        void Build()
        {
            Root = HlUi.Node(transform, "Splash");
            HlUi.Img(Root, "Ink", null, HlUi.Ink0, Vector2.zero, new Vector2(6000, 4000), new Vector2(0.5f, 0.5f));
            ui = HlUi.Node(Root, "Ui"); ui.anchorMin = ui.anchorMax = ui.pivot = new Vector2(0.5f, 0.5f); ui.sizeDelta = new Vector2(SplashStage.W, SplashStage.H);
            // frame: 26 px of paper inside an 8 px ink line (r8 cream frame)
            var frame = Layer(0, 0, 0, SplashStage.W, SplashStage.H, new Vector2(0.5f, 0.5f));
            Edge(frame, HlUi.Paper, 0f, 26f); Edge(frame, HlUi.Ink0, 26f, 8f);
            var op = Layer(1, 80, 56, 1700, 60, new Vector2(0.5f, 0.5f));
            Level = Words(op, "", 48, Amber, 0, 0, 1700, 60, TextAnchor.UpperLeft, true, 3f);
            var nm = Layer(2, 80, 104, 1700, 190, new Vector2(0f, 0.4f));   // the sequence's pivot (0, 60% down)
            District = Words(nm, "", 196, Color.white, 0, 0, 1700, 190, TextAnchor.UpperLeft, true, 3f);
            District.lineSpacing = 0.92f;
            var sh = District.gameObject.AddComponent<Shadow>(); sh.effectColor = HlUi.Ink0; sh.effectDistance = new Vector2(5f, -5f);
            Mission = Card(3, 84, 560, CardW, 120, false, Loc.T("sp.mission"), PInk.Pink, out _, out var mln); MissionLine = mln;   // card1, where the contract was (GDD-D236)
            Condition = Card(4, 96, 694, CardW, 130, true, "CONDITION", Amber, out _, out var dln); ConditionLine = dln;
            Twist = Card(5, 84, 830, CardW, 130, false, "TWIST", Teal, out _, out var tln); TwistLine = tln;
            var job = Layer(6, 90, 990, 1400, 50, new Vector2(0.5f, 0.5f));
            Job = Words(job, TipText.BriefingLine, 38, Color.white, 0, 0, 1400, 50, TextAnchor.UpperLeft, true, 2.5f);
            var drop = Layer(7, 1440, 900, 440, 80, new Vector2(0.5f, 0.5f));
            DropLabel = Words(drop, SplashWords.DropIn, 30, Color.white, 0, 0, 440, 40, TextAnchor.UpperRight, true, 2.5f);
            var barBox = SplashStage.Place(drop, "Bar", 0, 44, 440, 22, new Vector2(0.5f, 0.5f));
            Fill(barBox, HlUi.Ink0, 0, 0, 440, 22); Fill(barBox, Color.white, 4, 4, 432, 14);
            barFill = Fill(barBox, PInk.Pink, 4, 4, 432, 14); barFill.rectTransform.pivot = new Vector2(0f, 0.5f); barFill.rectTransform.anchoredPosition = new Vector2(4, -11);
        }

        RectTransform Layer(int i, float x, float y, float w, float h, Vector2 pivot)
        {
            var rt = SplashStage.Place(ui, SplashPlayer.Layers[i], x, y, w, h, pivot);
            LayerNodes[i] = rt; layerAt[i] = rt.anchoredPosition;
            layerGroups[i] = rt.gameObject.AddComponent<CanvasGroup>(); layerGroups[i].blocksRaycasts = false; layerGroups[i].interactable = false;
            return rt;
        }

        static Image Fill(Transform parent, Color c, float x, float y, float w, float h)
        {
            var i = SplashStage.Place(parent, "Fill", x, y, w, h, new Vector2(0.5f, 0.5f)).gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i;
        }

        static void Edge(RectTransform f, Color c, float inset, float width)
        {
            float w = SplashStage.W, h = SplashStage.H;
            Fill(f, c, inset, inset, w - 2 * inset, width); Fill(f, c, inset, h - inset - width, w - 2 * inset, width);
            Fill(f, c, inset, inset, width, h - 2 * inset); Fill(f, c, w - inset - width, inset, width, h - 2 * inset);
        }

        static Text Words(Transform parent, string s, int size, Color c, float x, float y, float w, float h, TextAnchor align, bool shout, float outline)
        {
            var t = HlUi.Label(parent, s, size, c, Vector2.zero, new Vector2(w, h), align, shout, outline);
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f); rt.anchoredPosition = new Vector2(x, -y);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        /// The cards' width: wide enough for one line of the modifier's text at the 2.5 s hold.
        public const float CardW = 720f;

        Text Card(int i, float x, float y, float w, float h, bool dark, string head, Color headColor, out Text headText, out Text line)
        {
            var node = Layer(i, x, y, w, h, new Vector2(0.5f, 0.5f));
            var bg = HlUi.Img(node, "Card", HlUi.Panel, dark ? HlUi.Dark : HlUi.Paper, Vector2.zero, new Vector2(w, h), new Vector2(0.5f, 0.5f));
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one; bg.rectTransform.sizeDelta = Vector2.zero; bg.rectTransform.anchoredPosition = Vector2.zero;
            headText = Words(node, head, 26, headColor, 20, 4, w - 40, 32, TextAnchor.UpperLeft, true, 0f);
            var name = Words(node, "", 38, dark ? HlUi.Paper : HlUi.Ink0, 20, 34, w - 40, 44, TextAnchor.UpperLeft, false, 0f);
            line = Words(node, "", 24, dark ? HlUi.Paper : HlUi.Ink0, 20, 74, w - 40, Mathf.Max(30f, h - 80f), TextAnchor.UpperLeft, false, 0f);   // QA 2026-12-02: two wrapped lines stay inside the card
            line.horizontalOverflow = HorizontalWrapMode.Wrap; line.verticalOverflow = VerticalWrapMode.Truncate; line.resizeTextForBestFit = true; line.resizeTextMinSize = 12; line.resizeTextMaxSize = 24;
            return name;
        }

        public void Show(bool on) { CoopLocked = false; gameObject.SetActive(on); if (on) { T = 0; Refresh(); Apply(); } }

        void Refresh()
        {
            var c = game != null ? game.Campaign : null; if (c == null) return;
            int lvl = c.Save.Level; int seed = game.ChosenSeed;
            var next = game.NextRaidPreview();   // Foundry 6a review M6: an op step plays its own seed at the op's alert
            if (next.HasValue) { seed = next.Value.seed; lvl = next.Value.level; }
            var s = next.HasValue && next.Value.what != null ? game.NextRaidStamp() : OpStamp.None;
            var run = game.GetComponent<HlRunner>();
            var rules = run != null ? run.Rules : null;
            Fill(s, seed, game.NextRaidPlan() ?? LevelPlan.For(seed, lvl), SplashWords.UplinkBoss(rules, OpFlow.SpecFor(s)), rules);   // GDD-D185: the op step's own roll, exactly what drops
        }

        /// The amber line over the district (ASSET-055 r7, kr0 2026-11-20 21:57Z: no step count): the op, its name when it has its own
        /// (FIRST LIGHT) and the mission type: "OP 1 · FIRST LIGHT · LIBERATION", "OP 1 · UPLINK RAID", "OP 2 · CONVOY", "OP 2 · SABOTAGE". No alert and no level
        /// (the alert rises over time on its own meter). Outside an op (the dev climb, a co-op climb room): empty, the district alone.
        public static string OpLine(OpStamp s)
        {
            var op = s.IsOp ? Ops.Get(s.OpId) : null;
            if (op == null) return "";
            string line = $"OP {s.OpId}";
            // kr0 2026-12-01 (7c982cdf, 933941eb): the splash names the mission that drops (op 1's Liberation), not First Light, the optional onboarding
            return line + " · " + PlayerWords.MissionKindCaps(s.Kind);
        }

        /// Letters the splash for a raid (its op stamp and seed) and its plan, and loads its scene.
        public void Fill(OpStamp s, int seed, LevelPlan p, BossKind boss = BossKind.Juggernaut, RulesProfile rules = null)
        {
            Load(PanelName(s, seed));
            Level.text = OpLine(s);
            District.text = Title(s);
            var kind = s.IsOp ? s.Kind : StepKind.Uplink;
            Mission.text = SplashWords.MissionName(s); MissionLine.text = SplashWords.MissionInfo(kind, boss);
            Condition.text = p != null ? LevelPlan.Name(p.Condition) : "None";
            Twist.text = p != null ? SplashWords.TwistName(p.Twist) : "None";
            ConditionLine.text = SplashWords.ConditionLine(p, s.IsOp ? s.Kind : StepKind.Uplink);
            TwistLine.text = SplashWords.TwistLine(p);
            LayerNodes[4].gameObject.SetActive(SplashWords.ConditionShown(p));   // GDD-D215: no condition, no card
            LayerNodes[5].gameObject.SetActive(SplashWords.TwistShown(s.IsOp ? s.Kind : StepKind.Uplink, p));   // GDD-D185 (2): a Convoy or a Sabotage has no twist
            Job.text = SplashWords.Job(s.IsOp ? s.Kind : StepKind.Uplink, boss);
            DropLabel.text = SplashWords.DropButton(s);
        }

        /// Builds the picture for a scene (once per scene change; a missing asset falls back to the underpass).
        public void Load(string scene)
        {
            if (scene == loaded && Picture != null) return;
            var sc = Scene(scene); if (sc == null || sc.Seq == null) { scene = UndercityPanels[0]; sc = Scene(scene); }
            Picture?.Destroy();
            Picture = SplashStage.Build(Root, sc); Picture.Stage.SetSiblingIndex(1);   // over the ink, under the UI layers
            loaded = scene;
        }

        /// Poses the picture and the UI for the current T.
        public void Apply()
        {
            var q = Picture != null ? Picture.Seq : null; if (q == null) return;
            var f = SplashPlayer.At(q, T, FeelSettings.Reduced); Frame = f;
            var size = Root.rect.size; float cover = Mathf.Max(size.x / SplashStage.W, size.y / SplashStage.H); if (!(cover > 0f)) cover = 1f;
            Picture.Apply(f, cover);
            for (int i = 0; i < LayerNodes.Length; i++)
            {
                var n = LayerNodes[i]; var p = f.Ui[i];
                n.anchoredPosition = layerAt[i] + new Vector2(p.X, -p.Y);
                n.localRotation = Quaternion.Euler(0f, 0f, -p.Rot);
                n.localScale = new Vector3(p.Scale, p.Scale, 1f);
                layerGroups[i].alpha = p.Opacity;
            }
            barFill.rectTransform.sizeDelta = new Vector2(432f * f.Bar, 14f);
        }

        /// Sets the clock (the tests and the capture tool pose a moment of the sequence).
        public void Seek(float t) { T = Mathf.Max(0f, t); Apply(); }

        /// Any key after SkipAfter: the end state, then the drop.
        public void SkipToEnd() { T = Mathf.Max(T, Hold); Apply(); }

        // ---- the co-op drop (GDD-D232 (4), slice D fix pass S2): every machine shows the room's step locked through the countdown; no key
        // drops (that is the room's countdown), Esc takes the vote back on the map. The label says DROPPING IN n, then DEPLOYING until the raid.

        /// The splash is the room's countdown, not a solo drop: keys do nothing here.
        public bool CoopLocked { get; private set; }
        /// Shows the room's step over the shared map's black (no plan: the host's roll rides the Start, so no condition or twist card).
        public void ShowCoop(OpStamp s, int seed, BossKind boss)
        {
            CoopLocked = true; gameObject.SetActive(true); T = 0;
            Fill(s, seed, null, boss); Apply();
        }
        public void HideCoop() { if (!CoopLocked) return; CoopLocked = false; gameObject.SetActive(false); }
        /// The co-op label under the mission (DROPPING IN n, DEPLOYING).
        public void SetCoopLabel(string t) { if (DropLabel.text != t) DropLabel.text = t; }

        void Update()
        {
            if (CoopLocked) { T += Time.unscaledDeltaTime; Apply(); return; }   // locked: the room's countdown decides, never a key
            if (game == null || game.Phase != Phase.Splash) return;
            T += Time.unscaledDeltaTime;
            var k = Keyboard.current; var m = Mouse.current;
            bool key = !Metr0niks.Feedback.FeedbackModal.OwnsKeys && (k != null && k.anyKey.wasPressedThisFrame && !k.escapeKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
            if (Next(T, key) == Step.Drop) { SkipToEnd(); game.DropIn(); return; }
            Apply();
        }
    }
}
