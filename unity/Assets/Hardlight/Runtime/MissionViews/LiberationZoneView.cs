using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Mission
{
    /// <summary>The Liberation zone's look (S1, plain): colours and sizes the EditMode tests and the juicer read.</summary>
    public static class LiberationLook
    {
        public static readonly Color Idle = StatePalette.Bone, Filling = PInk.Cyan, Held = HlPalette.GovGlow, Ours = PInk.Pink;
        public const float Lift = 0.15f, LineWidth = 0.6f, ArcWidth = 1.4f, FillAlpha = 0.16f, StampTime = 4f;
        public const int ArcSegments = 24;

        /// <summary>The ring's colour now: pink once LIBERATED, red while a unit holds the fill, cyan while it fills, bone otherwise.</summary>
        public static Color Ring(Raid r)
        {
            if (r.Liberated) return Ours;
            if (r.LibHeld) return Held;
            if (r.LibInside > 0 && r.LibFill < r.LibCap - 1e-5f && r.LibNext == 0 && r.Breather <= 0) return Filling;
            return Idle;
        }
    }

    // GDD-D208 (S1): the Liberation zone in the world. A ring of the zone's radius on its floor with a disc that grows with the fill, a red arc
    // on the ring over the called sector while a wave is incoming. The top line is the HUD's objective strip now (GDD-D211, S4: Ui.ObjectiveStrip;
    // a wave held is its toast); the LIBERATED stamp stays here, under the toast band so it never overlaps the strip or a toast. Views only (TDD-D16):
    // it reads the Raid and its events and writes nothing back. Polish (the juicer's LiberationFx): the arc's edge arrow, the stamp's punch,
    // the ring flipping pink with a Krew line, the bounty counting up.
    public sealed class LiberationZoneView : MonoBehaviour
    {
        HlRunner runner;
        Raid bound;
        Transform world;
        GroundShape ring;
        LineRenderer arc; Material arcMat;
        Canvas canvas; Text stamp;
        float stampT;
        readonly Vector3[] arcPts = new Vector3[LiberationLook.ArcSegments + 1];

        /// The stamp now (tests).
        public string StampText => stamp != null && stampT > 0f ? stamp.text : "";
        public bool ArcShown => arc != null && arc.enabled;

        public static bool Active(Raid r) => r != null && r.Spec != null && r.Spec.Kind == RaidKind.Liberation;

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r;
            if (runner != null) runner.SimEvent += OnRunnerEvent;
        }

        void OnRunnerEvent(HlEvent e) => OnSim(e, runner != null ? runner.Raid : null);

        void OnDestroy()
        {
            if (runner != null) runner.SimEvent -= OnRunnerEvent;
            Clear();
        }

        void Update() { if (runner != null) Tick(Time.unscaledDeltaTime, runner.Raid); }

        public void Bind(Raid raid)
        {
            Clear(); bound = raid;
            if (!Active(raid)) return;
            world = new GameObject("liberation zone").transform; world.SetParent(transform, false);
            ring = GroundShape.Make(world, "liberation ring"); ring.Line.widthMultiplier = LiberationLook.LineWidth;
            arcMat = new Material(HlShaderRefs.Find("Sprites/Default")) { name = "liberation incoming arc" };
            arc = new GameObject("incoming arc").AddComponent<LineRenderer>(); arc.transform.SetParent(world, false);
            arc.sharedMaterial = arcMat; arc.useWorldSpace = true; arc.loop = false; arc.widthMultiplier = LiberationLook.ArcWidth;
            arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; arc.receiveShadows = false; arc.positionCount = arcPts.Length;
            arc.startColor = arc.endColor = LiberationLook.Held; arc.enabled = false;
            canvas = HlUi.Canvas("liberation line", 11); canvas.transform.SetParent(transform, false);
            var top = (RectTransform)canvas.transform;
            stamp = HlUi.Label(top, "", 56, LiberationLook.Ours, Vector2.zero, new Vector2(1000f, StampH), TextAnchor.MiddleCenter, true, 3f);
            Anchor(stamp.rectTransform, -StampTop);
            stamp.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        /// The stamp's top edge, px down from the canvas top: under the toast band (HlHud.ToastY, its 56 px line) with a gap, so the strip (to
        /// ObjectiveStrip.Bottom), a toast and the stamp never share a band (GF-5, S1 review minor 8).
        public const float StampH = 70f;
        public static float StampTop => HlHud.ToastY(false) + HlHud.ToastH * 0.5f + 8f;

        static void Anchor(RectTransform rt, float y) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2(0f, y); }

        void Clear()
        {
            if (world != null) { Kill(world.gameObject); world = null; }
            if (canvas != null) { Kill(canvas.gameObject); canvas = null; }
            if (ring != null) { Kill(ring.LineMat); Kill(ring.FillMat); Kill(ring.Mesh); ring = null; }
            if (arcMat != null) { Kill(arcMat); arcMat = null; }
            arc = null; stamp = null; stampT = 0f;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        /// The one stamp: LIBERATED (a wave held is the HUD's toast now, GDD-D211 (4)).
        public void OnSim(in HlEvent e, Raid raid)
        {
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (stamp == null) return;
            if (e.Type == HlEv.Liberated) Stamp(StampWords(e.A), LiberationLook.Ours);
        }

        void Stamp(string s, Color c) { stamp.text = s; stamp.color = c; stampT = LiberationLook.StampTime; }
        /// LIBERATED with the bounty each pilot got (GF-3: the reward is said; the strip says the next step, LIBERATED · EXTRACT ▸ ENTER).
        public static string StampWords(int bounty) => bounty > 0 ? LiberationWords.Liberated + " · +" + bounty + " SCRAP" : LiberationWords.Liberated;

        public void Tick(float dt, Raid raid)
        {
            if (!ReferenceEquals(raid, bound)) Bind(raid);
            if (ring == null) return;
            bool live = raid.State == RaidState.Playing || raid.Liberated;
            ring.Go.SetActive(live); canvas.enabled = live;
            if (!live) return;
            var c = new Vector3(raid.LibX, raid.LibY + LiberationLook.Lift, raid.LibZ);
            ring.SetRing(c, raid.LibR, raid.LibR * Mathf.Sqrt(Mathf.Clamp01(raid.LibFill)));   // the disc's area grows with the fill
            var col = LiberationLook.Ring(raid);
            ring.Colour(col, new Color(col.r, col.g, col.b, LiberationLook.FillAlpha));
            bool incoming = raid.LibNext > 0 && raid.LibSector >= 0;
            arc.enabled = incoming;
            if (incoming)
            {
                float span = 2f * Mathf.PI / LibTune.Sectors, a0 = raid.LibSector * span, r = raid.LibR + 1f;
                for (int i = 0; i < arcPts.Length; i++) { float a = a0 + span * i / LiberationLook.ArcSegments; arcPts[i] = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r; }
                arc.SetPositions(arcPts);
            }
            if (stampT > 0f) stampT -= dt;
            stamp.enabled = stampT > 0f;
        }
    }
}
