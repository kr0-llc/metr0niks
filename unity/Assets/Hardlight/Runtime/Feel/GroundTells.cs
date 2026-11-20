using System.Collections.Generic;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Feel
{
    // Ground telegraphs for the two hits QA found were not seen coming (run 2, QA-4): the boss's slam and a street span about to fall. Views only; no rule changes.
    //   Boss slam: a red ring on the ground where the stomp lands (its hit radius, HlRoster.BossStompR) and an amber ring under the pillar it grips, for the 1.3 s tell.
    //   Collapse:  a dark dust shadow on the ground under a creaking piece's footprint, with a dust-coloured outline, for its whole creak
    //              (a span 1.2 s, any other piece 0.9 s; kr0 2026-11-07). At most MaxCreakShades at once, so a building letting go
    //              cannot push the boss's slam ring out of the pool.
    //   Walker ram (workstream B, QA-2): a lane on the ground from the walker along its charge line, as long as the ram runs and as wide as its hit,
    //              drawn the frame WalkerTell lands; it shrinks behind the walker as it runs and goes at the hit or the end of the charge.
    //   Walker sprint (GDD-D146, 2026-11-19): a hazard-amber lane from the walker along its heading for the run to come (17.5 m at most), turning with it while it stands and
    //              shortening as it runs; amber, not red, since the run itself does no damage; the red ram lane follows when it ends in WalkerTell.
    //   Walker stomp (GDD-D146): the stomp's whole reach (StompR) as a red arc round the walker, open across the safe front 90 degrees, and a second arc growing out to it
    //              over the 0.6 s tell; both go on the blow or when the walker leaves its Stomp.
    //   Drone call (GDD-D147): the two bands the called drones land between (CallLo, CallHi) round the Juggernaut for the 1 s roar.
    //   Shoulder bash (GDD-D147 (7), BossTell B 7): the bash's whole ring (ShoulderR, 9.5 m) round the Juggernaut's feet in red with a light fill, and a second ring
    //              closing from the ring onto its body over the 0.7 s tell, so the moment it lands reads; both go on the bash, or at once when a stagger or a
    //              Blackout cancels it (B 7 with V 0). The boss stands still through the tell (the sim stops it), so the rings stay put.
    //   Bulwark bash (QA-3): a fan of the bash's reach (BashHitR, the shield's arc) that follows the Bulwark's heading, since the blow goes where it faces
    //              at the strike, not where it faced at the tell; it goes when the bash lands.
    public sealed class GroundTells : MonoBehaviour
    {
        public const int MaxTells = 12, RingSegments = 48, MaxCreakShades = 6;
        public static readonly Color SlamRed = new Color(1f, 0.28f, 0.24f), PillarAmber = new Color(1f, 0.76f, 0.28f), Dust = new Color(0.82f, 0.74f, 0.6f);
        public static readonly Color WreckOrange = new Color(1f, 0.52f, 0.12f);   // kr0 2026-11-18: the burning span (sodium orange, the state palette)

        sealed class Tell
        {
            public GameObject Go; public LineRenderer Line; public MeshRenderer Shade; public Material Mat;
            public float Age, Life; public Color Colour; public float Fill; public bool Creak;
            public Enemy Who; public Mode How; public Vector2 Facing; public Mesh Sector; public Vector3[] Verts; public float Len;
            public float Radius; public bool Grow;
            public bool Shoulder; public Vector3 Centre;   // GDD-D147 (7): a shoulder-bash ring (tracked on the boss; Centre its feet)
        }
        public enum Mode { Ring, Lane, Arc, Run, Grow }
        static readonly Vector3[] laneBuf = new Vector3[4];
        public const int StompArcPoints = 28;
        public const float RunHalfWidth = 1.8f;
        static readonly Vector3[] stompBuf = new Vector3[StompArcPoints];
        static int[] fanTris;
        public const int ArcSegments = 16;
        public const float LaneLift = 0.2f;
        HlRunner runner; Shader sprite;
        readonly List<Tell> live = new List<Tell>();
        readonly Stack<Tell> free = new Stack<Tell>();
        public int Active => live.Count;
        public int Lanes => Count(Mode.Lane);
        public int Arcs => Count(Mode.Arc);
        public int Rings => Count(Mode.Ring);
        public int Runs => Count(Mode.Run);
        public int Grows => Count(Mode.Grow);
        int Count(Mode m) { int n = 0; foreach (var t in live) if (t.How == m) n++; return n; }
        // The unit direction (x, z) an enemy's live arc is drawn facing, for the tests.
        public bool TryFacing(Enemy who, out Vector2 facing)
        {
            foreach (var t in live) if (t.Who == who && t.How == Mode.Arc) { facing = t.Facing; return true; }
            facing = default; return false;
        }
        // The length of an enemy's live ram lane, for the tests.
        public bool TryLength(Enemy who, out float len)
        {
            foreach (var t in live) if (t.Who == who && t.How == Mode.Lane) { len = t.Len; return true; }
            len = 0f; return false;
        }
        public bool Tracks(Enemy who, Mode how) { foreach (var t in live) if (t.Who == who && t.How == how) return true; return false; }

        // ---- the shapes (pure; tested)
        // The ram's length: how far a walker runs in one charge (the default tune; the live lane uses RamLengthAt(raid.Move.WalkerChargeSpeed)).
        public static float RamLength => RamLengthAt(HlTune.WalkerChargeSpeed);
        public static float RamLengthAt(float chargeSpeed) => chargeSpeed * HlTune.WalkerCharge;
        // The ram stops at a wall (the sim ends the run when the body is blocked): the lane is cut where a ray at the sim's ram height meets one.
        public static float ClipToWall(District d, float x, float y, float z, float cx, float cz, float len)
        {
            if (d == null) return len;
            float l = Mathf.Sqrt(cx * cx + cz * cz); if (l < 1e-5f) return len;
            return d.Ray(x, y + 2f, z, cx / l, 0f, cz / l, len, out _, out _, out _, out float hit) ? Mathf.Min(len, hit) : len;
        }
        // The four corners of a lane from o along (cx, cz), len long and 2 * halfW wide.
        public static void LaneCorners(Vector3 o, float cx, float cz, float halfW, float len, Vector3[] c)
        {
            float l = Mathf.Sqrt(cx * cx + cz * cz); if (l < 1e-5f) { cx = 0; cz = 1; l = 1; }
            cx /= l; cz /= l;
            var side = new Vector3(-cz, 0, cx) * halfW; var end = o + new Vector3(cx, 0, cz) * len;
            c[0] = o - side; c[1] = o + side; c[2] = end + side; c[3] = end - side;
        }
        // The fan of a bash: pts[0] is the centre, pts[1..] sweep the arc from head - half to head + half. Heading is the sim's: forward = (sin, cos).
        public static void ArcPoints(Vector3 o, float head, float radius, float halfDeg, Vector3[] pts)
        {
            int n = pts.Length - 1; pts[0] = o;
            for (int i = 0; i < n; i++)
            {
                float a = head + (n > 1 ? Mathf.Lerp(-halfDeg, halfDeg, i / (float)(n - 1)) : 0f) * Mathf.Deg2Rad;
                pts[i + 1] = o + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius;
            }
        }
        /// The run still to come, in metres, for a walker whose Sprint timer reads t: the whole run while it stands for the tell (T above SprintTime), then what is left.
        public static float RunLengthAt(float t) => t > HlTune.SprintTime ? HlTune.SprintTime * HlTune.SprintSpeed : Mathf.Max(2f, t * HlTune.SprintSpeed);
        /// The stomp's arc: pts sweep from head + frontDeg to head + 360 - frontDeg degrees round o at radius (forward is (sin, cos)), so the safe front cone is left open.
        public static void StompArc(Vector3 o, float head, float radius, float frontDeg, Vector3[] pts)
        {
            int n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                float a = head + (frontDeg + (360f - 2f * frontDeg) * (n > 1 ? i / (float)(n - 1) : 0f)) * Mathf.Deg2Rad;
                pts[i] = o + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
            }
        }
        public int CreakShades { get { int n = 0; foreach (var t in live) if (t.Creak) n++; return n; } }

        /// The smarter mobs' feel piece (camp ring, flank chevron, sprint and stomp dust, the hurl and call sounds): made by Init, fed every event from here.
        public MobAiFx Mobs { get; private set; }

        public void Init(HlRunner r)
        {
            runner = r;
            if (Mobs == null) { Mobs = new GameObject("mob ai fx").AddComponent<MobAiFx>(); Mobs.transform.SetParent(transform, false); Mobs.Init(r, GetComponent<HlFeel>()); }
        }

        public void OnSim(in HlEvent e) { OnSim(e, runner != null ? runner.Raid : null); }

        public void OnSim(in HlEvent e, Raid raid)
        {
            if (raid == null) return;
            if (Mobs != null) Mobs.OnSim(e, raid);
            if (e.Type == HlEv.WalkerSprintTell)
            {
                var who = Find(raid, e.A);
                if (who != null && who.Kind == EnemyKind.Walker) AddRun(raid, who);
            }
            else if (e.Type == HlEv.WalkerStompTell)
            {
                var who = Find(raid, e.A);
                if (who != null && who.Kind == EnemyKind.Walker) AddStomp(who, e.V > 0f ? e.V : HlTune.StompTell, e.X2 > 0f ? e.X2 : HlTune.StompR);
            }
            else if (e.Type == HlEv.BossTell && e.B == 7)
            {   // GDD-D147 (7), the shoulder drop: its ring, and a ring closing on the boss as the bash nears; V 0 is the cancel
                var boss = Find(raid, e.A);
                DropShoulder(e.A);
                if (e.V > 0f && boss != null) AddShoulder(raid, boss, new Vector3(e.X, e.Y, e.Z), e.X2 > 0f ? e.X2 : HlRoster.ShoulderR, e.V);
            }
            else if (e.Type == HlEv.BossTell && e.B == 6)
            {   // GDD-D147, the drone call: the band the two drones land in, for the roar
                float y = raid.FloorAt(e.X, e.Z, 1f, e.Y + 1f) + 0.2f;
                AddRing(new Vector3(e.X, y, e.Z), HlRoster.CallLo, SlamRed, Mathf.Max(0.3f, e.V), 0f);
                AddRing(new Vector3(e.X, y, e.Z), HlRoster.CallHi, SlamRed, Mathf.Max(0.3f, e.V), 0f);
            }
            else if (e.Type == HlEv.WalkerTell || e.Type == HlEv.BulwarkTell)
            {
                var who = Find(raid, e.A);
                if (who == null) return;
                if (e.Type == HlEv.WalkerTell && who.Kind == EnemyKind.Walker) AddLane(raid, who);
                else if (e.Type == HlEv.BulwarkTell && who.Kind == EnemyKind.Bulwark) AddArc(who);
            }
            else if (e.Type == HlEv.BossTell && e.B == 2)
            {
                AddRing(new Vector3(e.X, raid.FloorAt(e.X, e.Z, 1f, e.Y + 1f) + 0.2f, e.Z), HlRoster.BossStompR, SlamRed, Mathf.Max(0.3f, e.V), 0.9f);
                AddRing(new Vector3(e.X2, raid.FloorAt(e.X2, e.Z2, 1f, e.Y2) + 0.2f, e.Z2), 3.2f, PillarAmber, Mathf.Max(0.3f, e.V), 0f);
            }
            else if (e.Type == HlEv.BossTell && e.B == 4)
            {   // kr0 2026-11-18, the quake ring: its whole reach (X2) in red for the tell; the wave itself is EventViewsFx's
                AddRing(new Vector3(e.X, raid.FloorAt(e.X, e.Z, 1f, e.Y + 1f) + 0.2f, e.Z), Mathf.Max(1f, e.X2), SlamRed, Mathf.Max(0.3f, e.V), 0.12f);
                AddRing(new Vector3(e.X, raid.FloorAt(e.X, e.Z, 1f, e.Y + 1f) + 0.2f, e.Z), HlRoster.BossRadius + 1f, SlamRed, Mathf.Max(0.3f, e.V), 0.6f);
            }
            else if (e.Type == HlEv.BossTell && e.B == 5)
            {   // kr0 2026-11-18, the leap: where it will land (fixed at the tell), through the crouch and the flight
                AddRing(new Vector3(e.X2, raid.FloorAt(e.X2, e.Z2, 1f, e.Y2 + 1f) + 0.2f, e.Z2), HlRoster.LeapR, SlamRed, Mathf.Max(0.3f, e.V + HlRoster.LeapAir), 0.9f);
            }
            else if (e.Type == HlEv.Wreck)
            {   // kr0 2026-11-18, a burning wreck: its reach for as long as it burns (X2)
                AddRing(new Vector3(e.X, e.Y + 0.2f, e.Z), Mathf.Max(1f, e.V), WreckOrange, Mathf.Max(0.3f, e.X2), 0.35f);
            }
            else if (e.Type == HlEv.ChunkCreak && e.A >= 0 && e.A < raid.District.Chunks.Count && CreakShades < MaxCreakShades)
            {
                var c = raid.District.Chunks[e.A];
                if (c.Kind != ChunkKind.Ground) AddShade(raid, c, CreakFeel.Total(c.Kind));
            }
        }

        static Enemy Find(Raid raid, int id) { foreach (var b in raid.Enemies) if (b.Id == id && b.Alive) return b; return null; }

        // A boss slam ring (a ring that is not a creak shade) is never the one pushed out: the oldest other tell goes first.
        static bool Keep(Tell t) => t.How == Mode.Ring && !t.Creak;

        Tell Take()
        {
            if (live.Count >= MaxTells)
            {
                int k = 0; for (int i = 0; i < live.Count; i++) if (!Keep(live[i])) { k = i; break; }
                Release(live[k]); live.RemoveAt(k);
            }
            Tell t;
            if (free.Count > 0) t = free.Pop();
            else
            {
                if (sprite == null) sprite = HlShaderRefs.Find("Sprites/Default");
                t = new Tell { Go = new GameObject("ground tell"), Mat = new Material(sprite) { name = "ground tell" } };
                t.Go.transform.SetParent(transform, false);
                t.Line = t.Go.AddComponent<LineRenderer>(); t.Line.sharedMaterial = new Material(sprite) { name = "ground tell line" }; t.Line.useWorldSpace = true; t.Line.loop = true; t.Line.shadowCastingMode = ShadowCastingMode.Off;
                var shade = new GameObject("shade"); shade.transform.SetParent(t.Go.transform, false);
                shade.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.GroundQuad();
                t.Shade = shade.AddComponent<MeshRenderer>(); t.Shade.sharedMaterial = t.Mat; t.Shade.shadowCastingMode = ShadowCastingMode.Off;
            }
            t.Go.SetActive(true); t.Age = 0; t.Who = null; t.How = Mode.Ring; t.Grow = false; t.Shoulder = false; t.Line.loop = true; if (t.Shade != null) t.Shade.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.GroundQuad(); live.Add(t);
            return t;
        }

        void AddRing(Vector3 c, float radius, Color col, float life, float fill)
        {
            var t = Take(); t.Life = life; t.Colour = col; t.Fill = fill; t.Creak = false; t.How = Mode.Ring;
            t.Shade.gameObject.SetActive(fill > 0f);
            t.Shade.transform.position = c; t.Shade.transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
            t.Line.enabled = true; t.Line.positionCount = RingSegments; t.Line.widthMultiplier = 0.45f;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i * Mathf.PI * 2f / RingSegments;
                t.Line.SetPosition(i, c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
            }
        }

        void AddShade(Raid raid, Chunk c, float life)
        {
            float w = c.MaxX + 1f - c.MinX, d = c.MaxZ + 1f - c.MinZ, cx = (c.MinX + c.MaxX + 1f) * 0.5f, cz = (c.MinZ + c.MaxZ + 1f) * 0.5f;
            float y = raid.FloorAt(cx, cz, Mathf.Min(w, d) * 0.25f, c.MinY - 0.5f) + 0.15f;
            var t = Take(); t.Life = life; t.Colour = Dust; t.Fill = 0.55f; t.Creak = true;
            t.Shade.gameObject.SetActive(true);
            t.Shade.transform.position = new Vector3(cx, y, cz); t.Shade.transform.localScale = new Vector3(w, 1f, d);
            t.Line.enabled = true; t.Line.positionCount = 4; t.Line.widthMultiplier = 0.35f;
            t.Line.SetPosition(0, new Vector3(cx - w / 2, y, cz - d / 2)); t.Line.SetPosition(1, new Vector3(cx - w / 2, y, cz + d / 2));
            t.Line.SetPosition(2, new Vector3(cx + w / 2, y, cz + d / 2)); t.Line.SetPosition(3, new Vector3(cx + w / 2, y, cz - d / 2));
        }

        // The shoulder bash (GDD-D147 (7)): the fixed ring at its reach with a light fill, and a closing ring (Mode.Grow's ring twin) from the reach onto the body.
        // Both track the boss (Who) and go when Raid.ShoulderTelling turns false: the bash, a stagger or a Blackout. Rings are never pushed out of the pool.
        public int ShoulderRings { get { int n = 0; foreach (var t in live) if (t.Shoulder) n++; return n; } }
        /// The closing ring's radius at share p (0 to 1) of the tell: from the bash's reach in to the boss's body, easing in so the last beat is quick.
        public static float ShoulderClose(float reach, float body, float p) { p = Mathf.Clamp01(p); return Mathf.Lerp(reach, body, p * p); }

        void AddShoulder(Raid raid, Enemy boss, Vector3 feet, float reach, float tell)
        {
            var c = new Vector3(feet.x, raid.FloorAt(feet.x, feet.z, 1f, feet.y + 1f) + 0.2f, feet.z);
            for (int k = 0; k < 2; k++)
            {
                var t = Take(); t.Who = boss; t.How = Mode.Ring; t.Shoulder = true; t.Grow = k == 1; t.Radius = reach; t.Centre = c;
                t.Life = tell + 0.15f; t.Colour = SlamRed; t.Fill = k == 0 ? 0.32f : 0f; t.Creak = false;
                t.Shade.gameObject.SetActive(k == 0);
                t.Shade.transform.position = c; t.Shade.transform.localScale = new Vector3(reach * 2f, 1f, reach * 2f);
                t.Line.enabled = true; t.Line.positionCount = RingSegments; t.Line.widthMultiplier = k == 0 ? 0.5f : 0.35f;
                PlaceShoulder(t);
            }
        }

        void PlaceShoulder(Tell t)
        {
            float r = t.Grow ? ShoulderClose(t.Radius, t.Who != null ? t.Who.R + 1f : 3f, t.Age / Mathf.Max(0.05f, t.Life - 0.15f)) : t.Radius;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i * Mathf.PI * 2f / RingSegments;
                t.Line.SetPosition(i, t.Centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
            }
        }

        void DropShoulder(int bossId)
        {
            for (int i = live.Count - 1; i >= 0; i--) if (live[i].Shoulder && live[i].Who != null && live[i].Who.Id == bossId) { Release(live[i]); live.RemoveAt(i); }
        }

        // The ram lane: a red strip along the charge line, the walker's hit width, from the walker to the end of the run.
        void AddLane(Raid raid, Enemy w)
        {
            if (Tracks(w, Mode.Lane)) return;                                    // a tell delivered twice (a resim, a replayed frame) draws one lane
            var t = Take(); t.Who = w; t.How = Mode.Lane; t.Life = HlTune.WalkerTell + HlTune.WalkerCharge + 0.2f; t.Colour = SlamRed; t.Fill = 0.5f; t.Creak = false;
            t.Facing = new Vector2(w.Cx, w.Cz);
            t.Shade.gameObject.SetActive(true); t.Line.enabled = true; t.Line.positionCount = 4; t.Line.widthMultiplier = 0.4f;
            PlaceLane(raid, t);
        }

        void PlaceLane(Raid raid, Tell t)
        {
            var w = t.Who; float halfW = w.R + raid.Move.MechRadius + 0.3f;
            float done = w.State == EState.Charge ? Mathf.Clamp01((HlTune.WalkerCharge - w.T) / HlTune.WalkerCharge) : 0f;   // the strip is the run still to come
            var o = new Vector3(w.X, w.Y + LaneLift, w.Z) ;
            float len = ClipToWall(raid.District, w.X, w.Y, w.Z, t.Facing.x, t.Facing.y, RamLengthAt(raid.Move.WalkerChargeSpeed) * (1f - done));
            // anchored on where the walker stood at the tell, so it shortens behind the walker as it runs: start at the walker, end where the run ends
            t.Len = len;
            LaneCorners(o, t.Facing.x, t.Facing.y, halfW, Mathf.Max(0.5f, len), laneBuf);
            for (int i = 0; i < 4; i++) t.Line.SetPosition(i, laneBuf[i]);
            var mid = (laneBuf[0] + laneBuf[2]) * 0.5f; var f = new Vector3(t.Facing.x, 0, t.Facing.y);
            t.Shade.transform.position = mid; t.Shade.transform.rotation = Quaternion.LookRotation(f.sqrMagnitude > 1e-6f ? f : Vector3.forward, Vector3.up);
            t.Shade.transform.localScale = new Vector3(halfW * 2f, 1f, Mathf.Max(0.5f, len));
        }

        // The sprint lane (GDD-D146): amber along the walker's heading, the whole run while it stands for its 0.7 s tell and what is left while it runs. One per walker.
        void AddRun(Raid raid, Enemy w)
        {
            if (Tracks(w, Mode.Run)) return;                                     // a tell delivered twice draws one lane
            var t = Take(); t.Who = w; t.How = Mode.Run; t.Life = HlTune.SprintTell + HlTune.SprintTime + 0.3f; t.Colour = PillarAmber; t.Fill = 0.28f; t.Creak = false;
            t.Shade.gameObject.SetActive(true); t.Line.enabled = true; t.Line.positionCount = 4; t.Line.widthMultiplier = 0.3f;
            PlaceRun(raid, t);
        }

        void PlaceRun(Raid raid, Tell t)
        {
            var w = t.Who;
            t.Facing = new Vector2(Mathf.Sin(w.Head), Mathf.Cos(w.Head));      // it turns to its mech through the tell and at SprintTurn through the run
            var o = new Vector3(w.X, w.Y + LaneLift, w.Z);
            float len = ClipToWall(raid.District, w.X, w.Y, w.Z, t.Facing.x, t.Facing.y, RunLengthAt(w.T));
            t.Len = len;
            LaneCorners(o, t.Facing.x, t.Facing.y, RunHalfWidth, Mathf.Max(0.5f, len), laneBuf);
            for (int i = 0; i < 4; i++) t.Line.SetPosition(i, laneBuf[i]);
            var mid = (laneBuf[0] + laneBuf[2]) * 0.5f; var f = new Vector3(t.Facing.x, 0, t.Facing.y);
            t.Shade.transform.position = mid; t.Shade.transform.rotation = Quaternion.LookRotation(f.sqrMagnitude > 1e-6f ? f : Vector3.forward, Vector3.up);
            t.Shade.transform.localScale = new Vector3(RunHalfWidth * 2f, 1f, Mathf.Max(0.5f, len));
        }

        // The stomp's reach (GDD-D146): one arc fixed at StompR, one growing out to it; both open across the front cone the stomp does not hit.
        void AddStomp(Enemy w, float tell, float radius)
        {
            if (Tracks(w, Mode.Grow)) return;
            for (int k = 0; k < 2; k++)
            {
                var t = Take(); t.Who = w; t.How = Mode.Grow; t.Life = tell + 0.1f; t.Colour = SlamRed; t.Fill = 0f; t.Creak = false; t.Radius = radius; t.Grow = k == 1;
                t.Shade.gameObject.SetActive(false);
                t.Line.enabled = true; t.Line.loop = false; t.Line.positionCount = StompArcPoints; t.Line.widthMultiplier = k == 0 ? 0.35f : 0.6f;
                PlaceStomp(t);
            }
        }

        void PlaceStomp(Tell t)
        {
            var w = t.Who; float p = Mathf.Clamp01(t.Age / Mathf.Max(0.05f, t.Life - 0.1f));
            float r = t.Grow ? t.Radius * (0.2f + 0.8f * p * (2f - p)) : t.Radius;      // eases out to the full reach as the blow lands
            StompArc(new Vector3(w.X, w.Y + LaneLift, w.Z), w.Head, r, HlTune.StompFront, stompBuf);
            t.Line.SetPositions(stompBuf);
        }

        // The bash fan: the shield's arc out to the blow's reach, redrawn each frame on the Bulwark's heading.
        void AddArc(Enemy b)
        {
            if (Tracks(b, Mode.Arc)) return;
            var t = Take(); t.Who = b; t.How = Mode.Arc; t.Life = HlRoster.BashTell + 0.2f; t.Colour = SlamRed; t.Fill = 0.45f; t.Creak = false;
            if (t.Sector == null) { t.Sector = new Mesh { name = "ground tell fan" }; t.Sector.MarkDynamic(); t.Verts = new Vector3[ArcSegments + 2]; }
            t.Shade.GetComponent<MeshFilter>().sharedMesh = t.Sector;
            t.Shade.gameObject.SetActive(true); t.Line.enabled = true; t.Line.positionCount = ArcSegments + 2; t.Line.widthMultiplier = 0.4f;
            t.Shade.transform.position = Vector3.zero; t.Shade.transform.rotation = Quaternion.identity; t.Shade.transform.localScale = Vector3.one;
            PlaceArc(t);
        }

        void PlaceArc(Tell t)
        {
            var b = t.Who; var o = new Vector3(b.X, b.Y + LaneLift, b.Z);
            var v = t.Verts;                                                     // the tell's own buffer, reused every frame (no per-frame garbage)
            ArcPoints(o, b.Head, HlRoster.BashHitR, HlRoster.ShieldHalfAngle, v);
            t.Facing = new Vector2(Mathf.Sin(b.Head), Mathf.Cos(b.Head));
            t.Line.SetPositions(v);
            var m = t.Sector;
            if (m.vertexCount != v.Length)
            {
                if (fanTris == null)
                {
                    fanTris = new int[ArcSegments * 3 * 2];
                    for (int i = 0; i < ArcSegments; i++) { fanTris[i * 6] = 0; fanTris[i * 6 + 1] = i + 1; fanTris[i * 6 + 2] = i + 2; fanTris[i * 6 + 3] = 0; fanTris[i * 6 + 4] = i + 2; fanTris[i * 6 + 5] = i + 1; }
                }
                m.Clear(); m.SetVertices(v); m.triangles = fanTris;
            }
            else m.SetVertices(v);
            m.RecalculateBounds();
        }

        // A tracked tell ends on the strike: the ram's hit or the end of its run, the bash landing (the Bulwark leaving its Tell), or the machine going.
        static bool Struck(Tell t)
        {
            var w = t.Who;
            if (w == null || !w.Alive) return true;
            if (t.Shoulder) return !Raid.ShoulderTelling(w);
            if (t.How == Mode.Run) return w.State != EState.Sprint;
            if (t.How == Mode.Grow) return w.State != EState.Stomp;
            if (t.How == Mode.Lane) return !(w.State == EState.Tell || w.State == EState.Charge) || (w.State == EState.Charge && w.HitDone);
            return w.State != EState.Tell;
        }

        void Release(Tell t) { t.Go.SetActive(false); free.Push(t); }

        // The pool owns its materials and meshes: destroy them with the component (views are rebuilt per raid).
        void OnDestroy()
        {
            foreach (var t in live) Drop(t);
            foreach (var t in free) Drop(t);
            live.Clear(); free.Clear();
        }
        static void Drop(Tell t)
        {
            if (t.Mat != null) Kill(t.Mat);
            if (t.Line != null && t.Line.sharedMaterial != null) Kill(t.Line.sharedMaterial);
            if (t.Sector != null) Kill(t.Sector);
        }
        static void Kill(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

        void Update() { Tick(Time.deltaTime, runner != null ? runner.Raid : null); }

        public void Tick(float dt, Raid raid)
        {
            bool calm = FeelSettings.Reduced;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var t = live[i]; t.Age += dt;
                if (t.Age >= t.Life || (t.Who != null && Struck(t))) { Release(t); live.RemoveAt(i); continue; }
                if (t.How == Mode.Lane && raid != null) PlaceLane(raid, t);
                else if (t.How == Mode.Run && raid != null) PlaceRun(raid, t);
                else if (t.How == Mode.Grow) PlaceStomp(t);
                else if (t.How == Mode.Arc) PlaceArc(t);
                else if (t.Shoulder && t.Grow) PlaceShoulder(t);
                float p = t.Age / t.Life;                                         // 0..1 through the tell
                float pulse = calm ? 1f : 0.65f + 0.35f * Mathf.Sin(t.Age * (8f + 14f * p));    // it flickers faster as the hit nears
                float a = Mathf.Clamp01(p * 4f) * pulse;
                var lc = t.Colour; lc.a = Mathf.Clamp01(0.55f + 0.45f * a);
                t.Line.startColor = t.Line.endColor = lc;
                if (t.Shade.gameObject.activeSelf) { var sc = t.Colour; sc.a = t.Fill * (0.35f + 0.65f * p) * pulse; if (t.Colour == Dust) sc = new Color(0.12f, 0.1f, 0.08f, t.Fill * (0.3f + 0.7f * p)); t.Mat.color = sc; }
            }
        }
    }
}
