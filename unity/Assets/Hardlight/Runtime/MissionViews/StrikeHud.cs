using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    // The Strike's objective strip (GDD-D129, Foundry op 2 hand-off B), top centre: the objective line, three site pips, a toast line; plus the
    // hold ring round the crosshair for a plant or the pickup, and an edge arrow with metres toward the nearest open site (the pickup once it is lit).
    // Views only: it reads the Raid and writes nothing back. Overwatch-style: one line says what to do now, the pips say where each site stands.

    /// <summary>Pure words, colours and arrow targets for the Strike's HUD; the EditMode tests read them.</summary>
    public static class StrikeHudText
    {
        public const float ClearR = 20f;                 // "GET CLEAR" shows while the local mech is within this of a planted charge
        public const string DropDown = "DROP DOWN TO PLANT", Plant = "PLANT THE CHARGES", Hold = "HOLD E", Planting = "PLANTING", Pickup = "PICKUP", Disarm = "DISARM!";
        public const string Kept = "KEPT · HOLD E";       // GDD-D157 (2): the dim arc's word, a site's plant progress kept after a shove
        public const float KeptR = 18f;                  // the kept arc shows while the local mech is within this of a support with kept progress (a dash is about 10 m)
        public const float DrainLatch = 0.25f;           // seconds "draining" holds after the last drop seen (frames outrun sim ticks)
        public const float KeptAlpha = 0.42f, KeptBreath = 0.14f;   // the dim arc's alpha, and how far it breathes while it drains (StrikeLook.PulseHz, under 2 Hz; none with reduced effects)
        public const string Disarmed = "CHARGE DISARMED", Inbound = "RESPONSE INBOUND", Second = "SECOND ALARM · DOUBLE RESPONSE";

        /// <summary>Sites with a charge down or blown (planted or blown), the n of "n/3".</summary>
        public static int Placed(Raid r) { int n = 0; foreach (var s in r.Strikes) if (s.State != StrikeSite.Open) n++; return n; }

        public static float Dist(Mech m, float x, float z) { float dx = m.X - x, dz = m.Z - z; return Mathf.Sqrt(dx * dx + dz * dz); }

        /// <summary>The planted site nearest the mech within ClearR (its charge), or null.</summary>
        public static StrikeSite ChargeNear(Raid r, Mech m)
        {
            if (m == null) return null;
            StrikeSite best = null; float bd = ClearR;
            foreach (var s in r.Strikes)
            {
                if (s.State != StrikeSite.Planted || s.Leg < 0 || s.Leg >= s.Legs.Count) continue;
                float d = Dist(m, s.LegX(s.Leg), s.LegZ(s.Leg));
                if (d <= bd) { bd = d; best = s; }
            }
            return best;
        }

        /// <summary>GDD-D157 (2): the Open site with kept plant progress nearest the living mech, within KeptR of one of its supports, or null; kept is its share, 0 to 1.</summary>
        public static StrikeSite KeptNear(Raid r, Mech m, out float kept)
        {
            kept = 0f;
            if (m == null || m.Dead) return null;
            StrikeSite best = null; float bd = KeptR;
            foreach (var s in r.Strikes)
            {
                if (s.State != StrikeSite.Open) continue;
                float k = r.PlantProgress(s.Id);
                if (k <= 0f) continue;
                for (int l = 0; l < s.Legs.Count; l++)
                {
                    float d = Dist(m, s.LegX(l), s.LegZ(l));
                    if (d <= bd) { bd = d; best = s; kept = k; }
                }
            }
            return best;
        }

        /// <summary>The kept arc's alpha: steady while it holds or climbs (a partner planting), breathing slowly while it drains; steady with reduced effects.</summary>
        public static float KeptAlphaAt(bool draining, float time, bool reduced)
            => !draining || reduced ? KeptAlpha : KeptAlpha + KeptBreath * Mathf.Sin(time * StrikeLook.PulseHz * 2f * Mathf.PI);

        /// <summary>The objective line: what to do now. m is the local mech (null: a spectator).</summary>
        public static string Title(Raid r, Mech m)
        {
            if (r.PickupOn)
            {
                if (m != null && r.PickupShare(m.Idx) > 0f) return Hold;
                return m == null ? "GET TO THE PICKUP" : "GET TO THE PICKUP · " + Mathf.RoundToInt(Dist(m, r.PickupX, r.PickupZ)) + " m";
            }
            var c = ChargeNear(r, m);
            if (c != null) return "GET CLEAR · " + Mathf.Max(0, Mathf.CeilToInt(c.Fuse)) + " s";
            if (m != null && !m.Dead && r.PlantAbove(m) != null) return DropDown;   // over a support but on a roof: the plant needs ground level
            return Plant + " " + Placed(r) + "/" + r.Strikes.Count;
        }

        /// <summary>One site pip's words (n is the site's number from 1): open and alert say the site, planted the fuse seconds, a disarm DISARM!.</summary>
        public static string Pip(StrikeSite s, int n)
        {
            switch (StrikeLook.StateOf(s))
            {
                case SiteLook.Planted: return s.Disarm > 0f ? Disarm : n + " · " + Mathf.Max(0, Mathf.CeilToInt(s.Fuse)) + " s";
                case SiteLook.Blown: return "SITE " + n + " · DONE";
                case SiteLook.Alert: return "SITE " + n + " · ALARM";
                default: return "SITE " + n;
            }
        }

        /// <summary>The pip's colour: bone open, red alert, pink planted (red while it is being disarmed), cyan blown.</summary>
        public static Color PipColour(StrikeSite s)
        {
            switch (StrikeLook.StateOf(s))
            {
                case SiteLook.Planted: return s.Disarm > 0f ? StrikeLook.Alert : StrikeLook.Plant;
                case SiteLook.Blown: return StrikeLook.Ours;
                case SiteLook.Alert: return StrikeLook.Alert;
                default: return StrikeLook.Bone;
            }
        }

        /// <summary>The site a garrison id belongs to (SiteAlert carries the garrison), or -1.</summary>
        public static int SiteOfGarrison(Raid r, int garrison)
        {
            for (int i = 0; i < r.Strikes.Count; i++) if (r.Strikes[i].G.Id == garrison) return i;
            return -1;
        }

        /// <summary>The toast for an event, or null when the event has none. SiteAlert (V is the site's alert count), QuietBonus, ChargeDisarmed, FinalResponse.</summary>
        public static string ToastFor(in HlEvent e, Raid r, out Color col)
        {
            col = StrikeLook.Alert;
            switch (e.Type)
            {
                case HlEv.SiteAlert:
                    {
                        if (e.V >= 2f) return Second;
                        int i = SiteOfGarrison(r, e.A);
                        return "SITE " + ((i >= 0 ? i : e.A) + 1) + " ALARM";
                    }
                case HlEv.QuietBonus: col = StrikeLook.Ours; return "QUIET PLANT +" + e.B;
                case HlEv.ChargeDisarmed: return Disarmed;
                case HlEv.FinalResponse: return Inbound;
                default: return null;
            }
        }

        /// <summary>What the edge arrow points at: the lit pickup, else the nearest open site. False when there is nothing to point at.</summary>
        public static bool ArrowTarget(Raid r, Mech m, out Vector3 at, out float metres, out Color col)
        {
            at = default; metres = 0f; col = StrikeLook.Bone;
            if (m == null) return false;
            if (r.PickupOn) { at = new Vector3(r.PickupX, r.PickupY + 6f, r.PickupZ); metres = Dist(m, r.PickupX, r.PickupZ); col = StrikeLook.Ours; return true; }
            StrikeSite best = null; float bd = float.MaxValue;
            foreach (var s in r.Strikes)
            {
                if (s.State != StrikeSite.Open) continue;
                float d = Dist(m, s.G.X, s.G.Z);
                if (d < bd) { bd = d; best = s; }
            }
            if (best == null) return false;
            at = new Vector3(best.G.X, (best.Legs.Count > 0 ? best.Legs[0][1] : m.Y) + 6f, best.G.Z); metres = bd;
            col = best.G.Alerted ? StrikeLook.Alert : StrikeLook.Bone;
            return true;
        }

        public static string Metres(float m) => Mathf.RoundToInt(m) + " m";
    }

    /// <summary>The objective strip, pips, toast, hold ring and edge arrow. Own canvas (order 11), top centre; hidden unless the raid is a Strike being played.</summary>
    public sealed class StrikeHud : MonoBehaviour
    {
        public const float W = 760f, H = 134f, Top = 16f;      // the box: between y 16 and 150 from the top, 760 wide
        public const float PipW = 226f, PipH = 40f, PipGap = 12f;
        public const float ToastTime = 2.2f, ToastFade = 0.5f, RingSize = 190f, EdgeX = 0.44f, EdgeY = 0.40f;
        static readonly Color Plate = new Color(StatePalette.Gunmetal.r, StatePalette.Gunmetal.g, StatePalette.Gunmetal.b, 0.62f);

        RectTransform root, box, ringRect, arrowRect;
        Text title, toast, ringLabel, arrowLabel, keptLabel;
        Image ring, ringTrack, arrow, kept;
        float lastKept, drainHold; int lastKeptSite = -1;   // drainHold latches "draining" across frames with no sim tick, so the breath never flickers
        readonly Image[] pipBack = new Image[3], pipLine = new Image[3];
        readonly Text[] pipText = new Text[3];
        float toastT; bool shown;
        static Sprite tri;

        public bool Shown => shown;
        public string TitleText => title != null ? title.text : "";
        public string PipTextOf(int i) => pipText[i].text;
        public Color PipColourOf(int i) => pipLine[i].color;
        public string ToastText => toast != null && toastT > 0f ? toast.text : "";
        public Color ToastColour => toast != null ? toast.color : Color.white;
        public bool RingShown => ring != null && ring.gameObject.activeSelf;
        public float RingFill => ring != null ? ring.fillAmount : 0f;
        public string RingText => ringLabel != null ? ringLabel.text : "";
        public bool KeptShown => kept != null && kept.gameObject.activeSelf;
        public float KeptFill => kept != null ? kept.fillAmount : 0f;
        public bool ArrowShown => arrow != null && arrowRect.gameObject.activeSelf;
        public string ArrowText => arrowLabel != null ? arrowLabel.text : "";

        /// <summary>The strip's rectangle in a canvas of this size (bottom-left origin, y up), shifted right in co-op by HudText.CoopWaveShift.</summary>
        public static Rect BoxRect(Vector2 canvas, bool coop) => MissionHudText.BoxRect(canvas, coop);   // one source for both strips: in co-op it steps right of the partner card and shrinks to the gap before the scrap and Crackdown stack (the 320 wide plate, kr0 2026-11-23)

        /// <summary>The co-op step right: at least HudText.CoopWaveShift, and enough to clear the partner card (it is 300 wide beside the vitals).</summary>
        public static float CoopShift(Vector2 canvas)
        {
            float left = canvas.x * 0.5f - W * 0.5f, partnerRight = PartnerCard.At.x + PartnerCard.Size.x + 8f;
            return Mathf.Max(HudText.CoopWaveShift, partnerRight - left);
        }

        /// <summary>Where an arrow pins for a target at this viewport point, relative to the canvas centre; false in inView (the arrow stays hidden when the target is on screen).</summary>
        public static Vector2 EdgePoint(Vector3 vp, Vector2 size, out bool inView, out float angle)
        {
            inView = vp.z > 0f && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f;
            var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f); if (vp.z < 0f) d = -d;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
            d.Normalize();
            angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float k = Mathf.Min(EdgeX * size.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), EdgeY * size.y / Mathf.Max(0.01f, Mathf.Abs(d.y)));
            return d * k;
        }

        public static StrikeHud Create(Transform parent)
        {
            var c = HlUi.Canvas("strike hud", 11);
            c.transform.SetParent(parent, false);
            var h = c.gameObject.AddComponent<StrikeHud>();
            h.Build();
            return h;
        }

        static Sprite Triangle()
        {
            if (tri != null) return tri;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "strike arrow" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float half = 26f * (60f - x) / 52f;
                    bool inside = x >= 6 && x <= 60 && Mathf.Abs(y - 32) <= half;
                    px[y * N + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            return tri = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }

        void Build()
        {
            root = (RectTransform)transform;
            var top = new Vector2(0.5f, 1f);
            box = HlUi.Img(root, "strike box", HlUi.Panel, Plate, new Vector2(0, -Top), new Vector2(W, H), top).rectTransform;
            title = HlUi.Label(box, StrikeHudText.Plant, 40, StatePalette.Bone, new Vector2(0, H * 0.5f - 28f), new Vector2(W - 20f, 48f), TextAnchor.MiddleCenter, true, 2.5f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * (PipW + PipGap);
                pipBack[i] = HlUi.Img(box, "pip back " + i, HlUi.Panel, new Color(StatePalette.GunmetalDark.r, StatePalette.GunmetalDark.g, StatePalette.GunmetalDark.b, 0.85f), new Vector2(x, -56f), new Vector2(PipW, PipH), top);
                pipLine[i] = HlUi.Img(box, "pip line " + i, HlUi.Border, StatePalette.Bone, new Vector2(x, -56f), new Vector2(PipW, PipH), top);
                pipText[i] = HlUi.Label(box, "SITE " + (i + 1), 28, StatePalette.Bone, new Vector2(x, H * 0.5f - 76f), new Vector2(PipW - 12f, PipH), TextAnchor.MiddleCenter, false, 0f);
                pipText[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            toast = HlUi.Label(box, "", 30, StrikeLook.Alert, new Vector2(0, H * 0.5f - 117f), new Vector2(W - 20f, 34f), TextAnchor.MiddleCenter, true, 2f);
            toast.horizontalOverflow = HorizontalWrapMode.Overflow;
            // the hold ring: round the crosshair, filled by PlantShare or PickupShare
            ringTrack = HlUi.Img(root, "hold track", HlUi.Ring, new Color(0.08f, 0.07f, 0.12f, 0.45f), Vector2.zero, new Vector2(RingSize, RingSize), new Vector2(0, 0));
            // the kept arc (GDD-D157 (2)): the site's progress after a shove, dim and draining, under the live fill
            kept = HlUi.Img(root, "kept arc", HlUi.Ring, StrikeLook.Plant, Vector2.zero, new Vector2(RingSize, RingSize), new Vector2(0, 0));
            kept.type = Image.Type.Filled; kept.fillMethod = Image.FillMethod.Radial360; kept.fillOrigin = (int)Image.Origin360.Top; kept.fillClockwise = true;
            kept.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            keptLabel = HlUi.Label(kept.rectTransform, StrikeHudText.Kept, 30, StrikeLook.Plant, new Vector2(0, -RingSize * 0.5f - 22f), new Vector2(320f, 44f), TextAnchor.MiddleCenter, true, 2.5f);
            kept.gameObject.SetActive(false);
            ring = HlUi.Img(root, "hold ring", HlUi.Ring, StrikeLook.Plant, Vector2.zero, new Vector2(RingSize, RingSize), new Vector2(0, 0));
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true;
            ringRect = ring.rectTransform; ringRect.pivot = ringTrack.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ringLabel = HlUi.Label(ring.rectTransform, StrikeHudText.Planting, 36, StrikeLook.Plant, new Vector2(0, -RingSize * 0.5f - 22f), new Vector2(320f, 48f), TextAnchor.MiddleCenter, true, 3f);
            ringTrack.gameObject.SetActive(false); ring.gameObject.SetActive(false);
            // the edge arrow with metres
            arrow = HlUi.Img(root, "strike arrow", Triangle(), StrikeLook.Bone, Vector2.zero, new Vector2(80f, 80f), new Vector2(0.5f, 0.5f));
            arrowRect = arrow.rectTransform;
            arrowLabel = HlUi.Label(root, "", 34, StrikeLook.Bone, Vector2.zero, new Vector2(240f, 40f), TextAnchor.MiddleCenter, true, 2.5f);
            arrowRect.gameObject.SetActive(false); arrowLabel.gameObject.SetActive(false);
            box.gameObject.SetActive(false);
        }

        public void Clear()
        {
            toastT = 0f; if (toast != null) toast.text = "";
            if (box != null) box.gameObject.SetActive(false);
            if (ring != null) { ring.gameObject.SetActive(false); ringTrack.gameObject.SetActive(false); kept.gameObject.SetActive(false); }
            lastKept = 0f; lastKeptSite = -1; drainHold = 0f;
            if (arrowRect != null) { arrowRect.gameObject.SetActive(false); arrowLabel.gameObject.SetActive(false); }
            shown = false;
        }

        /// <summary>A toast line for ToastTime seconds, newest wins.</summary>
        public void Toast(string text, Color col)
        {
            if (toast == null) return;
            toast.text = text; toast.color = col; toastT = ToastTime;
        }

        /// <summary>Update for one frame. show false (a map, the free camera) hides everything.</summary>
        public void Tick(Raid raid, int local, float dt, Camera cam, bool show)
        {
            bool live = show && raid != null && raid.Spec != null && raid.Spec.Kind == RaidKind.Strike && raid.State == RaidState.Playing && raid.Strikes.Count > 0;
            if (!live)
            {
                if (shown || box.gameObject.activeSelf) { box.gameObject.SetActive(false); ring.gameObject.SetActive(false); ringTrack.gameObject.SetActive(false); kept.gameObject.SetActive(false); arrowRect.gameObject.SetActive(false); arrowLabel.gameObject.SetActive(false); shown = false; }
                lastKept = 0f; lastKeptSite = -1; drainHold = 0f;
                return;
            }
            shown = true;
            var m = local >= 0 && local < raid.Mechs.Count ? raid.Mechs[local] : null;
            bool coop = raid.Mechs.Count > 1;
            var stripBox = BoxRect(root.rect.size, coop); float bs = stripBox.width / W;
            box.anchoredPosition = new Vector2(stripBox.center.x - root.rect.size.x * 0.5f, -Top);
            if (!Mathf.Approximately(box.localScale.x, bs)) box.localScale = new Vector3(bs, bs, 1f);
            box.gameObject.SetActive(true);
            var line = StrikeHudText.Title(raid, m);
            if (line != title.text) title.text = line;
            title.color = raid.PickupOn ? StrikeLook.Ours : StrikeHudText.ChargeNear(raid, m) != null ? StrikeLook.Plant : StatePalette.Bone;
            for (int i = 0; i < 3; i++)
            {
                bool has = i < raid.Strikes.Count;
                pipBack[i].gameObject.SetActive(has); pipLine[i].gameObject.SetActive(has); pipText[i].gameObject.SetActive(has);
                if (!has) continue;
                var s = raid.Strikes[i];
                var txt = StrikeHudText.Pip(s, i + 1); if (txt != pipText[i].text) pipText[i].text = txt;
                var col = StrikeHudText.PipColour(s);
                pipLine[i].color = col; pipText[i].color = col;
            }
            if (toastT > 0f)
            {
                toastT -= dt;
                var c = toast.color; c.a = toastT <= 0f ? 0f : Mathf.Clamp01(toastT / ToastFade); toast.color = c;
                if (toastT <= 0f) toast.text = "";
            }
            var size = root.rect.size;
            // the hold ring: at the aim point (the crosshair), for a plant or the pickup hold of the local mech
            float plant = m != null ? raid.PlantShare(m.Idx) : 0f, pick = m != null ? raid.PickupShare(m.Idx) : 0f;
            float share = Mathf.Max(plant, pick);
            bool hold = share > 0f;
            // the kept arc: not holding, near a site whose charge is part planted (shoved off, or a partner on it): dim, breathing while it drains
            float keptShare = 0f; StrikeSite ks = null;
            if (!hold) ks = StrikeHudText.KeptNear(raid, m, out keptShare);
            bool keptOn = ks != null;
            if (keptOn && ks.Id == lastKeptSite && keptShare < lastKept - 1e-5f) drainHold = StrikeHudText.DrainLatch;
            else if (!keptOn || ks.Id != lastKeptSite || keptShare > lastKept + 1e-5f) drainHold = 0f;
            else drainHold -= dt;
            bool draining = drainHold > 0f;
            lastKept = keptShare; lastKeptSite = keptOn ? ks.Id : -1;
            bool track = hold || keptOn;
            if (ringTrack.gameObject.activeSelf != track) ringTrack.gameObject.SetActive(track);
            if (ring.gameObject.activeSelf != hold) ring.gameObject.SetActive(hold);
            if (kept.gameObject.activeSelf != keptOn) kept.gameObject.SetActive(keptOn);
            if (track)
            {
                Vector2 at = size * 0.5f;
                if (cam != null && m != null) { var sp = cam.WorldToScreenPoint(new Vector3(m.AimX, m.AimY, m.AimZ)); at = new Vector2(sp.x, sp.y) * (size.x / Mathf.Max(1, Screen.width)); }
                ringTrack.rectTransform.anchoredPosition = ringRect.anchoredPosition = kept.rectTransform.anchoredPosition = at;
            }
            if (keptOn)
            {
                kept.fillAmount = keptShare;
                var kc = StrikeLook.Plant; kc.a = StrikeHudText.KeptAlphaAt(draining, Time.unscaledTime, Feel.FeelSettings.Reduced);
                kept.color = kc; keptLabel.color = kc;
            }
            if (hold)
            {
                ring.fillAmount = share;
                bool isPick = pick > 0f;
                var rc = isPick ? StrikeLook.Ours : StrikeLook.Plant; ring.color = rc; ringLabel.color = rc;
                string lbl = isPick ? StrikeHudText.Pickup : StrikeHudText.Planting; if (ringLabel.text != lbl) ringLabel.text = lbl;
            }
            // the edge arrow: toward the nearest open site (the pickup once lit) when it is off screen
            bool arrowOn = false;
            if (cam != null && StrikeHudText.ArrowTarget(raid, m, out var target, out float metres, out var ac))
            {
                var vp = cam.WorldToViewportPoint(target);
                var p = EdgePoint(vp, size, out bool inView, out float angle);
                if (!inView)
                {
                    arrowOn = true;
                    arrowRect.anchoredPosition = p;
                    arrowRect.localRotation = Quaternion.Euler(0, 0, angle);
                    var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    arrowLabel.rectTransform.anchoredPosition = p + new Vector2(-dir.x * (60f + 90f * Mathf.Abs(dir.x)), -dir.y * 60f);   // the words sit on the centre side so they never run off the edge
                    if (!arrowLabel.gameObject.activeSelf) arrowLabel.gameObject.SetActive(true);
                    arrow.color = ac; arrowLabel.color = ac;
                    var mt = StrikeHudText.Metres(metres); if (arrowLabel.text != mt) arrowLabel.text = mt;
                }
            }
            if (arrowRect.gameObject.activeSelf != arrowOn) arrowRect.gameObject.SetActive(arrowOn);
            if (arrowLabel.gameObject.activeSelf != arrowOn) arrowLabel.gameObject.SetActive(arrowOn);
        }
    }
}
