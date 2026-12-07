using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Mission;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D206 views (plan design/plans/2026-11-25-shootable-hazards.md sections 5 and 6): the crew hazards' tells in an Uplink and a Sabotage, the
    // burst and live cues, the "xN" kill tag for every kind, the personal warning, the Sabotage alarm tag, the Netsight layer's words and overlap
    // count, and the Krew's lure line. Views only: the tests set records and state by hand or feed events; no rule is stepped; no feel, so no audio.
    public class HardlightCrewHazardFeelTests
    {
        readonly List<GameObject> made = new List<GameObject>();
        [TearDown] public void TearDown() { foreach (var g in made) if (g != null) Object.DestroyImmediate(g); made.Clear(); FeelSettings.Reduced = false; Loc.Set(Lang.En); }

        static Raid Uplink(int players = 1) => new Raid(RaidSpec.Uplink(1), HlTune.Seed, players, false);
        static Raid Sabotage() => new Raid(RaidSpec.Strike(2), 77, 1, true, 4);

        // A hazard 20 m east of pilot 0: its trigger a 3 m box 4 m up; a burst's disc r 10 round the area's centre, or a 10 m square for the rest.
        static ConvoyHazardRec Rec(Raid r, HazardKind kind, int id = 7)
        {
            var m = r.Mechs[0];
            float cx = m.X + 20f, cz = m.Z, y = m.Y; int ix = Mathf.FloorToInt(cx), iz = Mathf.FloorToInt(cz);
            var rec = new ConvoyHazardRec { Id = id, Kind = kind, TX = cx - 1.5f, TY = y + 4f, TZ = cz - 1.5f, TW = 3f, TH = 3f, TD = 3f };
            if (kind == HazardKind.Burst) { rec.DX = cx; rec.DY = y + Raid.BurstUp; rec.DZ = cz; rec.DR = 10f; }
            else rec.Rects = new[] { new HazardRect { X0 = ix - 5, Z0 = iz - 5, X1 = ix + 5, Z1 = iz + 5, Y = y } };
            return rec;
        }

        static Raid With(Raid r, params HazardKind[] kinds)
        {
            var recs = new ConvoyHazardRec[kinds.Length];
            for (int i = 0; i < kinds.Length; i++) recs[i] = Rec(r, kinds[i], 7 + i);
            r.SetConvoyMap(new ConvoyMap { Hazards = recs });
            return r;
        }

        CrewHazardView View(Raid r)
        {
            var go = new GameObject("crew hazard view test"); made.Add(go);
            var v = go.AddComponent<CrewHazardView>(); v.Init(null, null); v.Bind(r); return v;
        }

        static HlEvent Ev(HlEv t, int a, int b, float v = 0f) => new HlEvent { Type = t, A = a, B = b, V = v };

        static Enemy Walker(Raid r, int id, float x, float z)
        {
            var e = new Enemy { Id = id, Kind = EnemyKind.Walker, Alive = true, Hp = 10f, MaxHp = 10f, H = 3f, X = x, Y = r.Mechs[0].Y, Z = z };
            r.Enemies.Add(e); return e;
        }

        // ---- the tells in every mission

        [Test] public void Tells_AreBuilt_InAnUplink()
        {
            var r = With(Uplink(), HazardKind.Burst); var v = View(r); v.Tick(1f / 60f, r, 0);
            Assert.IsNotNull(v.Tells); Assert.AreEqual(1, v.Tells.HazardViews);
            Assert.IsTrue(v.Tells.MarkerShown(0)); Assert.IsFalse(v.Tells.DiscShown(0), "GDD-D247 (2): no floor zone while armed");
            Assert.IsTrue(r.DevTripHazard(0)); v.Tick(1f / 60f, r, 0);
            Assert.IsTrue(v.Tells.DiscShown(0), "a burst's area is its disc, drawn through the tell");
        }

        // kr0 2026-12-07 (bb87ab33, 95f5fe01): an Undercity prop's charge goes up on the fire (debris, flash, punch), once a fire; no zone while armed
        [Test] public void AProp_BlastsOnItsFire_AndShowsNoZoneWhileArmed()
        {
            var r = Uplink(); var rec = Rec(r, HazardKind.Drop); rec.Name = "U2"; r.SetConvoyMap(new ConvoyMap { Hazards = new[] { rec } });
            var v = View(r); v.Tick(1f / 60f, r, 0);
            Assert.IsFalse(v.Tells.FootShown(0), "no floor zone while armed");
            v.OnSim(Ev(HlEv.HazardFire, rec.Id, (int)HazardKind.Drop), r);
            Assert.AreEqual(1, v.Tells.PropBlasts);
            var bare = With(Uplink(), HazardKind.Drop); var w = View(bare);
            w.OnSim(Ev(HlEv.HazardFire, 7, (int)HazardKind.Drop), bare);
            Assert.AreEqual(0, w.Tells.PropBlasts, "a record with no prop has no charge to blow");
        }

        [Test] public void Tells_AreBuilt_InASabotage()
        {
            var r = With(Sabotage(), HazardKind.Drop); var v = View(r); v.Tick(1f / 60f, r, 0);
            Assert.IsNotNull(v.Tells); Assert.IsFalse(v.Tells.FootShown(0), "GDD-D247 (2): no floor zone while armed");
            Assert.IsTrue(r.DevTripHazard(0)); v.Tick(1f / 60f, r, 0);
            Assert.IsTrue(v.Tells.FootShown(0), "the footprint through the tell");
        }

        [Test] public void NoView_WithoutRecords_OrInAConvoy()
        {
            Assert.IsTrue(CrewHazardView.Active(Uplink()), "the Undercity arms U1 to U6 (GDD-D206 slice C)");
            var bare = Uplink(); bare.SetConvoyMap(new ConvoyMap { Hazards = new ConvoyHazardRec[0] });
            Assert.IsFalse(CrewHazardView.Active(bare), "no records");
            var c = new Raid(RaidSpec.Convoy(2), 4, 1, true, 4); c.SetConvoyMap(new ConvoyMap { Hazards = new[] { Rec(c, HazardKind.Drop) } });
            Assert.IsFalse(CrewHazardView.Active(c), "the Convoy's hazards are ConvoyView's");
        }

        [Test] public void Trigger_GrowsWithRange_SoItReadsAt140m()
        {
            Assert.AreEqual(1f, CrewHazardFeel.Reach(10f));
            Assert.Greater(CrewHazardFeel.Reach(140f) * 1.1f, 3f, "about a 3 m lamp at 140 m");
            var r = With(Uplink(), HazardKind.Pour); var v = View(r);
            r.Mechs[0].X -= 110f; v.Tick(1f / 60f, r, 0);
            Assert.IsTrue(v.Tells.MarkerShown(0), "lit at 130 m");
            Assert.Greater(v.Tells.DiamondSize(0), 3f);
        }

        // ---- burst and live

        [Test] public void Burst_FiresOnce_AndItsRingsAreGoneBy700ms()
        {
            var r = With(Uplink(), HazardKind.Burst); var v = View(r);
            v.OnSim(Ev(HlEv.HazardFire, 7, (int)HazardKind.Burst), r);
            Assert.AreEqual(1, v.Tells.BurstsFired); Assert.IsTrue(v.Tells.FireballShown(0)); Assert.IsTrue(v.Tells.ShockShown(0));
            Assert.IsFalse(v.Tells.SheetShown(0), "no slag sheet for a burst");
            for (int i = 0; i < 42; i++) v.Tick(1f / 60f, r, 0);
            Assert.IsFalse(v.Tells.FireballShown(0)); Assert.IsFalse(v.Tells.ShockShown(0));
        }

        [Test] public void Burst_HoldsTheFrame_OnlyForACrowd()
        {
            Assert.AreEqual(0f, CrewHazardFeel.BurstHold(1));
            Assert.Greater(CrewHazardFeel.BurstHold(2), 0f);
            Assert.LessOrEqual(CrewHazardFeel.BurstHold(20), 0.12f);
            Assert.Greater(CrewHazardFeel.BurstShake(5f), CrewHazardFeel.BurstShake(150f));
        }

        [Test] public void Cues_BurstBooms_LiveZaps()
        {
            var b = ConvoyHazardFeel.For(Ev(HlEv.HazardFire, 7, (int)HazardKind.Burst)); Assert.AreEqual(Sfx.Boom, b.Sound); Assert.AreEqual(0.6f, b.Pitch, 1e-4f);
            Assert.AreEqual(Sfx.BlackoutZap, ConvoyHazardFeel.For(Ev(HlEv.HazardFire, 7, (int)HazardKind.Live)).Sound);
        }

        [Test] public void Live_ArcsCrawl_At2Hz_UnderTheStrobeLine()
        {
            Assert.LessOrEqual(CrewHazardFeel.ArcHz, 2.5f);
            var r = With(Uplink(), HazardKind.Live); var v = View(r);
            r.Hazards[0].State = HazardState.Live;
            v.OnSim(Ev(HlEv.HazardFire, 7, (int)HazardKind.Live), r);
            Assert.AreEqual(1, v.Tells.LivesFired);
            for (int i = 0; i < 50; i++) v.Tick(1f / 60f, r, 0);
            Assert.AreEqual(CrewHazardFeel.Arcs, v.Tells.ArcsShown(0));
            Assert.AreEqual(2, v.Tells.Crackles, "a crackle on each arc step: two steps in 0.83 s");
            Assert.IsTrue(v.Tells.FootShown(0), "the live floor shows while it burns");
        }

        [Test] public void Live_ArcsStill_WithReducedEffects() { for (float t = 0f; t < 3f; t += 0.1f) Assert.AreEqual(0, CrewHazardFeel.ArcStep(t, true)); }

        [Test] public void Live_EndsItsArcs_OnHazardEnd()
        {
            var r = With(Uplink(), HazardKind.Live); var v = View(r);
            r.Hazards[0].State = HazardState.Live; v.Tick(0.1f, r, 0);
            Assert.Greater(v.Tells.ArcsShown(0), 0);
            r.Hazards[0].State = HazardState.Spent; v.OnSim(Ev(HlEv.HazardEnd, 7, (int)HazardKind.Live), r); v.Tick(0.1f, r, 0);
            Assert.AreEqual(0, v.Tells.ArcsShown(0));
        }

        [Test] public void Live_Pulse_FlashesAnEnemysFeet_AndTheCueTableIsSilentForIt()
        {
            var r = With(Uplink(), HazardKind.Live); var v = View(r);
            var e = Ev(HlEv.EnemyHit, 500, Raid.LiveHitB);
            v.OnSim(e, r);
            Assert.AreEqual(1, v.Tells.LiveFlashes);
            Assert.IsTrue(HazardCues.Owns(e), "no click per pulse");
            Assert.IsTrue(HazardCues.Owns(Ev(HlEv.MechHit, 0, Raid.LiveMechB)), "no clang per pulse on a mech");
        }

        [Test] public void Live_OnMyMech_OneEntryNotOnePerPulse()
        {
            var r = With(Uplink(2), HazardKind.Live); var v = View(r);
            for (int i = 0; i < 5; i++) v.OnSim(Ev(HlEv.MechHit, 0, Raid.LiveMechB), r);
            Assert.AreEqual(1, v.Tells.LiveEntries);
            v.OnSim(Ev(HlEv.MechHit, 1, Raid.LiveMechB), r);
            Assert.AreEqual(1, v.Tells.LiveEntries, "a partner's pulse is theirs");
        }

        // ---- the kill tag (GF-7)

        [Test] public void KillTag_ReadsxN_ForEveryKind_DropKeepsCrushed()
        {
            foreach (var k in new[] { HazardKind.Pour, HazardKind.Burst, HazardKind.Live, HazardKind.Sweep })
                Assert.AreEqual("x3", CrewHazardFeel.KillText(k, 3), k.ToString());
            Assert.AreEqual("CRUSHED x3", CrewHazardFeel.KillText(HazardKind.Drop, 3));
            Assert.IsNull(CrewHazardFeel.KillText(HazardKind.Burst, 0), "no kills, no tag");
        }

        [Test] public void KillTag_FromHazardEnd_InTheTrippersColour()
        {
            var r = With(Uplink(2), HazardKind.Burst); var v = View(r);
            r.Hazards[0].By = 1;
            v.OnSim(Ev(HlEv.HazardEnd, 7, (int)HazardKind.Burst, 4f), r);
            Assert.IsTrue(v.Tells.TagShowing("x4"));
            Assert.AreEqual(PartnerCard.SlotColour(1), v.Tells.TagColour("x4"));
        }

        // ---- the personal warning (GF-8)

        [Test] public void Warning_ShowsOnlyOnTheMechStandingInATrippedArea()
        {
            var r = With(Uplink(2), HazardKind.Burst); var v = View(r); var rec = r.Hazards[0].Rec;
            var m1 = r.Mechs[1]; m1.X = rec.DX; m1.Z = rec.DZ; m1.Y = rec.DY - Raid.BurstUp;
            r.Hazards[0].State = HazardState.Tell; r.Hazards[0].TellTicks = 72;
            v.Tick(1f / 60f, r, 0);
            Assert.IsFalse(v.Tells.Warning, "pilot 0 stands outside: no warning on its client");
            v.Tick(1f / 60f, r, 1);
            Assert.IsTrue(v.Tells.Warning, "pilot 1 stands in it");
            Assert.AreEqual(1, v.Tells.Warnings);
            for (int i = 0; i < 10; i++) v.Tick(1f / 60f, r, 1);
            Assert.AreEqual(1, v.Tells.Warnings, "one sting a trip");
        }

        [Test] public void Warning_NotWhileArmed()
        {
            var r = With(Uplink(), HazardKind.Drop); var v = View(r); var a = r.Hazards[0].Rec.Rects[0];
            var m = r.Mechs[0]; m.X = (a.X0 + a.X1) * 0.5f; m.Z = (a.Z0 + a.Z1) * 0.5f;
            v.Tick(1f / 60f, r, 0);
            Assert.IsFalse(v.Tells.Warning);
        }

        // ---- the Sabotage alarm tag (EX-6)

        [Test] public void SabotageTrip_TagsTheQuietSitesAlarm()
        {
            var r = With(Sabotage(), HazardKind.Drop); var c = CrewHazardFeel.Centre(r.Hazards[0].Rec);
            r.Strikes.Add(new StrikeSite { Id = 0, G = new Garrison { Id = 0, X = c.x + 5f, Z = c.z } });
            var v = View(r);
            v.OnSim(Ev(HlEv.HazardTripped, 7, 0), r);
            Assert.AreEqual(Loc.T("hz.site", 1), v.Tells.LastSiteTag);
            StringAssert.DoesNotContain("alert", v.Tells.LastSiteTag.ToLowerInvariant(), "GDD-D191: alarm, not alert");
        }

        [Test] public void SabotageTrip_SaysNothing_OnceTheSiteHasRaisedItsAlarm()
        {
            var r = With(Sabotage(), HazardKind.Drop); var c = CrewHazardFeel.Centre(r.Hazards[0].Rec);
            r.Strikes.Add(new StrikeSite { Id = 0, G = new Garrison { Id = 0, X = c.x, Z = c.z, Alerts = 1 } });
            Assert.AreEqual(-1, CrewHazardFeel.SiteFor(r, r.Hazards[0].Rec));
        }

        // ---- Netsight (GF-4)

        [Test] public void Netsight_ArmedIsAmber_SpentIsGrey()
        {
            Assert.AreEqual(CrewHazardFeel.MapArmed, CrewHazardFeel.MapColour(HazardState.Armed));
            Assert.AreEqual(CrewHazardFeel.MapSpent, CrewHazardFeel.MapColour(HazardState.Spent));
            Assert.AreEqual(Loc.T("hz.spent"), CrewHazardFeel.MapWord(HazardKind.Burst, HazardState.Spent));
            StringAssert.Contains(Loc.T("hz.burst"), CrewHazardFeel.MapWord(HazardKind.Burst, HazardState.Armed));
        }

        [Test] public void Netsight_DecoyOverAnArmedArea_IsFlagged_NotOnceSpent()
        {
            var r = With(Uplink(), HazardKind.Drop); var c = CrewHazardFeel.Centre(r.Hazards[0].Rec);
            var hand = new[] { Power.Decoy, Power.None, Power.None };
            Assert.AreEqual(1, NetsightView.OverlapAt(r, hand, c));
            Assert.AreEqual(0, NetsightView.OverlapAt(r, hand, c + new Vector3(200f, 0f, 0f)), "far off");
            Assert.AreEqual(0, NetsightView.OverlapAt(r, new[] { Power.Supply, Power.None, Power.None }, c), "only a Decoy or a Blackout");
            r.Hazards[0].State = HazardState.Spent;
            Assert.AreEqual(0, NetsightView.OverlapAt(r, hand, c));
        }

        [Test] public void Netsight_WordsExistInSpanish()
        {
            Loc.Set(Lang.Es);
            Assert.AreNotEqual("hz.over1", CrewHazardFeel.OverlapText(1));
            StringAssert.DoesNotContain("OVER", CrewHazardFeel.OverlapText(1));
        }

        // ---- the Krew's lure line (GF-10)

        [Test] public void Lure_IsDue_WhenTwoEnemiesStandInAnArmedArea_Once()
        {
            var r = With(Uplink(), HazardKind.Burst); var rec = r.Hazards[0].Rec; var w = new HazardLureWatch();
            Walker(r, 900, rec.DX + 2f, rec.DZ);
            Assert.IsFalse(w.Step(r), "one is not a crowd");
            Walker(r, 901, rec.DX - 2f, rec.DZ);
            Assert.IsTrue(w.Step(r));
            Assert.IsFalse(w.Step(r), "once a raid");
        }

        [Test] public void Lure_NotForEnemiesMerelyInReach()
        {
            var r = With(Uplink(), HazardKind.Burst); var rec = r.Hazards[0].Rec; var w = new HazardLureWatch();
            Walker(r, 900, rec.DX + 14f, rec.DZ); Walker(r, 901, rec.DX - 14f, rec.DZ);
            Assert.IsFalse(w.Step(r));
        }

        [Test] public void Lure_HasDz33sWords_InEnglishAndSpanish()
        {
            var t = Resources.Load<TextAsset>(KrewLines.ResourcePath); Assert.IsNotNull(t);
            var k = KrewLines.Parse(t.text);
            Assert.IsTrue(k.Has(CommsBeat.HazardLure)); Assert.AreEqual(KrewSpeaker.Dz33, k.Speaker(CommsBeat.HazardLure));
            Assert.Greater(k.VariantCountEs(CommsBeat.HazardLure), 0);
            for (int i = 0; i < k.VariantCount(CommsBeat.HazardLure); i++) Assert.LessOrEqual(k.Variant(CommsBeat.HazardLure, i).Split(' ').Length, 8, "a bark");
            Loc.Set(Lang.Es);
            var es = k.Line(CommsBeat.HazardLure, 3);
            CollectionAssert.Contains(new[] { k.VariantEs(CommsBeat.HazardLure, 0), k.VariantEs(CommsBeat.HazardLure, 1), k.VariantEs(CommsBeat.HazardLure, 2) }, es);
        }
    }
}
