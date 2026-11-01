using System.Collections.Generic;

namespace Metr0niks.Sim
{
    // One input record per mech per tick (TDD Simulation): key bits W 1, A 2, S 4, D 8, Space 16, Q 32,
    // the aim point, and the two mouse buttons.
    public struct MechInput
    {
        public const int W = 1, A = 2, S = 4, D = 8, Dash = 16, Q = 32;
        public int Keys;
        public float Ax, Ay, Az;
        public bool L, R;
    }

    public enum Grade { None, Perfect, Good, Miss }
    public enum HitKind { Light, Heavy, Shoulder, Collapse, Hazard, Enemy, Pod }

    public struct Src
    {
        public int By;          // mech index, -1 for nobody
        public HitKind Kind;
        public Grade Grade;
        public float Pow, Resist;
        public bool Pile, Blast;   // Blast: a hazard hit that is an explosion (a Scuttler's), which a Bulwark's shield stops
    }

    public sealed class Mech
    {
        public int Idx;
        public float X, Y, Z, Vx, Vy, R, H;
        public float Hp, MaxHp, Taken;
        public float Spd, Acc, LegT, TorT, DmgMul = 1, AtbRate = 1, Drain, HeatMul = 1, Magnet;
        public float Leg, Aim, Step;
        public float Heat, Over, Cool, Dash, DashCd, Flash, Muzzle, Oc, Calm;
        public float Atb, Ring = -1, Retract, PileT, Cue;
        public Grade PileRes;
        public bool RPrev, RDown, QPrev;
        public float Sq;   // shoulder (mortar) recharge
        public int Combo = 1; public float ComboT;
        public int MkN; public int MkT = -100000;
        public int ScrapHeld;
        public float Ax, Ay, Az;
        public float[] Field;
        public bool Alive => Hp > 0;
    }

    public enum EnemyKind { Bot, Loader, Sniper, Scuttler, Bulwark, Pack }   // Pack is a queue entry only: four Scuttlers land together
    public enum EState { Patrol, Engage, SeekPod, Tell, Charge, Recover, Perch, Jump, Fall, Flash }

    public sealed class Enemy
    {
        public int Id;
        public EnemyKind Kind;
        public float X, Y, Z, Vx, Vy, Vz, R, H, Hp, MaxHp;
        public float Head, Aim, Step, Flash, Slow, Stag;
        public EState State;
        public bool Dropping, Armored;
        public bool Frail, NoPods, Blown;   // Frail: dies to any Perfect. NoPods: ignores pods. Blown: its blast has gone off
        public int ShieldEnd, BlockCue = -100;   // Bulwark: shield is broken until this tick; tick of the last BLOCKED cue
        public float BashT;                      // Bulwark: view timer for the bash swing
        public float Cd, Lost, StrafeT; public int Strafe = 1;
        public float[] Wp; public float[] WpField;
        public float[][] Route; public int Ri;
        public float T, Cx, Cy; public bool Hit;
        public int Cr = -1, CrT; public Src LastSrc; public bool HasSrc;
        public Pod Pod;
        // sniper
        public float Tell, Blind, Stun, Jt, JumpCd, FallZ;
        public float[] J0, J1;
        public bool Alive => Hp > 0;
    }

    public enum ShotKind { Bullet, Orb, Mortar }

    public sealed class Shot
    {
        public float X, Y, Z, Vx, Vy, Vz, Dmg, Base, T;
        public int Team;
        public ShotKind Kind;
        public bool Big;
        public Src Src;
    }

    public sealed class Scrap { public float X, Y, Z, Vx, Vy, Vz, T, Spin; }

    public enum PodType { Repair, Overclock }

    public sealed class Pod
    {
        public PodType Type;
        public float X, Y, Z, Vz, T, Ft;
        public bool Landed;
        public float[] Field;
    }

    // Everything a view needs that isn't state. Presentation only: nothing here feeds back into a rule.
    public enum Ev
    {
        Sparks, Smoke, Debris, Shake, FloatText, Toast, Muzzle,
        Grade, Combo, MultiKill, Kill, MechHit, Overheat, Dash, PodLand, Landed, ClusterNew, ClusterLand, WaveStart, WaveClear, Outcome, Mortar
    }

    public struct SimEvent
    {
        public Ev Kind;
        public float X, Y, Z;
        public int A, B;
        public uint Color;
        public string Text;
    }

    public enum MatchState { Drop, Play, Extracted, Dead }

    public sealed class Run
    {
        public int Wave, Kills, Scrap;
        public float Clock, WaveT, SpawnT, Breather, ExitT;
        public bool Done;
        public readonly Queue<EnemyKind> Queue = new Queue<EnemyKind>();
        public readonly List<float> PodAt = new List<float>();
    }
}
