using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // VaultFx's HUD half (GDD-D166): the hold prompt round the crosshair, the price chip under it (from 12 m: an ink chip, Bone 30 pt, only
    // "SQUAD n" in red), the one call-out card (y +200, at least 600 px; the breach banner fills it amber), the squad's own card under it
    // (y +132, filled GovGlow, Bone 34 pt; the filled cards dim the pod edge-arrow labels under them to 30%),
    // the squad's 2 s edge ticks, and the chase lens ease while the local pilot holds a door. Strings are rebuilt only when what they say
    // changes (the bound key, the standing cameras); pools are fixed. Views only.
    public sealed partial class VaultFx
    {
        sealed class DropTick { public Image Img; public Vector3 At; public float Age = -1f; }

        Canvas canvas; RectTransform canvasRt, prompt, call, price, squad; Image ring, track, callBg; Text promptText, callText, priceText, squadText; CanvasGroup callGroup, squadGroup;
        float squadAge = -1f;
        bool callDims, dimmed; int priceCams = -1; Text[] podLabels; int podLabelCount = -1;
        static readonly Color CallDark = new Color(0.17f, 0.16f, 0.24f, 0.92f);
        float callAge = -1f, callLife;
        Key promptKey = Key.None; float promptPopAt; bool promptDim; CanvasGroup promptGroup;
        readonly DropTick[] dropTicks = new DropTick[VaultFeel.MaxDropTicks]; int nextTick;
        float ease, easedSide, easedUp;                                   // the lens ease (0..1) and what it has added to the chase's Shoulder and Height

        public string PromptShown => prompt != null && prompt.gameObject.activeSelf && !promptDim ? promptText.text : null;
        /// GDD-D207 (4): the dim ring (2x reach, no words) is up, and the prompt's alpha now.
        public bool DimShown => prompt != null && prompt.gameObject.activeSelf && promptDim;
        public float PromptAlpha => promptGroup != null && prompt.gameObject.activeSelf ? promptGroup.alpha : 0f;
        public string PriceShown => price != null && price.gameObject.activeSelf ? priceText.text : null;
        public bool CallDimsArrows => SquadShown != null || (callDims && CallShown != null);
        public string SquadShown => squad != null && squad.gameObject.activeSelf ? squadText.text : null;
        /// The lowest edge (canvas y from the centre) of the vault cards on screen, for the relay card to sit under; NaN when none shows.
        public float CardsBottom
        {
            get
            {
                float b = float.NaN;
                if (CallShown != null) b = call.anchoredPosition.y - call.sizeDelta.y * 0.5f;
                if (SquadShown != null) { float s = squad.anchoredPosition.y - squad.sizeDelta.y * 0.5f; b = float.IsNaN(b) ? s : Mathf.Min(b, s); }
                return b;
            }
        }
        public float RingFill => ring != null && prompt.gameObject.activeSelf ? ring.fillAmount : -1f;
        public string CallShown => call != null && call.gameObject.activeSelf ? callText.text : null;
        public Vector2 CallPosition => call != null ? call.anchoredPosition : VaultFeel.CallAt;
        public float CallWidth => call != null ? call.sizeDelta.x : 0f;
        public float LensEase => ease;
        public int DropTicksShown { get { int n = 0; for (int i = 0; i < dropTicks.Length; i++) if (dropTicks[i] != null && dropTicks[i].Age >= 0f) n++; return n; } }

        void BuildHud()
        {
            if (canvas != null) return;
            canvas = HlUi.Canvas("HlVaults", 24); canvas.transform.SetParent(transform, false); canvasRt = (RectTransform)canvas.transform;
            var gr = canvas.GetComponent<GraphicRaycaster>(); if (gr != null) gr.enabled = false;
            prompt = HlUi.Node(canvas.transform, "VaultPrompt");
            var ringSprite = Hardlight.InkKit.InkUiArt.Ring(7f, 0, 4f);
            track = HlUi.Img(prompt, "Track", ringSprite, new Color(0.08f, 0.07f, 0.12f, 0.45f), Vector2.zero, new Vector2(190, 190), new Vector2(0.5f, 0.5f));
            ring = HlUi.Img(prompt, "Ring", ringSprite, Amber, Vector2.zero, new Vector2(190, 190), new Vector2(0.5f, 0.5f));
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true;
            promptText = HlUi.Label(prompt, "", 40, Amber, new Vector2(0, 150), new Vector2(620, 56), TextAnchor.MiddleCenter, true, 3f);
            promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            promptGroup = prompt.gameObject.AddComponent<CanvasGroup>(); promptGroup.blocksRaycasts = false; promptGroup.interactable = false;
            prompt.gameObject.SetActive(false);
            var chip = HlUi.Img(canvas.transform, "VaultPrice", HlUi.Panel, new Color(HlUi.Ink0.r, HlUi.Ink0.g, HlUi.Ink0.b, 0.85f), new Vector2(0, 108), new Vector2(300, 42), new Vector2(0.5f, 0.5f));
            price = chip.rectTransform;
            priceText = HlUi.Label(price, "", VaultFeel.PriceFont, StatePalette.Bone, Vector2.zero, new Vector2(300, 40), TextAnchor.MiddleCenter, true);
            priceText.horizontalOverflow = HorizontalWrapMode.Overflow;
            price.gameObject.SetActive(false);
            callBg = HlUi.Img(canvas.transform, "VaultCall", HlUi.Panel, CallDark, VaultFeel.CallAt, new Vector2(VaultFeel.CallW, 60), new Vector2(0.5f, 0.5f));
            call = callBg.rectTransform; callGroup = callBg.gameObject.AddComponent<CanvasGroup>(); callGroup.blocksRaycasts = false; callGroup.interactable = false;
            callText = HlUi.Label(call, "", VaultFeel.CallFont, Amber, Vector2.zero, new Vector2(VaultFeel.CallW - 20, 54), TextAnchor.MiddleCenter, true, 2f);
            callText.horizontalOverflow = HorizontalWrapMode.Overflow;
            call.gameObject.SetActive(false);
            // the squad's own card under the banner (playtest 2026-11-22: the breach banner takes the call slot): filled GovGlow, Bone 34 pt
            var sq = HlUi.Img(canvas.transform, "VaultSquad", HlUi.Panel, HlPalette.GovGlow, VaultFeel.SquadAt, new Vector2(VaultFeel.CallW, 60), new Vector2(0.5f, 0.5f));
            squad = sq.rectTransform; squadGroup = sq.gameObject.AddComponent<CanvasGroup>(); squadGroup.blocksRaycasts = false; squadGroup.interactable = false;
            squadText = HlUi.Label(squad, "", VaultFeel.CallFont, StatePalette.Bone, Vector2.zero, new Vector2(VaultFeel.CallW - 20, 54), TextAnchor.MiddleCenter, true, 2f);
            squadText.horizontalOverflow = HorizontalWrapMode.Overflow;
            squad.gameObject.SetActive(false);
        }

        void ClearHud()
        {
            callAge = -1f; if (call != null) call.gameObject.SetActive(false);
            squadAge = -1f; if (squad != null) squad.gameObject.SetActive(false);
            if (counter != null) counter.gameObject.SetActive(false);
            if (marker != null) marker.gameObject.SetActive(false);
            UnBeat();
            for (int i = 0; i < dropTicks.Length; i++) if (dropTicks[i] != null) { dropTicks[i].Age = -1f; dropTicks[i].Img.gameObject.SetActive(false); }
            UnEase();
        }

        // The prompt over the crosshair, the squad sub-line under it and the 3 s ring (Vault.Hold, whoever holds it).
        // GDD-D207 (4): dim = outside the reach but within 2x it: the ring alone (the kept progress as a part ring), no words, at DimAlpha;
        // alpha = brighter in front of the camera (InteractFeel.PromptAlphaAt).
        void ShowPrompt(int vi, Vault v, Raid raid, bool dim, float alpha)
        {
            bool on = vi >= 0 && v != null && raid != null;
            if (!on) { if (prompt != null && prompt.gameObject.activeSelf) prompt.gameObject.SetActive(false); return; }
            BuildHud();
            if (!prompt.gameObject.activeSelf || (promptDim && !dim)) { prompt.gameObject.SetActive(true); promptPopAt = Time.unscaledTime; }
            promptDim = dim;
            promptGroup.alpha = dim ? InteractFeel.DimAlpha : alpha;
            if (promptText.gameObject.activeSelf == dim) promptText.gameObject.SetActive(!dim);
            var key = KeyMap.Current.Get(Act.Use);
            if (key != promptKey) { promptKey = key; promptText.text = VaultFeel.Prompt(KeyMap.KeyLabel(key).ToUpperInvariant()); }
            ring.fillAmount = v.Hold;   // GDD-D207 (4): the kept progress shows as a part ring, held or not
            ring.rectTransform.localScale = Vector3.one * (FeelSettings.Reduced ? 1f : 1f + 0.06f * (v.HoldBy >= 0 ? v.Hold : 0f));
            promptText.rectTransform.localScale = Vector3.one * InteractFeel.PopScaleAt(Time.unscaledTime - promptPopAt, FeelSettings.Reduced);   // the keycap pop
        }

        // The price chip under the prompt (k standing cameras; -1 hides it). Words rebuilt only when k changes.
        void ShowPrice(int k)
        {
            bool on = k > 0;
            if (!on) { if (price != null && price.gameObject.activeSelf) price.gameObject.SetActive(false); return; }
            BuildHud();
            if (k != priceCams)
            {
                priceCams = k; priceText.text = VaultFeel.PriceChip(k);
                price.sizeDelta = new Vector2(priceText.preferredWidth + 36f, price.sizeDelta.y);
                priceText.rectTransform.sizeDelta = new Vector2(price.sizeDelta.x, priceText.rectTransform.sizeDelta.y);
            }
            if (!price.gameObject.activeSelf) price.gameObject.SetActive(true);
        }

        // fill: the card's colour (the squad's GovGlow; null: the dark card). A filled card dims the pod edge-arrow labels under it.
        void Call(string text, Color col, float life, Color? fill = null)
        {
            BuildHud();
            callBg.color = fill ?? CallDark; callDims = fill.HasValue;
            var ol = callText.GetComponent<Outline>(); if (ol != null) ol.enabled = col != HlUi.Ink0;   // ink words on the amber banner: no ink outline (it smeared them)
            callText.text = text; callText.color = col; callAge = 0f; callLife = life; callGroup.alpha = 0f;
            call.sizeDelta = new Vector2(Mathf.Max(VaultFeel.CallW, callText.preferredWidth + 48f), call.sizeDelta.y);
            callText.rectTransform.sizeDelta = new Vector2(call.sizeDelta.x - 20f, callText.rectTransform.sizeDelta.y);
            call.gameObject.SetActive(true);
        }

        // The response squad's card, under the banner.
        void Squad(string text)
        {
            BuildHud();
            squadText.text = text; squadAge = 0f; squadGroup.alpha = 0f;
            squad.sizeDelta = new Vector2(Mathf.Max(VaultFeel.CallW, squadText.preferredWidth + 48f), squad.sizeDelta.y);
            squadText.rectTransform.sizeDelta = new Vector2(squad.sizeDelta.x - 20f, squadText.rectTransform.sizeDelta.y);
            squad.gameObject.SetActive(true);
        }

        void AddDropTick(Vector3 at, float now)
        {
            BuildHud();
            var t = dropTicks[nextTick];
            if (t == null)
            {
                var img = HlUi.Img(canvas.transform, "SquadTick", HlUi.Down, HlPalette.GovGlow, Vector2.zero, new Vector2(40, 30), new Vector2(0.5f, 0.5f));
                img.gameObject.AddComponent<Outline>().effectColor = HlUi.Ink0;
                t = dropTicks[nextTick] = new DropTick { Img = img };
            }
            t.At = at; t.Age = 0f; t.Img.gameObject.SetActive(true);
            nextTick = (nextTick + 1) % dropTicks.Length;
        }

        /// P3 (DP-15, `look hudkeep`): in a Liberation only the vault a crew can open (band 2, Raid.VaultShut false) carries the street marker;
        /// the marker over a shut door sat on the mech and pointed at nothing to do. Pure.
        public static bool MarkerAllowed(Raid raid, int vi, bool keep)
            => !keep || raid == null || raid.Spec == null || raid.Spec.Kind != RaidKind.Liberation || (vi >= 0 && !raid.VaultShut(vi));

        void KeepShutMarker(Raid raid)
        {
            if (marker == null || !marker.gameObject.activeSelf || raid == null || runner == null || raid.Mechs.Count == 0) return;
            var m = raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)];
            int vi = VaultFeel.Nearest(raid, m.X, m.Z);
            bool training = raid.TutOn && raid.TutStage > TutStep.Off && raid.TutStage < TutStep.Done;   // QA 2026-12-06 (F6): no vault marker over the training beats
            if (training || !MarkerAllowed(raid, vi, Dressing.LookProfile.HudKeep) || (vi >= 0 && !TraceIntel.Shown(TraceIntel.Kind.Vault, vi))) marker.gameObject.SetActive(false);   // Marker (Beats) ran this frame first; GDD-D267: only once traced
        }

        void TickHud(float dt, Raid raid)
        {
            KeepShutMarker(raid);
            if (callAge >= 0f && call != null)
            {
                callAge += dt;
                callGroup.alpha = VaultFeel.CallAlpha(callAge, callLife);
                if (callAge >= callLife) { callAge = -1f; call.gameObject.SetActive(false); }
            }
            if (squadAge >= 0f && squad != null)
            {
                squadAge += dt;
                squadGroup.alpha = VaultFeel.CallAlpha(squadAge, VaultFeel.CallLife);
                if (squadAge >= VaultFeel.CallLife) { squadAge = -1f; squad.gameObject.SetActive(false); }
            }
            DimPodLabels((callDims && callAge >= 0f) || squadAge >= 0f);
            var cam = runner != null ? runner.Cam : null;
            bool mapOpen = runner != null && runner.Net != null && runner.Net.Open;   // the map pings the drops itself
            for (int i = 0; i < dropTicks.Length; i++)
            {
                var t = dropTicks[i]; if (t == null || t.Age < 0f) continue;
                t.Age += dt;
                if (t.Age >= VaultFeel.DropTickLife || cam == null || canvasRt == null) { t.Age = -1f; t.Img.gameObject.SetActive(false); continue; }
                bool show = !mapOpen;
                if (t.Img.gameObject.activeSelf != show) t.Img.gameObject.SetActive(show);
                if (!show) continue;
                PlaceTick(t, cam);
            }
        }

        // GF-1 (r2): the pod edge arrows go wherever the pods are, so while the filled squad card shows, their labels inside its rect drop to
        // UnderCardAlpha. CanvasRenderer alpha (HlPodFx sets the colour each LateUpdate, never this), restored to 1 outside the card.
        void DimPodLabels(bool on)
        {
            var hud = feel != null && feel.Pods != null ? feel.Pods.Hud : null;
            if (hud == null || (!on && !dimmed)) return;
            int n = hud.transform.hierarchyCount;
            if (podLabels == null || n != podLabelCount) { podLabels = hud.GetComponentsInChildren<Text>(true); podLabelCount = n; }   // the arrows pool grows on use
            bool callOn = on && callDims && callAge >= 0f, squadOn = on && squadAge >= 0f;
            Rect card = callOn ? ScreenRect(call) : default, sqCard = squadOn ? ScreenRect(squad) : default;
            for (int i = 0; i < podLabels.Length; i++)
            {
                var t = podLabels[i]; if (t == null) continue;
                bool under = on && t.isActiveAndEnabled && ((callOn && card.Overlaps(ScreenRect(t.rectTransform))) || (squadOn && sqCard.Overlaps(ScreenRect(t.rectTransform))));
                float a = under ? VaultFeel.UnderCardAlpha : 1f;
                if (!Mathf.Approximately(t.canvasRenderer.GetAlpha(), a)) t.canvasRenderer.SetAlpha(a);
            }
            dimmed = on;
        }

        static readonly Vector3[] corners = new Vector3[4];
        static Rect ScreenRect(RectTransform rt) { rt.GetWorldCorners(corners); return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y); }   // overlay canvases: world = screen px

        // A drop on screen: the tick hangs over it pointing down; off screen: at the edge toward it, pointing out. Fades over its life.
        void PlaceTick(DropTick t, Camera cam)
        {
            var size = canvasRt.rect.size; float sc = Mathf.Max(0.01f, canvas.scaleFactor);
            var sp = cam.WorldToScreenPoint(t.At);
            var p = new Vector2(sp.x, sp.y) / sc;
            if (sp.z < 0f) p = size - p;
            var c = size * 0.5f; var d = p - c;
            const float margin = 70f;
            bool inside = sp.z > 0f && p.x > margin && p.x < size.x - margin && p.y > margin && p.y < size.y - margin;
            Vector2 at; float angle;
            if (inside) { at = p + new Vector2(0, 46f); angle = 0f; }
            else
            {
                if (d.sqrMagnitude < 1e-3f) d = Vector2.up;
                float s = Mathf.Min(Mathf.Abs((c.x - margin) / (Mathf.Abs(d.x) < 1e-3f ? 1e-3f : d.x)), Mathf.Abs((c.y - margin) / (Mathf.Abs(d.y) < 1e-3f ? 1e-3f : d.y)));
                at = c + d * Mathf.Min(1f, s);
                angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f;   // the Down sprite points along -y: turn it to point out
            }
            var rt = t.Img.rectTransform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.anchoredPosition = at; rt.localRotation = Quaternion.Euler(0, 0, angle);
            var col = HlPalette.GovGlow; col.a = 1f - Mathf.SmoothStep(0.5f, 1f, t.Age / VaultFeel.DropTickLife); t.Img.color = col;
        }

        // GF-3: while the local pilot holds a door the chase lens eases aside and up, so the door and its burst are in view; it eases back after.
        // Applied as a delta on ChaseCamera's Shoulder and Height (taken off again before the next one), never touching the sim.
        void EaseLens(bool holding, float dt)
        {
            var chase = runner != null ? runner.Chase : null;
            if (chase == null) return;
            ease = VaultFeel.Ease(ease, holding, dt);
            float e = ease * ease * (3f - 2f * ease);
            float side = VaultFeel.EaseSide * e, up = VaultFeel.EaseUp * e;
            chase.Shoulder += side - easedSide; chase.Height += up - easedUp;
            easedSide = side; easedUp = up;
        }

        void UnEase()
        {
            var chase = runner != null ? runner.Chase : null;
            if (chase != null) { chase.Shoulder -= easedSide; chase.Height -= easedUp; }
            easedSide = 0f; easedUp = 0f; ease = 0f;
        }
    }
}
