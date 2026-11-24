using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Gen.Maps;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The ramp rule and the pack rule of pass B's mound (Massing M5), on the authored Undercity that ships (Resources/Maps/undercity.json, 768 x 512).
    // The authored map has no terrace mound, so these test the raised play surfaces it does have, named from its data: every ramp of the map's
    // `ramps` list (the west on-ramp), the deck on-ramp (RaidLevel.RampX, Route points 3 and 4) and the podium stair (StairFoot, StairTop).
    // Ramp rule: the walkable path from the street foot to the top is 90 m or less, on a ramp 8 m wide or more. Pack rule: a two-walker pack started
    // at the foot reaches a mech standing on the top within 20 s. A failure is a map defect (a request to the map owner), never a number to relax.
    public class HardlightUndercityRoutesTests
    {
        struct Route { public string Name; public float Fx, Fy, Fz, Tx, Ty, Tz; public int Width; }

        static List<Route> Routes(RaidLevel lv)
        {
            var list = new List<Route>(); var spec = AuthoredMap.LoadCached("undercity"); int i = 0;
            foreach (var r in spec.Ramps)
            {
                int dx = r.Dir == 0 ? 1 : r.Dir == 1 ? -1 : 0, dz = r.Dir == 2 ? 1 : r.Dir == 3 ? -1 : 0;
                float cx = r.X + (dx != 0 ? (dx > 0 ? 0 : r.L) : r.W * 0.5f), cz = r.Z + (dz != 0 ? (dz > 0 ? 0 : r.L) : r.W * 0.5f);   // the low end's centre
                list.Add(new Route { Name = $"map ramp {i++} at {r.X},{r.Z} dir {r.Dir}", Fx = cx - dx * 3f, Fy = 1f + r.Y0, Fz = cz - dz * 3f, Tx = cx + dx * (r.L - 2f), Ty = 1f + r.Y1, Tz = cz + dz * (r.L - 2f), Width = r.W });
            }
            var a = lv.Route[3]; var b = lv.Route[4];
            list.Add(new Route { Name = "deck on-ramp", Fx = a[0], Fy = 1f + a[1], Fz = a[2], Tx = b[0], Ty = 1f + b[1], Tz = b[2], Width = RaidGen.RampW });
            list.Add(new Route { Name = "podium stair", Fx = lv.StairFoot[0], Fy = 1f + lv.StairFoot[1], Fz = lv.StairFoot[2], Tx = lv.StairTop[0], Ty = 1f + lv.StairTop[1], Tz = lv.StairTop[2], Width = RaidGen.St });
            return list;
        }

        static RaidLevel Level() => AuthoredMap.Build(AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, AuthoredMap.MapSeed);

        [Test]
        public void EveryRampOrStairToARaisedSurface_HasAWalkablePathOf90mOrLess()
        {
            var lv = Level(); var nav = new Nav(lv.Grid); var bad = new List<string>();
            foreach (var r in Routes(lv))
            {
                int foot = nav.NodeAt(r.Fx, r.Fy, r.Fz), top = nav.NodeAt(r.Tx, r.Ty, r.Tz);
                if (r.Width < 8) { bad.Add($"{r.Name}: width {r.Width}"); continue; }
                if (foot < 0 || top < 0 || Math.Abs(nav.NY[top] - r.Ty) > 1.5f) { bad.Add($"{r.Name}: no standable node (foot {foot}, top {top}, top y {(top < 0 ? -1 : nav.NY[top])} for {r.Ty})"); continue; }
                var f = new Nav.Field(); nav.Flow(f, new List<int> { top });
                float m = nav.PathMetres(f, foot);
                if (!(m <= 90f)) bad.Add($"{r.Name}: path {m} m from ({r.Fx:0},{r.Fy:0},{r.Fz:0}) to ({r.Tx:0},{r.Ty:0},{r.Tz:0})");
            }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test]
        public void ATwoWalkerPackStartedAtTheFoot_ReachesAMechOnTheTopWithin20s()
        {
            var bad = new List<string>(); int n = Routes(Level()).Count;
            for (int k = 0; k < n; k++)
            {
                var r = new Raid(4, 1, false, 4, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
                var rt = Routes(r.Level)[k];
                r.Dev.God = true; r.WavesOn = false;
                var m = r.Mechs[0]; int top = r.Nav.NodeAt(rt.Tx, rt.Ty, rt.Tz), foot = r.Nav.NodeAt(rt.Fx, rt.Fy, rt.Fz);
                if (top < 0 || foot < 0) { bad.Add($"{rt.Name}: no node"); continue; }
                m.X = r.Nav.NX[top] + 0.5f; m.Z = r.Nav.NZ[top] + 0.5f; m.Y = r.Nav.NY[top]; m.Vx = m.Vy = m.Vz = 0; m.Grounded = true;
                for (int h = 0; h < m.HistX.Length; h++) { m.HistX[h] = m.X; m.HistZ[h] = m.Z; }
                var ws = new List<Enemy>();
                foreach (int dz in new[] { 0, 3 })
                {
                    var w = r.SpawnAt(EnemyKind.Walker, false, r.Nav.NX[foot] + 0.5f, r.Nav.NZ[foot] + 0.5f + dz);
                    w.Dropping = false; w.Vy = 0; w.Y = r.Nav.NY[foot]; w.Hp = w.MaxHp = 9999; w.Cd = 99; w.SprintCd = 99; w.StompCd = 99;
                    ws.Add(w);
                }
                bool reached = false;
                for (int i = 0; i < (int)(20 * FixedClock.Hz) && !reached; i++)
                {
                    m.CampN = 0; m.CampT = 0;
                    r.Step(new[] { PilotInput.Make(0, 0, m.X - 40, m.Y + HlTune.EyeHeight, m.Z, 0) }); r.Events.Clear();
                    foreach (var w in ws)
                        if (Math.Abs(w.Y - m.Y) < 2f && (w.X - m.X) * (w.X - m.X) + (w.Z - m.Z) * (w.Z - m.Z) <= HlTune.WalkerEngage * HlTune.WalkerEngage) reached = true;
                }
                if (!reached) bad.Add($"{rt.Name}: no walker reached the mech on the top in 20 s");
            }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        // A mech on foot reaches all three relays (a Roof relay by its jet cell, as the autopilot walks), the terminal and the extraction point from the insertion,
        // on the nav a mech uses. The pair's long scripted run (CoopReplay TandemRevivePair) showed the pair splicing all 3 relays and reaching the terminal; this
        // pins that on the map itself.
        [Test]
        public void AMechOnFoot_ReachesAllThreeRelays_TheTerminalAndTheExtractionPoint_FromTheInsertion()
        {
            var r = new Raid(4, 1, false, 4, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1); var nav = r.Nav; var lv = r.Level;
            Assert.AreEqual(3, r.Relays.Count, "the map's 3 relays (GDD-D197)");
            int from = nav.NodeAt(lv.Route[0][0] + 0.5f, 1f, lv.Route[0][2] + 0.5f); Assert.GreaterOrEqual(from, 0, "the insertion has a node");
            var f = new Nav.Field(); nav.Flow(f, new List<int> { from });   // the field from the insertion: PathMetres is the distance of a node to it
            var bad = new List<string>();
            void Check(string what, float x, float y, float z)
            {
                int n = nav.NodeAt(x, y, z);
                if (n < 0) { bad.Add($"{what}: no node at {x:0},{y:0},{z:0}"); return; }
                float m = nav.PathMetres(f, n);
                if (m == float.MaxValue) bad.Add($"{what}: no walk from the insertion to {x:0},{y:0},{z:0}");
            }
            foreach (var g in r.Relays)
            {
                if (g.Kind == RelayKind.Roof && g.HasJet) Check($"relay {g.Index} (roof, jet cell)", g.JetX, g.JetY + 1, g.JetZ);
                else Check($"relay {g.Index} ({g.Kind})", g.X, g.Floor + 1, g.Z);
            }
            Check("terminal", lv.Extract[0] + 0.5f, lv.Extract[1] + 1f, lv.Extract[2] + 0.5f);
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }
    }
}
