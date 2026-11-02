using System;
using System.Collections.Generic;
using Metr0niks.Core;

namespace Metr0niks.Sim
{
    // One excursion: a C# port of the slice of tests/reference-sim/sim.js this prototype covers.
    // Headless and deterministic: 60 Hz fixed ticks, one seeded stream, no engine types. A view calls SetInput and
    // Step, reads the state, and drains Events. Function names follow sim.js so the two can be compared side by side.
    public sealed class Match
    {
        public const float Dt = 1f / 60f;
        public readonly Tune T;
        readonly RulesProfile rules;                  // the shared-rule numbers of T (Core)
        public readonly World World;
        public readonly ParkMiller Rng;
        public readonly int Seed;
        public readonly List<Mech> Players = new List<Mech>();
        public readonly List<Enemy> Bots = new List<Enemy>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Scrap> Scraps = new List<Scrap>();
        public readonly List<Pod> Pods = new List<Pod>();
        public readonly List<SimEvent> Events = new List<SimEvent>();
        public readonly Run Run = new Run();
        public MatchState State = MatchState.Drop;
        public int Tick;
        public float Shake;
        public int WaveCount => T.Waves.Length;

        readonly MechInput[] inputs;
        readonly List<float[]> spawnCells = new List<float[]>();
        int curBy = -1, lastBreakBy = -1, nextId;
        float fieldT;
        bool fieldsDirty = true;

        static readonly int[,] N8 = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 }, { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } };

        public Match(int seed, int players = 1, Tune tune = null)
        {
            Seed = seed;
            T = tune ?? new Tune();
            rules = T.ToRules();
            Rng = new ParkMiller(seed);
            World = MapGen.Build(seed);
            for (int i = 0; i < players; i++) Players.Add(NewPlayer(i));
            inputs = new MechInput[players];
            for (int i = 0; i < World.W * World.D; i++)
                if (World.Walk[i]) spawnCells.Add(new[] { i % World.W + .5f, i / World.W + .5f });
        }

        // ----- small helpers -----
        static float Hyp(float x, float y) => MathF.Sqrt(x * x + y * y);
        static float Hyp(float x, float y, float z) => MathF.Sqrt(x * x + y * y + z * z);
        static float AngTo(float a, float b, float rate, float dt)
        {
            float d = MathF.Atan2(MathF.Sin(b - a), MathF.Cos(b - a)), m = rate * dt;
            return a + Math.Clamp(d, -m, m);
        }
        float Rnd() => Rng.Next();
        void Emit(Ev k, float x = 0, float y = 0, float z = 0, int a = 0, int b = 0, uint col = 0, string text = null) =>
            Events.Add(new SimEvent { Kind = k, X = x, Y = y, Z = z, A = a, B = b, Color = col, Text = text });
        void Sparks(float x, float y, float z, int n, uint col) => Emit(Ev.Sparks, x, y, z, n, 0, col);
        void Smoke(float x, float y, float z, int n, uint col = 0xA0A0A0) => Emit(Ev.Smoke, x, y, z, n, 0, col);
        void Debris(float x, float y, float z, int n, uint col) => Emit(Ev.Debris, x, y, z, n, 0, col);
        void AddShake(float a) { Shake = MathF.Min(1, Shake + a); }
        void FloatText(float x, float y, float z, string t, uint col) => Emit(Ev.FloatText, x, y, z, 0, 0, col, t);
        void Toast(string t, uint col = 0xEEE6D8) => Emit(Ev.Toast, 0, 0, 0, 0, 0, col, t);

        public const uint Gold = 0xF2C230, Red = 0xFF5A4A, Green = 0x7FDC6A, Cyan = 0x3FD6E8, Grey = 0xA39D93, Hazard = 0xFF9F1C;

        // ----- players -----
        Mech NewPlayer(int idx)
        {
            var s = MapGen.Spawn[Math.Min(idx, 1)];
            return new Mech
            {
                Idx = idx, X = s[0], Y = s[1], R = T.Radius, H = T.Height, Hp = T.Armor, MaxHp = T.Armor,
                Spd = T.Speed, Acc = T.Accel, LegT = T.LegTurn, TorT = T.TorsoTurn, Drain = T.HeatDrain, Magnet = T.ScrapMagnet,
                Leg = MathF.PI * .75f, Aim = MathF.PI * .75f, Ax = s[0] - 3, Ay = s[1] - 3, Az = .6f
            };
        }

        public void SetInput(int i, MechInput inp) { if (i >= 0 && i < inputs.Length) inputs[i] = inp; }

        // Legs: movement, dash and walk cycle. WASD is screen relative; screen up is world (-1,-1).
        bool MoveMech(Mech p, MechInput inp, float dt)
        {
            int k = inp.Keys; float ix = 0, iy = 0; bool dashed = false;
            if ((k & MechInput.W) != 0) { ix -= 1; iy -= 1; }
            if ((k & MechInput.S) != 0) { ix += 1; iy += 1; }
            if ((k & MechInput.A) != 0) { ix -= 1; iy += 1; }
            if ((k & MechInput.D) != 0) { ix += 1; iy -= 1; }
            float il = Hyp(ix, iy); if (il > 0) { ix /= il; iy /= il; }
            if (p.Dash > 0) p.Dash -= dt;
            else
            {
                if (il > 0) { p.Vx += ix * p.Acc * dt; p.Vy += iy * p.Acc * dt; }
                float f = MathF.Exp(-T.Friction * dt * (il > 0 ? .35f : 1));
                p.Vx *= f; p.Vy *= f;
                float sp = Hyp(p.Vx, p.Vy); if (sp > p.Spd) { p.Vx *= p.Spd / sp; p.Vy *= p.Spd / sp; }
            }
            p.DashCd = MathF.Max(0, p.DashCd - dt);
            if ((k & MechInput.Dash) != 0 && p.DashCd <= 0 && p.Over <= 0)
            {
                float dx = il > 0 ? ix : MathF.Cos(p.Leg), dy = il > 0 ? iy : MathF.Sin(p.Leg);
                p.Vx = dx * T.DashSpeed; p.Vy = dy * T.DashSpeed; p.Dash = T.DashTime; dashed = true;
                p.DashCd = T.DashCooldown;
            }
            p.X += p.Vx * dt; p.Y += p.Vy * dt;
            float spd = Hyp(p.Vx, p.Vy);
            if (spd > .3f) p.Leg = AngTo(p.Leg, MathF.Atan2(p.Vy, p.Vx), p.LegT, dt);
            p.Step += spd * dt * 2.2f;
            return dashed;
        }

        void UpdatePlayer(Mech p, float dt, MechInput inp)
        {
            curBy = p.Idx;
            if (p.Combo > 1 && Combo.Expired(rules, p.ComboT += dt)) SetCombo(p, 1);
            if (MoveMech(p, inp, dt)) { AddHeat(p, T.DashHeat); Smoke(p.X, p.Y, .2f, 6, 0x78C8DC); Emit(Ev.Dash, p.X, p.Y, 0, p.Idx); }
            p.Calm += dt;
            p.Ax = inp.Ax; p.Ay = inp.Ay; p.Az = inp.Az;
            p.Aim = AngTo(p.Aim, MathF.Atan2(p.Ay - p.Y, p.Ax - p.X), p.TorT * (p.Retract > 0 ? T.PileRetractTurn : 1), dt);
            bool qd = (inp.Keys & MechInput.Q) != 0; UpdateShoulder(p, dt, qd && !p.QPrev); p.QPrev = qd;
            if (p.Over > 0)
            {
                p.Over -= dt; p.Heat = Heat.DrainedWhileLocked(rules, p.Heat, dt);
                if (Rnd() < .3f) Smoke(p.X, p.Y, 1.4f, 1, 0xC8C8C8);
                if (p.Over <= 0) { p.Over = 0; Toast("Cooled down", Green); }
            }
            else p.Heat = MathF.Max(0, p.Heat - p.Drain * dt);
            p.Cool -= dt;
            if (inp.L && p.Over <= 0 && p.Cool <= 0) { FireMinigun(p); p.Cool = MathF.Max(p.Cool, -dt) + 1 / T.GunRate; }
            bool press = inp.R && !p.RPrev; p.RPrev = inp.R; p.RDown = inp.R;
            UpdatePile(p, dt, press);
            p.Muzzle -= dt; p.Flash -= dt; if (p.Oc > 0) p.Oc = MathF.Max(0, p.Oc - dt);
        }

        void AddHeat(Mech p, float h)
        {
            p.Heat = MathF.Min(100, p.Heat + h * p.HeatMul);
            if (p.Heat >= 100 && p.Over <= 0)
            {
                p.Over = T.HeatLockout; Toast("Overheated: guns locked", Red); Smoke(p.X, p.Y, 1.3f, 10, 0xDCDCDC);
                Emit(Ev.Overheat, p.X, p.Y, 1.3f, p.Idx);
            }
        }

        void FireMinigun(Mech p)
        {
            float ca = MathF.Cos(p.Aim), sa = MathF.Sin(p.Aim);
            float tx = p.X + ca * .62f + sa * .36f, ty = p.Y + sa * .62f - ca * .36f, tz = 1.1f;   // right-arm barrel tip
            float dx = p.Ax - tx, dy = p.Ay - ty, dz = p.Az - tz, d = Hyp(dx, dy, dz); if (d < 1e-4f) d = 1;
            var src = new Src { By = p.Idx, Kind = HitKind.Light, Pow = p.DmgMul, Resist = T.LoaderMinigunMult };
            float sp = T.GunSpread, ux = dx / d + (Rnd() - .5f) * sp, uy = dy / d + (Rnd() - .5f) * sp, uz = dz / d + (Rnd() - .5f) * sp * .5f, ul = Hyp(ux, uy, uz);
            Shots.Add(new Shot { X = tx, Y = ty, Z = tz, Vx = ux / ul * T.GunSpeed, Vy = uy / ul * T.GunSpeed, Vz = uz / ul * T.GunSpeed, Dmg = T.GunDmg * p.DmgMul, Base = T.GunDmg, Team = 0, T = T.GunLife, Kind = ShotKind.Bullet, Src = src });
            p.Muzzle = .05f; AddHeat(p, T.GunHeat);
            Emit(Ev.Muzzle, tx, ty, tz, p.Idx);
        }

        // ----- hit path (GDD-D48) -----
        float HitEnemy(Enemy e, float b, Src src, float x, float y, float z)
        {
            if (e.Hp <= 0) return 0;
            if (e.Kind == EnemyKind.Bulwark && BulwarkBlocks(e, src, x, y)) return 0;
            var pl = src.By >= 0 && src.By < Players.Count ? Players[src.By] : null;
            float d = b;
            if (src.Kind == HitKind.Light || src.Kind == HitKind.Heavy || src.Kind == HitKind.Shoulder) d *= src.Pow > 0 ? src.Pow : (pl?.DmgMul ?? 1);
            if (src.Kind == HitKind.Heavy && src.Grade != Grade.None) d *= GradeMult(src.Grade);
            if (e.Stag > 0) d *= 1 + T.StaggerTaken;
            if (e.Armored && src.Resist > 0) d *= src.Resist;
            d = MathF.Floor(d + .5f);   // half up like JS Math.round
            if (src.Grade == Grade.Perfect && e.Frail) d = MathF.Max(d, MathF.Ceiling(e.Hp));   // a Scuttler dies to any Perfect
            if (src.By >= 0) { e.Cr = src.By; e.CrT = Tick; }
            e.LastSrc = src; e.HasSrc = true;
            Damage(e, d, x, y, z);
            if (src.Grade == Grade.Perfect && e.Hp > 0) { e.Stag = T.StaggerTime; FloatText(e.X, e.Y, e.Z + 1.6f, "STAGGER", Gold); }
            return d;
        }

        float HitMech(Mech q, float b, float x, float y, float z)
        {
            if (q.Hp <= 0) return 0;
            float d = MathF.Floor(b + .5f);
            q.Taken += MathF.Max(0, MathF.Min(d, q.Hp));
            q.Hp -= d; q.Flash = .08f; q.Calm = 0;
            FloatText(x, y, z + .3f, ((int)d).ToString(), Red);
            Emit(Ev.MechHit, q.X, q.Y, 1, q.Idx, (int)d);
            if (q.Hp <= 0) KillPlayer(q);
            return d;
        }

        void Damage(Enemy e, float dmg, float x, float y, float z)
        {
            if (e.Hp <= 0) return;
            e.Hp -= dmg; e.Flash = .08f;
            FloatText(x, y, z + .3f, ((int)dmg).ToString(), Gold);
            if (e.State == EState.Patrol) { e.State = EState.Engage; e.Lost = 0; }
            if (e.Hp <= 0) KillBot(e);
        }

        float GradeMult(Grade g) => g == Grade.Perfect ? T.MultPerfect : g == Grade.Good ? T.MultGood : T.MultMiss;

        int CreditOf(Enemy b)
        {
            if (b.HasSrc && b.LastSrc.Blast) return -1;   // blasts credit nobody (GDD-D48)
            if (b.HasSrc && b.LastSrc.By >= 0) return b.LastSrc.By;
            return b.Cr >= 0 && Tick - b.CrT <= T.CreditWindow * 60 ? b.Cr : -1;
        }

        void SetCombo(Mech p, int n)
        {
            int was = p.Combo; p.Combo = n; if (n == was) return;
            Emit(Ev.Combo, p.X, p.Y, 2, p.Idx, n);
        }

        void KillBot(Enemy b)
        {
            Run.Kills++;
            var src = b.LastSrc; int by = CreditOf(b); var pl = by >= 0 ? Players[by] : null;
            uint c = b.Kind == EnemyKind.Sniper ? 0x3FD6E8u : b.Kind == EnemyKind.Loader ? 0xB09634u : b.Kind == EnemyKind.Scuttler ? 0xD6A028u : b.Kind == EnemyKind.Bulwark ? 0x6E7886u : 0x8C4638u;
            float z0 = b.Kind == EnemyKind.Sniper ? b.Z : 0;
            Debris(b.X, b.Y, z0 + .5f, 7, c); Debris(b.X, b.Y, z0 + .5f, 7, 0x3C3E42);
            Sparks(b.X, b.Y, z0 + .6f, 18, 0xFFAA3C); Smoke(b.X, b.Y, z0 + .5f, 8, 0x5A5A5A);
            AddShake(b.Kind == EnemyKind.Bot || b.Kind == EnemyKind.Scuttler ? .1f : .25f);
            int n = b.Kind == EnemyKind.Sniper ? T.SniperScrap
                : b.Kind == EnemyKind.Scuttler ? T.ScuttlerScrapMin + (int)(Rnd() * (T.ScuttlerScrapMax - T.ScuttlerScrapMin + 1))   // draws like sim.js, so the seeded stream matches
                : b.Kind == EnemyKind.Bulwark ? T.BulwarkScrapMin + (int)(Rnd() * (T.BulwarkScrapMax - T.BulwarkScrapMin + 1))
                : b.Kind == EnemyKind.Loader ? T.LoaderScrapMin + (int)(Rnd() * (T.LoaderScrapMax - T.LoaderScrapMin + 1))
                : T.BotScrapMin + (int)(Rnd() * (T.BotScrapMax - T.BotScrapMin + 1));
            float mul = 1, pct = 0;
            if (src.Kind == HitKind.Heavy && src.Grade == Grade.Perfect && src.Pile) mul *= 2;   // killed by a Perfect pile-bunker hit
            if (pl != null) pct += Combo.ScrapBonus(rules, pl.Combo);
            if (src.Kind == HitKind.Collapse || src.Kind == HitKind.Hazard) pct += T.Demolition;
            n = (int)MathF.Round(n * mul * (1 + pct));
            if (pl != null)
            {
                if (Tick - pl.MkT <= T.MultiKillWindow * 60) pl.MkN++; else pl.MkN = 1;
                pl.MkT = Tick;
                if (pl.MkN >= 2) Emit(Ev.MultiKill, pl.X, pl.Y, 2.4f, by, pl.MkN);
            }
            Emit(Ev.Kill, b.X, b.Y, z0, (int)b.Kind, n);
            float sx = b.X, sy = b.Y, sz = .4f;
            if (b.Kind == EnemyKind.Sniper && b.Z > .05f) { var g = GroundNear(b.X, b.Y); sx = g[0]; sy = g[1]; sz = 1.5f; }
            if (b.Kind == EnemyKind.Sniper) Toast("Bounty sniper down", Hazard);
            for (int k = 0; k < n; k++) Scraps.Add(new Scrap { X = sx, Y = sy, Z = sz, Vx = (Rnd() - .5f) * 4, Vy = (Rnd() - .5f) * 4, Vz = 3 + Rnd() * 2, Spin = Rnd() * 6 });
            ZoneDeath(b);   // a Scuttler shot down blows up where it is
        }

        void KillPlayer(Mech p)
        {
            Debris(p.X, p.Y, .8f, 12, 0x4A4E56); Debris(p.X, p.Y, .8f, 12, p.Idx == 1 ? 0x3FD6E8u : 0xE0702Bu);
            Sparks(p.X, p.Y, 1, 26, 0xFFAA3C); Smoke(p.X, p.Y, 1, 12); AddShake(.6f);
            Toast(p.Idx == 0 ? "Mech destroyed" : "Partner destroyed", Red);
            bool any = false; foreach (var q in Players) if (q.Hp > 0) any = true;
            if (!any && State != MatchState.Dead)
            {
                State = MatchState.Dead;
                Emit(Ev.Outcome, 0, 0, 0, 0, Run.Scrap, 0, "Destroyed on wave " + Run.Wave + ". Match scrap lost: " + Run.Scrap);
            }
        }

        // ----- pile-bunker and the timing ring -----
        public float RingR(float t) => T.RingStart + (T.RingTarget - T.RingStart) * t / T.RingDuration;
        public Grade GradeRing(float t)
        {
            float e = MathF.Abs(RingR(t) - T.RingTarget) / T.RingStart;
            return e <= T.RingPerfect ? Grade.Perfect : e <= T.RingGood ? Grade.Good : Grade.Miss;
        }

        void KnockBot(Enemy b, float ux, float uy, float dist, bool breach)
        {
            float vx = -uy, vy = ux; int n = (int)MathF.Ceiling(dist / .25f);
            float[] zs = { .3f, 1.1f }; float[] os = { -.8f * b.R, 0, .8f * b.R };
            for (int k = 0; k < n; k++)
            {
                float nx = b.X + ux * .25f, ny = b.Y + uy * .25f; bool stop = false;
                foreach (float o in os)
                    foreach (float z in zs)
                    {
                        float ax = nx + ux * b.R + vx * o, ay = ny + uy * b.R + vy * o;
                        if (World.SolidAt(ax, ay, z) != 0)
                        {
                            if (breach) HitVoxel(ax, ay, z, T.PileLaunchDmg);
                            if (World.SolidAt(ax, ay, z) != 0) stop = true;
                        }
                    }
                if (stop) break;
                b.X = nx; b.Y = ny;
                if (b.Kind == EnemyKind.Scuttler && b.Hp > 0 && ScuttlerBump(b)) return;
            }
            Smoke(b.X, b.Y, .5f, 3, 0xC8C8C8);
        }

        void KnockMech(Mech b, float ux, float uy, float dist)
        {
            int n = (int)MathF.Ceiling(dist / .25f);
            for (int k = 0; k < n; k++)
            {
                float nx = b.X + ux * .25f, ny = b.Y + uy * .25f;
                if (World.SolidAt(nx + ux * b.R, ny + uy * b.R, .3f) != 0) break;
                b.X = nx; b.Y = ny;
            }
        }

        void FirePile(Mech p, Grade grade)
        {
            float m = GradeMult(grade), ca = MathF.Cos(p.Aim), sa = MathF.Sin(p.Aim); bool perfect = grade == Grade.Perfect;
            p.Atb = 0; p.Ring = -1; p.PileT = T.PileExt; p.PileRes = grade; p.ComboT = 0;
            if (perfect) SetCombo(p, Combo.AfterPerfect(rules, p.Combo)); else if (grade == Grade.Miss) SetCombo(p, 1);
            var src = new Src { By = p.Idx, Kind = HitKind.Heavy, Grade = grade, Pow = p.DmgMul, Pile = true };
            if (grade == Grade.Miss) p.Retract = T.PileRetract;
            FloatText(p.X, p.Y, 2.1f, perfect ? "PERFECT" : grade.ToString(), perfect ? Gold : grade == Grade.Good ? Green : Red);
            Emit(Ev.Grade, p.X + ca * T.PileReach, p.Y + sa * T.PileReach, 1, p.Idx, (int)grade);
            AddHeat(p, T.PileHeat);
            AddShake(perfect ? .3f : .12f);
            foreach (var b in Bots)
            {
                if (b.Hp <= 0 || b.Dropping || b.Z > .5f) continue;   // a roof sniper is out of reach
                float dx = b.X - p.X, dy = b.Y - p.Y, d = Hyp(dx, dy); if (d > T.PileReach + b.R) continue;
                float ang = MathF.Abs(MathF.Atan2(ca * dy - sa * dx, ca * dx + sa * dy));
                if (d > b.R && ang > T.PileCone + MathF.Atan2(b.R, d)) continue;
                HitEnemy(b, T.PileDmg, src, b.X, b.Y, .8f); Sparks(b.X, b.Y, .8f, perfect ? 16 : 8, 0xFFFFFF);
                float kn = grade == Grade.Perfect ? T.KnockPerfect : grade == Grade.Good ? T.KnockGood : 0;
                if (b.Hp > 0 && kn > 0) KnockBot(b, ca, sa, kn, perfect);
            }
            // voxels: rays at two heights; Perfect is wider and cores two cells deep
            var done = new HashSet<int>();
            float[] lat = perfect ? new[] { -.6f, -.3f, 0, .3f, .6f } : new[] { -.3f, 0, .3f };
            foreach (float o in lat)
                foreach (float z in new[] { .3f, 1.1f })
                {
                    int left = perfect ? 2 : 1;
                    for (float d = .5f; d <= T.PileReach + (perfect ? .5f : 0) && left > 0; d += .2f)
                    {
                        float x = p.X + ca * d - sa * o, y = p.Y + sa * d + ca * o;
                        if (World.SolidAt(x, y, z) == 0) continue;
                        int key = World.Vi((int)MathF.Floor(x), (int)MathF.Floor(y), (int)MathF.Floor(z));
                        if (!done.Add(key)) continue;
                        left--; HitVoxel(x, y, z, T.PileVoxDmg * m);
                    }
                }
        }

        void UpdatePile(Mech p, float dt, bool press)
        {
            p.PileT -= dt; p.Retract = MathF.Max(0, p.Retract - dt); p.Cue -= dt;
            if (p.Ring < 0)
            {
                p.Atb = Atb.Fill(rules, p.Atb, dt, p.AtbRate, p.Oc > 0, false, p.Combo);
                if (press)
                {
                    if (p.Over > 0 || p.Retract > 0 || !Atb.Ready(rules, p.Atb))
                    { if (p.Cue <= 0) { p.Cue = .6f; FloatText(p.X, p.Y, 1.9f, p.Retract > 0 ? "retracting" : "charging", Grey); } }
                    else p.Ring = 0;
                }
                return;
            }
            p.Ring += dt;
            if (p.Over > 0) { p.Ring = -1; p.Atb = 0; p.Retract = T.PileRetract; p.PileRes = Grade.Miss; p.ComboT = 0; SetCombo(p, 1); FloatText(p.X, p.Y, 2.1f, "Miss", Red); }
            else if (!p.RDown) FirePile(p, GradeRing(p.Ring));
            else if (RingR(p.Ring) < T.RingTarget - T.RingGood * T.RingStart) FirePile(p, Grade.Miss);   // the ring closed without a release
        }

        // ----- mortar (Q) -----
        void UpdateShoulder(Mech p, float dt, bool press)
        {
            p.Sq = MathF.Max(0, p.Sq - dt * p.AtbRate);
            if (!press) return;
            if (p.Sq > 0) { FloatText(p.X, p.Y, 1.9f, "recharging", Grey); return; }
            if (p.Over > 0) { FloatText(p.X, p.Y, 1.9f, "overheated", Red); return; }
            if (FireMortar(p)) p.Sq = T.MortarEvery;
        }

        bool FireMortar(Mech p)
        {
            float dx = p.Ax - p.X, dy = p.Ay - p.Y, dl = Hyp(dx, dy);
            if (dl < T.MortarMinR) { FloatText(p.X, p.Y, 1.9f, "too close", Grey); return false; }
            if (dl > T.MortarMaxR) { dx *= T.MortarMaxR / dl; dy *= T.MortarMaxR / dl; dl = T.MortarMaxR; }
            float ca = MathF.Cos(p.Aim), sa = MathF.Sin(p.Aim), g = T.Gravity, ft = T.MortarFlight * (.8f + .4f * dl / T.MortarMaxR);
            var src = new Src { By = p.Idx, Kind = HitKind.Shoulder, Pow = p.DmgMul };
            for (int k = 0; k < T.MortarShells; k++)
            {
                int side = k > 0 ? 1 : -1;
                float ox = p.X - ca * .15f + sa * side * .18f, oy = p.Y - sa * .15f - ca * side * .18f, oz = 1.7f;
                float tx = p.X + dx + (Rnd() - .5f) * T.MortarSpread, ty = p.Y + dy + (Rnd() - .5f) * T.MortarSpread, tz = p.Az > .7f ? p.Az : 0;
                Shots.Add(new Shot { X = ox, Y = oy, Z = oz, Vx = (tx - ox) / ft, Vy = (ty - oy) / ft, Vz = (tz - oz + .5f * g * ft * ft) / ft, Dmg = T.MortarDmg * p.DmgMul, Base = T.MortarDmg, Src = src, Team = 0, T = ft * 2 + 1, Kind = ShotKind.Mortar, Big = k > 0 });
                Smoke(ox, oy, oz, 3, 0xC8C8C8);
            }
            Sparks(p.X, p.Y, 1.8f, 8, 0xFFC878); AddShake(.12f); AddHeat(p, T.MortarHeat);
            Emit(Ev.Mortar, p.X, p.Y, 1.8f, p.Idx);
            return true;
        }

        // ----- voxels -----
        void HitVoxel(float fx, float fy, float fz, float dmg)
        {
            int x = (int)MathF.Floor(fx), y = (int)MathF.Floor(fy), z = (int)MathF.Floor(fz);
            if (!World.InB(x, y, z)) return;
            int i = World.Vi(x, y, z), m = World.Vox[i]; if (m == 0) return;
            World.Dmg[i] += dmg * T.Structural; World.Rev++;
            Sparks(fx, fy, fz, 3, World.Glows((Mat)m) ? 0x78F0FFu : 0xFFD278u);
            if (World.Dmg[i] >= World.MatHp[m]) RemoveVoxel(i, x, y, z);
        }

        void RemoveVoxel(int i, int x, int y, int z)
        {
            uint c = World.Color[i]; int ci = World.ChunkOf[i];
            World.Vox[i] = 0; World.Owner[i] = 0; World.Dmg[i] = 0; World.ChunkOf[i] = -1; World.Touch(i);
            if (z <= 1) { World.RebuildWalkAt(x, y); fieldsDirty = true; }
            Debris(x + .5f, y + .5f, z + .5f, 3, c);
            Smoke(x + .5f, y + .5f, z + .5f, 1, 0x8C8880);
            if (ci >= 0)
            {
                var ch = World.Chunks[ci]; ch.Count--;
                if (ch.Alive && ch.Count < T.ChunkBreakAt * ch.Init) BreakChunk(ch);
            }
        }

        void BreakChunk(Chunk c)
        {
            var st = World.Structures[c.Structure];
            c.Alive = false; int n = 0; float fx = 0, fy = 0, fz = 0;
            foreach (int i in c.Voxels)
            {
                if (World.Vox[i] == 0 || World.ChunkOf[i] != c.Id) continue;
                World.Coords(i, out int x, out int y, out int z);
                if (n % 2 == 0) Debris(x + .5f, y + .5f, z + .5f, 2, World.Color[i]);
                World.Vox[i] = 0; World.Owner[i] = 0; World.Dmg[i] = 0; World.ChunkOf[i] = -1; World.Touch(i);
                if (z <= 1) World.RebuildWalkAt(x, y);
                n++; fx += x; fy += y; fz += z;
            }
            c.Count = 0; World.SupportDirty = true; lastBreakBy = curBy; fieldsDirty = true;
            if (n > 0) { Sparks(fx / n + .5f, fy / n + .5f, fz / n + .5f, 10, 0xFFC878); Smoke(fx / n + .5f, fy / n + .5f, fz / n + .5f, 3, 0x8C8880); AddShake(.08f); }
            if (st.Kind == StructKind.Pillar && n > 0) Toast("Pillar cracked: what it holds is coming down", Hazard);
            // a container is one box: breaking any chunk of it destroys all of it
            if (st.Kind == StructKind.Container)
                foreach (var o in World.Chunks) if (o.Alive && o.Structure == c.Structure) BreakChunk(o);
        }

        void UpdateClusters(float dt)
        {
            Shake = MathF.Max(0, Shake - dt * 1.6f);
            var cl = World.Clusters;
            for (int ci = cl.Count - 1; ci >= 0; ci--)
            {
                var c = cl[ci]; c.T += dt;
                if (c.Creak > 0)
                {
                    c.Creak -= dt;
                    if (Rnd() < .6f) { var v = c.Voxels[(int)(Rnd() * c.Voxels.Length) % c.Voxels.Length]; Sparks(v.X + Rnd(), v.Y + Rnd(), v.Z, 1, 0xAAA08C); }
                    continue;
                }
                c.Vz -= T.Gravity * dt; float no = c.Off + c.Vz * dt; bool hit = false;
                foreach (var v in c.Voxels)
                {
                    float bz = v.Z + no;
                    if (bz < 0 || World.Get(v.X, v.Y, (int)MathF.Floor(bz)) != 0) { hit = true; break; }
                }
                if (hit) { Land(c, (int)MathF.Floor(no) + 1); cl.RemoveAt(ci); }
                else c.Off = no;
            }
        }

        void Land(Cluster c, int L)
        {
            AddShake(.25f + c.Voxels.Length / 150f);
            var src = new Src { By = c.By, Kind = HitKind.Collapse };
            int crushed = 0;
            foreach (var e in Bots)
                if (e.Hp > 0 && !e.Dropping && !(e.Kind == EnemyKind.Sniper && e.Z > .05f) && c.Foot.Contains((int)MathF.Floor(e.X) + (int)MathF.Floor(e.Y) * World.W))
                { HitEnemy(e, T.CollapseBotDmg, src, e.X, e.Y, 1); if (e.Hp <= 0) crushed++; }
            foreach (var q in Players)
                if (q.Hp > 0 && c.Foot.Contains((int)MathF.Floor(q.X) + (int)MathF.Floor(q.Y) * World.W)) HitMech(q, T.CollapsePlayerDmg, q.X, q.Y, 1);
            if (crushed > 0) FloatText(c.Voxels[0].X, c.Voxels[0].Y, 3, crushed > 1 ? "CRUSHED x" + crushed : "CRUSHED", Hazard);
            var occupied = new HashSet<int>();
            foreach (var e in Bots) if (e.Hp > 0) Occupy(occupied, e.X, e.Y, e.R);
            foreach (var e in Players) if (e.Hp > 0) Occupy(occupied, e.X, e.Y, e.R);
            var rubble = World.AddStructure(StructKind.Rubble, World.Rgb(104, 100, 94), true);
            var vs = (ClusterVoxel[])c.Voxels.Clone();
            Array.Sort(vs, (a, b) => a.Z.CompareTo(b.Z));
            foreach (var v in vs)
            {
                int z = v.Z + L;
                if (z <= 1 && !occupied.Contains(v.X + v.Y * World.W) && World.InB(v.X, v.Y, z) && World.Get(v.X, v.Y, z) == 0 && (z == 0 || World.Get(v.X, v.Y, z - 1) != 0) && World.Hash(v.X, v.Y, z + 50) < T.RubbleKeep)
                    World.Set(v.X, v.Y, z, Mat.Rubble, rubble, World.Shade(v.Color, .7f));
                else if (Rnd() < .25f) Debris(v.X + .5f, v.Y + .5f, Math.Max(0, z) + .5f, 1, v.Color);
                if (Rnd() < .08f) Smoke(v.X + .5f, v.Y + .5f, Math.Max(0, z) + .3f, 1, 0x968C7D);
            }
            var mid = vs[vs.Length / 2];
            int n = T.CollapseScrapMin + (int)(Rnd() * (T.CollapseScrapMax - T.CollapseScrapMin + 1));
            for (int k = 0; k < n && vs.Length > 6; k++) Scraps.Add(new Scrap { X = mid.X + .5f, Y = mid.Y + .5f, Z = .6f, Vx = (Rnd() - .5f) * 5, Vy = (Rnd() - .5f) * 5, Vz = 3 + Rnd() * 2, Spin = Rnd() * 6 });
            foreach (int f in c.Foot) World.RebuildWalkAt(f % World.W, f / World.W);
            fieldsDirty = true;
            Emit(Ev.ClusterLand, mid.X + .5f, mid.Y + .5f, 0, c.Id, vs.Length);
            if (vs.Length > 30) Toast("Collapse!", Hazard);
        }

        void Occupy(HashSet<int> o, float x, float y, float r)
        {
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) o.Add((int)MathF.Floor(x + dx * r) + (int)MathF.Floor(y + dy * r) * World.W);
        }

        // ----- movement helpers shared by mechs and enemies -----
        void Collide(float r, ref float x, ref float y, ref float vx, ref float vy)
        {
            for (int it = 0; it < 2; it++)
            {
                int x0 = (int)MathF.Floor(x - r), x1 = (int)MathF.Floor(x + r), y0 = (int)MathF.Floor(y - r), y1 = (int)MathF.Floor(y + r);
                for (int cy = y0; cy <= y1; cy++)
                    for (int cx = x0; cx <= x1; cx++)
                    {
                        if (!World.BlockedCell(cx, cy)) continue;
                        float qx = MathF.Max(cx, MathF.Min(x, cx + 1)), qy = MathF.Max(cy, MathF.Min(y, cy + 1)), dx = x - qx, dy = y - qy, d2 = dx * dx + dy * dy;
                        if (d2 < r * r)
                        {
                            if (d2 > 1e-8f)
                            {
                                float d = MathF.Sqrt(d2), pp = (r - d) / d; x += dx * pp; y += dy * pp;
                                float vn = (vx * dx + vy * dy) / d; if (vn < 0) { vx -= vn * dx / d; vy -= vn * dy / d; }
                            }
                            else x += (x - (cx + .5f)) > 0 ? .05f : -.05f;
                        }
                    }
            }
        }

        static void Separate(ref float ax, ref float ay, float ar, ref float bx, ref float by, float br)
        {
            float dx = bx - ax, dy = by - ay, d = Hyp(dx, dy), m = ar + br;
            if (d > 0 && d < m) { float p = (m - d) / 2 / d; ax -= dx * p; ay -= dy * p; bx += dx * p; by += dy * p; }
        }

        bool Los(float ax, float ay, float bx, float by, float z)
        {
            float dx = bx - ax, dy = by - ay, d = Hyp(dx, dy); int n = (int)MathF.Ceiling(d / .25f);
            for (int k = 1; k < n; k++) { float t = (float)k / n; if (World.SolidAt(ax + dx * t, ay + dy * t, z) != 0) return false; }
            return true;
        }

        bool Los3(float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = bx - ax, dy = by - ay, dz = bz - az; int n = (int)MathF.Ceiling(Hyp(dx, dy, dz) / .25f);
            for (int k = 1; k < n; k++) { float t = (float)k / n; if (World.SolidAt(ax + dx * t, ay + dy * t, az + dz * t) != 0) return false; }
            return true;
        }

        float[] FlowField(float tx, float ty, float[] o)
        {
            int W = World.W, D = World.D;
            o ??= new float[W * D];
            for (int i = 0; i < o.Length; i++) o[i] = 1e9f;
            int ix = (int)MathF.Floor(tx), iy = (int)MathF.Floor(ty);
            if (World.BlockedCell(ix, iy)) return o;
            var q = new List<int> { ix + iy * W }; o[q[0]] = 0;
            for (int head = 0; head < q.Count; head++)
            {
                int c = q[head], cx = c % W, cy = c / W; float cd = o[c];
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + N8[k, 0], ny = cy + N8[k, 1]; if (World.BlockedCell(nx, ny)) continue;
                    if (k > 3 && (World.BlockedCell(cx + N8[k, 0], cy) || World.BlockedCell(cx, cy + N8[k, 1]))) continue;
                    float nd = cd + (k > 3 ? 1.414f : 1); int ni = nx + ny * W;
                    if (nd < o[ni]) { o[ni] = nd; q.Add(ni); }
                }
            }
            return o;
        }

        float[] StepToward(float[] field, float x, float y)
        {
            int W = World.W, cx = (int)MathF.Floor(x), cy = (int)MathF.Floor(y);
            if (field == null || cx < 0 || cy < 0 || cx >= W || cy >= World.D) return new[] { x, y };
            float best = field[cx + cy * W]; int bx = cx, by = cy;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + N8[k, 0], ny = cy + N8[k, 1]; if (World.BlockedCell(nx, ny)) continue;
                if (k > 3 && (World.BlockedCell(cx + N8[k, 0], cy) || World.BlockedCell(cx, cy + N8[k, 1]))) continue;
                float v = field[nx + ny * W]; if (v < best) { best = v; bx = nx; by = ny; }
            }
            return new[] { bx + .5f, by + .5f };
        }

        int GroundZ(float x, float y, float z)
        {
            for (int k = (int)MathF.Floor(z - .01f); k >= 0; k--) if (World.Get((int)MathF.Floor(x), (int)MathF.Floor(y), k) != 0) return k + 1;
            return 0;
        }

        float[] GroundNear(float x, float y)
        {
            for (int r = 0; r < 8; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int cx = (int)MathF.Floor(x) + dx, cy = (int)MathF.Floor(y) + dy;
                        if (!World.BlockedCell(cx, cy)) return new[] { cx + .5f, cy + .5f };
                    }
            return new[] { x, y };
        }

        Mech NearestPlayer(float x, float y)
        {
            Mech best = null; float bd = 1e9f;
            foreach (var q in Players) { if (q.Hp <= 0) continue; float d = Hyp(q.X - x, q.Y - y); if (d < bd) { bd = d; best = q; } }
            return best ?? Players[0];
        }

        // ----- enemies -----
        float[] PickSpawn()
        {
            for (int t = 0; t < 40; t++)
            {
                var c = spawnCells[(int)(Rnd() * spawnCells.Count) % spawnCells.Count]; bool far = true;
                foreach (var q in Players) if (q.Hp > 0 && Hyp(c[0] - q.X, c[1] - q.Y) <= 10) far = false;
                if (far) return c;
            }
            return spawnCells[0];
        }

        Enemy NewBot()
        {
            var c = PickSpawn();
            return new Enemy
            {
                Id = ++nextId, Kind = EnemyKind.Bot, X = c[0], Y = c[1], Z = T.DropHeight, Dropping = true, R = T.BotRadius, H = T.BotHeight,
                Hp = T.BotHp, MaxHp = T.BotHp, Head = Rnd() * 6.28f, Aim = Rnd() * 6.28f, State = EState.Patrol, Cd = 1 + Rnd(), Strafe = Rnd() < .5f ? 1 : -1
            };
        }

        Enemy NewLoader()
        {
            var c = PickSpawn(); var a = spawnCells[(int)(Rnd() * spawnCells.Count) % spawnCells.Count]; var d = spawnCells[(int)(Rnd() * spawnCells.Count) % spawnCells.Count];
            return new Enemy
            {
                Id = ++nextId, Kind = EnemyKind.Loader, Armored = true, X = c[0], Y = c[1], Z = T.DropHeight, Dropping = true, R = T.LoaderRadius, H = T.LoaderHeight,
                Hp = T.LoaderHp, MaxHp = T.LoaderHp, Head = Rnd() * 6.28f, State = EState.Patrol, Route = new[] { a, d }, Cx = 1
            };
        }

        // ----- phase 4 zone enemies (GDD-D40): Scuttler packs and the Bulwark. Blasts credit nobody (GDD-D48). -----
        Enemy NewUnit(EnemyKind kind, float x, float y, bool drop)
        {
            bool scut = kind == EnemyKind.Scuttler;
            float hp = scut ? T.ScuttlerHp : T.BulwarkHp, a = Rnd() * 6.283f;
            var b = new Enemy
            {
                Id = ++nextId, Kind = kind, X = x, Y = y, Z = drop ? T.DropHeight : 0, Dropping = drop,
                R = scut ? T.ScuttlerRadius : T.BulwarkRadius, H = scut ? T.ScuttlerHeight : T.BulwarkHeight,
                Hp = hp, MaxHp = hp, Head = a, Aim = a, State = EState.Patrol
            };
            if (scut) { b.Frail = true; b.NoPods = true; }
            else
            {
                b.Armored = true; b.ShieldEnd = 0; b.BashT = 0;
                b.Route = new[] { spawnCells[(int)(Rnd() * spawnCells.Count) % spawnCells.Count], spawnCells[(int)(Rnd() * spawnCells.Count) % spawnCells.Count] }; b.Ri = 0;
            }
            return b;
        }

        // Queue entries this phase adds: a pack lands together, a Bulwark drops alone. Unity has no zones, so PickSpawn.
        void SpawnZone(EnemyKind kind)
        {
            var c = PickSpawn();
            if (kind == EnemyKind.Pack)
            {
                for (int k = 0; k < T.ScuttlerPack; k++)
                {
                    float a = (float)k / T.ScuttlerPack * 6.283f + Rnd() * .5f;
                    var g = GroundNear(c[0] + MathF.Cos(a) * T.ScuttlerSpread, c[1] + MathF.Sin(a) * T.ScuttlerSpread);
                    Bots.Add(NewUnit(EnemyKind.Scuttler, g[0], g[1], true));
                }
            }
            else Bots.Add(NewUnit(EnemyKind.Bulwark, c[0], c[1], true));
        }

        // Zone threats swap wave n's slots, then the queue is sorted into the GDD's drop order (stable).
        void ZoneSlots(List<EnemyKind> q, int n)
        {
            foreach (var Z in T.ZoneThreats)
            {
                if (Array.IndexOf(Z.Waves, n) < 0) continue;
                int took = 0;
                for (int i = q.Count - 1; i >= 0 && took < Z.N; i--) if (q[i] == Z.Take) { q.RemoveAt(i); took++; }
                if (took == 0) continue;
                for (int k = 0; k < Math.Max(1, Z.Give); k++) q.Add(Z.Enemy);
            }
            var tagged = new List<(EnemyKind k, int j)>();
            for (int j = 0; j < q.Count; j++) tagged.Add((q[j], j));
            tagged.Sort((a, b) => { int r = Tune.DropRank(a.k).CompareTo(Tune.DropRank(b.k)); return r != 0 ? r : a.j.CompareTo(b.j); });
            for (int j = 0; j < q.Count; j++) q[j] = tagged[j].k;
        }

        // Shared movement: turn toward the goal at `turn` rad/s, drive forward as far as the heading allows.
        void ZoneMove(Enemy b, float[] goal, float want, float turn, float dt)
        {
            float gl = goal != null ? Hyp(goal[0] - b.X, goal[1] - b.Y) : 0;
            if (gl > .05f)
            {
                float th = MathF.Atan2(goal[1] - b.Y, goal[0] - b.X); b.Head = AngTo(b.Head, th, turn, dt);
                float fw = MathF.Max(0, MathF.Cos(MathF.Atan2(MathF.Sin(th - b.Head), MathF.Cos(th - b.Head))));
                b.Vx = MathF.Cos(b.Head) * want * fw; b.Vy = MathF.Sin(b.Head) * want * fw;
            }
            else { b.Vx *= .8f; b.Vy *= .8f; }
            b.X += b.Vx * dt; b.Y += b.Vy * dt; b.Step += Hyp(b.Vx, b.Vy) * dt * 3;
        }

        float[] Wander(Enemy b)
        {
            if (b.Wp == null || Hyp(b.Wp[0] - b.X, b.Wp[1] - b.Y) < .6f) { b.Wp = spawnCells[(int)(Rnd() * spawnCells.Count) % spawnCells.Count]; b.WpField = FlowField(b.Wp[0], b.Wp[1], b.WpField); }
            return StepToward(b.WpField, b.X, b.Y);
        }

        // Scuttler: runs straight at the nearest mech, flashes 0.4 s within 1.2 m, then blows up. Shot down, it blows up where it
        // is; knocked into another enemy, it blows up on contact. The blast (10 within 1.5 m to mechs and enemies alike, a
        // one-voxel chip) credits nobody.
        void ScuttlerAI(Enemy b, float dt)
        {
            var p = NearestPlayer(b.X, b.Y); bool alive = p.Hp > 0; float dist = alive ? Hyp(p.X - b.X, p.Y - b.Y) : 99; float[] goal = null; float want = 0;
            if (b.State == EState.Flash)
            {
                if ((b.T -= dt) <= 0) { ScuttlerBlast(b); return; }
                ZoneMove(b, null, 0, T.ScuttlerTurn, dt); return;
            }
            if (b.State == EState.Patrol)
            {
                if (alive && dist < T.ScuttlerSight && Los(b.X, b.Y, p.X, p.Y, T.ScuttlerLos)) b.State = EState.Engage;
                else { goal = Wander(b); want = T.ScuttlerSpeed * .5f; }
            }
            if (b.State == EState.Engage)
            {
                if (!alive) { b.State = EState.Patrol; b.Wp = null; }
                else if (dist < T.ScuttlerTrigger) { b.State = EState.Flash; b.T = T.ScuttlerFlash; Sparks(b.X, b.Y, .5f, 6, 0xFFE678); FloatText(b.X, b.Y, 1.1f, "!", 0xFFB84A); }
                else { goal = dist < 3 && Los(b.X, b.Y, p.X, p.Y, T.ScuttlerLos) ? new[] { p.X, p.Y } : StepToward(p.Field, b.X, b.Y); want = T.ScuttlerSpeed; }
            }
            ZoneMove(b, goal, want, T.ScuttlerTurn, dt); b.Aim = b.Head;
        }

        void ScuttlerBlast(Enemy b)   // self-destruct: no kill, no scrap
        {
            if (b.Blown) return;
            b.Blown = true; b.Hp = 0; EnemyBlast(b.X, b.Y, b);
        }

        bool ScuttlerBump(Enemy b)
        {
            foreach (var e in Bots)
            {
                if (e == b || e.Hp <= 0 || e.Dropping || (e.Kind == EnemyKind.Sniper && e.Z > .05f)) continue;
                if (Hyp(e.X - b.X, e.Y - b.Y) < b.R + e.R + .05f) { ScuttlerBlast(b); return true; }
            }
            return false;
        }

        void EnemyBlast(float x, float y, Enemy from)
        {
            var src = new Src { By = -1, Kind = HitKind.Hazard, Blast = true };
            Sparks(x, y, .4f, 22, 0xFFBE3C); Smoke(x, y, .4f, 6, 0x968C78); AddShake(.12f);
            foreach (var q in Players) if (q.Hp > 0 && Hyp(q.X - x, q.Y - y) <= T.ScuttlerBlast) HitMech(q, T.ScuttlerDmg, q.X, q.Y, 1);
            foreach (var e in Bots.ToArray())
                if (e != from && e.Hp > 0 && !e.Dropping && !(e.Kind == EnemyKind.Sniper && e.Z > .05f) && Hyp(e.X - x, e.Y - y) <= T.ScuttlerBlast) HitEnemy(e, T.ScuttlerDmg, src, x, y, .5f);
            // the one-voxel chip: the nearest voxel the blast reaches
            int bx = 0, by = 0, bz = 0; float bd = 1e9f; bool found = false; int cx = (int)MathF.Floor(x), cy = (int)MathF.Floor(y);
            for (int z = 0; z < 2; z++)
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int vx = cx + dx, vy = cy + dy; if (World.Get(vx, vy, z) == 0) continue;
                        float d = Hyp(vx + .5f - x, vy + .5f - y, z + .5f - .3f);
                        if (d <= T.ScuttlerBlast && d < bd) { bd = d; bx = vx; by = vy; bz = z; found = true; }
                    }
            if (found) { int sv = curBy; curBy = -1; HitVoxel(bx + .5f, by + .5f, bz + .5f, T.ScuttlerHole); curBy = sv; }
        }

        // After KillBot's kill: a Scuttler blows up.
        void ZoneDeath(Enemy b)
        {
            if (b.Kind == EnemyKind.Scuttler && !b.Blown) { b.Blown = true; EnemyBlast(b.X, b.Y, b); }
        }

        // Bulwark: a loader with a riot shield facing its walk. The shield blocks every hit within 60 degrees of its front
        // except collapses and non-blast hazards. A Perfect into the shield breaks it for 5 s, and its damage and stagger go through.
        bool ShieldDown(Enemy b) => b.ShieldEnd > Tick;

        bool BulwarkBlocks(Enemy b, Src src, float x, float y)
        {
            if (ShieldDown(b) || b.Dropping) return false;
            // TODO when the rail ports: sim.js 2099 also lets the rail slug (src.w == "rail") through the shield
            if (src.Kind == HitKind.Collapse || (src.Kind == HitKind.Hazard && !src.Blast)) return false;
            float dx = x - b.X, dy = y - b.Y;
            if (Hyp(dx, dy) < .15f)   // a hit on its centre: from the attacker's side
            {
                if (src.By < 0 || src.By >= Players.Count) return false;
                var q = Players[src.By]; dx = q.X - b.X; dy = q.Y - b.Y;
            }
            float a = MathF.Atan2(dy, dx), off = MathF.Abs(MathF.Atan2(MathF.Sin(a - b.Head), MathF.Cos(a - b.Head)));
            if (off > T.BulwarkArc * MathF.PI / 180) return false;
            float fx = b.X + MathF.Cos(b.Head) * .7f, fy = b.Y + MathF.Sin(b.Head) * .7f;
            if (src.Grade == Grade.Perfect)
            {
                b.ShieldEnd = Tick + (int)MathF.Round(T.BulwarkBroken * 60);
                FloatText(b.X, b.Y, 1.9f, "SHIELD BROKEN", Gold); Sparks(fx, fy, .9f, 16, 0xC8DCFF);
                return false;
            }
            Sparks(fx, fy, .9f, 5, 0xC8DCFF);
            if (Tick - b.BlockCue > 20) { b.BlockCue = Tick; FloatText(b.X, b.Y, 1.7f, "BLOCKED", Grey); }
            return true;
        }

        void BulwarkAI(Enemy b, float dt)
        {
            var p = NearestPlayer(b.X, b.Y); bool alive = p.Hp > 0; float dist = alive ? Hyp(p.X - b.X, p.Y - b.Y) : 99; float[] goal = null; float want = 0;
            if (b.BashT > 0) b.BashT -= dt;
            b.Cd -= dt;
            bool sees = alive && dist < T.BulwarkSight && Los(b.X, b.Y, p.X, p.Y, T.BulwarkLos);
            if (b.State == EState.Patrol)
            {
                if (sees) { b.State = EState.Engage; b.Lost = 0; }
                else
                {
                    if (b.Wp == null || Hyp(b.Wp[0] - b.X, b.Wp[1] - b.Y) < .8f) { b.Ri = 1 - b.Ri; b.Wp = b.Route[b.Ri]; b.WpField = FlowField(b.Wp[0], b.Wp[1], b.WpField); }
                    goal = StepToward(b.WpField, b.X, b.Y); want = T.BulwarkSpeed * T.BulwarkPatrol;
                }
            }
            if (b.State == EState.Engage)
            {
                b.Lost = sees ? 0 : b.Lost + dt;
                if (!alive || b.Lost > 3) { b.State = EState.Patrol; b.Wp = null; }
                else
                {
                    float ta = MathF.Atan2(p.Y - b.Y, p.X - b.X), off = MathF.Abs(MathF.Atan2(MathF.Sin(ta - b.Head), MathF.Cos(ta - b.Head)));
                    if (sees && dist <= T.BulwarkBash && b.Cd <= 0 && off <= T.BulwarkArc * MathF.PI / 180)
                    {
                        float ux = (p.X - b.X) / dist, uy = (p.Y - b.Y) / dist;
                        HitMech(p, T.BulwarkBashDmg, p.X, p.Y, 1); KnockMech(p, ux, uy, T.BulwarkShove);
                        b.Cd = T.BulwarkBashEvery; b.BashT = .3f; Sparks(p.X, p.Y, 1, 12, 0xC8DCFF); AddShake(.3f);
                    }
                    if (dist > b.R + p.R + .5f) { goal = sees && dist < 3 ? new[] { p.X, p.Y } : StepToward(p.Field, b.X, b.Y); want = T.BulwarkSpeed; }
                    else b.Head = AngTo(b.Head, ta, T.BulwarkTurn, dt);   // up close it only turns, slowly: the flanker's window
                }
            }
            ZoneMove(b, goal, want, T.BulwarkTurn, dt); b.Aim = b.Head;
        }

        List<float[]> Perches()
        {
            var a = new List<float[]>();
            for (int y = 1; y < World.D - 1; y++)
                for (int x = 1; x < World.W - 1; x++)
                    for (int z = World.H - 1; z >= 1; z--)
                    {
                        int m = World.Get(x, y, z); if (m == 0) continue;
                        if ((m == (int)Mat.Roof || m == (int)Mat.Deck) && (World.Get(x - 1, y, z) == 0 || World.Get(x + 1, y, z) == 0 || World.Get(x, y - 1, z) == 0 || World.Get(x, y + 1, z) == 0) && World.Get(x, y, z + 1) == 0)
                            a.Add(new[] { x + .5f, y + .5f, z + 1f });
                        break;
                    }
            return a;
        }

        float[] PickPerch(float cx, float cy, float minD, float maxD)
        {
            var pl = NearestPlayer(cx, cy); var a = new List<float[]>();
            foreach (var c in Perches()) { float d = Hyp(c[0] - cx, c[1] - cy); if (d >= minD && d <= maxD && Hyp(c[0] - pl.X, c[1] - pl.Y) >= T.PerchMin * .5f) a.Add(c); }
            var see = a.FindAll(c => Los3(c[0], c[1], c[2] + .8f, pl.X, pl.Y, .9f));
            var pool = see.Count > 0 ? see : a;
            return pool.Count > 0 ? pool[(int)(Rnd() * pool.Count) % pool.Count] : null;
        }

        Enemy NewSniper()
        {
            var A = NearestPlayer(MapGen.W / 2f, MapGen.D / 2f);
            var c = PickPerch(A.X, A.Y, T.PerchMin, 16) ?? PickPerch(A.X, A.Y, 0, 99) ?? new[] { spawnCells[0][0], spawnCells[0][1], 0f };
            return new Enemy
            {
                Id = ++nextId, Kind = EnemyKind.Sniper, X = c[0], Y = c[1], Z = c[2], R = T.SniperRadius, H = T.SniperHeight, Hp = T.SniperHp, MaxHp = T.SniperHp,
                State = EState.Perch, Cd = 1.2f, JumpCd = T.SniperJumpMin + Rnd() * (T.SniperJumpMax - T.SniperJumpMin)
            };
        }

        void UpdateBot(Enemy b, float dt)
        {
            var p = NearestPlayer(b.X, b.Y);
            b.Flash -= dt; if (b.Slow > 0) b.Slow -= dt;
            if (b.Stag > 0)
            {
                b.Stag = MathF.Max(0, b.Stag - dt);
                if (!b.Dropping && b.State != EState.Fall && b.State != EState.Jump)
                {
                    b.Vx = b.Vy = 0; b.Tell = 0;
                    if (b.State == EState.Tell || b.State == EState.Charge) { b.State = EState.Recover; b.T = T.LoaderRecover; b.Cd = T.LoaderCooldown; }
                    if (b.Stun > 0) b.Stun = MathF.Max(0, b.Stun - dt);
                    return;
                }
            }
            if (b.Kind == EnemyKind.Sniper) { UpdateSniper(b, dt); return; }
            if (b.Dropping)
            {
                b.Vz -= 30 * dt; b.Z += b.Vz * dt;
                if (b.Z <= 0)
                {
                    b.Z = 0; b.Dropping = false; Smoke(b.X, b.Y, .1f, 10, 0x968C78); Sparks(b.X, b.Y, .2f, 8, 0xFFC878); Emit(Ev.Landed, b.X, b.Y, 0, b.Id);
                    foreach (var q in Players) if (q.Hp > 0 && Hyp(q.X - b.X, q.Y - b.Y) < 1.2f) HitMech(q, 10, q.X, q.Y, 1);
                }
                return;
            }
            if (b.Kind == EnemyKind.Scuttler) { ScuttlerAI(b, dt); return; }
            if (b.Kind == EnemyKind.Bulwark) { BulwarkAI(b, dt); return; }
            bool alive = p.Hp > 0; float dist = alive ? Hyp(p.X - b.X, p.Y - b.Y) : 99;
            bool sees = alive && dist < T.BotSight && Los(b.X, b.Y, p.X, p.Y, .8f);
            float[] goal = null; float want = 0;
            if (b.Kind == EnemyKind.Loader) { goal = LoaderAI(b, dt, alive, dist, sees, out want); }
            else if (b.State == EState.Patrol || b.State == EState.Engage) { var pd = PodFor(b); if (pd != null) { b.State = EState.SeekPod; b.Pod = pd; } }
            if (b.State == EState.SeekPod)
            {
                if (!Pods.Contains(b.Pod)) { b.State = sees ? EState.Engage : EState.Patrol; b.Lost = 0; b.Wp = null; b.Pod = null; }
                else { goal = StepToward(b.Pod.Field, b.X, b.Y); want = T.BotSpeed * 1.1f; b.Aim = AngTo(b.Aim, MathF.Atan2(goal[1] - b.Y, goal[0] - b.X), T.BotTurretTurn, dt); }
            }
            if (b.Kind == EnemyKind.Bot && b.State == EState.Patrol)
            {
                if (sees) { b.State = EState.Engage; b.Lost = 0; }
                if (b.Wp == null || Hyp(b.Wp[0] - b.X, b.Wp[1] - b.Y) < .6f) { b.Wp = spawnCells[(int)(Rnd() * spawnCells.Count) % spawnCells.Count]; b.WpField = FlowField(b.Wp[0], b.Wp[1], b.WpField); }
                goal = StepToward(b.WpField, b.X, b.Y); want = T.BotSpeed * .55f;
                b.Aim = AngTo(b.Aim, b.Head, T.BotTurretTurn, dt);
            }
            if (b.Kind == EnemyKind.Bot && b.State == EState.Engage)
            {
                b.Lost = sees ? 0 : b.Lost + dt;
                if (!alive || b.Lost > 3) { b.State = EState.Patrol; b.Wp = null; }
                else if (!sees || dist > T.BotRange) { goal = StepToward(p.Field, b.X, b.Y); want = T.BotSpeed; }
                else
                {
                    b.StrafeT -= dt; if (b.StrafeT <= 0) { b.StrafeT = 1.5f + Rnd() * 2; b.Strafe *= -1; }
                    float ux = (p.X - b.X) / dist, uy = (p.Y - b.Y) / dist, back = dist < T.BotRange * .55f ? -1 : 0;
                    goal = new[] { b.X - uy * b.Strafe + ux * back, b.Y + ux * b.Strafe + uy * back }; want = T.BotSpeed * .6f;
                }
                if (alive)
                {
                    float ta = MathF.Atan2(p.Y - b.Y, p.X - b.X); b.Aim = AngTo(b.Aim, ta, T.BotTurretTurn, dt);
                    b.Cd -= dt;
                    if (sees && b.Cd <= 0 && MathF.Abs(MathF.Atan2(MathF.Sin(ta - b.Aim), MathF.Cos(ta - b.Aim))) < .15f)
                    {
                        b.Cd = T.BotFireEvery * (.85f + Rnd() * .3f);
                        float ox = b.X + MathF.Cos(b.Aim) * .55f, oy = b.Y + MathF.Sin(b.Aim) * .55f, oz = .72f, dx = p.X - ox, dy = p.Y - oy, dz = .9f - oz, d = Hyp(dx, dy, dz);
                        Shots.Add(new Shot { X = ox, Y = oy, Z = oz, Vx = dx / d * T.BotShotSpeed, Vy = dy / d * T.BotShotSpeed, Vz = dz / d * T.BotShotSpeed, Dmg = T.BotShotDmg, Team = 1, T = 2, Kind = ShotKind.Orb });
                        Sparks(ox, oy, oz, 3, 0xFF5A4A);
                    }
                }
            }
            if (goal != null)
            {
                float gx = goal[0] - b.X, gy = goal[1] - b.Y, gl = Hyp(gx, gy);
                if (gl > .05f)
                {
                    float th = MathF.Atan2(gy, gx); b.Head = AngTo(b.Head, th, 5, dt);
                    float fw = MathF.Max(0, MathF.Cos(MathF.Atan2(MathF.Sin(th - b.Head), MathF.Cos(th - b.Head))));
                    b.Vx = MathF.Cos(b.Head) * want * fw; b.Vy = MathF.Sin(b.Head) * want * fw;
                }
                else { b.Vx *= .8f; b.Vy *= .8f; }
            }
            b.X += b.Vx * dt; b.Y += b.Vy * dt; b.Step += Hyp(b.Vx, b.Vy) * dt * 3;
        }

        // Heavy loader: hauls between two waypoints; in sight it closes in, telegraphs, then rams in a straight line.
        float[] LoaderAI(Enemy b, float dt, bool alive, float dist, bool sees, out float want)
        {
            var p = NearestPlayer(b.X, b.Y); want = 0;
            b.Cd -= dt;
            if (b.State == EState.Tell)
            {
                b.Vx = b.Vy = 0; b.Head = AngTo(b.Head, MathF.Atan2(b.Cy, b.Cx), 12, dt);
                if ((b.T -= dt) <= 0) { b.State = EState.Charge; b.T = T.LoaderCharge; b.Hit = false; }
                return null;
            }
            if (b.State == EState.Charge)
            {
                b.Vx = b.Cx * T.LoaderChargeSpeed; b.Vy = b.Cy * T.LoaderChargeSpeed; b.Head = MathF.Atan2(b.Cy, b.Cx); Ram(b);
                if (!b.Hit && alive && Hyp(p.X - b.X, p.Y - b.Y) < b.R + p.R + .05f)
                {
                    b.Hit = true; HitMech(p, T.LoaderDmg, p.X, p.Y, 1); KnockMech(p, b.Cx, b.Cy, T.LoaderShove);
                    Sparks(p.X, p.Y, .9f, 14, 0xFFC85A); AddShake(.4f);
                }
                if (b.Hit || (b.T -= dt) <= 0) { b.State = EState.Recover; b.T = T.LoaderRecover; b.Cd = T.LoaderCooldown; }
                return null;
            }
            if (b.State == EState.Recover) { b.Vx = b.Vy = 0; if ((b.T -= dt) <= 0) b.State = EState.Engage; return null; }
            if (b.State == EState.Patrol)
            {
                if (sees) { b.State = EState.Engage; b.Lost = 0; }
                else
                {
                    if (b.Wp == null || Hyp(b.Wp[0] - b.X, b.Wp[1] - b.Y) < .8f) { b.Ri = 1 - b.Ri; b.Wp = b.Route[b.Ri]; b.WpField = FlowField(b.Wp[0], b.Wp[1], b.WpField); }
                    want = T.LoaderSpeed * T.LoaderPatrol; return StepToward(b.WpField, b.X, b.Y);
                }
            }
            b.Lost = sees ? 0 : b.Lost + dt;
            if (!alive || b.Lost > 3) { b.State = EState.Patrol; b.Wp = null; return null; }
            if (sees && dist < T.LoaderEngage && b.Cd <= 0) { b.State = EState.Tell; b.T = T.LoaderTell; b.Cx = (p.X - b.X) / dist; b.Cy = (p.Y - b.Y) / dist; return null; }
            want = T.LoaderSpeed; return StepToward(p.Field, b.X, b.Y);
        }

        // Barriers, containers, windows and canvas in front of a charging loader are plowed through.
        void Ram(Enemy b)
        {
            float sx = -b.Cy, sy = b.Cx;
            foreach (float o in new[] { -.5f, 0, .5f })
            {
                float ax = b.X + b.Cx * (b.R + .25f) + sx * o * b.R, ay = b.Y + b.Cy * (b.R + .25f) + sy * o * b.R;
                foreach (float z in new[] { .3f, 1f })
                {
                    int m = World.SolidAt(ax, ay, z);
                    if (m == (int)Mat.Barrier || m == (int)Mat.Window || m == (int)Mat.Container || m == (int)Mat.Canvas || m == (int)Mat.Lamp || m == (int)Mat.Rubble) HitVoxel(ax, ay, z, T.LoaderVoxDmg);
                }
            }
        }

        // Bounty sniper: perches on roof edges, telegraphs a slow heavy shot, hops between roofs, falls if its roof goes.
        void UpdateSniper(Enemy b, float dt)
        {
            var p = NearestPlayer(b.X, b.Y); bool alive = p.Hp > 0; float dist = alive ? Hyp(p.X - b.X, p.Y - b.Y) : 99;
            if (b.Stun > 0) { b.Stun -= dt; if (Rnd() < .2f) Sparks(b.X, b.Y, b.Z + 1.1f, 1, 0xFFE678); }
            if (b.State == EState.Jump)
            {
                float u = MathF.Min(1, (b.Jt += dt) / T.SniperJumpTime);
                b.X = b.J0[0] + (b.J1[0] - b.J0[0]) * u; b.Y = b.J0[1] + (b.J1[1] - b.J0[1]) * u;
                float bs = b.J0[2] + (b.J1[2] - b.J0[2]) * u; b.Z = bs + T.SniperJumpArc * 4 * u * (1 - u);
                if (alive) b.Aim = AngTo(b.Aim, MathF.Atan2(p.Y - b.Y, p.X - b.X), 6, dt);
                if (u >= 1) { b.State = EState.Perch; b.Z = b.J1[2]; Smoke(b.X, b.Y, b.Z + .1f, 6, 0x968C78); b.Cd = MathF.Max(b.Cd, .8f); b.Blind = 0; b.JumpCd = T.SniperJumpMin + Rnd() * (T.SniperJumpMax - T.SniperJumpMin); }
                return;
            }
            if (b.State == EState.Fall)
            {
                b.Vz -= T.Gravity * dt; b.Z += b.Vz * dt; int g = GroundZ(b.X, b.Y, b.Z);
                if (b.Z <= g)
                {
                    b.Z = g; b.State = EState.Perch; Smoke(b.X, b.Y, g + .1f, 10, 0x968C78); Sparks(b.X, b.Y, g + .2f, 8, 0xFFC878);
                    if (b.FallZ - g >= T.SniperFallMin) { b.Stun = T.SniperStun; b.Tell = 0; HitEnemy(b, T.SniperFallDmg, new Src { By = -1, Kind = HitKind.Hazard }, b.X, b.Y, g + 1); if (b.Hp > 0) Toast("Sniper brought down", Hazard); }
                }
                return;
            }
            if (b.Z > .05f && World.SolidAt(b.X, b.Y, b.Z - .5f) == 0) { b.State = EState.Fall; b.Vz = 0; b.FallZ = b.Z; b.Tell = 0; return; }
            if (alive) b.Aim = AngTo(b.Aim, MathF.Atan2(p.Y - b.Y, p.X - b.X), 6, dt);
            if (b.Stun > 0) return;
            bool sees = alive && dist < T.SniperSight && Los3(b.X, b.Y, b.Z + .8f, p.X, p.Y, .9f);
            if (b.Tell > 0)
            {
                if (!alive) { b.Tell = 0; return; }
                if ((b.Tell -= dt) <= 0)
                {
                    float ox = b.X + MathF.Cos(b.Aim) * .5f, oy = b.Y + MathF.Sin(b.Aim) * .5f, oz = b.Z + .8f, dx = p.X - ox, dy = p.Y - oy, dz = .9f - oz, d = Hyp(dx, dy, dz);
                    Shots.Add(new Shot { X = ox, Y = oy, Z = oz, Vx = dx / d * T.SniperShotSpeed, Vy = dy / d * T.SniperShotSpeed, Vz = dz / d * T.SniperShotSpeed, Dmg = T.SniperDmg, Team = 1, T = 3, Kind = ShotKind.Orb, Big = true });
                    Sparks(ox, oy, oz, 6, 0xFF5A4A); b.Cd = T.SniperFireEvery;
                }
                return;
            }
            b.Cd -= dt; b.JumpCd -= dt; b.Blind = sees || !alive ? 0 : b.Blind + dt;
            if (sees && b.Cd <= 0) { b.Tell = T.SniperTell; return; }
            if (b.JumpCd <= 0 || b.Blind > 1.5f)
            {
                var c = PickPerch(b.X, b.Y, 3, T.SniperJumpRange);
                if (c != null) { b.State = EState.Jump; b.Jt = 0; b.J0 = new[] { b.X, b.Y, b.Z }; b.J1 = c; b.Blind = 0; }
                else { b.JumpCd = 1; b.Blind = 0; }
            }
        }

        // ----- shots -----
        void UpdateShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var s = Shots[i]; bool dead = false; curBy = s.Team == 0 ? s.Src.By : -1;
                if (s.Kind == ShotKind.Mortar) s.Vz -= T.Gravity * dt;
                int n = Math.Max(1, (int)MathF.Ceiling(Hyp(s.Vx, s.Vy, s.Vz) * dt / .2f));
                for (int k = 0; k < n && !dead; k++)
                {
                    s.X += s.Vx * dt / n; s.Y += s.Vy * dt / n; s.Z += s.Vz * dt / n;
                    if (s.Z <= 0) { if (s.Kind == ShotKind.Mortar) MortarBlast(s); else Sparks(s.X, s.Y, .02f, 3, 0xC8B48C); dead = true; break; }
                    if (World.SolidAt(s.X, s.Y, s.Z) != 0)
                    {
                        if (s.Kind == ShotKind.Mortar) MortarBlast(s);
                        else if (s.Team == 0) HitVoxel(s.X, s.Y, s.Z, s.Dmg);
                        else HitVoxel(s.X, s.Y, s.Z, s.Dmg * .5f);
                        dead = true; break;
                    }
                    if (s.Team == 0)
                    {
                        foreach (var e in Bots)
                        {
                            if (e.Hp <= 0 || e.Dropping) continue;
                            if (Hyp(e.X - s.X, e.Y - s.Y) < e.R + .08f && s.Z >= e.Z - .1f && s.Z <= e.Z + e.H + .2f)
                            {
                                if (s.Kind == ShotKind.Mortar) MortarBlast(s);
                                else { HitEnemy(e, s.Base, s.Src, s.X, s.Y, s.Z); Sparks(s.X, s.Y, s.Z, 4, 0xFFDC8C); }
                                dead = true; break;
                            }
                        }
                    }
                    else
                    {
                        foreach (var q in Players)
                        {
                            if (q.Hp <= 0) continue;
                            if (Hyp(q.X - s.X, q.Y - s.Y) < q.R + .08f && s.Z >= -.1f && s.Z <= q.H + .2f)
                            { HitMech(q, s.Dmg, s.X, s.Y, s.Z); Sparks(s.X, s.Y, s.Z, 4, 0xFF5A4A); dead = true; break; }
                        }
                    }
                }
                if (dead || (s.T -= dt) <= 0) Shots.RemoveAt(i);
            }
            curBy = -1;
        }

        void MortarBlast(Shot s)
        {
            int x = (int)MathF.Floor(s.X), y = (int)MathF.Floor(s.Y), z = (int)MathF.Floor(MathF.Max(0, s.Z));
            for (int dz = -1; dz <= 1; dz++) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) HitVoxel(x + dx + .5f, y + dy + .5f, z + dz + .5f, T.MortarVoxDmg);
            foreach (var b in Bots.ToArray())
            {
                if (b.Hp <= 0 || b.Dropping) continue;
                float d = Hyp(b.X - s.X, b.Y - s.Y, b.Z + .5f - s.Z);
                if (d < T.MortarRadius) HitEnemy(b, s.Base * (1 - .5f * d / T.MortarRadius), s.Src, s.X, s.Y, b.Z + .8f);   // x,y: the shell centre, so a Bulwark blocks from the front
            }
            Sparks(s.X, s.Y, s.Z + .2f, 18, 0xFFBE5A); Smoke(s.X, s.Y, s.Z + .2f, 6, 0xAAA08C); AddShake(.12f);
            Emit(Ev.Mortar, s.X, s.Y, MathF.Max(0, s.Z), -1);
        }

        // ----- scrap -----
        void UpdateScraps(float dt)
        {
            for (int i = Scraps.Count - 1; i >= 0; i--)
            {
                var s = Scraps[i]; var p = NearestPlayer(s.X, s.Y); s.T += dt; s.Spin += dt * 3;
                float dx = p.X - s.X, dy = p.Y - s.Y, dl = Hyp(dx, dy); float mg = p.Magnet;
                if (s.T > .5f && p.Hp > 0 && dl < mg && dl > 1e-4f) { float a = (MathF.Min(T.ScrapMagnet, mg - dl) + 1) * 14; s.Vx += dx / dl * a * dt; s.Vy += dy / dl * a * dt; }
                s.Vz -= 18 * dt; s.X += s.Vx * dt; s.Y += s.Vy * dt; s.Z += s.Vz * dt;
                if (s.Z < .08f) { s.Z = .08f; s.Vz *= -.4f; s.Vx *= .82f; s.Vy *= .82f; }
                if (World.BlockedCell((int)MathF.Floor(s.X), (int)MathF.Floor(s.Y))) { s.X -= s.Vx * dt; s.Y -= s.Vy * dt; s.Vx *= -.5f; s.Vy *= -.5f; }
                if (s.T > .5f && p.Hp > 0 && dl < .55f) { Run.Scrap++; p.ScrapHeld++; FloatText(p.X, p.Y, 1.8f, "+1 scrap", Gold); Scraps.RemoveAt(i); }
            }
        }

        // ----- pods -----
        void RandomPod()
        {
            var cs = new List<float[]>();
            foreach (var c in spawnCells) { bool ok = true; foreach (var q in Players) if (q.Hp > 0 && Hyp(c[0] - q.X, c[1] - q.Y) < T.PodMinDist) ok = false; if (ok && c[1] > 18 && c[1] < 42) cs.Add(c); }
            if (cs.Count == 0) return;
            var p = cs[(int)(Rnd() * cs.Count) % cs.Count];
            Pods.Add(new Pod { Type = Rnd() < T.OverclockOdds ? PodType.Overclock : PodType.Repair, X = p[0], Y = p[1], Z = T.PodDropHeight, T = T.PodCountdown });
        }

        void UpdatePods(float dt)
        {
            for (int i = Pods.Count - 1; i >= 0; i--)
            {
                var o = Pods[i];
                if (!o.Landed)
                {
                    if (o.T > 0) { o.T -= dt; continue; }
                    o.Vz -= T.PodFall * dt; o.Z += o.Vz * dt;
                    if (o.Z <= 0) { o.Z = 0; o.Landed = true; Smoke(o.X, o.Y, .1f, 10, 0x968C78); Sparks(o.X, o.Y, .2f, 8, 0xFFC878); AddShake(.18f); Emit(Ev.PodLand, o.X, o.Y, 0); }
                    continue;
                }
                if (o.Field == null || (o.Ft -= dt) <= 0) { o.Field = FlowField(o.X, o.Y, o.Field); o.Ft = .5f; }
                Mech taker = null; float td = T.PodTouch;
                foreach (var q in Players) { if (q.Hp <= 0) continue; float d = Hyp(q.X - o.X, q.Y - o.Y); if (d < td) { td = d; taker = q; } }
                if (taker != null) { Pods.RemoveAt(i); ApplyPod(o, taker); continue; }
                foreach (var b in Bots)
                    if (b.Hp > 0 && b.Kind == EnemyKind.Bot && !b.Dropping && Hyp(b.X - o.X, b.Y - o.Y) < T.PodTouch)
                    {
                        Pods.RemoveAt(i);
                        if (o.Type == PodType.Repair) b.Hp = MathF.Min(b.MaxHp, b.Hp + MathF.Round(b.MaxHp * T.PodHeal));
                        Sparks(o.X, o.Y, .5f, 12, 0xFF5A4A); Toast("Patrol bot took a pod", Hazard);
                        break;
                    }
            }
        }

        void ApplyPod(Pod o, Mech e)
        {
            if (o.Type == PodType.Repair)
            {
                float amt = MathF.Round(e.MaxHp * T.PodHeal); e.Hp = MathF.Min(e.MaxHp, e.Hp + amt);
                FloatText(e.X, e.Y, 2, "+" + amt, Green); Toast("Field repair: +" + amt + " armor", Cyan);
            }
            else { e.Oc = T.OverclockTime; FloatText(e.X, e.Y, 2, "OVERCLOCK", Cyan); Toast("Overclock: ATB x" + T.OverclockMult + " for " + T.OverclockTime + " s", Cyan); }
            Sparks(o.X, o.Y, .5f, 12, Cyan);
        }

        Pod PodFor(Enemy b)
        {
            if (b.NoPods) return null;
            Pod best = null; float bd = 1e9f; bool low = b.Hp < b.MaxHp * .5f;
            foreach (var o in Pods)
            {
                if (!o.Landed || o.Field == null) continue;
                float d = Hyp(o.X - b.X, o.Y - b.Y); var np = NearestPlayer(o.X, o.Y);
                if (d < bd && (low || d < Hyp(o.X - np.X, o.Y - np.Y))) { bd = d; best = o; }
            }
            return best;
        }

        // ----- waves -----
        void BeginWave(int n)
        {
            var w = T.Waves[n - 1]; var R = Run;
            R.Wave = n; R.Breather = 0; R.SpawnT = 0; R.Done = false; R.WaveT = 0; R.Queue.Clear(); R.PodAt.Clear();
            var q = new List<EnemyKind>();
            for (int k = 0; k < w[2]; k++) q.Add(EnemyKind.Sniper);
            for (int k = 0; k < w[1]; k++) q.Add(EnemyKind.Loader);
            for (int k = 0; k < w[0]; k++) q.Add(EnemyKind.Bot);
            ZoneSlots(q, n);
            foreach (var k in q) R.Queue.Enqueue(k);
            int np = T.PodsPerWave + (Rnd() < T.PodExtra ? 1 : 0);
            for (int k = 0; k < np; k++) R.PodAt.Add(T.PodWindowMin + Rnd() * (T.PodWindowMax - T.PodWindowMin));
            R.PodAt.Sort();
            Toast(w[2] > 0 ? "Wave " + n + ": Bounty sniper" : "Wave " + n, w[2] > 0 ? Cyan : 0xEEE6D8);
            Emit(Ev.WaveStart, 0, 0, 0, n);
        }

        void UpdateWave(float dt)
        {
            var R = Run;
            if (R.Done) { if ((R.ExitT -= dt) <= 0) Extract(); return; }
            R.Clock += dt;
            if (R.Breather > 0) { if ((R.Breather -= dt) <= 0) BeginWave(R.Wave + 1); return; }
            R.WaveT += dt;
            while (R.PodAt.Count > 0 && R.WaveT >= R.PodAt[0]) { R.PodAt.RemoveAt(0); RandomPod(); }
            if (R.Queue.Count > 0)
            {
                if ((R.SpawnT -= dt) <= 0)
                {
                    R.SpawnT = T.WaveStagger; var kind = R.Queue.Dequeue();
                    if (kind == EnemyKind.Pack || kind == EnemyKind.Bulwark) SpawnZone(kind);
                    else Bots.Add(kind == EnemyKind.Sniper ? NewSniper() : kind == EnemyKind.Loader ? NewLoader() : NewBot());
                }
            }
            else if (Bots.Count == 0)
            {
                Toast("Wave " + R.Wave + " cleared", Green); Emit(Ev.WaveClear, 0, 0, 0, R.Wave);
                if (R.Wave >= T.Waves.Length) { R.Done = true; R.ExitT = T.WaveExit; }
                else R.Breather = T.WaveBreather;
            }
        }

        void Extract()
        {
            foreach (var s in Scraps) NearestPlayer(s.X, s.Y).ScrapHeld++;
            Run.Scrap += Scraps.Count; Scraps.Clear();
            State = MatchState.Extracted;
            Emit(Ev.Outcome, 0, 0, 0, 1, Run.Scrap, 0, "Level cleared. You banked " + Run.Scrap + " scrap.");
        }

        // ----- the tick -----
        public void Step()
        {
            float dt = Dt;
            if (State == MatchState.Drop && Tick >= T.Intro * 60) { State = MatchState.Play; BeginWave(1); }
            if (fieldsDirty || fieldT <= 0) { foreach (var q in Players) if (q.Hp > 0) q.Field = FlowField(q.X, q.Y, q.Field); fieldT = .3f; fieldsDirty = false; }
            fieldT -= dt;
            curBy = -1;
            if (State == MatchState.Drop || State == MatchState.Play)
                for (int i = 0; i < Players.Count; i++) if (Players[i].Hp > 0) UpdatePlayer(Players[i], dt, inputs[i]);
            curBy = -1;
            for (int i = 0; i < Bots.Count; i++) UpdateBot(Bots[i], dt);
            for (int i = 0; i < Bots.Count; i++)
            {
                var a = Bots[i]; if (a.Dropping || (a.Kind == EnemyKind.Sniper && a.Z > .05f)) continue;
                foreach (var q in Players) if (q.Hp > 0) Separate(ref q.X, ref q.Y, q.R, ref a.X, ref a.Y, a.R);
                for (int j = i + 1; j < Bots.Count; j++) { var b = Bots[j]; if (!b.Dropping && !(b.Kind == EnemyKind.Sniper && b.Z > .05f)) Separate(ref a.X, ref a.Y, a.R, ref b.X, ref b.Y, b.R); }
            }
            if (Players.Count > 1 && Players[0].Hp > 0 && Players[1].Hp > 0) Separate(ref Players[0].X, ref Players[0].Y, Players[0].R, ref Players[1].X, ref Players[1].Y, Players[1].R);
            foreach (var b in Bots) if (!(b.Kind == EnemyKind.Sniper && b.Z > .05f) && !b.Dropping) Collide(b.R, ref b.X, ref b.Y, ref b.Vx, ref b.Vy);
            foreach (var q in Players) if (q.Hp > 0) Collide(q.R, ref q.X, ref q.Y, ref q.Vx, ref q.Vy);
            Bots.RemoveAll(b => b.Hp <= 0);
            if (State == MatchState.Play) UpdateWave(dt);
            if (State != MatchState.Drop) UpdatePods(dt);
            UpdateShots(dt); UpdateScraps(dt);
            if (World.SupportDirty)
                foreach (var c in World.CheckSupports(lastBreakBy))
                {
                    c.Creak = T.CollapseWarn;
                    Emit(Ev.ClusterNew, 0, 0, 0, c.Id, c.Voxels.Length);
                    if (c.Voxels.Length > 30) Toast("Collapse! Get out from under it", Red);
                }
            UpdateClusters(dt);
            Tick++;
        }

        // Hash of the rules state for replay checks (players, enemies, voxel count, rng).
        public long StateHash()
        {
            unchecked
            {
                var h = StateHasher.Start();
                void Mix(long v) => h.U((ulong)v);
                Mix(Tick); Mix(Rng.State);
                foreach (var p in Players) { Mix((long)(p.X * 1000)); Mix((long)(p.Y * 1000)); Mix((long)p.Hp); Mix((long)(p.Heat * 100)); }
                foreach (var b in Bots) { Mix((long)(b.X * 1000)); Mix((long)(b.Y * 1000)); Mix((long)b.Hp); Mix((long)b.Kind); Mix((long)b.State); Mix(b.ShieldEnd); Mix(b.Blown ? 1 : 0); }
                int solid = 0; foreach (var v in World.Vox) if (v != 0) solid++;
                Mix(solid); Mix(Run.Scrap); Mix(Run.Kills);
                return (long)h.Value;
            }
        }
    }
}
