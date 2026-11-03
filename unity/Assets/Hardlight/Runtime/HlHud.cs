using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // The comic-panel HUD in InkPoc's hand-drawn art: armour, heat and heavy bars, the crosshair with the GDD timing
    // ring, the grade, combo, wave and scrap, toasts, marks for off-screen shooters and the last enemies, the title
    // card and the end panel with Restart. Player-facing names are generic ("drone", "walker").
    public sealed class HlHud : MonoBehaviour
    {
        Font letter, shout;
        Sprite panel, border, ring, ringPlain, cross, fill;
        Image armor, heat, atb, timing, crossRing;
        Text heatLabel, atbLabel, grade, comboX, wave, scrap, toast, endTitle, endBody, help, bwLabel, netTitle;
        // the Netsight hand: three cards bottom centre (slot key, name, cost, verb, READY)
        readonly Image[] handCard = new Image[Loadout.HandSize]; readonly Text[] handText = new Text[Loadout.HandSize];
        readonly byte[] shownPower = new byte[Loadout.HandSize]; readonly bool?[] shownReady = new bool?[Loadout.HandSize]; readonly float[] handPop = new float[Loadout.HandSize];
        public static readonly Color CardReady = new Color(1f, 0.95f, 0.8f), CardIdle = new Color(0.62f, 0.6f, 0.56f);
        Image bw;
        RectTransform crosshair, comboRoot, titleRoot, endRoot, combatRoot, arrowsRoot;
        readonly List<Image> arrows = new List<Image>();
        float gradeT, toastT, comboPop;
        float bwPulse, prevBw = -1, chipShake;
        int shownCombo = -1, shownWave = int.MinValue, shownScrap = -1, shownBw = -1; bool? shownAuto;
        public Action OnRestart, OnStart;
        public Ui.PartnerCard Partner;                    // net play: the partner's card, arrow and brace tag
        string slotTag = "P1";
        public void SetLocalSlot(int slot) { slotTag = "P" + (slot + 1); armor.transform.parent.GetComponentInChildren<Text>().text = slotTag + " ARMOR"; }
        public bool TitleShown => titleRoot.gameObject.activeSelf;

        public static HlHud Create()
        {
            var go = new GameObject("HlHud");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            var hud = go.AddComponent<HlHud>();
            hud.Build();
            return hud;
        }

        void Build()
        {
            letter = Resources.Load<Font>("Fonts/PatrickHandSC-Regular");
            shout = Resources.Load<Font>("Fonts/Bangers-Regular");
            panel = InkUiArt.Panel(); border = InkUiArt.Panel(1f, false); ring = InkUiArt.Ring(); ringPlain = InkUiArt.Ring(7f, 0, 4f);
            cross = InkUiArt.Cross(); fill = InkUiArt.Fill();
            var paper = PInk.Hex("fbf6ea");

            combatRoot = Node(transform, "Combat");
            var p1 = Img(combatRoot, "P1", panel, paper, new Vector2(40, -36), new Vector2(470, 210), new Vector2(0, 1));
            armor = Bar(p1.rectTransform, "P1 ARMOR", PInk.Pink, -20);
            heat = Bar(p1.rectTransform, "P1 HEAT", PInk.Pink, -80); heatLabel = heat.transform.parent.GetComponentInChildren<Text>();
            atb = Bar(p1.rectTransform, "HEAVY", PInk.Cyan, -140); atbLabel = atb.transform.parent.GetComponentInChildren<Text>();
            // M3: the shared Netsight meter and the two powers
            var np = Img(combatRoot, "Net", panel, paper, new Vector2(40, -260), new Vector2(470, 100), new Vector2(0, 1));
            bw = Bar(np.rectTransform, "BANDWIDTH", PInk.Cyan, -20); bwLabel = bw.transform.parent.GetComponentInChildren<Text>();
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var card = Img(combatRoot, "Hand" + (i + 1), panel, CardIdle, new Vector2((i - 1) * 268, 70), new Vector2(256, 104), new Vector2(0.5f, 0));
                var tx = Label(card.rectTransform, "", letter, 23, PInk.Ink0, Vector2.zero, 0f);
                tx.rectTransform.sizeDelta = new Vector2(240, 100); tx.horizontalOverflow = HorizontalWrapMode.Wrap;
                handCard[i] = card; handText[i] = tx;
            }
            netTitle = Label(combatRoot, "NETSIGHT  ·  mouse moves the cursor  ·  1 2 3 CAST YOUR HAND  ·  TAB OR ESC TO CLOSE", shout, 40, PInk.Cyan, Vector2.zero, 3f);
            // wrapped to 860 px so it sits between the two left cards and the combo, never over the Heavy bar
            netTitle.fontSize = 34; netTitle.horizontalOverflow = HorizontalWrapMode.Wrap; netTitle.rectTransform.sizeDelta = new Vector2(860, 110);
            Anchor(netTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -200)); netTitle.gameObject.SetActive(false);

            arrowsRoot = Node(combatRoot, "Arrows");
            crosshair = Node(combatRoot, "Crosshair");
            crossRing = Img(crosshair, "Ring", ring, PInk.Pink, Vector2.zero, new Vector2(120, 120), new Vector2(0.5f, 0.5f));
            Img(crosshair, "Cross", cross, Color.white, Vector2.zero, new Vector2(96, 96), new Vector2(0.5f, 0.5f));
            timing = Img(crosshair, "Timing", ringPlain, PInk.Pink, Vector2.zero, new Vector2(120, 120), new Vector2(0.5f, 0.5f));
            grade = Label(crosshair, "PERFECT!", shout, 72, PInk.Pink, new Vector2(0, -120), 4f);
            grade.rectTransform.localRotation = Quaternion.Euler(0, 0, -6);

            Partner = Ui.PartnerCard.Create(combatRoot);
            comboRoot = Node(combatRoot, "Combo");
            comboRoot.anchorMin = comboRoot.anchorMax = new Vector2(1, 1); comboRoot.anchoredPosition = new Vector2(-150, -90);
            Label(comboRoot, "COMBO", shout, 60, Color.white, new Vector2(0, 30), 4f);
            comboX = Label(comboRoot, "x2", shout, 110, Color.white, new Vector2(0, -50), 5f);
            comboRoot.localRotation = Quaternion.Euler(0, 0, 4);

            wave = Label(combatRoot, "", shout, 52, paper, Vector2.zero, 3f);
            Anchor(wave.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -60));
            toast = Label(combatRoot, "", letter, 46, paper, Vector2.zero, 3f);
            Anchor(toast.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -130));
            var sp = Img(combatRoot, "Scrap", panel, paper, new Vector2(-40, 40), new Vector2(300, 90), new Vector2(1, 0));
            scrap = Label(sp.rectTransform, "SCRAP 0", shout, 50, PInk.Ink0, Vector2.zero, 0f);
            help = Label(combatRoot, "WASD WALK  ·  MOUSE AIM  ·  LMB MINIGUN  ·  RMB HOLD, RELEASE ON THE RING: HEAVY  ·  SHIFT DASH  ·  SPACE JETS  ·  F9 AUTOPILOT  ·  ESC PAUSE",
                letter, 24, paper, Vector2.zero, 2f);
            Anchor(help.rectTransform, new Vector2(0, 0), new Vector2(44, 24)); help.alignment = TextAnchor.LowerLeft;
            help.rectTransform.pivot = new Vector2(0, 0);

            // title card
            titleRoot = Node(transform, "Title");
            Img(titleRoot, "Shade", null, new Color(0.08f, 0.07f, 0.16f, 0.72f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var tp = Img(titleRoot, "Card", panel, paper, new Vector2(0, 40), new Vector2(1060, 560), new Vector2(0.5f, 0.5f));
            Label(tp.rectTransform, "Metr<color=#ff4f9a>0</color>niks", shout, 120, PInk.Ink0, new Vector2(0, 170), 0f);
            Label(tp.rectTransform, "HARDLIGHT RAID", shout, 84, PInk.Pink, new Vector2(0, 60), 3f);
            Label(tp.rectTransform, "Drop into the district. Hold the street, break the deck, survive five waves.\nExtract with the scrap. Die and it is gone.",
                letter, 34, PInk.Ink0, new Vector2(0, -50), 0f);
            Button(tp.rectTransform, "DROP IN", new Vector2(0, -190), () => OnStart?.Invoke());

            // end panel
            endRoot = Node(transform, "End");
            Img(endRoot, "Shade", null, new Color(0.08f, 0.07f, 0.16f, 0.6f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            var ep = Img(endRoot, "Card", panel, paper, new Vector2(0, 20), new Vector2(980, 460), new Vector2(0.5f, 0.5f));
            endTitle = Label(ep.rectTransform, "EXTRACTED", shout, 110, PInk.Pink, new Vector2(0, 120), 4f);
            endBody = Label(ep.rectTransform, "", letter, 38, PInk.Ink0, new Vector2(0, 0), 0f);
            Button(ep.rectTransform, "RESTART", new Vector2(0, -140), () => OnRestart?.Invoke());
            endRoot.gameObject.SetActive(false);
        }

        public void ShowTitle(bool on) { titleRoot.gameObject.SetActive(on); combatRoot.gameObject.SetActive(!on); }

        public void ShowEnd(Raid r)
        {
            endRoot.gameObject.SetActive(r != null && r.State != RaidState.Playing);
            if (r == null || r.State == RaidState.Playing) return;
            bool won = r.State == RaidState.Extracted;
            endTitle.text = won ? "EXTRACTED!" : "MECH DESTROYED";
            endTitle.color = won ? PInk.Cyan : PInk.Pink;
            int kills = 0; foreach (var m in r.Mechs) kills += m.Kills;
            endBody.text = won
                ? $"Five waves held. You banked {r.Banked} scrap.\n{kills} kills, {r.District.Broken + r.District.Fallen} pieces of the district down, {r.Clock:0} s."
                : $"Down on wave {r.Wave} of {RulesProfile.Default.Waves.Length}. The scrap you carried is lost.\n{kills} kills, {r.Clock:0} s.";
        }

        public void OnEvent(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.Heavy:
                    grade.text = e.G == Grade.Perfect ? "PERFECT!" : e.G == Grade.Good ? "GOOD" : "MISS";
                    grade.color = e.G == Grade.Perfect ? PInk.Pink : e.G == Grade.Good ? PInk.Cyan : PInk.Hex("a39d93");
                    gradeT = 0.8f; break;
                case HlEv.HeavyDenied: Toast("Heavy not charged"); break;
                case HlEv.Combo: comboPop = 1f; break;
                case HlEv.WaveStart: Toast(e.A == RulesProfile.Default.Waves.Length ? "Final wave" : $"Wave {e.A}"); break;
                case HlEv.WaveCleared: Toast(e.A > RulesProfile.Default.Waves.Length ? "Overtime cleared: extracting" : e.A == RulesProfile.Default.Waves.Length ? "Wave 5 cleared" : $"Wave {e.A} cleared"); break;
                case HlEv.Overheat: Toast("Overheated: guns locked"); break;
                case HlEv.ChunkFall: if (e.B == (int)ChunkKind.Span) Toast("Span coming down!"); break;
                case HlEv.EnemySpawn: if (e.V > 0) Toast("Elite walker inbound"); break;
                case HlEv.PowerDenied: Toast(e.V > 0 ? "No pillar under the cursor" : "Not enough Bandwidth"); chipShake = 0.3f; break;
                case HlEv.PowerCast: { var pw = (Power)e.B; var nm = NetsightView.Name(pw); Toast(nm.Substring(0, 1) + nm.Substring(1).ToLowerInvariant()); break; }
            }
        }

        void Toast(string s) { toast.text = s; toastT = 2.2f; }

        public void Tick(Raid r, int idx, Camera cam, Vector3 aim, bool autopilot, float alpha = 0)
        {
            var m = r.Mechs[idx];
            float dt = Time.deltaTime;
            armor.fillAmount = m.Armor / m.MaxArmor;
            heat.fillAmount = m.Heat / 100f;
            heat.color = m.Over > 0 ? PInk.Orange : PInk.Pink;
            heatLabel.text = m.Over > 0 ? "OVERHEAT!" : slotTag + " HEAT";
            atb.fillAmount = m.Atb / RulesProfile.Default.AtbFill;
            atbLabel.text = m.Retract > 0 ? "RETRACTING" : m.Atb >= RulesProfile.Default.AtbFill ? "HEAVY READY: RMB" : "HEAVY";
            // the ring: 2.4x the crosshair at the press, meets it (1.0) on the 1.0 s target
            bool charging = m.Ring >= 0;
            timing.enabled = charging;
            if (charging)
            {
                // drawn from the press tick plus the render time since the last tick, so it closes smoothly
                float rt = m.Ring + alpha * FixedClock.Dt;
                float s = (72f + (30f - 72f) * rt / RulesProfile.Default.RingTarget) / 30f;
                timing.rectTransform.localScale = Vector3.one * Mathf.Max(0.2f, s);
                var g = TimingRing.Judge(RulesProfile.Default, rt);
                timing.color = g == Grade.Perfect ? Color.white : g == Grade.Good ? PInk.Cyan : PInk.Pink;
            }
            crossRing.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.time * 20f);
            crossRing.color = m.Atb >= RulesProfile.Default.AtbFill ? PInk.Cyan : PInk.Pink;
            gradeT -= dt; grade.gameObject.SetActive(gradeT > 0);
            grade.rectTransform.localScale = Vector3.one * (1f + Mathf.Max(0, gradeT - 0.5f));
            comboPop = Mathf.MoveTowards(comboPop, 0, 3 * dt);
            comboRoot.gameObject.SetActive(m.Combo >= 2);
            comboRoot.localScale = Vector3.one * (1f + comboPop * 0.35f);
            int alive = 0; foreach (var e in r.Enemies) if (e.Alive) alive++;
            // strings only when a value changes (reviewer G2)
            int left = alive + r.Queue.Count, waveKey = r.Wave == 0 ? -1 : r.Done ? -2 : r.Wave * 1000 + left;
            if (m.Combo != shownCombo) { shownCombo = m.Combo; comboX.text = "x" + m.Combo; }
            if (waveKey != shownWave) { shownWave = waveKey; wave.text = r.Wave == 0 ? "GET READY" : r.Done ? "EXTRACTING" : $"WAVE {r.Wave}/{RulesProfile.Default.Waves.Length}   ·   {left} LEFT"; }
            if (m.Scrap != shownScrap) { shownScrap = m.Scrap; scrap.text = "SCRAP " + m.Scrap; }
            toastT -= dt; toast.gameObject.SetActive(toastT > 0);
            if (autopilot != shownAuto) { shownAuto = autopilot; help.text = autopilot ?"AUTOPILOT (F9 to take over)" : "WASD WALK  ·  MOUSE AIM  ·  LMB MINIGUN  ·  RMB HOLD, RELEASE ON THE RING: HEAVY  ·  SHIFT DASH  ·  SPACE JETS  ·  F9 AUTOPILOT  ·  ESC PAUSE"; }
            // the crosshair sits where the torso aims
            var sp = cam.WorldToScreenPoint(new Vector3(m.AimX, m.AimY, m.AimZ));
            var canvasRt = (RectTransform)transform;
            if (sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), null, out var centre))
                crosshair.anchoredPosition = centre;
            Arrows(r, m, cam);
            // M3
            float bwv = r.Bandwidth.Value;
            bw.fillAmount = bwv / HlTune.BandwidthMax;
            // a gain pulses the bar (a white flash that settles to cyan, and a small pop of the card)
            if (prevBw >= 0 && Hardlight.Runtime.Feel.PowerFx.Gained(prevBw, bwv)) bwPulse = 1f;
            prevBw = bwv;
            bwPulse = Mathf.MoveTowards(bwPulse, 0, 4f * dt);
            bw.color = Color.Lerp(PInk.Cyan, Color.white, bwPulse);
            bw.rectTransform.parent.localScale = Vector3.one * (1f + 0.04f * bwPulse);
            if ((int)bwv != shownBw) { shownBw = (int)bwv; bwLabel.text = $"BANDWIDTH {shownBw}"; }
            // the hand: an affordable power reads bold and bright with READY; one out of reach reads grey with its cost
            var hand = m.Loadout.Hand; if (!Loadout.HandValid(hand)) hand = Loadout.DefaultHand();
            chipShake = Mathf.MoveTowards(chipShake, 0, dt);
            float sh = Mathf.Sin(Time.unscaledTime * 70f) * 10f * (chipShake / 0.3f);
            for (int i = 0; i < Loadout.HandSize; i++)
            {
                var pw = (Power)hand[i]; float cost = Bandwidth.Cost(pw); bool ready = bwv + 1e-4f >= cost;
                if (shownPower[i] != hand[i] || shownReady[i] != ready)
                {
                    if (shownReady[i].HasValue && ready && shownPower[i] == hand[i]) handPop[i] = 1f;
                    shownPower[i] = hand[i]; shownReady[i] = ready;
                    handText[i].text = HandText(i + 1, pw, ready);
                    handText[i].color = ready ? PInk.Ink0 : PInk.Hex("5b564e");
                }
                handPop[i] = Mathf.MoveTowards(handPop[i], 0, 3f * dt);
                handCard[i].color = Color.Lerp(ready ? CardReady : CardIdle, Color.white, bwPulse * 0.6f);
                var rt = handCard[i].rectTransform;
                rt.anchoredPosition = new Vector2((i - 1) * 268 + sh, 70);
                rt.localScale = Vector3.one * (1f + 0.12f * handPop[i] + 0.03f * bwPulse);
            }
            bool open = m.InMap;
            if (netTitle.gameObject.activeSelf != open) netTitle.gameObject.SetActive(open);
            crosshair.gameObject.SetActive(!open);
            if (Partner != null) Partner.Tick(r, idx, cam);
        }

        public static string ChipText(int key, string name, float cost, bool ready) =>
            ready ? $"<b>{key}  {name}</b>  ({cost:0})  <color=#ff4f9a><b>READY</b></color>" : $"{key}  {name}  ({cost:0})";

        // One hand card: "[1] PING  20", the verb, and READY once the shared meter covers it.
        public static string HandText(int key, Power p, bool ready) =>
            $"<b>{key}  {NetsightView.Name(p)}</b>  {Bandwidth.Cost(p):0}\n{NetsightView.Verb(p)}\n" + (ready ? "<color=#ff4f9a><b>READY</b></color>" : "<color=#5b564e>short on Bandwidth</color>");

        // Off-screen marks: enemies that are shooting, charging or marked, pinned to the screen edge.
        void Arrows(Raid r, Mech m, Camera cam)
        {
            int n = 0;
            var rt = (RectTransform)transform; var size = rt.rect.size;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                bool threat = e.Marked || (e.Kind == EnemyKind.Drone && e.Cd < 0.5f) || e.State == EState.Tell || e.State == EState.Charge;
                if (!threat) continue;
                var vp = cam.WorldToViewportPoint(new Vector3(e.X, e.CentreY, e.Z));
                bool on = vp.z > 0 && vp.x > 0.03f && vp.x < 0.97f && vp.y > 0.03f && vp.y < 0.97f;
                if (on && !e.Marked) continue;
                var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f); if (vp.z < 0) d = -d;
                if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
                Vector2 pos;
                if (on) pos = new Vector2(d.x * size.x, d.y * size.y + 40);
                else { d.Normalize(); float k = Mathf.Min(0.44f * size.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), 0.42f * size.y / Mathf.Max(0.01f, Mathf.Abs(d.y))); pos = d * k; }
                if (n >= arrows.Count) arrows.Add(Img(arrowsRoot, "Arrow", ringPlain, PInk.Orange, Vector2.zero, new Vector2(46, 46), new Vector2(0.5f, 0.5f)));
                var a = arrows[n++];
                a.gameObject.SetActive(true);
                a.rectTransform.anchoredPosition = pos;
                a.color = e.Marked ? PInk.Orange : PInk.Pink;
                a.rectTransform.localScale = Vector3.one * (on ? 0.6f : 1f + 0.2f * Mathf.Sin(Time.time * 10));
            }
            for (int i = n; i < arrows.Count; i++) arrows[i].gameObject.SetActive(false);
        }

        // ---- builders (after InkPoc's InkHud)

        static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos) { rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; }

        static Image Img(Transform parent, string name, Sprite s, Color c, Vector2 pos, Vector2 size, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = s; img.color = c;
            img.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        Text Label(Transform parent, string text, Font f, int size, Color c, Vector2 pos, float outline)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(1600, size * 2.6f);
            var t = go.GetComponent<Text>();
            t.text = text; t.font = f; t.fontSize = size; t.color = c; t.alignment = TextAnchor.MiddleCenter; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            if (outline > 0f)
            {
                var o = go.AddComponent<Outline>(); o.effectColor = PInk.Ink0; o.effectDistance = new Vector2(outline, -outline);
                var sh = go.AddComponent<Shadow>(); sh.effectColor = PInk.Ink0; sh.effectDistance = new Vector2(outline * 0.6f, -outline * 1.6f);
            }
            return t;
        }

        Image Bar(RectTransform parent, string label, Color c, float y)
        {
            var track = Img(parent, label, panel, Color.white, new Vector2(20, y), new Vector2(430, 54), new Vector2(0, 1));
            var f = Img(track.rectTransform, "Fill", fill, c, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            var frt = f.rectTransform; frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(6, 6); frt.offsetMax = new Vector2(-6, -6);
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillAmount = 1f;
            var edge = Img(track.rectTransform, "Edge", border, Color.white, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            edge.rectTransform.anchorMax = Vector2.one; edge.rectTransform.sizeDelta = Vector2.zero;
            var t = Label(track.rectTransform, label, letter, 34, PInk.Ink0, Vector2.zero, 0f);
            var trt = t.rectTransform; trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0, 0.5f);
            trt.anchoredPosition = new Vector2(16, 2); trt.sizeDelta = new Vector2(400, 50); t.alignment = TextAnchor.MiddleLeft;
            return f;
        }

        void Button(RectTransform parent, string text, Vector2 pos, Action click)
        {
            var img = Img(parent, text, panel, PInk.Pink, pos, new Vector2(380, 100), new Vector2(0.5f, 0.5f));
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.onClick.AddListener(() => click());
            Label(img.rectTransform, text, shout, 60, Color.white, Vector2.zero, 3f);
        }
    }
}
