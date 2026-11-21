using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hardlight.Runtime.Feel
{
    // VaultFx's HUD half (GDD-D166): the hold prompt round the crosshair with its squad sub-line, the one call-out card (y +200, at least 600 px),
    // the squad's 2 s edge ticks, and the chase lens ease while the local pilot holds a door. Strings are rebuilt only when what they say
    // changes (the bound key, the standing cameras); pools are fixed. Views only.
    public sealed partial class VaultFx
    {
        sealed class DropTick { public Image Img; public Vector3 At; public float Age = -1f; }

        Canvas canvas; RectTransform canvasRt, prompt, call; Image ring, track, callBg; Text promptText, subText, callText; CanvasGroup callGroup;
        float callAge = -1f, callLife;
        Key promptKey = Key.None; int subCams = -1;
        readonly DropTick[] dropTicks = new DropTick[VaultFeel.MaxDropTicks]; int nextTick;
        float ease, easedSide, easedUp;                                   // the lens ease (0..1) and what it has added to the chase's Shoulder and Height

        public string PromptShown => prompt != null && prompt.gameObject.activeSelf ? promptText.text : null;
        public string SubShown => prompt != null && prompt.gameObject.activeSelf ? subText.text : null;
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
            subText = HlUi.Label(prompt, "", 26, HlPalette.GovGlow, new Vector2(0, 113), new Vector2(520, 32), TextAnchor.MiddleCenter, true, 2f);   // the price, in State red
            subText.horizontalOverflow = HorizontalWrapMode.Overflow;
            prompt.gameObject.SetActive(false);
            callBg = HlUi.Img(canvas.transform, "VaultCall", HlUi.Panel, new Color(0.17f, 0.16f, 0.24f, 0.92f), VaultFeel.CallAt, new Vector2(VaultFeel.CallW, 60), new Vector2(0.5f, 0.5f));
            call = callBg.rectTransform; callGroup = callBg.gameObject.AddComponent<CanvasGroup>(); callGroup.blocksRaycasts = false; callGroup.interactable = false;
            callText = HlUi.Label(call, "", 30, Amber, Vector2.zero, new Vector2(VaultFeel.CallW - 20, 54), TextAnchor.MiddleCenter, true, 2f);
            callText.horizontalOverflow = HorizontalWrapMode.Overflow;
            call.gameObject.SetActive(false);
        }

        void ClearHud()
        {
            callAge = -1f; if (call != null) call.gameObject.SetActive(false);
            for (int i = 0; i < dropTicks.Length; i++) if (dropTicks[i] != null) { dropTicks[i].Age = -1f; dropTicks[i].Img.gameObject.SetActive(false); }
            UnEase();
        }

        // The prompt over the crosshair, the squad sub-line under it and the 3 s ring (Vault.Hold, whoever holds it).
        void ShowPrompt(int vi, Vault v, Raid raid)
        {
            bool on = vi >= 0 && v != null && raid != null;
            if (!on) { if (prompt != null && prompt.gameObject.activeSelf) prompt.gameObject.SetActive(false); return; }
            BuildHud();
            if (!prompt.gameObject.activeSelf) prompt.gameObject.SetActive(true);
            var key = KeyMap.Current.Get(Act.Use);
            if (key != promptKey) { promptKey = key; promptText.text = VaultFeel.Prompt(KeyMap.KeyLabel(key).ToUpperInvariant()); }
            int k = VaultFeel.Standing(raid, v);
            if (k != subCams) { subCams = k; subText.text = VaultFeel.SquadLine(k); }
            ring.fillAmount = v.HoldBy >= 0 ? v.Hold : 0f;
            ring.rectTransform.localScale = Vector3.one * (FeelSettings.Reduced ? 1f : 1f + 0.06f * ring.fillAmount);
        }

        void Call(string text, Color col, float life)
        {
            BuildHud();
            callText.text = text; callText.color = col; callAge = 0f; callLife = life; callGroup.alpha = 0f;
            call.sizeDelta = new Vector2(Mathf.Max(VaultFeel.CallW, callText.preferredWidth + 48f), call.sizeDelta.y);
            callText.rectTransform.sizeDelta = new Vector2(call.sizeDelta.x - 20f, callText.rectTransform.sizeDelta.y);
            call.gameObject.SetActive(true);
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

        void TickHud(float dt, Raid raid)
        {
            if (callAge >= 0f && call != null)
            {
                callAge += dt;
                callGroup.alpha = VaultFeel.CallAlpha(callAge, callLife);
                if (callAge >= callLife) { callAge = -1f; call.gameObject.SetActive(false); }
            }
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
