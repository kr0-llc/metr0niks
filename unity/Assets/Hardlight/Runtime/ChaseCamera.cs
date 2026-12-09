using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The camera views (kr0, 2026-11-02: "make different camera views something I can change in settings"). Chase is today's.
    // The others derive from the chase numbers, so a look pass that retunes Distance and Height retunes them all. Saved as hl.camera.
    public enum CameraView : byte { Chase, FarChase, Shoulder, TopDown }

    public struct ViewParams { public float Distance, MinDistance, Height, Shoulder, Fov, PitchMin, PitchMax; }

    public static class CameraViews
    {
        public const string Key = "hl.camera";
        public static readonly string[] Names = { "Chase", "Far chase", "Shoulder", "Top-down" };
        public const float PitchLo = -35f, PitchHi = 55f;    // -35 (was -25): room to aim up at a deck or a rooftop (kr0, 2026-11-07)
        public const float DeckPitchLo = -35f, DeckPitchHi = 30f;

        // Under a deck (low 0 open sky, 1 under it) the pitch is held to -35..+30 degrees, so the floor at the mech's feet and the
        // deck's underside are both in reach. It used to force a level look (Min(pitch, 4)), so nobody could aim at the floor there.
        public static float DeckPitch(float pitch, float low) => Mathf.Lerp(pitch, Mathf.Clamp(pitch, DeckPitchLo, DeckPitchHi), Mathf.Clamp01(low));

        public static ViewParams For(CameraView v, float distance, float minDistance, float height, float shoulder, float fov)
        {
            var p = new ViewParams { Distance = distance, MinDistance = minDistance, Height = height, Shoulder = shoulder, Fov = fov, PitchMin = PitchLo, PitchMax = PitchHi };
            switch (v)
            {
                case CameraView.FarChase: p.Distance = distance * 1.3f; p.Height = height + 4f; p.MinDistance = minDistance * 1.3f; break;                  // +30% back, +4 m up
                case CameraView.Shoulder: p.Distance = distance * 0.6f; p.Height = height * 0.8f; p.Shoulder = shoulder + 2.4f; p.MinDistance = minDistance * 0.6f; break;   // closer, offset right
                case CameraView.TopDown: p.Distance = distance * 1.6f; p.Height = 4f; p.Shoulder = 0f; p.Fov = fov - 8f; p.MinDistance = minDistance * 1.4f; p.PitchMin = 40f; p.PitchMax = 68f; break;   // a tactical view from above
            }
            return p;
        }

        /// kr0 2026-12-06 (feedback 8192f501, "make chase the default camera"; was Shoulder from 8b22bd88): the default view is Chase, as
        /// the GDD says. hl.camera.v 3 moves every saved choice to Chase once; after that the player's own pick (Settings or T) sticks.
        public const int Default = (int)CameraView.Chase;
        public const string VersionKey = "hl.camera.v"; const int Version = 3;
        public static int Load()
        {
            if (PlayerPrefs.GetInt(VersionKey, 0) < Version) { PlayerPrefs.SetInt(VersionKey, Version); PlayerPrefs.SetInt(Key, Default); }
            return Mathf.Clamp(PlayerPrefs.GetInt(Key, Default), 0, Names.Length - 1);
        }
        public static void Save(int i) { PlayerPrefs.SetInt(VersionKey, Version); PlayerPrefs.SetInt(Key, Mathf.Clamp(i, 0, Names.Length - 1)); }
        /// T in a raid steps to the next view (kr0 2026-12-01, 8b22bd88).
        public static int Next(int i) => (Mathf.Clamp(i, 0, Names.Length - 1) + 1) % Names.Length;
    }

    // The Netsight toggle's blend (kr0, 2026-11-07: "it should open and close fast"; 2026-11-11: "faster and more like an overlay. there's
    // some jerkiness"). 0.06 s to open, 0.04 s to close (was 0.12 / 0.08), on unscaled time so hit-stop and slow-mo never stretch it. The
    // camera no longer flies the 230 m between the chase and the overview: it cuts, and the overview settles in from OverviewSettle of its
    // distance while the paper frame comes up. Pure, so a test can step it.
    public static class NetsightBlend
    {
        public const float OpenTime = 0.06f, CloseTime = 0.04f;
        public const float OverviewSettle = 0.92f;   // the overview starts this fraction of its distance away and settles out to 1 as the blend runs
        public static float Step(float cur, bool open, float unscaledDt)
            => open ? Mathf.MoveTowards(cur, 1f, unscaledDt / OpenTime) : Mathf.MoveTowards(cur, 0f, unscaledDt / CloseTime);

        // Where the map cursor starts when the map opens: on the local pilot's mech, at its feet (kr0: "the cursor starting on top of mech").
        // Over the mech's x and z, at the map's own height probe (the top surface the overview shows, a deck over a street).
        public static Vector3 CursorStart(Raid raid, int localIdx)
        {
            var m = raid.Mechs[Mathf.Clamp(localIdx, 0, raid.Mechs.Count - 1)];
            return new Vector3(m.X, CursorFloor(raid, m.X, m.Z), m.Z);
        }

        // The one height probe for the map cursor (the start and every mouse move use it, so a cast before and after a nudge agree).
        public const float CursorProbe = 40f;
        public static float CursorFloor(Raid raid, float x, float z) => raid.FloorAt(x, z, 1f, CursorProbe);

        /// The overview's fixed pitch and yaw: the map is always north-up (kr0 web report 6b2b2e6c), whatever the mech or the chase yaw does.
        public const float OverviewPitch = 58f, OverviewYaw = 0f;
        public static Quaternion OverviewRotation => Quaternion.Euler(OverviewPitch, OverviewYaw, 0f);
        /// The overview lens position at `settle` (1 once the open blend ends): over the mech's feet plus the pan, back along the view axis.
        public static Vector3 OverviewPosition(Vector3 mechFeet, Vector2 pan, float zoom, float settle)
            => mechFeet + new Vector3(pan.x, 6, pan.y) - OverviewRotation * Vector3.forward * (ChaseCamera.NetBase * zoom * settle);

        /// QA U8 (2026-12-06): the zoom the map opens at: 1 (230 m) unless the Uplink is on the map and outside that frame, then out far enough
        /// to hold the mech and the Uplink with a margin (to NetZoomMax); in First Light's hunt, out far enough to hold every camera still standing.
        /// Pure: the ground half extents at zoom 1 from the lens (NetFov, OverviewPitch).
        public static float OpenZoom(Raid raid, int localIdx, float aspect)
        {
            if (raid == null || raid.Mechs.Count == 0 || raid.Spec == null) return 1f;
            var m = raid.Mechs[Mathf.Clamp(localIdx, 0, raid.Mechs.Count - 1)];
            float t = Mathf.Tan(ChaseCamera.NetFov * 0.5f * Mathf.Deg2Rad);
            float halfZ = ChaseCamera.NetBase * t / Mathf.Sin(OverviewPitch * Mathf.Deg2Rad), halfX = ChaseCamera.NetBase * t * Mathf.Max(1f, aspect);
            const float margin = 1.3f;
            float Need(float x, float z) => Mathf.Max(Mathf.Abs(z - m.Z) * margin / halfZ, Mathf.Abs(x - m.X) * margin / halfX);
            float need = 1f;
            if (raid.FlOn && raid.FlPhase == FlPhase.Hunt && raid.LibCameras != null)
            {   // First Light QA 2026-12-09 (finding 3): the hunt's map opens holding every camera still standing, not with them off its edge
                var cs = raid.LibCameras;
                for (int i = 0; i < cs.Count; i++) if (!cs[i].Broken) need = Mathf.Max(need, Need(cs[i].X, cs[i].Z));
            }
            else if (raid.Spec.Kind == RaidKind.Uplink && !raid.FlFirstLook) need = Need(raid.ExtractX, raid.ExtractZ);
            return Mathf.Clamp(need, 1f, ChaseCamera.NetZoomMax);
        }

        /// The map point under a screen pixel (origin bottom-left, as Input and Screen): the ray of the settled overview lens against the
        /// plane y = planeY. Pure maths on the lens numbers, so the selector is the raw pointer mapped to the ground with no smoothing and
        /// no tie to the mech (kr0 web report a305dfe9). False when the ray does not reach the plane.
        public static bool ScreenToGround(Vector3 camPos, Quaternion camRot, float vfovDeg, Vector2 px, Vector2 screen, float planeY, out Vector3 point)
        {
            point = default;
            if (screen.x < 1f || screen.y < 1f) return false;
            float t = Mathf.Tan(vfovDeg * 0.5f * Mathf.Deg2Rad), aspect = screen.x / screen.y;
            float nx = (px.x / screen.x) * 2f - 1f, ny = (px.y / screen.y) * 2f - 1f;
            var dir = camRot * new Vector3(nx * t * aspect, ny * t, 1f);
            if (dir.y > -1e-4f) return false;
            float k = (planeY - camPos.y) / dir.y;
            if (k <= 0f) return false;
            point = camPos + dir * k; return true;
        }

        /// The cursor's map point for a screen pixel: the plane at the mech's feet first, then two passes onto the top surface the map shows there.
        public static Vector3 CursorFromScreen(Raid raid, Vector3 mechFeet, Vector2 pan, float zoom, Vector2 px, Vector2 screen)
        {
            var pos = OverviewPosition(mechFeet, pan, zoom, 1f); var rot = OverviewRotation;
            float y = mechFeet.y; Vector3 p = default;
            for (int i = 0; i < 3; i++)
            {
                if (!ScreenToGround(pos, rot, ChaseCamera.NetFov, px, screen, y, out p)) return new Vector3(mechFeet.x + pan.x, mechFeet.y, mechFeet.z + pan.y);
                if (raid == null) break;
                y = CursorFloor(raid, p.x, p.z);
            }
            if (raid != null) p.y = y;
            return p;
        }
    }

    // Third-person chase camera over the right shoulder of the 6.5 m mech. The mouse orbits it; WASD moves the legs
    // relative to its heading. If the district blocks the view it pulls in, never closer than MinDistance, and it
    // widens the lens under the transit deck. (Fading blockers instead of pulling in needs a dither in the ink
    // shader: the juicer's Shaders folder; see BOARD.md.)
    /// A large enemy's body as the chase lens sees it: a vertical cylinder from Base up H metres, radius R (ship check QA-2).
    public struct CamBlocker { public Vector3 Base; public float R, H; }

    public sealed class ChaseCamera : MonoBehaviour
    {
        // Large enemies the lens keeps out of (the Juggernaut, Elites, Bulwarks): the runner fills these each frame (FillBlockers) from the sim.
        // The lens pulls in in front of them, as it does for a wall, and never sits inside one (ship check QA-2: the camera inside the boss).
        public readonly System.Collections.Generic.List<CamBlocker> Blockers = new System.Collections.Generic.List<CamBlocker>(8);
        // The boss's limbs as world boxes (BossView.Parts): a melee boss's arm can swing over the mech, round the pivot's cylinder, into the lens.
        public readonly System.Collections.Generic.List<Bounds> Boxes = new System.Collections.Generic.List<Bounds>(16);
        static System.Collections.Generic.List<CamBlocker> ActiveNearBodies;   // the last enabled chase camera's NearBodies (the runner's FillBlockers fills it)
        void OnEnable() { ActiveNearBodies = NearBodies; }
        void OnDisable() { if (ActiveNearBodies == NearBodies) ActiveNearBodies = null; }
        public const float BigR = 2.7f;          // an enemy at least this wide blocks the lens (a plain walker, 2.6, does not: it is short and many)
        public const float BossMeshK = 1.35f;    // the Juggernaut's arms and shoulder plates stand out past its sim radius
        public const float LensMin = 0.6f;       // the closest the lens comes to the pivot (3 m over the mech's head) when a wall or a boss is right behind
        public const float LensPad = 0.6f;       // the gap the lens keeps in front of what it pulled in for

        /// Every live mech as a body the near plane keeps clear of (`look lensnear`; review 2026-11-30: a co-op partner 5 to 8 m from the lens was
        /// sliced). Filled with the blockers each frame; the near plane also keeps clear of Blockers and Boxes (the boss's hull and limbs).
        public readonly System.Collections.Generic.List<CamBlocker> NearBodies = new System.Collections.Generic.List<CamBlocker>(4);

        public static void FillNearBodies(Raid r, System.Collections.Generic.List<CamBlocker> into)
        {
            into.Clear();
            if (r == null) return;
            foreach (var m in r.Mechs) if (!m.Dead) into.Add(new CamBlocker { Base = new Vector3(m.X, m.Y, m.Z), R = HlTune.MechRadius * 1.6f, H = HlTune.MechHeight * 1.1f });   // arms and guns stand out past the sim radius
        }

        public static void FillBlockers(Raid r, System.Collections.Generic.List<CamBlocker> into)
        {
            into.Clear();
            if (r == null) return;
            if (ActiveNearBodies != null) FillNearBodies(r, ActiveNearBodies);
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.R < BigR) continue;
                float k = e.Kind == EnemyKind.Boss ? BossMeshK : 1.1f;
                into.Add(new CamBlocker { Base = new Vector3(e.X, e.Y, e.Z), R = e.R * k, H = e.H });
            }
        }

        /// The boss view's measured body (its arms in a slam reach well past the sim radius): widens the boss's blocker to it.
        public static void WidenBoss(System.Collections.Generic.List<CamBlocker> list, Vector3 feet, float reach, float top)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var b = list[i];
                float dx = b.Base.x - feet.x, dz = b.Base.z - feet.z;
                if (dx * dx + dz * dz > 9f) continue;
                b.R = Mathf.Max(b.R, reach); b.H = Mathf.Max(b.H, top); list[i] = b; return;
            }
        }

        /// The first hit of a ray (unit dir) with a blocker's cylinder within len: 0 when the origin is already inside it.
        public static bool RayBlocker(Vector3 o, Vector3 dir, float len, in CamBlocker b, out float t)
        {
            t = float.MaxValue;
            float y0 = b.Base.y, y1 = b.Base.y + b.H, ox = o.x - b.Base.x, oz = o.z - b.Base.z, rr = b.R * b.R;
            bool inXZ = ox * ox + oz * oz <= rr;
            if (inXZ && o.y >= y0 && o.y <= y1) { t = 0f; return true; }
            float a = dir.x * dir.x + dir.z * dir.z;
            if (!inXZ && a > 1e-6f)
            {
                float bq = 2f * (ox * dir.x + oz * dir.z), c = ox * ox + oz * oz - rr, disc = bq * bq - 4f * a * c;
                if (disc >= 0f)
                {
                    float t0 = (-bq - Mathf.Sqrt(disc)) / (2f * a), y = o.y + dir.y * t0;
                    if (t0 >= 0f && t0 <= len && y >= y0 && y <= y1) t = t0;
                }
            }
            // the caps: a lens coming down onto the boss's head, or up under it
            float cap = dir.y < -1e-6f && o.y > y1 ? (y1 - o.y) / dir.y : dir.y > 1e-6f && o.y < y0 ? (y0 - o.y) / dir.y : -1f;
            if (cap >= 0f && cap <= len && cap < t)
            {
                float cx = ox + dir.x * cap, cz = oz + dir.z * cap;
                if (cx * cx + cz * cz <= rr) t = cap;
            }
            return t <= len;
        }

        static bool InBlocker(Vector3 p, in CamBlocker b)
        {
            float dx = p.x - b.Base.x, dz = p.z - b.Base.z;
            return dx * dx + dz * dz <= b.R * b.R && p.y >= b.Base.y && p.y <= b.Base.y + b.H;
        }

        // Round 2 (review items 4 and 5): enemies move, so their limits are eased, not snapped: in at EnemyIn m/s, out at EnemyOut. A box or
        // blocker the lens is held in front of grows by HoldGrow until it lets go (hysteresis: an arm edge near the ray does not flicker). A body
        // round the pivot (the boss in melee) pushes the lens out behind it along the back vector, up to MaxPushK of the view's distance and
        // never into a wall; the parts round the lens then skip drawing (EnemyView).
        public const float EnemyIn = 40f, EnemyOut = 12f, HoldGrow = 0.5f, MaxPushK = 1.6f;
        float enemyNow = -1f, pushNow; bool enemyHeld;
        public float ShownDistance { get; private set; }
        public void ResetLensState() { enemyNow = -1f; pushNow = 0f; enemyHeld = false; liftNow = 0f; liftActive = false; Blockers.Clear(); Boxes.Clear(); }

        static bool InSolid(Vector3 p, District d) => d != null && d.Solid(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Mathf.FloorToInt(p.z));

        static float ExitCylinder(Vector3 o, Vector3 dir, in CamBlocker b)
        {
            float ox = o.x - b.Base.x, oz = o.z - b.Base.z, a = dir.x * dir.x + dir.z * dir.z, t = float.MaxValue;
            if (a > 1e-6f)
            {
                float bq = 2f * (ox * dir.x + oz * dir.z), c = ox * ox + oz * oz - b.R * b.R, disc = bq * bq - 4f * a * c;
                if (disc >= 0f) t = (-bq + Mathf.Sqrt(disc)) / (2f * a);
            }
            if (dir.y > 1e-6f) t = Mathf.Min(t, (b.Base.y + b.H - o.y) / dir.y);
            else if (dir.y < -1e-6f) t = Mathf.Min(t, (b.Base.y - o.y) / dir.y);
            return Mathf.Max(0f, t);
        }

        static float ExitBox(Vector3 o, Vector3 dir, in Bounds g)
        {
            float t = float.MaxValue;
            for (int k = 0; k < 3; k++)
            {
                if (Mathf.Abs(dir[k]) < 1e-6f) continue;
                float edge = dir[k] > 0f ? g.max[k] : g.min[k];
                t = Mathf.Min(t, (edge - o[k]) / dir[k]);
            }
            return Mathf.Max(0f, t);
        }

        float EnemyLimits(Vector3 dir, float len, float pushCap, float wallDist, float dt)
        {
            float lim = float.MaxValue, push = 0f; bool held = false;
            float grow = enemyHeld ? HoldGrow : 0f;
            foreach (var b0 in Blockers)
            {
                var b = b0; b.R += grow;
                if (InBlocker(Pivot, b)) { push = Mathf.Max(push, ExitCylinder(Pivot, dir, b) + LensPad); continue; }
                if (RayBlocker(Pivot, dir, len, b, out float bt)) { lim = Mathf.Min(lim, Mathf.Max(LensMin, bt - LensPad)); held = true; }
            }
            foreach (var x in Boxes)
            {
                var g = x; g.Expand(2f * (LensPad + grow));
                if (g.Contains(Pivot)) { push = Mathf.Max(push, ExitBox(Pivot, dir, g) + LensPad); continue; }
                if (g.IntersectRay(new Ray(Pivot, dir), out float xt) && xt < len) { lim = Mathf.Max(LensMin, Mathf.Min(lim, xt - LensPad)); held = true; }
            }
            enemyHeld = held;
            float want = Mathf.Min(wallDist, lim);
            if (enemyNow < 0f) enemyNow = want;
            enemyNow = want < enemyNow ? Mathf.MoveTowards(enemyNow, want, EnemyIn * dt) : Mathf.MoveTowards(enemyNow, want, EnemyOut * dt);
            enemyNow = Mathf.Min(enemyNow, wallDist);                       // a wall still wins at once
            float pushWant = push > enemyNow ? Mathf.Min(push, pushCap) : 0f;
            pushNow = pushWant > pushNow ? Mathf.MoveTowards(pushNow, pushWant, EnemyIn * dt) : Mathf.MoveTowards(pushNow, pushWant, EnemyOut * dt);
            float shown = Mathf.Max(enemyNow, Mathf.Min(pushNow, pushCap));
            ShownDistance = shown;
            return shown;
        }

        /// The lens may not sit here: inside a district cell or inside a blocker.
        public bool LensBlocked(Vector3 p, District d)
        {
            if (d != null && d.Solid(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Mathf.FloorToInt(p.z))) return true;
            foreach (var b in Blockers) if (InBlocker(p, b) && !InBlocker(Pivot, b)) return true;
            foreach (var x in Boxes) { var g = x; g.Expand(0.6f); if (g.Contains(p) && !g.Contains(Pivot)) return true; }   // a body round the pivot itself cannot be escaped by pulling in
            return false;
        }

        // ---- P3 look (Undercity polish round, DP-16): the lens lifts over a big body instead of pulling in onto the mech (`look bosslift`), and the
        // near plane moves out so nothing fills the frame from right at the lens (`look lensnear`). View only: the aim casts from the camera as before.

        /// The lift: extra pitch in LiftStep steps, up to LiftMaxPitch (degrees down). It starts when a blocker or a boss part pulls the lens in
        /// by more than LiftPull metres to under LiftKeep metres from the pivot, or the lens would sit inside one; the lens glides there at EnemyIn.
        public const float LiftStep = 5f, LiftMaxPitch = 82f, LiftPull = 1f, LiftKeep = 5f;
        float liftNow; bool liftActive; Vector3 liftPos;
        public float Lift => liftNow;
        /// True while the lens is lifted (or gliding back): the camera's own centre ray then points down at the mech, so the aim uses AimPos/AimRot.
        public bool Lifted => liftActive;
        /// The chase lens before the lift (Follow writes it every frame): where the mouse's yaw and pitch point, whatever the view shows.
        public Vector3 AimPos { get; private set; }
        public Quaternion AimRot { get; private set; } = Quaternion.identity;

        /// True when the segment from the pivot along dir for len metres crosses a blocker or a boss part (a body round the pivot itself counts
        /// only if the lens end is still inside it).
        public static bool SegmentBlocked(Vector3 pivot, Vector3 dir, float len, System.Collections.Generic.List<CamBlocker> blockers, System.Collections.Generic.List<Bounds> boxes)
        {
            var end = pivot + dir * len;
            if (blockers != null)
                foreach (var b in blockers)
                {
                    if (InBlocker(pivot, b)) { if (InBlocker(end, b)) return true; continue; }
                    if (RayBlocker(pivot, dir, len, b, out _)) return true;
                }
            if (boxes != null)
                foreach (var x in boxes)
                {
                    var g = x; g.Expand(2f * LensPad);
                    if (g.Contains(pivot)) { if (g.Contains(end)) return true; continue; }
                    if (g.IntersectRay(new Ray(pivot, dir), out float t) && t < len) return true;
                }
            return false;
        }

        /// The view's offset direction at a pitch (unit), as Follow builds it: the shoulder to the right, the distance behind.
        public static Vector3 ViewDir(float pitch, float yaw, float shoulder, float back)
        {
            var v = Quaternion.Euler(pitch, yaw, 0f) * new Vector3(shoulder, 0f, -back);
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.back;
        }

        /// The smallest extra pitch (a LiftStep multiple) at which the view's full segment clears every blocker and part: 0 when nothing is in the
        /// way, LiftMaxPitch - pitch when even that is blocked (the lens then looks straight down over the body).
        public static float LiftOver(Vector3 pivot, float pitch, float yaw, float shoulder, float back, System.Collections.Generic.List<CamBlocker> blockers, System.Collections.Generic.List<Bounds> boxes, District d = null)
        {
            float len = Mathf.Sqrt(shoulder * shoulder + back * back), top = Mathf.Max(0f, LiftMaxPitch - pitch);
            for (float extra = 0f; extra < top; extra += LiftStep)
            {
                var dir = ViewDir(pitch + extra, yaw, shoulder, back); float l = len;
                if (d != null && d.Ray(pivot.x, pivot.y, pivot.z, dir.x, dir.y, dir.z, len, out _, out _, out _, out float hit)) l = Mathf.Max(LensMin, hit - 1.2f);   // where a wall stops the lens on that line
                if (!SegmentBlocked(pivot, dir, l, blockers, boxes)) return extra;
            }
            return top;
        }

        /// The near plane: out to NearMax metres, never within NearMechClear of the pivot (the mech stays whole), never past NearWorldK of the
        /// nearest world surface in the frame (worldDepth, view depth), never under NearBase. Pure.
        public const float NearBase = 0.5f, NearMax = 8f, NearMechClear = 6f, NearWorldK = 0.85f, NearOut = 6f;
        public static float NearPlane(float toPivot, float worldDepth) => NearPlane(toPivot, worldDepth, float.MaxValue);
        /// bodyDist: the distance from the lens to the nearest body that is not a world cell (another mech, the boss's hull or a limb): the near
        /// plane stays NearWorldK of it (review 2026-11-30 must-fix 1).
        public static float NearPlane(float toPivot, float worldDepth, float bodyDist)
            => Mathf.Clamp(Mathf.Min(NearMax, Mathf.Min(toPivot - NearMechClear, Mathf.Min(worldDepth, bodyDist) * NearWorldK)), NearBase, NearMax);

        /// The distance from p to a body's cylinder (0 inside).
        public static float BodyDistance(Vector3 p, in CamBlocker b)
        {
            float dx = p.x - b.Base.x, dz = p.z - b.Base.z, hz = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dz * dz) - b.R);
            float vy = Mathf.Max(0f, Mathf.Max(b.Base.y - p.y, p.y - (b.Base.y + b.H)));
            return Mathf.Sqrt(hz * hz + vy * vy);
        }

        /// The nearest body to the lens: blockers (big enemies), boss parts and the near bodies (every mech).
        public static float NearestBody(Vector3 p, System.Collections.Generic.List<CamBlocker> blockers, System.Collections.Generic.List<Bounds> boxes, System.Collections.Generic.List<CamBlocker> bodies)
        {
            float best = float.MaxValue;
            if (blockers != null) foreach (var b in blockers) best = Mathf.Min(best, BodyDistance(p, b));
            if (bodies != null) foreach (var b in bodies) best = Mathf.Min(best, BodyDistance(p, b));
            if (boxes != null) foreach (var x in boxes) best = Mathf.Min(best, Mathf.Sqrt(x.SqrDistance(p)));
            return best;
        }

        /// The view depth of the nearest world surface (a district cell, or the floor plane at floorY) along the frame's centre and four corner
        /// rays, out to reach metres; reach when none is nearer.
        public static float WorldDepth(Vector3 pos, Quaternion rot, float vfov, float aspect, District d, float floorY, float reach)
        {
            float best = reach, ty = Mathf.Tan(vfov * 0.5f * Mathf.Deg2Rad), tx = ty * aspect;
            var fwd = rot * Vector3.forward;
            for (int k = 0; k < 5; k++)
            {
                float sx = k == 0 ? 0f : (k == 1 || k == 3 ? -tx : tx), sy = k == 0 ? 0f : (k < 3 ? -ty : ty);
                var r = (rot * new Vector3(sx, sy, 1f)).normalized; float cos = Vector3.Dot(r, fwd);
                if (d != null && d.Ray(pos.x, pos.y, pos.z, r.x, r.y, r.z, reach / Mathf.Max(cos, 0.1f), out _, out _, out _, out float hit)) best = Mathf.Min(best, hit * cos);
                if (r.y < -1e-4f && pos.y > floorY) best = Mathf.Min(best, (floorY - pos.y) / r.y * cos);
            }
            return Mathf.Max(0f, best);
        }

        /// The lens point is inside a blocker or a boss part that does not wrap the pivot (a body round the mech keeps the push-out rule).
        public bool LensInBody(Vector3 p)
        {
            foreach (var b in Blockers) if (InBlocker(p, b) && !InBlocker(Pivot, b)) return true;
            foreach (var x in Boxes) { var g = x; g.Expand(0.6f); if (g.Contains(p) && !g.Contains(Pivot)) return true; }
            return false;
        }

        float nearNow = -1f, nearRest = -1f; int followFrame = -1;
        public float NearNow => nearNow;

        void ApplyNear(float want, float dt)
        {
            if (Cam == null) return;
            if (nearRest < 0f) nearRest = Cam.nearClipPlane;
            float baseNear = Mathf.Min(nearRest, NearBase);
            want = Mathf.Max(want, baseNear);
            nearNow = nearNow < 0f || want < nearNow ? want : Mathf.MoveTowards(nearNow, want, NearOut * dt);   // in at once (never clip the world), out eased
            Cam.nearClipPlane = nearNow;
        }

        // The title, the garage and the report stand the chase down (no Follow): the lens gets its own near plane back.
        void LateUpdate()
        {
            if (followFrame == Time.frameCount || nearRest < 0f || Cam == null) return;
            Cam.nearClipPlane = nearRest; nearNow = -1f; liftNow = 0f; liftActive = false;
        }

        /// <summary>The live gameplay lens, one source for the runtime and the frame tests (Foundry heroes K25): HlRunner.InkGrade ("look 3")
        /// sets these on every raid camera, overriding the field defaults below and HlLook.Init's; HlRunner.Restart rests the pitch at
        /// RestPitch (degrees down), and HlFeel starts each new raid at HlLook.StartPitch (5) until the mouse takes it.</summary>
        public const float PlayDistance = 19f, PlayMinDistance = 13f, PlayHeight = 7.5f, PlayShoulder = 7f, PlayFov = 60f, PlayFovUnderDeck = 68f, RestPitch = 12f;

        public const float DefaultSensitivity = 0.11f;
        public const float MaxLookPx = 400f, MaxLookDeg = 65f;
        public Camera Cam;
        public float Yaw = 90f, Pitch = RestPitch;
        public float Distance = 21f, MinDistance = 10f, Height = 9.5f, Shoulder = 4.2f;
        public float Fov = 58f, FovUnderDeck = 70f, Sensitivity = DefaultSensitivity;
        public float WallGap = 2.5f;   // juicer hook: how far the lens keeps off a side wall (blockers stipple out, so it can be small)
        public float HardMin = 4f;     // the closest the lens may pull in to the pivot when a wall is right behind the mech
        /// The occlusion fade (`look fade`, Undercity pass C; deep playtest 2026-11-23: against a wall the lens pulled in onto the mech and
        /// hid it, only the reticle showed): with the fade on, a wall behind the mech pulls the lens in no closer than FadeKeep metres; the
        /// lens may stand inside or behind the wall, and the see-through cone (HlInk.hlsl) cuts the wall between it and the mech.
        public const float FadeKeep = 13f;
        static bool FadeOn => Hardlight.Runtime.Dressing.LookProfile.Fade;
        public bool InvertY;
        public CameraView View;                    // set from Settings; the maths below read the view's numbers, never the aim (HlInput.Aim casts from this camera)
        // Netsight pan and zoom (view only; the sim never sees them, and the cursor ray still gives the map point): WASD pans the map camera in
        // metres from the mech, the wheel zooms the overview out (up to NetZoomMax x its 230 m) or in. Reset when the map opens.
        public Vector2 NetPan; public float NetZoom = 1f;
        public const float NetZoomMin = 0.5f, NetZoomMax = 2.4f, NetPanMax = 240f, NetBase = 230f;   // the district is 384 x 336 m now (kr0, 2026-11-03), so the overview stands higher and pans further
        public void NetsightView_Reset() { NetPan = Vector2.zero; }
        public float Netsight;                     // M3: 0 chase, above 0 the high 58-degree overview, settled at 1 (NetsightBlend.Step, on unscaled time)
        public const float NetFov = 34f;           // the overview's lens
        public float ChaseFov => fov;              // the chase's own lens state (tests: the overview never writes it)
        float netWas;
        /// The overview shows from the first frame of the open to the close: the map's look (hologram, sky, fog) swaps on those same
        /// frames, so the camera cuts with it both ways and never shows the street look from 230 m up or the hologram from the chase.
        public static bool OverviewShown(float blend, bool closing) => blend > 0f && !closing;
        public Vector3 Pivot { get; private set; }
        float dist, fov, low, shoulderNow = -1;

        /// Drops non-finite or single-frame cursor-warp spikes and bounds the largest turn per frame.
        public static Vector2 FilterDelta(Vector2 delta, float sensitivity)
        {
            if (float.IsNaN(delta.x) || float.IsNaN(delta.y) || float.IsInfinity(delta.x) || float.IsInfinity(delta.y)) return Vector2.zero;
            if (Mathf.Abs(delta.x) > MaxLookPx || Mathf.Abs(delta.y) > MaxLookPx) return Vector2.zero;
            if (sensitivity > 1e-4f)
            {
                float cap = MaxLookDeg / sensitivity;
                delta.x = Mathf.Clamp(delta.x, -cap, cap);
                delta.y = Mathf.Clamp(delta.y, -cap, cap);
            }
            return delta;
        }

        public void Look(Vector2 delta)
        {
            delta = FilterDelta(delta, Sensitivity);
            Yaw += delta.x * Sensitivity;
            var vp = Params();
            Pitch = Mathf.Clamp(Pitch - delta.y * Sensitivity * (InvertY ? -1f : 1f), vp.PitchMin, vp.PitchMax);
        }

        public ViewParams Params() => CameraViews.For(View, Distance, MinDistance, Height, Shoulder, Fov);

        // A dev teleport (or any jump) lands the pivot inside a body while the eased limits still hold the old place's values, so the lens sat
        // in a Bulwark for a second (Foundry op 2 verify, convoy-9b). A jump past JumpSnap metres in one frame drops the eased state.
        public const float JumpSnap = 15f;
        Vector3 lastFeet; bool haveFeet;
        public static bool IsJump(Vector3 prev, Vector3 cur) => (cur - prev).sqrMagnitude > JumpSnap * JumpSnap;
        public void SnapLens() { enemyNow = -1f; pushNow = 0f; enemyHeld = false; dist = 0f; shoulderNow = -1; liftActive = false; liftNow = 0f; }

        public Vector2 MechFeetXZ;   // the followed mech's feet, for clamping the map pan

        // The Convoy's gate lens (deep playtest 2026-11-23: at gates the lens sat inside a Captain's legs or at ground level): ConvoyView eases GateK
        // 0..1 while a stop is worked near the local pilot. The view stands GatePullK farther back, and the lens never sits lower than GateLensUp over
        // the mech's feet (off the street, out of a Captain's legs). 0: the plain chase. Views only.
        public float GateK;
        public const float GateLensUp = 7f, GatePullK = 0.22f;   // 7 m: near the pivot (7.5), so a lens looking up still keeps the mech in frame

        /// The view's distance at a gate: GatePullK farther back at GateK 1.
        public static float GateDistance(float distance, float k) => distance * (1f + GatePullK * Mathf.Clamp01(k));

        /// The lens height at a gate: at least GateLensUp * k over the feet (unchanged when already higher).
        public static float GateLensY(float lensY, float feetY, float k) => Mathf.Max(lensY, feetY + GateLensUp * Mathf.Clamp01(k));
        public void Follow(Vector3 mechFeet, District d, float dt)
        {
            MechFeetXZ = new Vector2(mechFeet.x, mechFeet.z);
            if (haveFeet && IsJump(lastFeet, mechFeet)) SnapLens();
            lastFeet = mechFeet; haveFeet = true;
            var vp = Params();
            if (GateK > 0f) { vp.Distance = GateDistance(vp.Distance, GateK); vp.MinDistance = GateDistance(vp.MinDistance, GateK); }
            Pitch = Mathf.Clamp(Pitch, vp.PitchMin, vp.PitchMax);
            // under the deck (a ceiling within 12 m over the mech's head) the camera drops to shoulder height and stays
            // level, so it looks along the avenue instead of into the deck's underside
            bool under = d != null && d.Ray(mechFeet.x, mechFeet.y + 10.5f, mechFeet.z, 0, 1, 0, 12f, out _, out _, out _, out _);
            low = Mathf.MoveTowards(low, under ? 1f : 0f, 2.5f * dt);
            Pivot = mechFeet + Vector3.up * Mathf.Lerp(vp.Height, Mathf.Min(vp.Height, 7.5f), low);
            Pitch = CameraViews.DeckPitch(Pitch, low);   // written back, so walking under a deck while looking down 55 leaves no mouse dead zone (review 2026-11-07)
            var rot = Quaternion.Euler(Pitch, Yaw, 0);   // under a deck the pitch is held to -35..+30 (floor and underside in reach)
            // the shoulder offset shrinks against a wall at the mech's side
            var right = rot * Vector3.right;
            float shoulder = vp.Shoulder;
            if (d != null && d.Ray(Pivot.x, Pivot.y, Pivot.z, right.x, right.y, right.z, vp.Shoulder + WallGap, out _, out _, out _, out float side))
                shoulder = Mathf.Max(0f, side - WallGap);
            shoulderNow = shoulderNow <= -1 ? shoulder : Mathf.MoveTowards(shoulderNow, shoulder, 12f * dt);
            var want = Pivot + rot * new Vector3(shoulderNow, 0, -Mathf.Lerp(vp.Distance, Mathf.Min(vp.Distance, 17f), low));
            var dir = want - Pivot; float len = dir.magnitude; dir /= len;
            float target = len, hard = len;
            // a fat ray: the centre and four rays 1.4 m around it, so the lens never sits in a wall face. The floor is HardMin (not the
            // view's MinDistance: a 15 m floor put the lens inside walls, QA 2026-11-03); blockers the lens clears still stipple out.
            var up = rot * Vector3.up;
            // The side rays keep the HardMin floor (a corner beside the lens), but the centre ray does not: a wall within HardMin behind the
            // pivot put the lens inside the wall (ship check QA-2), so the centre ray pulls the lens to LensMin if it has to.
            for (int k = 0; k < 5 && d != null; k++)
            {
                var o = Pivot + (k == 1 ? right : k == 2 ? -right : k == 3 ? up : k == 4 ? -up : Vector3.zero) * 1.4f;
                if (d.Ray(o.x, o.y, o.z, dir.x, dir.y, dir.z, len, out _, out _, out _, out float hit))
                {
                    float floor = k == 0 ? LensMin : HardMin;
                    if (FadeOn) floor = Mathf.Max(floor, Mathf.Min(len, FadeKeep));
                    target = Mathf.Min(target, Mathf.Max(floor, hit - 1.2f));
                    hard = Mathf.Min(hard, Mathf.Max(floor, hit - 0.5f));
                }
            }
            // out: eased; in: eased too, but never past the hard limit (so it cannot pop through a wall, and cannot sit inside one)
            dist = dist <= 0 ? target : target < dist ? Mathf.MoveTowards(dist, target, 70f * dt) : Mathf.MoveTowards(dist, target, 25f * dt);
            dist = Mathf.Min(dist, hard);
            // the last word on walls: a lens point inside a cell (a grazing ray slipped past a corner) steps in until it is clear. Walls do not
            // move, so this only fires when the view turns into a corner.
            if (!FadeOn) for (int i = 0; i < 40 && dist > LensMin && InSolid(Pivot + dir * dist, d); i++) dist = Mathf.Max(LensMin, dist - 0.5f);
            // the push-out may go past the view's distance: cast the district ray that far too, so the lens never lands behind a thin wall
            float pushCap = hard < len - 0.01f ? hard : len * MaxPushK;
            if (pushCap > len && d != null && d.Ray(Pivot.x, Pivot.y, Pivot.z, dir.x, dir.y, dir.z, pushCap, out _, out _, out _, out float far)) pushCap = Mathf.Max(dist, Mathf.Min(pushCap, far - 0.5f));
            float shown = EnemyLimits(dir, len, pushCap, dist, dt);
            for (int i = 0; i < 40 && shown > dist && InSolid(Pivot + dir * shown, d); i++) shown = Mathf.Max(dist, shown - 0.5f);   // a push-out past the view's distance stops at a wall
            fov = fov <= 0 ? vp.Fov : Mathf.MoveTowards(fov, under ? Mathf.Max(FovUnderDeck, vp.Fov) : vp.Fov, 20f * dt);
            var pos = Pivot + dir * shown;
            if (GateK > 0f)
            {
                var lifted = new Vector3(pos.x, GateLensY(pos.y, mechFeet.y, GateK), pos.z);
                if (!InSolid(lifted, d)) pos = lifted;   // never into a roof (the furnace bay's fades: ConvoyLevelDressing's roof cut)
            }
            // DP-16 (`look bosslift`): a big body pulled the lens right onto the mech (closer than LiftKeep: the mech hides and the body fills the frame,
            // deep playtest frame 84): lift the view over the body instead, the mech kept in frame. The lens glides to the lifted place and back at
            // EnemyIn m/s (never a pop); a pull-in that leaves LiftKeep metres or more is the old pull-in, unchanged.
            float backLen = Mathf.Lerp(vp.Distance, Mathf.Min(vp.Distance, 17f), low);
            AimPos = pos; AimRot = rot;   // the unlifted lens: the aim ray (HlInput.AimRay) never rides the lift (kr0 2026-11-30: the crosshair stuck on the mech)
            float liftWant = 0f;
            if (Hardlight.Runtime.Dressing.LookProfile.BossLift && !OverviewShown(Netsight, Netsight < netWas) && (Blockers.Count > 0 || Boxes.Count > 0) && ((shown < dist - LiftPull && shown < LiftKeep) || LensInBody(pos)))
                liftWant = LiftOver(Pivot, Pitch, Yaw, shoulderNow, backLen, Blockers, Boxes, FadeOn ? null : d);   // under the occlusion fade the lens may stand in a wall
            liftNow = liftWant;
            if (liftNow > 0.01f || liftActive)
            {
                var liftTo = pos;
                if (liftNow > 0.01f)
                {
                    var ldir = ViewDir(Pitch + liftNow, Yaw, shoulderNow, backLen); float lshown = len;
                    if (d != null && d.Ray(Pivot.x, Pivot.y, Pivot.z, ldir.x, ldir.y, ldir.z, len, out _, out _, out _, out float lhit)) lshown = Mathf.Max(FadeOn ? Mathf.Min(len, FadeKeep) : LensMin, lhit - 1.2f);   // as the plain view: the occlusion fade lets the lens stand in a wall
                    liftTo = Pivot + ldir * lshown;
                }
                if (!liftActive)
                {   // glide from where the lens was last frame (the unlifted place may have moved this frame too); a cut (Netsight, a jump) starts here
                    var was = Cam.transform.position;
                    liftPos = (was - pos).sqrMagnitude < JumpSnap * JumpSnap ? was : pos; liftActive = true;
                }
                liftPos = Vector3.MoveTowards(liftPos, liftTo, EnemyIn * dt);
                if (liftNow <= 0.01f && (liftPos - pos).sqrMagnitude < 1e-6f) liftActive = false;   // home: hand back with no step
                var off = liftPos - Pivot; float hz = new Vector2(off.x, off.z).magnitude;
                rot = Quaternion.Euler(Mathf.Clamp(Mathf.Atan2(off.y, Mathf.Max(hz, 1e-3f)) * Mathf.Rad2Deg, vp.PitchMin, LiftMaxPitch), Yaw, 0);
                pos = liftPos; shown = off.magnitude;
            }
            float shownFov = fov;
            bool closing = Netsight < netWas; netWas = Netsight;
            if (OverviewShown(Netsight, closing))
            {
                // a cut, not a fly-over (the 230 m flight in a few frames was the jerk): any blend > 0 is the overview, settling out as it opens.
                // The overview's lens never writes the chase's own fov, so the chase comes back exactly as it left (the 34-degree lens used to
                // leak into it and zoom back out over a second after every close).
                // Overview stays fixed North-up (yaw 0) regardless of mech facing direction.
                var nrot = NetsightBlend.OverviewRotation;
                float settle = Mathf.Lerp(NetsightBlend.OverviewSettle, 1f, Mathf.SmoothStep(0, 1, Netsight));
                pos = NetsightBlend.OverviewPosition(mechFeet, NetPan, NetZoom, settle);
                rot = nrot; shownFov = NetFov;
            }
            Cam.fieldOfView = shownFov;
            Cam.transform.SetPositionAndRotation(pos, rot);
            // DP-16 (`look lensnear`): pods, drop smoke and debris right at the lens fall behind the near plane; the world and the mech never do
            followFrame = Time.frameCount;
            float nearWant = NearBase;
            if (Hardlight.Runtime.Dressing.LookProfile.LensNear && !OverviewShown(Netsight, closing) && !HlPhoto.On)
                nearWant = NearPlane(Vector3.Distance(pos, Pivot), WorldDepth(pos, rot, shownFov, Cam.aspect, d, mechFeet.y, NearMax / NearWorldK + 1f), NearestBody(pos, Blockers, Boxes, NearBodies));
            ApplyNear(nearWant, dt);
        }
    }
}
