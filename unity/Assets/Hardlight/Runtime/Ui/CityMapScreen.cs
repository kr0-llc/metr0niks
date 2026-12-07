using System;
using System.Collections.Generic;
using Hardlight.Runtime.CityMap;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The city map (GDD-D230, the Ops Orbit map in the Netsight hologram look; GDD-D172, D181, D222 (2)). The planet turns in orbit with the
    // four districts in story order and the Krew's garage as markers; the orbit card shows the selected one (state, Uplink, objective, who
    // waits, what it gives) and one button: DIVE IN, GO TO GARAGE or LOCKED. The dive drops onto the district (one generic block layout for
    // every district) with the op's real route as numbered step nodes; a click on a node, or 1 to 6, shows that step's card (its type, the
    // job line the drop splash uses, what waits, a hologram loop); DEPLOY rushes the camera to the insertion, fades to black and starts the
    // op's current step through HlGame.PickOp (the drop splash, then the drop); a ? next reads REST STOP and opens the stop with no rush.
    // The map's state (phase, district, viewed step, votes) is the engine-free CityMapState, so co-op (slice D) shares it; this view draws
    // it with OrbitWorld and sends it intents. Rules stay in Core and HlGame.Ops. Keys: Enter DIVE IN or DEPLOY, 1 to 4 pick a district in
    // orbit, 1 to 6 view a step in the district, Esc district to orbit to garage (HlGame), Esc or Enter in a camera move finishes it.
    public sealed class CityMapScreen : MonoBehaviour
    {
        public enum NodeState { Locked, Open, Done }

        // ---- the districts' view data, by op id (story order; view data, not rules)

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
            new[] { "The Krew's first Uplink", "The Undercity turns KREW-HELD and the Foundry Belt opens." },   // QA 2026-12-07 Q6: the garage and the map are already the pilot's here
            new[] { "Longshot · COMING SOON", "A new frame and its Scope cannon, once frames are built. The tree and mods open." },   // kr0, Review Desk 2026-11-20 (q-longshot-promise)
            new[] { "Tree tiers 2 and 3", "The second and third picks on every frame's tree." },
            new[] { "Alternate signature moves", "One more choice of move per frame. Then the State hits back: hold the Uplinks." },
        };

        public static string Objective(int id) => Objectives[id];
        public static string GivesTitle(int id) => Gives[id][0];
        public static string GivesText(int id) => Gives[id][1];
        public static string RuleText(int id) => Rule[id];
        /// Who waits at the district's Uplink (no BOSS on screen: GDD-D151's player words).
        public static string GuardName(OpBoss b) => b == OpBoss.Warden ? "the Warden" : b == OpBoss.Juggernaut ? "a Juggernaut" : b == OpBoss.SniperTeam ? "a sniper team" : b == OpBoss.SniperTeamLarge ? "a bigger sniper team" : "a sniper team and a Juggernaut";

        static NodeState Of(DistrictState s) => s == DistrictState.Done ? NodeState.Done : s == DistrictState.Open ? NodeState.Open : NodeState.Locked;
        public static NodeState StateOf(OpProgress p, int id) => Of(CityMapState.StateOf(p, id));
        public static string StateWord(NodeState s) => s == NodeState.Done ? "KREW-HELD" : s == NodeState.Open ? "CURRENT" : "LOCKED";
        /// The district's Uplink (GDD-D151): taken when its op is done, else the State's.
        public static string UplinkWord(OpProgress p, int id) => StateOf(p, id) == NodeState.Done ? "UPLINK TAKEN" : "STATE UPLINK";
        public static int DefaultSelection(OpProgress p) => CityMapState.DefaultDistrict(p, false);

        static CityMapState Words(OpProgress p) => new CityMapState { Progress = p, Playable = OpFlow.Playable };
        public const string ComingSoonLabel = CityMapState.ComingSoonLabel;
        /// An open op whose raids or views are not built yet: it shows locked, in gunmetal, never as a live pink button.
        public static bool ComingSoon(OpProgress p, int id) => p != null && Words(p).ComingSoon(id);
        /// An open (not taken) district that this build cannot play: it says COMING SOON, never CURRENT (run 2, finding 10).
        public static bool NodeSoon(OpProgress p, int id) => p != null && StateOf(p, id) == NodeState.Open && (!Ops.Startable(id) || Words(p).Viewless(id));
        /// The word under a district's name.
        public static string NodeWord(OpProgress p, int id) => NodeSoon(p, id) ? "COMING SOON" : StateWord(StateOf(p, id));
        /// The step card's DEPLOY words for op id (CityMapState.DeployLabel with this build's views).
        public static string StartLabel(OpProgress p, int id) => p == null ? "LOCKED" : Words(p).DeployLabel(id);

        /// The two-line sub head: the op and district, then its state with the step in progress, or its state and Uplink (no tag line: kr0 report 99907a29).
        public static string SubLine(OpProgress p, int id)
        {
            var op = Ops.Get(id);
            bool current = p != null && p.InOp && p.Op == id;
            string second = current ? $"{(NodeSoon(p, id) || Words(p).Viewless(id) ? "COMING SOON" : "IN PROGRESS")} · STEP {p.Step + 1} OF {op.Route.Length}" : $"{NodeWord(p, id)} · {UplinkWord(p, id)}";
            return $"OP {id} · {OpFlow.Name(op.District).ToUpperInvariant()}\n{second}";
        }

        /// The Leave button: what leaving keeps (Campaign.LeaveOp: banked scrap, unlocks and paid steps stay; the op restarts at step 1).
        public static string LeaveLabel(int op) => $"LEAVE OP {op} · keeps scrap, unlocks, paid steps";

        /// The small print: Sweep pay, what is not built yet, or the op to leave first.
        public static string NoteFor(Campaign c, int id)
        {
            var op = Ops.Get(id); if (c == null || op == null) return "";
            var p = c.Progress; var parts = new List<string>();
            if (p != null && p.InOp && p.Op != id) parts.Add($"Leave op {p.Op} first (one op at a time).");
            if (p != null && p.IsDone(id)) parts.Add($"Sweep: replay for {Mathf.RoundToInt(c.Rules.SweepPay * 100f)}% scrap, no crate.");
            bool current = p != null && p.InOp && p.Op == id;
            var notBuilt = current ? null : OpFlow.NotBuiltLine(id);
            if (notBuilt != null) { parts.Add(char.ToUpperInvariant(notBuilt[0]) + notBuilt.Substring(1) + "."); parts.Add(OpFlow.NextOpsLine); }
            else if (Words(p).Viewless(id)) parts.Add(OpFlow.ComingSoonLine(id) + (current ? ". Leave it (it restarts at step 1) or wait for the next build." : "."));
            return string.Join(" ", parts);
        }

        /// GDD-D158: the Crackdown plate's line for the op in progress, "OP 2 · CRACKDOWN · TIER 3".
        public static string CrackLine(int op, int pts) => $"OP {op} · {CrackdownStrip.CampaignLine(pts)}";

        /// A step's name on its node and card.
        public static string KindWord(StepKind k) => k == StepKind.Unknown ? "?" : k == StepKind.Uplink ? "UPLINK" : OpFlow.Name(k).ToUpperInvariant();
        public static string StepTitle(StepKind k) => k == StepKind.Unknown ? "UNKNOWN STOP" : OpFlow.Name(k).ToUpperInvariant();
        /// The job line on a step card: the drop splash's (SplashWords.Job), or what a ? can be.
        public static string JobLine(StepKind k, OpBoss b) => k == StepKind.Unknown ? "A Chapel, the Night Bazaar or the Defector. You only find out when you get there." : SplashWords.Job(k, b == OpBoss.Warden ? BossKind.Warden : BossKind.Juggernaut);
        /// [Draft] one line on what waits at a step (the lore-writer owns these words: plan slice B). No "wave" in an Uplink line (GDD-D228).
        public static string WaitsLine(StepKind k, OpBoss b) =>
            k == StepKind.FirstLight ? "Check Netsight for the State's cameras. Their patrol drones loop between them. When the slums are quiet the waves start at the zone." :
            k == StepKind.Liberation ? "State waves break on the zone's edge. Keep the cameras alive and the ring fills." :
            k == StepKind.Unknown ? "Repair, a vow, a deal or exotic goods, depending on what it turns out to be." :
            k == StepKind.Uplink ? $"At the Uplink: {GuardName(b)}. The State keeps sending units while you splice." :
            k == StepKind.Convoy ? "On the way: clampers, roadblocks, State turrets you can hack." :
            k == StepKind.Strike ? "Garrisons at every site. Plant the charges and get out." : "Hold the ground.";

        // ---- the Netsight palette (GDD-D230 (1)): cyan lines on dark teal, cream ink cards, pink for the Krew, amber for next, red for the State
        public static readonly Color Teal = NetsightMesh.Teal, Cyan = NetsightMesh.Cyan, Cream = NetsightMesh.Cream, Ink = NetsightMesh.Ink, Amber = NetsightMesh.Amber,
            StateRed = NetsightMesh.StateRed, Pink = NetsightMesh.Pink, InkSoft = NetsightMesh.InkSoft, Blue = NetsightMesh.Blue, Dim = NetsightMesh.Dim, Magenta = NetsightMesh.Magenta;
        /// A coming-soon or blocked button: gunmetal, not the pink that moves you on, with a grey lock (release pass 2026-11-18).
        public static readonly Color SoonGunmetal = Hardlight.InkKit.Ink.Hex("3b4048"), LockGlyph = Hardlight.InkKit.Ink.Hex("a8b0b8");
        static readonly Color ChipBack = new Color(0.106f, 0.106f, 0.141f, 0.88f);

        // ---- the layout, in the 1920 x 1080 reference (canvas centre 0, 0); the tests check every element against it
        // kr0 desk 17c0f764 (2026-12-02): every piece has its own zone, so nothing overlaps: top left the stack of Dao's webcam (DaoFeed.At/Size) with the bank under it,
        // top centre the title bar (narrower, centred), top right the crackdown plate over the step card (right), bottom left OPEN CITY VIEW, bottom centre the orbit card.
        public static readonly Vector2 OrbitCardAt = new Vector2(0, -332), OrbitCardSize = new Vector2(1180, 376);
        public static readonly Vector2 HeaderAt = new Vector2(0, 470), HeaderSize = new Vector2(760, 104);   // kr0 2026-12-02: the title bar (CITY MAP, KREW SIGNAL) is gone
        public static readonly Vector2 StepCardAt = new Vector2(700, -30), StepCardSize = new Vector2(460, 900);
        public static readonly Vector2 CrackAt = new Vector2(700, 492), BankAt = new Vector2(-820, 231), BankSize = new Vector2(220, 52);   // the bank sits under Dao's webcam, same width (kr0 desk 17c0f764; it was above it, desk 7083e28b)
        public const float CrackW = 340f, CrackH = 52f, CrackBarH = 8f, BlackTime = 0.6f, PickRadius = 60f;
        public const int Garage = CityMapState.Garage, MaxNodes = 6;
        public const string GarageName = "KREW'S GARAGE";
        /// The key hint line is gone (kr0 desk 6bee529f: "remove the key descriptions"); the keys still work and the hint text stays empty.
        public static readonly Vector2 HintDistrictAt = new Vector2(0, -500), HintDistrictSize = new Vector2(760, 28);
        /// OPEN CITY VIEW: the one way back up to the planet from a district, bottom left (kr0 desk e47f87c8); it replaces the ORBIT and BACK TO GARAGE buttons.
        public static readonly Vector2 CityViewAt = new Vector2(-770, -492), CityViewSize = new Vector2(300, 64);
        public const string CityViewLabel = "OPEN CITY VIEW";

        HlGame game;
        readonly CityMapState state = new CityMapState();
        OrbitWorld world;
        RectTransform rootRt, orbitUi, districtUi;
        string msg = "";
        /// Starts op id's current step (DEPLOY at the end of the black; REST STOP at once). Tests replace it; else HlGame.PickOp.
        public Func<int, string> StartStep;

        public CityMapState Map => state;
        public OrbitWorld World => world;
        public int Selected => state.District;
        public MapPhase Phase => state.Phase;
        public bool Busy => world.Busy || blackOn;
        /// True while the map's own camera fills the screen (the game's camera can rest).
        public bool CoversScreen => gameObject.activeInHierarchy;

        // orbit card
        public Text Head { get; private set; }
        public Text Title { get; private set; }
        public Text Sub { get; private set; }
        public Text ObjectiveText { get; private set; }
        public Text GuardLine { get; private set; }
        public Text GivesHead { get; private set; }
        public Text GivesBody { get; private set; }
        public Text Note { get; private set; }
        public Text Msg { get; private set; }
        public Button StartButton { get; private set; }
        /// OPEN CITY VIEW, shown only in a district (the garage is reached by the orbit card's GO TO GARAGE and Esc: kr0 desk 18adab84).
        public Button CityViewButton { get; private set; }
        Text startText; RectTransform startLock;
        public bool StartLockShown => startLock.gameObject.activeSelf;
        // district header and step card
        public Text DistrictTitle { get; private set; }
        public Text DistrictTag { get; private set; }
        public Button LeaveButton { get; private set; }
        /// LEAVE OP on the orbit card, shown while the selected district's op is in progress.
        public Button OrbitLeaveButton { get; private set; }
        public Text Hint => hint;
        public Text StepHead { get; private set; }
        public Text StepName { get; private set; }
        public Text StepJob { get; private set; }
        public Text StepWaits { get; private set; }
        public Text StepNote { get; private set; }
        public Text StepMsg { get; private set; }
        public StepHolo Holo { get; private set; }
        public Button DeployButton { get; private set; }
        Text deployText; RectTransform deployLock;
        // the world's labels
        sealed class Tag3 { public RectTransform Rt; public Image Back; public Text Text; public Button Button; public RectTransform Lock; }
        readonly Tag3[] markers = new Tag3[Ops.Count + 1];
        readonly Tag3[] nodeTags = new Tag3[MaxNodes];
        Tag3 insertionTag;
        Image black; Text hint; RectTransform header, stepCard, orbitCard;
        public Text BankText { get; private set; }
        public Text CrackText { get; private set; }
        public Image CrackFill { get; private set; }
        Image crackPlate;
        Image bankRt; DaoFeed daoFeed;
        readonly OpeningCinema cinema = new OpeningCinema();
        System.Action cinemaDone;
        public bool CrackShown => crackPlate != null && crackPlate.gameObject.activeSelf;
        public GameObject Default => state.Phase == MapPhase.Orbit ? StartButton.gameObject : DeployButton.gameObject;
        public RectTransform OrbitCardRect => orbitCard;
        public RectTransform HeaderRect => header;
        public RectTransform StepCardRect => stepCard;
        public RectTransform CrackRect => crackPlate != null ? crackPlate.rectTransform : null;
        public Button MarkerButton(int id) => markers[id].Button;
        public RectTransform MarkerTag(int id) => markers[id].Rt;
        public RectTransform NodeTag(int i) => nodeTags[i].Rt;
        public RectTransform InsertionTag => insertionTag.Rt;
        /// A locked marker wears a small lock (kr0 desk 9f0eaa5d).
        public bool MarkerLocked(int id) => markers[id].Lock != null && markers[id].Lock.gameObject.activeSelf;
        /// The INSERTION tag is lit (cream) while the district's op has not started (kr0 desk 4815dd1a).
        public bool InsertionLit { get; private set; }
        /// The route strip on the orbit card: one chip per step (kr0 desk 3b8a25c6).
        public RectTransform StripRoot { get; private set; }
        public int StripChips => stripCount;
        public StepKind StripKind(int i) => stripKinds[i];
        public RawImage BossPortrait { get; private set; }
        public Text BossCaption { get; private set; }
        public Button NodeButton(int i) => nodeTags[i].Button;
        public string NodeLabel(int i) => nodeTags[i].Text.text;
        public string MarkerLabel(int id) => markers[id].Text.text;
        public float BlackAlpha => black.color.a;

        public static CityMapScreen Create(HlGame g)
        {
            var c = HlUi.Canvas("HlCityMap", 30); if (g != null) c.transform.SetParent(g.transform, false);   // the garage's order: one of them shows at a time
            var s = c.gameObject.AddComponent<CityMapScreen>(); s.game = g;
            s.world = OrbitWorld.Create(g != null ? g.transform : null);
            s.Build();
            CityMapFx.Attach(s);   // the feel layer (juicer): pulses, drift, flashes, card pops, sounds; reads the map, never changes it
            s.Cursors = CoopCursors.Attach(s, s.rootRt, () => g != null && g.Link != null ? g.Link.Peer : null);   // co-op: the partners' hands (slice D)
            c.gameObject.SetActive(false); s.world.gameObject.SetActive(false);
            return s;
        }

        void OnDestroy() { if (world != null) NetsightMesh.Kill(world.gameObject); }

        // ---- building

        void Build()
        {
            rootRt = HlUi.Node(transform, "CityMap");
            var labels = HlUi.Node(rootRt, "Labels");
            for (int id = 0; id <= Ops.Count; id++) { int cid = id; markers[id] = MakeTag(labels, 230, 58, () => ClickMarker(cid)); markers[id].Lock = Lock(markers[id].Rt, new Vector2(-96, 12), 0.8f); }
            for (int i = 0; i < MaxNodes; i++) { int ci = i; nodeTags[i] = MakeTag(labels, 190, 40, () => ViewStep(ci)); }
            insertionTag = MakeTag(labels, 150, 36, null); insertionTag.Text.text = "INSERTION";

            // kr0 desk 7a0277a0: no CITY MAP title and no KREW SIGNAL count; the header card below is the map's top bar
            var bk = bankRt = HlUi.Img(rootRt, "Bank", HlUi.Panel, Ink, BankAt, BankSize, new Vector2(0.5f, 0.5f));
            BankText = HlUi.Label(bk.rectTransform, "", 28, Cream, Vector2.zero, new Vector2(BankSize.x - 10, 48), TextAnchor.MiddleCenter, true);
            BuildCrack(rootRt);   // GDD-D158: the op meter
            daoFeed = DaoFeed.Build(rootRt, () => DaoFeedShows(game), () => game.ReplayDao());   // GDD-D222 (2): Dao's webcam, top left; in co-op too (slice D2: briefings play only for the clicker)

            BuildOrbitCard();
            BuildDistrictUi();

            // kr0 desk e47f87c8 and 18adab84: no BACK TO GARAGE (GO TO GARAGE and Esc do it) and no ORBIT button; a district has OPEN CITY VIEW
            CityViewButton = HlUi.Button(rootRt, CityViewLabel, CityViewAt, CityViewSize, Pink, () => PressOrbit(), 28);
            hint = HlUi.Label(rootRt, "", 18, Cream, HintDistrictAt, new Vector2(760, 28), TextAnchor.MiddleCenter, false, 1.5f);

            foreach (var s in new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, -1) })   // the pink corner brackets of every Netsight screen
            {
                var p = new Vector2(s.x * 920, s.y * 500);
                HlUi.Img(rootRt, "Bracket", null, Pink, p + new Vector2(-s.x * 16, 0), new Vector2(36, 6), new Vector2(0.5f, 0.5f));
                HlUi.Img(rootRt, "Bracket", null, Pink, p + new Vector2(0, -s.y * 16), new Vector2(6, 36), new Vector2(0.5f, 0.5f));
            }
            black = HlUi.Img(rootRt, "Black", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            DropText = HlUi.Label(black.transform, "", 44, Cream, Vector2.zero, new Vector2(1400, 200), TextAnchor.MiddleCenter, true, 2f); DropText.raycastTarget = false;   // co-op: the room's countdown on the black (slice D2)
            PilotStrip = HlUi.Label(rootRt, "", 20, Cream, StripAt, new Vector2(900, 30), TextAnchor.MiddleLeft, true, 1.5f); PilotStrip.raycastTarget = false; PilotStrip.supportRichText = true;
        }

        static RectTransform Card(Transform parent, Vector2 pos, Vector2 size)
        {
            var edge = HlUi.Img(parent, "Edge", HlUi.Panel, Ink, pos, size + new Vector2(8, 8), new Vector2(0.5f, 0.5f));
            var card = HlUi.Img(edge.rectTransform, "Card", HlUi.Panel, Cream, Vector2.zero, size, new Vector2(0.5f, 0.5f));
            edge.raycastTarget = true;   // a click on a card never reaches the map under it
            return card.rectTransform;
        }

        Tag3 MakeTag(Transform parent, float w, float h, Action click)
        {
            var t = new Tag3();
            t.Back = HlUi.Img(parent, "Tag", HlUi.Panel, ChipBack, Vector2.zero, new Vector2(w, h), new Vector2(0.5f, 0.5f)); t.Rt = t.Back.rectTransform;
            t.Text = HlUi.Label(t.Rt, "", 20, Cream, Vector2.zero, new Vector2(w - 10, h - 4), TextAnchor.MiddleCenter, true);
            if (click != null)
            {
                t.Back.raycastTarget = true;
                t.Button = t.Back.gameObject.AddComponent<Button>(); t.Button.transition = Selectable.Transition.None;
                var nav = t.Button.navigation; nav.mode = Navigation.Mode.None; t.Button.navigation = nav;   // keys reach it; Tab stays on the cards' buttons
                t.Button.onClick.AddListener(() => click());
                t.Back.gameObject.AddComponent<UiHoverTick>();
            }
            return t;
        }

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

        const int MaxStrip = 6;
        Image[] stripChips = new Image[MaxStrip], stripIcons = new Image[MaxStrip]; Text[] stripMarks = new Text[MaxStrip], stripCaps = new Text[MaxStrip], stripArrows = new Text[MaxStrip];
        readonly StepKind[] stripKinds = new StepKind[MaxStrip]; int stripCount;

        // kr0 reports 29ed79b3 and 99907a29 (2026-12-07): the orbit card is a dossier: an ink title band (kicker, name, state line) with a pink
        // rule under it, then three columns on the cream: THE JOB (objective, small print), ROUTE and WHAT IT GIVES, and AT THE UPLINK (the
        // guard's portrait and name) over the button. Every text box shrinks to fit, so no line runs into the next.
        public const float BandH = 92f;
        public static readonly float[] ColX = { -375f, 50f, 430f }, ColW = { 370f, 400f, 270f };
        public Text JobHead { get; private set; }
        public Text RouteHead { get; private set; }
        public Image StateBar { get; private set; }

        static Text Fit(Text t, int min) { t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; return t; }
        static Text SectionHead(Transform card, string text, Vector2 at, float w) { var t = HlUi.Label(card, text, 17, Blue, at, new Vector2(w, 22), TextAnchor.MiddleLeft, true); t.raycastTarget = false; return t; }
        static void Band(RectTransform card, Vector2 size, float h)
        {
            HlUi.Img(card, "Band", HlUi.Panel, Ink, new Vector2(0, size.y / 2 - h / 2), new Vector2(size.x, h), new Vector2(0.5f, 0.5f));
            HlUi.Img(card, "BandRule", null, Pink, new Vector2(0, size.y / 2 - h - 2), new Vector2(size.x, 4), new Vector2(0.5f, 0.5f));
        }

        void BuildOrbitCard()
        {
            orbitUi = HlUi.Node(rootRt, "Orbit");
            var card = orbitCard = Card(orbitUi, OrbitCardAt, OrbitCardSize);
            float top = OrbitCardSize.y / 2, left = -OrbitCardSize.x / 2 + 30;
            Band(card, OrbitCardSize, BandH);
            // the band: kicker and name on the left, the state line on the right with its colour bar
            Head = HlUi.Label(card, "", 18, Cyan, new Vector2(left + 330, top - 22), new Vector2(660, 24), TextAnchor.MiddleLeft, true);
            Title = HlUi.Label(card, "", 50, Cream, new Vector2(left + 330, top - 58), new Vector2(660, 56), TextAnchor.MiddleLeft, true);
            Sub = Fit(HlUi.Label(card, "", 20, Amber, new Vector2(OrbitCardSize.x / 2 - 30 - 230, top - BandH / 2), new Vector2(460, 60), TextAnchor.MiddleRight, true), 14);
            StateBar = HlUi.Img(card, "StateBar", null, Amber, new Vector2(OrbitCardSize.x / 2 - 16, top - BandH / 2), new Vector2(6, BandH - 28), new Vector2(0.5f, 0.5f));
            float bodyTop = top - BandH - 4, headY = bodyTop - 24;
            // the column rules
            for (int i = 0; i < 2; i++)
                HlUi.Img(card, "ColRule", null, new Color(Ink.r, Ink.g, Ink.b, 0.18f), new Vector2((ColX[i] + ColW[i] / 2 + ColX[i + 1] - ColW[i + 1] / 2) / 2, (bodyTop - OrbitCardSize.y / 2) / 2 - 2), new Vector2(2, bodyTop + OrbitCardSize.y / 2 - 36), new Vector2(0.5f, 0.5f));
            // THE JOB
            JobHead = SectionHead(card, "THE JOB", new Vector2(ColX[0], headY), ColW[0]);
            ObjectiveText = Fit(HlUi.Label(card, "", 22, Ink, new Vector2(ColX[0], headY - 72), new Vector2(ColW[0], 112), TextAnchor.UpperLeft), 15);
            Note = Fit(HlUi.Label(card, "", 17, Magenta, new Vector2(ColX[0], -OrbitCardSize.y / 2 + 60), new Vector2(ColW[0], 46), TextAnchor.LowerLeft), 13);
            Msg = Fit(HlUi.Label(card, "", 17, Ink, new Vector2(ColX[0], -OrbitCardSize.y / 2 + 22), new Vector2(ColW[0], 26), TextAnchor.MiddleLeft), 13);
            // ROUTE (one icon per step: LIBERATE > ? > UPLINK, kr0 desk 3b8a25c6) and WHAT IT GIVES
            RouteHead = SectionHead(card, "ROUTE", new Vector2(ColX[1], headY), ColW[1]);
            StripRoot = HlUi.Node(card, "Route"); StripRoot.anchorMin = StripRoot.anchorMax = StripRoot.pivot = new Vector2(0.5f, 0.5f); StripRoot.sizeDelta = Vector2.zero; StripRoot.anchoredPosition = new Vector2(0, headY - 52);
            for (int i = 0; i < MaxStrip; i++)
            {
                stripChips[i] = HlUi.Img(StripRoot, "Chip", HlUi.Panel, ChipBack, Vector2.zero, new Vector2(46, 46), new Vector2(0.5f, 0.5f));
                stripIcons[i] = HlUi.Img(stripChips[i].rectTransform, "Icon", null, Cream, Vector2.zero, new Vector2(32, 32), new Vector2(0.5f, 0.5f));
                stripMarks[i] = HlUi.Label(stripChips[i].rectTransform, "?", 32, Cream, Vector2.zero, new Vector2(44, 44), TextAnchor.MiddleCenter, true); stripMarks[i].raycastTarget = false;
                stripCaps[i] = Fit(HlUi.Label(StripRoot, "", 14, InkSoft, new Vector2(0, -36), new Vector2(86, 18), TextAnchor.MiddleCenter, true), 10); stripCaps[i].raycastTarget = false;
                stripArrows[i] = HlUi.Label(StripRoot, "›", 30, Ink, Vector2.zero, new Vector2(30, 40), TextAnchor.MiddleCenter, true); stripArrows[i].raycastTarget = false;
            }
            GivesHead = Fit(HlUi.Label(card, "", 17, Blue, new Vector2(ColX[1], headY - 124), new Vector2(ColW[1], 22), TextAnchor.MiddleLeft, true), 12);
            GivesBody = Fit(HlUi.Label(card, "", 19, InkSoft, new Vector2(ColX[1], headY - 172), new Vector2(ColW[1], 70), TextAnchor.UpperLeft), 13);
            // AT THE UPLINK: the guard's canon portrait (the bestiary's) and name, over the button
            GuardLine = Fit(HlUi.Label(card, "", 17, Blue, new Vector2(ColX[2], headY), new Vector2(ColW[2], 22), TextAnchor.MiddleLeft, true), 12);
            {
                var frame = HlUi.Img(card, "Boss", HlUi.Panel, Ink, new Vector2(ColX[2] - ColW[2] / 2 + 44, headY - 56), new Vector2(88, 88), new Vector2(0.5f, 0.5f));
                BossPortrait = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                BossPortrait.transform.SetParent(frame.rectTransform, false);
                var pr = BossPortrait.rectTransform; pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f); pr.anchoredPosition = Vector2.zero; pr.sizeDelta = new Vector2(80, 80);
                BossPortrait.raycastTarget = false;
                BossCaption = Fit(HlUi.Label(card, "", 22, Ink, new Vector2(ColX[2] + 48, headY - 56), new Vector2(ColW[2] - 100, 80), TextAnchor.MiddleLeft, true), 14);
            }
            StartButton = HlUi.Button(card, "DIVE IN", new Vector2(ColX[2], -OrbitCardSize.y / 2 + 66), new Vector2(ColW[2], 80), Pink, () => PressStart(), 36);
            startText = StartButton.GetComponentInChildren<Text>();
            { var cs = StartButton.colors; cs.disabledColor = new Color(0.9f, 0.9f, 0.9f, 1f); StartButton.colors = cs; }   // opaque when off: no pink focus through a locked button
            startLock = Lock(StartButton.transform, new Vector2(-ColW[2] / 2 + 26, 0));
            OrbitLeaveButton = HlUi.Button(card, "LEAVE OP", new Vector2(ColX[2], -OrbitCardSize.y / 2 + 132), new Vector2(ColW[2], 32), HlUi.Dark, () => PressLeave(), 15, false);   // the op in progress can be left from orbit too (it may not dive: the release gate)
        }

        /// Lays the route strip out for n steps across the ROUTE column (the chips close up when there are many).
        void LayStrip(int n)
        {
            float span = ColW[1] - 50f, step = n > 1 ? Mathf.Min(96f, span / (n - 1)) : 0f, x0 = ColX[1] - ColW[1] / 2 + 25f;
            for (int i = 0; i < MaxStrip; i++)
            {
                float x = x0 + i * step;
                stripChips[i].rectTransform.anchoredPosition = new Vector2(x, 0);
                stripCaps[i].rectTransform.anchoredPosition = new Vector2(x, -36); stripCaps[i].rectTransform.sizeDelta = new Vector2(Mathf.Max(56f, step - 4f), 18);
                stripArrows[i].rectTransform.anchoredPosition = new Vector2(x + step / 2, 0);
            }
        }

        static RectTransform Lock(Transform parent, Vector2 at, float scale = 1f)
        {
            var body = HlUi.Img(parent, "Lock", HlUi.Panel, LockGlyph, at + new Vector2(0, -4), new Vector2(26, 20), new Vector2(0.5f, 0.5f));
            HlUi.Img(body.rectTransform, "Shackle", HlUi.Ring, LockGlyph, new Vector2(0, 15), new Vector2(20, 20), new Vector2(0.5f, 0.5f));
            body.rectTransform.localScale = Vector3.one * scale;
            body.gameObject.SetActive(false);
            return body.rectTransform;
        }

        // kr0 report 99907a29 (2026-12-07): the district's name is part of the viewer, not a card: a Netsight caption over the block (cream
        // name between two cyan rules, the state line under it), and LEAVE OP moves onto the step card. The step card is a dossier like the
        // orbit card: an ink band with the step and its name, then THE JOB, WHAT WAITS, the hologram, the small print and DEPLOY, each in
        // its own box so no text runs into the hologram.
        public Text StepJobHead { get; private set; }
        public Text StepWaitsHead { get; private set; }
        public const float StepBandH = 104f;

        void BuildDistrictUi()
        {
            districtUi = HlUi.Node(rootRt, "District");
            var title = HlUi.Node(districtUi, "Title");   // the fx's pop and fade group sits on this wrapper (CityMapFx.Group takes the header's parent), so it scales about the caption
            title.anchorMin = title.anchorMax = title.pivot = new Vector2(0.5f, 0.5f); title.anchoredPosition = HeaderAt; title.sizeDelta = HeaderSize;
            var h = header = HlUi.Node(title, "Caption");
            h.anchorMin = h.anchorMax = h.pivot = new Vector2(0.5f, 0.5f); h.anchoredPosition = Vector2.zero; h.sizeDelta = HeaderSize;
            DistrictTitle = HlUi.Label(h, "", 58, Cream, new Vector2(0, 16), new Vector2(520, 64), TextAnchor.MiddleCenter, true, 2f);
            DistrictTitle.raycastTarget = false;
            foreach (float x in new[] { -315f, 315f })
            {
                HlUi.Img(h, "Rule", null, Cyan, new Vector2(x, 16), new Vector2(110, 3), new Vector2(0.5f, 0.5f));
                HlUi.Img(h, "Tick", null, Cyan, new Vector2(x + Mathf.Sign(x) * 55, 16), new Vector2(3, 18), new Vector2(0.5f, 0.5f));
            }
            DistrictTag = HlUi.Label(h, "", 20, Amber, new Vector2(0, -34), new Vector2(740, 28), TextAnchor.MiddleCenter, true, 1.5f);
            DistrictTag.raycastTarget = false;

            var c = stepCard = Card(districtUi, StepCardAt, StepCardSize);
            float top = StepCardSize.y / 2, w = StepCardSize.x - 50;
            Band(c, StepCardSize, StepBandH);
            StepHead = HlUi.Label(c, "", 18, Cyan, new Vector2(0, top - 26), new Vector2(w, 24), TextAnchor.MiddleLeft, true);
            StepName = Fit(HlUi.Label(c, "", 42, Cream, new Vector2(0, top - 66), new Vector2(w, 52), TextAnchor.MiddleLeft, true), 26);
            float y = top - StepBandH - 4;
            StepJobHead = SectionHead(c, "THE JOB", new Vector2(0, y - 22), w);
            StepJob = Fit(HlUi.Label(c, "", 21, Ink, new Vector2(0, y - 84), new Vector2(w, 100), TextAnchor.UpperLeft), 14);
            StepWaitsHead = SectionHead(c, "WHAT WAITS", new Vector2(0, y - 150), w);
            StepWaits = Fit(HlUi.Label(c, "", 19, InkSoft, new Vector2(0, y - 206), new Vector2(w, 88), TextAnchor.UpperLeft), 13);
            Holo = StepHolo.Build(c, new Vector2(0, y - 380));
            StepNote = Fit(HlUi.Label(c, "", 17, Magenta, new Vector2(0, -top + 222), new Vector2(w, 44), TextAnchor.UpperLeft), 13);
            StepMsg = Fit(HlUi.Label(c, "", 17, Ink, new Vector2(0, -top + 180), new Vector2(w, 30), TextAnchor.MiddleCenter), 13);
            LeaveButton = HlUi.Button(c, "LEAVE OP", new Vector2(0, -top + 140), new Vector2(410, 34), HlUi.Dark, () => PressLeave(), 15, false);   // kr0 desk 4815dd1a: no SAVE CODE here
            DeployButton = HlUi.Button(c, "DEPLOY", new Vector2(0, -top + 68), new Vector2(410, 96), Pink, () => PressDeploy(), 38);
            deployText = DeployButton.GetComponentInChildren<Text>();
            { var cs = DeployButton.colors; cs.disabledColor = new Color(0.9f, 0.9f, 0.9f, 1f); DeployButton.colors = cs; }
            deployLock = Lock(DeployButton.transform, new Vector2(-178, 0));
        }

        // ---- showing

        OpProgress Progress => game != null && game.Campaign != null ? game.Campaign.Progress : null;
        /// The opening is running: only the garage is open (GDD-D181).
        public bool Opening => game != null && game.OpeningActive;

        // ---- the opening's cinematic (kr0 2026-12-01, desk c486cf57): the map as a short scene, not a menu
        /// The cinematic is running (an animation with nothing to click, kr0 2026-12-02): the orbit card, every marker chip, the back button, Dao's feed, the bank, the crackdown chip and the key hint are hidden, the garage marker is
        /// the selected, amber one, and no key or click picks anything.
        public bool Cinematic => cinema.Running;
        public CinemaPhase CinemaPhase => cinema.Phase;
        public DaoFeed Feed => daoFeed;
        public Image BankChip => bankRt;
        public RectTransform OrbitRoot => orbitUi;

        /// Eases the camera in on the planet, pulses the garage, zooms into it and fades; done runs at the end of the fade (the game's ShowGarage).
        public void PlayCinema(System.Action done)
        {
            Sync(); state.Phase = MapPhase.Orbit; state.District = Garage; state.Seq++;
            cinemaDone = done; cinema.Start(); msg = "";
            world.EaseIn(cinema.Advance);
            Refresh();
        }

        /// A press during the cinematic: the camera move snaps to its end, or the timed beat ends. One beat a press; the cinematic is never skipped.
        public void Hurry()
        {
            if (!Cinematic) return;
            if (world.Busy) world.Snap(); else cinema.Hurry();
        }

        void CinemaTick(float dt)
        {
            if (cinema.Tick(dt) && cinema.Phase == CinemaPhase.Zoom) world.ZoomTo(Garage, cinema.Advance);
            if (cinema.Phase == CinemaPhase.Fade || cinema.Phase == CinemaPhase.Done) SetBlack(cinema.FadeShare);
            if (cinema.Phase == CinemaPhase.Done) { var d = cinemaDone; cinemaDone = null; cinema.Stop(); d?.Invoke(); }
        }

        void ApplyCinema()
        {
            bool on = !Cinematic;
            if (CityViewButton != null) Set(CityViewButton, on && state.Phase != MapPhase.Orbit);
            if (daoFeed != null) Set(daoFeed, on);
            if (bankRt != null) Set(bankRt, on);
        }
        public bool GarageSelected => Selected == Garage;

        void Sync() { state.Progress = Progress; state.Opening = Opening; state.Playable = OpFlow.Playable; }

        public void Show(bool on)
        {
            if (on) { Sync(); if (!Shared || !sharedOpened) state.Open(); sharedOpened = Shared; msg = ""; blackOn = false; started = false; PlaceForPhase(); }
            gameObject.SetActive(on);
            if (world.gameObject.activeSelf != on) world.gameObject.SetActive(on);
            if (on) Refresh();
            if (!on) SetBlack(0f);
        }

        public NodeState State(int id) => Opening ? NodeState.Locked : StateOf(Progress, id);   // GDD-D181: every district stays locked until the garage beats are done
        public NodeState ShownState(int id) => Of(state.State(id));

        public void Refresh()
        {
            Sync();
            if (!Following && state.District != Garage && (Ops.Get(state.District) == null || Opening || (state.Phase != MapPhase.Orbit && state.State(state.District) == DistrictState.Locked && !(Progress != null && Progress.InOp && Progress.Op == state.District))))
            { state.District = CityMapState.DefaultDistrict(Progress, Opening); state.Seq++; if (state.Phase != MapPhase.Orbit) { state.Phase = MapPhase.Orbit; world.ShowOrbit(true); } }   // a guest shows the host's pick (slice D)
            var p = Progress;
            BankText.text = game != null && game.Campaign != null ? $"BANK {game.Campaign.Save.Bank}" : "BANK 0";
            FillCrack(p);
            for (int id = 0; id <= Ops.Count; id++) FillMarker(id, p);
            FillOrbitCard(p);
            FillDistrict(p);
            ShowParts();
        }

        Color MarkerColour(int id, OpProgress p)
        {
            if (id == Garage) return Pink;
            var s = state.State(id);
            return s == DistrictState.Done ? Pink : s == DistrictState.Locked ? StateRed : NodeSoon(p, id) ? Dim : Amber;
        }

        void FillMarker(int id, OpProgress p)
        {
            bool sel = id == state.District; var col = id == Garage && Cinematic ? Amber : MarkerColour(id, p);
            world.SetMarker(id, col, sel);
            var t = markers[id];
            t.Text.text = id == Garage ? $"{GarageName}\n<size=15>OPEN</size>" : $"{id} · {OpFlow.Name(Ops.Get(id).District).ToUpperInvariant()}\n<size=15>{(Opening ? "LOCKED" : NodeWord(p, id))}</size>";
            t.Text.color = sel ? Ink : col == StateRed ? Cream : col;
            t.Back.color = sel ? Cream : ChipBack;
            bool locked = Opening ? id != Garage : id != Garage && (state.State(id) == DistrictState.Locked || NodeSoon(p, id));
            if (t.Lock != null) t.Lock.gameObject.SetActive(locked);
        }

        void FillOrbitCard(OpProgress p)
        {
            int id = state.District;
            Msg.text = state.Phase == MapPhase.Orbit ? msg : "";
            bool garage = id == Garage; ShowOpRows(!garage);
            if (garage)
            {
                Head.text = "ALWAYS OPEN · THE KREW'S HOME BASE";   // kr0 report 99907a29: no "under the viaducts"
                Title.text = GarageName; Sub.text = "SPOOKY J · DZ33 · DAO"; Sub.color = Pink; StateBar.color = Pink;
                JobHead.text = "IN THE GARAGE";
                ObjectiveText.text = Opening ? "Get in your mech. Spooky J has spare frames, and Dz33 will calibrate your Netsight." : "Refit with Spooky J, set your Netsight powers with Dz33, see Dao.";
                Note.text = Opening ? "Every district opens once you have a mech and a calibrated Netsight." : "";
            }
            else
            {
                var op = Ops.Get(id);
                bool inOp = p != null && p.InOp && p.Op == id, locked = Opening || state.State(id) == DistrictState.Locked;
                bool next = !inOp && state.State(id) == DistrictState.Open && !NodeSoon(p, id);   // QA 2026-12-07 Q6: an op in progress is not NEXT (the sub line says IN PROGRESS)
                Head.text = $"{(next ? "NEXT" : "OP " + id)} · {op.Route.Length} STEPS";   // the name is the title under it
                Title.text = OpFlow.OpName(id).ToUpperInvariant();
                Sub.text = inOp ? $"{SubLine(p, id).Split('\n')[1]} · {UplinkWord(p, id)}"   // resuming: IN PROGRESS · STEP n OF m
                    : $"{(Opening ? "LOCKED" : NodeWord(p, id))} · {UplinkWord(p, id)}";   // kr0 report 99907a29: no district tag line
                Sub.color = StateBar.color = inOp ? Amber : SubColour(MarkerColour(id, p));
                JobHead.text = "THE JOB";
                ObjectiveText.text = Objectives[id];
                GuardLine.text = "AT THE UPLINK";
                FillStrip(id, p);
                GivesHead.text = "WHAT IT GIVES · " + Gives[id][0];
                GivesBody.text = Gives[id][1];
                Note.text = locked && !Opening ? LockedLine(id) : NoteFor(game != null ? game.Campaign : null, id);   // kr0 report 29ed79b3: a locked card says what opens it
            }
            { bool leave = !garage && p != null && p.InOp && p.Op == id; OrbitLeaveButton.gameObject.SetActive(leave); if (leave) HlUi.SetText(OrbitLeaveButton, $"LEAVE OP {id}"); }
            HlUi.SetText(StartButton, state.OrbitLabel(id));
            bool on = StartEnabled, soon = !garage && state.ComingSoon(id);
            StartButton.interactable = on;
            StartButton.image.color = on ? Pink : SoonGunmetal;
            startText.fontSize = soon || !on ? 22 : 36; startText.color = on ? Color.white : LockGlyph;
            startLock.gameObject.SetActive(!on);
        }

        void ShowOpRows(bool on) { GuardLine.gameObject.SetActive(on); RouteHead.gameObject.SetActive(on); GivesHead.gameObject.SetActive(on); GivesBody.gameObject.SetActive(on); StripRoot.gameObject.SetActive(on); BossPortrait.transform.parent.gameObject.SetActive(on); BossCaption.gameObject.SetActive(on); }

        // The state line's colour on the ink band: the marker's, with the State's red lifted so it reads on ink.
        static Color SubColour(Color marker) => marker == StateRed ? Hardlight.InkKit.Ink.Hex("ff6a5c") : marker;
        /// A locked district's small print: the district whose Uplink opens it (story order, kr0 report 29ed79b3).
        public static string LockedLine(int id)
        {
            var before = Ops.Get(id - 1);
            return before == null ? "Locked." : $"Opens when the {OpFlow.Name(before.District)}'s Uplink is taken.";
        }

        /// The op's route as icons, Liberate > ? > Uplink, each lit by its mark (done pink, next amber, ahead cream), and the guard's portrait.
        void FillStrip(int id, OpProgress p)
        {
            var op = Ops.Get(id); if (op == null) { stripCount = 0; return; }
            var rows = state.Rows(id); stripCount = Mathf.Min(rows.Length, MaxStrip); LayStrip(stripCount);
            for (int i = 0; i < MaxStrip; i++)
            {
                bool on = i < stripCount;
                stripChips[i].gameObject.SetActive(on); stripCaps[i].gameObject.SetActive(on); stripArrows[i].gameObject.SetActive(on && i < stripCount - 1);
                if (!on) continue;
                var r = rows[i]; stripKinds[i] = r.Kind;
                var col = r.Mark == StepMark.Done ? Pink : r.Mark == StepMark.Current ? Amber : Cream;
                bool glyph = StepIcons.Has(r.Kind);
                stripIcons[i].gameObject.SetActive(glyph); stripIcons[i].sprite = StepIcons.Of(r.Kind); stripIcons[i].color = col;
                stripMarks[i].gameObject.SetActive(!glyph); stripMarks[i].color = col;
                stripCaps[i].text = StepIcons.Caption(r.Kind);
            }
            var tex = StepIcons.Portrait(op.Boss);
            BossPortrait.texture = tex; BossPortrait.transform.parent.gameObject.SetActive(tex != null);
            var guard = GuardName(op.Boss); BossCaption.text = char.ToUpperInvariant(guard[0]) + guard.Substring(1);   // the name shows with or without a portrait
            BossCaption.rectTransform.anchoredPosition = new Vector2(tex != null ? ColX[2] + 48 : ColX[2], BossCaption.rectTransform.anchoredPosition.y);
            BossCaption.rectTransform.sizeDelta = new Vector2(tex != null ? ColW[2] - 100 : ColW[2], 80);
        }

        void FillDistrict(OpProgress p)
        {
            int id = state.District; var op = Ops.Get(id); if (op == null) return;
            DistrictTitle.text = OpFlow.Name(op.District).ToUpperInvariant();
            bool inOp = p != null && p.InOp && p.Op == id;
            DistrictTag.text = inOp ? $"OP {id} · {SubLine(p, id).Split('\n')[1]} · {UplinkWord(p, id)}" : $"OP {id} · {NodeWord(p, id)} · {UplinkWord(p, id)} · {op.Route.Length} STEPS";   // kr0 report 99907a29: no tag line
            DistrictTag.color = inOp ? Amber : SubColour(MarkerColour(id, p));
            if (Shared) inOp = inOp && !Following && state.RoomOp == id;   // fix pass M2: a guest's own op is not the room's; no LEAVE OP or SAVE CODE on its shared map
            LeaveButton.gameObject.SetActive(inOp); if (inOp) HlUi.SetText(LeaveButton, LeaveLabel(id));
            InsertionLit = !(p != null && p.InOp && p.Op == id);   // the op has not started: the way in glows (kr0 desk 4815dd1a)
            insertionTag.Text.color = InsertionLit ? Ink : Cream; insertionTag.Back.color = InsertionLit ? Cream : ChipBack;

            var rows = state.Rows(id);
            int v = Mathf.Clamp(state.Viewed, 0, rows.Length - 1);
            world.SetRoute(rows, v, r => NodeColour(r, rows.Length));
            for (int i = 0; i < MaxNodes; i++)
            {
                bool shown = i < rows.Length; nodeTags[i].Rt.gameObject.SetActive(shown);
                if (!shown) continue;
                var r = rows[i];
                nodeTags[i].Text.text = $"{i + 1} · {KindWord(r.Kind)}";
                nodeTags[i].Text.color = i == v ? Ink : r.Mark == StepMark.Done ? Pink : r.Mark == StepMark.Current ? Amber : Cream;
                nodeTags[i].Back.color = i == v ? Cream : ChipBack;
            }
            var row = rows[v];
            StepHead.text = $"STEP {v + 1} OF {rows.Length} · {(state.Skipped(id, v) ? SkippedWord : row.Mark == StepMark.Done ? "DONE" : row.Mark == StepMark.Current ? "NEXT" : "AHEAD")}";   // fix pass S3: the room plays past a ?
            StepName.text = StepTitle(row.Kind);
            StepJob.text = JobLine(row.Kind, op.Boss);
            StepWaits.text = WaitsLine(row.Kind, op.Boss);
            Holo.Show(row.Kind);
            StepNote.text = Shared ? CoopNote(game != null ? game.Campaign : null, id, state.DeployStep(id), state.Skipped(id, state.RoomStep)) : NoteFor(game != null ? game.Campaign : null, id);
            StepMsg.text = state.Phase != MapPhase.Orbit ? msg : "";
            bool room = Shared && (RoomCanDeploy || state.IsReady(CoopSlot));   // a district the host cannot play shows why on every map (OP n IN PROGRESS, LOCKED; fix pass M2)
            HlUi.SetText(DeployButton, room ? state.CoopDeployLabel(CoopConnected, CoopSlot, Who) : state.DeployLabel(id));   // GDD-D232 (4): the vote's words in a room
            bool on = room || (!Shared && DeployEnabled);
            DeployButton.interactable = on; DeployButton.image.color = on ? Pink : SoonGunmetal;
            deployText.fontSize = on ? 38 : 24; deployText.color = on ? Color.white : LockGlyph;
            deployLock.gameObject.SetActive(!on);
        }

        static Color NodeColour(StepRow r, int n)
        {
            if (r.Mark == StepMark.Done) return Pink;
            if (r.Uplink && r.Index == n - 1) return StateRed;   // the State's tall red tower until it is taken
            return r.Mark == StepMark.Current ? Amber : Cream;
        }

        void FillCrack(OpProgress p)
        {
            bool on = p != null && p.InOp && !Cinematic;
            if (crackPlate.gameObject.activeSelf != on) crackPlate.gameObject.SetActive(on);
            if (!on) return;
            CrackText.text = CrackLine(p.Op, p.Crack);
            CrackFill.fillAmount = Hardlight.Sim.HlTune.CrackTierShare(p.Crack);
            crackPlate.color = CrackdownStrip.Hard(Hardlight.Sim.HlTune.CrackTierOf(p.Crack)) ? CrackdownStrip.HardPlate : CrackdownStrip.Plate;
        }

        /// A Krew transmission is up over the map (kr0 report 85692b23: the orbit card and the step card hide under it).
        public bool Talking => game != null && game.Transmission.Busy;
        bool talkShown;

        // Which cards and world parts show: the orbit card in orbit, the district's header and step card in the district, nothing over a camera move.
        void ShowParts()
        {
            bool busy = Busy, orbit = state.Phase == MapPhase.Orbit, dist = state.Phase != MapPhase.Orbit;
            bool talk = talkShown = Talking;   // kr0 report 85692b23: a Krew transmission shows alone; the cards come back when it is gone
            Set(orbitUi, orbit && !busy && !Cinematic && !talk); Set(districtUi, state.Phase == MapPhase.District && !busy && !talk);
            world.ShowPart(orbit || busy, dist);
            string strip = Shared ? StripLine(state, CoopConnected, Who) : "";   // slice D2: who is in the room, where, and who voted
            if (PilotStrip.text != strip) PilotStrip.text = strip;
            if (orbit && !busy && !Cinematic) world.Focus(state.District);   // the view turns to put the selected marker more in view (kr0 desk 18adab84)
            ApplyCinema();
            hint.text = "";   // kr0 desk 6bee529f: no key descriptions on the map
        }
        static void Set(Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        // ---- the player's actions (each one an intent on the map's state)

        int actedFrame = -1;
        void Acted() => actedFrame = Time.frameCount;

        /// Whether the orbit card's button can be pressed: the garage always, a district when it can be dived into.
        public bool StartEnabled => state.District == Garage ? game != null : state.CanDive(state.District);
        public bool DeployEnabled => Ops.Get(state.District) != null && state.DeployEnabled(state.District);

        /// A click or key on a district (or the garage, 0): a locked one does nothing; an open or taken one becomes the selected one. True when it changed.
        public bool Select(int id)
        {
            if (state.Phase != MapPhase.Orbit || Busy || Cinematic) return false;
            if (Following) { if (id == state.District) return false; Remote(MapIntent.Pick, id); return true; }   // co-op guest: the host decides
            Sync();
            if (!state.Apply(MapIntent.Pick, id)) return false;
            msg = ""; Refresh();
            return true;
        }

        void ClickMarker(int id) { Acted(); if (Select(id)) Feel.UiSfx.Play(Feel.Sfx.UiClick); }

        /// The orbit card's button: GO TO GARAGE, or DIVE IN. Null, or why not.
        public string PressStart()
        {
            if (state.Phase != MapPhase.Orbit || Busy || Cinematic) return "not now";
            Acted();
            if (!StartEnabled) return "not available";
            if (state.District == Garage) { game.MapToGarage(); return null; }   // GDD-D181: GO TO GARAGE (each pilot to their own, GDD-D232 (5))
            if (Following) { Remote(MapIntent.Dive, 0); return null; }
            Sync();
            if (!state.Apply(MapIntent.Dive)) return "not available";
            msg = "";
            world.Dive(state.District, () => Refresh());
            Refresh();
            return null;
        }

        /// ORBIT: back up to the planet.
        public void PressOrbit()
        {
            if (Busy || Cinematic) return;
            Acted();
            if (Following) { if (state.Phase != MapPhase.Orbit) Remote(MapIntent.Orbit, 0); return; }
            if (!state.Apply(MapIntent.Orbit)) return;
            msg = ""; world.ShowOrbit(false); Refresh();
        }

        /// Shows step i's card (a node click or 1 to 6). True when it changed.
        public bool ViewStep(int i)
        {
            Acted();
            if (!Busy && Following) { if (state.Phase != MapPhase.District || i == state.Viewed || i >= world.NodeCount) return false; Remote(MapIntent.View, i); return true; }
            if (Busy || !state.Apply(MapIntent.View, i)) return false;
            Feel.UiSfx.Play(Feel.Sfx.UiClick);
            Refresh();
            return true;
        }

        /// DEPLOY: the rush and the black, then the op's current step; a ? next opens the stop at once. Null, or why not.
        public string PressDeploy()
        {
            if (state.Phase != MapPhase.District || Busy) return "not now";
            Acted(); Sync();
            if (Shared)   // GDD-D232 (4): in a room DEPLOY is this pilot's vote (press again to take it back); every connected pilot's starts the countdown
            {
                bool on = !state.IsReady(CoopSlot);
                if (Following) { Remote(on ? MapIntent.Deploy : MapIntent.Cancel, state.District); return null; }   // fix pass S1: a vote names its district
                if (on && !RoomCanDeploy) return "not available";
                state.Vote(CoopSlot, on); msg = ""; Refresh(); return null;
            }
            if (!DeployEnabled) return "not available";
            int id = state.District;
            if (state.DeployIsStop(id)) return StartOp(id);
            if (!state.Apply(MapIntent.Deploy)) return "not available";
            msg = ""; started = false;
            world.Rush(() => { blackOn = true; blackT = 0f; });
            Refresh();
            return null;
        }

        string StartOp(int id)   // not Start: Unity reads a Start(int) as a broken message and logs an error
        {
            var err = StartStep != null ? StartStep(id) : game.PickOp(id);
            if (err != null) { state.Apply(MapIntent.Cancel); blackOn = false; SetBlack(0f); world.ShowDistrict(); msg = err; if (gameObject.activeInHierarchy) Refresh(); }
            return err;
        }

        public string PressLeave()
        {
            var err = game.LeaveCurrentOp();
            Sync(); state.Apply(MapIntent.Left);
            msg = err ?? ""; Refresh();
            return err;
        }

        /// Esc: a camera move or the black finishes; the district goes back to orbit. False in orbit (HlGame opens the garage).
        public bool Back()
        {
            if (Shared && state.Phase == MapPhase.Deploying) { WithdrawVote(); return true; }   // slice D2: Esc in the room's countdown takes this pilot's vote back
            if (Cinematic) { Hurry(); return true; }
            if (Busy) { Snap(); return true; }
            if (state.Phase == MapPhase.District) { PressOrbit(); return true; }
            return false;
        }

        /// This pilot's DEPLOY vote off (co-op): the host's countdown stops and every map comes back to the district.
        public void WithdrawVote() { if (!state.IsReady(CoopSlot)) return; if (Following) Remote(MapIntent.Cancel, 0); else { state.Vote(CoopSlot, false); Refresh(); } }

        /// Finishes a camera move (and the black after a rush) now.
        public void Snap()
        {
            Acted();
            world.Snap();
            if (blackOn) Tick(BlackTime);
            else Refresh();
        }

        // ---- co-op (slice D, GDD-D232, TDD-D56): the host's machine owns the map's state and the room hears it (NetHost.SetMapState); a guest's
        // clicks go to the host as intents (Remote) and its view follows the host's MapState (TakeState). Any pilot can navigate: last action wins.

        /// The map is the room's (host or guest): showing it keeps the room's state instead of opening fresh.
        public bool Shared { get => shared; set { if (shared == value) return; shared = value; sharedOpened = false; state.UseRoom = value; } }   // M2: a shared map reads the room view
        bool shared, sharedOpened;
        /// Set while this machine is a guest on the shared map: an intent goes to the host and is not applied here.
        public Action<MapIntent, int> Remote;
        public bool Following => Remote != null;
        public CoopCursors Cursors { get; private set; }

        // ---- the room as this machine sees it (HlGame sets these each frame of a net session): my slot, the connected slots, the names
        public int CoopSlot;
        public byte CoopConnected;
        public Func<int, string> CoopName;
        public Text PilotStrip { get; private set; }
        public Text DropText { get; private set; }
        public static readonly Vector2 StripAt = new Vector2(-250, 392);
        /// The host can play the selected district as the room's op (its own campaign: open, no other op in progress, built).
        public bool RoomCanDeploy => Ops.Get(state.District) != null && state.DeployEnabled(state.District);
        /// Dao's feed shows whenever a campaign is loaded, co-op too; a click briefs only the clicker (GDD-D232, slice D2).
        public static bool DaoFeedShows(HlGame g) => g != null && g.Campaign != null;
        string Who(int slot) => CoopName != null ? CoopName(slot) : "PILOT " + (slot + 1);

        /// The room's countdown started on the host: the rush and the black here, the same view the guests follow.
        public void CoopStart() { var old = state.Phase; int d = state.District; if (state.CoopDeploy() && gameObject.activeInHierarchy) Follow(old, d, false); }
        /// The room's countdown stopped (an un-ready, a join): back to the district.
        public void CoopCancel() { var old = state.Phase; int d = state.District; if (state.Apply(MapIntent.Cancel) && gameObject.activeInHierarchy) Follow(old, d, false); }
        /// A word for the host's step card (the room's op could not be set).
        public void CoopNote(string line) { msg = line ?? ""; if (gameObject.activeInHierarchy) Refresh(); }
        /// The countdown on the black: DROPPING IN n and the room's mission line (empty hides it).
        public void SetCountdown(double secs, string line, bool starting = false)
        {
            string t = Shared && blackOn && (secs >= 0 || starting) ? CountdownWord(secs, starting) + (string.IsNullOrEmpty(line) ? "" : "\n<size=26>" + line + "</size>") : "";
            if (DropText.text != t) DropText.text = t;
        }
        /// DROPPING IN n while the room counts down; DEPLOYING from its last quarter second until the raid shows (the host builds the raid
        /// then; fix pass S2: never a held 1).
        public static string CountdownWord(double secs, bool starting) => starting || secs < 0.25 ? "DEPLOYING" : $"DROPPING IN {Mathf.CeilToInt((float)secs)}";

        /// The room's pilots: P1 name, MAP or IN THE GARAGE, READY. Empty out of a room.
        public static string StripLine(CityMapState m, byte connected, Func<int, string> who)
        {
            var sb = new System.Text.StringBuilder();
            for (int s = 0; s < CityMapState.MaxSlots; s++)
            {
                if ((connected >> s & 1) == 0) continue;
                if (sb.Length > 0) sb.Append("     ");
                var col = ColorUtility.ToHtmlStringRGB(CoopCursors.SlotColours[s]);
                sb.Append("<color=#").Append(col).Append(">P").Append(s + 1).Append(' ').Append(who != null ? who(s) : "PILOT " + (s + 1)).Append("</color> · ")
                  .Append(m.IsInGarage(s) ? "IN THE GARAGE" : "MAP");
                if (m.IsReady(s)) sb.Append(" · <color=#").Append(ColorUtility.ToHtmlStringRGB(Amber)).Append(">READY</color>");
            }
            return sb.ToString();
        }

        public const string SkippedWord = "? SKIPPED IN CO-OP", CountsLine = "COUNTS FOR YOUR OP", FreeLine = "FREE RAID · YOUR OP DOES NOT MOVE";

        /// GDD-D232 (3): the room's step moves this pilot's own op (the OpFlow.JoinRoomOp rule: the same op at that step, or its ? just before
        /// it; or no op and the room starts this one at step 1, open and not taken), or it plays as a free raid.
        public static bool CountsForMe(Campaign c, int opId, int play)
        {
            var p = c != null ? c.Progress : null; var op = Ops.Get(opId); if (p == null || op == null) return false;
            if (p.InOp) return p.Op == opId && (p.Step == play || (p.Step + 1 == play && Ops.IsRestStop(op.Route[p.Step])));
            return play == 0 && p.IsUnlocked(opId) && !p.IsDone(opId);
        }
        /// The step card's small print in a room: whether the step counts for this pilot, and a skipped ? (fix pass M2, S3).
        public static string CoopNote(Campaign c, int opId, int play, bool skippedStop) =>
            (CountsForMe(c, opId, play) ? CountsLine : FreeLine) + (skippedStop ? $". The room plays step {play + 1}: a ? is skipped in co-op." : ".");

        /// The host's own campaign into the room view each frame (roomOp, roomPlay: OpFlow.RoomOp). True when it changed (redrawn).
        public bool FillRoom(int roomOp, int roomPlay)
        {
            Sync(); bool ch = state.FillRoom(roomOp, roomPlay);
            if (ch && gameObject.activeInHierarchy && !Busy) Refresh();
            return ch;
        }
        /// The room's countdown is on this map's black (the co-op splash shows over it).
        public bool CoopBlack => Shared && blackOn && state.Phase == MapPhase.Deploying;

        /// The host's state for a room before its map was ever shown: the default district in orbit.
        public void PrimeShared() { if (sharedOpened) return; Sync(); state.Open(); sharedOpened = true; }

        /// The host's MapState arrived (guest): the view follows it, diving or backing out as the host's map did. Instant on a first look (a
        /// late join or a rejoin). False when the bytes did not read.
        public bool TakeState(byte[] encoded, bool instant = false)
        {
            var oldPh = state.Phase; int oldD = state.District;
            Sync();
            if (state.Decode(encoded) != null) return false;
            sharedOpened = true;
            if (gameObject.activeInHierarchy) Follow(oldPh, oldD, instant);
            return true;
        }

        /// A guest's intent on the host (slot: who sent it; last action wins). True when the map changed. A guest cannot deploy, cancel or
        /// leave an op through the room (DEPLOY is a vote, slice D2).
        public bool ApplyRemote(int slot, MapIntent k, int arg)
        {
            if (k == MapIntent.Deploy || k == MapIntent.Cancel)   // slice D2: a guest's DEPLOY is its vote (on, or off again); the host's map holds it
            {
                Sync();
                bool on = k == MapIntent.Deploy;
                if (on && (state.Phase != MapPhase.District || !RoomCanDeploy || arg != state.District)) return false;   // S1: a stale vote for a district no longer on screen is dropped
                bool ch = state.Vote(slot, on); if (ch && gameObject.activeInHierarchy) Refresh(); return ch;
            }
            if (k != MapIntent.Pick && k != MapIntent.Dive && k != MapIntent.Orbit && k != MapIntent.View) return false;
            if (blackOn || state.Phase == MapPhase.Deploying) return false;
            var oldPh = state.Phase; int oldD = state.District;
            Sync();
            if (!state.Apply(k, arg)) return false;
            if (gameObject.activeInHierarchy) Follow(oldPh, oldD, false);
            return true;
        }

        // The view after the state moved under it: the dive, the way back to orbit or a plain redraw.
        void Follow(MapPhase oldPh, int oldD, bool instant)
        {
            msg = "";
            if (state.Phase == MapPhase.Deploying)   // the room's countdown (slice D2): the rush, then the black with its count; the net starts the drop
            {
                if (oldPh != MapPhase.Deploying)
                {
                    started = true;
                    if (instant || oldPh == MapPhase.Orbit || oldD != state.District) { world.ShowDistrict(); blackOn = true; blackT = BlackTime; SetBlack(1f); }
                    else world.Rush(() => { blackOn = true; blackT = 0f; });
                }
                Refresh(); return;
            }
            if (oldPh == MapPhase.Deploying) { blackOn = false; SetBlack(0f); world.ShowDistrict(); oldPh = MapPhase.District; }   // the countdown stopped
            var ph = state.Phase == MapPhase.Deploying ? MapPhase.District : state.Phase;
            var was = oldPh == MapPhase.Deploying ? MapPhase.District : oldPh;
            if (ph == MapPhase.District && (was == MapPhase.Orbit || oldD != state.District))
            {
                if (instant || was != MapPhase.Orbit) { Refresh(); world.ShowDistrict(); }
                else { world.Dive(state.District, () => Refresh()); Feel.UiSfx.Play(Feel.Sfx.UiClick); }
            }
            else if (ph == MapPhase.Orbit && was != MapPhase.Orbit) world.ShowOrbit(instant);
            Refresh();
        }

        // Show: the camera where the state is (orbit, or over the district).
        void PlaceForPhase() { if (state.Phase == MapPhase.Orbit) world.ShowOrbit(true); else { Refresh(); world.ShowDistrict(); } }

        /// This pilot's pointer for the room (TDD-D56): on the planet in orbit, on the district's ground in the district (decimetres from its
        /// centre or origin), else on the 1920 x 1080 reference canvas. Off when the map is not up.
        public Hardlight.Netplay.MapCursor PointerCursor(Vector2 screen)
        {
            var c = new Hardlight.Netplay.MapCursor();
            if (!gameObject.activeInHierarchy) return c;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!overUi && !world.Busy)
            {
                if (state.Phase == MapPhase.Orbit && world.RayPlanet(screen, out var hp)) return WorldCursor(Hardlight.Netplay.MapCursor.Planet, hp - world.PlanetCentre);
                if (state.Phase == MapPhase.District && world.RayGround(screen, out var hg)) return WorldCursor(Hardlight.Netplay.MapCursor.Ground, hg - world.DistrictOrigin);
            }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRt, screen, null, out var at)) return c;
            c.Space = Hardlight.Netplay.MapCursor.Card; c.X = Hardlight.Netplay.MapCursor.Px(at.x); c.Y = Hardlight.Netplay.MapCursor.Px(at.y);
            return c;
        }
        static Hardlight.Netplay.MapCursor WorldCursor(byte space, Vector3 local) => new Hardlight.Netplay.MapCursor
            { Space = space, X = Hardlight.Netplay.MapCursor.Dm(local.x), Y = Hardlight.Netplay.MapCursor.Dm(local.y), Z = Hardlight.Netplay.MapCursor.Dm(local.z) };

        /// Where a partner's pointer is on this canvas (centre 0, 0), through this machine's own camera. False when it cannot show here: off the
        /// map, a planet point in the district (or a ground point in orbit), behind the camera, on the far side of the planet, or during a move.
        public bool CursorPoint(Hardlight.Netplay.MapCursor c, out Vector2 at)
        {
            at = default;
            if (!gameObject.activeInHierarchy || blackOn) return false;   // no hands on the countdown's black
            switch (c.Space)
            {
                case Hardlight.Netplay.MapCursor.Card: at = new Vector2(c.X, c.Y); return true;
                case Hardlight.Netplay.MapCursor.Planet:
                    {
                        if (state.Phase != MapPhase.Orbit || world.Busy) return false;
                        var w = world.PlanetCentre + new Vector3(c.X, c.Y, c.Z) * 0.1f;
                        if (!world.FacesCamera(w)) return false;
                        at = CanvasPoint(w, rootRt.rect.size, out bool front); return front;
                    }
                case Hardlight.Netplay.MapCursor.Ground:
                    {
                        if (state.Phase == MapPhase.Orbit || world.Busy) return false;
                        at = CanvasPoint(world.DistrictOrigin + new Vector3(c.X, c.Y, c.Z) * 0.1f, rootRt.rect.size, out bool front); return front;
                    }
                default: return false;
            }
        }

        // ---- time (real time: the map is a menu)

        bool blackOn, started; float blackT;
        void SetBlack(float a) { var c = black.color; if (!Mathf.Approximately(c.a, a)) { c.a = a; black.color = c; } black.raycastTarget = a > 0f; }

        /// One frame: the camera move, the black after the rush and its start, the labels on the world.
        public void Tick(float dt)
        {
            bool wasBusy = Busy;
            world.Tick(dt);
            if (blackOn)
            {
                blackT += dt; SetBlack(Mathf.Clamp01(blackT / BlackTime));
                if (blackT >= BlackTime && !started) { started = true; StartOp(state.District); }
            }
            if (cinema.Running) CinemaTick(dt);
            if (wasBusy != Busy) Refresh();
            if (talkShown != Talking) ShowParts();
            PlaceTags();
        }

        void Update()
        {
            if (game == null || game.Phase != Hardlight.Runtime.Phase.CityMap) return;
            var k = Keyboard.current;
            if (k != null && actedFrame != Time.frameCount && !game.KeysTaken)
            {
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) PressEnter();
                else for (int i = 0; i < MaxNodes; i++) if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { PressDigit(i); break; }
            }
            ClickWorld();
            Tick(Time.unscaledDeltaTime);
        }

        /// The map's own keys are live: no Settings or form, no credits, no transmission (it takes Enter itself), no focused text field, and
        /// no other focused button (the EventSystem submits that one). The same overlays HlGame.MenuInput gives Esc to first.
        public bool KeysOpen
        {
            get
            {
                if (game == null) return true;
                if (game.SettingsOpen || CreditsScreen.Up(game) || game.IntroUp) return false;   // kr0 2026-12-02: the intro reel over the map takes the keys
                var t = game.Transmission; if (t.Busy || t.EscFrame == Time.frameCount) return false;
                var es = EventSystem.current; var sel = es != null ? es.currentSelectedGameObject : null;
                if (sel != null && sel.activeInHierarchy)
                {
                    var f = sel.GetComponent<InputField>(); if (f != null && f.isFocused) return false;
                    var b = sel.GetComponent<Button>();
                    if (b != null && b.gameObject != Default && b.navigation.mode != Navigation.Mode.None) return false;   // the map's own labels have no navigation
                }
                return true;
            }
        }

        /// Enter: finishes a camera move, else DIVE IN (or GO TO GARAGE) in orbit and DEPLOY in the district. False when the keys are not the map's.
        public bool PressEnter()
        {
            if (!KeysOpen) return false;
            if (Cinematic) Hurry();
            else if (Busy) Snap(); else if (state.Phase == MapPhase.Orbit) PressStart(); else if (state.Phase == MapPhase.District) PressDeploy();
            return true;
        }

        /// A digit key (i = 0 for 1): a district in orbit (1 to 4), a step in the district (1 to 6).
        public bool PressDigit(int i)
        {
            if (!KeysOpen || Busy || Cinematic) return false;
            if (state.Phase == MapPhase.Orbit) { if (i < Ops.Count) ClickMarker(i + 1); return i < Ops.Count; }
            return state.Phase == MapPhase.District && ViewStep(i);
        }

        // A click on a marker or node itself (not only its label): the nearest one within PickRadius of the pointer.
        void ClickWorld()
        {
            var m = Mouse.current; if (m == null || !m.leftButton.wasPressedThisFrame || Busy || Cinematic) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRt, m.position.ReadValue(), null, out var at)) return;
            bool orbit = state.Phase == MapPhase.Orbit; int n = orbit ? Ops.Count + 1 : world.NodeCount; int best = -1; float bd = PickRadius;
            for (int i = 0; i < n; i++)
            {
                var c = CanvasPoint(orbit ? world.MarkerWorld(i) : world.NodeWorld(i), rootRt.rect.size, out bool front);
                float d = Vector2.Distance(c, at); if (front && d < bd) { bd = d; best = i; }
            }
            if (best < 0) return;
            if (orbit) ClickMarker(best); else ViewStep(best);
        }

        /// A world point in this canvas's space (centre 0, 0) for a canvas of the given size; front is false behind the camera.
        public Vector2 CanvasPoint(Vector3 world3, Vector2 canvasSize, out bool front)
        {
            var v = world.Cam.WorldToViewportPoint(world3); front = v.z > 0f;
            return new Vector2((v.x - 0.5f) * canvasSize.x, (v.y - 0.5f) * canvasSize.y);
        }
        /// The canvas size at a screen aspect (HlUi's Expand scaler: never smaller than 1920 x 1080).
        public static Vector2 CanvasSizeAt(float aspect) => aspect >= 16f / 9f ? new Vector2(1080f * aspect, 1080f) : new Vector2(1920f, 1920f / aspect);
        /// Step i's node on the canvas at a screen aspect (the tests' view of what PlaceTags does).
        public Vector2 NodeAt(int i, float aspect) { world.Cam.aspect = aspect; var p = CanvasPoint(world.NodeWorld(i), CanvasSizeAt(aspect), out _); world.Cam.ResetAspect(); return p; }
        public Vector2 MarkerAt(int id, float aspect) { world.Cam.aspect = aspect; var p = CanvasPoint(world.MarkerWorld(id), CanvasSizeAt(aspect), out _); world.Cam.ResetAspect(); return p; }

        // The labels follow their markers and nodes; they show only when the camera is still.
        void PlaceTags()
        {
            var size = rootRt.rect.size; bool busy = Busy;
            bool orbit = state.Phase == MapPhase.Orbit && !busy, dist = state.Phase == MapPhase.District && !busy;
            for (int id = 0; id <= Ops.Count; id++) Place(markers[id], world.MarkerWorld(id), size, orbit && !Cinematic, 40f);   // kr0 2026-12-02: the cinematic is an animation, nothing to click: no card or chip at all
            Declutter(orbit);
            for (int i = 0; i < MaxNodes; i++) if (i < world.NodeCount) Place(nodeTags[i], world.NodeWorld(i), size, dist, 34f); else Set(nodeTags[i].Rt, false);
            Place(insertionTag, world.InsertionWorld, size, dist, -26f);
        }

        // QA 2026-12-02: far districts bunch on the globe and their chips collided: the upper of two overlapping chips lifts clear of the lower one.
        void Declutter(bool orbit)
        {
            if (!orbit) return;
            for (int pass = 0; pass < 3; pass++)
                for (int a = 0; a <= Ops.Count; a++)
                    for (int b = a + 1; b <= Ops.Count; b++)
                    {
                        var ra = markers[a].Rt; var rb = markers[b].Rt;
                        if (!ra.gameObject.activeSelf || !rb.gameObject.activeSelf) continue;
                        Vector2 pa = ra.anchoredPosition, pb = rb.anchoredPosition, sa = ra.sizeDelta, sb = rb.sizeDelta;
                        float gap = (sa.y + sb.y) * 0.5f + 6f;
                        if (Mathf.Abs(pa.x - pb.x) >= (sa.x + sb.x) * 0.5f || Mathf.Abs(pa.y - pb.y) >= gap) continue;
                        var up = pa.y >= pb.y ? ra : rb; var low = up == ra ? rb : ra;
                        up.anchoredPosition = new Vector2(up.anchoredPosition.x, low.anchoredPosition.y + gap);
                    }
        }

        void Place(Tag3 t, Vector3 w, Vector2 size, bool on, float lift)
        {
            var c = CanvasPoint(w, size, out bool front);
            on &= front; Set(t.Rt, on);
            if (on) t.Rt.anchoredPosition = c + new Vector2(0, lift);
        }
    }
}
