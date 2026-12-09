using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // Co-op revive, off by default (GDD-D152: Rules.ReviveAtClear; a rare item may turn it on later) (GDD Co-op "Partner down and revive"; sim.js revive()). At the clear of waves 1 to 4 (the wave-4 clear runs it as the
    // extraction point lights), each down mech comes back beside the living mech with the most raid scrap that
    // holds Revive.Price; that mech pays it. Never on the wave-5 clear or the charge's end, never solo (GDD-D102: no Overtime check).
    public sealed partial class Raid
    {
        // Open question 2 of the G plan: a mech whose pilot left the room is revived like any down mech (the sim cannot see a connection).
        // Open question 3: the revived pilot keeps Bandwidth; heat, the ring and the combo start over (ReviveReset).
        internal void reviveCheck()
        {
            if (!Rules.ReviveAtClear) return;   // GDD-D152: no revive at wave clears; the path stays for a future rare revive item
            if (Mechs.Count < 2) return;   // solo never revives
            int price = Revive.Price(Rules, LevelNo);
            bool any = false;
            foreach (var d in Mechs)
            {
                if (!d.Dead) continue;
                Mech payer = null, richest = null;
                foreach (var q in Mechs)
                {
                    if (q.Dead) continue;
                    if (richest == null || q.Scrap > richest.Scrap) richest = q;
                    if (q.Scrap >= price && (payer == null || q.Scrap > payer.Scrap)) payer = q;
                }
                if (payer == null)
                {
                    Emit(HlEv.ReviveShort, d.Idx, richest != null ? richest.Idx : -1, richest != null ? richest.Scrap : 0, 0, 0, price);
                    continue;
                }
                payer.Scrap -= price;
                var st = Stats.At(payer.Idx, Row); st.ReviveSpent += price; st.Revives++;
                standBeside(d, payer);
                ReviveReset(d);
                any = true;
                Emit(HlEv.Revived, d.Idx, payer.Idx, d.X, d.Y, d.Z, price);
            }
            if (any) RefreshFlow();   // the enemies hunt the revived mech too
        }

        // The nav node nearest a point ReviveSide to the payer's right, within ReviveNear of the payer and ReviveFloor of its floor, with room
        // for the body; with none, the floor under the payer (the mechs push apart). No random draw: both machines pick the same node.
        void standBeside(Mech d, Mech s)
        {
            Forward(s.Leg, out float fx, out float fz);
            float tx = s.X + fz * HlTune.ReviveSide, tz = s.Z - fx * HlTune.ReviveSide;
            float near2 = HlTune.ReviveNear * HlTune.ReviveNear, bd = float.MaxValue;
            float gy = FloorAt(s.X, s.Z, Move.MechRadius, s.Y);   // the floor under the payer: it may be mid-jet when the wave clears
            float bx = s.X, by = gy, bz = s.Z;
            for (int n = 0; n < Nav.Count; n++)
            {
                if (!Nav.Alive[n] || Math.Abs(Nav.NY[n] - gy) > HlTune.ReviveFloor) continue;
                float x = Nav.NX[n] + 0.5f, z = Nav.NZ[n] + 0.5f;
                if (Dist2(x, z, s.X, s.Z) > near2) continue;
                float y = FloorAt(x, z, Move.MechRadius, Nav.NY[n]);
                if (Math.Abs(y - gy) > HlTune.ReviveFloor || Blocked(x, z, y, Move.MechRadius, Move.MechHeight)) continue;
                float dd = Dist2(x, z, tx, tz);
                if (dd < bd) { bd = dd; bx = x; by = y; bz = z; }
            }
            d.X = bx; d.Y = by; d.Z = bz;
            d.Leg = s.Leg; d.Aim = s.Aim; d.AimX = s.AimX; d.AimY = s.AimY; d.AimZ = s.AimZ;
            for (int k = 0; k < d.HistX.Length; k++) { d.HistX[k] = d.X; d.HistZ[k] = d.Z; }
        }

        // What a revive clears (sim.js revive(): hp, heat, lockout, ring, retract, ATB, Overclock, combo x1). Kept: Bandwidth, the loadout, Taken
        // (wear) and the raid scrap the mech still carries. Kept on purpose, as they stood at the death (they only count down while alive):
        // AbilCd (the shoulder active's cooldown), the plasma meter BeamE, BeamLock and BeamCool, the gun's Cool, Prev
        // (last buttons: a button held through the death is not a fresh press) and PrevPower.
        internal void ReviveReset(Mech d)
        {
            d.Dead = false; d.Armor = Revive.Armor(Rules, d.MaxArmor);
            d.Vx = d.Vz = d.Vy = 0; d.Grounded = true; d.JetReady = true; d.AirDashReady = true; d.LedgeReady = true; d.LedgeCd = 0;
            d.Heat = 0; d.Over = 0; d.Ring = -1; d.Atb = 0; d.Retract = 0; d.PileT = 0;
            d.DashT = 0; d.DashCd = 0; d.Running = d.RunOn = false; d.JetT = 0; d.JetCd = 0; d.ShoveT = 0; d.ShoveX = d.ShoveZ = 0; d.LandCd = 0; d.PingCd = 0;
            if (d.Overclock > 0) Emit(HlEv.OverclockEnd, d.Idx, 0, d.X, d.Y, d.Z);   // GDD-D107: a death's leftover Overclock ends here, so a view waiting on the event clears it
            winchDrop(d, 4); d.WinchGrace = 0;   // GDD-D168 (EX-3): nothing of the old latch survives a revive
            d.Overclock = 0; d.Beaming = false; d.ActivateT = 0; d.Still = false; d.UnhitT = 0; d.NaniteAcc = 0;
            setCombo(d, 1); d.ComboT = 0;
            foreach (var e in Enemies) if (e.Alive && e.Kind == EnemyKind.Tick && e.Latch == d.Idx) { e.Latch = -1; e.T = 0; }   // nothing still rides it
        }
    }
}
