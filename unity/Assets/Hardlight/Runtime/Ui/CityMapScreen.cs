using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The city map (GDD-D172, LORE-D13; first built in slice 6b). One uGUI screen, built with HlUi like GarageScreen, in the FLAT look
    // (red, gunmetal, white, grey, sodium orange). Metr0niks is a city the size of a planet: the map draws the planet's limb covered edge
    // to edge in city blocks, with the four districts on it in story order (Undercity, Foundry Belt, Ministry Core, Glass Quarter) joined
    // by the Krew's route. Under the map a card per district says its state (KREW-HELD, CURRENT, COMING SOON, LOCKED) and its Uplink
    // (UPLINK TAKEN or STATE UPLINK, GDD-D151); on the right the selected op's card: the Krew's objective there, its Uplink, its route
    // as chips, who waits at the Uplink, its rule and what it gives. Rules stay in Core and HlGame.Ops: this view reads Campaign.Progress
    // and calls PickOp / LeaveCurrentOp. Keys: 1 to 4 pick a district, Esc back to the garage (HlGame).
    public sealed class CityMapScreen : MonoBehaviour
    {
        public enum NodeState { Locked, Open, Done }

        // ---- the districts' view data, by op id (story order; view data, not rules)

        // Where each district sits on the globe: longitude and latitude in degrees. The route climbs from the near Undercity towards the horizon.
        static readonly Vector2[] Spots = { Vector2.zero, new Vector2(-21f, -6.5f), new Vector2(-8f, 0f), new Vector2(6f, 6f), new Vector2(19f, 13f) };
        public const float DistrictRadius = 5.2f;   // degrees of arc
        static readonly string[] Tags = { null, "under the viaducts", "furnaces and slag", "brutalist, the State's centre", "the megacorps' towers" };
        static readonly string[] Objectives =
        {
            null,
            "Take the Undercity's Uplink and make it the Krew's first, so our network signal can broadcast.",
            "Strike the heart of the State's energy and its mega-factory. Cripple its weapons making.",
            "Destroy the State's broadcast antennae: the drones lose central command. Then broadcast our message of liberation from its Uplink.",
            "The State's drones are cut loose. Take the fight to the megacorps' glass towers.",
        };
        static readonly string[] Rule =
        {
            null, "Deck spans everywhere: collapses are cheap.", "Furnace draft; steam jets; slag.", "A sniper on every block.", "Megacorp drones fire in pairs.",
        };
        static readonly string[][] Gives =
        {
            null,
            new[] { "The garage and the city map", "Breaker with its starter kit; the Foundry Belt opens." },
            new[] { "Longshot · COMING SOON", "A new frame and its Scope cannon, once frames are built. The tree and mods open." },   // kr0, Review Desk 2026-11-20 (q-longshot-promise): no promise the garage refuses
            new[] { "Tree tiers 2 and 3", "The second and third picks on every frame's tree." },
            new[] { "Alternate signature moves", "One more choice of move per frame. Then the State hits back: hold the Uplinks." },
        };

        public static Vector2 Spot(int id) => Spots[id];
        public static string Objective(int id) => Objectives[id];
        public static string Tag(int id) => Tags[id];
        public static string GivesTitle(int id) => Gives[id][0];
        public static string GivesText(int id) => Gives[id][1];
        public static string RuleText(int id) => Rule[id];
        /// Who waits at the district's Uplink (no BOSS on screen: GDD-D151's player words).
        public static string GuardName(OpBoss b) => b == OpBoss.Warden ? "the Warden" : b == OpBoss.Juggernaut ? "a Juggernaut" : b == OpBoss.SniperTeam ? "a sniper team" : b == OpBoss.SniperTeamLarge ? "a bigger sniper team" : "a sniper team and a Juggernaut";

        public static NodeState StateOf(OpProgress p, int id) => p == null ? (id == Ops.FirstLight ? NodeState.Open : NodeState.Locked) : p.IsDone(id) ? NodeState.Done : p.IsUnlocked(id) ? NodeState.Open : NodeState.Locked;
        public static string StateWord(NodeState s) => s == NodeState.Done ? "KREW-HELD" : s == NodeState.Open ? "CURRENT" : "LOCKED";
        /// The district's Uplink (GDD-D151): taken when its op is done, else the State's.
        public static string UplinkWord(OpProgress p, int id) => StateOf(p, id) == NodeState.Done ? "UPLINK TAKEN" : "STATE UPLINK";

        // ---- the globe (an orthographic planet tipped towards the viewer, so the equator band and the limb fill the map)

        public const float GlobeRadius = 1500f, GlobeCentreY = -1250f, GlobeTilt = 55f;
        /// A point on the globe at (longitude, latitude) in degrees: x, y in the map viewport, z its facing (above 0 on the near side).
        public static Vector3 Globe(float lon, float lat) => Facing(Dir(lon, lat));
        static Vector3 Dir(float lon, float lat)
        {
            float l = lon * Mathf.Deg2Rad, p = lat * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(p) * Mathf.Sin(l), Mathf.Sin(p), Mathf.Cos(p) * Mathf.Cos(l));
        }
        static Vector3 Facing(Vector3 d)
        {
            float a = GlobeTilt * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float y = d.y * ca + d.z * sa, z = -d.y * sa + d.z * ca;
            return new Vector3(d.x * GlobeRadius, GlobeCentreY + y * GlobeRadius, z);
        }
        /// The district's centre in map-viewport space (where its beacon stands).
        public static Vector2 MapPos(int id) { var g = Globe(Spots[id].x, Spots[id].y); return new Vector2(g.x, g.y); }

        // ---- the screen layout, in the 1920 x 1080 reference (canvas centre is 0, 0); the test checks every element against it
        public static readonly Vector2 MapCentre = new Vector2(-250, 92), MapSize = new Vector2(1420, 700);
        public static readonly Vector2 CardCentre = new Vector2(700, -20), CardSize = new Vector2(480, 1000);
        public const float StripY = -362f, StripCardW = 330f, StripCardH = 150f, StripStep = 352f;
        public static Vector2 StripPos(int id) => new Vector2(MapCentre.x + (id - (Ops.Count + 1) * 0.5f) * StripStep, StripY);

        // The FLAT palette: red for the State, gunmetal and grey for the city, white for what the Krew holds, sodium orange for where it goes next.
        public static readonly Color Gunmetal = PInk.Hex("1d2126"), GunmetalDeep = PInk.Hex("111316"), GunmetalLight = PInk.Hex("2b3037");
        public static readonly Color StateRed = PInk.Hex("e5332a"), White = PInk.Hex("f2f2ee"), Grey = PInk.Hex("8b9199"), LockedGrey = PInk.Hex("555b63"), Sodium = PInk.Hex("ff9b2e");
        static readonly Color CityGrey = PInk.Hex("3a4048"), Sky = PInk.Hex("0c0e11");

        HlGame game;
        public int Selected { get; private set; }
        string msg = "";

        MapGraphic map, pulse;
        RectTransform mapRt;
        sealed class Node { public RectTransform Hit, Beacon, Lock; public Text Label; public Image Dot, Ring1, Ring2; public NodeState State; }
        sealed class Card { public Image Back, Edge; public Text Number, Name, Word, Uplink; public Button Button; }
        readonly Node[] nodes = new Node[Ops.Count + 1];
        readonly Card[] cards = new Card[Ops.Count + 1];
        public Text Title { get; private set; }
        public Text Sub { get; private set; }
        public Text ObjectiveText { get; private set; }
        public Text UplinkLine { get; private set; }
        public Text GuardLine { get; private set; }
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
        public GameObject Default => StartButton.gameObject;
        readonly List<Image> chips = new List<Image>();
        readonly List<Text> chipTexts = new List<Text>();
        readonly bool[] chipPulse = new bool[6];   // GDD-D153: a "?" chip that breathes (not the current step, which is the Krew's pink)
        public bool ChipPulsing(int i) => i >= 0 && i < chipPulse.Length && chipPulse[i];
        public RectTransform ChipRect(int i) => chips[i].rectTransform;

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
            HlUi.Img(root, "Plate", null, GunmetalDeep, Vector2.zero, new Vector2(1920, 1080), new Vector2(0.5f, 0.5f));
            var vp = HlUi.Img(root, "Map", null, Sky, MapCentre, MapSize, new Vector2(0.5f, 0.5f));
            mapRt = vp.rectTransform; vp.gameObject.AddComponent<RectMask2D>();
            map = NewGraphic(mapRt, "City"); pulse = NewGraphic(mapRt, "Pulse");
            for (int id = 1; id <= Ops.Count; id++) BuildNode(id);
            { // GDD-D181: the Krew's garage node, a pink square on the globe with its name
                var gimg = HlUi.Img(mapRt, "Garage", HlUi.Panel, PInk.Pink, Vector2.zero, new Vector2(44, 44), new Vector2(0.5f, 0.5f)); gimg.raycastTarget = true;
                garageNode = gimg.gameObject.AddComponent<Button>(); garageNode.transition = Selectable.Transition.None;
                var gnav = garageNode.navigation; gnav.mode = Navigation.Mode.None; garageNode.navigation = gnav;
                garageNode.onClick.AddListener(() => ClickNode(Garage)); gimg.gameObject.AddComponent<UiHoverTick>();
                garageLabel = HlUi.Label(mapRt, GarageName + "\n<size=18>OPEN</size>", 24, White, Vector2.zero, new Vector2(260, 64), TextAnchor.MiddleCenter, true, 2f);
            }

            HlUi.Label(root, "CITY MAP", 54, White, new Vector2(-760, 498), new Vector2(300, 60), TextAnchor.MiddleLeft, true, 2f);
            Brand.Style(HlUi.Label(root, "", 22, Grey, new Vector2(-380, 494), new Vector2(560, 32), TextAnchor.MiddleLeft), Brand.WordmarkCaps + " · ONE CITY THE SIZE OF A PLANET");
            var bk = HlUi.Img(root, "Bank", HlUi.Panel, GunmetalLight, new Vector2(330, 492), new Vector2(230, 52), new Vector2(0.5f, 0.5f));
            BankText = HlUi.Label(bk.rectTransform, "", 30, White, Vector2.zero, new Vector2(210, 48), TextAnchor.MiddleCenter, true);
            BuildCrack(root);   // GDD-D158: the op meter
            DaoFeed.Build(root, () => game != null && game.Campaign != null && !game.InCoop, () => game.ReplayDao());   // GDD-D222 (2): Dao's webcam, top left

            for (int id = 1; id <= Ops.Count; id++) BuildCard(root, id);
            for (int id = 1; id < Ops.Count; id++)   // the chevrons between the cards: the story's order
                HlUi.Label(root, "›", 44, Sodium, StripPos(id) + new Vector2(StripStep * 0.5f, 0), new Vector2(30, 60), TextAnchor.MiddleCenter, true);

            HlUi.Button(root, "BACK TO GARAGE", new Vector2(-760, -500), new Vector2(280, 44), HlUi.Paper, () => { if (game != null) game.ShowGarage(); }, 20, false);
            HlUi.Label(root, "1-4 pick a district   Esc garage", 18, Grey, new Vector2(-250, -500), new Vector2(500, 28), TextAnchor.MiddleCenter, false, 1f);
            skipHint = HlUi.Label(root, "TAB · SKIP THE GARAGE INTRO", 20, Sodium, new Vector2(200, -500), new Vector2(380, 28), TextAnchor.MiddleCenter, true, 1.5f);

            BuildPanel(root);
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
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;   // the keys 1 to 4 reach it; Tab stays on the screen's real buttons
            int cid = id; b.onClick.AddListener(() => ClickNode(cid));
            hit.gameObject.AddComponent<UiHoverTick>(); hit.gameObject.AddComponent<NodeHit>();
            n.Label = HlUi.Label(mapRt, "", 26, White, Vector2.zero, new Vector2(300, 70), TextAnchor.MiddleCenter, true, 2f);
            var beacon = HlUi.Img(mapRt, "Beacon " + id, null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(48, 48), new Vector2(0.5f, 0.5f));
            n.Beacon = beacon.rectTransform;
            n.Ring1 = HlUi.Img(n.Beacon, "Ring", HlUi.Ring, White, Vector2.zero, new Vector2(44, 44), new Vector2(0.5f, 0.5f));
            n.Ring2 = HlUi.Img(n.Beacon, "Ring", HlUi.Ring, White, Vector2.zero, new Vector2(44, 44), new Vector2(0.5f, 0.5f));
            n.Dot = HlUi.Img(n.Beacon, "Dot", HlUi.Fill, StateRed, Vector2.zero, new Vector2(18, 18), new Vector2(0.5f, 0.5f));
            var lk = HlUi.Img(mapRt, "Lock " + id, HlUi.Panel, LockedGrey, Vector2.zero, new Vector2(28, 22), new Vector2(0.5f, 0.5f));
            n.Lock = lk.rectTransform;
            HlUi.Img(n.Lock, "Shackle", HlUi.Ring, LockedGrey, new Vector2(0, 16), new Vector2(20, 20), new Vector2(0.5f, 0.5f));
        }

        // One district's card under the map: its number, name, state and Uplink; a click picks it like the map does.
        void BuildCard(Transform root, int id)
        {
            var c = cards[id] = new Card();
            c.Edge = HlUi.Img(root, "District " + id, HlUi.Panel, Grey, StripPos(id), new Vector2(StripCardW, StripCardH), new Vector2(0.5f, 0.5f));
            c.Edge.raycastTarget = true;
            c.Back = HlUi.Img(c.Edge.rectTransform, "Back", HlUi.Panel, Gunmetal, Vector2.zero, new Vector2(StripCardW - 8, StripCardH - 8), new Vector2(0.5f, 0.5f));
            c.Button = c.Edge.gameObject.AddComponent<Button>(); c.Button.transition = Selectable.Transition.None;
            var nav = c.Button.navigation; nav.mode = Navigation.Mode.None; c.Button.navigation = nav;
            int cid = id; c.Button.onClick.AddListener(() => ClickNode(cid));
            c.Edge.gameObject.AddComponent<UiHoverTick>();
            var rt = c.Edge.rectTransform;
            c.Number = HlUi.Label(rt, id.ToString(), 64, Grey, new Vector2(-122, 6), new Vector2(64, 90), TextAnchor.MiddleCenter, true, 2f);
            c.Name = HlUi.Label(rt, "", 30, White, new Vector2(36, 40), new Vector2(240, 40), TextAnchor.MiddleLeft, true, 1.5f);
            c.Word = HlUi.Label(rt, "", 20, Grey, new Vector2(36, 2), new Vector2(240, 30), TextAnchor.MiddleLeft, true);
            c.Uplink = HlUi.Label(rt, "", 20, StateRed, new Vector2(36, -38), new Vector2(240, 30), TextAnchor.MiddleLeft, true);
        }

        void BuildPanel(Transform root)
        {
            var card = HlUi.Img(root, "Card", HlUi.Panel, Gunmetal, CardCentre, CardSize, new Vector2(0.5f, 0.5f)).rectTransform;
            Title = HlUi.Label(card, "", 44, White, new Vector2(0, 446), new Vector2(440, 56), TextAnchor.MiddleCenter, true, 2f);
            Sub = HlUi.Label(card, "", 20, Grey, new Vector2(0, 394), new Vector2(440, 52), TextAnchor.MiddleCenter);
            HlUi.Label(card, "KREW OBJECTIVE", 22, Sodium, new Vector2(0, 340), new Vector2(440, 28), TextAnchor.MiddleLeft, true);
            ObjectiveText = HlUi.Label(card, "", 21, White, new Vector2(0, 280), new Vector2(440, 88), TextAnchor.UpperLeft);
            UplinkLine = HlUi.Label(card, "", 26, StateRed, new Vector2(0, 212), new Vector2(440, 34), TextAnchor.MiddleLeft, true, 1.5f);
            opHeads.Add(HlUi.Label(card, "ROUTE", 22, Sodium, new Vector2(0, 170), new Vector2(440, 28), TextAnchor.MiddleLeft, true));
            for (int i = 0; i < 6; i++)   // up to six steps, three to a row
            {
                var ch = HlUi.Img(card, "Chip " + i, HlUi.Panel, Grey, new Vector2(-150 + (i % 3) * 150, 126 - (i / 3) * 50), new Vector2(140, 42), new Vector2(0.5f, 0.5f));
                chips.Add(ch);
                chipTexts.Add(HlUi.Label(ch.rectTransform, "", 17, PInk.Ink0, Vector2.zero, new Vector2(132, 38), TextAnchor.MiddleCenter));
            }
            GuardLine = HlUi.Label(card, "", 20, White, new Vector2(0, 36), new Vector2(440, 30), TextAnchor.MiddleLeft);
            RuleLine = HlUi.Label(card, "", 20, Grey, new Vector2(0, 2), new Vector2(440, 30), TextAnchor.MiddleLeft);
            opHeads.Add(HlUi.Label(card, "WHAT IT GIVES", 22, Sodium, new Vector2(0, -42), new Vector2(440, 28), TextAnchor.MiddleLeft, true));
            GivesHead = HlUi.Label(card, "", 24, White, new Vector2(0, -76), new Vector2(440, 32), TextAnchor.MiddleLeft, true);
            GivesBody = HlUi.Label(card, "", 19, Grey, new Vector2(0, -116), new Vector2(440, 50), TextAnchor.UpperLeft);
            Note = HlUi.Label(card, "", 18, Sodium, new Vector2(0, -172), new Vector2(440, 50), TextAnchor.UpperLeft);
            Msg = HlUi.Label(card, "", 20, White, new Vector2(0, -228), new Vector2(440, 36), TextAnchor.MiddleCenter);
            StartButton = HlUi.Button(card, "START", new Vector2(0, -306), new Vector2(400, 92), PInk.Pink, PressStartIgnoreResult, 40);
            startText = StartButton.GetComponentInChildren<Text>();
            { var cs = StartButton.colors; cs.disabledColor = new Color(0.9f, 0.9f, 0.9f, 1f); StartButton.colors = cs; }   // opaque when off: the pink focus outline must not show through a locked button
            { // the lock glyph on a coming-soon op's button (release pass 2026-11-18): a grey padlock left of LOCKED · COMING SOON
                var body = HlUi.Img(StartButton.transform, "Lock", HlUi.Panel, LockGlyph, new Vector2(-172, -4), new Vector2(30, 24), new Vector2(0.5f, 0.5f));
                HlUi.Img(body.rectTransform, "Shackle", HlUi.Ring, LockGlyph, new Vector2(0, 17), new Vector2(22, 22), new Vector2(0.5f, 0.5f));
                startLock = body.rectTransform; startLock.gameObject.SetActive(false);
            }
            LeaveButton = HlUi.Button(card, "LEAVE OP", new Vector2(0, -396), new Vector2(440, 50), HlUi.Dark, () => PressLeave(), 18, false);
            codeButton = HlUi.Button(card, PlayerWords.SaveCodeCaps, new Vector2(0, -462), new Vector2(400, 44), HlUi.Paper, () => { if (game != null) { game.CopyResumeCode(); Msg.text = "Save code copied."; } }, 18, false);
        }

        void PressStartIgnoreResult() { PressStart(); }

        // ---- what the screen shows

        public void Show(bool on)
        {
            if (on) { Selected = Opening ? Garage : DefaultSelection(Progress); msg = ""; }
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

        public NodeState State(int id) => Opening ? NodeState.Locked : StateOf(Progress, id);   // GDD-D181: every district stays locked until the garage beats are done

        // ---- the Krew's garage (GDD-D181): an extra node, open from the start and for the whole campaign; its card's button opens the garage
        public const int Garage = 0;
        public static readonly Vector2 GarageSpot = new Vector2(-12f, -12f);
        public const string GarageName = "KREW'S GARAGE";
        /// The opening is running: only the garage is open.
        public bool Opening => game != null && game.OpeningActive;
        public bool GarageSelected => Selected == Garage;
        Button garageNode; Text garageLabel; Text skipHint; readonly List<Text> opHeads = new List<Text>();
        public Button GarageNode => garageNode;

        /// A click or key on a district: a locked one does nothing at all; an open or taken one becomes the selected op. True when the selection changed.
        public bool Select(int id)
        {
            if (id == Garage) { if (Selected == Garage) return false; Selected = Garage; msg = ""; Refresh(); return true; }
            if (Ops.Get(id) == null || State(id) == NodeState.Locked || id == Selected) return false;
            Selected = id; msg = ""; Refresh();
            return true;
        }

        void ClickNode(int id) { if (Select(id)) Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.Sfx.UiClick); }

        /// Whether the card's main button can be pressed now: the selected op is open or taken and no other op is in progress.
        public bool StartEnabled { get { var p = Progress; if (Selected == Garage) return game != null; return p != null && State(Selected) != NodeState.Locked && !(p.InOp && p.Op != Selected) && (Ops.Startable(Selected) || (p.InOp && p.Op == Selected)) && !Viewless(Selected); } }

        /// Release gate (playtester run 2, finding 1): the op's rules are built but a step has no views (OpFlow.ViewsBuilt), so it cannot be started or resumed.
        static bool Viewless(int id) => Ops.Startable(id) && !OpFlow.Playable(id);

        public const string ComingSoonLabel = "LOCKED · COMING SOON";
        /// An open op whose raids are not built yet (Ops.Startable): it shows locked, in gunmetal, never as a live pink button.
        public static bool ComingSoon(OpProgress p, int id)
        {
            if (p == null || StateOf(p, id) == NodeState.Locked || (p.InOp && p.Op != id)) return false;   // another op in progress: its own gunmetal "OP N IN PROGRESS"
            return Viewless(id) || (!p.InOp && !Ops.Startable(id));
        }

        /// An open (not taken) district that this build cannot play: it says COMING SOON in grey, never CURRENT (run 2, finding 10).
        public static bool NodeSoon(OpProgress p, int id) => p != null && StateOf(p, id) == NodeState.Open && (!Ops.Startable(id) || Viewless(id));

        /// The word under a district's name.
        public static string NodeWord(OpProgress p, int id) => NodeSoon(p, id) ? "COMING SOON" : StateWord(StateOf(p, id));

        /// What the card's main button says.
        public static string StartLabel(OpProgress p, int id)
        {
            if (p == null || StateOf(p, id) == NodeState.Locked) return "LOCKED";
            if (p.InOp && p.Op != id) return $"OP {p.Op} IN PROGRESS";
            if (Viewless(id)) return ComingSoonLabel;   // release gate: no Convoy or Sabotage without its views, not even a resume
            if (p.InOp) return $"RESUME · STEP {p.Step + 1}";
            if (!Ops.Startable(id)) return ComingSoonLabel;   // kr0 2026-11-18: no stand-ins; the op starts when its kinds are built
            return p.IsDone(id) ? "SWEEP" : "START";
        }

        /// Press the card's main button: start, resume or Sweep the selected op. Null, or why not (also shown on the card).
        public string PressStart()
        {
            if (!StartEnabled) return "not available";
            if (Selected == Garage) { game.ShowGarage(); return null; }   // GDD-D181: GO TO GARAGE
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
        /// The district's card under the map, and its words: name, state, Uplink.
        public RectTransform CardRect(int id) => cards[id].Edge.rectTransform;
        public string CardText(int id) => $"{cards[id].Name.text}\n{cards[id].Word.text}\n{cards[id].Uplink.text}";
        public Button CardButton(int id) => cards[id].Button;
        /// True when the point (map-viewport space) is inside district id's drawn outline.
        public bool Contains(int id, Vector2 p) => NodeHit.PointInPoly(nodes[id].Hit.GetComponent<NodeHit>().Poly, p);
        public RectTransform LockRect(int id) => nodes[id].Lock;
        public NodeState ShownState(int id) => nodes[id].State;
        public int QuadCount => map.Quads.Count;
        public Color NodeColor(int id) => ColorOf(nodes[id].State);

        public void Refresh()
        {
            var p = Progress;
            if (Selected < Garage || Selected > Ops.Count || (Selected != Garage && State(Selected) == NodeState.Locked && !(p != null && p.InOp))) Selected = Opening ? Garage : DefaultSelection(p);
            for (int id = 1; id <= Ops.Count; id++) nodes[id].State = State(id);
            Rebuild();
            FillCards(p);
            FillPanel(p);
        }

        void FillCards(OpProgress p)
        {
            for (int id = 1; id <= Ops.Count; id++)
            {
                var c = cards[id]; var st = nodes[id].State; bool soon = NodeSoon(p, id); bool sel = id == Selected;
                var col = soon ? Grey : ColorOf(st);
                c.Name.text = OpFlow.Name(Ops.Get(id).District).ToUpperInvariant();
                c.Name.color = st == NodeState.Locked ? Grey : White;
                c.Word.text = (Opening ? "LOCKED" : NodeWord(p, id)); c.Word.color = col;
                c.Uplink.text = UplinkWord(p, id); c.Uplink.color = st == NodeState.Done ? White : StateRed;
                c.Number.color = col;
                c.Edge.color = sel ? White : A(col, st == NodeState.Locked ? 0.5f : 1f);
                c.Back.color = st == NodeState.Locked ? GunmetalDeep : Gunmetal;
            }
        }

        void FillPanel(OpProgress p)
        {
            if (Selected == Garage) { FillGaragePanel(); return; }
            ShowOpRows(true);
            var op = Ops.Get(Selected);
            BankText.text = game != null && game.Campaign != null ? $"BANK {game.Campaign.Save.Bank}" : "BANK 0";
            FillCrack(p);   // GDD-D158: the meter of the op in progress
            Title.text = OpFlow.OpName(Selected).ToUpperInvariant();
            bool current = p != null && p.InOp && p.Op == Selected;
            Sub.text = SubLine(p, Selected);
            ObjectiveText.text = Objectives[Selected];
            UplinkLine.text = UplinkWord(p, Selected); UplinkLine.color = State(Selected) == NodeState.Done ? White : StateRed;
            for (int i = 0; i < chips.Count; i++)
            {
                bool on = i < op.Route.Length;
                chips[i].gameObject.SetActive(on);
                chipPulse[i] = false; chips[i].rectTransform.localScale = Vector3.one;
                if (!on) continue;
                var k = op.Route[i]; bool rest = Ops.IsRestStop(k);
                chipTexts[i].text = StopFeel.ChipText(i, k);   // GDD-D153 (11): an Unknown step is "?" on the route
                chips[i].color = current && p.Step == i ? White : rest ? Sodium : Grey;
                chipPulse[i] = rest && !(current && p.Step == i);
            }
            GuardLine.text = $"AT THE UPLINK: {GuardName(op.Boss)}";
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
            { var code = game != null ? game.ResumeCode() : null; codeButton.gameObject.SetActive(code != null); if (code != null) HlUi.SetText(codeButton, "COPY " + PlayerWords.SaveCodeCaps + " · " + HlGame.ShortCode(code)); }
        }

        void ShowOpRows(bool on)
        {
            UplinkLine.gameObject.SetActive(on); GuardLine.gameObject.SetActive(on); RuleLine.gameObject.SetActive(on);
            GivesHead.gameObject.SetActive(on); GivesBody.gameObject.SetActive(on);
            foreach (var t in opHeads) t.gameObject.SetActive(on);
            if (!on) foreach (var ch in chips) ch.gameObject.SetActive(false);
        }

        // GDD-D181: the Krew's garage card. GO TO GARAGE opens the garage; during the opening it is the only way on.
        void FillGaragePanel()
        {
            ShowOpRows(false);
            BankText.text = game != null && game.Campaign != null ? $"BANK {game.Campaign.Save.Bank}" : "BANK 0";
            Title.text = GarageName;
            Sub.text = "SPOOKY J · DZ33 · DAO\nALWAYS OPEN  ·  the Undercity, under the viaducts";
            ObjectiveText.text = Opening ? "Get in your mech. Spooky J has spare frames, and Dz33 will calibrate your Netsight." : "Refit with Spooky J, set your Netsight powers with Dz33, see Dao.";
            Note.text = Opening ? "Every district opens once you have a mech and a calibrated Netsight." : "";
            Msg.text = msg;
            HlUi.SetText(StartButton, "GO TO GARAGE");
            StartButton.interactable = true; StartButton.image.color = PInk.Pink;
            startText.fontSize = 40; startText.color = Color.white; startLock.gameObject.SetActive(false);
            LeaveButton.gameObject.SetActive(false);
            codeButton.gameObject.SetActive(false);
        }

        /// The card's two-line sub head (review 2026-11-18: the in-progress coming-soon card wrapped to three): the op, district and alert, then
        /// its state with the step in progress, or its state and tag.
        public static string SubLine(OpProgress p, int id)
        {
            var op = Ops.Get(id);
            bool current = p != null && p.InOp && p.Op == id;
            string second = current ? $"{(NodeSoon(p, id) || Viewless(id) ? "COMING SOON" : "IN PROGRESS")} · STEP {p.Step + 1} OF {op.Route.Length}" : $"{NodeWord(p, id)}  ·  {Tags[id]}";
            return $"OP {id} · {OpFlow.Name(op.District).ToUpperInvariant()}\n{second}";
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

        static Color ColorOf(NodeState s) => s == NodeState.Done ? White : s == NodeState.Open ? Sodium : LockedGrey;
        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
        static Color Mix(Color a, Color b, float t) => new Color(Mathf.Lerp(a.r, b.r, t), Mathf.Lerp(a.g, b.g, t), Mathf.Lerp(a.b, b.b, t), Mathf.Lerp(a.a, b.a, t));
        static float Rnd(float i) { double t = Math.Sin(i * 127.1 + 311.7) * 43758.5453; return (float)(t - Math.Floor(t)); }

        static void AddQuad(List<MapGraphic.Quad> l, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col) => l.Add(new MapGraphic.Quad { A = a, B = b, C = c, D = d, Col = col });
        static void Line(List<MapGraphic.Quad> l, Vector2 a, Vector2 b, float w, Color col)
        {
            var dir = b - a; if (dir.sqrMagnitude < 1e-6f) return;
            var n = new Vector2(-dir.y, dir.x).normalized * (w * 0.5f);
            AddQuad(l, a - n, a + n, b + n, b - n, col);
        }
        static Vector2 XY(Vector3 v) => new Vector2(v.x, v.y);
        static bool InView(Vector2 p, float margin) => Mathf.Abs(p.x) < MapSize.x * 0.5f + margin && Mathf.Abs(p.y) < MapSize.y * 0.5f + margin;

        /// The angle in degrees between two globe spots (lon, lat).
        public static float Arc(Vector2 a, Vector2 b) => Vector3.Angle(Dir(a.x, a.y), Dir(b.x, b.y));
        /// The district a globe spot falls in (0: none).
        public static int DistrictAt(float lon, float lat)
        {
            for (int id = 1; id <= Ops.Count; id++) if (Arc(new Vector2(lon, lat), Spots[id]) < DistrictRadius) return id;
            return 0;
        }

        // A ring of n points round a spot on the globe, radius r degrees, in viewport space.
        static Vector2[] RingAround(Vector2 spot, float r, int n)
        {
            var c = Dir(spot.x, spot.y);
            var east = Vector3.Cross(Vector3.up, c).normalized; var north = Vector3.Cross(c, east).normalized;
            var pts = new Vector2[n]; float rr = r * Mathf.Deg2Rad;
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2f / n;
                var d = c * Mathf.Cos(rr) + (east * Mathf.Cos(t) + north * Mathf.Sin(t)) * Mathf.Sin(rr);
                pts[i] = XY(Facing(d));
            }
            return pts;
        }

        public const float CellDeg = 1.6f;

        void Rebuild()
        {
            if (map == null) return;
            var q = map.Quads; q.Clear(); pulse.Quads.Clear();
            var p = Progress;
            // the planet's disc and its atmosphere at the limb
            var centre = new Vector2(0, GlobeCentreY); const int seg = 160;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                var e0 = centre + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * GlobeRadius; var e1 = centre + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * GlobeRadius;
                if (!InView(e0, 400) && !InView(e1, 400) && e0.y < -MapSize.y) continue;
                AddQuad(q, centre, centre, e1, e0, Gunmetal);
            }
            // the city: blocks on a lat/long lattice, streets in the gaps, every eighth row and column an avenue; far blocks fade into the haze
            for (float lat = -40f; lat < 46f; lat += CellDeg)
                for (float lon = -60f; lon < 60f; lon += CellDeg)
                {
                    float v = Rnd(lon * 7.3f + lat * 13.1f);
                    int gx = Mathf.RoundToInt(lon / CellDeg), gy = Mathf.RoundToInt(lat / CellDeg);
                    if (gx % 8 == 0 || gy % 8 == 0 || v > 0.86f) continue;   // avenues and the odd empty lot
                    float m = CellDeg * (0.14f + 0.08f * Rnd(lon + lat * 3f));
                    var a = Globe(lon + m, lat + m); var b = Globe(lon + CellDeg - m, lat + m); var c = Globe(lon + CellDeg - m, lat + CellDeg - m); var d = Globe(lon + m, lat + CellDeg - m);
                    if (a.z < 0.02f || c.z < 0.02f) continue;
                    if (!InView(XY(a), 20) && !InView(XY(c), 20)) continue;
                    int dist = DistrictAt(lon + CellDeg * 0.5f, lat + CellDeg * 0.5f);
                    Color col;
                    if (dist > 0)
                    {
                        var st = nodes[dist].State; bool soon = NodeSoon(p, dist);
                        col = st == NodeState.Locked ? Mix(CityGrey, LockedGrey, 0.5f) : soon ? Grey : ColorOf(st);
                        col = Mix(col, Gunmetal, 0.15f + 0.35f * v);
                    }
                    else col = Mix(CityGrey, GunmetalLight, v);
                    float haze = Mathf.Clamp01(1f - a.z * 2.2f);   // the limb melts into the sky
                    col = Mix(col, Gunmetal, haze * 0.85f);
                    AddQuad(q, XY(a), XY(b), XY(c), XY(d), col);
                }
            // the limb: a thin sodium line over a wide faint glow, like the city's lamps seen from orbit
            Vector2 prev = Vector2.zero;
            for (int i = 0; i <= seg; i++)
            {
                float t = i * Mathf.PI * 2f / seg; var e = centre + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * GlobeRadius;
                if (i > 0 && (InView(e, 40) || InView(prev, 40))) { Line(q, prev, e, 26f, A(Sodium, 0.08f)); Line(q, prev, e, 10f, A(Sodium, 0.14f)); Line(q, prev, e, 3f, A(Sodium, 0.75f)); }
                prev = e;
            }
            // the Krew's route, district to district in story order: solid where the Krew has passed, dashed ahead
            for (int id = 1; id < Ops.Count; id++)
            {
                var a = Dir(Spots[id].x, Spots[id].y); var b = Dir(Spots[id + 1].x, Spots[id + 1].y);
                bool walked = nodes[id].State == NodeState.Done;
                const int n = 28;
                for (int i = 0; i < n; i++)
                {
                    if (!walked && i % 2 == 1) continue;
                    var p0 = XY(Facing(Vector3.Slerp(a, b, i / (float)n))); var p1 = XY(Facing(Vector3.Slerp(a, b, (i + 1) / (float)n)));
                    Line(q, p0, p1, walked ? 5f : 3.5f, walked ? Sodium : A(Sodium, 0.7f));
                }
            }
            // each district's outline: white when selected, else its state colour; the current playable one breathes
            for (int id = 1; id <= Ops.Count; id++)
            {
                var ring = RingAround(Spots[id], DistrictRadius + 0.4f, 40);
                var st = nodes[id].State; bool soon = NodeSoon(p, id); var c = soon ? Grey : ColorOf(st);
                bool sel = id == Selected;
                for (int i = 0; i < ring.Length; i++) Line(q, ring[i], ring[(i + 1) % ring.Length], sel ? 5f : 2.5f, sel ? White : A(c, st == NodeState.Locked ? 0.6f : 1f));
                if (st == NodeState.Open && !soon) for (int i = 0; i < ring.Length; i++) Line(pulse.Quads, ring[i], ring[(i + 1) % ring.Length], 10f, Sodium);
                var n = nodes[id]; var mp = MapPos(id);
                n.Beacon.anchoredPosition = mp;
                Vector2 lo = ring[0], hi = ring[0];
                foreach (var v in ring) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
                n.Hit.anchoredPosition = (lo + hi) * 0.5f; n.Hit.sizeDelta = hi - lo;
                n.Hit.GetComponent<NodeHit>().Poly = ring;   // map-viewport space; the hit area is the outline, not its box
                n.Label.rectTransform.anchoredPosition = new Vector2(mp.x, hi.y + 30f);
                n.Label.text = $"{id} · {OpFlow.Name(Ops.Get(id).District).ToUpperInvariant()}\n<size=18>{(Opening ? "LOCKED" : NodeWord(p, id))}</size>";
                n.Label.color = st == NodeState.Done ? White : soon ? Grey : st == NodeState.Open ? Sodium : Grey;
                n.Lock.gameObject.SetActive(st == NodeState.Locked);
                n.Lock.anchoredPosition = mp + new Vector2(0, 30f);
            }
            if (garageNode != null)
            {
                var gp = Globe(GarageSpot.x, GarageSpot.y); var gv = new Vector2(gp.x, gp.y);
                ((RectTransform)garageNode.transform).anchoredPosition = gv;
                garageLabel.rectTransform.anchoredPosition = gv + new Vector2(0, -52);
                garageLabel.color = Selected == Garage ? Sodium : White;
                garageNode.GetComponent<Image>().color = Selected == Garage ? White : PInk.Pink;
            }
            map.SetVerticesDirty(); pulse.SetVerticesDirty();
        }

        // ---- keys and the beacons' motion (real time: the map is a menu)

        void Update()
        {
            if (game == null || game.Phase != Phase.CityMap) return;
            var k = Keyboard.current;
            if (k != null) for (int i = 0; i < Ops.Count; i++) if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) ClickNode(i + 1);
            if (k != null && Opening && k.tabKey.wasPressedThisFrame && !game.Transmission.Busy) game.SkipOpeningNow();   // GDD-D181: Tab skips the garage intro
            if (skipHint != null) skipHint.gameObject.SetActive(Opening);
            if (garageNode != null) garageNode.transform.localScale = Vector3.one * (Opening ? 1f + 0.12f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f)) : 1f);
            Animate(Time.unscaledTime);
        }

        void Animate(float t)
        {
            var pc = pulse.color; pc.a = 0.1f + 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 3f)); pulse.color = pc;   // the current district breathes
            bool reduced = Hardlight.Runtime.Feel.FeelSettings.Reduced;
            for (int i = 0; i < chips.Count && i < chipPulse.Length; i++)   // the "?" stops on the route breathe (StopFeel.ChipBreath)
            {
                if (!chipPulse[i]) continue;
                float b = StopFeel.ChipBreath(t, i, reduced);
                chips[i].rectTransform.localScale = Vector3.one * StopFeel.ChipPulseScale(b);
                chips[i].color = StopFeel.ChipColour(Sodium, b);
            }
            for (int id = 1; id <= Ops.Count; id++)
            {
                var n = nodes[id]; bool taken = n.State == NodeState.Done;
                n.Ring1.gameObject.SetActive(taken); n.Ring2.gameObject.SetActive(taken);
                if (taken)
                {
                    n.Dot.color = White;
                    Ring(n.Ring1, (t * 0.5f) % 1f); Ring(n.Ring2, (t * 0.5f + 0.5f) % 1f);   // UPLINK TAKEN: the Krew's signal spreads from its node
                }
                else n.Dot.color = A(StateRed, (Mathf.Sin(t * 4f + id) > 0f) ? 1f : 0.25f);   // a State Uplink blinks red
            }
        }

        static void Ring(Image r, float u) { r.rectTransform.localScale = Vector3.one * (0.3f + 1.4f * u); r.color = A(White, 1f - u); }
    }

    // Clicks on a district land only inside its drawn outline.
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

    // A flat polygon batch for the city: quads in the graphic's local space, one mesh, rebuilt only when the view changes.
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
