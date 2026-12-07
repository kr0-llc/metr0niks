using Hardlight.Runtime.Mission;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // GDD-D206 views (plan design/plans/2026-11-25-shootable-hazards.md section 6): the pure numbers and tests behind the crew hazards in every raid
    // kind, read by ConvoyHazardTells (tells, burst, live, kill tags, the personal warning, the Sabotage alarm tag), CrewHazardView (the Krew's
    // lure line) and NetsightView (the map layer and the Decoy / Blackout overlap note). Views only (TDD-D16): every test here reads sim state with
    // the sim's own numbers (MissionTune, Raid.BurstUp, Raid.BurstMechUp) and changes nothing.
    public static class CrewHazardFeel
    {
        // ---- the lit trigger at range (GF-6: every trigger readable from the route; the plan's 140 m)
        public const float ReadNear = 45f, ReadMaxScale = 3.4f;
        /// The trigger diamond's scale by distance: life size up close, growing with range so it stays a readable lamp out to MarkerR (140 m).
        public static float Reach(float metres) => Mathf.Clamp(metres / ReadNear, 1f, ReadMaxScale);

        // ---- burst (D195 (2) numbers: 600 ms of fire, Boom 0.6, shake by falloff)
        public const float BurstLife = 0.6f, ShockLife = 0.45f, ShockGrow = 1.6f, BurstLift = 0.2f;
        public static float BurstShake(float metres) => 0.6f * FeelCues.Falloff(metres);
        /// The lens kick of a burst in degrees: a sharp punch near, nothing far.
        public static float BurstPunch(float metres) => -4f * FeelCues.Falloff(metres);
        /// The held frame after a burst: only for two or more kills (a crowd wiped), short and capped.
        public static float BurstHold(int kills) => kills >= 2 ? Mathf.Min(0.05f + 0.02f * kills, 0.12f) : 0f;
        // ---- a prop's charge going up (kr0 2026-12-07, bb87ab33): debris chunks, a white edge flash and a lens punch, all by distance
        public const int PropChunks = 14;
        public static float PropFlash(float metres) => 0.35f * FeelCues.Falloff(metres);
        public static float PropPunch(float metres) => -2.5f * FeelCues.Falloff(metres);
        /// The fireball ring's radius at age t: blooms to the disc's r over the first third of BurstLife, then holds while it fades.
        public static float FireballR(float t, float r) => r * Mathf.Clamp01(t / (BurstLife * 0.33f));

        // ---- live (arcs at ArcHz, never over 2.5 Hz; a crackle on each arc step; a fizz at the end)
        public const float ArcHz = 2f, CrackleVol = 0.4f;
        public const int Arcs = 3, ArcPoints = 7;
        public static readonly Color LiveWhite = new Color(0.86f, 0.98f, 1f), LiveCyan = Hardlight.InkKit.Ink.Cyan;
        public const float LiveFill = 0.3f, LiveGap = 0.5f;
        /// Which arc step a live floor is on (a new zigzag each step); steady (step 0) with reduced effects.
        public static int ArcStep(float age, bool reduced) => reduced ? 0 : Mathf.FloorToInt(age * ArcHz);

        // ---- the kill tag (GF-7): "xN" for every kind in the tripper's colour; a drop keeps its CRUSHED words
        public static string KillText(HazardKind kind, int kills) => kills <= 0 ? null : kind == HazardKind.Drop ? ConvoyHazardFeel.Crushed(kills) : "x" + kills;
        public static Color Tripper(int slot) => slot < 0 ? Hardlight.InkKit.Ink.Pink : Hardlight.Runtime.Ui.PartnerCard.SlotColour(slot);

        // ---- the area tests (the sim's own numbers)

        /// A burst's disc radius (the record's, else MissionTune.HazBurstR).
        public static float DiscR(Raid r, ConvoyHazardRec rec) => rec.DR > 0f ? rec.DR : r != null ? r.Tune.HazBurstR : 10f;
        /// True when the record's area is a burst disc (its rects, if any, are not its area).
        public static bool IsDisc(ConvoyHazardRec rec) => rec.Kind == HazardKind.Burst;
        /// The area's floor height: the disc's floor (DY - BurstUp) or the first rect's floor.
        public static float Floor(ConvoyHazardRec rec) => IsDisc(rec) ? rec.DY - Raid.BurstUp : rec.Rects.Length > 0 ? rec.Rects[0].Y : rec.TY;
        /// The area's centre on its floor (the disc's, or the rects' mean; the trigger when it has neither).
        public static Vector3 Centre(ConvoyHazardRec rec)
        {
            if (IsDisc(rec)) return new Vector3(rec.DX, rec.DY - Raid.BurstUp, rec.DZ);
            int n = rec.Rects.Length; if (n == 0) return new Vector3(rec.CX, rec.TY, rec.CZ);
            float x = 0f, y = 0f, z = 0f;
            foreach (var a in rec.Rects) { x += (a.X0 + a.X1) * 0.5f; z += (a.Z0 + a.Z1) * 0.5f; y += a.Y; }
            return new Vector3(x / n, y / n, z / n);
        }

        /// A mech's feet at (x, y, z) are where the hazard hits (the warning's test): the burst's sphere on its floor band, a drop's rect within
        /// HazDropReachY, a pour's within PoolReachY, a live floor's within HazLiveReachY. A sweep has no area here (its band is drawn on the swing).
        public static bool MechIn(Raid r, ConvoyHazardRec rec, float x, float y, float z)
        {
            if (r == null || rec == null) return false;
            var T = r.Tune;
            if (IsDisc(rec))
            {
                float floor = rec.DY - Raid.BurstUp; if (y < floor - 1f || y - floor > T.HazDropReachY) return false;
                float rad = DiscR(r, rec), dx = x - rec.DX, dy = y + Raid.BurstMechUp - rec.DY, dz = z - rec.DZ;
                return dx * dx + dy * dy + dz * dz <= rad * rad;
            }
            if (rec.Kind == HazardKind.Sweep) return false;
            float reach = rec.Kind == HazardKind.Live ? T.HazLiveReachY : rec.Kind == HazardKind.Pour ? T.PoolReachY : T.HazDropReachY;
            foreach (var a in rec.Rects)
            {
                if (!a.Contains(x, z)) continue;
                if (rec.Kind == HazardKind.Live ? Mathf.Abs(y - a.Y) <= reach : y >= a.Y - 1f && y - a.Y <= reach) return true;
            }
            return false;
        }

        /// An enemy the hazard would hit where it stands now (the lure line's and the alarm tag's count): never a Part, a hosted unit or one still
        /// dropping in; drones only for a burst (in its sphere) and a drop (lower than HazDropDroneY over the rect).
        public static bool EnemyIn(Raid r, ConvoyHazardRec rec, Enemy e)
        {
            if (r == null || rec == null || e == null || !e.Alive || e.Dropping || e.Kind == EnemyKind.Part || e.Host != 0) return false;
            var T = r.Tune;
            if (IsDisc(rec))
            {
                float floor = rec.DY - Raid.BurstUp;
                if (e.Kind != EnemyKind.Drone && (e.Y < floor - 1f || e.Y - floor > T.HazDropReachY)) return false;
                float rad = DiscR(r, rec), dx = e.X - rec.DX, dy = e.CentreY - rec.DY, dz = e.Z - rec.DZ;
                return dx * dx + dy * dy + dz * dz <= rad * rad;
            }
            if (rec.Kind == HazardKind.Sweep) return false;
            foreach (var a in rec.Rects)
            {
                if (!a.Contains(e.X, e.Z)) continue;
                if (e.Kind == EnemyKind.Drone) { if (rec.Kind == HazardKind.Drop && e.Y - a.Y < T.HazDropDroneY) return true; continue; }
                float reach = rec.Kind == HazardKind.Live ? T.HazLiveReachY : rec.Kind == HazardKind.Pour ? T.PoolReachY : T.HazDropReachY;
                if (rec.Kind == HazardKind.Live ? Mathf.Abs(e.Y - a.Y) <= reach : e.Y >= a.Y - 1f && e.Y - a.Y <= reach) return true;
            }
            return false;
        }

        /// Enemies standing in the hazard's area now.
        public static int EnemiesIn(Raid r, ConvoyHazardRec rec)
        {
            if (r == null) return 0;
            int n = 0; foreach (var e in r.Enemies) if (EnemyIn(r, rec, e)) n++;
            return n;
        }

        /// A circle (a Netsight power at the cursor) overlaps the area in plan: the disc by centre distance, a rect by its nearest point.
        public static bool Overlaps(Raid r, ConvoyHazardRec rec, float cx, float cz, float radius)
        {
            if (rec == null || radius <= 0f) return false;
            if (IsDisc(rec)) { float rr = radius + DiscR(r, rec), dx = cx - rec.DX, dz = cz - rec.DZ; return dx * dx + dz * dz <= rr * rr; }
            foreach (var a in rec.Rects)
            {
                float nx = Mathf.Clamp(cx, a.X0, a.X1), nz = Mathf.Clamp(cz, a.Z0, a.Z1), dx = cx - nx, dz = cz - nz;
                if (dx * dx + dz * dz <= radius * radius) return true;
            }
            return false;
        }

        /// Armed hazards a circle at the cursor overlaps (the map's note under a Decoy or a Blackout).
        public static int ArmedOverlaps(Raid r, float cx, float cz, float radius)
        {
            if (r == null) return 0;
            int n = 0; foreach (var hz in r.Hazards) if (hz.State == HazardState.Armed && Overlaps(r, hz.Rec, cx, cz, radius)) n++;
            return n;
        }

        // ---- the Sabotage alarm tag (EX-6)
        public const float SiteReach = 40f;

        /// The Sabotage site (its index in Raid.Strikes, 0-based) whose quiet bonus a hit from this hazard would spend: a site whose guard stands in
        /// the area, else the nearest site within SiteReach of the area; only a site still quiet (no alarm yet, no bonus paid). -1 none.
        public static int SiteFor(Raid r, ConvoyHazardRec rec)
        {
            if (r == null || rec == null || r.Strikes.Count == 0) return -1;
            for (int i = 0; i < r.Strikes.Count; i++)
            {
                var s = r.Strikes[i]; if (!Quiet(s)) continue;
                foreach (var e in r.Enemies) if (e.Site == s.G.Id && EnemyIn(r, rec, e)) return i;
            }
            var c = Centre(rec); int best = -1; float bd = SiteReach * SiteReach;
            for (int i = 0; i < r.Strikes.Count; i++)
            {
                var s = r.Strikes[i]; if (!Quiet(s)) continue;
                float dx = s.G.X - c.x, dz = s.G.Z - c.z, d = dx * dx + dz * dz;
                if (d <= bd) { bd = d; best = i; }
            }
            return best;
        }

        static bool Quiet(StrikeSite s) => s != null && s.G != null && s.G.Alerts == 0 && !s.QuietPaid && s.State == StrikeSite.Open;

        /// The tag over a tripped hazard at a quiet Sabotage site: "TRIPS SITE 2 ALARM" (GDD-D191: the word is alarm).
        public static string SiteText(int site) => site < 0 ? null : Loc.T("hz.site", site + 1);

        // ---- the personal warning (GF-8)
        public static string WarnText => Loc.T("hz.warn");
        public static readonly Color WarnRed = ConvoyLook.Red;
        public const float WarnTint = 0.55f;

        // ---- Netsight (GF-4)
        public static readonly Color MapArmed = ConvoyLook.Sodium, MapTell = ConvoyLook.Red, MapSpent = new Color(0.55f, 0.54f, 0.52f);
        public static Color MapColour(HazardState s) => s == HazardState.Armed ? MapArmed : s == HazardState.Tell ? MapTell : s == HazardState.Live ? LiveCyan : MapSpent;
        /// The map's word for a hazard: its kind while armed or telling, SPENT once it has gone (a live floor still burning reads LIVE).
        public static string MapWord(HazardKind k, HazardState s)
        {
            if (s == HazardState.Spent) return Loc.T("hz.spent");
            if (s == HazardState.Live) return Loc.T("hz.live");
            return Loc.T("hz.map") + "  ·  " + KindWord(k);
        }
        public static string KindWord(HazardKind k) => Loc.T(k == HazardKind.Pour ? "hz.pour" : k == HazardKind.Drop ? "hz.drop" : k == HazardKind.Burst ? "hz.burst" : k == HazardKind.Live ? "hz.livek" : "hz.sweep");
        /// The note under a Decoy or Blackout preview that overlaps n armed hazards.
        public static string OverlapText(int n) => n <= 0 ? null : n == 1 ? Loc.T("hz.over1") : Loc.T("hz.overn", n);
    }

    /// The Krew's lure line (GF-10): true once a raid, the first time two or more enemies stand in an armed hazard's area (not merely in reach).
    public sealed class HazardLureWatch
    {
        public const int Crowd = 2;
        Raid raid; bool said;
        public bool Said => said;
        public bool Step(Raid r)
        {
            if (!ReferenceEquals(r, raid)) { raid = r; said = false; }
            if (said || r == null || r.Hazards.Count == 0 || r.State != RaidState.Playing) return false;
            foreach (var hz in r.Hazards)
                if (hz.State == HazardState.Armed && CrewHazardFeel.EnemiesIn(r, hz.Rec) >= Crowd) { said = true; return true; }
            return false;
        }
    }
}
