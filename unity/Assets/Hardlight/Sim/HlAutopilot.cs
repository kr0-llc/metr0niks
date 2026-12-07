using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // A pilot made of rules, for F9, captures and whole-loop checks. Reads the raid, writes a PilotInput like a player
    // would: climbs the route, aims at the nearest enemy it can see, fires, times the heavy on walkers, dashes and jets.
    public sealed class HlAutopilot
    {
        public readonly int Idx;
        public const float ApproachPull = 25f;   // GDD-D103: this close to the terminal after wave 4, walk to it whatever is shooting
        int routeAt = 1; float stuckT, lastX, lastZ, progressT, progX, progZ;
        // a settled scrap it walked at for 4 s without getting closer (behind a wall the nav reads as open): left alone for the rest of the raid
        readonly System.Collections.Generic.List<(float x, float z)> skipScrap = new System.Collections.Generic.List<(float, float)>(); bool onScrap; float scrapX, scrapZ; int strafeSign = 1; float strafeT; float escapeT; int escapeSign = 1;
        readonly Nav.Field walk = new Nav.Field(); readonly int[] goal1 = new int[1]; int walkGoal = -1, walkTick = -1000; bool walkAuto;

        public HlAutopilot(int idx) { Idx = idx; }

        bool Skipped(float x, float z)
        {
            foreach (var k in skipScrap) if (Math.Abs(k.x - x) < 0.5f && Math.Abs(k.z - z) < 0.5f) return true;
            return false;
        }

        public PilotInput Next(Raid r)
        {
            var p = r.Mechs[Idx];
            if (p.Dead) return default;
            if (r.Choosing) return PilotInput.Make(0, 0, p.AimX, p.AimY, p.AimZ, PilotInput.Extract);
            float dt = FixedClock.Dt;
            Enemy tgt = null; float td = float.MaxValue;
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Dropping || e.Latch >= 0) continue;   // a tick on our back is shaken off, not shot
                float dx = e.X - p.X, dz = e.Z - p.Z, d = (float)Math.Sqrt(dx * dx + dz * dz) + (e.Marked ? -20 : 0) + (e.Kind == EnemyKind.Sniper ? -45 : 0) + (e.Kind == EnemyKind.Boss ? (e.Weak > 0 ? -90 : -25) : 0) + (e.HeldBy != 0 ? -120 : 0);   // GDD-D111: the drone in the Juggernaut's fist first: one burst breaks the throw
                  // the boss: first when its weak points are open   // a sniper first: it is the one that shoots from out of reach
                if (d < td && d < 110 && r.Los(p.X, p.Y + r.Move.EyeHeight, p.Z, e.X, e.CentreY, e.Z)) { td = d; tgt = e; }
            }
            float mx = 0, mz = 0, ax, ay, az; byte b = 0;
            var rg = (r.Phase == ExtractPhase.Approach || (r.RelaysShown && r.Breather > 0 && tgt == null)) && r.RelaysLocked ? RelayGoal(r, p) : null;   // GDD-D167 (AH-7): the relays come before the terminal; GF-1: in a breather from wave 1's clear too, when nothing is in sight
            Raid.Forward(p.Leg, out float fx, out float fz);
            if (tgt != null)
            {
                ax = tgt.X; ay = tgt.CentreY; az = tgt.Z;
                float dx = tgt.X - p.X, dz = tgt.Z - p.Z, d = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz));
                var gun = p.Stats.Gun;
                bool wall = (tgt.Kind == EnemyKind.Bulwark && tgt.Shield <= 0 && Raid.InFront(tgt, p.X, p.Z))   // its shield faces us: the guns are wasted
                    || (tgt.Blocking && Raid.InArc(tgt, p.X, p.Z, HlRoster.BlockHalfAngle));                     // GDD-D105: the Juggernaut's block too (and a ricochet would come back)
                bool weakOpen = tgt.Kind == EnemyKind.Boss && tgt.Weak > 0;   // hits count double and ignore armour: empty the gun into it
                if ((p.Heat < (weakOpen ? 96 : 85) || p.Over > 0) && !wall) b |= PilotInput.Fire;
                // strafe across the line of fire (orbs are aimed where the mech is, not where it will be); turn back at a wall
                if ((strafeT -= dt) <= 0 || (strafeT < 2.4f && p.Speed < 2f)) { strafeT = 3f; strafeSign = -strafeSign; }
                float ux = dx / d, uz = dz / d;
                bool heavyOk = p.Stats.Heavy == HeavyKind.Winch ? d < r.Move.WinchRange - 6f : tgt.Armored && d < r.Move.PileReach + tgt.R + 3;
                bool beam = p.Stats.Heavy == HeavyKind.Plasma;
                if (beam) { if (!wall && d < r.Move.PlasmaRange * 0.95f && !p.BeamLock) b |= PilotInput.Heavy; }   // hold the beam on whatever is close
                else if (heavyOk && p.Atb >= r.Rules.AtbFill && p.Over <= 0 && p.Ring < 0) b |= PilotInput.Heavy;
                if (!beam && p.Ring >= 0 && p.Ring < RulesProfile.Default.RingTarget - dt * 0.5f) b |= PilotInput.Heavy;   // hold to the target, release on it
                if (tgt.Armored && (tgt.State == EState.Tell || tgt.State == EState.Charge) && d < 22) { mx = -uz * strafeSign; mz = ux * strafeSign; if ((p.Prev & PilotInput.Dash) == 0) b |= PilotInput.Dash;   /* GDD-D283: a press, never a hold (a hold runs) */ }
                else if (weakOpen)
                {   // close to heavy range and hold it there: the window is short
                    float want = r.Move.PileReach + tgt.R - 1.5f, k = d > want + 1f ? 1f : d < want - 2f ? -0.6f : 0f;
                    mx = ux * k - uz * strafeSign * .35f; mz = uz * k + ux * strafeSign * .35f;
                }
                else if (tgt.Kind == EnemyKind.Drone || tgt.Kind == EnemyKind.Sniper || tgt.Kind == EnemyKind.Tick)
                {
                    float back = d < 20 ? -0.5f : d > 60 ? 0.5f : 0f;
                    mx = -uz * strafeSign + ux * back; mz = ux * strafeSign + uz * back;
                }
                else if (wall && d < 40)
                {   // flank a Bulwark: circle it at about 9 m, faster than it can turn, until its shield is not on us
                    float sign = tgt.Id % 2 == 0 ? 1f : -1f, radial = Math.Max(-0.7f, Math.Min(0.7f, (d - 9f) * 0.1f));
                    mx = -uz * sign + ux * radial; mz = ux * sign + uz * radial;
                }
                else if (d > 34) { mx = ux; mz = uz; }
                else if (tgt.Armored && p.Atb >= r.Rules.AtbFill) { mx = ux; mz = uz; }
                else { mx = -uz * strafeSign * .8f - ux * (d < 18 ? .6f : 0); mz = ux * strafeSign * .8f - uz * (d < 18 ? .6f : 0); }
                if (beam && d > r.Move.PlasmaRange * 0.8f && !p.BeamLock) { mx = ux; mz = uz; }   // the cutter is short range: close in
                if (p.Stats.Active == ActiveKind.Mortar && p.AbilCd <= 0 && p.Over <= 0 && d >= r.Move.MortarMin + 3f && d <= r.Move.MortarMax - 5f) b |= PilotInput.Ability;
            }
            else
            {
                // climb: down a flow field toward the next route point
                var route = r.Level.Route;
                if (routeAt < route.Length - 1)
                {
                    var w = route[routeAt];
                    if ((w[0] - p.X) * (w[0] - p.X) + (w[2] - p.Z) * (w[2] - p.Z) < 36 && Math.Abs(w[1] + 1 - p.Y) < 3) routeAt++;
                }
                var goal = route[Math.Min(routeAt, route.Length - 1)];
                float gx = goal[0], gy = goal[1] + 1, gz = goal[2], sd = 70 * 70;
                bool holding = r.Phase == ExtractPhase.Charge;   // GDD-D101: in the charge the zone comes first; only scrap and pods inside it
                if ((r.Phase >= ExtractPhase.Approach && r.Phase <= ExtractPhase.Charge) || r.Phase == ExtractPhase.Secure) { gx = r.ExtractX; gy = r.ExtractY + 1; gz = r.ExtractZ; }   // after wave 4: the point
                if (rg != null) RelaySpot(rg, out gx, out gy, out gz);   // ... or the next relay while the terminal is locked
                onScrap = false;
                foreach (var s in r.Scraps)   // pick up scrap within reach first
                {
                    if (Skipped(s.X, s.Z)) continue;
                    float d2 = (s.X - p.X) * (s.X - p.X) + (s.Z - p.Z) * (s.Z - p.Z);
                    if (holding && (s.X - r.ExtractX) * (s.X - r.ExtractX) + (s.Z - r.ExtractZ) * (s.Z - r.ExtractZ) > r.ZoneFull * r.ZoneFull * 0.5f) continue;
                    if (s.Settled && d2 < sd && Math.Abs(s.Y - p.Y) < 4) { sd = d2; gx = s.X; gy = s.Y; gz = s.Z; onScrap = true; scrapX = s.X; scrapZ = s.Z; }
                }
                foreach (var c in r.Crates)   // and the Elite's salvage crate, before anything else (only a pilot that lacks an item can take it)
                {
                    float d2 = (c.X - p.X) * (c.X - p.X) + (c.Z - p.Z) * (c.Z - p.Z);
                    if (SalvageRules.HasItems(p.Loadout.CratePool) && d2 < 100 * 100 && Math.Abs(c.Y - p.Y) < 6) { sd = 0; gx = c.X; gy = c.Y; gz = c.Z; onScrap = false; }
                }
                Steer(r, p, gx, gy, gz, out mx, out mz);
                ax = p.X + mx * 40; ay = p.Y + r.Move.EyeHeight; az = p.Z + mz * 40;
                if (mx == 0 && mz == 0) { ax = p.X + fx * 40; az = p.Z + fz * 40; }
                if (p.Stats.Heavy == HeavyKind.Plasma && !p.BeamLock && p.Over <= 0)
                {   // the cutter: hold the beam on a pillar that stands in its range along the way
                    Raid.HeavyMuzzle(p, out float tx, out float ty, out float tz, r.Move);
                    float ddx = ax - tx, ddy = ay - ty, ddz = az - tz, dd = Math.Max(0.1f, (float)Math.Sqrt(ddx * ddx + ddy * ddy + ddz * ddz));
                    if (r.District.Ray(tx, ty, tz, ddx / dd, ddy / dd, ddz / dd, r.Move.PlasmaRange * 0.95f, out int hx, out int hy, out int hz, out _) && r.District.ChunkAtCell(hx, hy, hz)?.Kind == ChunkKind.Pillar) b |= PilotInput.Heavy;
                }
            }
            // the flash-vent: in a lockout, about to lock, or with three or more enemies close
            if (p.Stats.Active == ActiveKind.FlashVent && p.AbilCd <= 0)
            {
                int near = 0; float vr = r.Move.VentRadius * 0.8f;
                foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && (e.X - p.X) * (e.X - p.X) + (e.Z - p.Z) * (e.Z - p.Z) < vr * vr) near++;
                if (p.Over > 0 || p.Heat > 92 || near >= 3) b |= PilotInput.Ability;
            }
            // a pod within 70 m: go and take it (a repair when hurt, an Overclock any time), still shooting
            Pod podGo = null; float pd = 70 * 70;
            foreach (var o in r.Pods)
            {
                if (o.Type == PodType.Repair && p.Armor > p.MaxArmor * 0.85f) continue;
                if (r.Phase == ExtractPhase.Charge && (o.X - r.ExtractX) * (o.X - r.ExtractX) + (o.Z - r.ExtractZ) * (o.Z - r.ExtractZ) > r.ZoneFull * r.ZoneFull) continue;
                float d2 = (o.X - p.X) * (o.X - p.X) + (o.Z - p.Z) * (o.Z - p.Z);
                if (d2 < pd && Math.Abs(o.Y - p.Y) < 6) { pd = d2; podGo = o; }
            }
            if (podGo != null && !(tgt != null && tgt.Kind == EnemyKind.Walker && tgt.State == EState.Tell))
            {
                Steer(r, p, podGo.X, podGo.Y + 1, podGo.Z, out mx, out mz);
                if (mx == 0 && mz == 0) { float dx = podGo.X - p.X, dz = podGo.Z - p.Z, l = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz)); mx = dx / l; mz = dz / l; }
                if (tgt == null) { ax = p.X + mx * 40; az = p.Z + mz * 40; }
            }
            // a rooftop sniper's laser about to lock: dash across its line (the shot goes to where the mech was). Not while heading for or holding the terminal before the
            // activation (GDD-D118: the lock is 0.5 s now and a dash leaves the terminal's reach, which restarts the 2 s E hold; the 20 damage is the cheaper price)
            bool nearTerminal = false;
            if (r.Phase == ExtractPhase.Approach) { float tx = r.ExtractX - p.X, tz = r.ExtractZ - p.Z; nearTerminal = r.InReach(p) || tx * tx + tz * tz < ApproachPull * ApproachPull; }
            if (!nearTerminal)
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Kind != EnemyKind.Sniper || e.Wind <= 0 || e.Wind > HlRoster.SniperLockAt + 0.1f || p.DashCd > 0 || p.Over > 0) continue;
                float dx = p.X - e.X, dz = p.Z - e.Z, l = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz));
                mx = -dz / l * strafeSign; mz = dx / l * strafeSign; if ((p.Prev & PilotInput.Dash) == 0) b |= PilotInput.Dash;   /* GDD-D283: a press, never a hold (a hold runs) */
                break;
            }
            // any walker, Bulwark or boss winding up a ram or a bash close by: dash across its line, whoever is being shot at
            foreach (var e in r.Enemies)
            {
                bool run = Raid.Sprinting(e);   // GDD-D146: a walker's sprint inside 25 m too (it turns slowly: a sidestep makes it overshoot)
                if (!e.Alive || !e.Armored || (e.State != EState.Tell && e.State != EState.Charge && !run) || p.DashCd > 0 || p.Over > 0) continue;
                float dx = p.X - e.X, dz = p.Z - e.Z, l = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz));
                if (l > (run ? 25f : 24f)) continue;
                mx = -dz / l * strafeSign; mz = dx / l * strafeSign; if ((p.Prev & PilotInput.Dash) == 0) b |= PilotInput.Dash;   /* GDD-D283: a press, never a hold (a hold runs) */
                break;
            }
            // the boss tearing out a pillar: get clear of its stomp and of the pillar and the span that comes down with it
            foreach (var e in r.Enemies)
            {
                if (!e.Alive || e.Kind != EnemyKind.Boss || e.State != EState.Slam) continue;
                float bx = p.X - e.X, bz = p.Z - e.Z, bl = Math.Max(0.1f, (float)Math.Sqrt(bx * bx + bz * bz));
                float qx = p.X - e.Ax, qz = p.Z - e.Az, ql = Math.Max(0.1f, (float)Math.Sqrt(qx * qx + qz * qz));
                float clearB = HlRoster.BossStompR + 5f, clearQ = 13f;
                if (bl < clearB || ql < clearQ)
                {
                    mx = bx / bl * (bl < clearB ? 1f : 0.2f) + qx / ql * (ql < clearQ ? 1f : 0f); mz = bz / bl * (bl < clearB ? 1f : 0.2f) + qz / ql * (ql < clearQ ? 1f : 0f);
                    float ml = Math.Max(0.1f, (float)Math.Sqrt(mx * mx + mz * mz)); mx /= ml; mz /= ml;
                    if (p.DashCd <= 0 && p.Over <= 0 && (p.Prev & PilotInput.Dash) == 0 && bl < 8f) b |= PilotInput.Dash;
                }
                break;
            }
            bool avoiding = false;   // GDD-D116, D119: set when the move below is a step off a landing marker or out of a smash ring
            // GDD-D116, D119: off the marked landing spot before the boss lands, and out of a ground smash's ring before it locks
            {
                float sx = 0, sz = 0, sr = 0;
                if (r.BossIncomingT > 0) { sx = r.BossLandX; sz = r.BossLandZ; sr = HlRoster.BossStompR + 3f; }
                foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss && e.State == EState.Smash) { sx = e.Ax; sz = e.Az; sr = HlRoster.SmashR + 3f; break; }
                foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss && e.State == EState.Jump && e.W == null) { sx = e.Ax; sz = e.Az; sr = HlRoster.LeapR + 3f; break; }   // kr0 2026-11-18: out of the leap's landing ring
                foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Walker && e.State == EState.Stomp) { sx = e.X; sz = e.Z; sr = HlTune.StompR + 2f; break; }   // GDD-D146: out of a walker's stomp ring
                foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss && e.State == EState.Hurl && e.HurlAt == Idx && e.T <= HlRoster.LobLock) { sx = e.Ax; sz = e.Az; sr = HlRoster.LobFar + 2f; break; }   // GDD-D147: out of the hurl's ring once it locks
                float kx = p.X - sx, kz = p.Z - sz, al = (float)Math.Sqrt(kx * kx + kz * kz);
                if (sr > 0 && al < sr) { al = Math.Max(0.1f, al); mx = kx / al; mz = kz / al; avoiding = true; }
                foreach (var e in r.Enemies)   // GDD-D146: still inside the stomp ring as it stamps: jet over the wave
                    if (e.Alive && e.Kind == EnemyKind.Walker && e.State == EState.Stomp && e.T < 0.2f && al < HlTune.StompR + 0.5f && p.JetCd <= 0 && p.Over <= 0 && sx == e.X) { b |= PilotInput.Jet; break; }
            }
            // ticks riding on the back: a dash flings them off, a heavy smashes them
            int riding = 0;
            foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Tick && e.Latch == Idx) riding++;
            if (riding > 0)
            {
                if (p.Ring < 0 && p.DashCd <= 0 && p.Over <= 0) { if (mx == 0 && mz == 0) { mx = fx; mz = fz; } if ((p.Prev & PilotInput.Dash) == 0) b |= PilotInput.Dash; }   // a press needs a release first
                else if (p.Ring < 0 && p.Atb >= r.Rules.AtbFill && p.Over <= 0) b |= PilotInput.Heavy;
                if (p.Ring >= 0 && p.Ring < RulesProfile.Default.RingTarget - dt * 0.5f) b |= PilotInput.Heavy;
            }
            // an orb about to land: dash across its line
            foreach (var o in r.Orbs)
            {
                float dx = p.X - o.X, dz = p.Z - o.Z, d2 = dx * dx + dz * dz;
                if (d2 > 14 * 14 || dx * o.Vx + dz * o.Vz <= 0 || p.DashCd > 0) continue;
                float vl = (float)Math.Sqrt(o.Vx * o.Vx + o.Vz * o.Vz) + 1e-3f;
                mx = -o.Vz / vl * strafeSign; mz = o.Vx / vl * strafeSign; if ((p.Prev & PilotInput.Dash) == 0) b |= PilotInput.Dash;   /* GDD-D283: a press, never a hold (a hold runs) */
                break;
            }
            // GDD-D111: a thrown drone about to burst within 9 m: step away from the impact point and dash if ready
            foreach (var l in r.Lobs)
            {
                float dx = p.X - l.Ax, dz = p.Z - l.Az, d2 = dx * dx + dz * dz;
                if (d2 > 9f * 9f) continue;
                float dl = Math.Max(0.1f, (float)Math.Sqrt(d2));
                if (d2 < 1e-4f) { dx = fx; dz = fz; dl = 1f; }
                mx = dx / dl; mz = dz / dl;
                if (p.DashCd <= 0 && p.Over <= 0 && (p.Prev & PilotInput.Dash) == 0) b |= PilotInput.Dash;
                break;
            }
            // stuck against something: jet over it
            float moved = (p.X - lastX) * (p.X - lastX) + (p.Z - lastZ) * (p.Z - lastZ);
            lastX = p.X; lastZ = p.Z;
            if ((mx != 0 || mz != 0) && moved < 0.0004f) stuckT += dt; else stuckT = 0;
            bool underRelay = rg != null && rg.Kind != Hardlight.Gen.RelayKind.Roof && (rg.X - p.X) * (rg.X - p.X) + (rg.Z - p.Z) * (rg.Z - p.Z) < 30f * 30f;   // GDD-D167: a jet there lands on the deck over it
            if (stuckT > 0.6f && p.JetCd <= 0 && !underRelay) { b |= PilotInput.Jet; stuckT = 0; }
            // no progress for 4 s (rocking between two nodes): skip to the next route point
            if ((progressT += dt) > 4f)
            {
                if ((p.X - progX) * (p.X - progX) + (p.Z - progZ) * (p.Z - progZ) < 9f && tgt == null)
                {
                    routeAt = Math.Min(routeAt + 1, r.Level.Route.Length - 1); if (!underRelay) b |= PilotInput.Jet;
                    if (onScrap) skipScrap.Add((scrapX, scrapZ));   // QA1 seed 5: a scrap past a snag held the pilot 39 s in the Uplink approach
                    // after wave 4 the goal is the point, not the Route, so skipping a route point changes nothing: side-step out of the snag instead
                    if (r.Phase == ExtractPhase.Approach && !r.InReach(p)) { escapeT = 1.5f; escapeSign = -escapeSign; }
                }
                progressT = 0; progX = p.X; progZ = p.Z;
            }
            if (escapeT > 0) { escapeT -= dt; float ex = -mz * escapeSign, ez = mx * escapeSign; mx = ex; mz = ez; }
            // GDD-D101: in the charge, stay in the zone: a move that leaves its inner part turns back to the point. GDD-D103: before the activation,
            // within ApproachPull of the terminal walk to it (still shooting) and stay in its reach while holding E.
            bool zone = r.Phase == ExtractPhase.Charge;
            bool splicing = false;
            if (rg != null)
            {   // GDD-D167 (AH-7): walk (or jet) to the relay, then stand in its reach holding E, still firing
                float cx = rg.X - p.X, cz = rg.Z - p.Z, cd = (float)Math.Sqrt(cx * cx + cz * cz);
                if (r.InRelayReach(p, rg)) { mx = 0; mz = 0; splicing = true; b &= unchecked((byte)~PilotInput.Dash); }
                else if (rg.Kind != Hardlight.Gen.RelayKind.Roof && p.Grounded && p.Y > rg.Floor + 3f && cd < 30f)
                {   // up on the deck or canopy over it: walk off the edge, away from it, and come in underneath
                    if (cd > 0.1f) { mx = -cx / cd; mz = -cz / cd; } else { mx = 1f; mz = 0f; }
                    b &= unchecked((byte)~(PilotInput.Dash | PilotInput.Jet));
                }
                else if (rg.Kind == Hardlight.Gen.RelayKind.Roof && rg.HasJet && p.Y < rg.Floor - 2f)
                {
                    float jx = rg.JetX - p.X, jz = rg.JetZ - p.Z, jd = (float)Math.Sqrt(jx * jx + jz * jz);
                    b &= unchecked((byte)~PilotInput.Dash);
                    if (!p.Grounded) { if (cd > 0.1f) { mx = cx / cd; mz = cz / cd; } }   // in the air: over the roof edge
                    else if (jd > 1.2f)
                    {
                        Steer(r, p, rg.JetX, rg.JetY + 1, rg.JetZ, out mx, out mz);
                        if ((mx == 0 && mz == 0) || jd < 6f) { mx = jx / jd; mz = jz / jd; }
                    }
                    else { if (p.JetCd <= 0 && p.Over <= 0 && (p.Prev & PilotInput.Jet) == 0) b |= PilotInput.Jet; if (cd > 0.1f) { mx = cx / cd; mz = cz / cd; } }   // on the jet cell: up and across
                }
                else if (!avoiding)
                {
                    Steer(r, p, rg.X, rg.Floor + 1, rg.Z, out float sx, out float sz);
                    if (sx != 0 || sz != 0) { mx = sx; mz = sz; }
                    else if (cd > 0.1f) { mx = cx / cd; mz = cz / cd; }   // review R7 soak: the nav walk to the last node (a straight line can run into a barricade by the relay)
                    if (cd < 12f) b &= unchecked((byte)~PilotInput.Dash);
                }
            }
            else if (r.Phase == ExtractPhase.Approach)
            {
                float cx = r.ExtractX - p.X, cz = r.ExtractZ - p.Z, cd = (float)Math.Sqrt(cx * cx + cz * cz);
                if (r.InReach(p) ? cd > HlTune.TerminalReach * 0.5f : cd < ApproachPull)
                {
                    Steer(r, p, r.ExtractX, r.ExtractY + 1, r.ExtractZ, out mx, out mz);
                    if ((mx == 0 && mz == 0 || cd < 12f) && cd > 0.1f) { mx = cx / cd; mz = cz / cd; }
                    if (cd < 12f) b &= unchecked((byte)~PilotInput.Dash);   // a dash would overshoot the terminal
                }
                else if (r.InReach(p)) { mx = 0; mz = 0; }
                else if (tgt != null && !avoiding && (b & PilotInput.Dash) == 0)
                {   // GDD-D101 (QA coop 3, 2026-11-16): with a target in sight the fight logic above only strafes and backs off, so beyond ApproachPull the pilot never made progress to the
                    // terminal while the approach trickle (a drone every 12 s) kept someone in view. After wave 4 the goal is the point: keep firing, but walk to it.
                    Steer(r, p, r.ExtractX, r.ExtractY + 1, r.ExtractZ, out float sx, out float sz);
                    if (sx != 0 || sz != 0) { mx = sx; mz = sz; }
                }
            }
            if (zone)
            {
                float cx = r.ExtractX - p.X, cz = r.ExtractZ - p.Z, cd = (float)Math.Sqrt(cx * cx + cz * cz);
                if (cd > r.ZoneFull * 0.85f || (cd > r.ZoneFull * 0.5f && mx * cx + mz * cz < 0))
                {
                    Steer(r, p, r.ExtractX, r.ExtractY + 1, r.ExtractZ, out mx, out mz);
                    if (mx == 0 && mz == 0 && cd > 0.1f) { mx = cx / cd; mz = cz / cd; }
                    if (cd > r.ZoneFull * 0.85f) b &= unchecked((byte)~PilotInput.Dash);   // a dash near the edge would leave the zone
                }
            }
            // GDD-D168: latched with the mag-winch, press and release RMB on alternate ticks until the pulses are spent (a light target only while it is
            // farther than 10 m: it stops at the standoff anyway)
            if (p.WinchOn != 0)
            {
                bool pulse = p.WinchLeft > 0;
                if (pulse && p.WinchOn == 1)
                    foreach (var e in r.Enemies) if (e.Id == p.WinchId) { pulse = (e.X - p.X) * (e.X - p.X) + (e.Z - p.Z) * (e.Z - p.Z) > 100f; break; }
                if (pulse && !p.WinchHeld) b |= PilotInput.Heavy; else b &= unchecked((byte)~PilotInput.Heavy);
                if (p.Heat > 85f) b &= unchecked((byte)~PilotInput.Fire);   // an overheat would drop the cable
            }
            var inp = PilotInput.Make(mx, mz, ax, ay, az, b);
            if (r.Phase == ExtractPhase.Approach && (splicing || (rg == null && r.InReach(p)))) inp.Ext |= PilotInput.Use;   // hold E at the terminal: start the boss (GDD-D103); or at a relay (GDD-D167)
            if (r.ExtractArmed && r.InReach(p)) inp.Ext |= PilotInput.Use;   // GDD-D265: the Uplink boss is down: hold E at the terminal to extract
            return inp;
        }

        /// <summary>GDD-D167 (AH-7): the relay to splice next: the nearest unspliced one, leaving out the Roof relays while enough others stand (alert 3: any 2 of 3).</summary>
        public static Relay RelayGoal(Raid r, Mech p)
        {
            // GF-4 (game-feel 2026-11-23): follow the trail's planned order (the shortest whole tour) when it names an unspliced relay
            if (r.TrailGoalRelay >= 0 && r.TrailGoalRelay < r.Relays.Count && !r.Relays[r.TrailGoalRelay].Spliced) return r.Relays[r.TrailGoalRelay];
            int left = 0, ground = 0;
            foreach (var x in r.Relays) if (!x.Spliced) { left++; if (x.Kind != Hardlight.Gen.RelayKind.Roof) ground++; }
            bool skipRoof = ground >= r.RelaysNeeded;
            Relay best = null; float bd = float.MaxValue;
            foreach (var x in r.Relays)
            {
                if (x.Spliced || (skipRoof && x.Kind == Hardlight.Gen.RelayKind.Roof)) continue;
                float d = (x.X - p.X) * (x.X - p.X) + (x.Z - p.Z) * (x.Z - p.Z);
                if (d < bd) { bd = d; best = x; }
            }
            return best;
        }

        // Where to walk for a relay: its spot, or a Roof relay's jet cell.
        static void RelaySpot(Relay g, out float x, out float y, out float z)
        {
            if (g.Kind == Hardlight.Gen.RelayKind.Roof && g.HasJet) { x = g.JetX; y = g.JetY + 1; z = g.JetZ; }
            else { x = g.X; y = g.Floor + 1; z = g.Z; }
        }

        // Down a flow field to a point (refreshed once a second): the direction to walk.
        public void Steer(Raid r, Mech p, float gx, float gy, float gz, out float mx, out float mz)
        {
            int gn = r.Nav.NodeAt(gx, gy, gz);
            int n0 = r.Nav.NodeAt(p.X, p.Y, p.Z);
            if (gn != walkGoal || r.Tick - walkTick > (walkAuto ? 300 : 60))   // the pilot-edge flow is dearer: refreshed every 5 s
            {
                walkGoal = gn; walkTick = r.Tick; goal1[0] = gn; r.Nav.Flow(walk, goal1); walkAuto = false;
                // stranded (a roof the ordinary graph cannot leave, a plateau only a jet reaches): the pilot's own drop and jet edges, a fallback; enemies never use them
                if (n0 >= 0 && n0 < walk.Dist.Length && walk.Dist[n0] == int.MaxValue) { r.Nav.FlowAuto(walk, goal1); walkAuto = true; }
            }
            int n = n0;
            int nx = walkAuto ? r.Nav.DownhillAuto(walk, n) : r.Nav.Downhill(walk, n), nn = nx >= 0 ? (walkAuto ? r.Nav.DownhillAuto(walk, nx) : r.Nav.Downhill(walk, nx)) : -1;
            float tx = gx, tz = gz;
            if (nn >= 0) { tx = r.Nav.NX[nn]; tz = r.Nav.NZ[nn]; }
            else if (nx >= 0) { tx = r.Nav.NX[nx]; tz = r.Nav.NZ[nx]; }
            float dx = tx - p.X, dz = tz - p.Z, l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l < 0.3f) { mx = mz = 0; return; }
            mx = dx / l; mz = dz / l;
        }
    }
}
