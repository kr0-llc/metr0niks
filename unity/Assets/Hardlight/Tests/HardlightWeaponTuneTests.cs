using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Netplay;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Sandbox seam 8b (kr0 2026-12-09, protocol 153): the weapon and item numbers (shotgun, buster, plasma, rail, winch, mortar, vent, nanite) are
    // HlMoveTune fields (HlMoveTune.WeaponFields), so a raid (the Sandbox's sliders, a dev `tune`, a co-op Setup) can carry its own. Defaults are the
    // HlTune constants of the same name, so no golden moves; hashed only when the tune is not the default. Engine-free (sim tier). One rule per test.
    public class HardlightWeaponTuneTests
    {
        static string[] Fields => HlMoveTune.WeaponFields;
        static float Get(HlMoveTune t, string f) => (float)typeof(HlMoveTune).GetField(f).GetValue(t);
        static float Const(string f) => Convert.ToSingle(typeof(HlTune).GetField(f).GetValue(null));
        static HlMoveTune With(string f, float v) { var t = HlMoveTune.Default.With(_ => { }); Assert.IsTrue(t.TrySet(f, v), f); return t; }
        // A value other than the default inside the range table: 0.8 of it (NaniteRate 2 becomes 1.6; VentSlow 0.4 becomes 0.32).
        static float Other(string f) => (float)Math.Round(Get(HlMoveTune.Default, f) * 0.8f, 3);

        static Loadout Fit(params string[] ids) { var l = Loadout.Starter(); foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id; return l; }
        static Raid Build(HlMoveTune t, params string[] parts)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Fit(parts) }, move: t);
            r.Enemies.Clear(); r.Queue.Clear(); r.Events.Clear(); return r;
        }

        static PilotInput At(float x, float y, float z, byte b = 0) => PilotInput.Make(0, 0, x, y, z, b);
        static int Count(Raid r, HlEv t) { int n = 0; foreach (var e in r.Events) if (e.Type == t) n++; return n; }

        // A direction along which the muzzle sees `len` metres of air and the mech has floor to slide on; the mech is turned to it.
        static float ClearYaw(Raid r, Mech m, float len)
        {
            for (int a = 0; a < 24; a++)
            {
                float yaw = a * (float)Math.PI / 12f; m.Aim = yaw;
                Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(yaw, out float fx, out float fz);
                if (!r.District.Ray(tx, ty, tz, fx, 0, fz, len, out _, out _, out _, out _) && !r.District.Ray(m.X, m.Y + 1.5f, m.Z, fx, 0, fz, len * 0.5f, out _, out _, out _, out _)) return yaw;
            }
            Assert.Fail("no clear line"); return 0;
        }
        static void Along(Mech m, float yaw, float dist, out float x, out float y, out float z)
        {
            m.Aim = yaw; Raid.Muzzle(m, out float tx, out float ty, out float tz); Raid.Forward(yaw, out float fx, out float fz);
            x = tx + fx * dist; y = ty; z = tz + fz * dist;
        }
        static Enemy Drone(Raid r, float x, float y, float z, float hp = 1000)
        {
            var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Drone, X = x, Y = y, Z = z, Hp = hp, MaxHp = hp, R = HlTune.DroneRadius, H = 2, Cd = 999 };
            r.Enemies.Add(e); return e;
        }
        // A walker that stands still (recovering, forever), its centre at centreY.
        static Enemy Post(Raid r, float x, float centreY, float z, float cd = 999)
        {
            var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Walker, X = x, Y = centreY - HlTune.WalkerHeight / 2, Z = z, Hp = 1000, MaxHp = 1000, R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Cd = cd, State = EState.Recover, T = 99999f };
            r.Enemies.Add(e); return e;
        }

        // ---- one short script a weapon: the pilot uses it on targets for Ticks ticks; `at40` runs between ticks 40 and 41 (the Sandbox's Live push)

        sealed class Script
        {
            public string[] Parts; public int Ticks = 220;
            public Action<Raid> Setup;                 // places targets, sets the aim (Ax..Az)
            public Func<Raid, int, PilotInput> Input;  // the pilot's input at tick i
            public Action<Raid, int> Before;           // a direct call before tick i (firePile: the moment the ring resolves)
        }
        static float Ax, Ay, Az;

        static readonly Dictionary<string, Script> Scripts = new Dictionary<string, Script>
        {
            ["Shotgun"] = new Script
            {
                Parts = new[] { "shotgun" },
                Setup = r => { var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f); Along(m, yaw, 12f, out Ax, out Ay, out Az); Post(r, Ax, Ay, Az); Along(m, yaw, 24f, out var x, out var y, out var z); Post(r, x, y, z); },
                Input = (r, i) => At(Ax, Ay, Az, PilotInput.Fire),
            },
            ["Rail"] = new Script
            {
                Parts = new[] { "rail" },
                Setup = r => { var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 80f); Along(m, yaw, 20f, out var x, out var y, out var z); Post(r, x, y, z); Along(m, yaw, 40f, out Ax, out Ay, out Az); Post(r, Ax, Ay, Az); },
                Input = (r, i) => At(Ax, Ay, Az, PilotInput.Fire),
            },
            ["Buster"] = new Script
            {
                Parts = new[] { "buster" },
                Setup = r => { var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f); Along(m, yaw, 25f, out Ax, out Ay, out Az); Post(r, Ax, Ay, Az); Along(m, yaw, 30f, out var x, out var y, out var z); Post(r, x, y, z); },
                Input = (r, i) => At(Ax, Ay, Az),
                Before = (r, i) => { if (i == 45 || i == 130) { var m = r.Mechs[0]; m.AimX = Ax; m.AimY = Ay; m.AimZ = Az; r.firePile(m, Grade.Good); } },
            },
            ["Plasma"] = new Script
            {
                Parts = new[] { "plasma" },
                Setup = r => { var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 40f); Along(m, yaw, 14f, out Ax, out Ay, out Az); Drone(r, Ax, Ay, Az).Stag = 999f; },
                Input = (r, i) => At(Ax, Ay, Az, i < 170 ? PilotInput.Heavy : (byte)0),
            },
            ["Winch"] = new Script
            {
                Parts = new[] { "winch" },
                Setup = r => { var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f); Along(m, yaw, HlTune.WinchRange - 4f, out Ax, out Ay, out Az); Drone(r, Ax, Ay, Az).Stag = 999f; },
                Input = (r, i) => At(Ax, Ay, Az, i == 70 || i == 130 ? PilotInput.Heavy : (byte)0),
                Before = (r, i) => { if (i == 45) { var m = r.Mechs[0]; m.AimX = Ax; m.AimY = Ay; m.AimZ = Az; r.firePile(m, Grade.Good); } },
            },
            ["Mortar"] = new Script
            {
                Parts = new[] { "mortar" }, Ticks = 300,
                Setup = r => { var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 90f); Along(m, yaw, 30f, out Ax, out _, out Az); Ay = m.Y + HlTune.WalkerHeight / 2; Post(r, Ax, Ay, Az); Along(m, yaw, 30f + HlTune.MortarSplash, out var x, out _, out var z); Post(r, x, Ay, z); r.SpaceMul = 0f; },
                Input = (r, i) => At(Ax, Ay, Az, i == 45 || i == 140 ? PilotInput.Ability : (byte)0),
            },
            ["Vent"] = new Script
            {
                Parts = new[] { "vent" }, Ticks = 300,
                Setup = r => { var m = r.Mechs[0]; Ax = m.X + 30; Ay = m.Y; Az = m.Z; Post(r, m.X + 12f, m.Y + HlTune.WalkerHeight / 2, m.Z, 5f); },
                Input = (r, i) => At(Ax, Ay, Az, i == 45 || i == 200 ? PilotInput.Ability : (byte)0),
            },
            ["Nanite"] = new Script
            {
                Parts = new[] { "nanite" }, Ticks = 300,
                Setup = r => { var m = r.Mechs[0]; m.Armor = m.MaxArmor - 40f; Ax = m.X + 30; Ay = m.Y; Az = m.Z; },
                Input = (r, i) => At(Ax, Ay, Az),
            },
        };

        static string GroupOf(string f) { foreach (var g in Scripts.Keys) if (f.StartsWith(g, StringComparison.Ordinal)) return g; throw new ArgumentException(f); }

        // The play state without the tune's own hash term: every weapon field back at its default for the hash, then restored.
        static ulong PlayHash(Raid r)
        {
            var keep = r.Move.ToArray();
            foreach (var f in Fields) r.Move.TrySet(f, Get(HlMoveTune.Default, f));
            ulong h = r.StateHash();
            var names = HlMoveTune.WireNames; for (int i = 0; i < keep.Length; i++) r.Move.TrySet(names[i], keep[i]);
            return h;
        }
        // The play state every 10 ticks from the push on (a number that only shifts a time, a shell's flight or the heat, shows mid-run).
        static ulong Trace(Raid r, ulong h) => r.Tick >= 40 && r.Tick % 10 == 0 ? h * 1099511628211UL ^ PlayHash(r) : h;

        static ulong Play(string group, HlMoveTune t, Action<Raid> at40 = null, bool play = true)
        {
            var s = Scripts[group]; var r = Build(t, s.Parts); s.Setup(r); ulong h = 0;
            for (int i = 0; i < s.Ticks; i++)
            {
                if (i == 40) at40?.Invoke(r);
                s.Before?.Invoke(r, i);
                r.Step(new[] { s.Input(r, i) });
                if (play) h = Trace(r, h);
            }
            return play ? h * 1099511628211UL ^ PlayHash(r) : r.StateHash();
        }

        // ---- the fields

        // Recorded on aee82e01, before slice 8b (the weapon numbers were HlTune constants read in place), by running each script below with no tune
        // for its full Ticks and taking Raid.StateHash(). A default tune must still end in these states: the per-field defaults moved into
        // HlMoveTune without moving a bit. Re-record only with a protocol bump that changes weapon rules on purpose (.NET 8, not verified under Mono).
        static readonly Dictionary<string, ulong> BeforeSlice8b = new Dictionary<string, ulong>
        {
            // Re-recorded 2026-12-09 (sim tier, .NET 8; protocol 155), cause: kr0 round 2 of GDD-D284 (the Undercity's wide first roofs and the firm,
            // 2 m deep ledge vault). Was Shotgun 16808155817396784304, Rail 1922331969055942700, Buster 189075863604039131, Plasma 16687442487623799588,
            // Winch 12954805163323656832, Mortar 13161754291826158961, Vent 16124719526658663867, Nanite 8840159142014313534.
            // Re-recorded 2026-12-10 (protocol 156), cause: the route roof decks cleared; was Shotgun 16434717173439619524, Rail 1986383442049435208,
            // Buster 17572005193017479167, Plasma 3616861520590966992, Winch 7140734984476585972, Mortar 12650404451149795509, Vent 11119144107526545823, Nanite 9213202273865733762.
            ["Shotgun"] = 17776306641798658133UL, ["Rail"] = 2813481034195017785UL, ["Buster"] = 8262514493290532890UL, ["Plasma"] = 4930089888209803185UL,
            ["Winch"] = 8640015601332178981UL, ["Mortar"] = 3394181767984788836UL, ["Vent"] = 1210072230916574842UL, ["Nanite"] = 12022633479663503767UL,
        };

        [Test]
        public void ADefaultTune_EndsEveryItemScriptInTheStateRecordedBeforeSlice8b()
        {
            Assert.AreEqual(Scripts.Count, BeforeSlice8b.Count);
            foreach (var g in Scripts.Keys)
            {
                Assert.AreEqual(BeforeSlice8b[g], Play(g, null, play: false), g + " with no tune");
                Assert.AreEqual(BeforeSlice8b[g], Play(g, new HlMoveTune(), play: false), g + " with a default tune");
            }
        }

        [Test]
        public void Defaults_EqualTheHlTuneConstantsOfTheSameName()
        {
            var t = new HlMoveTune();
            foreach (var f in Fields) Assert.AreEqual(Const(f), Get(t, f), f);
            Assert.AreEqual(44, Fields.Length);
            Assert.AreEqual(Fields.Length, Fields.Distinct().Count());
        }

        [Test]
        public void EveryWeaponField_IsAWireField_AndNoPowerField()
        {
            var names = HlMoveTune.WireNames;
            foreach (var f in Fields) { Assert.That(names, Does.Contain(f), f); Assert.IsFalse(HlMoveTune.PowerRange(f, out _), f); }
        }

        [Test]
        public void ADefaultTune_PlaysAndHashesLikeNoTune_WithEveryWeapon()
        {
            Assert.IsTrue(new HlMoveTune().IsDefault);
            foreach (var g in Scripts.Keys) Assert.AreEqual(Play(g, null, play: false), Play(g, new HlMoveTune(), play: false), g);
        }

        [Test]
        public void EachWeaponField_ChangesTheRaidHash_AndBackAtItsDefaultHashesAsBefore()
        {
            var r = RaidFixtures.Quiet(); ulong def = r.StateHash();
            foreach (var f in Fields)
            {
                float d = Get(r.Move, f);
                Assert.IsTrue(r.Move.TrySet(f, Other(f)), f);
                Assert.IsFalse(r.Move.IsDefault, f);
                Assert.AreNotEqual(def, r.StateHash(), f + " is in the tune's hash term");
                r.Move.TrySet(f, d);
                Assert.AreEqual(def, r.StateHash(), f);
            }
        }

        [Test]
        public void EachWeaponField_RoundTripsThroughTheSetupWire()
        {
            foreach (var f in Fields)
            {
                var tune = With(f, Other(f));
                var s = new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, Move = tune };
                var s2 = new R(new W(MsgKind.Start).Setup(s).Done()).Setup();
                Assert.IsNotNull(s2.Move, f);
                Assert.AreEqual(Other(f), Get(s2.Move, f), f);
                Assert.IsTrue(s2.Move.SameAs(tune), f);
                Assert.AreEqual(1, s2.NewLog().Flags, f + ": the log carries it too");
            }
        }

        // ---- read live: a push mid-run (tick 40, before the weapon is used) changes the play, and nothing is cached at the build

        // Values picked to change each script. NotInScript: the script does not reach them; a direct test below covers each.
        static readonly Dictionary<string, float> Push = new Dictionary<string, float>
        {
            ["ShotgunEvery"] = 0.2f, ["ShotgunDmg"] = 20f, ["ShotgunSpread"] = 0.9f, ["ShotgunRange"] = 6f, ["ShotgunHeat"] = 40f, ["ShotgunStruct"] = 15f,
            ["BusterDmg"] = 20f, ["BusterRange"] = 10f, ["BusterBlast"] = 15f, ["BusterRecoil"] = 35f,
            ["PlasmaRate"] = 30f, ["PlasmaDmg"] = 10f, ["PlasmaSpread"] = 1f, ["PlasmaHeat"] = 8f, ["PlasmaStruct"] = 50f, ["PlasmaCap"] = 1f, ["PlasmaRecharge"] = 5f,
            ["RailEvery"] = 0.3f, ["RailDmg"] = 80f, ["RailHeat"] = 60f, ["RailStructVoxel"] = 100f, ["RailStructCap"] = 10f,
            ["WinchDmg"] = 60f, ["WinchStandoff"] = 25f, ["WinchLatch"] = 0.8f, ["WinchPulseDist"] = 2f, ["WinchPulseSpeed"] = 8f, ["WinchSnap"] = 6f, ["WinchStunLock"] = 6f, ["WinchStruct"] = 90f, ["WinchStructPerfect"] = 30f,
            ["MortarCd"] = 1f, ["MortarCentre"] = 90f, ["MortarEdge"] = 60f, ["MortarFlight"] = 0.3f, ["MortarGap"] = 1.2f, ["MortarHeat"] = 50f, ["MortarStruct"] = 250f,
            ["VentCd"] = 1f, ["VentSlow"] = 0.9f, ["VentTime"] = 0.5f, ["VentDmg"] = 40f,
            ["NaniteDelay"] = 1f, ["NaniteRate"] = 10f,
        };
        static readonly string[] NotInScript = { "ShotgunStruct", "PlasmaStruct", "RailStructVoxel", "RailStructCap", "WinchStunLock", "WinchStruct", "WinchStructPerfect", "MortarStruct" };

        [Test]
        public void ThePushTable_CoversEveryField_InsideTheRangeTable()
        {
            CollectionAssert.AreEquivalent(Fields, Push.Keys);
            foreach (var kv in Push) Assert.IsNull(HlMoveTune.CheckValue(kv.Key, kv.Value), kv.Key);
        }

        [Test]
        public void ALivePushMidRun_IsReadFromThatTickOn_NotCachedAtTheBuild()
        {
            // A: a default raid pushed at 40. B: never pushed. C: built tuned, set back to the default right after the build, pushed again at 40.
            // A equals C (nothing cached at the build) and differs from B (the push is read after it lands).
            var notRead = new List<string>(); var cached = new List<string>();
            foreach (var kv in Push)
            {
                string f = kv.Key, g = GroupOf(f); float v = kv.Value, d = Get(HlMoveTune.Default, f);
                ulong a = Play(g, new HlMoveTune(), r => r.Move.TrySet(f, v));
                ulong b = Play(g, new HlMoveTune());
                // C: built with the tuned value, set back to the default on the raid's own tune right after the build
                var s = Scripts[g]; var rc = Build(With(f, v), s.Parts); rc.Move.TrySet(f, d); s.Setup(rc);
                ulong cc = 0;
                for (int i = 0; i < s.Ticks; i++) { if (i == 40) rc.Move.TrySet(f, v); s.Before?.Invoke(rc, i); rc.Step(new[] { s.Input(rc, i) }); cc = Trace(rc, cc); }
                cc = cc * 1099511628211UL ^ PlayHash(rc);
                if (!NotInScript.Contains(f) && a == b) notRead.Add(f);
                if (a != cc) cached.Add(f);
            }
            Assert.That(cached, Is.Empty, "cached at the build");
            Assert.That(notRead, Is.Empty, "a push at tick 40 changed nothing");
        }

        // ---- the structure numbers and the winch's lockout, read live (a push after the build, before the shot)

        static Chunk Street(Raid r, ChunkKind kind, int skip)
        {
            foreach (var c in r.District.Chunks) if (c.Kind == kind && c.MinY <= 2 && skip-- == 0) return c;
            return null;
        }
        // Stands the mech `dist` m from the pillar, facing it, the aim on its centre.
        static bool Stand(Raid r, Chunk c, float dist)
        {
            var m = r.Mechs[0];
            for (int a = 0; a < 36; a++)
            {
                double ang = a * Math.PI / 18;
                float x = c.CentreX + (float)Math.Sin(ang) * dist, z = c.CentreZ + (float)Math.Cos(ang) * dist, y = r.FloorAt(x, z, HlTune.MechRadius, 1.5f);
                if (r.Blocked(x, z, y, HlTune.MechRadius, HlTune.MechHeight)) continue;
                m.X = x; m.Y = y; m.Z = z; m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
                m.Aim = (float)Math.Atan2(c.CentreX - x, c.CentreZ - z);
                Ax = m.AimX = c.CentreX; Ay = m.AimY = c.CentreY; Az = m.AimZ = c.CentreZ;
                Raid.Muzzle(m, out float tx, out float ty, out float tz);
                float dx = Ax - tx, dy = Ay - ty, dz = Az - tz, l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (r.District.Ray(tx, ty, tz, dx / l, dy / l, dz / l, l + 3f, out int hx, out int hy, out int hz, out _) && r.District.ChunkAtCell(hx, hy, hz)?.Id == c.Id) return true;
            }
            return false;
        }
        static float Struck(Raid r, Chunk c) { float s = 0; foreach (var e in r.Events) if (e.Type == HlEv.ChunkDamaged && e.A == c.Id) s += e.V; return s; }

        // One use of the weapon on a street pillar, `field` pushed to v after the build and 30 ticks of play. Returns the structure the pillar took.
        static float OnAPillar(string part, string field, float? v, Action<Raid> use, float dist = 14f, int after = 2, ChunkKind kind = ChunkKind.Pillar)
        {
            var r = Build(new HlMoveTune(), part);
            for (int i = 0; i < 30; i++) r.Step(null);
            Chunk c = null; for (int k = 0; k < 40 && c == null; k++) { var t = Street(r, kind, k); if (t == null) break; if (Stand(r, t, dist)) c = t; }
            Assert.IsNotNull(c, "a clear line to a street " + kind);
            if (v.HasValue) r.Move.TrySet(field, v.Value);
            r.Events.Clear(); use(r);
            for (int i = 0; i < after; i++) r.Step(new[] { At(Ax, Ay, Az) });
            return Struck(r, c);
        }

        [Test]
        public void ShotgunStruct_IsWhatAPelletTakesFromTheCity()
        {
            Action<Raid> shot = r => r.Step(new[] { At(Ax, Ay, Az, PilotInput.Fire) });
            float def = OnAPillar("shotgun", "ShotgunStruct", null, shot, 8f), tuned = OnAPillar("shotgun", "ShotgunStruct", 15f, shot, 8f);
            Assert.Greater(def, 0f, "pellets on the pillar");
            Assert.AreEqual(def * 10f, tuned, def * 0.01f, "15 a pellet, not 1.5");
        }

        [Test]
        public void PlasmaStruct_IsWhatABeamHitTakesFromTheCity()
        {
            Action<Raid> beam = r => r.Step(new[] { At(Ax, Ay, Az, PilotInput.Heavy) });
            float def = OnAPillar("plasma", "PlasmaStruct", null, beam), tuned = OnAPillar("plasma", "PlasmaStruct", 16f, beam);
            Assert.Greater(def, 0f); Assert.AreEqual(def * 2f, tuned, 0.01f, "16 a hit, not 8");
        }

        [Test]
        public void RailStructVoxelAndCap_AreWhatASlugTakesFromAChunk()
        {
            Action<Raid> shot = r => r.Step(new[] { At(Ax, Ay, Az, PilotInput.Fire) });
            float def = OnAPillar("rail", "RailStructCap", null, shot, 25f);
            Assert.That(def, Is.InRange(HlTune.RailStructVoxel, HlTune.RailStructCap));
            Assert.AreEqual(10f, OnAPillar("rail", "RailStructCap", 10f, shot, 25f), 0.01f, "a pushed cap of 10 is all one chunk takes");
            float v5 = OnAPillar("rail", "RailStructVoxel", 5f, shot, 25f);
            Assert.That(v5, Is.InRange(5f, 15f), "at most three voxels of the pushed 5");
            Assert.AreEqual(0f, v5 % 5f, 1e-3f, "each voxel takes the pushed 5");
        }

        [Test]
        public void WinchStructAndStructPerfect_AreWhatALaunchTakesFromAPillar()
        {
            Action<Raid> good = r => r.firePile(r.Mechs[0], Grade.Good), perfect = r => r.firePile(r.Mechs[0], Grade.Perfect);
            Assert.AreEqual(HlTune.WinchStruct, OnAPillar("winch", "WinchStruct", null, good, 10f, 0), 0.01f);
            Assert.AreEqual(45f, OnAPillar("winch", "WinchStruct", 45f, good, 10f, 0), 0.01f, "a Good takes the pushed 45");
            Assert.AreEqual(70f, OnAPillar("winch", "WinchStructPerfect", 70f, perfect, 10f, 0, ChunkKind.Block), 0.01f, "a Perfect on a block takes the pushed 70 (a pillar it tears out whole)");
        }

        [Test]
        public void MortarStruct_IsWhatAShellTakesFromTheCity()
        {
            Action<Raid> lob = r => r.Step(new[] { At(Ax, Ay, Az, PilotInput.Ability) });
            float def = OnAPillar("mortar", "MortarStruct", null, lob, 34f, 80), tuned = OnAPillar("mortar", "MortarStruct", 20f, lob, 34f, 80);
            Assert.Greater(def, 0f); Assert.Less(tuned, def, "20 a chunk a shell, not 80");
        }

        [Test]
        public void WinchStunLock_IsTheLockoutAfterAPerfectStunEnds()
        {
            var r = Build(new HlMoveTune(), "winch"); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f);
            Along(m, yaw, HlTune.WinchRange - 4f, out float x, out float y, out float z);
            var d = Drone(r, x, y, z); m.AimX = x; m.AimY = y; m.AimZ = z;
            r.Move.WinchStunLock = 6f;   // a Live push after the build
            r.firePile(m, Grade.Perfect);
            Assert.IsTrue(d.WinchStun, "a Perfect stuns");
            for (int i = 0; i < 400 && d.WinchStun; i++) { r.Queue.Clear(); r.Step(new[] { At(x, y, z) }); }
            Assert.IsFalse(d.WinchStun);
            Assert.That(d.WinchLock, Is.GreaterThan(5.9f).And.LessThanOrEqualTo(6f), "the pushed 6 s lockout (the default is 1.5)");
        }

        [Test]
        public void WinchSnap_DropsTheCablePastThePushedLength()
        {
            foreach (var (snap, latched) in new[] { ((float?)null, true), (6f, false) })
            {
                var r = Build(new HlMoveTune(), "winch"); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 60f);
                Along(m, yaw, HlTune.WinchRange - 4f, out float x, out float y, out float z);
                var d = Drone(r, x, y, z); d.Stag = 999f; m.AimX = x; m.AimY = y; m.AimZ = z;
                r.firePile(m, Grade.Good);
                Assert.AreEqual(1, m.WinchOn);
                if (snap.HasValue) r.Move.WinchSnap = snap.Value;
                r.Step(new[] { At(x, y, z) });
                Assert.AreEqual(latched, m.WinchOn == 1, "snap " + snap);
            }
        }

        // ---- direct reads (each read once, in the rule's own words)

        [Test]
        public void PlasmaCap_PushedBelowAFullMeter_TrimsIt_AndBeamFracReadsTheTune()
        {
            var r = Build(new HlMoveTune(), "plasma"); var m = r.Mechs[0];
            r.Step(new[] { At(m.X + 30, m.Y + 5, m.Z) });
            Assert.AreEqual(HlTune.PlasmaCap, m.BeamE, 1e-4f);
            r.Move.PlasmaCap = 1f; r.Step(new[] { At(m.X + 30, m.Y + 5, m.Z) });
            Assert.AreEqual(1f, m.BeamE, 1e-4f, "the meter holds at most the pushed cap");
            m.BeamE = 0.5f;
            Assert.AreEqual(0.5f, Raid.BeamFrac(m, r.Move), 1e-5f); Assert.AreEqual(0.125f, Raid.BeamFrac(m), 1e-5f, "no tune reads the default 4");
        }

        [Test]
        public void MortarCdAndHeat_AreWhatALaunchCosts()
        {
            var r = Build(new HlMoveTune(), "mortar"); var m = r.Mechs[0];
            r.Move.MortarCd = 2f; r.Move.MortarHeat = 40f;
            r.Step(new[] { At(m.X + 40, m.Y, m.Z, PilotInput.Ability) });
            Assert.AreEqual(2, Count(r, HlEv.MortarLaunch));
            Assert.AreEqual(2f / m.Stats.DmgMul, m.AbilCd, 2 * FixedClock.Dt);
            Assert.AreEqual(40f * m.Stats.HeatMul, m.Heat, 0.5f);
        }

        [Test]
        public void VentCdTimeAndSlow_AreWhatADumpGives()
        {
            var r = Build(new HlMoveTune(), "vent"); var m = r.Mechs[0];
            var near = Post(r, m.X + 12f, m.Y + HlTune.WalkerHeight / 2, m.Z, 5f);
            r.Move.VentCd = 4f; r.Move.VentTime = 2f; r.Move.VentSlow = 0.5f; r.Move.VentDmg = 30f;
            r.Step(new[] { At(m.X + 30, m.Y, m.Z, PilotInput.Ability) });
            Assert.AreEqual(4f, m.AbilCd, 2 * FixedClock.Dt); Assert.AreEqual(2f, near.SlowT, 2 * FixedClock.Dt);
            Assert.AreEqual(1000 - Math.Round(30f * m.Stats.DmgMul), near.Hp, 0.01f);
            near.Cd = 5f; near.State = EState.Recover;
            for (int i = 0; i < 60; i++) r.Step(new[] { At(m.X + 30, m.Y, m.Z) });
            Assert.AreEqual(5f - 0.5f, near.Cd, 0.1f, "its clock ran at the pushed 50%");
        }

        [Test]
        public void NaniteDelayAndRate_AreWhenAndHowFastTheArmourGrowsBack()
        {
            var r = Build(new HlMoveTune(), "nanite"); var m = r.Mechs[0]; m.Armor = m.MaxArmor - 40f;
            r.Move.NaniteDelay = 1f; r.Move.NaniteRate = 10f;
            float start = m.Armor;
            for (int i = 0; i < 55; i++) r.Step(null);
            Assert.AreEqual(start, m.Armor, 1e-3f, "nothing before the pushed 1 s");
            for (int i = 0; i < 5 + 60; i++) r.Step(null);
            Assert.AreEqual(start + 10f, m.Armor, 0.5f, "10 a second (the default is 2)");
        }

        [Test]
        public void ShotgunAndRailEvery_AreTheirCadence()
        {
            foreach (var (part, field, every) in new[] { ("shotgun", "ShotgunEvery", 0.25f), ("rail", "RailEvery", 0.5f) })
            {
                var r = Build(new HlMoveTune(), part); var m = r.Mechs[0]; float yaw = ClearYaw(r, m, 100f); Along(m, yaw, 60f, out float x, out float y, out float z);
                r.Move.TrySet(field, every); m.Heat = 0;
                var times = new List<float>();
                for (int i = 0; i < 90 && times.Count < 3; i++) { r.Step(new[] { At(x, y, z, PilotInput.Fire) }); if (Count(r, HlEv.Shot) > 0) times.Add(r.Clock); r.Events.Clear(); m.Heat = 0; m.Over = 0; }
                Assert.That(times.Count, Is.GreaterThanOrEqualTo(2), part);
                Assert.AreEqual(every, times[1] - times[0], 2 * FixedClock.Dt, part + " fires every pushed " + every + " s");
            }
        }

        // ---- bad numbers (the Setup wire and the `tune` command)

        static float[] WireWith(string f, float v) { var a = HlMoveTune.Default.ToArray(); a[HlMoveTune.WireNames.ToList().IndexOf(f)] = v; return a; }

        [Test]
        public void FromArray_RefusesNaNNegativeInfiniteAndHugeWeaponNumbers()
        {
            foreach (var f in Fields)
            {
                foreach (var v in new[] { float.NaN, -50f, float.PositiveInfinity, float.NegativeInfinity, 1e6f })
                    Assert.IsNull(HlMoveTune.FromArray(WireWith(f, v)), f + " " + v);
                Assert.IsNotNull(HlMoveTune.FromArray(WireWith(f, Other(f))), f + " in range");
            }
        }

        [Test]
        public void TheSetupWire_RefusesATuneWithABadWeaponNumber()
        {
            foreach (var (f, v) in new[] { ("ShotgunEvery", 0f), ("PlasmaRate", float.NaN), ("PlasmaCap", 0f), ("WinchPulseSpeed", -1f), ("VentSlow", 2f), ("MortarCentre", 1e6f), ("NaniteRate", 0f) })
            {
                var t = new HlMoveTune(); typeof(HlMoveTune).GetField(f).SetValue(t, v);   // a patched host: no CheckValue on its side
                var s = new RaidSetup { Seed = 5, DistrictSeed = HlTune.Seed, Level = 1, Players = 1, Loadouts = new[] { Loadout.Starter() }, Move = t };
                var bytes = new W(MsgKind.Start).Setup(s).Done();
                Assert.Throws<System.IO.InvalidDataException>(() => new R(bytes).Setup(), f + " " + v);
            }
        }

        [Test]
        public void TheRangeTable_CoversEveryWeaponField_WithTheDefaultInsideTheSlider()
        {
            foreach (var f in Fields)
            {
                Assert.IsTrue(HlMoveTune.WeaponRange(f, out var r), f);
                Assert.That(Get(HlMoveTune.Default, f), Is.InRange(r.SliderMin, r.SliderMax), f + " default inside the slider");
                Assert.That(r.SliderMin, Is.GreaterThanOrEqualTo(r.Min), f); Assert.That(r.SliderMax, Is.LessThanOrEqualTo(r.Max), f);
                Assert.IsNull(HlMoveTune.CheckValue(f, r.SliderMin), f); Assert.IsNull(HlMoveTune.CheckValue(f, r.SliderMax), f);
            }
            foreach (var f in new[] { "ShotgunEvery", "RailEvery", "PlasmaRate", "PlasmaCap", "WinchPulseSpeed", "MortarFlight", "NaniteRate" })
                Assert.IsNotNull(HlMoveTune.CheckValue(f, 0f), f + " divides or would fire every tick: never 0");
            Assert.IsNotNull(HlMoveTune.CheckValue("VentSlow", 1.01f), "a slow never speeds an enemy up");
            // Fix pass (reviewer minor): no dev value may softlock. 0 locks the cutter, lays a shell every tick, or freezes the radius for good.
            foreach (var f in new[] { "PlasmaRecharge", "MortarCd", "VentCd", "VentSlow" }) Assert.IsNotNull(HlMoveTune.CheckValue(f, 0f), f + " floor above 0");
            Assert.IsNull(HlMoveTune.CheckValue("ShotgunSpread", 1f)); Assert.IsNotNull(HlMoveTune.CheckValue("ShotgunSpread", 1.01f), "a pellet's direction can cancel above about 1.33");
            StringAssert.Contains("0 to 1000", HlMoveTune.CheckValue("BusterDmg", 1001f));
            Assert.IsFalse(HlMoveTune.WeaponRange("GunDmg", out _));
        }

        [Test]
        public void TheCountsAndTheScaledReaches_StayConstants()
        {
            // plan, Slice 8b: structural counts, the grade function and the MechScale-derived reaches are not tune fields
            foreach (var f in new[] { "ShotgunPellets", "RailVoxels", "WinchPulses", "WinchMissPulses", "WinchGrace", "WinchLedgeDrop", "WinchLedgeNear", "NaniteCue" })
                Assert.IsNull(typeof(HlMoveTune).GetField(f), f);
            foreach (var f in new[] { "PlasmaRange", "RailRange", "WinchRange", "WinchRangePerfect", "MortarMin", "MortarMax", "MortarSplash", "VentRadius" })
                Assert.IsNotNull(typeof(HlMoveTune).GetProperty(f), f + " follows MechScale");
        }
    }
}
