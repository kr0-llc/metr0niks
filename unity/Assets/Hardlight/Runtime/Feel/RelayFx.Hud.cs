using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Feel
{
    // RelayFx's HUD half (GDD-D167): the splice prompt over a notched ring round the crosshair; the call-out card (paper, ink words, a colour tab;
    // y +180, clear of the Uplink strip, or y +112 under the vault's card when that one is up); the one-time Netsight tip under it; the lock's objective card laid over the
    // Uplink strip while the relays lock it ("SPLICE RELAYS n OF N" / "NEXT RELAY n M"); and the relay markers: the next relay always while
    // locked, every relay still needed for 3 s after E at the locked terminal (a slow ring), at the screen edge with an arrow and metres when
    // off screen. Strings are rebuilt only when what they say changes; the pools are fixed. Views only.
    public sealed partial class RelayFx
    {
        sealed class Marker { public RectTransform Rt; public Image Icon, Ring, Arrow; public Text Label; public int Metres = -1; }

        /// The keep-in box for the markers on the 1920 x 1080 HUD: clear of the vitals, the Uplink strip (to y 330 from the top) and the cast bar.
        public const float EdgeX = 110f, EdgeBottom = 200f, EdgeTop = 350f;
        public static readonly Vector2 CallAt = new Vector2(0f, 180f), CallUnder = new Vector2(0f, 112f);   // clear of the Uplink strip's bottom edge (y +214)

        Canvas canvas; RectTransform canvasRt, prompt, call, cover, tip; Image ring, track, callTab; Text promptText, callText, coverText, coverSub, tipText; CanvasGroup callGroup, tipGroup;
        readonly Image[] notches = new Image[RelayFeel.NotchCount];
        float callAge = -1f, callLife, tipAge = -1f, pulseStart = -99f;
        Key promptKey = Key.None; int promptPct = -1; bool promptHeld;
        int coverSpliced = -1, coverReq = -1, coverMetres = int.MinValue;
        readonly Marker[] markers = new Marker[RelayFeel.MaxMarkers];
        VaultFx vaultFx; bool vaultLooked;

        public string PromptShown => prompt != null && prompt.gameObject.activeSelf ? promptText.text : null;
        public float RingFill => ring != null && prompt.gameObject.activeSelf ? ring.fillAmount : -1f;
        public string CallShown => call != null && call.gameObject.activeSelf ? callText.text : null;
        public string TipShown => tip != null && tip.gameObject.activeSelf ? tipText.text : null;
        public string ObjectiveShown => cover != null && cover.gameObject.activeSelf ? coverText.text : null;
        public string ObjectiveSubShown => cover != null && cover.gameObject.activeSelf ? coverSub.text : null;
        public int MarkersShown { get { int n = 0; for (int i = 0; i < markers.Length; i++) if (markers[i] != null && markers[i].Rt.gameObject.activeSelf) n++; return n; } }
        public bool PulseLive(float now) => now - pulseStart >= 0f && now - pulseStart < RelayFeel.PressPulse;

        void BuildHud()
        {
            if (canvas != null) return;
            canvas = HlUi.Canvas("HlRelays", 24); canvas.transform.SetParent(transform, false); canvasRt = (RectTransform)canvas.transform;
            var gr = canvas.GetComponent<GraphicRaycaster>(); if (gr != null) gr.enabled = false;
            // the prompt: a notched ring (12 ink gaps over the track and the fill) and the words over it
            prompt = HlUi.Node(canvas.transform, "RelayPrompt");
            var ringSprite = Hardlight.InkKit.InkUiArt.Ring(9f, 0, 4f);
            track = HlUi.Img(prompt, "Track", ringSprite, new Color(0.08f, 0.07f, 0.12f, 0.45f), Vector2.zero, new Vector2(190, 190), new Vector2(0.5f, 0.5f));
            ring = HlUi.Img(prompt, "Ring", ringSprite, PInk.Cyan, Vector2.zero, new Vector2(190, 190), new Vector2(0.5f, 0.5f));
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true;
            for (int k = 0; k < notches.Length; k++)
            {
                float a = k * 360f / notches.Length;   // a gap at the top and every 30 degrees: twelve steps a pilot can count
                var n = HlUi.Img(prompt, "Notch" + k, null, HlUi.Ink0, Vector2.zero, new Vector2(5f, 18f), new Vector2(0.5f, 0.5f));
                n.rectTransform.localRotation = Quaternion.Euler(0, 0, -a);
                n.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * 91f;
                notches[k] = n;
            }
            promptText = HlUi.Label(prompt, "", 40, PInk.Cyan, new Vector2(0, 150), new Vector2(720, 56), TextAnchor.MiddleCenter, true, 3f);
            promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            prompt.gameObject.SetActive(false);
            // the call-out: a paper card with ink words and a colour tab on its left (GF lesson: readable words, never red on dark)
            var bg = HlUi.Img(canvas.transform, "RelayCall", HlUi.Panel, HlUi.Paper, CallAt, new Vector2(VaultFeel.CallW, 60), new Vector2(0.5f, 0.5f));
            call = bg.rectTransform; callGroup = bg.gameObject.AddComponent<CanvasGroup>(); callGroup.blocksRaycasts = false; callGroup.interactable = false;
            callTab = HlUi.Img(call, "Tab", null, PInk.Cyan, new Vector2(14, 0), new Vector2(12, 40), new Vector2(0f, 0.5f));
            callText = HlUi.Label(call, "", 30, HlUi.Ink0, new Vector2(8, 0), new Vector2(VaultFeel.CallW - 40, 54), TextAnchor.MiddleCenter, true, 0f);
            callText.horizontalOverflow = HorizontalWrapMode.Overflow;
            call.gameObject.SetActive(false);
            var tb = HlUi.Img(canvas.transform, "RelayTip", HlUi.Panel, HlUi.Paper, CallAt + new Vector2(0, -52), new Vector2(420, 40), new Vector2(0.5f, 0.5f));
            tip = tb.rectTransform; tipGroup = tb.gameObject.AddComponent<CanvasGroup>(); tipGroup.blocksRaycasts = false;
            tipText = HlUi.Label(tip, "", 24, HlUi.Ink0, Vector2.zero, new Vector2(400, 36), TextAnchor.MiddleCenter, false, 0f);
            tipText.horizontalOverflow = HorizontalWrapMode.Overflow;
            tip.gameObject.SetActive(false);
            // the lock's objective: laid exactly over the Uplink strip (HlHud's card, top centre) while the relays lock the terminal
            var cv = HlUi.Img(canvas.transform, "RelayObjective", HlUi.Panel, HlUi.Paper, new Vector2(0, -HlHud.ExtractTop), new Vector2(HlHud.ExtractW, HlHud.ExtractH), new Vector2(0.5f, 1f));
            cover = cv.rectTransform;
            HlUi.Img(cover, "Lock", null, RelayFeel.LockedBeacon, new Vector2(26, 0), new Vector2(14, HlHud.ExtractH - 30), new Vector2(0f, 0.5f));
            coverText = HlUi.Label(cover, "", 40, HlUi.Ink0, new Vector2(0, 20), new Vector2(HlHud.ExtractW - 40f, 50), TextAnchor.MiddleCenter, true, 0f);
            coverSub = HlUi.Label(cover, "", 30, HlHud.SubCyan, new Vector2(0, -22), new Vector2(HlHud.ExtractW - 40f, 38), TextAnchor.MiddleCenter, true, 0f);
            cover.gameObject.SetActive(false);
        }

        void ClearHud()
        {
            callAge = -1f; tipAge = -1f; pulseStart = -99f;
            if (call != null) call.gameObject.SetActive(false);
            if (tip != null) tip.gameObject.SetActive(false);
            if (cover != null) cover.gameObject.SetActive(false);
            for (int i = 0; i < markers.Length; i++) if (markers[i] != null) markers[i].Rt.gameObject.SetActive(false);
            coverSpliced = coverReq = -1; coverMetres = int.MinValue;
        }

        // The prompt over the crosshair and the notched ring (Relay.Hold: the kept progress, live while anyone holds it).
        void ShowPrompt(int ri, Relay r)
        {
            bool on = ri >= 0 && r != null;
            if (!on) { if (prompt != null && prompt.gameObject.activeSelf) prompt.gameObject.SetActive(false); return; }
            BuildHud();
            if (!prompt.gameObject.activeSelf) prompt.gameObject.SetActive(true);
            var key = KeyMap.Current.Get(Act.Use);
            bool held = r.HoldBy >= 0;
            int pct = held ? 0 : RelayFeel.Percent(r.Hold);                     // KEPT while nobody holds it; the ring speaks during a hold
            if (key != promptKey || pct != promptPct || held != promptHeld)
            {
                promptKey = key; promptPct = pct; promptHeld = held;
                promptText.text = RelayFeel.PromptKept(KeyMap.KeyLabel(key).ToUpperInvariant(), pct);
            }
            ring.fillAmount = r.Hold;
            ring.rectTransform.localScale = Vector3.one * (FeelSettings.Reduced ? 1f : 1f + 0.06f * (held ? r.Hold : 0f));
        }

        void Call(string text, Color tab, float life)
        {
            BuildHud();
            callText.text = text; callTab.color = tab; callAge = 0f; callLife = life; callGroup.alpha = 0f;
            call.sizeDelta = new Vector2(Mathf.Max(VaultFeel.CallW, callText.preferredWidth + 72f), call.sizeDelta.y);
            callText.rectTransform.sizeDelta = new Vector2(call.sizeDelta.x - 40f, callText.rectTransform.sizeDelta.y);
            call.gameObject.SetActive(true);
        }

        void Tip(string text)
        {
            BuildHud();
            tipText.text = text; tipAge = 0f; tipGroup.alpha = 0f;
            tip.sizeDelta = new Vector2(Mathf.Max(420f, tipText.preferredWidth + 40f), tip.sizeDelta.y);
            tip.gameObject.SetActive(true);
        }

        void PulseMarkers(float now) { pulseStart = now; }

        void TickHud(float dt, Raid raid, Mech m, float now)
        {
            if (!vaultLooked) { vaultFx = GetComponent<VaultFx>(); vaultLooked = true; }
            bool vaultUp = vaultFx != null && vaultFx.CallShown != null;
            if (callAge >= 0f && call != null)
            {
                callAge += dt;
                callGroup.alpha = RelayFeel.CallAlpha(callAge, callLife);
                call.anchoredPosition = vaultUp ? CallUnder : CallAt;
                if (callAge >= callLife) { callAge = -1f; call.gameObject.SetActive(false); }
            }
            if (tipAge >= 0f && tip != null)
            {
                tipAge += dt;
                tipGroup.alpha = RelayFeel.CallAlpha(tipAge, RelayFeel.NudgeLife + 1f);
                tip.anchoredPosition = (vaultUp ? CallUnder : CallAt) + new Vector2(0, -52);
                if (tipAge >= RelayFeel.NudgeLife + 1f) { tipAge = -1f; tip.gameObject.SetActive(false); }
            }
            var hud = runner != null ? runner.Hud : null;
            bool street = hud != null && hud.StreetShown && (runner.Game == null || runner.Game.Phase == Phase.Raid);
            bool locked = raid != null && m != null && street && RelayFeel.BeaconLocked(raid);
            Cover(raid, m, locked && hud.StripText != null && !hud.StripOnTop);
            Markers(raid, m, locked, now);
        }

        // The objective card over the Uplink strip while the relays lock the terminal: what to do and how far the next relay is.
        void Cover(Raid raid, Mech m, bool on)
        {
            if (!on) { if (cover != null && cover.gameObject.activeSelf) cover.gameObject.SetActive(false); return; }
            BuildHud();
            if (!cover.gameObject.activeSelf) cover.gameObject.SetActive(true);
            int sp = raid.RelaysSpliced, req = raid.RelaysRequired;
            int next = RelayFeel.NextRelay(raid, m.X, m.Z);
            int metres = next >= 0 ? RelayFeel.Metres(raid.Relays[next], m.X, m.Z) : -1;
            if (sp != coverSpliced || req != coverReq) { coverSpliced = sp; coverReq = req; coverText.text = RelayFeel.Objective(sp, req); }
            if (metres != coverMetres) { coverMetres = metres; coverSub.text = metres >= 0 ? RelayFeel.NextRelay(metres) : ""; }
        }

        // The relay markers: the next relay while locked; every relay still needed while the press pulse runs. Hidden under the map.
        void Markers(Raid raid, Mech m, bool locked, float now)
        {
            bool pulse = locked && PulseLive(now);
            int next = locked ? RelayFeel.NextRelay(raid, m.X, m.Z) : -1;
            var cam = runner != null ? runner.Cam : null;
            int used = 0;
            if ((next >= 0 || pulse) && cam != null)
            {
                BuildHud();
                var rs = raid.Relays; bool calm = FeelSettings.Reduced;
                for (int i = 0; i < rs.Count && used < markers.Length; i++)
                {
                    var r = rs[i];
                    if (r.Spliced || !(i == next || pulse)) continue;
                    var mk = markers[used] ?? (markers[used] = MakeMarker());
                    used++;
                    if (!mk.Rt.gameObject.activeSelf) mk.Rt.gameObject.SetActive(true);
                    Place(mk, new Vector3(r.X, r.BoxY + 6f, r.Z), cam);
                    int metres = RelayFeel.Metres(r, m.X, m.Z);
                    if (metres != mk.Metres) { mk.Metres = metres; mk.Label.text = RelayFeel.Marker(metres); }
                    bool ringOn = pulse;
                    if (mk.Ring.gameObject.activeSelf != ringOn) mk.Ring.gameObject.SetActive(ringOn);
                    if (ringOn)
                    {
                        float age = now - pulseStart, s = RelayFeel.PulseScale(age, calm);
                        mk.Ring.rectTransform.sizeDelta = Vector2.one * 64f * s;
                        var c = PInk.Cyan; c.a = calm ? 0.8f : 1f - (s - 1f) / 0.8f * 0.8f; mk.Ring.color = c;
                    }
                }
            }
            for (int i = used; i < markers.Length; i++) if (markers[i] != null && markers[i].Rt.gameObject.activeSelf) markers[i].Rt.gameObject.SetActive(false);
        }

        // On screen: the icon over the relay with its chip under it; off screen: at the keep-in box's edge toward it, the arrow pointing out.
        void Place(Marker mk, Vector3 at, Camera cam)
        {
            var size = canvasRt.rect.size; float sc = Mathf.Max(0.01f, canvas.scaleFactor);
            var sp = cam.WorldToScreenPoint(at);
            var p = new Vector2(sp.x, sp.y) / sc;
            if (sp.z < 0f) p = size - p;
            bool inside = sp.z > 0f && p.x >= EdgeX && p.x <= size.x - EdgeX && p.y >= EdgeBottom && p.y <= size.y - EdgeTop;
            var rt = mk.Rt; rt.anchorMin = rt.anchorMax = Vector2.zero;
            if (inside)
            {
                rt.anchoredPosition = p;
                if (mk.Arrow.gameObject.activeSelf) mk.Arrow.gameObject.SetActive(false);
                return;
            }
            var c = size * 0.5f; var d = p - c;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
            float hx = c.x - EdgeX, yLo = EdgeBottom - c.y, yHi = c.y - EdgeTop, s = float.MaxValue;
            if (d.x > 0) s = Mathf.Min(s, hx / d.x); else if (d.x < 0) s = Mathf.Min(s, -hx / d.x);
            if (d.y > 0) s = Mathf.Min(s, yHi / d.y); else if (d.y < 0) s = Mathf.Min(s, yLo / d.y);
            rt.anchoredPosition = c + d * Mathf.Min(1f, s);
            if (!mk.Arrow.gameObject.activeSelf) mk.Arrow.gameObject.SetActive(true);
            var n = d.normalized;
            mk.Arrow.rectTransform.anchoredPosition = n * 40f;
            mk.Arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);   // the Down sprite points along -y
        }

        Marker MakeMarker()
        {
            var go = new GameObject("RelayMarker", typeof(RectTransform)); go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.sizeDelta = Vector2.zero;
            var ringImg = HlUi.Img(rt, "Pulse", HlUi.Ring, PInk.Cyan, Vector2.zero, new Vector2(64, 64), new Vector2(0.5f, 0.5f));
            var icon = HlUi.Img(rt, "Icon", NetsightArt.Beacon(), PInk.Cyan, Vector2.zero, new Vector2(46, 46), new Vector2(0.5f, 0.5f));
            icon.gameObject.AddComponent<Outline>().effectColor = HlUi.Ink0;
            var arrow = HlUi.Img(rt, "Arrow", HlUi.Down, PInk.Cyan, Vector2.zero, new Vector2(34, 26), new Vector2(0.5f, 0.5f));
            arrow.gameObject.AddComponent<Outline>().effectColor = HlUi.Ink0;
            var chip = HlUi.Img(rt, "Chip", HlUi.Panel, HlUi.Paper, new Vector2(0, -42), new Vector2(150, 34), new Vector2(0.5f, 0.5f));
            var label = HlUi.Label(chip.rectTransform, "", 24, HlUi.Ink0, Vector2.zero, new Vector2(146, 30), TextAnchor.MiddleCenter, true, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            ringImg.gameObject.SetActive(false); arrow.gameObject.SetActive(false); go.SetActive(false);
            return new Marker { Rt = rt, Icon = icon, Ring = ringImg, Arrow = arrow, Label = label };
        }
    }
}
