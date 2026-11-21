using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The city map (slice 6b; campaign spec sections 2 to 4; canon art/ui/canon/campaign-map-{topdown,tilted}-v1-*.jpg, mockup
    // research/2026-11-16-campaign-map-city/city.html). One uGUI screen, built with HlUi like GarageScreen: the whole city as a holo wire
    // map, six district blocks in their places, state coloured (Krew-held pink, open cyan, locked grey), a State beacon on every node the
    // Krew does not hold (red blink) and Krew pink rings on the ones it does, and on the right the selected op's route card with its
    // steps as chips and what the node gives. The tilt is a projection of the same rects, as the mockup's iso() does. Rules stay in
    // Core and HlGame.Ops: this view reads Campaign.Progress and calls PickOp / LeaveCurrentOp.
    // Keys: T tilt, + and - zoom, 1 to 6 pick a district, Esc back to the garage (HlGame).
    public sealed class CityMapScreen : MonoBehaviour
    {
        public enum NodeState { Locked, Open, Done }

        // ---- the map's data (design-unit map coordinates from the mockup's OPS and DARK tables; view data, not rules)

        static readonly float[][] Rects =   // x0, y0, x1, y1 by op id
        {
            null,
            new[] { 110f, 520f, 340f, 720f }, new[] { 660f, 520f, 900f, 760f }, new[] { 380f, 500f, 600f, 700f },
            new[] { 130f, 200f, 350f, 420f }, new[] { 640f, 150f, 860f, 340f }, new[] { 380f, 200f, 620f, 380f },
        };
        static readonly float[][] Heights = { null, new[] { 8f, 22f }, new[] { 10f, 44f }, new[] { 10f, 26f }, new[] { 40f, 90f }, new[] { 60f, 130f }, new[] { 40f, 100f } };
        static readonly float[][] Dark =
        {
            new[] { 130f, 20f, 420f, 170f }, new[] { 450f, 20f, 620f, 170f }, new[] { 880f, 60f, 990f, 330f }, new[] { 920f, 400f, 990f, 740f },
            new[] { 10f, 200f, 100f, 700f }, new[] { 130f, 740f, 620f, 790f }, new[] { 370f, 430f, 630f, 480f },
        };
        static readonly string[] Tags = { null, "under the viaducts", "furnaces and slag", "under the El", "megablocks", "corporate spires", "the State's centre" };
        static readonly string[] Rule =
        {
            null, "Deck spans everywhere: collapses are cheap.", "Furnace draft; steam jets; slag.", "Extra pods; enemies steal them.",
            "A sniper on every block.", "Megacorp drones fire in pairs.", "Every rule above.",
        };
        static readonly string[][] Gives =
        {
            null,
            new[] { "The garage and the city map", "Breaker with its starter kit; the Foundry Belt and Night Bazaar open." },
            new[] { "Longshot · COMING SOON", "A new frame and its Scope cannon, once frames are built. The tree and mods open." },   // kr0, Review Desk 2026-11-20 (q-longshot-promise): no promise the garage refuses
            new[] { "Tree tier 2", "A second pick on every frame's tree." },
            new[] { "Tree tier 3", "The third and last pick." },
            new[] { "Alternate signature moves", "One more choice of move per frame." },
            new[] { "The finale", "The State hits back: hold the Uplinks." },
        };

        /// The district block of op id in map space (x, y, width, height).
        public static Rect MapRect(int id) { var r = Rects[id]; return new Rect(r[0], r[1], r[2] - r[0], r[3] - r[1]); }
        /// The district's centre in map space (where its beacon stands).
        public static Vector2 MapPos(int id) => MapRect(id).center;
        public static string GivesTitle(int id) => Gives[id][0];
        public static string GivesText(int id) => Gives[id][1];
        public static string RuleText(int id) => Rule[id];
        public static string BossName(OpBoss b) => b == OpBoss.Juggernaut ? "Juggernaut" : b == OpBoss.SniperTeam ? "Sniper team" : b == OpBoss.SniperTeamLarge ? "Bigger sniper team" : "Sniper team and Juggernaut";

        public static NodeState StateOf(OpProgress p, int id) => p == null ? (id == Ops.FirstLight ? NodeState.Open : NodeState.Locked) : p.IsDone(id) ? NodeState.Done : p.IsUnlocked(id) ? NodeState.Open : NodeState.Locked;
        public static string StateWord(NodeState s) => s == NodeState.Done ? "KREW-HELD" : s == NodeState.Open ? "OPEN" : "LOCKED";

        // ---- the projection (the mockup's iso(): top-down is a scaled plan, tilted an isometric view with heights in z)

        public const float TopScale = 0.9f, TiltScale = 0.98f;
        public static Vector2 Project(float x, float y, float z, bool tilted, float zoom)
        {
            if (!tilted) return new Vector2((x - 500f) * TopScale * zoom, -(y - 500f) * TopScale * zoom);
            float k = TiltScale * zoom;
            return new Vector2((x - y) * 0.7f * k, (-(x + y - 1000f) * 0.285f + z) * k);
        }

        // ---- the screen layout, in the 1920 x 1080 reference (canvas centre is 0, 0); the test checks every element against it
        static readonly Vector2 MapCentre = new Vector2(-250, -20), MapSize = new Vector2(1420, 1000);
        static readonly Vector2 CardCentre = new Vector2(700, -20), CardSize = new Vector2(480, 1000);

        // The plain beacon colours: the State's red, the Krew's pink (canon art).
        static readonly Color StateRed = PInk.Hex("ff3b3b"), KrewPink = PInk.Pink, OpenCyan = PInk.Hex("38e1ff"), LockedGrey = PInk.Hex("5d6e75"), DarkBlock = PInk.Hex("1d4c5a");
        static readonly Color TextLight = PInk.Hex("e8fbff"), TextBody = PInk.Hex("9fe0ee"), Amber = PInk.Hex("ffb340");

        HlGame game;
        public bool Tilted { get; private set; }
        public int ZoomStep { get; private set; }
        public float Zoom => 1f + 0.2f * ZoomStep;
        public int Selected { get; private set; }
        string msg = "";
        public const int ZoomMin = -2, ZoomMax = 5;

        MapGraphic map, pulse;
        RectTransform mapRt;
        sealed class Node { public RectTransform Hit, Beacon, Lock; public Text Label; public Image Dot, Ring1, Ring2; public NodeState State; }
        readonly Node[] nodes = new Node[Ops.Count + 1];
        public Text Title { get; private set; }
        public Text Sub { get; private set; }
        public Text BossLine { get; private set; }
        public Text RuleLine { get; private set; }
        public Text GivesHead { get; private set; }
        public Text GivesBody { get; private set; }
        public Text Note { get; private set; }
        public Text Msg { get; private set; }
        public Text BankText { get; private set; }
        public Button StartButton { get; private set; }
        public Button LeaveButton { get; private set; }
        Button codeButton; Text startText; RectTransform startLock;
        /// A coming-soon op's button: gunmetal, not the pink that moves you on, with a grey lock (release pass 2026-11-18).
        public static readonly Color SoonGunmetal = PInk.Hex("3b4048"), LockGlyph = PInk.Hex("a8b0b8");
        public bool StartLockShown => startLock.gameObject.activeSelf;
        public Button TiltButton { get; private set; }
        public GameObject Default => StartButton.gameObject;
        readonly List<Image> chips = new List<Image>();
        readonly List<Text> chipTexts = new List<Text>();
        Text zoomText;

        public static CityMapScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlCityMap", 30); if (g != null) c.transform.SetParent(g.transform, false);   // the garage's order: one of them shows at a time
            var s = c.gameObject.AddComponent<CityMapScreen>(); s.game = g; s.Build();
            c.gameObject.SetActive(false);
            return s;
        }

        void Build()
        {
            var root = HlUi.Node(transform, "CityMap");
            HlUi.Img(root, "Plate", null, PInk.Hex("041217"), Vector2.zero, new Vector2(1920, 1080), new Vector2(0.5f, 0.5f));
            var vp = HlUi.Img(root, "Map", null, PInk.Hex("06181e"), MapCentre, MapSize, new Vector2(0.5f, 0.5f));
            mapRt = vp.rectTransform; vp.gameObject.AddComponent<RectMask2D>();
            map = NewGraphic(mapRt, "Wire"); pulse = NewGraphic(mapRt, "Pulse");
            for (int id = 1; id <= Ops.Count; id++) BuildNode(id);

            HlUi.Label(root, "CITY MAP", 54, TextLight, new Vector2(-700, 492), new Vector2(420, 60), TextAnchor.MiddleLeft, true, 2f);
            var bk = HlUi.Img(root, "Bank", HlUi.Panel, HlUi.Dark, new Vector2(330, 492), new Vector2(230, 52), new Vector2(0.5f, 0.5f));
            BankText = HlUi.Label(bk.rectTransform, "", 30, HlUi.Paper, Vector2.zero, new Vector2(210, 48), TextAnchor.MiddleCenter, true);
            BuildCrack(root);

            TiltButton = HlUi.Button(root, "TILT (T)", new Vector2(-850, -492), new Vector2(170, 44), HlUi.Paper, () => ToggleTilt(), 20, false);
            HlUi.Button(root, "-", new Vector2(-740, -492), new Vector2(56, 44), HlUi.Paper, () => ZoomBy(-1), 26, false);
            zoomText = HlUi.Label(root, "", 20, TextLight, new Vector2(-672, -492), new Vector2(60, 30), TextAnchor.MiddleCenter, false, 1f);
            HlUi.Button(root, "+", new Vector2(-610, -492), new Vector2(56, 44), HlUi.Paper, () => ZoomBy(1), 26, false);
            HlUi.Button(root, "BACK TO GARAGE", new Vector2(-420, -492), new Vector2(280, 44), HlUi.Paper, () => { if (game != null) game.ShowGarage(); }, 20, false);
            HlUi.Label(root, "T tilt   +/- zoom   1-6 pick   Esc garage", 18, TextBody, new Vector2(60, -492), new Vector2(500, 28), TextAnchor.MiddleCenter, false, 1f);

            BuildCard(root);
        }

        // GDD-D158 (juicer 2026-11-21; was GDD-D154's campaign meter): the op in progress's Crackdown by the bank: a dark plate, CRACKDOWN · TIER n in State red and a thin red bar
        // to the next tier (HlTune.CrackTierShare), the HUD strip's colours, so the meter the next mission starts at reads before the pick. Static.
        public const float CrackW = 340f, CrackH = 52f, CrackBarH = 8f;
        public static readonly Vector2 CrackAt = new Vector2(700, 492);
        public Text CrackText { get; private set; }
        public Image CrackFill { get; private set; }

        void BuildCrack(Transform root)
        {
            crackPlate = HlUi.Img(root, "Crackdown", HlUi.Panel, CrackdownStrip.Plate, CrackAt, new Vector2(CrackW, CrackH), new Vector2(0.5f, 0.5f));
            var plate = crackPlate.rectTransform;
            CrackText = HlUi.Label(plate, "", 24, CrackdownStrip.Red, new Vector2(0, 7), new Vector2(CrackW - 20, 34), TextAnchor.MiddleCenter, true, 1f);
            CrackText.resizeTextForBestFit = true; CrackText.resizeTextMinSize = 16; CrackText.resizeTextMaxSize = 24;
            var track = HlUi.Img(plate, "Track", null, CrackdownStrip.Dim, new Vector2(0, -15), new Vector2(CrackW - 24, CrackBarH), new Vector2(0.5f, 0.5f));
            var f = HlUi.Img(track.rectTransform, "Fill", null, CrackdownStrip.Red, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            { var r = f.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; }
            f.sprite = HlUi.Fill; f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillAmount = 0f;
            CrackFill = f;
        }

        Image crackPlate;
        /// <summary>True while the op meter shows (an op is in progress).</summary>
        public bool CrackShown => crackPlate != null && crackPlate.gameObject.activeSelf;
        /// <summary>GDD-D158: the plate's line for the op in progress, "OP 2 · CRACKDOWN · TIER 3".</summary>
        public static string CrackLine(int op, int pts) => $"OP {op} · {CrackdownStrip.CampaignLine(pts)}";

        // GDD-D158: the meter belongs to the op in progress; with none (between ops) the plate is hidden. Tier 5+ wears the HUD's hard plate.
        void FillCrack(OpProgress p)
        {
            bool on = p != null && p.InOp;
            if (crackPlate.gameObject.activeSelf != on) crackPlate.gameObject.SetActive(on);
            if (!on) return;
            CrackText.text = CrackLine(p.Op, p.Crack);
            CrackFill.fillAmount = Hardlight.Sim.HlTune.CrackTierShare(p.Crack);
            crackPlate.color = CrackdownStrip.Hard(Hardlight.Sim.HlTune.CrackTierOf(p.Crack)) ? CrackdownStrip.HardPlate : CrackdownStrip.Plate;
        }

        static MapGraphic NewGraphic(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var g = go.AddComponent<MapGraphic>(); g.raycastTarget = false;
            return g;
        }

        void BuildNode(int id)
        {
            var n = nodes[id] = new Node();
            var hit = HlUi.Img(mapRt, "Node " + id, null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(100, 100), new Vector2(0.5f, 0.5f));
            hit.raycastTarget = true; n.Hit = hit.rectTransform;
            var b = hit.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;   // the keys 1 to 6 reach it; Tab stays on the screen's real buttons
            int cid = id; b.onClick.AddListener(() => ClickNode(cid));
            hit.gameObject.AddComponent<UiHoverTick>(); hit.gameObject.AddComponent<NodeHit>();
            n.Label = HlUi.Label(mapRt, "", 26, TextLight, Vector2.zero, new Vector2(240, 70), TextAnchor.MiddleCenter, true, 2f);
            var beacon = HlUi.Img(mapRt, "Beacon " + id, null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(48, 48), new Vector2(0.5f, 0.5f));
            n.Beacon = beacon.rectTransform;
            n.Ring1 = HlUi.Img(n.Beacon, "Ring", HlUi.Ring, KrewPink, Vector2.zero, new Vector2(40, 40), new Vector2(0.5f, 0.5f));
            n.Ring2 = HlUi.Img(n.Beacon, "Ring", HlUi.Ring, KrewPink, Vector2.zero, new Vector2(40, 40), new Vector2(0.5f, 0.5f));
            n.Dot = HlUi.Img(n.Beacon, "Dot", HlUi.Fill, StateRed, Vector2.zero, new Vector2(16, 16), new Vector2(0.5f, 0.5f));
            var lk = HlUi.Img(mapRt, "Lock " + id, HlUi.Panel, LockedGrey, Vector2.zero, new Vector2(28, 22), new Vector2(0.5f, 0.5f));
            n.Lock = lk.rectTransform;
            HlUi.Img(n.Lock, "Shackle", HlUi.Ring, LockedGrey, new Vector2(0, 16), new Vector2(20, 20), new Vector2(0.5f, 0.5f));
        }

        void BuildCard(Transform root)
        {
            var card = HlUi.Img(root, "Card", HlUi.Panel, PInk.Hex("0b2a33"), CardCentre, CardSize, new Vector2(0.5f, 0.5f)).rectTransform;
            Title = HlUi.Label(card, "", 44, TextLight, new Vector2(0, 446), new Vector2(440, 56), TextAnchor.MiddleCenter, true, 2f);
            Sub = HlUi.Label(card, "", 22, TextBody, new Vector2(0, 396), new Vector2(440, 56), TextAnchor.MiddleCenter);
            HlUi.Label(card, "ROUTE", 22, OpenCyan, new Vector2(-190, 340), new Vector2(120, 28), TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 6; i++)   // up to six steps, three to a row
            {
                var ch = HlUi.Img(card, "Chip " + i, HlUi.Panel, OpenCyan, new Vector2(-150 + (i % 3) * 150, 290 - (i / 3) * 52), new Vector2(140, 44), new Vector2(0.5f, 0.5f));
                chips.Add(ch);
                chipTexts.Add(HlUi.Label(ch.rectTransform, "", 17, PInk.Ink0, Vector2.zero, new Vector2(132, 40), TextAnchor.MiddleCenter));
            }
            BossLine = HlUi.Label(card, "", 22, TextLight, new Vector2(0, 168), new Vector2(440, 32), TextAnchor.MiddleLeft);
            RuleLine = HlUi.Label(card, "", 20, TextBody, new Vector2(0, 112), new Vector2(440, 64), TextAnchor.UpperLeft);
            HlUi.Label(card, "WHAT IT GIVES", 22, OpenCyan, new Vector2(-150, 48), new Vector2(200, 28), TextAnchor.MiddleLeft, true);
            GivesHead = HlUi.Label(card, "", 26, TextLight, new Vector2(0, 8), new Vector2(440, 36), TextAnchor.MiddleLeft, true);
            GivesBody = HlUi.Label(card, "", 20, TextBody, new Vector2(0, -46), new Vector2(440, 70), TextAnchor.UpperLeft);
            Note = HlUi.Label(card, "", 18, Amber, new Vector2(0, -130), new Vector2(440, 64), TextAnchor.UpperLeft);
            Msg = HlUi.Label(card, "", 20, KrewPink, new Vector2(0, -198), new Vector2(440, 50), TextAnchor.MiddleCenter);
            StartButton = HlUi.Button(card, "START", new Vector2(0, -300), new Vector2(400, 92), PInk.Pink, PressStartIgnoreResult, 40);
            startText = StartButton.GetComponentInChildren<Text>();
            { var cs = StartButton.colors; cs.disabledColor = new Color(0.9f, 0.9f, 0.9f, 1f); StartButton.colors = cs; }   // opaque when off: the pink focus outline must not show through a locked button
            { // the lock glyph on a coming-soon op's button (release pass 2026-11-18): a grey padlock left of LOCKED · COMING SOON
                var body = HlUi.Img(StartButton.transform, "Lock", HlUi.Panel, LockGlyph, new Vector2(-172, -4), new Vector2(30, 24), new Vector2(0.5f, 0.5f));
                HlUi.Img(body.rectTransform, "Shackle", HlUi.Ring, LockGlyph, new Vector2(0, 17), new Vector2(22, 22), new Vector2(0.5f, 0.5f));
                startLock = body.rectTransform; startLock.gameObject.SetActive(false);
            }
            codeButton = HlUi.Button(card, PlayerWords.SaveCodeCaps, new Vector2(0, -468), new Vector2(400, 44), HlUi.Paper, () => { if (game != null) { game.CopyResumeCode(); Msg.text = "Save code copied."; } }, 18, false);
            LeaveButton = HlUi.Button(card, "LEAVE OP", new Vector2(0, -400), new Vector2(440, 50), HlUi.Dark, () => PressLeave(), 18, false);
        }

        void PressStartIgnoreResult() { PressStart(); }

        // ---- what the screen shows

        public void Show(bool on)
        {
            if (on) { Selected = DefaultSelection(Progress); msg = ""; }
            gameObject.SetActive(on);
            if (on) Refresh();
        }

        OpProgress Progress => game != null && game.Campaign != null ? game.Campaign.Progress : null;

        /// The op the map opens on: the one in progress, else the lowest open op not yet taken, else the last one taken (op 1).
        public static int DefaultSelection(OpProgress p)
        {
            if (p == null) return Ops.FirstLight;
            if (p.InOp) return p.Op;
            for (int id = 1; id <= Ops.Count; id++) if (StateOf(p, id) == NodeState.Open) return id;
            return Ops.FirstLight;
        }

        public NodeState State(int id) => StateOf(Progress, id);

        public bool ToggleTilt() { Tilted = !Tilted; Rebuild(); return Tilted; }

        public void ZoomBy(int dir)
        {
            int z = Mathf.Clamp(ZoomStep + dir, ZoomMin, ZoomMax);
            if (z == ZoomStep) return;
            ZoomStep = z; Rebuild();
        }

        /// A click or key on a district: a locked one does nothing at all; an open or taken one becomes the selected op. True when the selection changed.
        public bool Select(int id)
        {
            if (Ops.Get(id) == null || State(id) == NodeState.Locked || id == Selected) return false;
            Selected = id; msg = ""; Refresh();
            return true;
        }

        void ClickNode(int id) { if (Select(id)) Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.Sfx.UiClick); }

        /// Whether the card's main button can be pressed now: the selected op is open or taken and no other op is in progress.
        public bool StartEnabled { get { var p = Progress; return p != null && State(Selected) != NodeState.Locked && !(p.InOp && p.Op != Selected) && (Ops.Startable(Selected) || (p.InOp && p.Op == Selected)) && !Viewless(Selected); } }

        /// Release gate (playtester run 2, finding 1): the op's rules are built but a step has no views (OpFlow.ViewsBuilt), so it cannot be started or resumed.
        static bool Viewless(int id) => Ops.Startable(id) && !OpFlow.Playable(id);

        public const string ComingSoonLabel = "LOCKED · COMING SOON";
        /// An open op whose raids are not built yet (Ops.Startable): it shows locked, in gunmetal, never as a live pink button.
        public static bool ComingSoon(OpProgress p, int id)
        {
            if (p == null || StateOf(p, id) == NodeState.Locked || (p.InOp && p.Op != id)) return false;   // another op in progress: its own gunmetal "OP N IN PROGRESS"
            return Viewless(id) || (!p.InOp && !Ops.Startable(id));
        }

        /// An open (not taken) district that this build cannot play: its node says COMING SOON in grey, never OPEN in cyan (run 2, finding 10).
        public static bool NodeSoon(OpProgress p, int id) => p != null && StateOf(p, id) == NodeState.Open && (!Ops.Startable(id) || Viewless(id));

        /// The word under a district's name.
        public static string NodeWord(OpProgress p, int id) => NodeSoon(p, id) ? "COMING SOON" : StateWord(StateOf(p, id));

        /// What the card's main button says.
        public static string StartLabel(OpProgress p, int id)
        {
            if (p == null || StateOf(p, id) == NodeState.Locked) return "LOCKED";
            if (p.InOp && p.Op != id) return $"OP {p.Op} IN PROGRESS";
            if (Viewless(id)) return ComingSoonLabel;   // release gate: no Convoy or Strike without its views, not even a resume
            if (p.InOp) return $"RESUME · STEP {p.Step + 1}";
            if (!Ops.Startable(id)) return ComingSoonLabel;   // kr0 2026-11-18: no stand-ins; the op starts when its kinds are built
            return p.IsDone(id) ? "SWEEP" : "START";
        }

        /// Press the card's main button: start, resume or Sweep the selected op. Null, or why not (also shown on the card).
        public string PressStart()
        {
            if (!StartEnabled) return "not available";
            var err = game.PickOp(Selected);
            if (err != null) { msg = err; Refresh(); }
            return err;
        }

        public string PressLeave()
        {
            var err = game.LeaveCurrentOp();
            msg = err ?? ""; Refresh();
            return err;
        }

        public string ChipText(int i) => chipTexts[i].text;
        public int ChipCount { get { int n = 0; foreach (var c in chips) if (c.gameObject.activeSelf) n++; return n; } }
        public RectTransform NodeRect(int id) => nodes[id].Hit;
        public RectTransform LabelRect(int id) => nodes[id].Label.rectTransform;
        public string NodeLabel(int id) => nodes[id].Label.text;
        /// True when the point (map-viewport space) is inside district id's drawn polygon: the tilted rhombi overlap in their boxes, so hits use this.
        public bool Contains(int id, Vector2 p) => NodeHit.PointInPoly(nodes[id].Hit.GetComponent<NodeHit>().Poly, p);
        public RectTransform LockRect(int id) => nodes[id].Lock;
        public NodeState ShownState(int id) => nodes[id].State;
        public int QuadCount => map.Quads.Count;
        public Color NodeColor(int id) => ColorOf(nodes[id].State);

        public void Refresh()
        {
            var p = Progress;
            if (Selected < 1 || Selected > Ops.Count) Selected = DefaultSelection(p);
            for (int id = 1; id <= Ops.Count; id++) nodes[id].State = StateOf(p, id);
            Rebuild();
            FillCard(p);
        }

        void FillCard(OpProgress p)
        {
            var op = Ops.Get(Selected); var st = State(Selected);
            BankText.text = game != null && game.Campaign != null ? $"BANK {game.Campaign.Save.Bank}" : "BANK 0";
            FillCrack(p);   // GDD-D158: the meter of the op in progress
            Title.text = OpFlow.OpName(Selected).ToUpperInvariant();
            bool current = p != null && p.InOp && p.Op == Selected;
            Sub.text = SubLine(p, Selected);
            for (int i = 0; i < chips.Count; i++)
            {
                bool on = i < op.Route.Length;
                chips[i].gameObject.SetActive(on);
                if (!on) continue;
                var k = op.Route[i]; bool rest = Ops.IsRestStop(k);
                chipTexts[i].text = $"{i + 1}  {StopFeel.RouteName(k)}";   // GDD-D153 (11): an Unknown step is "?" on the route
                chips[i].color = current && p.Step == i ? KrewPink : rest ? Amber : OpenCyan;
            }
            BossLine.text = $"BOSS: {BossName(op.Boss)}";
            RuleLine.text = Rule[Selected];
            GivesHead.text = Gives[Selected][0];
            GivesBody.text = Gives[Selected][1];
            Note.text = NoteFor(game != null ? game.Campaign : null, Selected);
            Msg.text = msg;
            HlUi.SetText(StartButton, StartLabel(p, Selected));
            StartButton.interactable = StartEnabled;
            bool soon = ComingSoon(p, Selected);
            StartButton.image.color = soon || !StartEnabled ? SoonGunmetal : PInk.Pink;   // a disabled button (another op in progress) is gunmetal too, never a live pink
            startText.fontSize = soon ? 30 : 40; startText.color = soon || !StartEnabled ? LockGlyph : Color.white;
            startLock.gameObject.SetActive(soon);
            LeaveButton.gameObject.SetActive(p != null && p.InOp);
            if (p != null && p.InOp) HlUi.SetText(LeaveButton, LeaveLabel(p.Op));
            HlUi.SetText(TiltButton, Tilted ? "TOP-DOWN (T)" : "TILT (T)");
            { var code = game != null ? game.ResumeCode() : null; codeButton.gameObject.SetActive(code != null); if (code != null) HlUi.SetText(codeButton, "COPY " + PlayerWords.SaveCodeCaps + " · " + HlGame.ShortCode(code)); }
            zoomText.text = $"x{Zoom:0.0}";
        }

        /// The card's two-line sub head (review 2026-11-18: the in-progress coming-soon card wrapped to three): the op, district and alert, then
        /// its state with the step in progress, or its state and tag.
        public static string SubLine(OpProgress p, int id)
        {
            var op = Ops.Get(id);
            bool current = p != null && p.InOp && p.Op == id;
            string second = current ? $"{(NodeSoon(p, id) || Viewless(id) ? "COMING SOON" : "IN PROGRESS")} · STEP {p.Step + 1} OF {op.Route.Length}" : $"{NodeWord(p, id)}  ·  {Tags[id]}";
            return $"OP {id} · {OpFlow.Name(op.District).ToUpperInvariant()} · ALERT {op.Alert}\n{second}";
        }

        /// The Leave button: what leaving keeps (Campaign.LeaveOp: banked scrap, unlocks and paid steps stay; the op restarts at step 1).
        public static string LeaveLabel(int op) => $"LEAVE OP {op} · keeps scrap, unlocks, paid steps";

        /// The small print under the card's story: Sweep pay, what is not built yet, or the op to leave first.
        public static string NoteFor(Campaign c, int id)
        {
            var op = Ops.Get(id); if (c == null || op == null) return "";
            var p = c.Progress; var parts = new List<string>();
            if (p != null && p.InOp && p.Op != id) parts.Add($"Leave op {p.Op} first (one op at a time).");
            if (p != null && p.IsDone(id)) parts.Add($"Sweep: replay for {Mathf.RoundToInt(c.Rules.SweepPay * 100f)}% scrap, no crate.");
            bool current = p != null && p.InOp && p.Op == id;
            var notBuilt = current ? null : OpFlow.NotBuiltLine(id);
            if (notBuilt != null) { parts.Add(char.ToUpperInvariant(notBuilt[0]) + notBuilt.Substring(1) + "."); parts.Add(OpFlow.NextOpsLine); }
            else if (Viewless(id)) parts.Add(OpFlow.ComingSoonLine(id) + (current ? ".\nLeave it (it restarts at step 1) or wait for the next build." : "."));
            return string.Join("\n", parts);
        }

        // ---- the drawing

        struct Box { public float X, Y, W, D, H; public int Op; }
        static List<Box> boxes;

        static float Rnd(float i) { double t = Math.Sin(i * 127.1 + 311.7) * 43758.5453; return (float)(t - Math.Floor(t)); }

        static List<Box> Boxes()
        {
            if (boxes != null) return boxes;
            var l = new List<Box>();
            for (int pi = 0; pi < Dark.Length; pi++)
            {
                var r = Dark[pi];
                for (float gx = r[0]; gx < r[2] - 10; gx += 34) for (float gy = r[1]; gy < r[3] - 10; gy += 34)
                    {
                        float v = Rnd(gx * 7 + gy * 3 + pi);
                        if (v < 0.72f) l.Add(new Box { X = gx + 4, Y = gy + 4, W = 22, D = 22, H = 8 + v * 30, Op = 0 });
                    }
            }
            for (int id = 1; id <= Ops.Count; id++)
            {
                var r = Rects[id]; var h = Heights[id];
                for (float gx = r[0]; gx < r[2] - 14; gx += 32) for (float gy = r[1]; gy < r[3] - 14; gy += 32)
                    {
                        float v = Rnd(gx * 5 + gy * 11 + id * 17);
                        if (v < 0.8f) l.Add(new Box { X = gx + 3, Y = gy + 3, W = id == 4 ? 26 : 24, D = 24, H = h[0] + v * (h[1] - h[0]), Op = id });
                    }
            }
            l.Sort((a, b) => (a.X + a.Y).CompareTo(b.X + b.Y));   // far to near, so a nearer block paints over a farther one
            return boxes = l;
        }

        static Color ColorOf(NodeState s) => s == NodeState.Done ? KrewPink : s == NodeState.Open ? OpenCyan : LockedGrey;
        static Color Sh(Color c, float k, float a) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), a);
        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        Vector2 P(float x, float y, float z = 0f) => Project(x, y, z, Tilted, Zoom);

        static void AddQuad(List<MapGraphic.Quad> l, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col) => l.Add(new MapGraphic.Quad { A = a, B = b, C = c, D = d, Col = col });
        static void Line(List<MapGraphic.Quad> l, Vector2 a, Vector2 b, float w, Color col)
        {
            var dir = b - a; if (dir.sqrMagnitude < 1e-6f) return;
            var n = new Vector2(-dir.y, dir.x).normalized * (w * 0.5f);
            AddQuad(l, a - n, a + n, b + n, b - n, col);
        }

        void Outline(List<MapGraphic.Quad> l, float[] r, float w, Color col)
        {
            var a = P(r[0], r[1]); var b = P(r[2], r[1]); var c = P(r[2], r[3]); var d = P(r[0], r[3]);
            Line(l, a, b, w, col); Line(l, b, c, w, col); Line(l, c, d, w, col); Line(l, d, a, w, col);
        }

        void Rebuild()
        {
            if (map == null) return;
            var q = map.Quads; q.Clear(); pulse.Quads.Clear();
            float z = Zoom;
            // the ground and its streets, rails and a highway
            AddQuad(q, P(0, 0), P(1000, 0), P(1000, 1000), P(0, 1000), PInk.Hex("06222a"));
            for (float v = 100; v < 1000; v += 100)
            {
                var col = A(PInk.Hex("0f4452"), 0.8f);
                Line(q, P(v, 0), P(v, 1000), 3f * z, col); Line(q, P(0, v), P(1000, v), 3f * z, col);
            }
            Outline(q, new[] { 0f, 0f, 1000f, 1000f }, 4f, PInk.Hex("1d7a8c"));
            var rail = A(OpenCyan, 0.55f);
            Line(q, P(0, 470, 6), P(1000, 470, 6), 3f * z, rail); Line(q, P(500, 0, 6), P(500, 1000, 6), 3f * z, rail);
            var amber = A(Amber, 0.6f); Vector2 hw0 = P(0, 860, 6), hw1 = P(400, 700, 6), hw2 = P(800, 430, 6), hw3 = P(1000, 380, 6);
            Line(q, hw0, hw1, 4f * z, amber); Line(q, hw1, hw2, 4f * z, amber); Line(q, hw2, hw3, 4f * z, amber);
            // each district's ground, tinted by its state, with its outline; the selected one is outlined white
            for (int id = 1; id <= Ops.Count; id++)
            {
                var r = Rects[id]; var st = nodes[id].State; bool soon = NodeSoon(Progress, id); var c = soon ? LockedGrey : ColorOf(st);
                AddQuad(q, P(r[0], r[1]), P(r[2], r[1]), P(r[2], r[3]), P(r[0], r[3]), A(c, st == NodeState.Locked ? 0.12f : 0.26f));
                Outline(q, r, id == Selected ? 6f : 2.5f, id == Selected ? Color.white : A(c, st == NodeState.Locked ? 0.6f : 1f));
                if (st == NodeState.Open && !soon) Outline(pulse.Quads, r, 9f, OpenCyan);   // only a playable open op pulses
            }
            // the blocks, far to near
            foreach (var b in Boxes()) DrawBox(q, b);
            // the beacons' spires, then the labels and hit areas
            for (int id = 1; id <= Ops.Count; id++)
            {
                var n = nodes[id]; var c = MapPos(id); bool done = n.State == NodeState.Done;
                float spire = Tilted ? (done ? 150f : 120f) : 0f;
                if (Tilted) Line(q, P(c.x, c.y, 0), P(c.x, c.y, spire), 3f * z, done ? KrewPink : A(StateRed, 0.8f));
                n.Beacon.anchoredPosition = P(c.x, c.y, spire);
                var rect = Rects[id];
                var corners = new[] { P(rect[0], rect[1]), P(rect[2], rect[1]), P(rect[2], rect[3]), P(rect[0], rect[3]) };
                Vector2 lo = corners[0], hi = corners[0];
                foreach (var v in corners) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
                n.Hit.anchoredPosition = (lo + hi) * 0.5f; n.Hit.sizeDelta = hi - lo;
                var poly = new Vector2[4]; for (int i = 0; i < 4; i++) poly[i] = corners[i];   // map-viewport space; the hit area is this polygon, not its box
                n.Hit.GetComponent<NodeHit>().Poly = poly;
                n.Label.rectTransform.anchoredPosition = P(c.x, c.y, 0) + new Vector2(0, Tilted ? -52f : -8f);
                bool soon = NodeSoon(Progress, id);
                n.Label.text = $"{OpFlow.Name(Ops.Get(id).District).ToUpperInvariant()}\n<size=18>{NodeWord(Progress, id)}</size>";
                n.Label.color = n.State == NodeState.Done ? KrewPink : soon ? LockedGrey : n.State == NodeState.Open ? OpenCyan : LockedGrey;
                n.Lock.gameObject.SetActive(n.State == NodeState.Locked);
                n.Lock.anchoredPosition = P(c.x, c.y, 0) + new Vector2(0, Tilted ? 6f : 40f);
            }
            map.SetVerticesDirty(); pulse.SetVerticesDirty();
            if (zoomText != null) zoomText.text = $"x{Zoom:0.0}";
            if (TiltButton != null) HlUi.SetText(TiltButton, Tilted ? "TOP-DOWN (T)" : "TILT (T)");
        }

        void DrawBox(List<MapGraphic.Quad> l, Box b)
        {
            var st = b.Op == 0 ? (NodeState?)null : nodes[b.Op].State;
            Color top = st == null ? DarkBlock : NodeSoon(Progress, b.Op) ? LockedGrey : ColorOf(st.Value);   // a coming-soon district's blocks are grey, like its name
            float alpha = st == NodeState.Locked ? 0.55f : 0.55f + b.H / 220f;
            if (!Tilted)
            {
                var p = P(b.X, b.Y); var e = P(b.X + b.W, b.Y + b.D); float k = b.H * 0.12f * Zoom;
                AddQuad(l, new Vector2(p.x + k, p.y - k), new Vector2(e.x + k, p.y - k), new Vector2(e.x + k, e.y - k), new Vector2(p.x + k, e.y - k), new Color(0, 0, 0, 0.45f));
                AddQuad(l, p, new Vector2(e.x, p.y), e, new Vector2(p.x, e.y), A(top, Mathf.Clamp01(alpha)));
                return;
            }
            var a = P(b.X, b.Y, b.H); var bb = P(b.X + b.W, b.Y, b.H); var c = P(b.X + b.W, b.Y + b.D, b.H); var d = P(b.X, b.Y + b.D, b.H);
            var b0 = P(b.X + b.W, b.Y, 0); var c0 = P(b.X + b.W, b.Y + b.D, 0); var d0 = P(b.X, b.Y + b.D, 0);
            float al = Mathf.Clamp01(alpha + 0.25f);
            AddQuad(l, d, c, c0, d0, Sh(top, 0.45f, al));
            AddQuad(l, bb, c, c0, b0, Sh(top, 0.7f, al));
            AddQuad(l, a, bb, c, d, Sh(top, 1f, al));
        }

        // ---- keys and the beacons' motion (real time: the map is a menu)

        void Update()
        {
            if (game == null || game.Phase != Phase.CityMap) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.tKey.wasPressedThisFrame) { ToggleTilt(); Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.Sfx.UiClick); }
                if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) ZoomBy(1);
                if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) ZoomBy(-1);
                for (int i = 0; i < Ops.Count; i++) if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) ClickNode(i + 1);
            }
            Animate(Time.unscaledTime);
        }

        void Animate(float t)
        {
            var pc = pulse.color; pc.a = 0.12f + 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 3f)); pulse.color = pc;   // the open districts breathe
            for (int id = 1; id <= Ops.Count; id++)
            {
                var n = nodes[id]; bool done = n.State == NodeState.Done;
                n.Ring1.gameObject.SetActive(done); n.Ring2.gameObject.SetActive(done);
                if (done)
                {
                    n.Dot.color = KrewPink;
                    Ring(n.Ring1, (t * 0.5f) % 1f); Ring(n.Ring2, (t * 0.5f + 0.5f) % 1f);   // two rings spread out from the Krew's node
                }
                else n.Dot.color = A(StateRed, (Mathf.Sin(t * 4f + id) > 0f) ? 1f : 0.25f);   // the State's beacon blinks
            }
        }

        static void Ring(Image r, float u) { r.rectTransform.localScale = Vector3.one * (0.3f + 1.3f * u); r.color = A(KrewPink, 1f - u); }
    }

    // Clicks on a district land only inside its projected polygon (the tilted blocks' bounding boxes overlap).
    public sealed class NodeHit : MonoBehaviour, ICanvasRaycastFilter
    {
        public Vector2[] Poly;
        public bool IsRaycastLocationValid(Vector2 sp, Camera cam)
        {
            var rt = (RectTransform)transform.parent;   // the map viewport: Poly is in its space
            if (Poly == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, cam, out var local)) return true;
            return PointInPoly(Poly, local);
        }
        public static bool PointInPoly(Vector2[] poly, Vector2 p)
        {
            if (poly == null) return false;
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            return inside;
        }
    }

    // A flat polygon batch for the wire city: quads in the graphic's local space, one mesh, rebuilt only when the view changes.
    public sealed class MapGraphic : MaskableGraphic
    {
        public struct Quad { public Vector2 A, B, C, D; public Color Col; }
        public readonly List<Quad> Quads = new List<Quad>();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int i = 0;
            foreach (var q in Quads)
            {
                Color32 col = q.Col;
                var v = UIVertex.simpleVert; v.color = col;
                v.position = q.A; vh.AddVert(v); v.position = q.B; vh.AddVert(v); v.position = q.C; vh.AddVert(v); v.position = q.D; vh.AddVert(v);
                vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
                i += 4;
            }
        }
    }
}
