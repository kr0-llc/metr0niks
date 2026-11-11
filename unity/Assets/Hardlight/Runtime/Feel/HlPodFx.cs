using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // Drop-pod markers (kr0, 2026-11-02: "more obvious where they are, and their expiration time"). Views only; reads
    // Raid.Pods and the enemy count, listens to PodGone / PodsCleared. For each pod on the floor:
    //   a tall inked light column (Hardlight/PodBeacon, a near pass plus a dim checker ghost through buildings), widened
    //   with distance so it reads across the district, in the crew colour (cyan Field repair, pink Overclock)
    //   a ground ring at the pickup radius
    //   an edge arrow with the distance when the pod is off screen (HlPodHud)
    // The final wave is the one where clearing it despawns the pods (PodWatch.Expiring); with two or fewer enemies left
    // the column and ring flash at 2.4 Hz and a short tick keeps time. When the prompt opens each lost pod fizzles
    // (column collapses, ring blows out, sparks) and the HUD says how many were lost. Reduced effects (F8): no flashing.
    public sealed class HlPodFx : MonoBehaviour
    {
        sealed class Beacon
        {
            public int Id = -1; public PodType Type; public Vector3 Pos; public bool Landed;
            public float Fizzle = -1;                  // seconds into the fizzle; -1 not fizzling
            public GameObject Root; public Transform Column, Ring;
            public Material ColMat, ColGhost, RingMat, RingGhost;     // near (opaque cutout column, blended ring) and the through-the-wall ghost of each
        }

        HlRunner runner; HlFeel feel;
        Raid seen;
        Mesh cyl, quad;
        Shader shader;
        HlPodHud hud;
        readonly List<Beacon> live = new List<Beacon>(), free = new List<Beacon>();
        readonly List<int> goneIds = new List<int>();
        float phase, tickPhase;
        int arrowsShown;
        public int Live => live.Count;
        public bool Warning { get; private set; }
        public float Pulse { get; private set; } = 1f;
        public HlPodHud Hud => hud;

        public void Init(HlRunner r, HlFeel f)
        {
            runner = r; feel = f;
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cyl = c.GetComponent<MeshFilter>().sharedMesh; Destroy(c);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); quad = q.GetComponent<MeshFilter>().sharedMesh; Destroy(q);
            shader = HlPalette.PodBeacon;
            hud = HlPodHud.Create(transform);
        }

        public void OnSim(in HlEvent e)
        {
            if (e.Type == HlEv.PodGone)
            {
                // the sim has already emptied Pods; the beacon we kept for this id plays the fizzle
                foreach (var b in live)
                    if (b.Id == e.A && b.Fizzle < 0)
                    {
                        b.Fizzle = 0;
                        var tint = Tint(b.Type);
                        feel.Bursts.Emit(Burst.Sparks, b.Pos + Vector3.up * 1.2f, 22, Vector3.up, 1.6f, tint);
                        feel.Bursts.Emit(Burst.Dust, b.Pos + Vector3.up * 0.4f, 8, Vector3.zero, 1.5f);
                    }
            }
            else if (e.Type == HlEv.PodsCleared) hud.ShowLost(PodWatch.LostLine(e.A));
        }

        public static Color Tint(PodType t) => t == PodType.Repair ? PInk.Cyan : PInk.Pink;

        public void Clear()
        {
            for (int i = live.Count - 1; i >= 0; i--) Release(live[i], i);
            hud.Clear(); phase = tickPhase = 0; Warning = false;
        }

        Beacon Take()
        {
            if (free.Count > 0) { var b = free[free.Count - 1]; free.RemoveAt(free.Count - 1); b.Root.SetActive(true); return b; }
            var nb = new Beacon { Root = new GameObject("pod beacon") };
            nb.Root.transform.SetParent(transform, false);
            nb.ColMat = Mat("pod column", false, false); nb.ColGhost = Mat("pod column ghost", false, true);
            nb.RingMat = Mat("pod ring", true, false); nb.RingGhost = Mat("pod ring ghost", true, true);
            nb.Column = Part("column", cyl, nb.ColMat, nb.ColGhost, nb.Root.transform);
            nb.Ring = Part("ring", quad, nb.RingMat, nb.RingGhost, nb.Root.transform);
            nb.Ring.rotation = Quaternion.Euler(90, 0, 0);
            return nb;
        }

        // The column is an opaque cutout so it writes depth (the ink pass paints depthless pixels as sky and would erase it);
        // the ring is blended on the floor; each has a ghost (ZTest Greater) that shows only where a building hides it.
        Material Mat(string name, bool ring, bool ghost)
        {
            var m = new Material(shader) { name = name };
            m.SetFloat("_Ring", ring ? 1f : 0f); m.SetFloat("_Ghost", ghost ? 1f : 0f);
            bool opaque = !ring && !ghost;
            m.SetFloat("_Cutout", opaque ? 1f : 0f);
            m.SetFloat("_ZTest", ghost ? 5f : 4f);                     // Greater / LessEqual
            m.SetFloat("_ZWrite", opaque ? 1f : 0f);
            m.SetFloat("_Src", opaque ? 1f : 5f); m.SetFloat("_Dst", opaque ? 0f : 10f);   // One Zero / SrcAlpha OneMinusSrcAlpha
            m.renderQueue = opaque ? 2460 : ghost ? 3051 : 3050;
            return m;
        }

        static Transform Part(string name, Mesh mesh, Material near, Material ghost, Transform parent)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterials = new[] { near, ghost };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        void Release(Beacon b, int index)
        {
            b.Id = -1; b.Fizzle = -1; b.Root.SetActive(false);
            live.RemoveAt(index); free.Add(b);
        }

        void LateUpdate()
        {
            var raid = runner.Raid;
            if (raid == null) return;
            if (raid != seen) { seen = raid; Clear(); }
            var mech = raid.Mechs[Mathf.Clamp(runner.LocalIdx, 0, raid.Mechs.Count - 1)];   // arrows point from my mech
            // the Netsight map carries its own pod labels: the street pod line and arrows stay off while it is open (QA UX-2)
            bool shown = !runner.CameraFree && !runner.Hud.TitleShown && raid.State == RaidState.Playing && !runner.Paused && HlHud.StreetVisible(mech);
            float dt = Time.unscaledDeltaTime;
            bool reduced = FeelSettings.Reduced;

            int left = PodWatch.EnemiesLeft(raid);
            bool expiring = PodWatch.Expiring(raid);
            Warning = PodWatch.Warning(expiring, raid.Pods.Count, left);
            phase += PodWatch.Rate(Warning, reduced) * dt;
            if (phase > 1000f) phase -= 1000f;
            Pulse = PodWatch.Pulse(phase, Warning, reduced);

            // the warning tick keeps time with the flash (always at the warning rate, so reduced effects still hear it)
            if (Warning && shown)
            {
                float before = tickPhase; tickPhase += PodWatch.WarnRate * dt;
                if (Mathf.Floor(tickPhase) > Mathf.Floor(before)) feel.Audio.Play(Sfx.PodWarn, 0.32f, PodWatch.TickPitch(left), null);
            }
            else tickPhase = 0;

            Sync(raid);

            var cam = runner.Cam;
            var from = new Vector3(mech.X, mech.Y, mech.Z);
            int arrows = 0;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                float dist = Vector3.Distance(cam.transform.position, b.Pos);
                if (b.Fizzle >= 0)
                {
                    b.Fizzle += dt;
                    if (b.Fizzle >= PodWatch.FizzleTime) { Release(b, i); continue; }
                }
                Draw(b, dist, shown);
                if (shown && b.Fizzle < 0 && arrows < 8)
                {
                    var sp = cam.WorldToScreenPoint(b.Pos + Vector3.up * 3f);
                    if (PodWatch.EdgeArrow(sp, Screen.width, Screen.height, PodWatch.ArrowMargin * Screen.height / 1080f, out var pos, out float ang))
                        hud.SetArrow(arrows++, pos, ang, Vector3.Distance(from, b.Pos), Tint(b.Type), Pulse);
                }
            }
            hud.HideArrows(arrows);
            arrowsShown = arrows;

            string text = shown ? PodWatch.Line(raid) : "";
            hud.SetLine(text, Pulse, Warning);
            hud.Tick(dt);
        }

        public int ArrowsShown => arrowsShown;

        // one beacon for every pod on the floor; a beacon whose pod is gone without a PodGone (taken) is released at once
        void Sync(Raid raid)
        {
            foreach (var o in raid.Pods)
            {
                Beacon b = null;
                foreach (var x in live) if (x.Id == o.Id) { b = x; break; }
                if (b == null)
                {
                    b = Take(); b.Id = o.Id; b.Type = o.Type; live.Add(b);
                    b.Fizzle = -1;
                    foreach (var m in Mats(b)) m.SetColor("_Colour", Tint(o.Type) * 2.2f);
                }
                b.Pos = new Vector3(o.X, o.Y, o.Z); b.Landed = o.Landed;
            }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                if (b.Fizzle >= 0) continue;
                bool there = false;
                foreach (var o in raid.Pods) if (o.Id == b.Id) { there = true; break; }
                if (!there) Release(b, i);
            }
        }

        static Material[] Mats(Beacon b) => new[] { b.ColMat, b.ColGhost, b.RingMat, b.RingGhost };
        void SetCol(Beacon b, string n, float v) { b.ColMat.SetFloat(n, v); b.ColGhost.SetFloat(n, v); }
        void SetRing(Beacon b, string n, float v) { b.RingMat.SetFloat(n, v); b.RingGhost.SetFloat(n, v); }

        void Draw(Beacon b, float dist, bool shown)
        {
            b.Root.SetActive(shown);
            if (!shown) return;
            float k = b.Fizzle < 0 ? 0f : Mathf.Clamp01(b.Fizzle / PodWatch.FizzleTime);
            float w = PodWatch.ColumnWidth(dist) * (b.Landed ? 1f : 0.6f);
            float h = PodWatch.BeaconHeight * (1f - k * k);                  // the column collapses onto the pad
            float fade = (b.Landed ? 1f : 0.45f) * (1f - Mathf.Clamp01((k - 0.5f) * 2f));
            float flash = b.Fizzle < 0 ? 0f : 1f - k;
            float pulse = b.Fizzle >= 0 ? 1f : Pulse;
            // the column: Unity's cylinder is 2 m tall and 1 m wide, so scale y by half the height
            b.Column.position = b.Pos + Vector3.up * (h * 0.5f);
            b.Column.localScale = new Vector3(w * (1f - k * 0.7f), h * 0.5f, w * (1f - k * 0.7f));
            SetCol(b, "_Base", b.Pos.y); SetCol(b, "_Height", PodWatch.BeaconHeight);
            SetCol(b, "_Pulse", pulse); SetCol(b, "_Fade", fade); SetCol(b, "_Flash", flash);
            // the ring: diameter so the printed ring (0.8 of the half-size) sits at the pickup radius; an incoming pod's is smaller and fainter
            float ringHalf = HlTune.PodTake / 0.8f;
            float grow = 1f + k * 0.7f;
            b.Ring.position = b.Pos + Vector3.up * 0.12f;
            float landScale = b.Landed ? 1f : 0.6f;
            b.Ring.localScale = new Vector3(ringHalf * 2f * grow * landScale, ringHalf * 2f * grow * landScale, 1f);
            SetRing(b, "_Pulse", pulse); SetRing(b, "_Fade", (b.Landed ? 1f : 0.6f) * (1f - k)); SetRing(b, "_Flash", flash);
        }
    }
}
