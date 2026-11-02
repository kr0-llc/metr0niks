using System;
using Metr0niks.Core;

namespace Hardlight.Sim
{
    // The mech's movement and combat numbers a raid reads, as one instance passed in when the raid is built
    // (new Raid(..., move: X)), the way RulesProfile is. Defaults are HlTune's constants, so a raid built without one
    // behaves and hashes exactly as before. A raid with a changed tune hashes differently (Raid.StateHash). The Lab may
    // edit fields on its own instance while it runs; a normal raid treats it as read-only. Not here: MechScale (it sizes
    // the mech, the view and the hit boxes) and every number that is not listed.
    // Pile damage per grade is PileMult (the multiplier on PileDmg); there is no per-grade PileDmg constant.
    public sealed class HlMoveTune
    {
        public float MechSpeed = HlTune.MechSpeed, MechAccelTime = HlTune.MechAccelTime, Gravity = HlTune.Gravity;
        public float LegTurn = HlTune.LegTurn, TorsoTurn = HlTune.TorsoTurn;
        public float DashSpeed = HlTune.DashSpeed, DashTime = HlTune.DashTime, DashHeat = HlTune.DashHeat;
        public float JetVy = HlTune.JetVy, JetTime = HlTune.JetTime, JetGravity = HlTune.JetGravity, JetCooldown = HlTune.JetCooldown, JetHeat = HlTune.JetHeat, JetPush = HlTune.JetPush;
        public float GunRate = HlTune.GunRate, GunDmg = HlTune.GunDmg, GunSpread = HlTune.GunSpread, GunHeat = HlTune.GunHeat;
        public float PileDmg = HlTune.PileDmg, PileReach = HlTune.PileReach;
        public float PileMultPerfect = HlTune.PileMult(Grade.Perfect), PileMultGood = HlTune.PileMult(Grade.Good), PileMultMiss = HlTune.PileMult(Grade.Miss);
        public float PileKnockPerfect = HlTune.PileKnock(Grade.Perfect), PileKnockGood = HlTune.PileKnock(Grade.Good), PileKnockMiss = HlTune.PileKnock(Grade.Miss);
        public float DroneHp = HlTune.DroneHp, DroneSpeed = HlTune.DroneSpeed, DroneFireEvery = HlTune.DroneFireEvery, DroneShotDmg = HlTune.DroneShotDmg, DroneShotSpeed = HlTune.DroneShotSpeed;
        public float WalkerHp = HlTune.WalkerHp, WalkerSpeed = HlTune.WalkerSpeed, WalkerDmg = HlTune.WalkerDmg, WalkerChargeSpeed = HlTune.WalkerChargeSpeed;

        public static readonly HlMoveTune Default = new HlMoveTune();   // never edit; use With

        public float PileMult(Grade g) => g == Grade.Perfect ? PileMultPerfect : g == Grade.Good ? PileMultGood : PileMultMiss;
        public float PileKnock(Grade g) => g == Grade.Perfect ? PileKnockPerfect : g == Grade.Good ? PileKnockGood : PileKnockMiss;

        public HlMoveTune With(Action<HlMoveTune> edit) { var c = (HlMoveTune)MemberwiseClone(); edit(c); return c; }

        // Hashed by Raid.StateHash only when the tune is not the default, so default raids keep their old hashes.
        // MechSpeed is hashed by the raid already (Raid.MechSpeed), so it is left out here.
        public void Hash(ref StateHasher h)
        {
            h.F(MechAccelTime); h.F(Gravity); h.F(LegTurn); h.F(TorsoTurn); h.F(DashSpeed); h.F(DashTime); h.F(DashHeat);
            h.F(JetVy); h.F(JetTime); h.F(JetGravity); h.F(JetCooldown); h.F(JetHeat); h.F(JetPush);
            h.F(GunRate); h.F(GunDmg); h.F(GunSpread); h.F(GunHeat); h.F(PileDmg); h.F(PileReach);
            h.F(PileMultPerfect); h.F(PileMultGood); h.F(PileMultMiss); h.F(PileKnockPerfect); h.F(PileKnockGood); h.F(PileKnockMiss);
            h.F(DroneHp); h.F(DroneSpeed); h.F(DroneFireEvery); h.F(DroneShotDmg); h.F(DroneShotSpeed);
            h.F(WalkerHp); h.F(WalkerSpeed); h.F(WalkerDmg); h.F(WalkerChargeSpeed);
        }

        public bool IsDefault
        {
            get { var a = StateHasher.Start(); Hash(ref a); var b = StateHasher.Start(); Default.Hash(ref b); return a.Value == b.Value; }
        }
    }
}
