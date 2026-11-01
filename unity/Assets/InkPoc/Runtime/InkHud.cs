using UnityEngine;
using UnityEngine.UI;

namespace InkPoc
{
    /// The comic-panel HUD from ink-gameplay: rough-bordered armor/heat boxes (pink P1, cyan P2), a pink
    /// crosshair ring with the shrinking pile-bunker timing ring, a hand-lettered COMBO callout, a holo
    /// minimap, the scope for aim-down-sights, and the Netsight power cards and bandwidth meter.
    public class InkHud : MonoBehaviour
    {
        public MechPilot Pilot;
        Font letter, shout;
        Sprite panel, border, ring, ringPlain, cross, fill, scope;
        Image p1Armor, p1Heat, timing, scopeImg, crossRing;
        RectTransform comboRoot, perfect, crosshair, netsightRoot, combatRoot;
        Text comboX, heatLabel;
        CanvasGroup scopeGroup, netGroup, combatGroup;
        HoloMap map;
        Image[] bandwidth;

        public static InkHud Create(MechPilot pilot, StreetBlock block)
        {
            var go = new GameObject("InkHud");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var hud = go.AddComponent<InkHud>();
            hud.Pilot = pilot;
            hud.Build(block);
            return hud;
        }

        void Build(StreetBlock block)
        {
            letter = Resources.Load<Font>("InkPoc/PatrickHandSC-Regular");
            shout = Resources.Load<Font>("InkPoc/Bangers-Regular");
            panel = InkUiArt.Panel();
            border = InkUiArt.Panel(1f, false);
            ring = InkUiArt.Ring();
            ringPlain = InkUiArt.Ring(7f, 0, 4f);
            cross = InkUiArt.Cross();
            fill = InkUiArt.Fill();
            scope = InkUiArt.Scope();

            // scope sits under everything else
            var sc = Img(transform, "Scope", scope, Color.white, Vector2.zero, new Vector2(2400, 2400), new Vector2(0.5f, 0.5f));
            scopeImg = sc;
            scopeGroup = sc.gameObject.AddComponent<CanvasGroup>();

            combatRoot = Node(transform, "Combat");
            combatGroup = combatRoot.gameObject.AddComponent<CanvasGroup>();
            // player panels
            var p1 = Img(combatRoot, "P1", panel, Ink.Hex("fbf6ea"), new Vector2(40, -36), new Vector2(470, 150), new Vector2(0, 1));
            p1Armor = Bar(p1.rectTransform, "P1 ARMOR", Ink.Pink, -20);
            p1Heat = Bar(p1.rectTransform, "P1 HEAT", Ink.Pink, -80);
            heatLabel = p1Heat.transform.parent.GetComponentInChildren<Text>();
            var p2 = Img(combatRoot, "P2", panel, Ink.Hex("fbf6ea"), new Vector2(40, -200), new Vector2(470, 150), new Vector2(0, 1));
            Bar(p2.rectTransform, "P2 ARMOR", Ink.Cyan, -20).fillAmount = 0.88f;
            Bar(p2.rectTransform, "P2 HEAT", Ink.Cyan, -80).fillAmount = 0.48f;

            // crosshair, its ring, and the timing ring
            crosshair = Node(combatRoot, "Crosshair");
            crossRing = Img(crosshair, "Ring", ring, Ink.Pink, Vector2.zero, new Vector2(150, 150), new Vector2(0.5f, 0.5f));
            Img(crosshair, "Cross", cross, Color.white, Vector2.zero, new Vector2(120, 120), new Vector2(0.5f, 0.5f));
            timing = Img(crosshair, "Timing", ringPlain, Ink.Pink, Vector2.zero, new Vector2(150, 150), new Vector2(0.5f, 0.5f));
            perfect = Label(crosshair, "PERFECT!", shout, 64, Ink.Pink, new Vector2(0, -130), 4f).rectTransform;
            perfect.localRotation = Quaternion.Euler(0, 0, -6);

            // combo callout, top right
            comboRoot = Node(combatRoot, "Combo");
            comboRoot.anchorMin = comboRoot.anchorMax = new Vector2(1, 1);
            comboRoot.anchoredPosition = new Vector2(-150, -90);
            Label(comboRoot, "COMBO", shout, 64, Color.white, new Vector2(0, 30), 4f);
            comboX = Label(comboRoot, "x3", shout, 120, Color.white, new Vector2(0, -50), 5f);
            comboRoot.localRotation = Quaternion.Euler(0, 0, 4);

            // minimap, bottom right: a dark glass panel with the hologram inside
            var mp = Img(combatRoot, "Minimap", panel, new Color(0.1f, 0.14f, 0.2f, 0.82f), new Vector2(-40, 40), new Vector2(380, 260), new Vector2(1, 0));
            var mapGo = new GameObject("Holo", typeof(RectTransform), typeof(CanvasRenderer));
            mapGo.transform.SetParent(mp.transform, false);
            var mrt = (RectTransform)mapGo.transform;
            mrt.anchorMin = Vector2.zero; mrt.anchorMax = Vector2.one;
            mrt.offsetMin = new Vector2(14, 14); mrt.offsetMax = new Vector2(-14, -14);
            mrt.localRotation = Quaternion.Euler(38, 0, 0);
            map = mapGo.AddComponent<HoloMap>();
            map.Footprints = block.Footprints;
            map.Player = Pilot.transform;
            map.raycastTarget = false;
            Label(mp.rectTransform, "NETMAP", letter, 26, Ink.Cyan, new Vector2(0, 110), 0f);

            // controls, bottom left
            var help = Label(combatRoot, "WASD WALK  ·  MOUSE AIM  ·  LMB MINIGUN  ·  RMB SIGHTS  ·  HOLD E: PILE BUNKER  ·  SPACE JETS  ·  TAB NETSIGHT",
                letter, 24, Ink.Hex("fbf6ea"), Vector2.zero, 2f);
            var hrt = help.rectTransform;
            hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(0, 0);
            hrt.anchoredPosition = new Vector2(44, 24);
            help.alignment = TextAnchor.LowerLeft;

            BuildNetsight();
        }

        void BuildNetsight()
        {
            netsightRoot = Node(transform, "Netsight");
            netGroup = netsightRoot.gameObject.AddComponent<CanvasGroup>();
            var title = Label(netsightRoot, "Metr<color=#ff4f9a>0</color>niks  NETSIGHT", shout, 72, Ink.Hex("fbf6ea"), Vector2.zero, 4f);
            var trt = title.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1);
            trt.anchoredPosition = new Vector2(0, -70);
            string[] names = { "POWER\nBLACKOUT", "TURRET\nHIJACK", "STRUCTURAL\nWEAKENING", "SUPPLY\nDROP" };
            Color[] cols = { Ink.Pink, Ink.Cyan, Ink.Cyan, Ink.Cyan };
            for (int i = 0; i < 4; i++)
            {
                var card = Img(netsightRoot, "Card" + i, panel, Ink.Hex("3a3d57"), new Vector2(-330 + (i % 2) * 175, -170 - (i / 2) * 250), new Vector2(160, 230), new Vector2(1, 1));
                Label(card.rectTransform, "CARD " + (i + 1) + ":", letter, 26, Ink.Hex("fbf6ea"), new Vector2(0, 85), 0f);
                Img(card.rectTransform, "Glyph", i == 0 ? ringPlain : panel, cols[i], new Vector2(0, 10), new Vector2(80, 80), new Vector2(0.5f, 0.5f));
                Label(card.rectTransform, names[i], letter, 26, cols[i], new Vector2(0, -70), 0f);
            }
            var meter = Img(netsightRoot, "Bandwidth", panel, Ink.Hex("3a3d57"), new Vector2(-60, -170), new Vector2(90, 480), new Vector2(1, 1));
            bandwidth = new Image[10];
            for (int i = 0; i < 10; i++)
            {
                var seg = Img(meter.rectTransform, "Seg", fill, Color.Lerp(Ink.Cyan, Ink.Pink, i / 9f), new Vector2(0, -205 + i * 45), new Vector2(54, 38), new Vector2(0.5f, 0.5f));
                bandwidth[i] = seg;
            }
            var lbl = Label(netsightRoot, "OVERLINK\nBANDWIDTH", letter, 26, Ink.Hex("fbf6ea"), Vector2.zero, 2f);
            var lrt = lbl.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(1, 1);
            lrt.anchoredPosition = new Vector2(-105, -690);
        }

        void Update()
        {
            if (Pilot == null) return;
            float net = Pilot.Netsight;
            netGroup.alpha = Mathf.Clamp01(net * 2f - 1f);
            combatGroup.alpha = 1f - Mathf.Clamp01(net * 2f);
            scopeGroup.alpha = Mathf.SmoothStep(0, 1, Pilot.Ads) * (1 - net);
            scopeImg.rectTransform.sizeDelta = new Vector2(2400, 2400) * Mathf.Lerp(1.6f, 1f, Pilot.Ads);

            p1Armor.fillAmount = Pilot.Armor;
            p1Heat.fillAmount = Pilot.Heat;
            p1Heat.color = Pilot.Overheated ? Ink.Orange : Ink.Pink;
            heatLabel.text = Pilot.Overheated ? "OVERHEAT!" : "P1 HEAT";

            // timing ring: visible while charging, flashes white on the perfect window
            bool charging = Pilot.ChargeTime >= 0f;
            timing.enabled = charging;
            if (charging)
            {
                float s = MechPilot.RingScale(Pilot.ChargeTime);
                timing.rectTransform.localScale = Vector3.one * s;
                timing.color = MechPilot.IsPerfect(Pilot.ChargeTime) ? Color.white : Ink.Pink;
            }
            crossRing.rectTransform.localScale = Vector3.one * (1f + Pilot.Heat * 0.15f);
            crossRing.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.time * 20f);
            perfect.gameObject.SetActive(Pilot.PerfectPop > 0f);
            perfect.localScale = Vector3.one * (1f + Pilot.PerfectPop * 0.3f);

            // project the aim point so the crosshair sits where the torso actually aims
            var cam = Pilot.Cam;
            var sp = cam.WorldToScreenPoint(Pilot.AimPoint);
            var canvasRt = (RectTransform)transform;
            if (sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), null, out var centre))
                crosshair.anchoredPosition = Vector2.Lerp(crosshair.anchoredPosition, centre, 0.5f);

            comboRoot.gameObject.SetActive(Pilot.Combo >= 2);
            comboX.text = "x" + Pilot.Combo;
            comboRoot.localScale = Vector3.one * (1f + Pilot.ComboPop * 0.35f);

            map.Yaw = Pilot.CamYaw;
            for (int i = 0; i < bandwidth.Length; i++)
                bandwidth[i].enabled = i < 7 + Mathf.RoundToInt(Mathf.Sin(Time.time * 0.8f) * 1.5f);
        }

        // ---- builders ----

        static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite s, Color c, Vector2 pos, Vector2 size, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = s;
            img.color = c;
            img.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        Text Label(Transform parent, string text, Font f, int size, Color c, Vector2 pos, float outline)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1600, size * 2.6f);
            var t = go.GetComponent<Text>();
            t.text = text;
            t.font = f;
            t.fontSize = size;
            t.color = c;
            t.alignment = TextAnchor.MiddleCenter;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline > 0f)
            {
                var o = go.AddComponent<Outline>();
                o.effectColor = Ink.Ink0;
                o.effectDistance = new Vector2(outline, -outline);
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = Ink.Ink0;
                sh.effectDistance = new Vector2(outline * 0.6f, -outline * 1.6f);
            }
            return t;
        }

        /// One labelled bar inside a panel: an inked track, a hatched fill, and the label lettered over it.
        Image Bar(RectTransform parent, string label, Color c, float y)
        {
            var track = Img(parent, label, panel, Color.white, new Vector2(20, y), new Vector2(430, 54), new Vector2(0, 1));
            var f = Img(track.rectTransform, "Fill", fill, c, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            var frt = f.rectTransform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(6, 6); frt.offsetMax = new Vector2(-6, -6);
            f.type = Image.Type.Filled;
            f.fillMethod = Image.FillMethod.Horizontal;
            f.fillAmount = 0.8f;
            // re-draw the border over the fill
            var edge = Img(track.rectTransform, "Edge", border, Color.white, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            edge.rectTransform.anchorMax = Vector2.one;
            edge.rectTransform.sizeDelta = Vector2.zero;
            var t = Label(track.rectTransform, label, letter, 34, Ink.Ink0, Vector2.zero, 0f);
            var trt = t.rectTransform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0, 0.5f);
            trt.anchoredPosition = new Vector2(16, 2);
            trt.sizeDelta = new Vector2(400, 50);
            t.alignment = TextAnchor.MiddleLeft;
            return f;
        }
    }
}
