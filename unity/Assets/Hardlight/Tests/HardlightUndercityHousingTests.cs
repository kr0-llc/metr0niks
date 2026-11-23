using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity pass B: the housing plan (UndercityHousing.Place), pure. One rule per test. Kit pieces come from ASSET-102's packs and are recorded
    // per piece (Pack, Piece) for the view.
    public class HardlightUndercityHousingTests
    {
        static readonly int[] Seeds = { 1, 2, 4, 42, 99 };
        static District district;
        static District D => district ??= new District(4, new List<HlEvent>());

        static List<UcHousePiece> Of(int s) => UndercityHousing.Place(RaidGen.Generate(s));

        [Test]
        public void EveryLotGetsABaseAMiddleAndATopPiece()
        {
            foreach (int s in Seeds)
            {
                var lv = RaidGen.Generate(s); var list = UndercityHousing.Place(lv);
                for (int li = 0; li < lv.Under.Lots.Count; li++)
                {
                    bool b = false, m = false, t = false;
                    foreach (var p in list) if (p.Lot == li) { b |= p.Course == UcCourse.Base; m |= p.Course == UcCourse.Middle; t |= p.Course == UcCourse.Top; }
                    Assert.IsTrue(b && m && t, $"seed {s} lot {li}: base {b} middle {m} top {t}");
                }
            }
        }

        [Test]
        public void AcUnitsSitOnFloorLinesAndBayColumns_SeatedWithin03m()
        {
            foreach (int s in Seeds)
            {
                var lv = RaidGen.Generate(s);
                foreach (var p in UndercityHousing.Place(lv))
                {
                    if (p.Shape != UcHouse.AcUnit) continue;
                    var l = lv.Under.Lots[p.Lot];
                    float bottom = p.Pos.y - p.Size.y * 0.5f;
                    Assert.AreEqual(0, (Mathf.RoundToInt(bottom) - l.Base) % 3, $"seed {s}: AC at {p.Pos} off a floor line");
                    Assert.Less(Mathf.Abs(bottom - Mathf.Round(bottom)), 0.25f);
                    float along = p.Dir < 2 ? p.Pos.z - l.Z : p.Pos.x - l.X;
                    Assert.AreEqual(2f, ((along % 4f) + 4f) % 4f, 0.01f, $"seed {s}: AC at {p.Pos} off its bay column");
                    float face = p.Dir == 0 ? l.X + l.W : p.Dir == 1 ? l.X : p.Dir == 2 ? l.Z + l.D : l.Z;
                    float back = (p.Dir < 2 ? p.Pos.x : p.Pos.z) - HlDressingOut(p.Dir) * p.Size.z * 0.5f;
                    Assert.LessOrEqual(Mathf.Abs(back - face), 0.3f, $"seed {s}: AC at {p.Pos} not seated");
                }
            }
        }
        static float HlDressingOut(int dir) => dir == 0 || dir == 2 ? 1f : -1f;

        [Test]
        public void CrownsStandInsideTheirRoof2mBack()
        {
            foreach (int s in Seeds)
            {
                var lv = RaidGen.Generate(s);
                foreach (var p in UndercityHousing.Place(lv))
                {
                    if (p.Shape != UcHouse.Crown) continue;
                    var l = lv.Under.Lots[p.Lot];
                    int rx = l.Kind == UcLotKind.Tower ? l.ShaftX : l.X, rz = l.Kind == UcLotKind.Tower ? l.ShaftZ : l.Z, rw = l.Kind == UcLotKind.Tower ? l.ShaftW : l.W, rd = l.Kind == UcLotKind.Tower ? l.ShaftD : l.D;
                    Assert.GreaterOrEqual(p.Pos.x - p.Size.x * 0.5f, rx + 2 - 0.01f); Assert.LessOrEqual(p.Pos.x + p.Size.x * 0.5f, rx + rw - 2 + 0.01f);
                    Assert.GreaterOrEqual(p.Pos.z - p.Size.z * 0.5f, rz + 2 - 0.01f); Assert.LessOrEqual(p.Pos.z + p.Size.z * 0.5f, rz + rd - 2 + 0.01f);
                }
            }
        }

        // EX-3: a crown never hides a sniper: none stands on a roof chunk's 9 perch cells (the district's real chunks).
        [Test]
        public void NoCrownOrRoofShackOnASniperPerchCell()
        {
            var perches = UndercityHousing.PerchCells(D.Level, D);
            foreach (var p in UndercityHousing.Place(D))
            {
                if (p.Shape != UcHouse.Crown && p.Shape != UcHouse.RoofShack) continue;
                for (int z = Mathf.FloorToInt(p.Pos.z - p.Size.z * 0.5f); z < Mathf.CeilToInt(p.Pos.z + p.Size.z * 0.5f); z++)
                    for (int x = Mathf.FloorToInt(p.Pos.x - p.Size.x * 0.5f); x < Mathf.CeilToInt(p.Pos.x + p.Size.x * 0.5f); x++)
                        Assert.IsFalse(perches.Contains(((long)x << 20) | (uint)z), $"{p.Shape} at {p.Pos} on perch cell {x},{z}");
            }
        }

        // Nothing in a street's 16 m fight lane below 12 m.
        [Test]
        public void NothingInThe16mLaneBelow12m()
        {
            foreach (int s in Seeds)
            {
                var lv = RaidGen.Generate(s);
                foreach (var p in UndercityHousing.Place(lv))
                {
                    if (p.Course == UcCourse.Backdrop || p.Pos.y - p.Size.y * 0.5f >= 12f || p.Shape == UcHouse.GateArch) continue;
                    float z0 = p.Pos.z - (p.Dir >= 2 ? p.Size.z : p.Dir >= 0 ? p.Size.x : p.Size.z) * 0.5f, z1 = 2 * p.Pos.z - z0;
                    foreach (int st in lv.Streets)
                    {
                        float l0 = st + (RaidGen.St - UndercityHousing.Lane) * 0.5f, l1 = l0 + UndercityHousing.Lane;
                        Assert.IsFalse(z1 > l0 + 0.01f && z0 < l1 - 0.01f && p.Pos.x < lv.AvA, $"seed {s}: {p.Shape} at {p.Pos} in the lane of street {st}");
                    }
                }
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameList()
        {
            var a = Of(7); var b = Of(7);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Pos, b[i].Pos); Assert.AreEqual(a[i].Piece, b[i].Piece); }
        }

        // CP-3, EX-6: the vault-face lot keeps its State look: no storefront, neon frame, garbage or AC on it.
        [Test]
        public void TheVaultFaceLotGetsNoShopfrontSignOrAc()
        {
            int lots = 0;
            foreach (int s in Seeds)
            {
                var lv = RaidGen.Generate(s);
                foreach (var p in UndercityHousing.Place(lv))
                {
                    if (p.Lot < 0 || !lv.Under.Lots[p.Lot].VaultFace) continue;
                    Assert.IsFalse(p.Shape == UcHouse.Storefront || p.Shape == UcHouse.NeonFrame || p.Shape == UcHouse.AcUnit || p.Shape == UcHouse.Garbage, $"seed {s}: {p.Shape} on the vault lot");
                }
                foreach (var l in lv.Under.Lots) if (l.VaultFace) lots++;
            }
            Assert.Greater(lots, 0, "no seed flagged a vault-face lot");
        }

        // EX-5: the walled roof's walkable middle (6 m in from its edges) is free of shacks.
        [Test]
        public void TheWalledRoofsMiddleIsFreeOfShacks()
        {
            foreach (int s in Seeds)
            {
                var lv = RaidGen.Generate(s);
                foreach (var p in UndercityHousing.Place(lv))
                {
                    if (p.Shape != UcHouse.RoofShack) continue;
                    var l = lv.Under.Lots[p.Lot];
                    bool inMiddle = p.Pos.x - 2 >= l.X + 6 && p.Pos.x + 2 <= l.X + l.W - 6 && p.Pos.z - 2 >= l.Z + 6 && p.Pos.z + 2 <= l.Z + l.D - 6;
                    Assert.IsFalse(inMiddle, $"seed {s}: a shack in the walled roof's middle at {p.Pos}");
                }
            }
        }

        // CP-5: no red on the gate, the tower or the water tower (red is the State's only); the kit lists carry no red drum.
        [Test]
        public void NoRedOnTheGateTheTowerOrTheWaterTower()
        {
            foreach (var p in Of(4))
            {
                if (p.Shape == UcHouse.GateArch || p.Shape == UcHouse.WaterTower || p.Shape == UcHouse.TowerSkin)
                    Assert.IsTrue(p.Tone == UcTone.Terracotta || p.Tone == UcTone.Ochre || p.Tone == UcTone.Cream || p.Tone == UcTone.Rust, $"{p.Shape} tone {p.Tone}");
                StringAssert.DoesNotContain("Red", p.Piece);
            }
        }

        // Every piece names a kit piece of its shape's list, and the kit is kr0's ASSET-102 packs (pack_12 and pack_03 left out on purpose).
        [Test]
        public void EveryPieceNamesAKitPieceOfItsShape()
        {
            foreach (var p in Of(42))
            {
                CollectionAssert.Contains(UndercityHousing.Kit.Of(p.Shape), p.Pack + "|" + p.Piece, $"{p.Shape}");
                Assert.AreNotEqual("pack_12_hospital_propaganda", p.Pack); Assert.AreNotEqual("pack_03_highways", p.Pack);
            }
        }

        // The pack_02 skyline stands 40 m or more past the west edge (never in the play space or the chase camera's spot).
        [Test]
        public void TheBackdropStandsPastTheWestEdge()
        {
            int n = 0;
            foreach (var p in Of(4)) if (p.Shape == UcHouse.Backdrop) { n++; Assert.LessOrEqual(p.Pos.x + p.Size.x * 0.5f, -UndercityHousing.BackdropFrom + 0.01f); }
            Assert.Greater(n, 4);
        }

        // The corner tower: one or two per district, on a corner lot, its shaft over voxels (cyberpunk_tower scaled within 20%).
        [Test]
        public void TheCornerTowerHasVoxelsUnderItsSkin()
        {
            foreach (int s in Seeds)
            {
                var lv = RaidGen.Generate(s, 1, null, new UndercityGen.Tune { Kit = false }); int towers = 0;   // 2026-11-23: the corner tower is pass B's lot kind; the pass B builder is run explicitly (the default Tune builds pass C kit lots)
                foreach (var l in lv.Under.Lots)
                {
                    if (l.Kind != UcLotKind.Tower) continue;
                    towers++;
                    Assert.IsTrue(l.Corner);
                    Assert.AreNotEqual(0, lv.Grid.Get(l.ShaftX + l.ShaftW / 2, l.ShaftTop - 2, l.ShaftZ + l.ShaftD / 2), $"seed {s}: no shaft voxels");
                    float sx = l.ShaftW / 10f, sz = l.ShaftD / 8.5f, sy = l.ShaftTop / 28f;
                    foreach (float k in new[] { sx, sz, sy }) Assert.IsTrue(k >= 0.8f && k <= 1.21f, $"seed {s}: tower scale {k}");
                }
                Assert.IsTrue(towers >= 1 && towers <= 2, $"seed {s}: {towers} towers");
            }
        }
    }
}
